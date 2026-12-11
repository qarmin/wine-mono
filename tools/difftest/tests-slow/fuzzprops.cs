// Property mutation fuzzer for WinForms controls: for every public concrete Control, every settable simple property and a few
// deterministic values, set the property on a fresh control hosted in a shown form, then record
//   fuzz_props.txt      case<TAB>setter outcome, read-back value, Bounds/ClientSize/PreferredSize   (code side)
//   fuzz_propshash.txt  case<TAB>MD5 of the rendered pixels                                       (pixel side)
// FUZZ_PROPS_FILTER=<substring> restricts the cases, FUZZ_PROPS_PNG=1 also saves props_<n>.png for the selected cases (drill down),
// FUZZ_PROPS_MAX caps the number of cases. Crash/hang safe like the other fuzzers: the case id is written before the work and the
// process is restarted (guest-run.cmd) and resumes after the lines already present in fuzz_props.txt.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class PropFuzz
{
    static readonly HashSet<string> DenyTypes = new HashSet<string> { "WebBrowser", "WebBrowserBase", "AxHost", "PrintPreviewControl", "ToolStripDropDownMenu", "ContextMenuStrip", "ToolStripDropDown", "ToolStripOverflow", "MdiClient", "Form", "PrintPreviewDialog", "SplitContainer", "ToolStripDropDownButton", "WebBrowser", "DataGrid" };
    static readonly HashSet<string> DenyProps = new HashSet<string>
    {
        "Handle", "Parent", "Visible", "Capture", "Focused", "Cursor", "ImeMode", "Tag", "Site", "WindowTarget", "AllowDrop", "UseWaitCursor", "TabIndex", "TabStop", "Name", "AccessibleName",
        "AccessibleDescription", "AccessibleRole", "AccessibleDefaultActionDescription", "Controls", "DataBindings", "Region", "Enabled", "ContextMenu", "ContextMenuStrip", "Location", "Left", "Top", "Right", "Bottom", "Anchor", "Dock",
        "AutoScrollPosition", "ScrollPosition", "SelectedText", "SelectionStart", "SelectionLength", "Multiline", "DesignMode", "Opacity", "Modal", "TopLevel", "ShowInTaskbar", "ShowIcon",
        "Interval", "Enabled", "TextAlign", "ImageIndex", "ImageKey", "BackgroundImage", "Image", "ImageList", "Icon", "DataSource", "DisplayMember", "ValueMember", "DropDownWidth", "MaxLength", "ItemHeight", "TabSize",
    };
    static readonly HashSet<string> CommonTypes = new HashSet<string> { "Button", "Label", "TextBox", "CheckBox", "ListBox", "ComboBox", "Panel", "GroupBox", "TabControl", "ProgressBar", "TreeView", "ListView", "NumericUpDown", "DateTimePicker", "MenuStrip", "StatusStrip", "RadioButton", "RichTextBox", "LinkLabel", "UserControl" };
    static readonly string Filter = Environment.GetEnvironmentVariable("FUZZ_PROPS_FILTER");
    static readonly bool SavePng = Environment.GetEnvironmentVariable("FUZZ_PROPS_PNG") == "1";
    static readonly int Stride = int.Parse(Environment.GetEnvironmentVariable("FUZZ_PROPS_STRIDE") ?? "1");
    static readonly int Max = int.Parse(Environment.GetEnvironmentVariable("FUZZ_PROPS_MAX") ?? "100000");
    static volatile int heartbeat;

    static string F(object v)
    {
        if (v == null) return "null";
        if (v is string) return "\"" + ((string)v).Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t") + "\"";
        if (v is Color) return ((Color)v).ToArgb().ToString("x8");
        if (v is Font) { var f = (Font)v; return f.Name + "/" + f.SizeInPoints + "/" + f.Style; }
        if (v is double) return ((double)v).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (v is float) return ((float)v).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
    }

    static bool Simple(Type t)
    {
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(Size) || t == typeof(Point) || t == typeof(Color) || t == typeof(Padding) || t == typeof(Font) || t == typeof(DateTime);
    }

    static object[] Values(Type t)
    {
        if (t == typeof(bool)) return new object[] { true, false };
        if (t.IsEnum)
        {
            Array vals = Enum.GetValues(t);
            if (t.IsDefined(typeof(FlagsAttribute), false)) return vals.Cast<object>().Distinct().Take(6).ToArray();
            var list = vals.Cast<object>().Distinct().ToList();
            return list.Count <= 6 ? list.ToArray() : new[] { list[0], list[1], list[list.Count / 2], list[list.Count - 1] };
        }
        if (t == typeof(int)) return new object[] { 0, 1, 7, 100, -1 };
        if (t == typeof(string)) return new object[] { "", "Hello", "A much longer text sample that has to wrap or clip somewhere", "&Mn\ttab" };
        if (t == typeof(Color)) return new object[] { Color.Red, Color.Transparent, Color.FromArgb(128, 0, 255, 0) };
        if (t == typeof(Font)) return new object[] { new Font("Arial", 14f, FontStyle.Bold), new Font("Courier New", 8f) };
        if (t == typeof(Size)) return new object[] { new Size(0, 0), new Size(50, 20), new Size(200, 100) };
        if (t == typeof(Point)) return new object[] { new Point(5, 5) };
        if (t == typeof(Padding)) return new object[] { new Padding(0), new Padding(10) };
        if (t == typeof(float)) return new object[] { 0f, 1.5f, 100f };
        if (t == typeof(double)) return new object[] { 0.0, 0.5, 100.0 };
        if (t == typeof(DateTime)) return new object[] { new DateTime(2024, 2, 29), new DateTime(1999, 12, 31) };
        return new object[0];
    }

    static uint Fnv(string s) { uint h = 2166136261; foreach (char ch in s) h = unchecked((h ^ ch) * 16777619); return h; }

    static string Id(object v) { return F(v).Replace("\t", " "); }

    static void Prepare(Control c)
    {
        try { c.Text = "Sample"; } catch (Exception) { }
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
            else if (c is CheckBox) ((CheckBox)c).Checked = true;
            else if (c is MonthCalendar) ((MonthCalendar)c).SetDate(new DateTime(2024, 2, 29));
            else if (c is DateTimePicker) ((DateTimePicker)c).Value = new DateTime(2024, 2, 29);
        }
        catch (Exception) { }
    }

    static void Pump() { for (int i = 0; i < 2; i++) { Application.DoEvents(); Thread.Sleep(4); } }

    static string Hash(Form host, string png)
    {
        using (var bmp = new Bitmap(host.ClientSize.Width, host.ClientSize.Height, PixelFormat.Format32bppArgb))
        {
            host.DrawToBitmap(bmp, new Rectangle(Point.Empty, host.ClientSize));
            if (png != null) bmp.Save(png, ImageFormat.Png);
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var buf = new byte[d.Stride * d.Height];
                System.Runtime.InteropServices.Marshal.Copy(d.Scan0, buf, 0, buf.Length);
                using (var md5 = MD5.Create()) return BitConverter.ToString(md5.ComputeHash(buf)).Replace("-", "").Substring(0, 12);
            }
            finally { bmp.UnlockBits(d); }
        }
    }

    static string State(Control c, PropertyInfo p)
    {
        var sb = new StringBuilder();
        try { sb.Append("v=").Append(F(p.GetValue(c, null))); } catch (Exception e) { sb.Append("v=THROW ").Append((e is TargetInvocationException ? e.InnerException : e).GetType().Name); }
        sb.Append(" b=").Append(c.Bounds).Append(" c=").Append(c.ClientSize);
        try { sb.Append(" p=").Append(c.GetPreferredSize(Size.Empty)); } catch (Exception e) { sb.Append(" p=THROW ").Append(e.GetType().Name); }
        return sb.ToString();
    }

    static void Run(List<KeyValuePair<Type, PropertyInfo>> work, int skip)
    {
        using (var w = new StreamWriter("fuzz_props.txt", true, Encoding.UTF8) { AutoFlush = true, NewLine = "\n" })
        using (var h = new StreamWriter("fuzz_propshash.txt", true, Encoding.UTF8) { AutoFlush = true, NewLine = "\n" })
        {
            int n = 0;
            Form host = null; Type hostType = null;
            foreach (var kv in work)
            {
                Type t = kv.Key; PropertyInfo p = kv.Value;
                if (hostType != t)
                {
                    if (host != null) { host.Close(); host.Dispose(); }
                    host = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), ClientSize = new Size(300, 180), BackColor = Color.White };
                    host.Show(); hostType = t;
                }
                foreach (object v in Values(p.PropertyType))
                {
                    string id = t.Name + "." + p.Name + "=" + Id(v);
                    if (Filter != null && id.IndexOf(Filter, StringComparison.Ordinal) < 0) continue;
                    if (Stride > 1 && Fnv(id) % (uint)Stride != 0) continue;
                    if (++n > Max) return;
                    if (n <= skip) continue;
                    heartbeat++;
                    w.Write(id);
                    Control c;
                    try { c = (Control)Activator.CreateInstance(t); } catch (Exception) { w.Write("\tTHROW ctor\n"); continue; }
                    try { host.Controls.Clear(); host.Controls.Add(c); } catch (Exception) { w.Write("\tTHROW add\n"); continue; }
                    c.Location = new Point(10, 10);
                    Size d = c.Size;
                    Prepare(c);
                    if (d.Width < 20 || d.Height < 10) d = new Size(120, 40);
                    c.Size = new Size(Math.Min(d.Width, 280), Math.Min(d.Height, 160));
                    Pump();
                    string outcome = "set";
                    try { p.SetValue(c, v, null); } catch (TargetInvocationException e) { outcome = "THROW " + e.InnerException.GetType().Name; } catch (Exception e) { outcome = "THROW " + e.GetType().Name; }
                    Pump();
                    string state = State(c, p);
                    w.Write("\t" + outcome + " " + state + "\n");
                    h.Write(id + "\t" + Hash(host, SavePng ? "props_" + System.Text.RegularExpressions.Regex.Replace(id, "[^A-Za-z0-9_.=-]", "_") + ".png" : null) + "\n");
                    try { c.Dispose(); } catch (Exception) { }
                }
            }
            if (host != null) host.Close();
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Type[] types = typeof(Control).Assembly.GetTypes().Where(t => t.IsPublic && !t.IsAbstract && typeof(Control).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null && !DenyTypes.Contains(t.Name) && !t.IsGenericTypeDefinition).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
        var work = new List<KeyValuePair<Type, PropertyInfo>>();
        foreach (Type t in types)
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                if (!p.CanWrite || p.GetSetMethod() == null || p.GetIndexParameters().Length != 0 || !Simple(p.PropertyType) || DenyProps.Contains(p.Name)) continue;
                bool common = p.DeclaringType == typeof(Control) || p.DeclaringType == typeof(ScrollableControl) || p.DeclaringType == typeof(ContainerControl);
                if (common && !CommonTypes.Contains(t.Name)) continue;
                work.Add(new KeyValuePair<Type, PropertyInfo>(t, p));
            }

        int skip = 0;
        if (File.Exists("fuzz_props.txt"))
        {
            var lines = File.ReadAllLines("fuzz_props.txt", Encoding.UTF8); skip = lines.Length;
            if (skip > 0 && lines[skip - 1].IndexOf('\t') < 0) { lines[skip - 1] += "\tCRASH-OR-HANG"; File.WriteAllLines("fuzz_props.txt", lines, Encoding.UTF8); }
        }
        var th = new Thread(() => Run(work, skip));
        th.SetApartmentState(ApartmentState.STA);
        th.Start();
        int last = -1, stalls = 0;
        while (!th.Join(5000))
        {
            if (heartbeat == last) { if (++stalls >= 3) { File.AppendAllText("fuzz_props.txt", "\tTIMEOUT\n"); Environment.Exit(3); } }
            else { stalls = 0; last = heartbeat; }
        }
    }
}
