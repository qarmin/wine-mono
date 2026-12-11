// Instantiates every public concrete Control in System.Windows.Forms, shows it, renders it to PNG and dumps its
// simple-typed properties. Crash/hang safe: one progress line per type (written before the work), resumed by guest-run.cmd.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Gallery
{
    static readonly HashSet<string> Deny = new HashSet<string> { "WebBrowser", "WebBrowserBase", "AxHost", "PrintPreviewControl", "ToolStripDropDownMenu", "ContextMenuStrip", "ToolStripDropDown", "ToolStripOverflow", "NativeWindow", "MdiClient", "Form", "PrintPreviewDialog", "SplitContainer" };
    static readonly HashSet<string> SkipProps = new HashSet<string> { "Handle", "WindowTarget", "Parent", "Container", "Site", "TopLevelControl", "Controls", "ProductName", "ProductVersion", "CompanyName", "DeviceDpi", "FindForm", "ParentForm", "BindingContext", "DataBindings", "Capture", "Focused", "ContainsFocus", "Created", "Visible", "AccessibilityObject", "AccessibleDefaultActionDescription", "ImeMode", "Tag", "DisplayRectangle", "ClientRectangle" };

    static string F(object v)
    {
        if (v == null) return "null";
        if (v is string) return "\"" + ((string)v).Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
        if (v is Color) return ((Color)v).ToArgb().ToString("x8");
        if (v is Font) { var f = (Font)v; return f.Name + "/" + f.SizeInPoints + "/" + f.Style; }
        if (v is double) return ((double)v).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (v is float) return ((float)v).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
    }

    static bool Simple(Type t)
    {
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(Size) || t == typeof(Point) || t == typeof(Rectangle) || t == typeof(Color) || t == typeof(Padding) || t == typeof(Font) || t == typeof(SizeF) || t == typeof(DateTime) || t == typeof(decimal);
    }

    static void Props(Control c, string type, StreamWriter w)
    {
        foreach (PropertyInfo p in c.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            if (p.GetIndexParameters().Length > 0 || !p.CanRead || !Simple(p.PropertyType) || SkipProps.Contains(p.Name)) continue;
            string v;
            try { v = F(p.GetValue(c, null)); } catch (TargetInvocationException e) { v = "THROW " + e.InnerException.GetType().FullName; } catch (Exception e) { v = "THROW " + e.GetType().FullName; }
            w.Write(type + "." + p.Name + "\t" + v + "\n");
        }
        try { w.Write(type + ".#PreferredSize\t" + c.GetPreferredSize(Size.Empty) + "\n"); } catch (Exception e) { w.Write(type + ".#PreferredSize\tTHROW " + e.GetType().FullName + "\n"); }
        try { w.Write(type + ".#Bounds\t" + c.Bounds + "\n"); } catch (Exception) { }
    }

    static string Render(Type t, StreamWriter props)
    {
        Control c = (Control)Activator.CreateInstance(t);
        var host = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), ClientSize = new Size(260, 160), BackColor = Color.White };
        host.Controls.Add(c);
        c.Location = new Point(10, 10);
        Size d = c.Size;
        try { c.Text = "Sample"; } catch (Exception) { }
        if (d.Width < 20 || d.Height < 10) d = new Size(120, 40);
        c.Size = new Size(Math.Min(d.Width, 240), Math.Min(d.Height, 140));
        TryItems(c);
        host.Show();
        for (int i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(30); }
        Props(c, t.Name, props);
        using (var bmp = new Bitmap(host.ClientSize.Width, host.ClientSize.Height))
        {
            host.DrawToBitmap(bmp, new Rectangle(Point.Empty, host.ClientSize));
            bmp.Save("gal_" + t.Name + ".png", ImageFormat.Png);
        }
        host.Close(); host.Dispose();
        return "ok";
    }

    static void TryItems(Control c)
    {
        try
        {
            if (c is ListBox) ((ListBox)c).Items.AddRange(new object[] { "one", "two", "three" });
            else if (c is ComboBox) { ((ComboBox)c).Items.AddRange(new object[] { "one", "two" }); ((ComboBox)c).SelectedIndex = 0; }
            else if (c is TreeView) { var n = ((TreeView)c).Nodes.Add("root"); n.Nodes.Add("child"); n.Expand(); }
            else if (c is ListView) { var lv = (ListView)c; lv.Columns.Add("A", 60); lv.Columns.Add("B", 60); lv.Items.Add(new ListViewItem(new[] { "x", "y" })); }
            else if (c is TabControl) ((TabControl)c).TabPages.Add("page");
            else if (c is ProgressBar) ((ProgressBar)c).Value = 40;
            else if (c is TrackBar) ((TrackBar)c).Value = 3;
            else if (c is NumericUpDown) ((NumericUpDown)c).Value = 7;
            else if (c is DataGridView) { var g = (DataGridView)c; g.Columns.Add("c1", "Col 1"); g.Columns.Add("c2", "Col 2"); g.Rows.Add("a", "b"); }
            else if (c is MenuStrip) ((MenuStrip)c).Items.Add("File");
            else if (c is ToolStrip) ((ToolStrip)c).Items.Add("Tool");
            else if (c is StatusStrip) ((StatusStrip)c).Items.Add("Status");
            else if (c is CheckBox) ((CheckBox)c).Checked = true;
            else if (c is MonthCalendar) ((MonthCalendar)c).SetDate(new DateTime(2024, 2, 29));
            else if (c is DateTimePicker) ((DateTimePicker)c).Value = new DateTime(2024, 2, 29);
        }
        catch (Exception) { }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Types();
    }

    static void Types()
    {
        Type[] all = typeof(Control).Assembly.GetTypes().Where(t => t.IsPublic && !t.IsAbstract && typeof(Control).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null && !Deny.Contains(t.Name) && !t.IsGenericTypeDefinition).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
        string path = "fuzz_gallery.txt";
        int skip = 0;
        if (File.Exists(path))
        {
            var lines = File.ReadAllLines(path, Encoding.ASCII); skip = lines.Length;
            if (skip > 0 && lines[skip - 1].IndexOf('\t') < 0) { lines[skip - 1] += "\tCRASH-OR-HANG"; File.WriteAllLines(path, lines, Encoding.ASCII); }
        }
        using (var w = new StreamWriter(path, true, Encoding.ASCII) { AutoFlush = true, NewLine = "\n" })
        using (var props = new StreamWriter("fuzz_galleryprops.txt", true, Encoding.ASCII) { AutoFlush = true, NewLine = "\n" })
        {
            for (int i = skip; i < all.Length; i++)
            {
                w.Write(all[i].FullName);
                string result = null;
                var th = new Thread(() =>
                {
                    try { result = "\t" + Render(all[i], props); }
                    catch (TargetInvocationException e) { result = "\tTHROW " + e.InnerException.GetType().FullName; }
                    catch (Exception e) { result = "\tTHROW " + e.GetType().FullName; }
                });
                th.SetApartmentState(ApartmentState.STA);
                th.Start();
                if (!th.Join(15000)) { w.Write("\tTIMEOUT\n"); Environment.Exit(3); }
                w.Write(result + "\n");
            }
        }
    }
}
