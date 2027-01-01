namespace ArkaneSystems.MouseJiggler
{
  partial class MainForm
  {
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose (bool disposing)
    {
      if (disposing && (this.components != null))
      {
        this.popup.Dispose ();
        this.components.Dispose ();
      }
      base.Dispose (disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent ()
    {
      this.components = new System.ComponentModel.Container ();
      System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
      this.jiggleTimer = new System.Windows.Forms.Timer (this.components);
      this.controlPanel = new System.Windows.Forms.Panel ();
      this.panelBase = new System.Windows.Forms.Panel ();
      this.panelPrimary = new System.Windows.Forms.Panel ();
      this.cmdAbout = new System.Windows.Forms.Button ();
      this.cmdTrayify = new System.Windows.Forms.Button ();
      this.cbJiggling = new PanelSwitch ();
      this.panelSettings = new System.Windows.Forms.Panel ();
      this.nudPeriod = new System.Windows.Forms.NumericUpDown ();
      this.lblStatus = new System.Windows.Forms.Label ();
      this.statusAccent = new System.Windows.Forms.Panel ();
      this.lblPeriodLabel = new System.Windows.Forms.Label ();
      this.lblMode = new System.Windows.Forms.Label ();
      this.lbPeriod = new System.Windows.Forms.Label ();
      this.lblStatusDetail = new System.Windows.Forms.Label ();
      this.panelFooter = new System.Windows.Forms.Panel ();
      this.cmdQuit = new System.Windows.Forms.Button ();
      this.nudDistance = new System.Windows.Forms.NumericUpDown ();
      this.lblDistanceLabel = new System.Windows.Forms.Label ();
      this.cbMinimize = new PanelSwitch ();
      this.cbRespectLockedState = new PanelSwitch ();
      this.cbRandom = new PanelSwitch ();
      this.cmbJiggleMode = new System.Windows.Forms.ComboBox ();
      this.trayMenu = new System.Windows.Forms.ContextMenuStrip (this.components);
      this.tsmiOpen = new System.Windows.Forms.ToolStripMenuItem ();
      this.tsmiStartJiggling = new System.Windows.Forms.ToolStripMenuItem ();
      this.tsmiStopJiggling = new System.Windows.Forms.ToolStripMenuItem ();
      this.tsmiExit = new System.Windows.Forms.ToolStripMenuItem ();
      this.niTray = new System.Windows.Forms.NotifyIcon (this.components);
      this.controlPanel.SuspendLayout ();
      this.panelBase.SuspendLayout ();
      this.panelPrimary.SuspendLayout ();
      this.panelSettings.SuspendLayout ();
      ((System.ComponentModel.ISupportInitialize)this.nudPeriod).BeginInit ();
      ((System.ComponentModel.ISupportInitialize)this.nudDistance).BeginInit ();
      this.trayMenu.SuspendLayout ();
      this.SuspendLayout ();
      // 
      // jiggleTimer
      // 
      this.jiggleTimer.Interval = 1000;
      this.jiggleTimer.Tick += this.jiggleTimer_Tick;
      // 
      // controlPanel
      // 
      this.controlPanel.Controls.Add (this.panelBase);
      this.controlPanel.Controls.Add (this.panelPrimary);
      this.controlPanel.Controls.Add (this.panelSettings);
      this.controlPanel.Controls.Add (this.panelFooter);
      this.controlPanel.Name = "controlPanel";
      this.controlPanel.TabIndex = 0;
      // 
      // panelBase
      // 
      this.panelBase.Controls.Add (this.lblStatusDetail);
      this.panelBase.Controls.Add (this.lblStatus);
      this.panelBase.Controls.Add (this.statusAccent);
      this.panelBase.Name = "panelBase";
      this.panelBase.TabIndex = 0;
      this.panelBase.Paint += this.panelBase_Paint;
      //
      // lblStatus
      //
      this.lblStatus.AutoSize = true;
      this.lblStatus.Font = new System.Drawing.Font ("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
      this.lblStatus.UseMnemonic = false;
      this.lblStatusDetail.AutoSize = true;
      this.lblStatusDetail.UseMnemonic = false;
      //
      // statusAccent
      //
      this.statusAccent.BackColor = System.Drawing.Color.Transparent;
      this.statusAccent.Paint += this.statusAccent_Paint;
      // 
      // cmdAbout
      // 
      this.cmdAbout.Name = "cmdAbout";
      this.cmdAbout.TabIndex = 2;
      this.cmdAbout.Text = "ⓘ";
      this.cmdAbout.AccessibleName = resources.GetString ("cmdAbout.AccessibleName");
      this.cmdAbout.UseVisualStyleBackColor = true;
      this.cmdAbout.Click += this.cmdAbout_Click;
      // 
      // cmdTrayify
      // 
      this.cmdTrayify.Name = "cmdTrayify";
      this.cmdTrayify.TabIndex = 3;
      this.cmdTrayify.Text = "–";
      this.cmdTrayify.AccessibleName = resources.GetString ("cmdTrayify.AccessibleName");
      this.cmdTrayify.UseVisualStyleBackColor = true;
      this.cmdTrayify.Click += this.cmdTrayify_Click;
      // 
      // cbJiggling
      // 
      this.cbJiggling.Name = "cbJiggling";
      this.cbJiggling.TabIndex = 0;
      this.cbJiggling.Text = resources.GetString ("cbJiggling.Text");
      this.cbJiggling.BackColor = System.Drawing.Color.Transparent;
      this.cbJiggling.UseVisualStyleBackColor = false;
      this.cbJiggling.CheckedChanged += this.cbJiggling_CheckedChanged;
      // 
      // panelSettings
      // 
      this.panelSettings.Controls.Add (this.nudDistance);
      this.panelSettings.Controls.Add (this.lblDistanceLabel);
      this.panelSettings.Controls.Add (this.cbMinimize);
      this.panelSettings.Controls.Add (this.cbRespectLockedState);
      this.panelSettings.Controls.Add (this.cbRandom);
      this.panelSettings.Name = "panelSettings";
      this.panelSettings.TabIndex = 2;
      // 
      // nudPeriod
      // 
      this.nudPeriod.Maximum = new decimal (new int[] { 10800, 0, 0, 0 });
      this.nudPeriod.Minimum = new decimal (new int[] { 1, 0, 0, 0 });
      this.nudPeriod.Name = "nudPeriod";
      this.nudPeriod.TabIndex = 4;
      this.nudPeriod.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
      this.nudPeriod.Value = new decimal (new int[] { 1, 0, 0, 0 });
      this.nudPeriod.ValueChanged += this.nudPeriod_ValueChanged;
      // 
      // lblPeriodLabel
      // 
      this.lblPeriodLabel.AutoSize = true;
      this.lblPeriodLabel.Name = "lblPeriodLabel";
      this.lblPeriodLabel.TabIndex = 3;
      this.lblPeriodLabel.Text = resources.GetString ("lblPeriodLabel.Text");
      // 
      // lblMode
      //
      this.lblMode.AutoSize = true;
      this.lblMode.Text = resources.GetString ("lblMode.Text");
      //
      // lbPeriod
      //
      this.lbPeriod.Text = resources.GetString ("lbPeriod.Text");
      this.lbPeriod.TextAlign = System.Drawing.ContentAlignment.TopRight;
      //
      // nudDistance
      // 
      this.nudDistance.Maximum = new decimal (new int[] { 120, 0, 0, 0 });
      this.nudDistance.Minimum = new decimal (new int[] { 1, 0, 0, 0 });
      this.nudDistance.Name = "nudDistance";
      this.nudDistance.TabIndex = 6;
      this.nudDistance.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
      this.nudDistance.Value = new decimal (new int[] { 1, 0, 0, 0 });
      this.nudDistance.ValueChanged += this.nudDistance_ValueChanged;
      // 
      // lblDistanceLabel
      // 
      this.lblDistanceLabel.AutoSize = true;
      this.lblDistanceLabel.Name = "lblDistanceLabel";
      this.lblDistanceLabel.TabIndex = 5;
      this.lblDistanceLabel.Text = resources.GetString ("lblDistanceLabel.Text");
      // 
      // cbMinimize
      // 
      this.cbMinimize.BackColor = System.Drawing.Color.Transparent;
      this.cbMinimize.Name = "cbMinimize";
      this.cbMinimize.TabIndex = 9;
      this.cbMinimize.Text = resources.GetString ("cbMinimize.Text");
      this.cbMinimize.UseVisualStyleBackColor = false;
      this.cbMinimize.CheckedChanged += this.cbMinimize_CheckedChanged;
      // 
      // cbRespectLockedState
      // 
      this.cbRespectLockedState.BackColor = System.Drawing.Color.Transparent;
      this.cbRespectLockedState.Name = "cbRespectLockedState";
      this.cbRespectLockedState.TabIndex = 8;
      this.cbRespectLockedState.Text = resources.GetString ("cbRespectLockedState.Text");
      this.cbRespectLockedState.UseVisualStyleBackColor = false;
      this.cbRespectLockedState.CheckedChanged += this.cbRespectLockedState_CheckedChanged;
      // 
      // cbRandom
      // 
      this.cbRandom.Name = "cbRandom";
      this.cbRandom.TabIndex = 7;
      this.cbRandom.Text = resources.GetString ("cbRandom.Text");
      this.cbRandom.UseVisualStyleBackColor = true;
      this.cbRandom.CheckedChanged += this.cbRandom_CheckedChanged;
      // 
      // cmbJiggleMode
      // 
      this.cmbJiggleMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
      this.cmbJiggleMode.FormattingEnabled = true;
      this.cmbJiggleMode.Name = "cmbJiggleMode";
      this.cmbJiggleMode.TabIndex = 1;
      this.cmbJiggleMode.SelectedIndexChanged += this.cmbJiggleMode_SelectedIndexChanged;
      // 
      // panelPrimary
      //
      this.panelPrimary.Controls.Add (this.cbJiggling);
      this.panelPrimary.Controls.Add (this.lblMode);
      this.panelPrimary.Controls.Add (this.cmbJiggleMode);
      this.panelPrimary.Controls.Add (this.lblPeriodLabel);
      this.panelPrimary.Controls.Add (this.nudPeriod);
      this.panelPrimary.Controls.Add (this.lbPeriod);
      this.panelPrimary.Name = "panelPrimary";
      this.panelPrimary.TabIndex = 1;
      //
      // cmdQuit
      //
      this.cmdQuit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
      this.cmdQuit.Name = "cmdQuit";
      this.cmdQuit.TabIndex = 4;
      this.cmdQuit.Text = resources.GetString ("cmdQuit.Text");
      this.cmdQuit.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
      this.cmdQuit.UseVisualStyleBackColor = true;
      this.cmdQuit.Click += this.cmdQuit_Click;
      //
      // panelFooter
      //
      this.panelFooter.Controls.Add (this.cmdQuit);
      this.panelFooter.Controls.Add (this.cmdAbout);
      this.panelFooter.Controls.Add (this.cmdTrayify);
      this.panelFooter.TabIndex = 3;
      this.panelFooter.Paint += this.DrawDivider;
      //
      // trayMenu
      // 
      this.trayMenu.Items.AddRange (new System.Windows.Forms.ToolStripItem[] { this.tsmiOpen, this.tsmiStartJiggling, this.tsmiStopJiggling, this.tsmiExit });
      this.trayMenu.Name = "trayMenu";
      // 
      // tsmiOpen
      // 
      this.tsmiOpen.Name = "tsmiOpen";
      this.tsmiOpen.Text = resources.GetString ("tsmiOpen.Text");
      this.tsmiOpen.Click += this.trayMenu_ClickOpen;
      // 
      // tsmiStartJiggling
      // 
      this.tsmiStartJiggling.Name = "tsmiStartJiggling";
      this.tsmiStartJiggling.Text = resources.GetString ("tsmiStartJiggling.Text");
      this.tsmiStartJiggling.Click += this.trayMenu_ClickStartJiggling;
      // 
      // tsmiStopJiggling
      // 
      this.tsmiStopJiggling.Name = "tsmiStopJiggling";
      this.tsmiStopJiggling.Text = resources.GetString ("tsmiStopJiggling.Text");
      this.tsmiStopJiggling.Click += this.trayMenu_ClickStopJiggling;
      // 
      // tsmiExit
      // 
      this.tsmiExit.Name = "tsmiExit";
      this.tsmiExit.Text = resources.GetString ("tsmiExit.Text");
      this.tsmiExit.Click += this.trayMenu_ClickExit;
      // 
      // niTray
      // 
      this.niTray.ContextMenuStrip = this.trayMenu;
      this.niTray.Icon = (System.Drawing.Icon)resources.GetObject ("niTray.Icon");
      this.niTray.Text = resources.GetString ("niTray.Text");
      // 
      // MainForm
      // 
      this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
      this.Controls.Add (this.controlPanel);
      this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
      this.Icon = (System.Drawing.Icon)resources.GetObject ("$this.Icon");
      this.MaximizeBox = false;
      this.MinimizeBox = true;
      this.Name = "MainForm";
      this.Text = resources.GetString ("$this.Text");
      this.Load += this.MainForm_Load;
      this.Shown += this.MainForm_Shown;
      this.controlPanel.ResumeLayout (false);
      this.panelBase.ResumeLayout (false);
      this.panelBase.PerformLayout ();
      this.panelPrimary.ResumeLayout (false);
      this.panelPrimary.PerformLayout ();
      this.panelSettings.ResumeLayout (false);
      this.panelSettings.PerformLayout ();
      ((System.ComponentModel.ISupportInitialize)this.nudPeriod).EndInit ();
      ((System.ComponentModel.ISupportInitialize)this.nudDistance).EndInit ();
      this.trayMenu.ResumeLayout (false);
      this.ResumeLayout (false);
      this.PerformLayout ();
    }

    #endregion

    private System.Windows.Forms.Label lblStatus;
    private System.Windows.Forms.Panel statusAccent;
    private System.Windows.Forms.Timer jiggleTimer;
    private System.Windows.Forms.Panel controlPanel;
    private System.Windows.Forms.Panel panelSettings;
    private System.Windows.Forms.Panel panelPrimary;
    private System.Windows.Forms.Button cmdQuit;
    private System.Windows.Forms.NumericUpDown nudPeriod;
    private System.Windows.Forms.Label lblPeriodLabel;
    private System.Windows.Forms.Label lblMode;
    private System.Windows.Forms.Label lbPeriod;
    private System.Windows.Forms.Label lblStatusDetail;
    private System.Windows.Forms.Panel panelFooter;
    private System.Windows.Forms.NumericUpDown nudDistance;
    private System.Windows.Forms.Label lblDistanceLabel;
    private System.Windows.Forms.CheckBox cbMinimize;
    private System.Windows.Forms.ComboBox cmbJiggleMode;
    private System.Windows.Forms.Panel panelBase;
    private System.Windows.Forms.CheckBox cbJiggling;
    private System.Windows.Forms.Button cmdAbout;
    private System.Windows.Forms.NotifyIcon niTray;
    private System.Windows.Forms.Button cmdTrayify;
    private System.Windows.Forms.ContextMenuStrip trayMenu;
    private System.Windows.Forms.CheckBox cbRandom;
    private System.Windows.Forms.CheckBox cbRespectLockedState;
    private System.Windows.Forms.ToolStripMenuItem tsmiOpen;
    private System.Windows.Forms.ToolStripMenuItem tsmiStartJiggling;
    private System.Windows.Forms.ToolStripMenuItem tsmiStopJiggling;
    private System.Windows.Forms.ToolStripMenuItem tsmiExit;
  }
}
