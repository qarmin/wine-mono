using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.XPath;
using System.Xml.Xsl;

// Seeded generated cases for non-corlib assemblies (System.Data expressions, XPath, XSLT, DataContract/JSON/XmlSerializer, Regex ops, Linq).
public static class GenB
{
    static ulong s = 0x2545F4914F6CDD1DUL;
    static uint Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (uint)(s >> 16); }
    static int R(int n) { return (int)(Next() % (uint)n); }
    static T Pick<T>(T[] a) { return a[R(a.Length)]; }
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static int n;
    static void Run(string kind, string input, Func<object> f)
    {
        string r;
        try { r = Fmt(f()); } catch (Exception e) { r = "THROW " + Exc(e); }
        Console.Out.Write(kind + "." + (n++).ToString("d5") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }
    static string Exc(Exception e)
    {
        var sb = new StringBuilder();
        for (int d = 0; e != null && d < 4; d++, e = e.InnerException) sb.Append(d > 0 ? " <- " : "").Append(e.GetType().FullName).Append(": ").Append(e.Message.Replace("\r", "").Replace("\n", "|"));
        return sb.ToString();
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + (string)o + "\"";
        if (o is DBNull) return "DBNull";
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

    static readonly string[] ExprTok = { "1", "2", "3.5", "0", "-1", "10", "'a'", "'abc'", "'2020-01-02'", "#2020-01-02#", "#01/02/2020 10:20:30#", "+", "-", "*", "/", "%", " AND ", " OR ", " NOT ", "=", "<>", "<", ">", "<=", ">=", " LIKE ", " IN ", "(", ")", ",", "a", "b", "s", "d", "[a]", "Len(", "Substring(", "IIF(", "IsNull(", "Convert(", "Trim(", "Sum(", "Count(", "Max(", "Avg(", "Min(", "True", "False", "Null", " AS ", "Int32", "String", "Double", "DateTime", "'%a%'", "'a*'", "'_b'", "1,2", "'x','y'", " IS NULL", " IS NOT NULL", "Parent.", "Child.", "1E3", "0x10", "1e", ".5", "'it''s'", "[b c]" };
    static readonly string[] XPTok = { "/", "//", "r", "a", "b", "c", "*", "@id", "@*", "[", "]", "1", "2", "last()", "position()", "count(", ")", "text()", "node()", "..", ".", "::", "child::", "descendant::", "following-sibling::", "preceding::", "ancestor-or-self::", "self::", "=", "!=", "<", ">", " and ", " or ", "|", "+", "-", " div ", " mod ", "'x'", "\"y\"", "string(", "concat(", "substring(", "contains(", "starts-with(", "normalize-space(", "translate(", "sum(", "floor(", "round(", "number(", "boolean(", "not(", "name(", "local-name(", ",", "id(", "lang(", "comment()", "processing-instruction()", "ns:a", "1.5", "NaN", "-1", "$v" };
    const string XDoc = "<r xmlns:ns='urn:x' xml:lang='en-US'><a id='1'>one<b>two</b>three</a><a id='2'><b/><c>3</c><!--cm--><?pi data?></a><a id='x'>  sp  ace </a><ns:a id='n'>9</ns:a><c>4.5</c><c>-2</c>text</r>";
    static readonly string[] XslBody = { "<xsl:value-of select='{0}'/>", "<xsl:for-each select='{0}'><i><xsl:value-of select='.'/></i></xsl:for-each>", "<xsl:if test='{0}'>y</xsl:if>", "<xsl:choose><xsl:when test='{0}'>t</xsl:when><xsl:otherwise>f</xsl:otherwise></xsl:choose>", "<xsl:copy-of select='{0}'/>", "<xsl:apply-templates select='{0}'/>", "<xsl:number value='{0}' format='{1}'/>", "<xsl:for-each select='{0}'><xsl:sort select='.' data-type='{1}' order='descending'/><xsl:value-of select='.'/>,</xsl:for-each>", "<xsl:value-of select='format-number({0}, \"{1}\")'/>" };
    static readonly string[] NumFmts = { "#.##", "0.00", "#,###", "0%", "00", "1", "a", "I", "i", "A", "number", "text", "#,##0.0;(#)", "\u2030", "0.0E0" };
    static readonly string[] RxTok = { "a", "b", "c", "\\d", "\\w", "\\s", ".", "*", "+", "?", "|", "(", ")", "[", "]", "[^", "{2}", "{1,3}", "^", "$", "\\b", "(?:", "(?<n>", "(?=", "(?!", "(?<=", "\\1", "*?", "\\p{L}", "-", "(?i)", "(?m)", "(?s)", "(?x)", "\\A", "\\z", "\\G", "(?>", "\\B", "\\W", "\\D", "\\S", "[a-c]", "$1", "${n}", "$&", "$$", "$`", "$'" };
    static readonly string[] RxIn = { "", "a", "abc", "aaa bbb", "a1b2 c3", "ABC abc", "\u00e9\u00c9 x", "xAx", "a\nb\nc", "a b\tc", "123-456", "aXbXc", "abcabcabc", "  a  " };

    static DataTable MakeTable()
    {
        var t = new DataTable("T");
        t.Columns.Add("a", typeof(int)); t.Columns.Add("b", typeof(double)); t.Columns.Add("s", typeof(string)); t.Columns.Add("d", typeof(DateTime)); t.Columns.Add("b c", typeof(decimal));
        string[] ss = { "abc", "Abc", "a%b", "", null, "x y", "b_c" };
        for (int i = 0; i < 6; i++) t.Rows.Add(i - 2, i * 1.5 - 1, ss[i], new DateTime(2020, 1, 1 + i, 10, 20, 30), (decimal)i / 4);
        t.Rows.Add(DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value);
        return t;
    }

    [DataContract(Namespace = "urn:t")] public class DC { [DataMember(Order = 1)] public int I; [DataMember(Order = 2, EmitDefaultValue = false)] public string S; [DataMember] public DateTime D; [DataMember] public List<double> L; [DataMember] public DC Child; [DataMember] public decimal M; [DataMember] public Guid G; [DataMember] public TimeSpan T; [DataMember] public int? N; [DataMember] public E En; [DataMember] public byte[] B; [DataMember] public Dictionary<string, int> Dict; }
    [DataContract] public enum E { [EnumMember(Value = "first")] A, [EnumMember] B, C }
    public class XS { public int I; public string S; public DateTime D; public List<double> L; public XS Child; public decimal M; [XmlAttribute] public string At; [XmlElement("el")] public int[] Arr; [XmlIgnore] public int Ig; public E2 En; public TimeSpan? Ts; public byte[] B; public double Db; }
    public enum E2 { One, [XmlEnum("two")] Two, Three }
    static readonly string[] StrPool = { "", "a", "<&>", "\"'", "\u00e9", "line\nbreak", "tab\t", "\u0001", "\ud83d\ude00", "  sp  ", "x]]>y", "\u2028" };
    static readonly double[] DblPool = { 0, 1, -1, 0.1, 1e20, 1e-7, 123456789.123456789, double.NaN, double.PositiveInfinity, double.MaxValue, double.Epsilon, -0.0, 1.0 / 3 };

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        for (int i = 0; i < 1500; i++)
        {
            string e = Tok(ExprTok, 7);
            Run("dtcompute", e, () => MakeTable().Compute(e, ""));
            Run("dtcompflt", e, () => MakeTable().Compute("Count(a)", e));
            Run("dtselect", e, () => string.Join(",", MakeTable().Select(e).Select(r => r["a"].ToString()).ToArray()));
            Run("dtexprcol", e, () => { var t = MakeTable(); t.Columns.Add("x", typeof(object), e); return string.Join(",", t.Rows.Cast<DataRow>().Select(r => Fmt(r["x"])).ToArray()); });
            string e2 = Tok(ExprTok, 5);
            Run("dtsort", e2, () => { var t = MakeTable(); var v = new DataView(t); v.Sort = e2; v.RowFilter = e; return v.Count + ":" + string.Join(",", v.Cast<DataRowView>().Select(r => r["a"].ToString()).ToArray()); });
        }
        for (int i = 0; i < 800; i++)
        {
            string xp = Tok(XPTok, 8);
            Run("xpeval", xp, () => { var d = new XPathDocument(new StringReader(XDoc)); var nav = d.CreateNavigator(); var m = new XmlNamespaceManager(nav.NameTable); m.AddNamespace("ns", "urn:x"); var r = nav.Evaluate(nav.Compile(xp)); var it = r as XPathNodeIterator; if (it == null) return r; var o = new List<string>(); while (it.MoveNext()) o.Add(it.Current.NodeType + ":" + it.Current.Name + ":" + it.Current.Value); return string.Join("|", o.ToArray()); });
            Run("xpdom", xp, () => { var d = new XmlDocument(); d.LoadXml(XDoc); var m = new XmlNamespaceManager(d.NameTable); m.AddNamespace("ns", "urn:x"); var l = d.SelectNodes(xp, m); return string.Join("|", l.Cast<XmlNode>().Select(x => x.NodeType + ":" + x.Name + ":" + x.InnerText).ToArray()); });
            Run("xpsel", xp, () => { var d = new XPathDocument(new StringReader(XDoc)); var nav = d.CreateNavigator(); var m = new XmlNamespaceManager(nav.NameTable); m.AddNamespace("ns", "urn:x"); var ex = XPathExpression.Compile(xp, m); return ex.ReturnType + ":" + ex.Expression; });
        }
        for (int i = 0; i < 500; i++)
        {
            string xp = Tok(XPTok, 5); string body = string.Format(Pick(XslBody), xp.Replace("&", "&amp;").Replace("<", "&lt;").Replace("'", "&apos;"), Pick(NumFmts));
            string xsl = "<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform' xmlns:ns='urn:x'><xsl:output method='" + Pick(new[] { "xml", "text", "html" }) + "' indent='" + Pick(new[] { "yes", "no" }) + "' omit-xml-declaration='yes'/><xsl:decimal-format name='x' decimal-separator=','/><xsl:template match='/'><out>" + body + "</out></xsl:template><xsl:template match='a'>[<xsl:value-of select='@id'/>]</xsl:template></xsl:stylesheet>";
            Run("xslt", body, () => { var t = new XslCompiledTransform(); t.Load(XmlReader.Create(new StringReader(xsl))); var sw = new StringWriter(); t.Transform(XmlReader.Create(new StringReader(XDoc)), null, sw); return sw.ToString(); });
            Run("xsltold", body, () => { var t = new XslTransform(); t.Load(XmlReader.Create(new StringReader(xsl)), null, null); var sw = new StringWriter(); t.Transform(new XPathDocument(new StringReader(XDoc)), null, sw, null); return sw.ToString(); });
        }
        for (int i = 0; i < 600; i++)
        {
            var dc = new DC { I = R(100) - 50, S = R(4) == 0 ? null : Pick(StrPool), D = new DateTime(1 + R(3000), 1 + R(12), 1 + R(28), R(24), R(60), R(60), (DateTimeKind)R(3)), L = R(3) == 0 ? null : Enumerable.Range(0, R(4)).Select(_ => Pick(DblPool)).ToList(), M = (decimal)R(100000) / 100, G = new Guid(R(1000), 2, 3, 4, 5, 6, 7, 8, 9, 10, 11), T = TimeSpan.FromTicks(R(100000) * 12345678L - 5000000000L), N = R(2) == 0 ? (int?)null : R(9), En = (E)R(4), B = R(3) == 0 ? null : new byte[R(5)], Dict = R(2) == 0 ? null : new Dictionary<string, int> { { "k" + R(3), R(9) } } };
            if (R(3) == 0) dc.Child = new DC { I = 7, D = DateTime.MinValue, L = new List<double>() };
            string desc = dc.I + "|" + Esc(dc.S ?? "<null>") + "|" + dc.D.Ticks + dc.D.Kind;
            Run("dcser", desc, () => { var ms = new MemoryStream(); new DataContractSerializer(typeof(DC)).WriteObject(ms, dc); return Encoding.UTF8.GetString(ms.ToArray()); });
            Run("dcround", desc, () => { var ser = new DataContractSerializer(typeof(DC)); var ms = new MemoryStream(); ser.WriteObject(ms, dc); ms.Position = 0; var o = (DC)ser.ReadObject(ms); var ms2 = new MemoryStream(); ser.WriteObject(ms2, o); return Encoding.UTF8.GetString(ms2.ToArray()); });
            Run("jsonser", desc, () => { var ms = new MemoryStream(); new DataContractJsonSerializer(typeof(DC)).WriteObject(ms, dc); return Encoding.UTF8.GetString(ms.ToArray()); });
            Run("jsonround", desc, () => { var ser = new DataContractJsonSerializer(typeof(DC)); var ms = new MemoryStream(); ser.WriteObject(ms, dc); ms.Position = 0; var o = (DC)ser.ReadObject(ms); var ms2 = new MemoryStream(); ser.WriteObject(ms2, o); return Encoding.UTF8.GetString(ms2.ToArray()); });
            Run("jsonsett", desc, () => { var ser = new DataContractJsonSerializer(typeof(DC), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true, DateTimeFormat = new DateTimeFormat("yyyy-MM-dd HH:mm:ss.fffK") }); var ms = new MemoryStream(); ser.WriteObject(ms, dc); return Encoding.UTF8.GetString(ms.ToArray()); });
            var xs = new XS { I = dc.I, S = dc.S, D = dc.D, L = dc.L, M = dc.M, At = dc.S, Arr = R(2) == 0 ? null : new[] { 1, 2 }, En = (E2)R(4), Ts = R(2) == 0 ? (TimeSpan?)null : dc.T, B = dc.B, Db = Pick(DblPool) };
            Run("xmlser", desc, () => { var sw = new StringWriter(); new XmlSerializer(typeof(XS)).Serialize(sw, xs); return sw.ToString(); });
            Run("xmlround", desc, () => { var ser = new XmlSerializer(typeof(XS)); var sw = new StringWriter(); ser.Serialize(sw, xs); var o = (XS)ser.Deserialize(new StringReader(sw.ToString())); var sw2 = new StringWriter(); ser.Serialize(sw2, o); return sw2.ToString(); });
        }
        string[] jtok = { "{", "}", "[", "]", ":", ",", "\"I\"", "\"S\"", "\"D\"", "\"L\"", "1", "-1", "1.5", "1e3", "null", "true", "\"x\"", "\"\\u00e9\"", "\"\\/Date(1000)\\/\"", "\"\\/Date(1000+0100)\\/\"", "\"__type\"", "\"\\", "\"En\"", "\"first\"", "\"G\"", "\"00000000-0000-0000-0000-000000000000\"", " ", "\"M\"", "12345678901234567890", "\"T\"", "\"PT1S\"", "\"N\"", "\"B\"" };
        string[] xtok = { "<DC xmlns='urn:t'>", "</DC>", "<I>", "</I>", "<S>", "</S>", "<D>", "</D>", "5", "x", "2020-01-02T03:04:05", "2020-01-02T03:04:05Z", "<L>", "</L>", "<double xmlns='http://schemas.microsoft.com/2003/10/Serialization/Arrays'>", "</double>", "1.5", "NaN", "<En>", "</En>", "first", "B", "<N i:nil='true' xmlns:i='http://www.w3.org/2001/XMLSchema-instance'/>", "<G>", "</G>", "<Unknown/>", "<M>", "</M>", "<T>", "</T>", "PT1S", "P1D", " " };
        for (int i = 0; i < 700; i++)
        {
            string j = Tok(jtok, 9), x = Tok(xtok, 10);
            Run("jsonparse", j, () => { var o = (DC)new DataContractJsonSerializer(typeof(DC)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(j))); return o.I + "|" + o.S + "|" + o.D.Ticks + "|" + o.M + "|" + o.En; });
            Run("jsonreader", j, () => { var r = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(j), new XmlDictionaryReaderQuotas()); var sb = new StringBuilder(); while (r.Read()) sb.Append(r.NodeType + ":" + r.Name + ":" + r.Value + ";"); return sb.ToString(); });
            Run("dcparse", x, () => { var o = (DC)new DataContractSerializer(typeof(DC)).ReadObject(XmlReader.Create(new StringReader(x))); return o.I + "|" + o.S + "|" + o.D.Ticks + "|" + o.M + "|" + o.En + "|" + o.N + "|" + o.G + "|" + o.T; });
        }
        for (int i = 0; i < 1200; i++)
        {
            string p = Tok(RxTok, 7), inp = Pick(RxIn), rep = Tok(RxTok, 3);
            var opt = (RegexOptions)Pick(new[] { 0, 1, 2, 4, 8, 16, 32, 64, 256, 512, 1024, 3, 6 });
            Run("rxreplace", ((int)opt) + "|" + p + "|" + rep + "|" + inp, () => Regex.Replace(inp, p, rep, opt));
            Run("rxsplit", ((int)opt) + "|" + p + "|" + inp, () => Regex.Split(inp, p, opt));
            Run("rxmatches", ((int)opt) + "|" + p + "|" + inp, () => { var o = new List<string>(); var rx = new Regex(p, opt); foreach (Match m in rx.Matches(inp)) { o.Add(m.Index + ":" + m.Length + ":" + string.Join("/", m.Groups.Cast<Group>().Select(g => g.Success + g.Name + g.Index + g.Value).ToArray())); } return string.Join("|", o.ToArray()) + "#" + string.Join(",", rx.GetGroupNames()) + string.Join(",", rx.GetGroupNumbers()) + rx.ToString(); });
            Run("rxesc", p, () => new object[] { Regex.Escape(p), Regex.Unescape(p.Replace("\\", "\\\\").Length > 0 ? p : "a") });
        }
        for (int i = 0; i < 400; i++)
        {
            var xs = Enumerable.Range(0, R(8)).Select(_ => R(10) - 3).ToArray(); var ys = Enumerable.Range(0, R(6)).Select(_ => R(10) - 3).ToArray(); int k = R(5) - 1;
            string d = string.Join(",", xs) + "|" + string.Join(",", ys) + "|" + k;
            Run("linq1", d, () => new object[] { xs.Skip(k).Take(3).ToArray(), xs.GroupBy(v => v % 3).Select(g => g.Key + ":" + string.Join(".", g.ToArray())).ToArray(), xs.Union(ys).ToArray(), xs.Intersect(ys).ToArray(), xs.Except(ys).ToArray(), xs.Zip(ys, (a, b) => a * b).ToArray(), xs.OrderByDescending(v => v % 4).ThenBy(v => v).ToArray(), xs.Distinct().ToArray(), xs.Reverse().ToArray(), xs.ToLookup(v => v & 1).Count });
            Run("linq2", d, () => new object[] { xs.Sum(), xs.Average(), xs.Max(), xs.Min(), xs.First(), xs.Last(), xs.Single(), xs.ElementAt(k), xs.Aggregate((a, b) => a - b) });
            Run("linq3", d, () => new object[] { xs.Join(ys, a => a, b => b, (a, b) => a + "-" + b).ToArray(), xs.GroupJoin(ys, a => a, b => b, (a, g) => a + ":" + g.Count()).ToArray(), xs.SequenceEqual(ys), xs.Contains(k), xs.Any(v => v > k), xs.All(v => v > k), xs.SkipWhile(v => v < k).ToArray(), xs.TakeWhile(v => v < k).ToArray(), xs.DefaultIfEmpty(42).ToArray(), xs.Select((v, ix) => v * ix).ToArray(), xs.AsQueryable().Where(v => v > k).Select(v => v * 2).ToArray(), xs.ToDictionary(v => v).Count });
        }
    }
}
