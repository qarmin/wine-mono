using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using System.Xml.XPath;
using System.Web;
using System.IO;

// Seeded generated cases: random-but-deterministic inputs for parse/format/compare APIs across cultures.
// Output: one "id<TAB>result" line per case; exceptions are recorded as type and message.
static class Gen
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
    static int n;
    static void Run(string kind, string input, Func<object> f)
    {
        string r;
        try { r = Fmt(f()); } catch (Exception e) { r = "THROW " + e.GetType().FullName + ": " + e.Message.Replace("\r", "").Replace("\n", "|"); }
        Console.Out.Write(kind + "." + (n++).ToString("d5") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + (string)o + "\"";
        if (o is Array) return "[" + string.Join(",", ((Array)o).Cast<object>().Select(Fmt).ToArray()) + "]";
        if (o is IFormattable) return o.GetType().Name + ":" + ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
        return o.GetType().Name + ":" + o;
    }
    static readonly string[] Cultures = { "", "en-US", "pl-PL", "de-DE", "fr-FR", "ja-JP", "ar-SA", "tr-TR", "ru-RU", "hi-IN", "th-TH", "he-IL", "fa-IR", "sv-SE", "nb-NO", "zh-CN", "ko-KR", "es-ES", "pt-BR", "de-CH" };
    static CultureInfo Cult() { return CultureInfo.GetCultureInfo(Pick(Cultures)); }
    static string Tok(string[] toks, int max)
    {
        var b = new StringBuilder(); int k = 1 + R(max);
        for (int i = 0; i < k; i++) b.Append(Pick(toks));
        return b.ToString();
    }
    static readonly string[] NumTok = { "0", "1", "2", "5", "9", "12", "345", "-", "+", ".", ",", " ", "e", "E", "e+", "e-", "(", ")", "$", "\u00a0", "NaN", "Infinity", "-Infinity", "\u221e", "\u2212", "1e308", "1e309", "4.9e-324", "0x", "%", "\u0661", "1,234", "1.5" };
    static readonly string[] NumFmt = { "G", "g5", "G17", "R", "E", "e3", "F", "f0", "F20", "N", "n1", "N4", "C", "c0", "P", "p1", "D", "d5", "X", "x4", "00.00", "#.##", "#,0.0", "0.0e+0", "0.###E-00", "#;(#)", "0;-0;zero", "'x'0", "%0", "0\u2030", "\\0", "0,,", "0,.0", "#,#.#", "00000000000000000000.00000000000000000000", "" , "Z", "B" };
    static readonly string[] DateTok = { "2020", "1999", "12", "31", "02", "29", "2", "1", "10", "13", "00", "24", ":", "/", "-", ".", " ", "T", "Z", "AM", "PM", "am", "p", "Jan", "March", "Mon", "Sunday", "stycznia", "Januar", "+01:00", "-0500", "GMT", "UTC", "z", ",", "\u5e74", "\u6708", "\u65e5", "BC", "A.D.", "12:30:45.123", "T24:00" };
    static readonly string[] DateFmt = { "d", "D", "f", "F", "g", "G", "m", "M", "o", "O", "r", "R", "s", "t", "T", "u", "U", "y", "Y", "yyyy-MM-dd", "dd/MM/yy", "ddd, dd MMM yyyy", "dddd d MMMM", "hh:mm:ss tt", "H:m:s", "HH:mm:ss.fff", "ffffff", "FFF", "K", "zzz", "zz", "z", "gg", "yyyy MMMM", "MMM", "'literal' yyyy", "\\y", "y", "yy", "yyy", "yyyyy", "%d", "d%", "dd.MM.yyyy HH:mm", "tt", "t", "h", "hh", "M/d", "/", ":", "ggg", "dddd", "ddd", "MMMM dd", "yyyyMMddTHHmmssfffffffK", "e", "J" };
    static readonly string[] UriTok = { "http://", "https://", "ftp://", "file:///", "file://", "mailto:", "urn:", "javascript:", "//", "/", "\\", "host", "Example.COM", "user:pw@", "@", ":80", ":443", ":0", ":99999", ":", "a", "b/c", "..", ".", "%20", "%", "%zz", "%C3%A9", "\u00e9", " ", "?", "q=1&r=2", "#", "frag", "[::1]", "[fe80::1%25eth0]", "127.0.0.1", "0x7f.1", "C:", "c:\\", "\\\\srv\\sh", "\u0431", "xn--80ak6aa92e.com", "~", ";", "=", "+", "&", "'", "*", "%2F", "%2e%2E", "..%2f", "//", "///", "|" };
    static readonly string[] RxTok = { "a", "b", "c", "\\d", "\\w", "\\s", ".", "*", "+", "?", "|", "(", ")", "[", "]", "[^", "{2}", "{1,3}", "^", "$", "\\b", "(?:", "(?<n>", "(?=", "(?!", "(?<=", "(?<!", "\\1", "\\k<n>", "*?", "\\p{L}", "\\p{Lu}", "\\u00e9", "-", "\\", "(?i)", "(?x)", "#", "{", "}", ",", "\\A", "\\z", "\\G", "(?>", "(?(1)a|b)", "[a-z]", "[z-a]", "\\x41", "\\cA", "[\\w-.]", "[a-\\d]", "\\P{IsGreek}", "\\p{Nd}" };
    static readonly string[] RxInput = { "", "a", "abc", "aaa bbb", "a1b2 c3", "ABC abc", "\u00e9\u00c9 x", "xAx", "a\nb", "a b\tc", "123-456", "aXbXc" };
    static readonly string[] StrPool = { "", "a", "A", "i", "I", "\u0130", "\u0131", "\u00df", "SS", "ss", "stra\u00dfe", "STRASSE", "e\u0301", "\u00e9", "\u00c5", "A\u030a", "\u212b", "ch", "CH", "Ch", "c", "h", "\u00e6", "ae", "AE", "\u01c5", "\u0149", "\ufb01", "fi", "\u200b", "\u00ad", "a\u00adb", "ab", "aa", "-", "'", "co-op", "coop", "\u3042", "\u30a2", "\uff21", "\ud83d\ude00", "\ud800", "z", "\u00e4", "ae", "a\0b", "lj", "LJ", "\u1e9e", "Z", "zz", "dz", "DZ", "\u00fc", "ue", "ll", "\u00f1", "n~" };

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Gen2();
        if (Environment.GetEnvironmentVariable("GEN_ONLY2") == "1") return;
        for (int i = 0; i < 700; i++) { string t = Tok(NumTok, 6); var c = Cult(); var st = (NumberStyles)(R(0x400)); string cn = c.Name;
            Run("dparse", cn + "|" + (int)st + "|" + t, () => double.Parse(t, st & ~NumberStyles.AllowHexSpecifier, c));
            Run("dmparse", cn + "|" + (int)st + "|" + t, () => decimal.Parse(t, st & ~NumberStyles.AllowHexSpecifier, c));
            Run("iparse", cn + "|" + (int)st + "|" + t, () => int.Parse(t, st, c));
            Run("lparse", cn + "|" + (int)st + "|" + t, () => long.Parse(t, st & ~NumberStyles.AllowHexSpecifier, c));
            Run("bigparse", cn + "|" + (int)st + "|" + t, () => BigInteger.Parse(t, st, c));
            Run("fparse", cn + "|" + t, () => float.Parse(t, NumberStyles.Float | NumberStyles.AllowThousands, c));
        }
        for (int i = 0; i < 900; i++) { double d = RandDouble(); var c = Cult(); string f = Pick(NumFmt);
            Run("dfmt", cn(c) + "|" + f + "|" + d.ToString("R", CultureInfo.InvariantCulture), () => d.ToString(f, c));
            Run("ffmt", cn(c) + "|" + f + "|" + d.ToString("R", CultureInfo.InvariantCulture), () => ((float)d).ToString(f, c));
            decimal m = RandDecimal(); Run("mfmt", cn(c) + "|" + f + "|" + m, () => m.ToString(f, c));
            long l = RandLong(); Run("lfmt", cn(c) + "|" + f + "|" + l, () => l.ToString(f, c));
            var bi = new BigInteger(l) * BigInteger.Pow(10, R(30)) * (R(2) == 0 ? 1 : -1);
            Run("bigfmt", cn(c) + "|" + f + "|" + bi, () => bi.ToString(f, c));
        }
        for (int i = 0; i < 400; i++) { decimal a = RandDecimal(), b = RandDecimal(); int dp = R(30); var mr = (MidpointRounding)R(2);
            Run("mops", a + "|" + b + "|" + dp, () => new object[] { a + b, a - b, a * b, b == 0 ? 0m : a / b, b == 0 ? 0m : a % b, decimal.Round(a, dp % 29, mr), decimal.Truncate(a), decimal.Floor(a), decimal.Ceiling(a), a.CompareTo(b), (double)a, (float)a, decimal.GetBits(a * b) });
            double x = RandDouble(), y = RandDouble();
            Run("dops", x.ToString("R") + "|" + y.ToString("R"), () => new object[] { x + y, x * y, y == 0 ? 0 : x / y, Math.Round(x, dp % 16, mr), Math.Pow(x, y), Math.IEEERemainder(x, y), Math.Atan2(x, y), Math.Sinh(x), Math.Log(Math.Abs(x), 2), Math.Exp(x / 100), (long)(x % 1e18), Math.Sign(x), BitConverter.DoubleToInt64Bits(x) });
            Run("dconv", x.ToString("R"), () => new object[] { Convert.ToInt32(x % 1e9), Convert.ToInt64(x % 1e18), Convert.ToDecimal(x % 1e20), Convert.ToSingle(x), Convert.ToString(x), (decimal)(x % 1e28) });
            var bx = new BigInteger(RandLong()) * RandLong(); var by = new BigInteger(RandLong());
            Run("bops", bx + "|" + by, () => new object[] { bx + by, bx * by, by.IsZero ? 0 : (object)(bx / by), by.IsZero ? 0 : (object)(bx % by), BigInteger.GreatestCommonDivisor(bx, by), bx << dp, bx >> dp, bx & by, bx | by, bx ^ by, ~bx, BigInteger.Pow(by, dp % 5), (double)bx, bx.ToByteArray(), bx.GetHashCode() == bx.GetHashCode(), BigInteger.Log(BigInteger.Abs(bx) + 1), bx.ToString("X"), bx.ToString("x20") });
        }
        for (int i = 0; i < 900; i++) { string t = Tok(DateTok, 8); var c = Cult(); var st = (DateTimeStyles)Pick(new[] { 0, 1, 2, 4, 8, 16, 32, 64, 128, 3, 12, 96 }); string f = Pick(DateFmt);
            Run("dtparse", c.Name + "|" + (int)st + "|" + t, () => DateTime.Parse(t, c, st));
            Run("dtoparse", c.Name + "|" + (int)st + "|" + t, () => DateTimeOffset.Parse(t, c, st & ~DateTimeStyles.NoCurrentDateDefault));
            Run("dtpexact", c.Name + "|" + (int)st + "|" + f + "|" + t, () => DateTime.ParseExact(t, f, c, st));
            Run("tsparse", c.Name + "|" + t, () => TimeSpan.Parse(t, c));
            Run("tspexact", c.Name + "|" + f + "|" + t, () => TimeSpan.ParseExact(t, Pick(new[] { "c", "g", "G", "hh\\:mm", "d\\.hh", "s\\.fff", "%h" }), c));
            DateTime dt = RandDate(); Run("dtfmt", c.Name + "|" + f + "|" + dt.Ticks + "|" + dt.Kind, () => dt.ToString(f, c));
            Run("dtofmt", c.Name + "|" + f + "|" + dt.Ticks, () => new DateTimeOffset(dt, TimeSpan.FromMinutes(R(120) * 15 - 600)).ToString(f, c));
            TimeSpan ts = new TimeSpan(RandLong() % 9000000000000L * (R(3) + 1)); string tf = Pick(new[] { "c", "g", "G", "hh\\:mm", "d\\.hh\\:mm", "s\\.fff", "%h", "hh", "dd", "ffffff", "d", "mm\\:ss", "'x'", "", "h'h'", "ff" });
            Run("tsfmt", c.Name + "|" + tf + "|" + ts.Ticks, () => ts.ToString(tf, c));
            Run("dtops", dt.Ticks + "|" + ts.Ticks, () => new object[] { dt.AddTicks(ts.Ticks % 100000000), dt.AddMonths(R(24) - 12), dt.AddYears(R(10)), dt.DayOfWeek, dt.DayOfYear, dt.ToUniversalTime(), dt.ToLocalTime().Ticks > 0, dt.ToBinary(), dt.ToFileTime(), dt.ToOADate(), DateTime.DaysInMonth(dt.Year, dt.Month), c.Calendar.GetWeekOfYear(dt, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday), c.DateTimeFormat.Calendar.GetType().Name, dt.ToString("o") });
            Run("dtcal", c.Name + "|" + dt.Ticks, () => { var o = new List<object>(); foreach (var cal in c.OptionalCalendars) { try { o.Add(cal.GetType().Name + cal.GetYear(dt) + "/" + cal.GetMonth(dt) + "/" + cal.GetDayOfMonth(dt)); } catch (Exception e) { o.Add(e.GetType().Name); } } return o.ToArray(); });
        }
        for (int i = 0; i < 1200; i++) { string t = Tok(UriTok, 7);
            Run("uri", t, () => { var u = new Uri(t, UriKind.RelativeOrAbsolute); if (!u.IsAbsoluteUri) return new object[] { "rel", u.OriginalString, u.ToString() }; return new object[] { u.AbsoluteUri, u.Scheme, u.Host, u.Port, u.UserInfo, u.AbsolutePath, u.Query, u.Fragment, u.LocalPath, u.IsFile, u.IsUnc, u.IsLoopback, u.HostNameType, u.DnsSafeHost, u.Authority, u.PathAndQuery, u.IsDefaultPort, u.OriginalString, u.ToString(), u.GetLeftPart(UriPartial.Path), u.GetLeftPart(UriPartial.Authority), u.Segments, u.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped), u.GetComponents(UriComponents.Path, UriFormat.Unescaped), u.IsWellFormedOriginalString() }; });
            Run("uriesc", t, () => new object[] { Uri.EscapeDataString(t), Uri.EscapeUriString(t), Uri.UnescapeDataString(t), Uri.IsWellFormedUriString(t, UriKind.Absolute), Uri.IsWellFormedUriString(t, UriKind.Relative), Uri.CheckSchemeName(t), Uri.IsHexEncoding(t, 0), System.Net.WebUtility.UrlEncode(t), System.Net.WebUtility.UrlDecode(t), System.Net.WebUtility.HtmlEncode(t), System.Net.WebUtility.HtmlDecode(t) });
            string rel = Tok(UriTok, 4);
            Run("uricomb", t + " + " + rel, () => { var b = new Uri(t); var u = new Uri(b, rel); return new object[] { u.AbsoluteUri, b.MakeRelativeUri(u).ToString(), b.Equals(u), b.GetHashCode() == new Uri(t).GetHashCode(), b.IsBaseOf(u) }; });
            Run("uribuild", t, () => { var b = new UriBuilder(t); return new object[] { b.Scheme, b.Host, b.Port, b.Path, b.Query, b.Fragment, b.UserName, b.Password, b.Uri.AbsoluteUri, b.ToString() }; });
        }
        string[] ipt = { "1", "255", "256", "0", ".", "::", ":", "a", "f", "ffff", "1.2.3.4", "0x1", "01", "08", "-1", "%1", "[", "]", "::ffff:", "1.1.1.1", " ", "fe80::", "::1" , "999", "4294967295", "4294967296", "1e3", "ab:cd" };
        for (int i = 0; i < 600; i++) { string t = Tok(ipt, 6);
            Run("ip", t, () => { IPAddress a; bool ok = IPAddress.TryParse(t, out a); return new object[] { ok, ok ? a.ToString() : "-", ok ? (object)a.AddressFamily : "-", ok ? a.GetAddressBytes() : null, ok && a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? (object)a.ScopeId : "-" , ok ? a.IsIPv6LinkLocal : false }; });
            Run("guid", t, () => { Guid g; bool ok = Guid.TryParse(t, out g); return new object[] { ok, g.ToString("B"), Guid.TryParseExact(t, Pick(new[] { "N", "D", "B", "P", "X" }), out g) }; });
            Run("ver", t, () => { Version v; bool ok = Version.TryParse(t, out v); return new object[] { ok, v }; });
            Run("convbase", t, () => new object[] { Convert.ToInt32(t, Pick(new[] { 2, 8, 10, 16 })), });
            Run("b64", t, () => Convert.FromBase64String(t));
            Run("bool", t, () => new object[] { bool.Parse(t), });
            Run("char", t, () => char.Parse(t));
            Run("enum", t, () => new object[] { Enum.Parse(typeof(DayOfWeek), t, true), Enum.Parse(typeof(DateTimeStyles), t, true), Enum.Parse(typeof(System.IO.FileAttributes), t) });
        }
        for (int i = 0; i < 1200; i++) { string p = Tok(RxTok, 7); string inp = Pick(RxInput); var opt = (RegexOptions)Pick(new[] { 0, 1, 2, 4, 8, 16, 32, 64, 256, 512, 1024, 3, 5, 9 });
            Run("rx", p + " / " + inp + " / " + (int)opt, () => { var r = new Regex(p, opt); var m = r.Match(inp); return new object[] { r.GetGroupNumbers(), r.GetGroupNames(), m.Success, m.Value, m.Index, m.Groups.Count, r.Matches(inp).Count, r.Replace(inp, "[$0|$1|${n}]"), r.Split(inp), r.IsMatch(inp), r.ToString() }; });
        }
        string[] rxrep = { "$0", "$1", "$$", "${n}", "$&", "$`", "$'", "$+", "$_", "${1}x", "$10", "$-", "\\", "$", "${", "${x}" };
        for (int i = 0; i < 200; i++) { string p = Pick(new[] { "(a)(b)?", "(?<n>\\w)\\w", "\\d+", "(.)(.)(.)(.)(.)(.)(.)(.)(.)(.)(.)", "a|b", "\\b" }); string rp = Pick(rxrep); string inp = Pick(RxInput);
            Run("rxrep", p + " / " + rp + " / " + inp, () => Regex.Replace(inp, p, rp));
            Run("rxesc", rp + inp, () => new object[] { Regex.Escape(rp + inp), Regex.Unescape(rp + inp) });
        }
        for (int i = 0; i < 2500; i++) { string a = Tok(StrPool, 3), b = Tok(StrPool, 3); var c = Cult(); var o = (CompareOptions)Pick(new[] { 0, 1, 2, 4, 8, 16, 32, 5, 9, 25, 1 | 4 | 8, 1073741824, 536870912 }); var ci = c.CompareInfo;
            Run("scmp", c.Name + "|" + (int)o + "|" + a + "|" + b, () => new object[] { Math.Sign(ci.Compare(a, b, o)), ci.IndexOf(a, b, o), ci.LastIndexOf(a, b, o), ci.IsPrefix(a, b, o), ci.IsSuffix(a, b, o), a.IndexOf(b, StringComparison.CurrentCultureIgnoreCase), Math.Sign(string.Compare(a, b, c, (CompareOptions)((int)o & 0x1f))) });
            Run("scase", c.Name + "|" + a, () => new object[] { a.ToUpper(c), a.ToLower(c), a.ToUpperInvariant(), a.ToLowerInvariant(), c.TextInfo.ToTitleCase(a + " " + b), a.Normalize(NormalizationForm.FormC), a.Normalize(NormalizationForm.FormD), a.Normalize(NormalizationForm.FormKC), a.Normalize(NormalizationForm.FormKD), a.IsNormalized(), ci.GetSortKey(a, (CompareOptions)((int)o & 0x1f)).KeyData, ci.GetHashCode(a, (CompareOptions)((int)o & 0x1f)) == ci.GetHashCode(a, (CompareOptions)((int)o & 0x1f)), a.GetHashCode() == a.GetHashCode(), char.IsLetter(a, 0 == a.Length ? 0 : 0) });
            Run("sorg", c.Name + "|" + a + "|" + b, () => new object[] { Math.Sign(string.Compare(a, b, StringComparison.OrdinalIgnoreCase)), string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase), a.StartsWith(b, StringComparison.CurrentCulture), a.EndsWith(b, StringComparison.InvariantCultureIgnoreCase), a.Contains(b), a.Replace(b, "_"), a.Split(new[] { b }, StringSplitOptions.None), string.Join("|", a, b), string.Format(c, "{0,5}|{1,-5}|{0:x}", a, b), a.PadLeft(5, '*'), a.Trim(), a.TrimEnd('a'), new StringInfo(a).LengthInTextElements, string.IsNullOrWhiteSpace(a) });
        }
        for (int i = 0; i < 500; i++) { string a = Tok(StrPool, 4); var encs = new[] { "utf-8", "utf-16", "utf-16BE", "utf-32", "us-ascii", "iso-8859-1", "windows-1252", "windows-1250", "shift_jis", "gb2312", "utf-7", "iso-8859-2", "koi8-r", "ibm437", "big5", "euc-kr", "iso-2022-jp", "windows-1251", "gb18030" };
            string en = Pick(encs);
            Run("enc", en + "|" + a, () => { var e = Encoding.GetEncoding(en); var by = e.GetBytes(a); return new object[] { by, e.GetString(by), e.GetByteCount(a), e.GetMaxByteCount(a.Length), e.GetString(new byte[] { 0xff, 0xfe, 0x80, 0xc3, 0x28, 0xe3, 0x81 }), e.CodePage, e.WebName, e.EncodingName, e.GetPreamble() }; });
            Run("encfb", en + "|" + a, () => { var e = Encoding.GetEncoding(en, new EncoderExceptionFallback(), new DecoderExceptionFallback()); return e.GetBytes(a); });
            Run("encrep", en + "|" + a, () => { var e = Encoding.GetEncoding(en, new EncoderReplacementFallback("<?>"), new DecoderReplacementFallback("<!>")); return new object[] { e.GetBytes(a), e.GetString(new byte[] { 0xff, 0x80, 0xc3, 0x28, 0xe3 }) }; });
        }
        for (int i = 0; i < 400; i++) { object[] vals = { RandLong(), RandDouble(), RandDecimal(), "12", "1.5", "abc", "", null, true, 'x', DateTime.MinValue, (byte)200, (sbyte)-5, 3.5f, new DateTime(2000, 1, 2), DayOfWeek.Friday, (ushort)65535, uint.MaxValue, ulong.MaxValue, " 7 ", "0x10", "1e3", "-0" };
            var a = Pick(vals); var tt = Pick(new[] { typeof(int), typeof(long), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(uint), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(string), typeof(DateTime), typeof(object), typeof(DBNull), typeof(DayOfWeek), typeof(Guid), typeof(TimeSpan), typeof(Version), typeof(int?), typeof(Type) });
            Run("changetype", (a == null ? "null" : a.GetType().Name + ":" + a) + "->" + tt.Name, () => Convert.ChangeType(a, tt, Cult()));
            Run("changetypeinv", (a == null ? "null" : a.GetType().Name + ":" + a) + "->" + tt.Name, () => Convert.ChangeType(a, tt, CultureInfo.InvariantCulture));
            Run("cast", (a == null ? "null" : a.GetType().Name + ":" + a) + "->" + tt.Name, () => System.ComponentModel.TypeDescriptor.GetConverter(tt).ConvertFrom(null, Cult(), a));
            Run("castto", (a == null ? "null" : a.GetType().Name + ":" + a) + "->" + tt.Name, () => System.ComponentModel.TypeDescriptor.GetConverter(a == null ? typeof(object) : a.GetType()).ConvertTo(null, Cult(), a, tt));
        }
    }
    static readonly string[] XmlTok = { "<a>", "</a>", "<b/>", "<a", ">", "</", "&amp;", "&lt;", "&#65;", "&#x41;", "&#0;", "&#xD800;", "&foo;", "&", "text", " ", "\n", "\t", "<!--", "-->", "<![CDATA[", "]]>", "<?xml version=\"1.0\"?>", "<?xml version=\"1.0\" encoding=\"utf-8\"?>", "<?pi x?>", "<!DOCTYPE a>", "<!DOCTYPE a [<!ENTITY e \"v\">]>", "&e;", "x=\"1\"", "x='1'", "x=1", "xmlns=\"u\"", "xmlns:p=\"u\"", "p:a", "<p:a>", "</p:a>", ":", "=", "\"", "'", "<1>", "<a b=\"1\" b=\"2\">", "\u00e9", "\ufffe", "\u0001", "]]", "--", "<a>text</a>", "<a b=\"1\">", "xml:lang=\"en\"" };
    static readonly string[] XPathTok = { "/", "//", "a", "b", "@x", "*", "..", ".", "[", "]", "(", ")", "1", "2.5", "'s'", "\"d\"", "=", "!=", "<", ">", "and", "or", "div", "mod", "+", "-", "|", "::", "child::", "ancestor::", "text()", "node()", "count(", "string(", "position()", "last()", "name()", ",", "$v", "contains(", "substring(", "number(", "round(", "sum(", "not(", "true()", "lang('en')", "id('x')", "concat(", "translate(", "normalize-space(", "starts-with(", "format-number(" };
    static readonly string[] PathTok = { "a", "b.txt", "..", ".", "\\", "/", ":", "C:", "c:\\", "\\\\srv\\sh", "\\\\?\\", "*", "?", "\"", "<", " ", "a b", "x.y.z", "~", "\u00e9", "|", "\0", "..\\", "\\.\\", "con", "aux", "file.", ".ext", "foo/", "a:b" };
    static readonly string[] FmtTok = { "{0}", "{1}", "{2}", "{0:x}", "{0:N2}", "{0,5}", "{0,-5}", "{0,5:X4}", "{", "}", "{{", "}}", "{0:", "{a}", "{-1}", "{3}", "{0,}", "{0:{1}}", "{0,x}", "abc", " ", "{0:d}", "{0:yyyy}", "{0:0.00}", "{0:#,#}", "{0:'x'}", "{ 0}", "{0 }", "{00}", "{1:C}", ":" , ",", "{0:E3}", "{0:P}", "{0:G}", "{0:\\}" };

    static void Sweep()
    {
        for (int b = 0; b < 0x10000; b += 64)
        {
            int bb = b;
            Run("normsweep", bb.ToString("x4"), () =>
            {
                var o = new StringBuilder();
                for (int cp = bb; cp < bb + 64; cp++)
                {
                    if (cp >= 0xD800 && cp < 0xE000) continue;
                    string s = ((char)cp).ToString();
                    string c = s.Normalize(NormalizationForm.FormC), d = s.Normalize(NormalizationForm.FormD), kc = s.Normalize(NormalizationForm.FormKC), kd = s.Normalize(NormalizationForm.FormKD);
                    if (c != s || d != s || kc != s || kd != s) o.Append(cp.ToString("x4") + ":" + Esc(c) + "/" + Esc(d) + "/" + Esc(kc) + "/" + Esc(kd) + ";");
                    if (!s.IsNormalized(NormalizationForm.FormC) || !s.IsNormalized(NormalizationForm.FormKD)) o.Append(cp.ToString("x4") + "!" + s.IsNormalized(NormalizationForm.FormC) + s.IsNormalized(NormalizationForm.FormD) + s.IsNormalized(NormalizationForm.FormKC) + s.IsNormalized(NormalizationForm.FormKD) + ";");
                }
                return o.ToString();
            });
            Run("charsweep", bb.ToString("x4"), () =>
            {
                var o = new StringBuilder();
                for (int cp = bb; cp < bb + 64; cp++)
                {
                    if (cp >= 0xD800 && cp < 0xE000) continue;
                    char ch = (char)cp; string s = ch.ToString();
                    o.Append((int)char.GetUnicodeCategory(ch)); o.Append(char.IsLetter(ch) ? 'L' : '-'); o.Append(char.IsDigit(ch) ? 'D' : '-'); o.Append(char.IsWhiteSpace(ch) ? 'W' : '-'); o.Append(char.IsPunctuation(ch) ? 'P' : '-'); o.Append(char.IsSymbol(ch) ? 'S' : '-'); o.Append(char.IsControl(ch) ? 'C' : '-');
                    o.Append(((int)char.ToUpperInvariant(ch)).ToString("x") + "," + ((int)char.ToLowerInvariant(ch)).ToString("x") + "," + ((int)char.ToUpper(ch, CultureInfo.GetCultureInfo("tr-TR"))).ToString("x") + "," + ((int)char.ToLower(ch, CultureInfo.GetCultureInfo("tr-TR"))).ToString("x") + ",");
                    o.Append(char.GetNumericValue(ch).ToString("R", CultureInfo.InvariantCulture) + ",");
                    o.Append(CharUnicodeInfo.GetDecimalDigitValue(ch) + "," + CharUnicodeInfo.GetDigitValue(ch) + ";");
                }
                return o.ToString();
            });
        }
        for (int b = 0; b < 0x10000; b += 256)
        {
            int bb = b;
            Run("cmpsweep", bb.ToString("x4"), () =>
            {
                var o = new StringBuilder();
                string[] refs = { "a", "A", "z", "0", "\u00e9", " " };
                for (int cp = bb; cp < bb + 256; cp++)
                {
                    if (cp >= 0xD800 && cp < 0xE000) continue;
                    string s = ((char)cp).ToString();
                    foreach (var r in refs) o.Append(Math.Sign(string.Compare(s, r, StringComparison.InvariantCulture)) + 1);
                    o.Append(Math.Sign(string.Compare(s, "a", StringComparison.InvariantCultureIgnoreCase)) + 1);
                    o.Append(Math.Sign(string.Compare(s, "a", StringComparison.OrdinalIgnoreCase)) + 1);
                    o.Append(s.GetHashCode() == s.GetHashCode() ? "" : "x");
                    o.Append(s.ToUpper(CultureInfo.GetCultureInfo("de-DE")) == s ? '=' : '^'); o.Append(s.ToLower(CultureInfo.GetCultureInfo("de-DE")) == s ? '=' : 'v');
                    o.Append(';');
                }
                return o.ToString();
            });
        }
    }

    static void Gen2()
    {
        Sweep();
        for (int i = 0; i < 1500; i++)
        {
            string t = Tok(XmlTok, 9);
            Run("xmlload", t, () => { var d = new XmlDocument(); d.LoadXml(t); return new object[] { d.OuterXml, d.DocumentElement == null ? null : d.DocumentElement.Name }; });
            Run("xmlreader", t, () => { var o = new List<string>(); using (var r = XmlReader.Create(new StringReader(t))) { while (r.Read()) o.Add(r.NodeType + ":" + r.Name + ":" + r.Value); } return o.ToArray(); });
            Run("xmlreaderdtd", t, () => { var o = new List<string>(); var st = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, ConformanceLevel = ConformanceLevel.Fragment }; using (var r = XmlReader.Create(new StringReader(t), st)) { while (r.Read()) o.Add(r.NodeType + ":" + r.Name + ":" + r.Value + ":" + r.IsEmptyElement); } return o.ToArray(); });
            string e = Tok(XPathTok, 6);
            Run("xpathcompile", e, () => { var x = XPathExpression.Compile(e); return new object[] { x.Expression, x.ReturnType }; });
            Run("xpatheval", e, () => { var d = new XmlDocument(); d.LoadXml("<r x='1'><a x='2'>t1<b>t2</b></a><a>t3</a><c/></r>"); var nav = d.CreateNavigator(); var v = nav.Evaluate(e); var it = v as XPathNodeIterator; if (it != null) { var o = new List<string>(); while (it.MoveNext()) o.Add(it.Current.NodeType + ":" + it.Current.Name + ":" + it.Current.Value); return o.ToArray(); } return v; });
        }
        for (int i = 0; i < 600; i++)
        {
            string t = Tok(FmtTok, 5); var c = Cult(); object a = Pick(new object[] { 255, -3.5, "str", null, new DateTime(2020, 5, 6, 7, 8, 9), 12345.678m, 'c', true, (byte)7, 1e20, DayOfWeek.Monday, new Guid("00112233-4455-6677-8899-aabbccddeeff"), TimeSpan.FromSeconds(3661.5), (object)long.MinValue });
            Run("strformat", c.Name + "|" + t + "|" + (a == null ? "null" : a.GetType().Name), () => string.Format(c, t, a, "x", 42));
            string pt = Tok(PathTok, 4), pt2 = Tok(PathTok, 3);
            Run("path", pt + " | " + pt2, () => new object[] { Path.Combine(pt, pt2), Path.GetFileName(pt), Path.GetFileNameWithoutExtension(pt), Path.GetExtension(pt), Path.GetDirectoryName(pt), Path.GetPathRoot(pt), Path.IsPathRooted(pt), Path.ChangeExtension(pt, ".x"), Path.HasExtension(pt) });
            Run("pathfull", pt, () => Path.GetFullPath(pt).Replace(Directory.GetCurrentDirectory(), "<cwd>"));
            Run("webutil", pt + pt2 + t, () => { string u = pt + pt2 + t + "\u00e9\u0431 <>&\"'"; return new object[] { HttpUtility.HtmlEncode(u), HttpUtility.HtmlDecode(u), HttpUtility.UrlEncode(u), HttpUtility.UrlDecode(u), HttpUtility.UrlPathEncode(u), HttpUtility.HtmlAttributeEncode(u), HttpUtility.JavaScriptStringEncode(u), HttpUtility.JavaScriptStringEncode(u, true), HttpUtility.UrlEncode(u, Encoding.GetEncoding("iso-8859-1")), HttpUtility.ParseQueryString(u).AllKeys, HttpUtility.UrlEncodeUnicode(u) }; });
            Run("xmlconv", pt + t, () => { string u = pt + t; return new object[] { XmlConvert.EncodeName(u), XmlConvert.EncodeLocalName(u), XmlConvert.EncodeNmToken(u), XmlConvert.DecodeName(u), XmlConvert.VerifyName(u), }; });
            Run("xmlconvnum", pt + t, () => { string u = pt + t; return new object[] { XmlConvert.ToDouble(u), }; });
            Run("xmlconvdt", pt + t, () => new object[] { XmlConvert.ToDateTime(pt + t, XmlDateTimeSerializationMode.Utc), });
            Run("xmlconvts", pt + t, () => new object[] { XmlConvert.ToTimeSpan(pt + t), });
            Run("xmlconvdto", pt + t, () => new object[] { XmlConvert.ToDateTimeOffset(pt + t), });
            double dv = RandDouble(); DateTime dtv = RandDate();
            Run("xmlconvfmt", dv.ToString("R") + "|" + dtv.Ticks + "|" + dtv.Kind, () => new object[] { XmlConvert.ToString(dv), XmlConvert.ToString((float)dv), XmlConvert.ToString(dtv, XmlDateTimeSerializationMode.RoundtripKind), XmlConvert.ToString(dtv, XmlDateTimeSerializationMode.Utc), XmlConvert.ToString(dtv, XmlDateTimeSerializationMode.Unspecified), XmlConvert.ToString(dtv, "yyyy-MM-dd'T'HH:mm:ss.fffK"), XmlConvert.ToString(new DateTimeOffset(dtv, TimeSpan.FromHours(R(10) - 5))), XmlConvert.ToString(new TimeSpan(dtv.Ticks % 100000000000000L)), XmlConvert.ToString(RandDecimal()) });
            TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(Pick(new[] { "UTC", "Central Europe Standard Time", "Eastern Standard Time", "Pacific Standard Time", "India Standard Time", "AUS Eastern Standard Time", "Tokyo Standard Time", "Iran Standard Time", "Nepal Standard Time", "W. Europe Standard Time", "Arabic Standard Time", "Morocco Standard Time", "Samoa Standard Time" }));
            Run("tz", tz.Id + "|" + dtv.Ticks + "|" + dtv.Kind, () => { var u = DateTime.SpecifyKind(dtv, DateTimeKind.Unspecified); return new object[] { tz.GetUtcOffset(u), tz.IsDaylightSavingTime(u), tz.IsAmbiguousTime(u), tz.IsInvalidTime(u), tz.StandardName, tz.DaylightName, tz.DisplayName, tz.SupportsDaylightSavingTime, tz.BaseUtcOffset, TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(dtv, DateTimeKind.Utc), tz).Ticks, TimeZoneInfo.ConvertTimeToUtc(u, tz).Ticks, tz.GetAdjustmentRules().Length }; });
        }
        for (int i = 0; i < 400; i++)
        {
            long l = RandLong(); int bs = Pick(new[] { 2, 8, 10, 16 });
            Run("convtostr", l + "|" + bs, () => new object[] { Convert.ToString(l, bs), Convert.ToString((int)l, bs), Convert.ToString((short)l, bs), Convert.ToString((byte)l, bs), Convert.ToInt64(Convert.ToString(l, bs), bs), Convert.ToUInt64(l.ToString("x"), 16), BitConverter.ToString(BitConverter.GetBytes(l)), BitConverter.ToDouble(BitConverter.GetBytes(l), 0), (double)l, (float)l, Math.Round((double)l / 1000, 2), Math.Round((double)l / 1000, MidpointRounding.AwayFromZero), (decimal)l / 3, Math.DivRem(l, 7, out l) });
            double dv = RandDouble();
            Run("mathfn", dv.ToString("R"), () => new object[] { Math.Sin(dv), Math.Cos(dv), Math.Tan(dv), Math.Asin(dv), Math.Acos(dv), Math.Atan(dv), Math.Tanh(dv), Math.Cosh(dv), Math.Log10(dv), Math.Log(dv), Math.Sqrt(dv), Math.Floor(dv), Math.Ceiling(dv), Math.Truncate(dv), Math.Round(dv), Math.Abs(dv), Math.Exp(dv), Math.Pow(dv, 0.5), Math.Pow(2, dv), Math.Pow(dv, 3), Math.Max(dv, 1), double.IsNaN(dv), dv.CompareTo(1), dv.GetHashCode(), ((float)dv).GetHashCode(), l.GetHashCode(), "abc".GetHashCode(), Math.BigMul(7, (int)l), Math.Log(dv, 3), Math.Atan2(dv, 1) });
        }
    }

    static string cn(CultureInfo c) { return c.Name; }
    static double RandDouble()
    {
        switch (R(10))
        {
            case 0: return 0; case 1: return -0.0; case 2: return double.NaN; case 3: return R(2) == 0 ? double.PositiveInfinity : double.NegativeInfinity;
            case 4: return BitConverter.Int64BitsToDouble(((long)Next() << 32) | Next());
            case 5: return R(1000000) / 1000.0 * (R(2) == 0 ? 1 : -1);
            case 6: return Math.Pow(10, R(40) - 20) * (1 + R(9));
            case 7: return R(100) + 0.5;
            case 8: return double.Epsilon * R(5);
            default: return (R(2000000) - 1000000) / 7.0;
        }
    }
    static decimal RandDecimal()
    {
        var lo = (int)Next(); var mid = R(3) == 0 ? 0 : (int)Next(); var hi = R(3) == 0 ? 0 : (int)Next();
        if (R(4) == 0) { lo = R(100000); mid = 0; hi = 0; }
        return new decimal(lo, mid, hi, R(2) == 0, (byte)(R(3) == 0 ? R(29) : R(4)));
    }
    static long RandLong()
    {
        switch (R(6)) { case 0: return 0; case 1: return long.MaxValue - R(3); case 2: return long.MinValue + R(3); case 3: return R(1000) - 500; case 4: return (long)Next() << 32 | Next(); default: return (int)Next(); }
    }
    static DateTime RandDate()
    {
        long ticks;
        switch (R(5)) { case 0: ticks = 0; break; case 1: ticks = DateTime.MaxValue.Ticks; break; case 2: ticks = new DateTime(1600 + R(500), 1 + R(12), 1 + R(28)).Ticks; break; default: ticks = (long)(((ulong)Next() << 32 | Next()) % (ulong)DateTime.MaxValue.Ticks); break; }
        return new DateTime(ticks, (DateTimeKind)R(3));
    }
}
