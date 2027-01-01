#region header

// MouseJiggler - MainForm.cs
// 
// Created by: Alistair J R Young (avatar) at 2021/01/24 1:57 AM.
// Updates by: Dimitris Panokostas (midwan)

#endregion

#region using

using ArkaneSystems.MouseJiggler.Properties;
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using Windows.Win32.UI.Input.KeyboardAndMouse;

#endregion

namespace ArkaneSystems.MouseJiggler;

public partial class MainForm : Form
{
  private const int MaxNotifyIconTextLength = 63;
  private const int ToggleJigglingHotKeyId = 1;
  private const int HotKeyMessage = 0x0312;
  private const int PowerBroadcastMessage = 0x0218; // WM_POWERBROADCAST
  private const int ResumeSuspendEvent = 0x0007; // PBT_APMRESUMESUSPEND
  private const int ResumeAutomaticEvent = 0x0012; // PBT_APMRESUMEAUTOMATIC
  private const HOT_KEY_MODIFIERS ToggleJigglingHotKeyModifiers = HOT_KEY_MODIFIERS.MOD_CONTROL | HOT_KEY_MODIFIERS.MOD_SHIFT | HOT_KEY_MODIFIERS.MOD_NOREPEAT;
  private const VIRTUAL_KEY ToggleJigglingHotKeyKey = VIRTUAL_KEY.VK_J;
  private const string ToggleJigglingHotKeyText = "Ctrl+Shift+J";

  private bool _hotKeyRegistered;

  /// <summary>
  ///     Constructor for use by the form designer.
  /// </summary>
  public MainForm ()
      : this (false, false, JiggleMode.Normal, false, 1, 1, false, false)
  { }

  public MainForm (bool jiggleOnStartup, bool minimizeOnStartup, JiggleMode jiggleMode, bool randomTimer, int jigglePeriod, int jiggleDistance, bool showSettings, bool respectLockedState)
  {
    this.InitializeComponent ();
    this.InitializePanel (showSettings);
    this.StylePanelButtons ();
    this.cmbJiggleMode.Format += (_, e) =>
    {
      if (e.ListItem is JiggleMode mode)
        e.Value = GetJiggleModeDisplayName (mode);
    };

    // Initialize JiggleMode combo box with enum values
    this.cmbJiggleMode.Items.Clear ();
    foreach (JiggleMode mode in Enum.GetValues<JiggleMode> ())
    {
      _ = this.cmbJiggleMode.Items.Add (mode);
    }

    // Jiggling on startup?
    this.JiggleOnStartup = jiggleOnStartup;

    // Set settings properties
    // We do this by setting the controls, and letting them set the properties.

    this.cbMinimize.Checked = minimizeOnStartup;
    this.cmbJiggleMode.SelectedItem = jiggleMode;
    this.cbRandom.Checked = randomTimer;
    this.cbRespectLockedState.Checked = respectLockedState;

    // Validate jigglePeriod before setting it
    if (jigglePeriod >= this.nudPeriod.Minimum && jigglePeriod <= this.nudPeriod.Maximum)
      this.nudPeriod.Value = jigglePeriod;
    else
      // Handle invalid jigglePeriod value, e.g., set to default or raise an error
      this.nudPeriod.Value = this.nudPeriod.Minimum; // or any default value within the range
    this.JigglePeriod = (int)this.nudPeriod.Value;

    // Validate jiggleDistance before setting it
    if (jiggleDistance >= this.nudDistance.Minimum && jiggleDistance <= this.nudDistance.Maximum)
      this.nudDistance.Value = jiggleDistance;
    else
      // Handle invalid jiggleDistance value, e.g., set to default or raise an error
      this.nudDistance.Value = this.nudDistance.Minimum; // or any default value within the range
    this.JiggleDistance = (int)this.nudDistance.Value;

    // Component initial setting
    this.UpdatePanelStatus ();
    this.tsmiStartJiggling.Visible = !this.cbJiggling.Checked;
    this.tsmiStopJiggling.Visible = this.cbJiggling.Checked;
  }

