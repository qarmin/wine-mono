using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

static class Render
{
    static readonly StringBuilder Log = new StringBuilder();
    static void Save(Bitmap b, string name) { b.Save(name + ".png", ImageFormat.Png); b.Dispose(); }

    static void Gdi()
    {
        var bmp = new Bitmap(320, 240, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, 160, 80), Color.Red, Color.Blue, 45f)) g.FillRectangle(br, 5, 5, 150, 70);
            using (var pen = new Pen(Color.Black, 3f) { DashStyle = DashStyle.Dash }) g.DrawEllipse(pen, 170, 5, 140, 70);
            using (var hb = new HatchBrush(HatchStyle.DiagonalCross, Color.Green, Color.Yellow)) g.FillPie(hb, 10, 90, 100, 100, 30, 270);
            using (var path = new GraphicsPath()) { path.AddBezier(120, 190, 150, 90, 200, 230, 300, 100); using (var p = new Pen(Color.Purple, 2f)) g.DrawPath(p, path); }
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var f = new Font("Arial", 14f, FontStyle.Bold)) g.DrawString("Wine Mono 123", f, Brushes.DarkOrange, 120, 200);
            g.ResetTransform(); g.RotateTransform(15f); g.TranslateTransform(40, 100);
            using (var f = new Font("Times New Roman", 12f, FontStyle.Italic)) g.DrawString("rotated zażółć", f, Brushes.Black, 0, 0);
        }
        Save(bmp, "gdi_basic");
        var f2 = new Font("Arial", 12f);
        Log.Append("measure\t").Append(TextRenderer.MeasureText("Hello world", f2)).Append('\n');
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) Log.Append("measurestring\t").Append(g.MeasureString("Hello world", f2)).Append('\n');
        Log.Append("fontheight\t").Append(f2.GetHeight(96f).ToString("F3")).Append('\n');
        Log.Append("families\t").Append(new InstalledFontCollection().Families.Length > 5).Append('\n');
    }

    static void Forms()
    {
        Application.EnableVisualStyles();
        var form = new Form { ClientSize = new Size(420, 300), StartPosition = FormStartPosition.Manual, Location = new Point(10, 10), Text = "t", FormBorderStyle = FormBorderStyle.FixedSingle };
        var btn = new Button { Text = "OK", Location = new Point(10, 10), Size = new Size(90, 28) };
        var chk = new CheckBox { Text = "check", Checked = true, Location = new Point(10, 50), AutoSize = true };
        var rb = new RadioButton { Text = "radio", Checked = true, Location = new Point(10, 80), AutoSize = true };
        var tb = new TextBox { Text = "text box zażółć", Location = new Point(120, 10), Width = 150 };
        var cb = new ComboBox { Location = new Point(120, 50), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList }; cb.Items.AddRange(new object[] { "one", "two" }); cb.SelectedIndex = 1;
        var lb = new ListBox { Location = new Point(120, 90), Size = new Size(150, 60) }; lb.Items.AddRange(new object[] { "a", "b", "c" });
        var pb = new ProgressBar { Location = new Point(10, 110), Width = 100, Value = 60 };
        var gb = new GroupBox { Text = "group", Location = new Point(290, 10), Size = new Size(120, 100) };
        var lv = new ListView { Location = new Point(10, 160), Size = new Size(250, 100), View = View.Details }; lv.Columns.Add("c1", 80); lv.Columns.Add("c2", 80); lv.Items.Add(new ListViewItem(new[] { "x", "y" }));
        var tv = new TreeView { Location = new Point(270, 160), Size = new Size(140, 100) }; tv.Nodes.Add("root").Nodes.Add("child"); tv.ExpandAll();
        var tc = new TabControl { Location = new Point(290, 120), Size = new Size(120, 30) }; tc.TabPages.Add("p1");
        var lbl = new Label { Text = "label", Location = new Point(10, 135), AutoSize = true };
        var dtp = new DateTimePicker { Location = new Point(10, 270), Width = 160, Value = new DateTime(2024, 2, 29), Format = DateTimePickerFormat.Short };
        form.Controls.AddRange(new Control[] { btn, chk, rb, tb, cb, lb, pb, gb, lv, tv, tc, lbl, dtp });
        form.Show();
        for (int i = 0; i < 30; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(50); }
        foreach (Control c in form.Controls) Log.Append("bounds\t").Append(c.GetType().Name).Append('\t').Append(c.Bounds).Append('\n');
        Log.Append("client\t").Append(form.ClientSize).Append("\tborder\t").Append(form.Size - form.ClientSize).Append('\n');
        using (var gg = form.CreateGraphics()) Log.Append("dpi\t").Append(gg.DpiX).Append('\n');
        var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(Point.Empty, form.Size));
        Save(bmp, "winforms_controls");
        Log.Append("sysfont\t").Append(SystemFonts.DefaultFont.Name).Append(' ').Append(SystemFonts.DefaultFont.Size).Append('\n');
        Log.Append("syscolor\t").Append(SystemColors.Control.ToArgb().ToString("x8")).Append(' ').Append(SystemColors.Highlight.ToArgb().ToString("x8")).Append('\n');
        Log.Append("screen\t").Append(Screen.PrimaryScreen.Bounds).Append('\n');
        Log.Append("metrics\t").Append(SystemInformation.CaptionHeight).Append(' ').Append(SystemInformation.VerticalScrollBarWidth).Append(' ').Append(SystemInformation.BorderSize).Append('\n');
    }

    static void Main()
    {
        string[] steps = { "gdi", "forms" };
        foreach (string s in steps)
        {
            try { if (s == "gdi") Gdi(); else Forms(); Log.Append(s).Append("\tok\n"); }
            catch (Exception e) { Log.Append(s).Append("\tTHROW ").Append(e.GetType().FullName).Append('\n'); }
        }
        System.IO.File.WriteAllText("render.txt", Log.ToString(), Encoding.ASCII);
    }
}
