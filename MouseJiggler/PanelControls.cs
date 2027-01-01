using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArkaneSystems.MouseJiggler;

internal static class PanelColors
{
  public static Color Surface => Application.IsDarkModeEnabled ? Color.FromArgb (45, 44, 44) : Color.FromArgb (250, 249, 248);
  public static Color Input => Application.IsDarkModeEnabled ? Color.FromArgb (61, 60, 60) : Color.FromArgb (237, 235, 233);
  public static Color Muted => Application.IsDarkModeEnabled ? Color.FromArgb (196, 192, 189) : Color.FromArgb (95, 90, 86);
  public static Color Accent => Application.IsDarkModeEnabled ? Color.FromArgb (224, 150, 90) : Color.FromArgb (166, 75, 35);

  public static void Fill (Graphics graphics, Rectangle bounds, float radius, Color color, bool focus = false)
  {
    if (bounds.Width < 3 || bounds.Height < 3)
      return;

    using var shape = new GraphicsPath ();
    shape.AddRoundedRectangle (new RectangleF (bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2),
        new SizeF (radius * 2, radius * 2));
    using var brush = new SolidBrush (color);
    graphics.SmoothingMode = SmoothingMode.AntiAlias;
    graphics.FillPath (brush, shape);
    if (focus)
    {
      using var pen = new Pen (Accent, 2);
      graphics.DrawPath (pen, shape);
    }
  }
}

// The native dark theme can add a border even to FlatStyle.Flat buttons.
internal sealed class PanelButton : Button
{
  public PanelButton ()
  {
    if (!SystemInformation.HighContrast)
      this.FlatStyle = FlatStyle.Flat;
  }

  private bool hovered;
  internal bool IsPicker;

  protected override void OnMouseEnter (EventArgs e)
  {
    base.OnMouseEnter (e);
    this.hovered = true;
    this.Invalidate ();
  }

  protected override void OnMouseLeave (EventArgs e)
  {
    base.OnMouseLeave (e);
    this.hovered = false;
    this.Invalidate ();
  }

  protected override void OnPaint (PaintEventArgs e)
  {
    if (SystemInformation.HighContrast)
    {
      base.OnPaint (e);
      return;
    }

    var scale = this.DeviceDpi / 96F;
    var pad = (int)Math.Round (9 * scale);
    e.Graphics.Clear (PanelColors.Surface);
    if (this.IsPicker || this.hovered || this.Focused)
      PanelColors.Fill (e.Graphics, this.ClientRectangle, 7 * scale, PanelColors.Input, this.Focused && this.ShowFocusCues);

    var label = this.ClientRectangle;
    var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
    if (this.IsPicker)
    {
      var x = this.Width - pad * 1.8F;
      var y = this.Height / 2F;
      using var pen = new Pen (this.ForeColor, 1.4F * scale) { LineJoin = LineJoin.Round };
      e.Graphics.DrawLines (pen, new PointF[] { new (x - 4 * scale, y - 2 * scale), new (x, y + 2 * scale), new (x + 4 * scale, y - 2 * scale) });
      label.Width -= 3 * pad;
      label.X += pad;
    }
    else if (this.TextAlign == ContentAlignment.MiddleLeft)
      label.X += pad;
    else
      flags |= TextFormatFlags.HorizontalCenter;
    TextRenderer.DrawText (e.Graphics, this.Text, this.Font, label, this.ForeColor, flags);
  }
}

// Keep native numeric editing, range validation, keyboard and spin behavior.
internal sealed class NumberField : Panel
{
  private readonly NumericUpDown editor;
  private readonly Label unit;

  internal NumberField (NumericUpDown editor, Label unit)
  {
    this.DoubleBuffered = true;
    this.editor = editor;
    this.unit = unit;
    this.TabIndex = editor.TabIndex;
    this.Controls.AddRange ([editor, unit]);
    if (SystemInformation.HighContrast)
      return;

    this.BackColor = PanelColors.Surface;
    editor.BorderStyle = BorderStyle.None;
    editor.BackColor = PanelColors.Input;
    unit.BackColor = PanelColors.Surface;
    editor.HandleCreated += (_, _) => this.CenterDigits ();
    editor.SizeChanged += (_, _) => this.CenterDigits ();
    editor.Enter += (_, _) => this.Invalidate ();
    editor.Leave += (_, _) => this.Invalidate ();
    foreach (Control part in editor.Controls)
      if (part is not TextBoxBase)
        part.Paint += this.DrawArrows;
  }

  // UpDownBase lays out the borderless edit at the top of its spinner.
  // Align the edit's text line to the middle of the *whole* field after layout.
  private void CenterDigits ()
  {
    foreach (Control part in this.editor.Controls)
      if (part is TextBoxBase)
        part.Top = Math.Max (0, (this.Height - part.Font.Height + 1) / 2 - this.editor.Top);
  }

  private void DrawArrows (object? sender, PaintEventArgs e)
  {
    var part = (Control)sender!;
    e.Graphics.Clear (PanelColors.Input);
    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
    var scale = this.DeviceDpi / 96F;
    var x = part.Width / 2F;
    var y = part.Height / 2F;
    using var pen = new Pen (PanelColors.Muted, 1.25F * scale) { LineJoin = LineJoin.Round };
    foreach (var sign in new[] { -1, 1 })
      e.Graphics.DrawLines (pen, new PointF[] {
          new (x - 3 * scale, y + sign * 2 * scale), new (x, y + sign * 5 * scale),
          new (x + 3 * scale, y + sign * 2 * scale) });
  }

  protected override void OnLayout (LayoutEventArgs e)
  {
    base.OnLayout (e);
    if (this.editor == null || this.unit == null)
      return;
    var pad = (int)Math.Round (8 * this.DeviceDpi / 96F);
    var h = this.editor.PreferredHeight;
    this.editor.SetBounds (pad, (this.Height - h) / 2, Math.Max (1, this.Width - 5 * pad), h);
    this.unit.SetBounds (this.Width - 3 * pad, 0, 3 * pad, this.Height);
    if (!SystemInformation.HighContrast)
      this.CenterDigits ();
  }

  protected override void OnPaint (PaintEventArgs e)
  {
    base.OnPaint (e);
    if (!SystemInformation.HighContrast)
    {
      var field = this.ClientRectangle;
      field.Width = this.unit.Left;
      PanelColors.Fill (e.Graphics, field, 7 * this.DeviceDpi / 96F, PanelColors.Input, this.ContainsFocus);
    }
  }
}