  public bool JiggleOnStartup { get; }

  private void MainForm_Load (object sender, EventArgs e)
  {
    this.LayoutPanel ();
    this._openSettingsEvent = new EventWaitHandle (false, EventResetMode.AutoReset, Helpers.OpenSettingsEventName);
    this._openSettingsWait = ThreadPool.RegisterWaitForSingleObject (this._openSettingsEvent,
        (_, _) =>
        {
          if (!this.IsDisposed && !this.Disposing && this.IsHandleCreated)
            _ = this.InvokeAsync (this.OpenSettings);
        }, null, Timeout.Infinite, false);
    SystemEvents.SessionSwitch += this.SystemEvents_SessionSwitch;

    // Listen for an external "--stop-jiggling" invocation asking us to stop, so that can be driven
    // from Task Scheduler (or similar) without building a timer into the app itself.
    this._stopJigglingEvent = new EventWaitHandle (false, EventResetMode.AutoReset, Helpers.StopJigglingEventName);
    this._stopJigglingWait = ThreadPool.RegisterWaitForSingleObject (this._stopJigglingEvent, this.OnStopJigglingRequested, null, Timeout.Infinite, false);

    if (this.JiggleOnStartup)
      this.cbJiggling.Checked = true;
  }

  protected override void OnFormClosing (FormClosingEventArgs e)
  {
    if (e.CloseReason == CloseReason.UserClosing)
    {
      e.Cancel = true;
      this.Hide ();
      return;
    }
    SystemEvents.SessionSwitch -= this.SystemEvents_SessionSwitch;

    this._openSettingsWait?.Unregister (null);
    this._openSettingsEvent?.Dispose ();
    this._stopJigglingWait?.Unregister (null);
    this._stopJigglingEvent?.Dispose ();

    base.OnFormClosing (e);
  }

  private EventWaitHandle? _openSettingsEvent;
  private RegisteredWaitHandle? _openSettingsWait;

  private EventWaitHandle? _stopJigglingEvent;

  private RegisteredWaitHandle? _stopJigglingWait;

  private void OnStopJigglingRequested (object? state, bool timedOut)
  {
    if (this.IsDisposed)
      return;

    if (this.InvokeRequired)
    {
      this.BeginInvoke (new WaitOrTimerCallback (this.OnStopJigglingRequested), state, timedOut);
      return;
    }

    this.cbJiggling.Checked = false;
  }

  private void UpdateNotificationAreaText ()
  {
    if (!this.cbJiggling.Checked)
    {
      this.niTray.Text = GetResourceString ("MainForm_TrayNotJiggling");
    }
    else
    {
      var randomSegment = this.RandomTimer ? GetResourceString ("MainForm_TrayRandomSegment") : string.Empty;
      var mode = GetJiggleModeDisplayName (this.JiggleMode);
      var text = string.Format (GetResourceString ("MainForm_TrayStatusFormat"), this.JigglePeriod, randomSegment, mode, this.JiggleDistance);
      var ellipsis = GetResourceString ("MainForm_TrayEllipsis");
      this.niTray.Text = text.Length > MaxNotifyIconTextLength ? text[..(MaxNotifyIconTextLength - ellipsis.Length)] + ellipsis : text;
    }
  }

  private static string GetJiggleModeDisplayName (JiggleMode mode) => mode switch
  {
    JiggleMode.Normal => GetResourceString ("JiggleMode_Normal_DisplayName"),
    JiggleMode.Zen => GetResourceString ("JiggleMode_Zen_DisplayName"),
    JiggleMode.Circle => GetResourceString ("JiggleMode_Circle_DisplayName"),
    JiggleMode.Linear => GetResourceString ("JiggleMode_Linear_DisplayName"),
    _ => mode.ToString ()
  };

  private static string GetResourceString (string key) => Resources.ResourceManager.GetString (key, Resources.Culture) ?? key;

