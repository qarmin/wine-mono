using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Event-order test: every public event of a control (and its form) is logged while a scripted sequence of window messages and property changes runs.
// One line per (control type, scenario): the sequence of event names with consecutive repeats collapsed.
static class WfEvents
{
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static readonly List<string> Log = new List<string>();
    public static void Add(string s) { lock (Log) Log.Add(s); }

    static readonly HashSet<string> Skip = new HashSet<string> { "Paint", "Invalidated", "PaintBackground", "Disposed", "HandleDestroyed", "Layout", "StyleChanged", "SystemColorsChanged", "ChangeUICues", "QueryContinueDrag", "GiveFeedback", "ImeModeChanged", "CursorChanged", "MouseCaptureChanged", "MouseHover", "MouseMove", "MouseEnter", "MouseLeave", "NotifyMessage", "RegionChanged" };
    static string Describe(object a)
    {
        if (a == null) return "";
        var sb = new StringBuilder();
        foreach (var n in new[] { "KeyCode", "KeyValue", "Modifiers", "KeyChar", "Handled", "Button", "Clicks", "X", "Y", "Delta", "Cancel", "Action", "Index", "NewValue", "OldValue", "CloseReason", "ColumnIndex", "RowIndex", "Value", "Node", "Item", "IsSelected", "NewState", "CurrentValue", "TabPageIndex" })
        {
            var p = a.GetType().GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || p.GetIndexParameters().Length > 0) continue;
            try { object v = p.GetValue(a, null); if (v != null && v.GetType().IsEnum) sb.Append(n).Append('=').Append(Convert.ToInt64(v)).Append(',');
                else if (v != null && (v.GetType().IsPrimitive || v is string)) sb.Append(n).Append('=').Append(v).Append(','); } catch { }
        }
        return sb.Length == 0 ? "" : "(" + sb.ToString().TrimEnd(',') + ")";
    }
    public static string DescribeArgs(object[] args) { return args.Length > 1 ? Describe(args[1]) : ""; }

    static void Hook(object target, string prefix)
    {
        foreach (var ev in target.GetType().GetEvents(BindingFlags.Public | BindingFlags.Instance))
        {
            if (Skip.Contains(ev.Name)) continue;
            try
            {
                var invoke = ev.EventHandlerType.GetMethod("Invoke");
                var ps = invoke.GetParameters().Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToArray();
                var arr = Expression.NewArrayInit(typeof(object), ps.Select(p => (Expression)Expression.Convert(p, typeof(object))));
                var body = Expression.Call(typeof(WfEvents).GetMethod("Fire"), Expression.Constant(prefix + ev.Name), arr);
                ev.AddEventHandler(target, Expression.Lambda(ev.EventHandlerType, body, ps).Compile());
            }
            catch (Exception) { }
        }
    }
    public static void Fire(string name, object[] args) { Add(name + DescribeArgs(args)); }

    static string Flush()
    {
        string[] l; lock (Log) { l = Log.ToArray(); Log.Clear(); }
        var sb = new StringBuilder(); string last = null; int rep = 0;
        foreach (var s in l) { if (s == last) { rep++; continue; } if (rep > 0) sb.Append("*").Append(rep + 1); if (last != null) sb.Append(' '); sb.Append(s); last = s; rep = 0; }
        if (rep > 0) sb.Append("*").Append(rep + 1);
        return sb.ToString();
    }
    static void Pump() { for (int i = 0; i < 4; i++) { Application.DoEvents(); Thread.Sleep(5); } }
    static IntPtr LP(int x, int y) { return (IntPtr)((y << 16) | (x & 0xffff)); }

    static void Out(string id, string v) { Console.Out.Write(id + "\t" + v + "\n"); Console.Out.Flush(); }

    static void Scenario(string type, string name, Control c, Form f, Action<Control, Form> act)
    {
        try { Log.Clear(); act(c, f); Pump(); Out("ev." + type + "." + name, Flush()); }
        catch (Exception e) { Out("ev." + type + "." + name, "THROW " + e.GetType().Name + ": " + Flush()); }
    }

    static Control Make(Type t)
    {
        Control c = (Control)Activator.CreateInstance(t);
        if (c is ComboBox) ((ComboBox)c).Items.AddRange(new object[] { "a", "b", "c" });
        if (c is ListBox) ((ListBox)c).Items.AddRange(new object[] { "a", "b", "c" });
        if (c is ListView) { var lv = (ListView)c; lv.Columns.Add("c1"); lv.Items.Add("x"); lv.Items.Add("y"); lv.View = View.Details; }
        if (c is TreeView) { var tv = (TreeView)c; var n = tv.Nodes.Add("n1"); n.Nodes.Add("n2"); tv.Nodes.Add("n3"); }
        if (c is DataGridView) { var g = (DataGridView)c; g.Columns.Add("c1", "c1"); g.Columns.Add("c2", "c2"); g.Rows.Add("a", "b"); g.Rows.Add("c", "d"); }
        if (c is TabControl) { var tc = (TabControl)c; tc.TabPages.Add("t1"); tc.TabPages.Add("t2"); }
        if (c is CheckedListBox) ((CheckedListBox)c).Items.AddRange(new object[] { "a", "b" });
        if (c is MenuStrip) { var ms = (MenuStrip)c; var mi = new ToolStripMenuItem("m"); mi.DropDownItems.Add("s1"); ms.Items.Add(mi); }
        if (c is ToolStrip && !(c is MenuStrip)) ((ToolStrip)c).Items.Add("b1");
        if (c is Button || c is Label || c is CheckBox || c is RadioButton || c is TextBox || c is RichTextBox || c is GroupBox) c.Text = "txt";
        return c;
    }

    static readonly HashSet<string> MouseSafe = new HashSet<string> { "Button", "CheckBox", "RadioButton", "Label", "LinkLabel", "Panel", "GroupBox", "PictureBox", "ProgressBar", "FlowLayoutPanel", "TableLayoutPanel", "UserControl" };
    static void Main()
    {
        var wd = new Thread(() => { Thread.Sleep(240000); Out("ev.WATCHDOG", "timeout"); Environment.Exit(3); }) { IsBackground = true }; wd.Start();
        Application.EnableVisualStyles();
        var types = new[] { typeof(Button), typeof(CheckBox), typeof(RadioButton), typeof(TextBox), typeof(RichTextBox), typeof(ComboBox), typeof(ListBox), typeof(CheckedListBox), typeof(ListView), typeof(TreeView), typeof(DataGridView), typeof(TabControl), typeof(NumericUpDown), typeof(DateTimePicker), typeof(MonthCalendar), typeof(TrackBar), typeof(ProgressBar), typeof(Panel), typeof(GroupBox), typeof(Label), typeof(LinkLabel), typeof(PictureBox), typeof(MaskedTextBox), typeof(MenuStrip), typeof(ToolStrip), typeof(StatusStrip), typeof(DomainUpDown), typeof(HScrollBar), typeof(VScrollBar), typeof(FlowLayoutPanel), typeof(TableLayoutPanel), typeof(UserControl), typeof(SplitContainer), typeof(PropertyGrid), typeof(WebBrowser) };
        foreach (var t in types)
        {
            if (t == typeof(WebBrowser) || t == typeof(PropertyGrid)) continue;
            string tn = t.Name;
            try
            {
                var f = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual, Left = 50, Top = 50 };
                var other = new TextBox { Left = 300, Top = 5 };
                var c = Make(t); c.Left = 5; c.Top = 5; if (c.Width < 50) c.Width = 100;
                if (!(c is MenuStrip || c is StatusStrip || c is ToolStrip)) { c.Width = 200; c.Height = 100; }
                Log.Clear();
                Hook(c, ""); Hook(f, "F."); Hook(other, "O.");
                Scenario(tn, "add", c, f, (cc, ff) => { ff.Controls.Add(cc); ff.Controls.Add(other); });
                Scenario(tn, "show", c, f, (cc, ff) => { ff.Show(); Pump(); });
                Scenario(tn, "text", c, f, (cc, ff) => { cc.Text = "new text"; });
                Scenario(tn, "focus", c, f, (cc, ff) => { cc.Focus(); other.Focus(); cc.Focus(); });
                Scenario(tn, "keys", c, f, (cc, ff) => { cc.Focus(); IntPtr h = cc.Handle; foreach (int k in new[] { 0x41, 0x0D, 0x20, 0x25, 0x27, 0x28, 0x26, 0x09, 0x08, 0x2E }) { SendMessage(h, 0x100, (IntPtr)k, (IntPtr)1); if (k >= 0x41 || k == 0x20 || k == 0x0D) SendMessage(h, 0x102, (IntPtr)(k == 0x41 ? 'a' : k), (IntPtr)1); SendMessage(h, 0x101, (IntPtr)k, (IntPtr)unchecked((int)0xC0000001)); } });
                Scenario(tn, "mouse", c, f, (cc, ff) => { if (!MouseSafe.Contains(tn)) { IntPtr hh = cc.Handle; SendMessage(hh, 0x20A, (IntPtr)(120 << 16), LP(5, 5)); return; } IntPtr h = cc.Handle; int x = Math.Min(cc.Width / 2, 30), y = Math.Min(cc.Height / 2, 10); SendMessage(h, 0x201, (IntPtr)1, LP(x, y)); SendMessage(h, 0x202, IntPtr.Zero, LP(x, y)); SendMessage(h, 0x203, (IntPtr)1, LP(x, y)); SendMessage(h, 0x202, IntPtr.Zero, LP(x, y)); SendMessage(h, 0x204, (IntPtr)2, LP(x, y)); SendMessage(h, 0x205, IntPtr.Zero, LP(x, y)); SendMessage(h, 0x20A, (IntPtr)(120 << 16), LP(x, y)); });
                Scenario(tn, "resize", c, f, (cc, ff) => { cc.Width += 20; cc.Height += 10; cc.Location = new Point(10, 10); ff.Width += 10; });
                Scenario(tn, "enabled", c, f, (cc, ff) => { cc.Enabled = false; cc.Enabled = true; });
                Scenario(tn, "visible", c, f, (cc, ff) => { cc.Visible = false; cc.Visible = true; });
                Scenario(tn, "colors", c, f, (cc, ff) => { cc.BackColor = Color.Red; cc.ForeColor = Color.Blue; cc.Font = new Font("Arial", 12); cc.Dock = DockStyle.Fill; cc.Dock = DockStyle.None; cc.Anchor = AnchorStyles.Left; cc.RightToLeft = RightToLeft.Yes; cc.RightToLeft = RightToLeft.No; cc.TabStop = !cc.TabStop; cc.TabIndex = 3; cc.Tag = 1; cc.Name = "nm"; cc.AllowDrop = true; cc.Cursor = Cursors.Hand; });
                Scenario(tn, "parent", c, f, (cc, ff) => { var p = new Panel(); ff.Controls.Add(p); cc.Parent = p; cc.Parent = ff; ff.Controls.Remove(p); p.Dispose(); });
                Scenario(tn, "hidehandle", c, f, (cc, ff) => { cc.Hide(); cc.Show(); cc.CreateControl(); cc.BringToFront(); cc.SendToBack(); cc.Select(); cc.Update(); cc.Refresh(); cc.Invalidate(); });
                Scenario(tn, "formclose", c, f, (cc, ff) => { ff.WindowState = FormWindowState.Maximized; Pump(); ff.WindowState = FormWindowState.Normal; Pump(); ff.Hide(); Pump(); ff.Show(); Pump(); ff.Close(); });
                Scenario(tn, "dispose", c, f, (cc, ff) => { cc.Dispose(); ff.Dispose(); });
            }
            catch (Exception e) { Out("ev." + tn + ".FAIL", e.GetType().Name + ": " + e.Message.Replace("\n", " ")); }
        }
    }
}
