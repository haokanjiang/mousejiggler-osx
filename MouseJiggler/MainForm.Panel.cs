using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArkaneSystems.MouseJiggler;

public partial class MainForm
{
  // The tray popup borrows the same controls as the configuration window.
  // The main form owns the timer, hotkey and settings for the whole session.
  private readonly Form popup = new ()
  {
    FormBorderStyle = FormBorderStyle.None,
    StartPosition = FormStartPosition.Manual,
    ShowInTaskbar = false,
    KeyPreview = true,
    AutoScaleMode = AutoScaleMode.None
  };

  private readonly Label lastMovement = new () { TextAlign = ContentAlignment.MiddleRight };
  private readonly Label distanceUnit = new () { Text = "×" };
  private readonly Label zenDetail = new () { AutoEllipsis = true };
  private readonly Label heading = new () { TextAlign = ContentAlignment.MiddleCenter };
  private readonly Label subtitle = new () { TextAlign = ContentAlignment.MiddleCenter };
  private bool compact => this.controlPanel.Parent == this.popup;
  private bool openSettingsOnStartup;
  private string minimizeLabel = string.Empty;
  private long dismissedAt;

  private void InitializePanel (bool showSettings)
  {
    this.openSettingsOnStartup = showSettings;
    this.DoubleBuffered = true;
    this.StartPosition = FormStartPosition.CenterScreen;
    this.popup.Text = this.Text;
    this.popup.Icon = this.Icon;
    this.popup.Font = this.Font;
    this.AutoScroll = this.popup.AutoScroll = true;
    this.popup.Deactivate += (_, _) =>
    {
      if (!this.popup.Visible || this.cmbJiggleMode.DroppedDown)
        return;
      this.dismissedAt = Environment.TickCount64;
      this.popup.Hide ();
    };
    this.popup.KeyDown += (_, e) =>
    {
      if (e.KeyCode == Keys.Escape && !this.cmbJiggleMode.DroppedDown)
      {
        e.SuppressKeyPress = true;
        this.popup.Hide ();
      }
    };
    this.popup.FormClosing += (_, e) =>
    {
      if (e.CloseReason == CloseReason.UserClosing)
      {
        e.Cancel = true;
        this.popup.Hide ();
      }
    };

    this.heading.Text = this.Text;
    this.heading.Font = new Font (this.Font.FontFamily, 17, FontStyle.Bold);
    this.subtitle.Text = GetResourceString ("Panel_Subtitle");
    this.Controls.AddRange ([this.heading, this.subtitle]);
    this.panelBase.Controls.Add (this.lastMovement);
    this.panelSettings.Controls.Add (this.distanceUnit);
    this.zenDetail.Text = GetResourceString ("Panel_Zen");
    this.panelPrimary.Controls.Add (this.zenDetail);
    this.lblStatus.AutoSize = this.lblStatusDetail.AutoSize = false;
    this.lblStatusDetail.AutoEllipsis = true;
    this.lblMode.AutoSize = this.lblPeriodLabel.AutoSize = this.lblDistanceLabel.AutoSize = false;
    this.lblMode.TextAlign = this.lblPeriodLabel.TextAlign = this.lblDistanceLabel.TextAlign = ContentAlignment.MiddleLeft;
    this.lbPeriod.TextAlign = this.distanceUnit.TextAlign = ContentAlignment.MiddleRight;
    this.lbPeriod.Text = GetResourceString ("Panel_Seconds");
    this.nudPeriod.AccessibleName = this.lblPeriodLabel.Text;
    this.nudDistance.AccessibleName = this.lblDistanceLabel.Text;
    this.cmbJiggleMode.AccessibleName = this.lblMode.Text;
    this.cmdAbout.Text = this.cmdAbout.AccessibleName;
    this.minimizeLabel = this.cmdTrayify.AccessibleName ?? string.Empty;
    this.panelPrimary.Paint += this.DrawDivider;
    this.Paint += this.DrawWelcomeIcon;
    this.niTray.MouseClick += this.TrayClick;
    this.niTray.MouseDoubleClick += (_, e) =>
    {
      if (e.Button == MouseButtons.Left)
        this.OpenSettings ();
    };
    this.niTray.Visible = true;

    if (!SystemInformation.HighContrast)
    {
      var dark = Application.IsDarkModeEnabled;
      this.BackColor = this.popup.BackColor = dark ? Color.FromArgb (47, 46, 45) : Color.FromArgb (249, 248, 247);
      this.ForeColor = this.popup.ForeColor = dark ? Color.WhiteSmoke : Color.FromArgb (36, 34, 32);
      foreach (var label in new[] { this.lastMovement, this.lblStatusDetail, this.subtitle, this.distanceUnit, this.lbPeriod, this.zenDetail })
        label.ForeColor = dark ? Color.FromArgb (199, 195, 192) : Color.FromArgb (95, 90, 86);
    }
    foreach (var label in new[] { this.lblStatus, this.lblStatusDetail, this.lastMovement })
      label.BackColor = Color.Transparent;
    this.LayoutPanel ();
  }