  private void cmdAbout_Click (object sender, EventArgs e) => new AboutBox ().ShowDialog (this);

  private void trayMenu_ClickOpen (object sender, EventArgs e) => this.OpenSettings ();

  private void trayMenu_ClickExit (object sender, EventArgs e) => Application.Exit ();

  private void trayMenu_ClickStartJiggling (object sender, EventArgs e)
  {
    this.cbJiggling.Checked = true;
  }

  private void trayMenu_ClickStopJiggling (object sender, EventArgs e)
  {
    this.cbJiggling.Checked = false;
  }

  protected override void OnHandleCreated (EventArgs e)
  {
    base.OnHandleCreated (e);
    this.RegisterToggleJigglingHotKey ();
  }

  protected override void OnHandleDestroyed (EventArgs e)
  {
    this.UnregisterToggleJigglingHotKey ();
    base.OnHandleDestroyed (e);
  }

  protected override void WndProc (ref Message m)
  {
    if (m.Msg == HotKeyMessage && m.WParam == (IntPtr)ToggleJigglingHotKeyId)
      this.cbJiggling.Checked = !this.cbJiggling.Checked;
    else if (m.Msg == PowerBroadcastMessage
        && (m.WParam == (IntPtr)ResumeSuspendEvent || m.WParam == (IntPtr)ResumeAutomaticEvent))
      this.RestartJiggleTimerIfActive ();

    base.WndProc (ref m);
  }

  private void RegisterToggleJigglingHotKey ()
  {
    if (this._hotKeyRegistered)
      return;

    this._hotKeyRegistered = Helpers.RegisterHotKey (this.Handle,
        ToggleJigglingHotKeyId,
        ToggleJigglingHotKeyModifiers,
        ToggleJigglingHotKeyKey);

    if (!this._hotKeyRegistered)
    {
      _ = MessageBox.Show (this,
          string.Format (GetResourceString ("MainForm_HotKeyRegistrationFailed"), ToggleJigglingHotKeyText),
          @"Mouse Jiggler",
          MessageBoxButtons.OK,
          MessageBoxIcon.Warning);
    }
  }

  private void UnregisterToggleJigglingHotKey ()
  {
    if (!this._hotKeyRegistered)
      return;

    Helpers.UnregisterHotKey (this.Handle, ToggleJigglingHotKeyId);
    this._hotKeyRegistered = false;
  }

  #region Property synchronization

  private void cmdQuit_Click (object sender, EventArgs e) => Application.Exit ();

  private void cbMinimize_CheckedChanged (object sender, EventArgs e) => this.MinimizeOnStartup = this.cbMinimize.Checked;

  private void cmbJiggleMode_SelectedIndexChanged (object sender, EventArgs e)
  {
    if (this.cmbJiggleMode.SelectedItem is JiggleMode mode)
    {
      this.JiggleMode = mode;
      this.lastMovement.Text = string.Empty;
      this.LayoutPanel ();
      this.UpdatePanelStatus ();
      this.Pattern = mode switch
      {
        JiggleMode.Normal => JigglePatterns.Normal,
        JiggleMode.Zen => JigglePatterns.Zen,
        JiggleMode.Circle => JigglePatterns.Circle,
        JiggleMode.Linear => JigglePatterns.Linear,
        _ => throw new ArgumentOutOfRangeException (null, mode, GetResourceString ("Error_NoPatternForMode"))
      };
    }
  }

  private void cbRandom_CheckedChanged (object sender, EventArgs e)
  {
    this.RandomTimer = this.cbRandom.Checked;
    this.UpdatePanelStatus ();
  }

  private void cbRespectLockedState_CheckedChanged (object sender, EventArgs e) => this.RespectLockedState = this.cbRespectLockedState.Checked;

  private void nudPeriod_ValueChanged (object sender, EventArgs e)
  {
    this.JigglePeriod = (int)this.nudPeriod.Value;
    this.UpdatePanelStatus ();
  }

