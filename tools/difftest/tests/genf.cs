using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

// Seeded generated cases, part 6: System.Web.UI controls rendered to HTML with random simple properties (no HttpContext).
public static class GenF
{
    static ulong s = 0x9E3779B97F4A7C15UL;
    static uint Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (uint)(s >> 16); }
    static int R(int n) { return (int)(Next() % (uint)n); }
    static T Pick<T>(T[] a) { return a[R(a.Length)]; }
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static string Exc(Exception e)
    {
        var sb = new StringBuilder(); var e0 = e;
        for (int d = 0; e != null && d < 3; d++, e = e.InnerException) sb.Append(d > 0 ? " <- " : "").Append(e.GetType().FullName).Append(": ").Append(e.Message.Replace("\r", "").Replace("\n", "|"));
        if (e0 is NullReferenceException) { var st = e0.StackTrace.Split('\n'); for (int i = 0; i < st.Length && i < 14; i++) sb.Append(" @ ").Append(System.Text.RegularExpressions.Regex.Replace(st[i].Trim(), @"\(.*?\)", "()")); }
        return sb.ToString();
    }
    static string[] Strs = { "", "a", "x y", "<b>", "&amp;", "\"q\"", "'s'", "\u00e9", "10", "red", "#ff0000", "10px", "50%", "http://x/y?a=1&b=2", "~/a/b", "a b", "1.5", "-1", "true", "javascript:alert(1)", "\u00a0", "\u00e4\u2028", "A\r\nB" };

    static object Val(Type t)
    {
        if (t == typeof(string)) return Pick(Strs);
        if (t == typeof(bool)) return R(2) == 0;
        if (t == typeof(int)) return Pick(new[] { -1, 0, 1, 2, 5, 100, 1000 });
        if (t == typeof(double)) return Pick(new[] { 0.0, 1.5, -2.0, 100.0 });
        if (t == typeof(Color)) return Pick(new[] { Color.Red, Color.Empty, Color.FromArgb(1, 2, 3), Color.FromArgb(128, 10, 20, 30), Color.Transparent, SystemColors.Control });
        if (t == typeof(Unit)) return Pick(new[] { Unit.Empty, Unit.Pixel(10), Unit.Percentage(50), Unit.Point(3), Unit.Parse("2em"), Unit.Pixel(0) });
        if (t.IsEnum) { var v = Enum.GetValues(t); return v.Length == 0 ? null : v.GetValue(R(v.Length)); }
        if (t == typeof(FontUnit)) return Pick(new[] { FontUnit.Empty, FontUnit.Large, FontUnit.Point(12), new FontUnit(8.5) });
        return null;
    }
    static int GetHashCode32(this string x) { int h = 17; foreach (char c in x) h = h * 31 + c; return h; }
    static bool Simple(Type t) { return t == typeof(string) || t == typeof(bool) || t == typeof(int) || t == typeof(double) || t == typeof(Color) || t == typeof(Unit) || t.IsEnum; }

    static string Render(Control c)
    {
        var sw = new StringWriter();
        var w = new HtmlTextWriter(sw, "  ");
        c.RenderControl(w);
        w.Flush();
        return sw.ToString();
    }
    static int n; static string cur = "";
    static void Emit(string kind, string input, Func<string> f)
    {
        string r;
        ulong save = s;
        try { r = f(); } catch (Exception e) { r = "THROW " + Exc(e); }
        s = save * 6364136223846793005UL + 1442695040888963407UL;
        Console.Out.Write(kind + "." + cur + "." + (n++).ToString("d3") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }

    static List<Type> Types()
    {
        var l = new List<Type>();
        foreach (var asm in new[] { typeof(WebControl).Assembly })
            foreach (var t in asm.GetExportedTypes().OrderBy(x => x.FullName, StringComparer.Ordinal))
            {
                if (t.IsAbstract || t.IsGenericTypeDefinition || !typeof(Control).IsAssignableFrom(t)) continue;
                if (t.Namespace != "System.Web.UI.WebControls" && t.Namespace != "System.Web.UI.HtmlControls") continue;
                if (t.GetConstructor(Type.EmptyTypes) == null) continue;
                l.Add(t);
            }
        return l;
    }

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        var req = new HttpRequest("default.aspx", "http://localhost/default.aspx", "");
        req.Browser = new HttpBrowserCapabilities { Capabilities = new Hashtable { { "browser", "IE" }, { "tables", "true" }, { "javascript", "true" }, { "ecmascriptversion", "3.0" }, { "w3cdomversion", "1.0" }, { "supportsCss", "true" } } };
        HttpContext.Current = new HttpContext(req, new HttpResponse(new StringWriter()));
        var types = Types();
        Console.Out.Write("types.0\t" + types.Count + "\n");
        foreach (var t in types)
        {
            cur = t.Name; n = 0;
            s = 0x9E3779B97F4A7C15UL ^ ((ulong)(uint)t.FullName.GetHashCode32() * 0x9E3779B1UL);
            var props = t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite && p.GetIndexParameters().Length == 0 && Simple(p.PropertyType) && p.DeclaringType != typeof(Control) || (p.Name == "ID" && p.CanWrite)).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
            Emit("render0", t.FullName, () => Render((Control)Activator.CreateInstance(t)));
            Emit("render1", t.FullName, () => { var c = (Control)Activator.CreateInstance(t); c.ID = "id1"; return Render(c); });
            for (int i = 0; i < 25; i++)
            {
                var pickN = 1 + R(4);
                var picks = Enumerable.Range(0, pickN).Select(_ => props.Length == 0 ? null : props[R(props.Length)]).Where(p => p != null).ToArray();
                var vals = picks.Select(p => Val(p.PropertyType)).ToArray();
                string desc = string.Join(";", picks.Select((p, k) => p.Name + "=" + (vals[k] ?? "null")).ToArray());
                Emit("props", t.Name + ":" + desc, () =>
                {
                    var c = (Control)Activator.CreateInstance(t);
                    var sb = new StringBuilder();
                    for (int k = 0; k < picks.Length; k++)
                    {
                        try { picks[k].SetValue(c, vals[k], null); }
                        catch (TargetInvocationException e) { sb.Append("[set " + picks[k].Name + ": " + Exc(e.InnerException) + "]"); }
                        catch (Exception e) { sb.Append("[set " + picks[k].Name + ": " + Exc(e) + "]"); }
                    }
                    return sb + Render(c);
                });
            }
        }
        cur = "gen"; n = 0; s = 0x9E3779B97F4A7C15UL;
        for (int i = 0; i < 400; i++)
        {
            string txt = Pick(Strs);
            Emit("label", txt, () => { var l = new Label { Text = txt, CssClass = Pick(Strs), ToolTip = Pick(Strs), BackColor = (Color)Val(typeof(Color)), ForeColor = (Color)Val(typeof(Color)), BorderStyle = (BorderStyle)R(10), BorderWidth = (Unit)Val(typeof(Unit)), Width = (Unit)Val(typeof(Unit)), Height = (Unit)Val(typeof(Unit)), Visible = R(8) != 0, Enabled = R(4) != 0 }; l.Font.Bold = R(2) == 0; l.Font.Italic = R(2) == 0; l.Font.Size = (FontUnit)Val(typeof(FontUnit)); l.Font.Name = Pick(new[] { "Arial", "Times New Roman", "a,b", "", "Verdana, sans-serif" }); l.Font.Underline = R(2) == 0; l.Font.Strikeout = R(2) == 0; l.Style["x-y"] = Pick(Strs); l.Attributes["data-a"] = Pick(Strs); return Render(l); });
            Emit("table", txt, () => { var t = new Table { CellPadding = R(5) - 1, CellSpacing = R(5) - 1, GridLines = (GridLines)R(4), HorizontalAlign = (HorizontalAlign)R(5), BackImageUrl = Pick(Strs), Caption = Pick(Strs), CaptionAlign = (TableCaptionAlign)R(5) }; for (int r = 0; r < 1 + R(3); r++) { var row = new TableRow { VerticalAlign = (VerticalAlign)R(4), HorizontalAlign = (HorizontalAlign)R(5), TableSection = (TableRowSection)R(3) }; for (int c = 0; c < 1 + R(3); c++) row.Cells.Add(new TableCell { Text = Pick(Strs), ColumnSpan = R(3), RowSpan = R(3), Wrap = R(2) == 0, HorizontalAlign = (HorizontalAlign)R(5), VerticalAlign = (VerticalAlign)R(4), AssociatedHeaderCellID = new[] { Pick(Strs) } }); t.Rows.Add(row); } return Render(t); });
            Emit("textbox", txt, () => { var t = new TextBox { Text = txt, TextMode = (TextBoxMode)R(10), MaxLength = R(5), Columns = R(5), Rows = R(5), ReadOnly = R(2) == 0, AutoCompleteType = (AutoCompleteType)R(10), AutoPostBack = R(2) == 0, ValidationGroup = Pick(Strs), Wrap = R(2) == 0, TabIndex = (short)R(5), AccessKey = Pick(new[] { "", "a", "ab" }), CausesValidation = R(2) == 0 }; return Render(t); });
            Emit("button", txt, () => { Control b = Pick(new Func<Control>[] { () => new Button { Text = txt, CommandName = Pick(Strs), CommandArgument = Pick(Strs), OnClientClick = Pick(Strs), UseSubmitBehavior = R(2) == 0, PostBackUrl = Pick(Strs) }, () => new LinkButton { Text = txt, CommandName = Pick(Strs), OnClientClick = Pick(Strs) }, () => new ImageButton { ImageUrl = Pick(Strs), AlternateText = txt, ImageAlign = (ImageAlign)R(10) }, () => new HyperLink { Text = txt, NavigateUrl = Pick(Strs), Target = Pick(Strs), ImageUrl = Pick(Strs) }, () => new CheckBox { Text = txt, Checked = R(2) == 0, TextAlign = (TextAlign)R(2), InputAttributes = { ["x"] = "y" } }, () => new RadioButton { Text = txt, GroupName = Pick(Strs), Checked = R(2) == 0 }, () => new System.Web.UI.WebControls.Image { ImageUrl = Pick(Strs), AlternateText = txt, GenerateEmptyAlternateText = R(2) == 0, ImageAlign = (ImageAlign)R(10), DescriptionUrl = Pick(Strs) } })(); return Render(b); });
            Emit("list", txt, () => { ListControl l = Pick(new Func<ListControl>[] { () => new DropDownList(), () => new ListBox { Rows = R(5), SelectionMode = (ListSelectionMode)R(2) }, () => new RadioButtonList { RepeatColumns = R(4), RepeatDirection = (RepeatDirection)R(2), RepeatLayout = (RepeatLayout)R(4), CellPadding = R(3), CellSpacing = R(3), TextAlign = (TextAlign)R(2) }, () => new CheckBoxList { RepeatColumns = R(4), RepeatDirection = (RepeatDirection)R(2), RepeatLayout = (RepeatLayout)R(4) }, () => new BulletedList { BulletStyle = (BulletStyle)R(8), DisplayMode = (BulletedListDisplayMode)R(3), FirstBulletNumber = R(5), Target = Pick(Strs) } })(); for (int k = 0; k < R(4); k++) l.Items.Add(new ListItem(Pick(Strs), Pick(Strs)) { Selected = R(3) == 0, Enabled = R(4) != 0 }); l.SelectedIndex = R(4) - 1 < l.Items.Count ? R(4) - 1 : -1; return Render(l); });
            Emit("panel", txt, () => { var p = new Panel { DefaultButton = Pick(Strs), GroupingText = Pick(Strs), Direction = (ContentDirection)R(3), HorizontalAlign = (HorizontalAlign)R(5), ScrollBars = (ScrollBars)R(5), Wrap = R(2) == 0, BackImageUrl = Pick(Strs) }; p.Controls.Add(new LiteralControl(txt)); p.Controls.Add(new Literal { Text = Pick(Strs), Mode = (LiteralMode)R(3) }); p.Controls.Add(new Label { Text = Pick(Strs) }); return Render(p); });
            Emit("html", txt, () => { HtmlControl h = Pick(new Func<HtmlControl>[] { () => new HtmlAnchor { HRef = Pick(Strs), Title = Pick(Strs), Target = Pick(Strs), Name = Pick(Strs), InnerText = txt }, () => new HtmlInputText { Value = txt, MaxLength = R(5), Size = R(5) }, () => new HtmlInputCheckBox { Checked = R(2) == 0, Value = txt }, () => new HtmlInputButton(Pick(new[] { "button", "submit", "reset" })) { Value = txt }, () => new HtmlImage { Src = Pick(Strs), Alt = txt, Border = R(3), Width = R(5), Height = R(5), Align = Pick(new[] { "", "left" }) }, () => new HtmlTable { Border = R(3), CellPadding = R(3), CellSpacing = R(3), Align = Pick(Strs), BgColor = Pick(Strs), BorderColor = Pick(Strs), Height = Pick(Strs), Width = Pick(Strs) }, () => new HtmlGenericControl("span") { InnerHtml = txt }, () => new HtmlSelect { Multiple = R(2) == 0, Size = R(5) }, () => new HtmlTextArea { Value = txt, Rows = R(4), Cols = R(4) }, () => new HtmlForm { Method = Pick(new[] { "get", "post" }), Action = Pick(Strs), Enctype = Pick(Strs), Target = Pick(Strs) }, () => new HtmlMeta { Name = Pick(Strs), Content = Pick(Strs), HttpEquiv = Pick(Strs) }, () => new HtmlLink { Href = Pick(Strs) }, () => new HtmlTitle { Text = txt }, () => new HtmlInputHidden { Value = txt }, () => new HtmlInputRadioButton { Value = txt, Name = Pick(Strs), Checked = R(2) == 0 } })(); h.Attributes["a"] = Pick(Strs); h.Style["color"] = Pick(Strs); h.Disabled = R(3) == 0; if (R(2) == 0) h.ID = "hid"; return Render(h); });
            Emit("style", txt, () => { var st = new TableItemStyle { BackColor = (Color)Val(typeof(Color)), ForeColor = (Color)Val(typeof(Color)), BorderColor = (Color)Val(typeof(Color)), BorderStyle = (BorderStyle)R(10), BorderWidth = (Unit)Val(typeof(Unit)), CssClass = Pick(Strs), Width = (Unit)Val(typeof(Unit)), Height = (Unit)Val(typeof(Unit)), HorizontalAlign = (HorizontalAlign)R(5), VerticalAlign = (VerticalAlign)R(4), Wrap = R(2) == 0 }; st.Font.Bold = R(2) == 0; st.Font.Size = (FontUnit)Val(typeof(FontUnit)); st.Font.Names = new[] { Pick(Strs), "x" }; var w = new HtmlTextWriter(new StringWriter()); var sw = (StringWriter)w.InnerWriter; st.AddAttributesToRender(w); w.RenderBeginTag("td"); w.RenderEndTag(); return sw.ToString() + "|" + st.IsEmpty + "|" + st.RegisteredCssClass; });
            Emit("fontinfo", txt, () => { var fi = new FontInfo_Helper().Run(R(100)); return fi; });
            Emit("unitconv", txt, () => { string v = Pick(new[] { "10px", "5", "50%", "1.5em", "bad", "", "3ex", "2in", "7mm", "1cm", "4pc", "6pt", "-1px" }); var u = Unit.Parse(v, CultureInfo.InvariantCulture); return u + "|" + u.Type + "|" + u.Value + "|" + FontUnit.Parse(v, CultureInfo.InvariantCulture); });
        }
    }
    class FontInfo_Helper
    {
        public string Run(int seed) { var l = new Label(); l.Font.Name = Pick(new[] { "Arial", "a,b", "" , "A B"}); l.Font.Names = new[] { "x", "y z" }; l.Font.Size = FontUnit.Point(seed % 20); l.Font.Overline = seed % 2 == 0; l.Font.Bold = seed % 3 == 0; return Render(l) + l.Font.ToString() + l.Font.Name + string.Join("/", l.Font.Names) + l.Font.Size; }
    }
}
