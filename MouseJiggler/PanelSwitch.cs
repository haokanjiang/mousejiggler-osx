using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArkaneSystems.MouseJiggler;

internal sealed class PanelSwitch : CheckBox
{
  public PanelSwitch ()
  {
    this.DoubleBuffered = true;
    if (!SystemInformation.HighContrast)
      this.BackColor = PanelColors.Surface;
  }

  protected override void OnPaint (PaintEventArgs e)
  {
    if (SystemInformation.HighContrast)
    {
      base.OnPaint (e);
      return;
    }

    e.Graphics.Clear (PanelColors.Surface);
    var scale = this.DeviceDpi / 96F;
    var trackWidth = 36F * scale;
    var trackHeight = 20F * scale;
    var track = new RectangleF (this.ClientSize.Width - trackWidth - 2F * scale,
        (this.ClientSize.Height - trackHeight) / 2F, trackWidth, trackHeight);
    var label = new Rectangle (0, 0, (int)(track.Left - 8F * scale), this.ClientSize.Height);

    TextRenderer.DrawText (e.Graphics, this.Text, this.Font, label,
        this.Enabled ? this.ForeColor : SystemColors.GrayText,
        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

    var knobInset = 2F * scale;
    var knobDiameter = track.Height - 2 * knobInset;
    var knobX = this.Checked ? track.Right - knobInset - knobDiameter : track.Left + knobInset;
    var trackColor = this.Checked && this.Enabled ? PanelColors.Accent
        : Application.IsDarkModeEnabled ? Color.FromArgb (95, 89, 86) : Color.FromArgb (146, 139, 135);

    using var path = new GraphicsPath ();
    path.AddRoundedRectangle (track, new SizeF (track.Height, track.Height));
    using var brush = new SolidBrush (trackColor);
    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
    e.Graphics.FillPath (brush, path);
    e.Graphics.FillEllipse (Brushes.White, knobX, track.Top + knobInset, knobDiameter, knobDiameter);

    if (this.Focused && this.ShowFocusCues)
      ControlPaint.DrawFocusRectangle (e.Graphics, Rectangle.Inflate (this.ClientRectangle, -1, -1));
  }

  protected override void OnCheckedChanged (EventArgs e)
  {
    base.OnCheckedChanged (e);
    this.Invalidate ();
  }
}
