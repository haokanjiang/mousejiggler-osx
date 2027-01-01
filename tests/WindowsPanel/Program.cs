using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ArkaneSystems.MouseJiggler;

internal static class PanelTest
{
  [STAThread]
  private static void Main (string[] args)
  {
    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo (args[0]);
    Application.SetHighDpiMode (HighDpiMode.SystemAware);
    Application.EnableVisualStyles ();
    Application.SetCompatibleTextRenderingDefault (false);
    Application.SetColorMode (args[1] == "dark" ? SystemColorMode.Dark : SystemColorMode.Classic);
    Directory.CreateDirectory (args[2]);
    using var form = new MainForm (false, false, JiggleMode.Normal, false, 60, 1, true, false);
    form.Show ();
    Application.DoEvents ();
    var panel = form.Controls["controlPanel"]!;
    var toggle = (CheckBox)panel.Controls.Find ("cbJiggling", true)[0];
    var startSize = panel.Size;
    var bounds = toggle.Bounds;
    void Capture (string name)
    {
      Application.DoEvents ();
      using var image = new Bitmap (panel.Width, panel.Height);
      panel.DrawToBitmap (image, panel.ClientRectangle);
      image.Save (Path.Combine (args[2], $"{args[0]}-{args[1]}-{name}.png"), ImageFormat.Png);
      foreach (var fieldName in new[] { "nudPeriod", "nudDistance" })
      {
        var editor = (NumericUpDown)panel.Controls.Find (fieldName, true)[0];
        var spinner = editor.Controls.Cast<Control> ().Single (c => c is not TextBoxBase);
        var field = editor.Parent!;
        var origin = panel.PointToClient (field.PointToScreen (Point.Empty));
        var arrowLeft = panel.PointToClient (spinner.PointToScreen (Point.Empty)).X;
        var background = editor.BackColor.G;

        double InkCenter (int left, int right)
        {
          var rows = Enumerable.Range (origin.Y + 4, field.Height - 8)
              .Where (y => Enumerable.Range (left, right - left)
                  .Any (x => Math.Abs (image.GetPixel (x, y).G - background) > 44)).ToArray ();
          if (rows.Length == 0)
            throw new InvalidOperationException ($"{fieldName}: no visible control content");
          return (rows.First () + rows.Last ()) / 2.0;
        }

        var digits = InkCenter (origin.X + editor.Left, arrowLeft);
        var arrows = InkCenter (arrowLeft, arrowLeft + spinner.Width);
        Console.WriteLine ($"{fieldName}: digits {digits}, arrows {arrows}");
        if (Math.Abs (digits - arrows) > 0.5)
          throw new InvalidOperationException ($"{fieldName}: digits and arrows are misaligned");
      }
      var sample = panel.PointToClient (toggle.PointToScreen (new Point (toggle.Width / 2, toggle.Height / 2)));
      if (image.GetPixel (sample.X, sample.Y).ToArgb () != form.BackColor.ToArgb ())
        throw new InvalidOperationException ("Switch background differs from window");
      if (panel.Size != startSize || toggle.Bounds != bounds)
        throw new InvalidOperationException ("Toggling changed panel layout");
    }
    Capture ("idle");
    ((NumericUpDown)panel.Controls.Find ("nudPeriod", true)[0]).Value = 10800;
    ((NumericUpDown)panel.Controls.Find ("nudDistance", true)[0]).Value = 120;
    ((CheckBox)panel.Controls.Find ("cbRandom", true)[0]).Checked = true;
    toggle.Checked = true;
    Capture ("active");
    if (panel.Controls.Find ("panelBase", true)[0].Controls.OfType<Label> ().Any (label => label.Text.Contains ("1–")))
      throw new InvalidOperationException ("The status should only show the current interval");
    toggle.Checked = false;
    Capture ("stopped");
  }
}