  private int Px (int value) => (int)Math.Round (value * this.DeviceDpi / 96.0);

  private void LayoutPanel ()
  {
    var small = this.compact;
    var zen = this.JiggleMode == JiggleMode.Zen;
    var host = small ? this.popup : this;
    var area = (small ? Screen.FromPoint (this.trayAnchor) : Screen.FromControl (this)).WorkingArea;
    var width = small ? 288 : 400;
    var inset = small ? 14 : 28;
    var top = small ? 14 : 128;
    var row = Math.Max (36, (int)Math.Ceiling (this.Font.Height * 96.0 / this.DeviceDpi) + 14);
    var right = width - 6;
    var primaryHeight = 8 + row * 3;
    var settingsHeight = row * (zen ? 2 : 4);
    var footerTop = 76 + primaryHeight + settingsHeight;
    var height = footerTop + 44;

    void Place (Control c, int x, int y, int w, int h) =>
        c.SetBounds (this.Px (x), this.Px (y), this.Px (w), this.Px (h));
    void Field (Control c, int y, int w, int unitWidth)
    {
      Place (c, right - w - unitWidth, y, w, row);
      c.Top = this.Px (y) + (this.Px (row) - c.Height) / 2;
    }

    host.AutoScrollPosition = Point.Empty;
    host.SuspendLayout ();
    this.controlPanel.SuspendLayout ();
    if (!small)
    {
      Place (this.heading, 0, 60, width + inset * 2, 35);
      Place (this.subtitle, 0, 95, width + inset * 2, 22);
    }
    Place (this.controlPanel, inset, top, width, height);
    Place (this.panelBase, 0, 0, width, 58);
    Place (this.statusAccent, 9, 11, 36, 36);
    Place (this.lblStatus, 52, 7, width - 156, 24);
    Place (this.lastMovement, width - 102, 7, 90, 24);
    Place (this.lblStatusDetail, 52, 31, width - 60, 22);

    Place (this.panelPrimary, 0, 72, width, primaryHeight);
    Place (this.cbJiggling, 6, 8, width - 12, row);
    Place (this.lblMode, 6, 8 + row, width - 134, row);
    Field (this.cmbJiggleMode, 8 + row, 112, 0);
    Place (this.lblPeriodLabel, 6, 8 + row * 2, width - 130, row);
    Field (this.nudPeriod, 8 + row * 2, 86, 24);
    Place (this.lbPeriod, right - 22, 8 + row * 2, 22, row);
    Place (this.zenDetail, 6, 8 + row * 2, width - 12, row);
    this.zenDetail.TextAlign = ContentAlignment.MiddleLeft;
    this.zenDetail.Visible = zen;
    this.lblPeriodLabel.Visible = this.nudPeriod.Visible = this.lbPeriod.Visible = !zen;

    Place (this.panelSettings, 0, 72 + primaryHeight, width, settingsHeight);
    Place (this.lblDistanceLabel, 6, 0, width - 130, row);
    Field (this.nudDistance, 0, 86, 24);
    Place (this.distanceUnit, right - 22, 0, 22, row);
    Place (this.cbRandom, 6, row, width - 12, row);
    this.lblDistanceLabel.Visible = this.nudDistance.Visible = this.distanceUnit.Visible = this.cbRandom.Visible = !zen;
    Place (this.cbRespectLockedState, 6, settingsHeight - 2 * row, width - 12, row);
    Place (this.cbMinimize, 6, settingsHeight - row, width - 12, row);

    Place (this.panelFooter, 0, footerTop, width, 44);
    Place (this.cmdQuit, 0, 8, 158, 34);
    Place (this.cmdAbout, width - 196, 8, 68, 34);
    this.cmdAbout.Visible = !small;
    this.cmdTrayify.Text = small ? GetResourceString ("Panel_Settings") : this.minimizeLabel;
    this.cmdTrayify.AccessibleName = this.cmdTrayify.Text;
    Place (this.cmdTrayify, width - 126, 8, 126, 34);
    var content = new Size (this.Px (width + inset * 2), this.Px (top + height + inset));
    var available = area.Height - (host.Height - host.ClientSize.Height) - this.Px (16);
    host.AutoScrollMinSize = content;
    host.ClientSize = new Size (content.Width + (content.Height > available ? SystemInformation.VerticalScrollBarWidth : 0),
        Math.Min (content.Height, Math.Max (this.Px (160), available)));
    this.controlPanel.ResumeLayout ();
    host.ResumeLayout ();
    if (small)
    {
      this.PositionPopup ();
      using var outline = new GraphicsPath ();
      outline.AddRoundedRectangle (this.popup.ClientRectangle, new Size (this.Px (14), this.Px (14)));
      this.popup.Region = new Region (outline);
    }
  }

