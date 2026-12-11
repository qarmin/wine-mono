using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

// Seeded generated cases, part 5: System.Web (JavaScriptSerializer, encoding, cookies, UI units/colors, HtmlTextWriter), System.Configuration (sections parsed from random XML), DataAnnotations validators.
public static class GenE
{
    static ulong s = 0x2B992DDFA23249D6UL;
    static uint Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (uint)(s >> 16); }
    static int R(int n) { return (int)(Next() % (uint)n); }
    static T Pick<T>(T[] a) { return a[R(a.Length)]; }
    static object W(Func<object> f) { try { return f(); } catch (Exception e) { return "THROW " + e.GetType().Name + ": " + e.Message; } }
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static int n;
    static string Exc(Exception e)
    {
        var sb = new StringBuilder();
        for (int d = 0; e != null && d < 4; d++, e = e.InnerException) sb.Append(d > 0 ? " <- " : "").Append(e.GetType().FullName).Append(": ").Append(e.Message.Replace("\r", "").Replace("\n", "|"));
        return sb.ToString();
    }
    static void Run(string kind, string input, Func<object> f)
    {
        string r;
        ulong save = s;
        try { r = Fmt(f()); } catch (Exception e) { r = "THROW " + Exc(e); }
        s = save * 6364136223846793005UL + 1442695040888963407UL;
        Console.Out.Write(kind + "." + (n++).ToString("d5") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + (string)o + "\"";
        if (o is IDictionary) return "{" + string.Join(",", ((IDictionary)o).Keys.Cast<object>().Select(k => Fmt(k) + ":" + Fmt(((IDictionary)o)[k])).ToArray()) + "}";
        if (o is Array) return "[" + string.Join(",", ((Array)o).Cast<object>().Select(Fmt).ToArray()) + "]";
        if (o is IFormattable) return o.GetType().Name + ":" + ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
        return o.GetType().Name + ":" + o;
    }
    static string Tok(string[] toks, int max)
    {
        var b = new StringBuilder(); int k = 1 + R(max);
        for (int i = 0; i < k; i++) b.Append(Pick(toks));
        return b.ToString();
    }

    static readonly string[] JsTok = { "{", "}", "[", "]", ",", ":", "\"a\"", "\"b\"", "1", "-1", "1.5", "1e3", "-0", "true", "false", "null", "\"\\u00e9\"", "\"\\n\"", "\"\\/Date(1500000000000)\\/\"", "\"\\/Date(0)\\/\"", "\"x\\\"y\"", " ", "\t", "'a'", "NaN", "Infinity", "undefined", "\"\\ud800\"", "99999999999999999999", "0.1", "\"2020-01-02\"", "\"\\/Date(1500000000000+0200)\\/\"", "{\"a\":1}", "[1,2]", "//c\n", "/*c*/", "\"\\x41\"", "\"\\'\"", "0x10", "01", "+1", ".5", "1." };
    static readonly string[] EncTok = { "a", "<", ">", "&", "\"", "'", " ", "é", "\u00a0", "\u2028", "\ud83d\ude00", "\ud800", "\n", "\r", "\t", "\0", "\u007f", "\u0080", "\u00ff", "%", "+", "/", "\\", "=", ";", "?", "#", "<script>", "&amp;", "&lt;", "&#65;", "&#x41;", "&nbsp;", "&eacute;", "&unknown;", "&#xD800;", "&#0;", "&#99999999;", "%41", "%u0041", "%zz", "%", "~", "..", "x" };
    static readonly string[] UnitTok = { "1", "10px", "10PX", "5pt", "3pc", "2cm", "7mm", "1in", "12em", "3ex", "50%", "-1", "1.5", "1,5", "", " ", "abc", "10 px", "1e2px", "10pxx", "px", "0", "0.0001", "99999999", "-0px", "10.5%", "5Px", "+3", "  7  em" };
    static readonly string[] ColTok = { "red", "Red", "#ff0000", "#f00", "ff0000", "#GG0000", "0xFF0000", "rgb(1,2,3)", "transparent", "", " ", "255,0,0", "windowtext", "ActiveBorder", "#12345678", "#fffffffff", "LightGoldenrodYellow", "grey", "nothing", "1", "-1", "16711680", "#abcdef", "#ABCDEF", "#abc", "\tred" };
    static readonly string[] CfgTok = { "<add key='a' value='1'/>", "<add key='b' value='x y'/>", "<remove key='a'/>", "<clear/>", "<add key='a' value='2'/>", "<add key='' value=''/>", "<add/>", "<add key='c'/>", "<!--c-->", "<add key='d' value='&amp;&lt;'/>", "<add name='n' connectionString='Server=x;Database=y' providerName='System.Data.SqlClient'/>", "<add name='n' connectionString='z'/>", "<remove name='n'/>", "<foo/>", "<add key='e' value='é'/>", "<add key='a' value='1' extra='y'/>" };
    static readonly string[] SecTok = { "<appSettings>", "</appSettings>", "<connectionStrings>", "</connectionStrings>", "<appSettings file='x.config'>", "<appSettings configSource='y.config'>", "<system.web><compilation debug='true'/></system.web>", "<system.net><settings><httpWebRequest useUnsafeHeaderParsing='true'/></settings></system.net>", "<runtime/>", "<bad>", "</bad>" };

    class Sub { public int X { get; set; } public string S { get; set; } public List<int> L; }
    class Obj { public int I = 3; public string Str = "a"; public double D = 1.5; public DateTime T = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc); public Sub Child = new Sub { X = 1, S = "q" }; public int[] Arr = { 1, 2 }; public Dictionary<string, object> Dict = new Dictionary<string, object> { { "k", 1 } }; [ScriptIgnore] public int Ignored = 9; private int priv = 5; public int Prop { get { return priv; } set { priv = value; } } public Guid G = Guid.Empty; public decimal M = 1.25m; public TimeSpan Ts = TimeSpan.FromSeconds(5); public char C = 'x'; public byte[] B = { 1, 2 }; public Uri U = new Uri("http://x/y"); public ConsoleColor E = ConsoleColor.Red; public long? N = null; }
    class MyConv : JavaScriptConverter
    {
        public override IEnumerable<Type> SupportedTypes { get { return new[] { typeof(Sub) }; } }
        public override object Deserialize(IDictionary<string, object> d, Type t, JavaScriptSerializer ser) { return new Sub { X = d.ContainsKey("x") ? Convert.ToInt32(d["x"]) : -1 }; }
        public override IDictionary<string, object> Serialize(object o, JavaScriptSerializer ser) { return new Dictionary<string, object> { { "x", ((Sub)o).X } }; }
    }
    class Val { [Required] public string Req { get; set; } [StringLength(5, MinimumLength = 2)] public string Len { get; set; } [Range(1, 10)] public int Rng { get; set; } [RegularExpression("[a-c]+")] public string Rx { get; set; } [EmailAddress] public string Mail { get; set; } [Url] public string Url { get; set; } [Phone] public string Phone { get; set; } [CreditCard] public string Cc { get; set; } [MaxLength(3)] public string Max { get; set; } [MinLength(2)] public string Min { get; set; } [Compare("Req")] public string Cmp { get; set; } [DataType(DataType.Date)] public string DT { get; set; } }

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        for (int i = 0; i < 700; i++)
        {
            string js = Tok(JsTok, 8);
            Run("jsdeser", js, () => { var ser = new JavaScriptSerializer(); return ser.DeserializeObject(js); });
            Run("jsdeser2", js, () => { var ser = new JavaScriptSerializer(); if (R(2) == 0) ser.MaxJsonLength = R(40); if (R(2) == 0) ser.RecursionLimit = 1 + R(4); return ser.Deserialize<Obj>(js); });
            Run("jsdeser3", js, () => { var ser = new JavaScriptSerializer(); ser.RegisterConverters(new[] { new MyConv() }); var o = ser.Deserialize<Dictionary<string, Sub>>(js); return o.Count + ser.Serialize(o); });
            Run("jsdeser4", js, () => { var ser = new JavaScriptSerializer(); return new object[] { ser.Deserialize<List<int>>(js), ser.Deserialize<int[]>(js), ser.Deserialize<string>(js), ser.Deserialize<DateTime>(js), ser.Deserialize<double>(js) }; });
            string t = Tok(EncTok, 6), t2 = Tok(EncTok, 4);
            Run("jsser", t, () => { var ser = new JavaScriptSerializer(); var o = new Obj { Str = t, Dict = new Dictionary<string, object> { { t2, t }, { "n", null }, { "d", new DateTime(1 + R(9999), 1 + R(12), 1 + R(28), 0, 0, 0, (DateTimeKind)R(3)) }, { "arr", new object[] { R(10), t2, R(2) == 0 } }, { "dbl", (R(2000) - 1000) / 7.0 }, { "flt", (float)(R(2000) - 1000) / 7f }, { "dec", (decimal)(R(2000) - 1000) / 7m }, { "big", long.MaxValue - R(5) }, { "u", ulong.MaxValue }, { "nan", R(2) == 0 ? double.NaN : double.PositiveInfinity } } }; return ser.Serialize(o); });
            Run("jsser2", t, () => { var ser = new JavaScriptSerializer(); ser.RegisterConverters(new[] { new MyConv() }); return ser.Serialize(new object[] { new Sub { X = R(9) }, new Dictionary<int, string> { { 1, t } }, new List<Sub>(), (object)null, new Version(1, 2), new Uri("http://a/" + R(5)), new[] { 'a', 'b' }, new StringBuilder("sb"), new Exception("e") }.Take(1 + R(9)).ToArray()); });
            Run("jsser3", t, () => { var ser = new JavaScriptSerializer(new SimpleTypeResolver()); var o = new object[] { new Sub { X = R(9), S = t } }; var j = ser.Serialize(o); return j + "|" + ser.DeserializeObject(j); });
            Run("htmlenc", t, () => new object[] { HttpUtility.HtmlEncode(t), HttpUtility.HtmlDecode(t), HttpUtility.HtmlAttributeEncode(t), HttpUtility.JavaScriptStringEncode(t), HttpUtility.JavaScriptStringEncode(t, true), HttpUtility.UrlEncode(t), HttpUtility.UrlEncode(t, Encoding.GetEncoding("iso-8859-1")), HttpUtility.UrlDecode(t), HttpUtility.UrlPathEncode(t), HttpUtility.UrlEncodeToBytes(t), HttpUtility.UrlEncodeUnicode(t), HttpUtility.UrlDecode(t, Encoding.Unicode), HttpUtility.HtmlDecode(t + t2), HttpUtility.UrlDecode(HttpUtility.UrlEncode(t)) == t });
            Run("httpenc", t, () => { var u = HttpServerUtility_UrlTokenEncode(t); return new object[] { u, Encoding.UTF8.GetString(HttpServerUtility.UrlTokenDecode(u) ?? new byte[0]) }; });
            Run("httpwriter", t, () => { var sw = new StringWriter(); var w = new HtmlTextWriter(sw, R(2) == 0 ? "  " : "\t"); w.RenderBeginTag(Pick(new[] { "div", "span", "table", "p", "br", "input", "x-y" })); w.AddAttribute(Pick(new[] { "id", "class", "style", "onclick" }), t, R(2) == 0); w.AddStyleAttribute(Pick(new[] { "color", "width", "background" }), t2); w.WriteLine(t); w.Write(t2); w.WriteEncodedText(t); w.WriteEncodedUrl(t); w.WriteAttribute("href", t2); w.WriteBeginTag("a"); w.WriteEndTag("a"); w.Indent = R(3); w.WriteLine(t); w.RenderEndTag(); return sw.ToString(); });
            Run("htmlwr2", t, () => { var sw = new StringWriter(); var w = new HtmlTextWriter(sw); w.AddAttribute(HtmlTextWriterAttribute.Id, t); w.AddAttribute(HtmlTextWriterAttribute.Class, t2); w.AddStyleAttribute(HtmlTextWriterStyle.Color, t); w.AddStyleAttribute(HtmlTextWriterStyle.Width, t2); w.RenderBeginTag((HtmlTextWriterTag)R(95)); w.Write(t); w.RenderEndTag(); w.WriteLine(); return sw.ToString() + w.InnerWriter.GetType().Name; });
            string un = Pick(UnitTok);
            Run("unit", un, () => { var u = Unit.Parse(un, R(2) == 0 ? CultureInfo.InvariantCulture : new CultureInfo("de-DE")); return new object[] { u.ToString(), u.Value, u.Type, u.IsEmpty, u.ToString(CultureInfo.InvariantCulture), Unit.Percentage(u.Value).ToString(), u == Unit.Parse(un), u.GetHashCode() == Unit.Parse(un).GetHashCode() }; });
            Run("unitconv", un, () => { var c = TypeDescriptor.GetConverter(typeof(Unit)); var u = (Unit)c.ConvertFromInvariantString(un); return new object[] { u, c.ConvertToInvariantString(u), c.ConvertFrom(null, new CultureInfo("de-DE"), un), c.CanConvertFrom(typeof(string)), c.CanConvertTo(typeof(double)) }; });
            Run("unitops", un, () => { var u = new Unit(R(1000) / 7.0, (UnitType)(1 + R(8))); return new object[] { u.ToString(), Unit.Pixel(R(50)).ToString(), Unit.Point(R(50)).ToString(), new Unit(R(50)).ToString(), new Unit(un).ToString() }; });
            string cl = Pick(ColTok);
            Run("webcolor", cl, () => { var c = TypeDescriptor.GetConverter(typeof(System.Drawing.Color)); var wc = new WebColorConverter(); var v = (System.Drawing.Color)wc.ConvertFromInvariantString(cl); return new object[] { v.ToString(), v.ToArgb(), wc.ConvertToInvariantString(v), wc.ConvertTo(null, CultureInfo.InvariantCulture, v, typeof(string)), System.Drawing.ColorTranslator.ToHtml(v), System.Drawing.ColorTranslator.FromHtml(cl).ToArgb() }; });
            Run("coltrans", cl, () => new object[] { System.Drawing.ColorTranslator.FromHtml(cl), System.Drawing.ColorTranslator.ToHtml(System.Drawing.Color.FromArgb(R(256), R(256), R(256), R(256))), System.Drawing.ColorTranslator.ToHtml(System.Drawing.SystemColors.Control), System.Drawing.ColorTranslator.ToOle(System.Drawing.Color.FromArgb(R(1 << 24))), System.Drawing.ColorTranslator.ToWin32(System.Drawing.Color.FromName(cl)), System.Drawing.ColorTranslator.FromOle(R(1 << 24)) });
            Run("cookie", t, () => { var c = new HttpCookie(t, t2); c.Expires = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc); c.Domain = t; c.Path = t2; c.Values["k"] = t; c.Values["j"] = t2; c.Secure = R(2) == 0; c.HttpOnly = R(2) == 0; return new object[] { c.Name, c.Value, c.HasKeys, c.Values.Count, c.Domain, c.Path, c.Expires, c.Secure, c.HttpOnly, c.Values.ToString(), c["k"] }; });
            Run("cookiecoll", t, () => { var cc = new HttpCookieCollection(); cc.Add(new HttpCookie("a", t)); cc.Set(new HttpCookie("a", t2)); cc.Add(new HttpCookie("b")); cc["c"].Value = t; return new object[] { cc.Count, string.Join(",", cc.AllKeys), cc["a"].Value, cc.Get(1).Value, cc[2].Name, cc.Get("zz") }; });
            Run("virtpath", t, () => { string p = Pick(new[] { "~/a/b", "/a/b/../c", "~", "a/b", "~/", "/", "~/a/../..", "//x", "~/a b", "/a/./b", "~\\a", "~/a?b", "/a/b/", "http://x/y", "" , "~/a//b" }); string q = Pick(new[] { "~/a/b", "/a/b/../c", "../x", "c", "/", "~/x/", "", "x/../../y", ".", "~" }); return new object[] { "P=" + p + " Q=" + q, W(() => VirtualPathUtility.IsAppRelative(p)), W(() => VirtualPathUtility.IsAbsolute(p)), W(() => VirtualPathUtility.GetFileName(p)), W(() => VirtualPathUtility.GetExtension(p)), W(() => VirtualPathUtility.GetDirectory(p)), W(() => VirtualPathUtility.RemoveTrailingSlash(p)), W(() => VirtualPathUtility.AppendTrailingSlash(p)), W(() => VirtualPathUtility.Combine(p, q)), W(() => VirtualPathUtility.ToAbsolute(p, "/app")), W(() => VirtualPathUtility.ToAppRelative(p, "/app")), W(() => VirtualPathUtility.MakeRelative(p, q)) }; });
            Run("virtpath2", t, () => { string p = Pick(new[] { "~/a/b", "/a/b/../c", "~", "a/b", "/app/x", "/App/x/y" }); return new object[] { "P=" + p, W(() => VirtualPathUtility.ToAbsolute(p)), W(() => VirtualPathUtility.ToAppRelative(p)), W(() => VirtualPathUtility.GetDirectory(p)), W(() => VirtualPathUtility.Combine(p, p)) }; });
            Run("mime", t, () => MimeMapping.GetMimeMapping(Pick(new[] { "a.txt", "a.HTML", "a.unknownext", "a", "a.", ".css", "a.js", "x/y.json", "a.svg", "a.woff2", "a.png", "a.zip", "a.docx", "a.mp4", "a.webp", "a.ico", "a.exe", "a.TXT.bak", "C:\\x\\a.pdf", "a.xml", "a.wasm", "a.heic", "a.map", "a.rar" })));
            Run("httputil2", t, () => new object[] { HttpUtility.ParseQueryString(t).ToString(), HttpUtility.ParseQueryString(t, Encoding.Unicode).Count, HttpUtility.HtmlEncode((object)null), HttpUtility.UrlDecodeToBytes(t), HttpUtility.UrlDecodeToBytes(Encoding.UTF8.GetBytes(t), 0, t.Length) });
            Run("httputil3", t, () => { var sw = new StringWriter(); HttpUtility.HtmlEncode(t, sw); HttpUtility.HtmlDecode(t, sw); return sw.ToString(); });
            Run("annot", t, () => { var v = new Val { Req = R(3) == 0 ? null : t, Len = Pick(new[] { "", "a", "abc", "abcdefg", null }), Rng = R(14) - 2, Rx = Pick(new[] { "abc", "xyz", "", null }), Mail = Pick(new[] { "a@b.c", "a@", "@", "x y@z.com", "a@b", null, "a.b@c.d.e" }), Url = Pick(new[] { "http://x.y", "ftp://a", "x", "https://", "HTTP://X", null }), Phone = Pick(new[] { "123", "+48 123-456", "abc", "(1) 2", "ext 5", null }), Cc = Pick(new[] { "4111 1111 1111 1111", "4111111111111112", "abc", "0", null }), Max = Pick(new[] { "ab", "abcd", "", null }), Min = Pick(new[] { "a", "ab", "", null }), Cmp = Pick(new[] { t, "x", null }), DT = "2020" }; var res = new List<ValidationResult>(); bool ok = Validator.TryValidateObject(v, new ValidationContext(v, null, null), res, true); return ok + "|" + string.Join("|", res.Select(r => r.ErrorMessage + "@" + string.Join(",", r.MemberNames.ToArray())).ToArray()); });
            Run("annot2", t, () => { var attrs = new ValidationAttribute[] { new RequiredAttribute { AllowEmptyStrings = R(2) == 0 }, new StringLengthAttribute(R(5)) { MinimumLength = R(3) }, new RangeAttribute(R(5), 5 + R(5)), new RangeAttribute(typeof(DateTime), "2020-01-01", "2021-01-01"), new RegularExpressionAttribute("[a-c]+"), new MaxLengthAttribute(R(4)), new MinLengthAttribute(R(4)), new EmailAddressAttribute(), new UrlAttribute(), new PhoneAttribute(), new CreditCardAttribute(), new FileExtensionsAttribute() }; var a = attrs[R(attrs.Length)]; object val = Pick(new object[] { t, t2, R(12), null, "", 3.5, new DateTime(2020, 6, 1), new[] { 1, 2, 3 }, "2020-06-01", "abc" }); string msg; try { msg = a.IsValid(val) + ""; } catch (Exception e) { msg = e.GetType().Name + ":" + e.Message; } return msg + "|" + a.FormatErrorMessage("Nm"); });
            Run("annot3", t, () => { var o = new Val { Req = t }; var ctx = new ValidationContext(o, null, null) { MemberName = "Len", DisplayName = t2 }; try { Validator.ValidateProperty(Pick(new[] { "", "a", "abcdefgh", null }), ctx); return "ok"; } catch (ValidationException e) { return e.Message + "|" + e.ValidationResult.ErrorMessage + "|" + e.ValidationAttribute.GetType().Name; } });
        }
        for (int i = 0; i < 300; i++)
        {
            string body = Tok(CfgTok, 5);
            string sect = Pick(new[] { "appSettings", "connectionStrings" });
            string xml = "<?xml version='1.0'?><configuration><" + sect + (R(4) == 0 ? " file='nofile.config'" : "") + (R(8) == 0 ? " configSource='nosrc.config'" : "") + ">" + body + "</" + sect + "></configuration>";
            Run("cfg", xml, () =>
            {
                string p = Path.Combine(Path.GetTempPath(), "genecfg" + n + ".config");
                File.WriteAllText(p, xml);
                try
                {
                    var cfg = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = p }, ConfigurationUserLevel.None);
                    var sb = new StringBuilder();
                    sb.Append(cfg.AppSettings.Settings.Count + ":" + string.Join(",", cfg.AppSettings.Settings.AllKeys.Select(k => k + "=" + cfg.AppSettings.Settings[k].Value).ToArray()));
                    sb.Append("|" + cfg.ConnectionStrings.ConnectionStrings.Count + ":" + string.Join(",", cfg.ConnectionStrings.ConnectionStrings.Cast<ConnectionStringSettings>().Select(c => c.Name + "=" + c.ConnectionString + "/" + c.ProviderName).ToArray()));
                    sb.Append("|" + cfg.AppSettings.SectionInformation.Name + cfg.HasFile + cfg.Sections.Count);
                    return sb.ToString();
                }
                finally { File.Delete(p); }
            });
            string sx = "<?xml version='1.0'?><configuration>" + Tok(SecTok, 4) + "</configuration>";
            Run("cfg2", sx, () =>
            {
                string p = Path.Combine(Path.GetTempPath(), "genecfg2" + n + ".config");
                File.WriteAllText(p, sx);
                try
                {
                    var cfg = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = p }, ConfigurationUserLevel.None);
                    return new object[] { cfg.Sections.Count, cfg.AppSettings.Settings.Count, cfg.ConnectionStrings.ConnectionStrings.Count, string.Join(",", cfg.Sections.Cast<ConfigurationSection>().Select(x => x.SectionInformation.Name + x.SectionInformation.IsDeclared).ToArray()), cfg.AppSettings.SectionInformation.IsLocked, cfg.FilePath == p };
                }
                finally { File.Delete(p); }
            });
        }
    }
    static string HttpServerUtility_UrlTokenEncode(string t) { return HttpServerUtility.UrlTokenEncode(Encoding.UTF8.GetBytes(t)); }
}
