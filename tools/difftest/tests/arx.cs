using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Regex: matching semantics per option, groups/captures, replacement patterns, Split, Escape/Unescape, parse error texts, culture and timeout behaviour.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
    }

    static string Dump(Match m) {
        if (!m.Success) return "fail";
        var sb = new StringBuilder();
        for (int g = 0; g < m.Groups.Count; g++) {
            var gr = m.Groups[g];
            sb.Append('[').Append(g).Append(':').Append(gr.Success ? gr.Index + "," + gr.Length + "=" + gr.Value : "-");
            if (gr.Success && gr.Captures.Count > 1) { sb.Append(" caps:"); foreach (Capture c in gr.Captures) sb.Append(c.Index + "=" + c.Value + ";"); }
            sb.Append(']');
        }
        return sb.ToString();
    }
    static string All(Regex r, string s) {
        var sb = new StringBuilder();
        foreach (Match m in r.Matches(s)) sb.Append(m.Index + ":" + m.Length + "=" + m.Value + "|");
        return sb.ToString();
    }

    static readonly string[] Patterns = {
        @"a", @"a*", @"a+?", @"a{2}", @"a{2,}", @"a{,3}", @"a{2,3}?", @"(a)(b)?", @"(?<x>a)|(?<y>b)", @"(a|ab)(c|bcd)(d*)", @"(a*)*", @"(a*)+", @"(a|b)*c", @"((a)|(b))+",
        @"\d+", @"\w+", @"\s+", @"\D\W\S", @"[a-c]+", @"[^a-c]+", @"[a-c-[b]]+", @"[\w-[\d]]+", @"[\p{L}]+", @"\p{Lu}\p{Ll}+", @"\P{L}+", @"\p{IsGreek}+", @"\p{Nd}+", @"[\u0400-\u04FF]+",
        @"^abc$", @"(?m)^\w+$", @"\Aabc\z", @"abc\Z", @"\bfoo\b", @"\Bo\B", @"\Gab", @"(?=a)\w", @"(?!a)\w", @"(?<=a)b", @"(?<!a)b", @"(?>a+)b", @"(?i)abc", @"(?s).+", @"(?x) a b c # comment",
        @"(\w)\1", @"(?<n>\w)\k<n>", @"(?'q'\w)\k'q'", @"(\d)(?(1)a|b)", @"(?(a)b|c)", @"(?<open>\()+(?<-open>\))+", @"^(?:(?<o>\()|(?<-o>\))|[^()])*(?(o)(?!))$",
        @".", @".*", @".+?x", @"\.", @"[.]", @"\x41", @"\u0041", @"\101", @"\cA", @"\e", @"\t\n\r\f\v", @"[\b]", @"\0", @"[\d\s]+", @"[a\-z]", @"[]a]", @"[^]a]", @"[a-]", @"[-a]",
        @"(?n)(a)(?<n>b)", @"(?:a)(b)", @"(?i:a)b", @"(?-i:a)b", @"(?imnsx-imnsx:a)", @"(?#comment)a", @"a|", @"|a", @"()", @"(|)", @"a**?", @"[a-z]{2}?", @"\w{0}", @"\d{1,2}?\d",
        @"(?<1>a)(?<2>b)\2\1", @"(?<2>a)(?<1>b)", @"(a)(?<n>b)(c)", @"(?<n>a)(b)(?<m>c)", @"(?<3>a)(b)", @"(.)(?<=\1.)", @"(?<=(\d+)\.)\d+", @"(?<=\b\w+)s", @"(?<!\w)a", @"\w+(?=\.)",
        @"\p{Cs}", @"\p{S}", @"\p{Sc}+", @"\p{P}+", @"\p{Zs}", @"\p{Mn}+", @"\p{Cc}+", @"\p{Lo}+", @"\p{IsCyrillic}", @"\p{IsBasicLatin}+", @"\p{IsCJKUnifiedIdeographs}+", @"\p{IsHiragana}+", @"\p{IsLatin-1Supplement}+",
    };
    static readonly string[] Inputs = {
        "", "a", "aaa", "abc", "abcd", "ab", "abab", "aabbcc", "foo bar\nbaz", "Foo.bar", "12 ab 345", "a1b2", "ÀÉÎõü ÄÖ", "Ωmega αβγ", "Привет мир", "日本語 かな カナ", "x.y.z", "((a)(b))", "(()", "ab\r\ncd\n\nef", "  tab\there  ", "$100 €5 ¥7", "a-b_c", "İıIi", "ǅ ǆ Ǆ", "\u0301e\u0301 a\u0300", "😀 x",
    };

    static void Main() {
        foreach (var p in Patterns) {
            for (int i = 0; i < Inputs.Length; i++) {
                var inp = Inputs[i];
                foreach (var opt in new[] { RegexOptions.None, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexOptions.Multiline | RegexOptions.ExplicitCapture, RegexOptions.RightToLeft, RegexOptions.ECMAScript | RegexOptions.IgnoreCase }) {
                    string id = "m." + Array.IndexOf(Patterns, p) + "." + i + "." + (int)opt;
                    Case(id, () => { var r = new Regex(p, opt); return Dump(r.Match(inp)) + " ## " + All(r, inp); });
                }
            }
        }
        // option variants compiled and culture sensitive
        foreach (var p in new[] { @"i", @"I", @"[a-z]+", @"ı", @"\w+", @"(?i)straße", @"k", @"ǆ", @"[ǅ]" }) {
            foreach (var cn in new[] { "tr-TR", "en-US", "az-Latn-AZ", "de-DE", "" }) {
                foreach (var inp in new[] { "İiıI", "STRASSE straße", "K\u212A", "ǅǆǄ", "ABCdef" }) {
                    Case("cult." + p + "." + cn + "." + inp, () => {
                        var old = Thread.CurrentThread.CurrentCulture;
                        try {
                            Thread.CurrentThread.CurrentCulture = new CultureInfo(cn);
                            var r1 = new Regex(p, RegexOptions.IgnoreCase); var r2 = new Regex(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                            return All(r1, inp) + " / " + All(r2, inp);
                        } finally { Thread.CurrentThread.CurrentCulture = old; }
                    });
                }
            }
        }
        foreach (var p in Patterns.Take(60)) {
            Case("compiled." + Array.IndexOf(Patterns, p), () => { var a = new Regex(p, RegexOptions.Compiled); var b = new Regex(p); string s = "ab12 Foo.bar x"; return All(a, s) == All(b, s) ? "same" : "DIFF " + All(a, s) + " vs " + All(b, s); });
        }

        // parse errors
        var bad = new[] { "(", ")", "(a", "a)", "[a", "[z-a]", "a{2,1}", "*", "+a", "?", "a**", "(?<", "(?<n", "(?<n>", "(?<>a)", "(?<1a>a)", @"\k<x>", @"\1", @"(a)\2", @"\p{Foo}", @"\p", @"\p{", @"\", @"[\", @"\x", @"\x4", @"\u00", @"\c", @"\cé", @"(?z)", @"(?i", @"(?(", @"(?(a)b|c|d)", @"(?<a>x)(?<a>y)", @"(?<-x>a)", @"(?'a", @"[a-\d]", @"[\d-a]", @"[a-z-[", @"[a-z-[b]", @"a{99999999999}", @"(?<0>a)", @"\8", @"\k", @"\k<", @"(?=", @"(?<=a*)", @"(?(?=a)b|c)", @"x{1,2}{3}", @"[[:alpha:]]", @"(?#", @"(?<=", @"\P{", @"\p{L", @"\uZZZZ", @"[\p{L}-[\p{Lu}]]", @"[a-c-[x-z]-[b]]" };
        for (int i = 0; i < bad.Length; i++) { var b = bad[i]; Case("bad." + i + "." + b, () => { new Regex(b); return "ok"; }); Case("badopt." + i, () => { new Regex(b, RegexOptions.ECMAScript); return "ok"; }); }
        Case("opt.ecma.bad", () => new Regex("a", RegexOptions.ECMAScript | RegexOptions.Singleline));
        Case("opt.ecma.bad2", () => new Regex("a", RegexOptions.ECMAScript | RegexOptions.RightToLeft));
        Case("opt.ecma.ok", () => new Regex("a", RegexOptions.ECMAScript | RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled).Options);
        Case("opt.bad", () => new Regex("a", (RegexOptions)0x4000));
        Case("opt.neg", () => new Regex("a", (RegexOptions)(-1)));
        Case("null.pattern", () => new Regex(null));
        Case("null.input", () => new Regex("a").Match(null));
        Case("null.ismatch", () => Regex.IsMatch(null, "a"));
        Case("null.static.pattern", () => Regex.IsMatch("a", null));
        Case("start.neg", () => new Regex("a").Match("abc", -1));
        Case("start.over", () => new Regex("a").Match("abc", 4));
        Case("start.len", () => new Regex("a").Match("abc", 3).Success);
        Case("start.rtl", () => new Regex("a", RegexOptions.RightToLeft).Match("abca", 2).Index);
        Case("start.rtl.zero", () => new Regex("a", RegexOptions.RightToLeft).Match("abca", 0).Index);
        Case("beginning.len", () => new Regex("a").Match("abca", 1, 3).Index);
        Case("beginning.len.anchor", () => new Regex("^b").Match("abca", 1, 3).Success);
        Case("beginning.len.anchorend", () => new Regex("a$").Match("abca", 0, 3).Success);
        Case("beginning.len.lookbehind", () => new Regex("(?<=a)b").Match("abca", 1, 3).Success);
        Case("beginning.len.bad", () => new Regex("a").Match("abca", 1, 5));
        Case("beginning.len.neg", () => new Regex("a").Match("abca", -1, 2));
        Case("beginning.len.neg2", () => new Regex("a").Match("abca", 1, -2));
        Case("matches.start", () => All(new Regex(@"\G\w"), "abc d"));
        Case("matches.empty", () => All(new Regex("x*"), "axxb"));
        Case("matches.empty.rtl", () => All(new Regex("x*", RegexOptions.RightToLeft), "axxb"));
        Case("matches.count", () => new Regex("a").Matches("aaaa").Count);
        Case("matches.index", () => new Regex("a").Matches("aaaa")[2].Index);
        Case("matches.index.bad", () => new Regex("a").Matches("aaaa")[4]);
        Case("matches.index.neg", () => new Regex("a").Matches("aaaa")[-1]);
        Case("matches.copyto", () => { var a = new Match[3]; new Regex("a").Matches("aaaa").CopyTo(a, 0); return a.Length; });
        Case("matches.copyto.small", () => { var a = new Match[2]; new Regex("a").Matches("aaaa").CopyTo(a, 0); return a.Length; });
        Case("matches.syncroot", () => { var m = new Regex("a").Matches("aa"); return m.IsSynchronized + "," + m.IsReadOnly + "," + (m.SyncRoot == m); });
        Case("match.nextmatch", () => { var m = new Regex("a").Match("aXa"); var n = m.NextMatch(); return n.Index + "," + n.NextMatch().Success; });
        Case("match.empty", () => Match.Empty.Success + "," + Match.Empty.Value + "," + Match.Empty.Groups.Count + "," + Match.Empty.Index);
        Case("match.empty.nextmatch", () => Match.Empty.NextMatch().Success);
        Case("match.empty.result", () => Match.Empty.Result("$&"));
        Case("match.result", () => new Regex(@"(\w)(\d)").Match("a1").Result("$2$1${1}x$$$&$`$'$+$_"));
        Case("match.result.bad", () => new Regex(@"(\w)(\d)").Match("a1").Result("$9 ${x} $"));
        Case("match.result.null", () => new Regex("a").Match("a").Result(null));
        Case("match.result.fail", () => new Regex("a").Match("b").Result("$&"));
        Case("match.synchronized", () => Match.Synchronized(new Regex("a").Match("a")).Value);
        Case("match.synchronized.null", () => Match.Synchronized(null));
        Case("group.synchronized", () => Group.Synchronized(new Regex("a").Match("a").Groups[0]).Value);
        Case("group.byname", () => { var m = new Regex("(?<x>a)(?<y>b)?").Match("a"); return m.Groups["x"].Value + "," + m.Groups["y"].Success + "," + m.Groups["zz"].Success + "," + m.Groups["zz"].Index; });
        Case("group.byname.null", () => new Regex("(?<x>a)").Match("a").Groups[null]);
        Case("group.byindex.over", () => new Regex("(a)").Match("a").Groups[5].Success);
        Case("group.byindex.neg", () => new Regex("(a)").Match("a").Groups[-1].Success);
        Case("group.names", () => string.Join(",", new Regex("(?<b>a)(?<a>b)(c)(?<1>d)").GetGroupNames()));
        Case("group.numbers", () => string.Join(",", new Regex("(?<b>a)(?<a>b)(c)(?<7>d)").GetGroupNumbers()));
        Case("group.nameFromNumber", () => { var r = new Regex("(?<b>a)(?<a>b)(c)(?<7>d)"); return r.GroupNameFromNumber(1) + "," + r.GroupNameFromNumber(3) + "," + r.GroupNameFromNumber(7) + "," + r.GroupNameFromNumber(99) + "," + r.GroupNameFromNumber(-1); });
        Case("group.numberFromName", () => { var r = new Regex("(?<b>a)(?<a>b)(c)(?<7>d)"); return r.GroupNumberFromName("a") + "," + r.GroupNumberFromName("b") + "," + r.GroupNumberFromName("7") + "," + r.GroupNumberFromName("nope") + "," + r.GroupNumberFromName("2"); });
        Case("group.numberFromName.null", () => new Regex("(a)").GroupNumberFromName(null));
        Case("group.order.named", () => Dump(new Regex("(?<z>a)(b)(?<a>c)(d)").Match("abcd")));
        Case("group.order.explicit", () => Dump(new Regex("(?<2>a)(?<1>b)(c)").Match("abc")));
        Case("group.explicit.capture", () => Dump(new Regex("(a)(?<n>b)(c)", RegexOptions.ExplicitCapture).Match("abc")));
        Case("group.captures.balancing", () => Dump(new Regex(@"^(?:(?<o>\()|(?<-o>\))|x)*$").Match("(x(x))")));
        Case("group.captures.balancing2", () => Dump(new Regex(@"(?<a>x)(?<b-a>y)").Match("xy")));
        Case("group.captures.balancing3", () => Dump(new Regex(@"(?<a>x)(?<b-a>y)?z").Match("xz")));
        Case("capture.tostring", () => new Regex("(a)+").Match("aaa").Groups[1].Captures[1].ToString());
        Case("capture.over", () => new Regex("(a)+").Match("aaa").Groups[1].Captures[3]);
        Case("capture.collection", () => { var c = new Regex("(a)+").Match("aaa").Groups[1].Captures; return c.Count + "," + c.IsReadOnly + "," + c.IsSynchronized; });
        Case("groups.copyto", () => { var a = new Group[3]; new Regex("(a)(b)").Match("ab").Groups.CopyTo(a, 0); return a[2].Value; });
        Case("groups.collection", () => { var c = new Regex("(a)(b)").Match("ab").Groups; return c.Count + "," + c.IsReadOnly + "," + c.IsSynchronized; });
        Case("groups.enum", () => { var sb = new StringBuilder(); foreach (Group g in new Regex("(a)(?<n>b)").Match("ab").Groups) sb.Append(g.Value); return sb.ToString(); });

        // Replace
        var reps = new[] { "$1", "$0", "${0}", "$&", "$`", "$'", "$+", "$_", "$$", "$", "$$$", "$9", "${9}", "${x}", "${n}", "${n", "$n", "$1a", "${1}a", "$01", "$10", "$1$2", "\\1", "$ 1", "$-1", "${ 1}", "$1}", "$a", "$_x", "$&&", "${}" };
        var repPatterns = new[] { @"(\w)(\d)", @"(?<n>\w)(\d)?", @"\d", "x*", "(a)|(b)" };
        for (int pi = 0; pi < repPatterns.Length; pi++) {
            for (int ri = 0; ri < reps.Length; ri++) {
                var rp = repPatterns[pi]; var rep = reps[ri];
                Case("rep." + pi + "." + ri, () => new Regex(rp).Replace("a1 b2 cd ab", rep));
                Case("rep.count." + pi + "." + ri, () => new Regex(rp).Replace("a1 b2 cd ab", rep, 2));
                Case("rep.rtl." + pi + "." + ri, () => new Regex(rp, RegexOptions.RightToLeft).Replace("a1 b2 cd ab", rep, 2));
                Case("rep.start." + pi + "." + ri, () => new Regex(rp).Replace("a1 b2 cd ab", rep, -1, 3));
            }
        }
        Case("rep.static", () => Regex.Replace("hello world", @"(\w+) (\w+)", "$2 $1"));
        Case("rep.static.opt", () => Regex.Replace("Hello World", "hello", "x", RegexOptions.IgnoreCase));
        Case("rep.evaluator", () => Regex.Replace("a1b22c333", @"\d+", m => (int.Parse(m.Value) * 2).ToString()));
        Case("rep.evaluator.null", () => Regex.Replace("a1", @"\d+", (MatchEvaluator)null));
        Case("rep.evaluator.rtl", () => new Regex(@"\d", RegexOptions.RightToLeft).Replace("1 2 3", m => "[" + m.Index + "]"));
        Case("rep.evaluator.count", () => new Regex(@"\d").Replace("1 2 3 4", m => "#", 2, 2));
        Case("rep.evaluator.throws", () => Regex.Replace("a1", @"\d", m => { throw new InvalidOperationException("boom"); }));
        Case("rep.count.zero", () => new Regex("a").Replace("aaa", "b", 0));
        Case("rep.count.neg", () => new Regex("a").Replace("aaa", "b", -5));
        Case("rep.start.over", () => new Regex("a").Replace("aaa", "b", -1, 10));
        Case("rep.start.neg", () => new Regex("a").Replace("aaa", "b", -1, -10));
        Case("rep.null.repl", () => new Regex("a").Replace("aaa", (string)null));
        Case("rep.null.input", () => new Regex("a").Replace(null, "b"));
        Case("rep.empty.pattern", () => new Regex("").Replace("abc", "-"));
        Case("rep.unicode", () => Regex.Replace("ÄÖÜ", @"\w", "$&$&"));
        Case("rep.lookbehind", () => Regex.Replace("abcabc", "(?<=b)c", "X"));
        Case("rep.group.unmatched", () => Regex.Replace("b", "(a)?b", "[$1]"));
        Case("rep.group.name.numeric", () => Regex.Replace("ab", "(?<2>a)(?<1>b)", "$1$2"));
        Case("rep.group.name.dup", () => Regex.Replace("ab", "(?<n>a)(?<n>b)", "${n}"));
        Case("rep.group.balanced", () => Regex.Replace("xy", "(?<a>x)(?<b-a>y)", "[${b}]"));

        // Split
        var splitPat = new[] { ",", @"\s*,\s*", "(,)", "(,)(;)?", "", "x*", @"\d", "(?<n>,)", "^", "$", @"\b", "(a)|b" };
        var splitIn = new[] { "a,b,,c", " a , b,c ", "", ",", "abc", "1a2b3", "a,;b", "baab" };
        for (int pi = 0; pi < splitPat.Length; pi++) for (int ii = 0; ii < splitIn.Length; ii++) {
            var sp = splitPat[pi]; var si = splitIn[ii];
            Case("split." + pi + "." + ii, () => "[" + string.Join("|", new Regex(sp).Split(si)) + "]");
            Case("split.n2." + pi + "." + ii, () => "[" + string.Join("|", new Regex(sp).Split(si, 2)) + "]");
            Case("split.rtl." + pi + "." + ii, () => "[" + string.Join("|", new Regex(sp, RegexOptions.RightToLeft).Split(si)) + "]");
            Case("split.rtl.n2." + pi + "." + ii, () => "[" + string.Join("|", new Regex(sp, RegexOptions.RightToLeft).Split(si, 2)) + "]");
            Case("split.explicit." + pi + "." + ii, () => "[" + string.Join("|", new Regex(sp, RegexOptions.ExplicitCapture).Split(si)) + "]");
        }
        Case("split.count.zero", () => new Regex(",").Split("a,b", 0).Length);
        Case("split.count.neg", () => new Regex(",").Split("a,b", -1).Length);
        Case("split.count.one", () => new Regex(",").Split("a,b", 1).Length);
        Case("split.start", () => string.Join("|", new Regex(",").Split("a,b,c,d", 2, 2)));
        Case("split.start.over", () => new Regex(",").Split("a,b", 2, 9));
        Case("split.start.neg", () => new Regex(",").Split("a,b", 2, -1));
        Case("split.null", () => new Regex(",").Split(null));
        Case("split.static", () => string.Join("|", Regex.Split("a1b2c", @"\d")));
        Case("split.static.opt", () => string.Join("|", Regex.Split("aXbxc", "x", RegexOptions.IgnoreCase)));

        // Escape / Unescape
        var esc = new[] { "", "a b", "a.b*c?d+e", @"\[]{}()^$|#", "tab\t nl\n cr\r ff\f vt\v", "\0\u0001\u001f\u007f", "é ü 日本 😀", "a#b c", "-_=!@%&~`'\",;:<>/", "\u00a0 \u2028 \u2029 \u3000" };
        for (int i = 0; i < esc.Length; i++) { var e = esc[i]; Case("escape." + i, () => Regex.Escape(e)); Case("unescape." + i, () => Regex.Unescape(e)); Case("escape.rt." + i, () => Regex.Unescape(Regex.Escape(e)) == e); Case("escape.match." + i, () => Regex.IsMatch(e, "^" + Regex.Escape(e) + "$")); }
        foreach (var u in new[] { @"\t\n\r\f\v\a\e", @"\x41\u0042\103\cA", @"\x4", @"\u00", @"\", @"a\", @"\q", @"\d\w", @"\.\*", @"\k<n>", @"\1", @"\8", @"\0", @"\08", @"\400", @"\cz", @"\c?", @"\x{41}", @"\p{L}", @"\ " }) Case("unescape.p." + u, () => Regex.Unescape(u));
        Case("escape.null", () => Regex.Escape(null));
        Case("unescape.null", () => Regex.Unescape(null));

        // Properties
        Case("props.toString", () => new Regex("ab+c", RegexOptions.IgnoreCase).ToString());
        Case("props.options", () => new Regex("a", RegexOptions.IgnoreCase | RegexOptions.Compiled).Options);
        Case("props.rtl", () => new Regex("a", RegexOptions.RightToLeft).RightToLeft);
        Case("props.timeout.default", () => new Regex("a").MatchTimeout);
        Case("props.timeout.infinite", () => Regex.InfiniteMatchTimeout);
        Case("props.timeout.set", () => new Regex("a", RegexOptions.None, TimeSpan.FromSeconds(2)).MatchTimeout);
        Case("props.timeout.zero", () => new Regex("a", RegexOptions.None, TimeSpan.Zero));
        Case("props.timeout.neg", () => new Regex("a", RegexOptions.None, TimeSpan.FromSeconds(-2)));
        Case("props.timeout.big", () => new Regex("a", RegexOptions.None, TimeSpan.FromMilliseconds(int.MaxValue)));
        Case("props.timeout.inf2", () => new Regex("a", RegexOptions.None, Regex.InfiniteMatchTimeout).MatchTimeout);
        Case("props.timeout.static", () => Regex.IsMatch("a", "a", RegexOptions.None, TimeSpan.FromSeconds(1)));
        Case("props.cachesize", () => Regex.CacheSize);
        Case("props.cachesize.neg", () => { Regex.CacheSize = -1; return 0; });
        Case("props.cachesize.set", () => { int o = Regex.CacheSize; Regex.CacheSize = 3; int n = Regex.CacheSize; Regex.CacheSize = o; return n; });
        Case("props.captures", () => new Regex("(?<a>x)(y)").GetGroupNumbers().Length);
        Case("props.regexmatchtimeout.static", () => { try { return Regex.IsMatch(new string('a', 40) + "!", @"^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(100)); } catch (RegexMatchTimeoutException e) { return "timeout " + e.MatchTimeout.TotalMilliseconds + " " + e.Pattern + " " + e.Input.Length + " " + e.Message; } });
        Case("props.regexmatchtimeout.rtl", () => { try { return new Regex(@"^(a+)+$", RegexOptions.RightToLeft, TimeSpan.FromMilliseconds(100)).IsMatch(new string('a', 40) + "!"); } catch (RegexMatchTimeoutException e) { return "timeout"; } });
        Case("props.timeout.ctor", () => new RegexMatchTimeoutException().Message);
        Case("props.timeout.ctor2", () => { var e = new RegexMatchTimeoutException("in", "pat", TimeSpan.FromSeconds(1)); return e.Message + "," + e.Input + "," + e.Pattern + "," + e.MatchTimeout; });
        Case("props.timeout.ctor3", () => new RegexMatchTimeoutException("msg").Pattern + "|" + new RegexMatchTimeoutException("msg").Input + "|" + new RegexMatchTimeoutException("msg").MatchTimeout);
        Case("props.ctor.ex", () => { var e = new ArgumentException("m", "p"); return e.Message; });
        Case("props.parseex", () => { try { new Regex("(a"); return "ok"; } catch (ArgumentException e) { var t = e.GetType().Name; return t + "," + e.ParamName + "," + e.Message; } });
        Case("static.ismatch.opt", () => Regex.IsMatch("ABC", "abc", RegexOptions.IgnoreCase));
        Case("static.match.opt", () => Regex.Match("ABC", "b", RegexOptions.IgnoreCase).Index);
        Case("static.matches", () => Regex.Matches("a1b2", @"\d").Count);
        Case("static.ismatch.cache", () => { for (int i = 0; i < 20; i++) Regex.IsMatch("a", "a{" + (i % 3 + 1) + "}"); return "ok"; });
        Case("ismatch.start", () => new Regex("^a").IsMatch("ba", 1));
        Case("ismatch.start.over", () => new Regex("a").IsMatch("ba", 5));
        Case("ismatch.start.neg", () => new Regex("a").IsMatch("ba", -1));
        Case("ismatch.start.lookbehind", () => new Regex(@"(?<=b)a").IsMatch("ba", 1));
        Case("ismatch.start.anchorG", () => new Regex(@"\Ga").IsMatch("ba", 1));
        Case("ismatch.start.anchorA", () => new Regex(@"\Aa").IsMatch("ba", 1));
        Case("ismatch.start.rtl", () => new Regex(@"a$", RegexOptions.RightToLeft).IsMatch("abab", 2));
        Case("ismatch.start.rtl.G", () => new Regex(@"\Ga", RegexOptions.RightToLeft).Match("bab", 2).Index);
        Case("serialize", () => { var r = new Regex("a+", RegexOptions.IgnoreCase); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new System.IO.MemoryStream(); try { bf.Serialize(ms, r); return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("cultureInfo.group.digits", () => All(new Regex(@"\d+"), "١٢٣ ٤٥ 123 ０１２"));
        Case("ecma.digits", () => All(new Regex(@"\d+", RegexOptions.ECMAScript), "١٢٣ ٤٥ 123 ０１２"));
        Case("ecma.word", () => All(new Regex(@"\w+", RegexOptions.ECMAScript), "aé_9 ü"));
        Case("ecma.space", () => All(new Regex(@"\s+", RegexOptions.ECMAScript), "a \u00a0\u2003\t\nb"));
        Case("ecma.backref.octal", () => Dump(new Regex(@"(a)\1\2\10", RegexOptions.ECMAScript).Match("aa\u0002\b")));
        Case("word.nbsp", () => All(new Regex(@"\s"), "a\u00a0\u2003\u200b\u0085\u180e\u3000b"));
        Case("word.categories", () => All(new Regex(@"\w"), "a\u0301\u200d_\u203f٣"));
        Case("class.subtract.cat", () => All(new Regex(@"[\p{L}-[\p{Lu}]]+"), "aBcDÀéÉ"));
        Case("class.subtract.nested", () => All(new Regex(@"[a-z-[aeiou-[u]]]+"), "abcdefuo"));
        Case("class.negated.subtract", () => All(new Regex(@"[^a-z-[0-9]]+"), "abc123XYZ"));
        Case("ignorecase.range", () => All(new Regex(@"[a-z]+", RegexOptions.IgnoreCase), "aBcÀÉ\u212A"));
        Case("ignorecase.kelvin", () => All(new Regex("k", RegexOptions.IgnoreCase), "K\u212A"));
        Case("ignorecase.kelvin.inv", () => All(new Regex("k", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), "K\u212A"));
        Case("ignorecase.backref", () => Dump(new Regex(@"(a)\1", RegexOptions.IgnoreCase).Match("aA")));
        Case("ignorecase.property", () => All(new Regex(@"\p{Lu}+", RegexOptions.IgnoreCase), "aBc"));
        Case("ignorecase.greek", () => All(new Regex("σ", RegexOptions.IgnoreCase), "Σσς"));
        Case("multiline.dollar", () => All(new Regex(@"\w$", RegexOptions.Multiline), "ab\ncd\r\nef\r"));
        Case("multiline.caret", () => All(new Regex(@"^\w", RegexOptions.Multiline), "ab\ncd\r\nef\r\n\ngh"));
        Case("singleline.dot", () => All(new Regex(@".", RegexOptions.None), "a\nb\r\u2028\u0085"));
        Case("dollar.final.newline", () => All(new Regex(@"a$"), "a\n"));
        Case("dollar.z", () => All(new Regex(@"a\z"), "a\n"));
        Case("dollar.Z.crlf", () => All(new Regex(@"a\Z"), "a\r\n"));
        Case("lazy.mix", () => All(new Regex(@"<.+?>"), "<a><b> <c>"));
        Case("possessive.like", () => All(new Regex(@"(?>.*)b"), "aab"));
        Case("backtrack.heavy", () => Dump(new Regex(@"^(\w+\s?)*$", RegexOptions.None, TimeSpan.FromSeconds(10)).Match("aaaa bbbb cccc dddd")));
        Case("nested.quant", () => Dump(new Regex(@"(?:(a)|b)*").Match("ab")));
        Case("nested.quant2", () => Dump(new Regex(@"(?:(a)|(b))*").Match("ab")));
        Case("nested.quant3", () => Dump(new Regex(@"(a+|b+)*c").Match("aabbc")));
        Case("alt.empty.cap", () => Dump(new Regex(@"(a|)+").Match("aab")));
        Case("alt.empty.cap2", () => Dump(new Regex(@"(|a)+").Match("aab")));
        Case("loop.empty", () => Dump(new Regex(@"(a?)*").Match("aab")));
        Case("loop.empty2", () => Dump(new Regex(@"(a*?)*?b").Match("aab")));
        Case("loop.lazy.cap", () => Dump(new Regex(@"(a)+?").Match("aaa")));
        Case("loop.bounded.cap", () => Dump(new Regex(@"(a){2,3}").Match("aaaa")));
        Case("lookahead.cap", () => Dump(new Regex(@"(?=(a))a").Match("a")));
        Case("lookahead.neg.cap", () => Dump(new Regex(@"(?!(a))b").Match("b")));
        Case("lookbehind.cap", () => Dump(new Regex(@"(?<=(a+))b").Match("aaab")));
        Case("lookbehind.rtl.cap", () => Dump(new Regex(@"(?<=(a)+)b").Match("aaab")));
        Case("cond.group", () => All(new Regex(@"^(\()?\w+(?(1)\))$"), "(a)"));
        Case("cond.group.name", () => All(new Regex(@"(?<p>\()?\w+(?(p)\))"), "(a) b (c b"));
        Case("cond.expr", () => All(new Regex(@"(?(?=\d)\d{2}|[a-z]{3})"), "12 abc 9z"));
        Case("cond.bad.ref", () => new Regex(@"(?(9)a|b)"));
        Case("cond.numeric.name", () => new Regex(@"(?(x)a|b)").Match("b").Success);
        Case("inline.comment.x", () => All(new Regex("(?x) a b # hi\n c"), "abc a b c"));
        Case("inline.x.class", () => All(new Regex("(?x)[a b]+"), "a b c"));
        Case("inline.x.escape", () => All(new Regex(@"(?x)a\ b"), "a b ab"));
        Case("inline.scope", () => All(new Regex("(a(?i)b)c"), "abc aBc aBC"));
        Case("inline.scope.alt", () => All(new Regex("a(?i)b|c"), "aB C c"));
        Case("inline.n", () => Dump(new Regex("(?n)(a)(b)").Match("ab")));
        Case("inline.minus", () => All(new Regex("(?i)a(?-i)b"), "AB Ab aB"));
        Case("unicode.surrogate.dot", () => All(new Regex("."), "😀"));
        Case("unicode.surrogate.class", () => All(new Regex("[😀]"), "😀"));
        Case("unicode.surrogate.range", () => All(new Regex("[\ud83d-\ude00]"), "😀"));
        Case("unicode.combining", () => All(new Regex(@"\w\p{Mn}*"), "e\u0301a\u0300b"));
        Case("unicode.categories", () => string.Join(",", Enumerable.Range(0, 0x3000).Where(c => Regex.IsMatch(((char)c).ToString(), @"\p{L}")).Count().ToString(), Enumerable.Range(0, 0x3000).Where(c => Regex.IsMatch(((char)c).ToString(), @"\w")).Count().ToString(), Enumerable.Range(0, 0x3000).Where(c => Regex.IsMatch(((char)c).ToString(), @"\s")).Count().ToString(), Enumerable.Range(0, 0x3000).Where(c => Regex.IsMatch(((char)c).ToString(), @"\d")).Count().ToString()));
        Case("unicode.categories.all", () => {
            var sb = new StringBuilder();
            foreach (var cat in new[] { "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Zs", "Zl", "Zp", "Cc", "Cf", "Cs", "Co", "Cn", "L", "M", "N", "P", "S", "Z", "C" }) {
                var r = new Regex(@"\p{" + cat + "}"); int n = 0; long h = 0;
                for (int c = 0; c < 0x10000; c++) if (r.IsMatch(((char)c).ToString())) { n++; h = h * 31 + c; }
                sb.Append(cat + "=" + n + "/" + h + ";");
            }
            return sb.ToString();
        });
        Case("unicode.blocks.all", () => {
            var sb = new StringBuilder();
            foreach (var blk in new[] { "IsBasicLatin", "IsLatin-1Supplement", "IsLatinExtended-A", "IsLatinExtended-B", "IsIPAExtensions", "IsSpacingModifierLetters", "IsCombiningDiacriticalMarks", "IsGreek", "IsGreekandCoptic", "IsCyrillic", "IsCyrillicSupplement", "IsArmenian", "IsHebrew", "IsArabic", "IsSyriac", "IsThaana", "IsDevanagari", "IsBengali", "IsGurmukhi", "IsGujarati", "IsOriya", "IsTamil", "IsTelugu", "IsKannada", "IsMalayalam", "IsSinhala", "IsThai", "IsLao", "IsTibetan", "IsMyanmar", "IsGeorgian", "IsHangulJamo", "IsEthiopic", "IsCherokee", "IsUnifiedCanadianAboriginalSyllabics", "IsOgham", "IsRunic", "IsKhmer", "IsMongolian", "IsLatinExtendedAdditional", "IsGreekExtended", "IsGeneralPunctuation", "IsSuperscriptsandSubscripts", "IsCurrencySymbols", "IsCombiningMarksforSymbols", "IsLetterlikeSymbols", "IsNumberForms", "IsArrows", "IsMathematicalOperators", "IsMiscellaneousTechnical", "IsControlPictures", "IsOpticalCharacterRecognition", "IsEnclosedAlphanumerics", "IsBoxDrawing", "IsBlockElements", "IsGeometricShapes", "IsMiscellaneousSymbols", "IsDingbats", "IsBraillePatterns", "IsCJKRadicalsSupplement", "IsKangxiRadicals", "IsIdeographicDescriptionCharacters", "IsCJKSymbolsandPunctuation", "IsHiragana", "IsKatakana", "IsBopomofo", "IsHangulCompatibilityJamo", "IsKanbun", "IsBopomofoExtended", "IsEnclosedCJKLettersandMonths", "IsCJKCompatibility", "IsCJKUnifiedIdeographsExtensionA", "IsCJKUnifiedIdeographs", "IsYiSyllables", "IsYiRadicals", "IsHangulSyllables", "IsHighSurrogates", "IsHighPrivateUseSurrogates", "IsLowSurrogates", "IsPrivateUse", "IsPrivateUseArea", "IsCJKCompatibilityIdeographs", "IsAlphabeticPresentationForms", "IsArabicPresentationForms-A", "IsCombiningHalfMarks", "IsCJKCompatibilityForms", "IsSmallFormVariants", "IsArabicPresentationForms-B", "IsSpecials", "IsHalfwidthandFullwidthForms" }) {
                int n = 0; long h = 0;
                try { var r = new Regex(@"\p{" + blk + "}"); for (int c = 0; c < 0x10000; c++) if (r.IsMatch(((char)c).ToString())) { n++; h = h * 31 + c; } sb.Append(blk + "=" + n + "/" + h + ";"); }
                catch (ArgumentException e) { sb.Append(blk + "=ERR " + e.Message + ";"); }
            }
            return sb.ToString();
        });
        Case("unicode.ignorecase.all", () => {
            var sb = new StringBuilder(); long h = 0; int n = 0;
            foreach (var cn in new[] { "", "tr-TR", "en-US" }) {
                var old = Thread.CurrentThread.CurrentCulture;
                Thread.CurrentThread.CurrentCulture = new CultureInfo(cn);
                n = 0; h = 0;
                for (int c = 0; c < 0x10000; c++) {
                    if (c >= 0xD800 && c < 0xE000) continue;
                    var ch = (char)c;
                    var up = char.ToUpperInvariant(ch); var lo = char.ToLowerInvariant(ch);
                    var r = new Regex(Regex.Escape(ch.ToString()), RegexOptions.IgnoreCase);
                    bool mu = r.IsMatch(up.ToString()), ml = r.IsMatch(lo.ToString());
                    if (!mu || !ml) { n++; h = h * 31 + c; }
                }
                Thread.CurrentThread.CurrentCulture = old;
                sb.Append(cn + "=" + n + "/" + h + ";");
            }
            return sb.ToString();
        });
        Case("unicode.ignorecase.class.all", () => {
            long h = 0; int n = 0;
            for (int c = 0; c < 0x10000; c++) {
                if (c >= 0xD800 && c < 0xE000) continue;
                var s = ((char)c).ToString();
                var r = new Regex("[a-zA-Z\u00e0-\u00ff\u0391-\u03a9]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (r.IsMatch(s)) { n++; h = h * 31 + c; }
            }
            return n + "/" + h;
        });
        Case("unicode.space.all", () => { var sb = new StringBuilder(); var r = new Regex(@"\s"); for (int c = 0; c < 0x10000; c++) if (r.IsMatch(((char)c).ToString())) sb.Append(c.ToString("x") + ","); return sb.ToString(); });
        Case("unicode.word.all", () => { long h = 0; int n = 0; var r = new Regex(@"\w"); for (int c = 0; c < 0x10000; c++) if (r.IsMatch(((char)c).ToString())) { n++; h = h * 31 + c; } return n + "/" + h; });
        Case("unicode.digit.all", () => { long h = 0; int n = 0; var r = new Regex(@"\d"); for (int c = 0; c < 0x10000; c++) if (r.IsMatch(((char)c).ToString())) { n++; h = h * 31 + c; } return n + "/" + h; });
        Case("unicode.dot.all", () => { var sb = new StringBuilder(); var r = new Regex(@"."); for (int c = 0; c < 0x10000; c++) if (!r.IsMatch(((char)c).ToString())) sb.Append(c.ToString("x") + ","); return sb.ToString(); });
        Case("unicode.wordboundary", () => All(new Regex(@"\b"), "a-b é\u0301 _x"));
        Case("unicode.wordboundary.ecma", () => All(new Regex(@"\b", RegexOptions.ECMAScript), "a-b é\u0301 _x"));
        Case("long.input", () => new Regex(@"a+b").Match(new string('a', 100000) + "b").Length);
        Case("long.input.alt", () => new Regex(@"(?:a|b)+c").Match(new string('a', 5000) + "c").Length);
        Case("long.input.cap", () => new Regex(@"(a)+").Match(new string('a', 2000)).Groups[1].Captures.Count);
        Case("long.input.rtl", () => new Regex(@"a+b", RegexOptions.RightToLeft).Match(new string('a', 100000) + "b").Length);
        Case("deep.nesting", () => new Regex(new string('(', 100) + "a" + new string(')', 100)).Match("a").Groups.Count);
        Case("deep.nesting.alt", () => new Regex(string.Concat(Enumerable.Repeat("(?:a|", 50)) + "z" + new string(')', 50)).Match("z").Success);
        Case("many.groups", () => new Regex(string.Concat(Enumerable.Repeat("(a)", 200))).Match(new string('a', 200)).Groups.Count);
        Case("quant.large", () => new Regex("a{1000}").Match(new string('a', 1000)).Length);
        Case("quant.huge", () => new Regex("a{2147483647}").Match("a").Success);
        Case("quant.huge2", () => new Regex("a{2147483648}"));
        Case("quant.nested.huge", () => new Regex("(?:a{1000}){1000}"));
        Case("quant.on.anchor", () => new Regex("^*"));
        Case("quant.on.lookahead", () => new Regex("(?=a)*").Match("a").Success);
        Case("quant.on.lookahead2", () => new Regex("(?=a)+").Match("a").Success);
        Case("quant.on.group.empty", () => new Regex("()*").Match("a").Success);
        Case("quant.lazy.zero", () => All(new Regex("a{0}?"), "aa"));
        Case("backref.forward", () => Dump(new Regex(@"\1(a)").Match("aa")));
        Case("backref.unmatched", () => Dump(new Regex(@"(a)?b\1").Match("b")));
        Case("backref.unmatched.ecma", () => Dump(new Regex(@"(a)?b\1", RegexOptions.ECMAScript).Match("b")));
        Case("backref.named.num", () => Dump(new Regex(@"(?<1>a)\1").Match("aa")));
        Case("backref.k.num", () => Dump(new Regex(@"(a)\k<1>").Match("aa")));
        Case("backref.rtl", () => Dump(new Regex(@"\1(a)", RegexOptions.RightToLeft).Match("aa")));
        Case("backref.rtl2", () => Dump(new Regex(@"(a)\1", RegexOptions.RightToLeft).Match("aa")));
        Case("backref.octal", () => Dump(new Regex(@"(a)\11").Match("a\t")));
        Case("backref.octal2", () => Dump(new Regex(@"(a)(b)(c)(d)(e)(f)(g)(h)(i)(j)\10").Match("abcdefghijj")));
        Case("backref.octal3", () => Dump(new Regex(@"\101\60\377\400").Match("A0\u00ff\u0100")));
        Case("rtl.lookahead", () => All(new Regex(@"\w(?=\d)", RegexOptions.RightToLeft), "a1 b2 c"));
        Case("rtl.lookbehind", () => All(new Regex(@"(?<=\d)\w", RegexOptions.RightToLeft), "1a 2b c"));
        Case("rtl.groups", () => Dump(new Regex(@"(\w)(\d)", RegexOptions.RightToLeft).Match("a1b2")));
        Case("rtl.lazy", () => All(new Regex(@"\w+?", RegexOptions.RightToLeft), "abc"));
        Case("rtl.alt", () => All(new Regex(@"a|ab|abc", RegexOptions.RightToLeft), "abcabc"));
        Case("rtl.anchor.start", () => All(new Regex(@"^\w", RegexOptions.RightToLeft), "abc"));
        Case("rtl.anchor.end", () => All(new Regex(@"\w$", RegexOptions.RightToLeft), "abc"));
        Case("rtl.nextmatch", () => { var m = new Regex(@"\d", RegexOptions.RightToLeft).Match("1 2 3"); return m.Index + "," + m.NextMatch().Index + "," + m.NextMatch().NextMatch().Index + "," + m.NextMatch().NextMatch().NextMatch().Success; });
        Case("anchor.G.matches", () => All(new Regex(@"\G\d"), "123a45"));
        Case("anchor.G.mid", () => new Regex(@"\Gb").Match("abc", 1).Index);
        Case("anchor.A.mid", () => new Regex(@"\Ab").Match("abc", 1).Success);
        Case("anchor.caret.mid", () => new Regex(@"^b").Match("abc", 1).Success);
        Case("anchor.caret.mid.ml", () => new Regex(@"^b", RegexOptions.Multiline).Match("a\nbc", 2).Success);
        Case("anchor.lookbehind.start", () => new Regex(@"(?<=a)b").Match("ab", 1).Success);
        Case("anchor.word.start", () => new Regex(@"\bb").Match("ab", 1).Success);
        Case("anchor.empty.nextmatch", () => All(new Regex(@"(?=a)|a"), "aa"));
        Case("empty.matches.surrogate", () => All(new Regex(""), "😀"));
        Case("replacement.regexparser.static", () => Regex.Replace("abc", "b", "$0$0"));
        Case("replace.empty.rtl", () => new Regex("x*", RegexOptions.RightToLeft).Replace("abc", "-"));
        Case("replace.empty.input", () => new Regex("x*").Replace("", "-"));
        Case("replace.long", () => Regex.Replace(new string('a', 50000), "a", "bb").Length);
        Case("replace.eval.groups", () => Regex.Replace("k=v;x=y", @"(\w)=(\w)", m => m.Groups[2].Value + "=" + m.Groups[1].Value));
        Case("replace.eval.rtl.order", () => { var l = new List<int>(); new Regex(@"\d", RegexOptions.RightToLeft).Replace("123", m => { l.Add(m.Index); return ""; }); return string.Join(",", l); });
        Case("replace.eval.nextmatch", () => Regex.Replace("a1b2", @"\d", m => m.NextMatch().Success ? "N" : "L"));
        Case("replace.tostring", () => new Regex("(?<x>b)").Replace("abc", "[${x}]"));
        Case("replace.dollar.end", () => new Regex("b").Replace("abc", "x$"));
        Case("replace.dollar.brace.unclosed", () => new Regex("(b)").Replace("abc", "${1"));
        Case("replace.name.digits.long", () => new Regex("(b)").Replace("abc", "$1234567890123"));
        Case("replace.name.digits.long2", () => new Regex("(b)").Replace("abc", "${99999999999}"));
        Case("replace.name.unicode", () => new Regex("(?<é>b)").Replace("abc", "${é}"));
        Case("replace.name.under", () => new Regex("(?<_n>b)").Replace("abc", "$_n"));
        Case("replace.cache.alt", () => { var r = new Regex("b"); return r.Replace("abc", "$&$&") + r.Replace("abc", "x") + r.Replace("abc", "$&$&"); });
        Case("tostring.groups", () => new Regex("(a)").Match("a").Groups[1].ToString() + new Regex("(a)").Match("a").ToString());
        Case("regexcompilationinfo", () => { var ci = new RegexCompilationInfo("a+", RegexOptions.None, "Foo", "Ns", true); return ci.Name + "," + ci.Namespace + "," + ci.IsPublic + "," + ci.MatchTimeout; });
        Case("regexcompilationinfo.bad", () => new RegexCompilationInfo("a", RegexOptions.None, "", "Ns", true));
        Case("regexcompilationinfo.null", () => new RegexCompilationInfo(null, RegexOptions.None, "N", "Ns", true));
        Case("regexcompilationinfo.ns.null", () => new RegexCompilationInfo("a", RegexOptions.None, "N", null, true));
        Case("compiletoassembly.null", () => { Regex.CompileToAssembly(null, new System.Reflection.AssemblyName("x")); return 0; });
        Case("regexrunner.type", () => typeof(Regex).Assembly.GetType("System.Text.RegularExpressions.RegexRunner").IsAbstract);
        Case("match.type", () => typeof(Match).BaseType.FullName + "," + typeof(Group).BaseType.FullName + "," + typeof(MatchCollection).GetInterfaces().Length + "," + typeof(GroupCollection).GetInterfaces().Length + "," + typeof(CaptureCollection).GetInterfaces().Length);
        Case("matchcollection.tolist", () => new Regex("a").Matches("aaa").Cast<Match>().Count());
        Case("matchcollection.generic", () => (new Regex("a").Matches("aaa") as System.Collections.Generic.IList<Match>) != null);
        Case("groupcollection.keys", () => (new Regex("(?<a>x)").Match("x").Groups as System.Collections.Generic.IReadOnlyDictionary<string, Group>) != null);
        Case("groupcollection.idx.type", () => new Regex("(?<a>x)").Match("x").Groups.GetType().FullName);
        Case("match.groups.beforematch", () => { var m = new Regex("(?<a>x)(y)").Match("xy"); return m.Groups.Count + ":" + m.Captures.Count; });
        Case("match.captures", () => { var m = new Regex("(a)+").Match("aaa"); return m.Captures.Count + "," + m.Captures[0].Value + "," + m.Groups[0].Captures.Count; });
        Case("match.index.rtl", () => { var m = new Regex("a+", RegexOptions.RightToLeft).Match("baab"); return m.Index + "," + m.Length + "," + m.Groups[0].Captures[0].Index; });
    }
}