  private void nudDistance_ValueChanged (object sender, EventArgs e)
  {
    this.JiggleDistance = (int)this.nudDistance.Value;
    this.UpdatePanelStatus ();
  }

  #endregion Property synchronization

  #region Do the Jiggle!

  protected (int deltax, int deltay)[] Pattern = null!;
  protected int Step = 0;

  private bool _workstationLocked;

  /// <summary>
  ///     Whether the mouse should currently be jiggled, taking into account both the user's "Jiggling?"
  ///     setting and whether jiggling is being suppressed because the workstation is locked.
  /// </summary>
  private bool JigglingActive => this.cbJiggling.Checked && !(this.RespectLockedState && this._workstationLocked);

  private void cbJiggling_CheckedChanged (object sender, EventArgs e)
  {
    this.UpdateJigglingState ();
    this.UpdateTrayMenu ();
  }

  /// <summary>
  ///     Applies <see cref="JigglingActive" /> to the timer and execution state, without touching
  ///     <c>cbJiggling.Checked</c> itself, so the checkbox (and the tray icon/menu it drives) always
  ///     reflects the user's actual setting rather than a transient lock-induced pause.
  /// </summary>
  private void UpdateJigglingState ()
  {
    if (this.JigglingActive)
      Helpers.StayAwake ();
    else
      Helpers.AllowSleep ();

    this.Step = 0;
    this.jiggleTimer.Enabled = this.JigglingActive;
    if (!this.JigglingActive)
      this.lastMovement.Text = string.Empty;
    this.UpdatePanelStatus ();
  }

  private void UpdatePanelStatus ()
  {
    var status = this.JigglingActive ? "Active" : this.cbJiggling.Checked ? "Paused" : "Off";
    this.lblStatus.Text = GetResourceString ("MainForm_Status" + status);
    this.lblStatusDetail.Text = status switch
    {
      "Off" => GetResourceString ("MainForm_StatusOffDetail"),
      "Paused" => GetResourceString ("Panel_Paused"),
      _ when this.JiggleMode == JiggleMode.Zen => GetResourceString ("MainForm_StatusZenDetail"),
      _ when this.RandomTimer => string.Format (GetResourceString ("MainForm_StatusRandomInterval"),
          this.jiggleTimer.Interval / 1000, this.JigglePeriod),
      _ => string.Format (GetResourceString ("MainForm_StatusInterval"), this.JigglePeriod)
    };
    this.UpdateNotificationAreaText ();
    this.statusAccent.Invalidate ();
    this.panelBase.Invalidate ();
  }

  private void StylePanelButtons ()
  {
    if (SystemInformation.HighContrast)
      return;

    var hover = Application.IsDarkModeEnabled ? Color.FromArgb (69, 53, 43) : Color.FromArgb (240, 227, 216);
    foreach (var button in new ButtonBase[] { this.cmdAbout, this.cmdTrayify, this.cmdQuit })
    {
      button.FlatStyle = FlatStyle.Flat;
      button.FlatAppearance.BorderSize = 0;
      button.FlatAppearance.MouseOverBackColor = hover;
      button.FlatAppearance.MouseDownBackColor = hover;
      button.BackColor = Color.Transparent;
      button.UseVisualStyleBackColor = false;
    }
    this.cmdQuit.TextAlign = ContentAlignment.MiddleLeft;
  }

  private void DrawDivider (object? sender, PaintEventArgs e)
  {
    using var pen = new Pen (SystemInformation.HighContrast ? SystemColors.WindowText
        : Application.IsDarkModeEnabled ? Color.FromArgb (85, 76, 71) : Color.FromArgb (223, 216, 211));
    e.Graphics.DrawLine (pen, 0, 0, this.panelFooter.ClientSize.Width - 1, 0);
  }