  private Point trayAnchor;

  private void PositionPopup ()
  {
    var area = Screen.FromPoint (this.trayAnchor).WorkingArea;
    this.popup.Location = new Point (
        Math.Clamp (this.trayAnchor.X - this.popup.Width / 2, area.Left, Math.Max (area.Left, area.Right - this.popup.Width)),
        Math.Clamp (this.trayAnchor.Y - this.popup.Height - this.Px (8), area.Top, Math.Max (area.Top, area.Bottom - this.popup.Height)));
  }

  private void TrayClick (object? sender, MouseEventArgs e)
  {
    if (e.Button != MouseButtons.Left)
      return;
    // Clicking the icon itself can deactivate the popup before MouseClick arrives.
    if (this.popup.Visible || (this.dismissedAt != 0 && Environment.TickCount64 - this.dismissedAt < 200))
    {
      this.popup.Hide ();
      return;
    }
    this.Hide ();
    this.trayAnchor = Cursor.Position;
    if (!this.compact)
      this.popup.Controls.Add (this.controlPanel);
    this.LayoutPanel ();
    this.popup.Show ();
    this.popup.Activate ();
  }

  private void OpenSettings ()
  {
    this.popup.Hide ();
    if (this.compact)
    {
      this.Controls.Add (this.controlPanel);
    }
    this.WindowState = FormWindowState.Normal;
    this.LayoutPanel ();
    this.Show ();
    this.Activate ();
  }

  private void DrawWelcomeIcon (object? sender, PaintEventArgs e)
  {
    var side = this.Px (44);
    var bounds = new Rectangle ((this.ClientSize.Width - side) / 2, this.Px (12), side, side);
    using var brush = new LinearGradientBrush (bounds, Color.DeepSkyBlue, Color.RoyalBlue, 55F);
    DrawPointer (e.Graphics, bounds, SystemInformation.HighContrast ? SystemBrushes.WindowText : brush);
  }

  private static void DrawPointer (Graphics graphics, Rectangle bounds, Brush brush)
  {
    PointF P (int x, int y) => new (bounds.X + bounds.Width * x / 36F, bounds.Y + bounds.Height * y / 36F);
    graphics.SmoothingMode = SmoothingMode.AntiAlias;
    graphics.FillPolygon (brush, new PointF[] { P (9, 4), P (9, 28), P (15, 22), P (20, 32), P (24, 30), P (19, 21), P (28, 21) });
  }
}