  private void panelBase_Paint (object sender, PaintEventArgs e)
  {
    if (SystemInformation.HighContrast)
      return;

    var dpiScale = this.DeviceDpi / 96F;
    var card = new RectangleF (0, 0, this.panelBase.ClientSize.Width - 1,
        this.panelBase.ClientSize.Height - 1);
    var dark = Application.IsDarkModeEnabled;
    var fill = dark ? Color.FromArgb (62, 56, 53) : Color.FromArgb (241, 233, 227);

    using var path = new GraphicsPath ();
    path.AddRoundedRectangle (card, new SizeF (12F * dpiScale, 12F * dpiScale));
    using var brush = new SolidBrush (fill);
    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
    e.Graphics.FillPath (brush, path);
  }

  private void statusAccent_Paint (object sender, PaintEventArgs e)
  {
    using var brush = new SolidBrush (SystemInformation.HighContrast ? SystemColors.WindowText
        : this.JigglingActive ? PanelSwitch.Accent : SystemColors.GrayText);
    DrawPointer (e.Graphics, this.statusAccent.ClientRectangle, brush);
  }

  /// <summary>
  ///     Forces <see cref="jiggleTimer" /> to stop and restart (rather than just reapplying its current
  ///     <c>Enabled</c> value, which is a no-op if it hasn't changed) and re-asserts the execution state.
  ///     On some Modern Standby (S0 low-power idle) laptops, display-off can silently stop WM_TIMER
  ///     delivery and drop the execution-state request without the process ever being told it happened;
  ///     a genuine resume broadcast is the one reliable signal that it's safe, and worth it, to recover.
  /// </summary>
  private void RestartJiggleTimerIfActive ()
  {
    this.jiggleTimer.Enabled = false;
    this.UpdateJigglingState ();
  }

  private void UpdateTrayMenu ()
  {
    this.trayMenu.Items[1].Visible = !this.cbJiggling.Checked;
    this.trayMenu.Items[2].Visible = this.cbJiggling.Checked;
  }

  private void jiggleTimer_Tick (object sender, EventArgs e)
  {
    // Re-assert on every tick rather than relying on the one call made when jiggling started: cheap,
    // and guards against the execution-state request silently lapsing (observed on some Modern Standby
    // hardware) without our ever being notified.
    Helpers.StayAwake ();

    // Don't jiggle if the user has moved the mouse since the last jiggle, to avoid interfering with user input.
    var panel = this.compact ? this.popup : this;
    if (Helpers.HasMouseMoved () || (panel.Visible && panel.Bounds.Contains (Cursor.Position)))
    {
      return;
    }

    if (this.Step >= this.Pattern.Length)
      this.Step = 0;

    var (deltax, deltay) = this.Pattern[this.Step];
    this.Step++;

    if (this.Step >= this.Pattern.Length)
      this.Step = 0;

    Helpers.Jiggle (deltax, deltay);

    if (Helpers.UpdateMousePosition () && this.JiggleMode != JiggleMode.Zen)
      this.lastMovement.Text = DateTime.Now.ToString ("HH:mm:ss");

    if (this.RandomTimer)
    {
      var newInterval = Random.Shared.Next(1, this.JigglePeriod + 1) * 1000;
      this.jiggleTimer.Interval = newInterval;
      this.UpdatePanelStatus ();
    }
    else
      this.jiggleTimer.Interval = this.JigglePeriod * 1000;
  }

  #endregion Do the Jiggle!

  private void SystemEvents_SessionSwitch (object sender, SessionSwitchEventArgs e)
  {
    if (e.Reason != SessionSwitchReason.SessionLock && e.Reason != SessionSwitchReason.SessionUnlock)
      return;

    if (this.IsDisposed)
      return;

    // SetThreadExecutionState (called from UpdateJigglingState via Helpers.StayAwake/AllowSleep) is
    // per-thread, so it must be set and cleared from the same (UI) thread. SystemEvents raises this
    // event on its own thread, so marshal to the UI thread before touching it.
    if (this.InvokeRequired)
    {
      this.BeginInvoke (new Action<object, SessionSwitchEventArgs> (this.SystemEvents_SessionSwitch), sender, e);
      return;
    }

    this._workstationLocked = e.Reason == SessionSwitchReason.SessionLock;

    if (this.RespectLockedState)
      this.UpdateJigglingState ();
  }

  #region Minimize and restore

  private void cmdTrayify_Click (object sender, EventArgs e)
  {
    if (this.compact)
      this.OpenSettings ();
    else
      this.Hide ();
  }

  protected override void OnResize (EventArgs e)
  {
    base.OnResize (e);
    if (this.WindowState == FormWindowState.Minimized)
      this.Hide ();
  }

  #endregion Minimize and restore

  #region Settings property backing fields

  private int _jigglePeriod;

  private bool _minimizeOnStartup;

  private bool _randomTimer;

  private JiggleMode _jiggleMode;

  private int _jiggleDistance;

  private bool _respectLockedState;

  #endregion Settings property backing fields

  #region Settings properties

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public bool MinimizeOnStartup
  {
    get => this._minimizeOnStartup;
    set
    {
      this._minimizeOnStartup = value;
      Settings.Default.MinimizeOnStartup = value;
      Settings.Default.Save ();
      this.OnPropertyChanged (nameof (this.MinimizeOnStartup));
    }
  }

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public bool RandomTimer
  {
    get => this._randomTimer;
    set
    {
      this._randomTimer = value;
      Settings.Default.RandomTimer = value;
      Settings.Default.Save ();
      this.OnPropertyChanged (nameof (this.RandomTimer));
    }
  }

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public JiggleMode JiggleMode
  {
    get => this._jiggleMode;
    set
    {
      // Validate that the value is a defined enum value
      if (!Enum.IsDefined (value))
        throw new ArgumentOutOfRangeException (nameof (value), value, GetResourceString ("Error_InvalidJiggleModeValue"));

      this._jiggleMode = value;
      Settings.Default.JiggleMode = value.ToString ();
      Settings.Default.Save ();
      this.OnPropertyChanged (nameof (this.JiggleMode));
    }
  }

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public int JigglePeriod
  {
    get => this._jigglePeriod;
    set
    {
      this._jigglePeriod = value;
      Settings.Default.JigglePeriod = value;
      Settings.Default.Save ();

      this.jiggleTimer.Interval = value * 1000;

      this.OnPropertyChanged (nameof (this.JigglePeriod));
    }
  }

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public int JiggleDistance
  {
    get => this._jiggleDistance;
    set
    {
      this._jiggleDistance = value;
      Settings.Default.JiggleDistance = value;
      Settings.Default.Save ();

      JigglePatterns.UpdatePatterns (value);

      this.Pattern = this.JiggleMode switch
      {
        JiggleMode.Normal => JigglePatterns.Normal,
        JiggleMode.Zen => JigglePatterns.Zen,
        JiggleMode.Circle => JigglePatterns.Circle,
        JiggleMode.Linear => JigglePatterns.Linear,
        _ => throw new ArgumentOutOfRangeException (null, this.JiggleMode, GetResourceString ("Error_NoPatternForMode"))
      };

      this.OnPropertyChanged (nameof (this.JiggleDistance));
    }
  }

  [DesignerSerializationVisibility (DesignerSerializationVisibility.Hidden)]

  public bool RespectLockedState
  {
    get => this._respectLockedState;
    set
    {
      this._respectLockedState = value;
      Settings.Default.RespectLockedState = value;
      Settings.Default.Save ();
      this.OnPropertyChanged (nameof (this.RespectLockedState));

      this.UpdateJigglingState ();
    }
  }

  private void OnPropertyChanged (string propertyName) => PropertyChanged?.Invoke (this, new PropertyChangedEventArgs (propertyName));

  public event PropertyChangedEventHandler? PropertyChanged;

  #endregion Settings properties

  #region Minimize on start

  private bool _firstShown = true;

  private void MainForm_Shown (object sender, EventArgs e)
  {
    if (this._firstShown && this.MinimizeOnStartup && !this.openSettingsOnStartup)
      this.Hide ();

    this._firstShown = false;
  }

  #endregion
}
