// Reflection-driven differential fuzzer. The same exe runs on the native CLR and on Mono; both enumerate the public API
// of an assembly in the same (sorted) order, call every method with deterministic argument combinations and write
// `id<TAB>result` lines. Crashes and hangs are survivable: the line is written before the call, the process is simply
// restarted (by guest-run.cmd) and resumes from the number of lines already in the output file.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

static class Fuzz
{
    static readonly string[] DenyNamespaces =
    {
        "System.Diagnostics", "Microsoft.Win32", "System.Net", "System.Threading", "System.Reflection", "System.Runtime.InteropServices",
        "System.Security.AccessControl", "System.Security.Principal", "System.Windows", "System.Management", "System.ServiceProcess",
        "System.Configuration", "System.Data", "System.Runtime.Remoting", "System.EnterpriseServices", "System.Deployment", "System.Timers",
        "System.Media", "System.Drawing.Printing", "System.Drawing.Design", "System.CodeDom", "System.Security.Policy", "System.Runtime.Loader",
        "System.Security.Cryptography.X509Certificates", "System.IO.Pipes", "System.IO.Ports", "System.IO.IsolatedStorage", "System.IO.MemoryMappedFiles",
        "System.Runtime.Hosting", "System.Runtime.CompilerServices", "System.Runtime.ConstrainedExecution", "System.Web", "System.ServiceModel",
        "System.Transactions", "System.Xml.Xsl", "System.Runtime.Serialization.Formatters", "System.Xml.Serialization", "System.Resources", "System.Globalization.CultureAndRegionInfoBuilder",
        "System.Security.Cryptography.CspParameters", "System.Security.Permissions", "System.Security.Cryptography.Xml", "System.Collections.Concurrent", "System.Threading.Tasks",
    };
    static readonly HashSet<string> DenyTypes = new HashSet<string>
    {
        "System.Environment", "System.AppDomain", "System.GC", "System.Console", "System.Activator", "System.Type", "System.Delegate", "System.MulticastDelegate",
        "System.AppContext", "System.Random", "System.Security.Cryptography.RandomNumberGenerator", "System.Security.Cryptography.RNGCryptoServiceProvider",
        "System.Security.Cryptography.RSACryptoServiceProvider", "System.Security.Cryptography.DSACryptoServiceProvider", "System.Security.Cryptography.ProtectedData",
        "System.Security.Cryptography.ProtectedMemory", "System.IO.File", "System.IO.Directory", "System.IO.FileInfo", "System.IO.DirectoryInfo", "System.IO.FileStream",
        "System.IO.DriveInfo", "System.IO.FileSystemWatcher", "System.IO.StreamWriter", "System.IO.StreamReader", "System.IO.Compression.ZipFile", "System.IO.Log.LogStore",
        "System.GC", "System.WeakReference", "System.OperatingSystem", "System.Runtime.GCSettings", "System.TimeZone", "System.TimeZoneInfo", "System.CurrentSystemTimeZone",
        "System.Globalization.CultureInfo", "System.Drawing.Graphics", "System.Drawing.BufferedGraphics", "System.Drawing.BufferedGraphicsContext", "System.Drawing.SystemFonts",
        "System.Drawing.SystemIcons", "System.Drawing.SystemBrushes", "System.Drawing.SystemPens", "System.Drawing.Icon", "System.Drawing.Imaging.Metafile", "System.Drawing.Text.InstalledFontCollection",
        "System.Drawing.Text.PrivateFontCollection", "System.Drawing.FontFamily", "System.Drawing.Font", "System.Drawing.ImageAnimator", "System.Drawing.Image", "System.Drawing.Bitmap",
        "System.Drawing.ToolboxBitmapAttribute", "System.Drawing.BitmapSuffixInSameAssemblyAttribute", "System.Drawing.BitmapSuffixInSatelliteAssemblyAttribute",
        "System.Security.Cryptography.CryptoConfig", "System.Security.SecurityManager", "System.Security.CodeAccessPermission", "System.Security.PermissionSet",
    };
    static readonly HashSet<string> DenyMethods = new HashSet<string>
    {
        "Exit", "FailFast", "Sleep", "Wait", "WaitOne", "WaitAll", "WaitAny", "Join", "Abort", "Suspend", "Resume", "Start", "Kill", "Delete", "Move", "Copy", "GetHashCode",
        "get_Now", "get_UtcNow", "get_Today", "NewGuid", "GetTempFileName", "GetTempPath", "get_CurrentDirectory", "set_CurrentDirectory", "GetRandomFileName", "Read", "ReadLine", "ReadToEnd",
        "Load", "LoadFrom", "LoadFile", "LoadWithPartialName", "GetCurrentProcess", "Finalize", "MemberwiseClone", "Invoke", "DynamicInvoke", "BeginInvoke", "EndInvoke", "Dispose", "Close",
        "InitializeLifetimeService", "GetLifetimeService", "CreateInstance", "CreateInstanceFrom", "ReadAllText", "ReadAllBytes", "ReadAllLines", "Run", "StartNew", "Flush",
    };
    static readonly HashSet<string> AllowIoTypes = new HashSet<string> { "Path", "StringReader", "StringWriter", "MemoryStream", "BinaryReader", "BinaryWriter", "TextReader", "TextWriter", "Stream", "SeekOrigin" };

    static readonly int MaxCombos = int.Parse(Environment.GetEnvironmentVariable("FUZZ_COMBOS") ?? "12");
    const int TimeoutMs = 4000;

    static Dictionary<Type, Func<object>[]> pool;

    static Func<object> V(object o) { return () => o; }

    static void InitPool()
    {
        var utc = new DateTime(2024, 2, 29, 13, 5, 9, DateTimeKind.Utc);
        pool = new Dictionary<Type, Func<object>[]>
        {
            { typeof(string), new[] { V(null), V(""), V("a"), V("Hello World"), V("  x\t"), V("\u0105\u0119\u015b"), V("a\0b"), V("{0}"), V("a,b;c"), V("1234.5"), V("2024-02-29"), V("http://u@h:81/p?q#f"), V("C:\\a\\..\\b.txt"), V("\ud800"), V("\u0130"), V("TITLE \u0131i"), V("-0"), V("1e5"), V("  12  "), V("<a x='1'>t</a>") } },
            { typeof(char), new[] { V('a'), V(' '), V('\0'), V('\u0105'), V('\ud800'), V('9'), V('\u0130'), V('\n') } },
            { typeof(bool), new[] { V(false), V(true) } },
            { typeof(byte), new[] { V((byte)0), V((byte)1), V((byte)127), V((byte)255) } },
            { typeof(sbyte), new[] { V((sbyte)0), V((sbyte)-1), V(sbyte.MinValue), V(sbyte.MaxValue) } },
            { typeof(short), new[] { V((short)0), V((short)-1), V(short.MinValue), V(short.MaxValue) } },
            { typeof(ushort), new[] { V((ushort)0), V((ushort)1), V(ushort.MaxValue) } },
            { typeof(int), new[] { V(0), V(1), V(-1), V(2), V(7), V(255), V(65536), V(int.MinValue), V(1000000) } },
            { typeof(uint), new[] { V(0u), V(1u), V(uint.MaxValue) } },
            { typeof(long), new[] { V(0L), V(1L), V(-1L), V(long.MinValue), V(long.MaxValue), V(4294967296L) } },
            { typeof(ulong), new[] { V(0UL), V(1UL), V(ulong.MaxValue) } },
            { typeof(float), new[] { V(0f), V(-0f), V(1.5f), V(float.NaN), V(float.PositiveInfinity), V(float.Epsilon), V(0.1f), V(float.MaxValue) } },
            { typeof(double), new[] { V(0.0), V(-0.0), V(1.5), V(double.NaN), V(double.PositiveInfinity), V(double.NegativeInfinity), V(double.Epsilon), V(0.1), V(1e308), V(-2.5), V(2.5), V(1.005) } },
            { typeof(decimal), new[] { V(0m), V(1.5m), V(-0.5m), V(decimal.MaxValue), V(0.0000001m), V(2.675m), V(decimal.MinValue) } },
            { typeof(DateTime), new[] { V(DateTime.MinValue), V(new DateTime(2024, 2, 29, 13, 5, 9)), V(DateTime.MaxValue), V(utc) } },
            { typeof(DateTimeOffset), new[] { V(new DateTimeOffset(utc)), V(DateTimeOffset.MinValue) } },
            { typeof(TimeSpan), new[] { V(TimeSpan.Zero), V(TimeSpan.FromDays(1.5)), V(TimeSpan.MinValue), V(TimeSpan.MaxValue), V(TimeSpan.FromMilliseconds(-1.5)) } },
            { typeof(Guid), new[] { V(Guid.Empty), V(new Guid("00112233-4455-6677-8899-aabbccddeeff")) } },
            { typeof(Version), new[] { V(new Version(1, 2, 3, 4)), V(new Version(0, 0)), V(null) } },
            { typeof(Uri), new[] { V(null), V(new Uri("http://example.com/a b?x=1#f")), V(new Uri("file:///C:/a/b.txt")), V(new Uri("/rel/p", UriKind.Relative)) } },
            { typeof(Encoding), new[] { V(Encoding.UTF8), V(Encoding.ASCII), V(Encoding.Unicode), V(Encoding.GetEncoding(28591)), V(Encoding.GetEncoding(1250)), V(Encoding.UTF32), V(null) } },
            { typeof(IFormatProvider), new[] { V(null), V(CultureInfo.InvariantCulture), V(new CultureInfo("pl-PL")), V(new CultureInfo("tr-TR")), V(new CultureInfo("de-DE")), V(new CultureInfo("ja-JP")) } },
            { typeof(CultureInfo), new[] { V(null), V(CultureInfo.InvariantCulture), V(new CultureInfo("pl-PL")), V(new CultureInfo("tr-TR")), V(new CultureInfo("de-DE")), V(new CultureInfo("ja-JP")) } },
            { typeof(byte[]), new[] { V(null), V(new byte[0]), V(new byte[] { 1, 2, 3 }), V(Enumerable.Range(0, 256).Select(i => (byte)i).ToArray()) } },
            { typeof(char[]), new[] { V(null), V(new char[0]), V("abc d".ToCharArray()), V(" ,;".ToCharArray()) } },
            { typeof(string[]), new[] { V(null), V(new string[0]), V(new[] { "a", "b" }), V(new[] { "x", null, "" }) } },
            { typeof(int[]), new[] { V(null), V(new int[0]), V(new[] { 3, 1, 2 }), V(new[] { 0, -1 }) } },
            { typeof(double[]), new[] { V(null), V(new double[0]), V(new[] { 3.0, 1.0, 2.0 }) } },
            { typeof(object[]), new[] { V(null), V(new object[0]), V(new object[] { 1, "a", null }) } },
            { typeof(Array), new[] { V(null), V(new[] { 3, 1, 2 }), V(new string[] { "b", "a" }) } },
            { typeof(object), new[] { V(null), V(1), V("s"), V(1.5), V(utc), V(new object()), V(true), V('c'), V(new int[] { 1 }) } },
            { typeof(Type), new[] { V(typeof(int)), V(typeof(string)), V(typeof(DateTime)), V(null), V(typeof(Dictionary<string, int>)), V(typeof(int[])) } },
            { typeof(Stream), new Func<object>[] { () => null, () => new MemoryStream(), () => new MemoryStream(new byte[] { 1, 2, 3, 4, 5 }), () => new MemoryStream(new byte[] { 1, 2 }, false) } },
            { typeof(MemoryStream), new Func<object>[] { () => new MemoryStream(), () => new MemoryStream(new byte[] { 1, 2, 3, 4, 5 }) } },
            { typeof(TextReader), new Func<object>[] { () => null, () => new StringReader("line1\nline2\r\nline3") } },
            { typeof(TextWriter), new Func<object>[] { () => null, () => new StringWriter() } },
            { typeof(StringBuilder), new Func<object>[] { () => new StringBuilder(), () => new StringBuilder("hello world", 64) } },
            { typeof(IEnumerable), new[] { V(null), V(new[] { 1, 2, 3 }), V(new[] { "a", "b" }) } },
            { typeof(IComparer), new[] { V(null), V(StringComparer.Ordinal) } },
            { typeof(StringComparer), new[] { V(null), V(StringComparer.Ordinal), V(StringComparer.OrdinalIgnoreCase), V(StringComparer.InvariantCulture) } },
            { typeof(IntPtr), new[] { V(IntPtr.Zero) } },
        };
    }

    static bool IsPointerLike(Type t) { return t.IsPointer || t.IsByRef && t.GetElementType().IsPointer || t == typeof(IntPtr) || t == typeof(UIntPtr) || t.IsByRefLike(); }
    static bool IsByRefLike(this Type t) { return t.Name.Contains("Span") || t.Name == "TypedReference" || t.Name == "ArgIterator" || t.Name == "RuntimeArgumentHandle"; }

    static Func<object>[] PoolFor(Type t)
    {
        if (t.IsByRef) t = t.GetElementType();
        Func<object>[] p;
        if (pool.TryGetValue(t, out p)) return p;
        if (t.IsEnum)
        {
            var vals = Enum.GetValues(t).Cast<object>().Take(8).ToList();
            vals.Add(Enum.ToObject(t, 0));
            if (t.IsDefined(typeof(FlagsAttribute), false)) vals.Add(Enum.ToObject(t, -1 & 0x7fffffff));
            else vals.Add(Enum.ToObject(t, 12345));
            return vals.Distinct().Select(v => V(v)).ToArray();
        }
        if (t.IsArray && t.GetArrayRank() == 1)
        {
            var et = t.GetElementType(); var ep = PoolFor(et);
            return new Func<object>[] { () => null, () => Array.CreateInstance(et, 0), () => { var a = Array.CreateInstance(et, 2); try { a.SetValue(ep[0](), 0); a.SetValue(ep[ep.Length - 1](), 1); } catch (Exception) { } return a; } };
        }
        if (t.IsValueType) return new Func<object>[] { () => Activator.CreateInstance(t) };
        if (t.IsInterface || t.IsAbstract || t.ContainsGenericParameters || typeof(Delegate).IsAssignableFrom(t)) return new Func<object>[] { () => null };
        var ctor = t.GetConstructor(Type.EmptyTypes);
        if (ctor != null) return new Func<object>[] { () => null, () => ctor.Invoke(null) };
        return new Func<object>[] { () => null };
    }

    static string Esc(string s, int cap)
    {
        var b = new StringBuilder();
        foreach (char c in s) { if (b.Length > cap) { b.Append("..."); break; } b.Append(c < 127 && c >= 32 && c != '\\' ? c.ToString() : "\\u" + ((int)c).ToString("x4")); }
        return b.ToString();
    }

    static string Fmt(object o, Type declared, int depth)
    {
        if (o == null) return "null";
        Type t = o.GetType();
        if (o is string) return "\"" + Esc((string)o, 300) + "\"";
        if (o is char) return "c:" + ((int)(char)o).ToString("x4");
        if (o is double) return "d:" + ((double)o).ToString("R", CultureInfo.InvariantCulture);
        if (o is float) return "f:" + ((float)o).ToString("R", CultureInfo.InvariantCulture);
        if (o is DateTime) return "dt:" + ((DateTime)o).Ticks + ":" + ((DateTime)o).Kind;
        if (o is Enum) return "e:" + Enum.Format(t, o, "G");
        if (t.IsPrimitive || o is decimal || o is TimeSpan || o is Guid || o is DateTimeOffset || o is System.Numerics.BigInteger) return t.Name + ":" + Esc(Convert.ToString(o, CultureInfo.InvariantCulture), 300);
        if (o is Version || o is Uri) return t.Name + ":" + Esc(o.ToString(), 300);
        if (o is Array || (o is IEnumerable && depth == 0 && t.Namespace != null && t.Namespace.StartsWith("System.Collections")))
        {
            var parts = new List<string>(); int n = 0;
            try { foreach (object e in (IEnumerable)o) { if (n++ >= 24) { parts.Add("..."); break; } parts.Add(Fmt(e, null, depth + 1)); } }
            catch (Exception ex) { parts.Add("ENUMTHROW:" + ex.GetType().FullName); }
            return "[" + string.Join(",", parts.ToArray()) + "]";
        }
        if (o is StringBuilder || o is StringWriter) return "sb:" + Esc(o.ToString(), 300);
        if (o is MemoryStream) { try { return "ms:" + Convert.ToBase64String(((MemoryStream)o).ToArray()); } catch (Exception) { return "ms:?"; } }
        return "obj:" + (declared != null && declared != typeof(object) ? declared.FullName : "object");
    }

    static string Sig(MethodBase m)
    {
        return m.DeclaringType.FullName + "::" + m.Name + "(" + string.Join(",", m.GetParameters().Select(p => p.ParameterType.ToString()).ToArray()) + ")";
    }

    static bool Allowed(Type t)
    {
        if (!t.IsVisible || t.ContainsGenericParameters && !t.IsGenericTypeDefinition) return false;
        if (t.IsGenericTypeDefinition) return false;
        string ns = t.Namespace ?? "";
        foreach (string d in DenyNamespaces) if (ns == d || ns.StartsWith(d + ".")) return false;
        Type top = t; while (top.DeclaringType != null) top = top.DeclaringType;
        if (DenyTypes.Contains(top.FullName)) return false;
        if (ns == "System.IO" && !AllowIoTypes.Contains(top.Name)) return false;
        if (typeof(Delegate).IsAssignableFrom(t) || typeof(Attribute).IsAssignableFrom(t) || typeof(Exception).IsAssignableFrom(t) && false) return false;
        return true;
    }

    static bool AllowedMethod(MethodBase m)
    {
        if (m.IsGenericMethodDefinition || m.ContainsGenericParameters) return false;
        string n = m.Name;
        if (DenyMethods.Contains(n) || n.StartsWith("Begin") || n.StartsWith("End") && n.Length > 3 && char.IsUpper(n[3]) || n.EndsWith("Async") || n.StartsWith("add_") || n.StartsWith("remove_")) return false;
        foreach (var p in m.GetParameters()) if (IsPointerLike(p.ParameterType) || p.ParameterType.IsByRef && p.ParameterType.GetElementType().IsByRefLike()) return false;
        if (m is MethodInfo && IsPointerLike(((MethodInfo)m).ReturnType)) return false;
        return true;
    }

    class Case { public string Id; public Func<object> Run; public Type Ret; }

    static IEnumerable<int[]> Combos(int[] sizes)
    {
        long total = 1; foreach (int s in sizes) { total *= Math.Max(1, s); if (total > 1000000) break; }
        if (sizes.Length == 0) { yield return new int[0]; yield break; }
        long n = Math.Min(total, MaxCombos);
        for (long i = 0; i < n; i++)
        {
            var c = new int[sizes.Length];
            if (total <= MaxCombos) { long r = i; for (int j = sizes.Length - 1; j >= 0; j--) { c[j] = (int)(r % sizes[j]); r /= sizes[j]; } }
            else for (int j = 0; j < c.Length; j++) c[j] = (int)((i * (2 * j + 1) + j * j) % sizes[j]);
            yield return c;
        }
    }

    static IEnumerable<Case> Cases(Assembly asm)
    {
        Type[] types;
        try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
        foreach (Type t in types.Where(Allowed).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            BindingFlags f = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var ctors = t.IsAbstract ? new ConstructorInfo[0] : t.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Where(AllowedMethod).OrderBy(c => Sig(c), StringComparer.Ordinal).ToArray();
            var methods = t.GetMethods(f).Where(AllowedMethod).OrderBy(Sig, StringComparer.Ordinal).ToList();
            // receivers: (ctor, arg combo) pairs, at most 3 per type; value types also get default(T)
            var receivers = new List<KeyValuePair<string, Func<object>>>();
            if (!t.IsAbstract && !t.IsInterface)
            {
                if (t.IsValueType) receivers.Add(new KeyValuePair<string, Func<object>>("default", () => Activator.CreateInstance(t)));
                foreach (var c in ctors)
                {
                    var ps = c.GetParameters().Select(p => PoolFor(p.ParameterType)).ToArray();
                    foreach (var combo in Combos(ps.Select(p => p.Length).ToArray()).Take(2))
                    {
                        var cc = c; var cb = combo;
                        receivers.Add(new KeyValuePair<string, Func<object>>(Sig(c) + "#" + string.Join(".", cb.Select(x => x.ToString()).ToArray()), () => cc.Invoke(cb.Select((x, i) => ps[i][x]()).ToArray())));
                        if (receivers.Count >= 3) break;
                    }
                    if (receivers.Count >= 3) break;
                }
                foreach (var c in ctors)
                {
                    var ps = c.GetParameters().Select(p => PoolFor(p.ParameterType)).ToArray();
                    foreach (var combo in Combos(ps.Select(p => p.Length).ToArray()))
                    {
                        var cc = c; var cb = combo;
                        yield return new Case { Id = "new " + Sig(c) + "#" + string.Join(".", cb.Select(x => x.ToString()).ToArray()), Ret = t, Run = () => Fmt(cc.Invoke(cb.Select((x, i) => ps[i][x]()).ToArray()), t, 0) };
                    }
                }
            }
            foreach (var m in methods)
            {
                var pis = m.GetParameters(); var ps = pis.Select(p => PoolFor(p.ParameterType)).ToArray();
                var rs = m.IsStatic ? new List<KeyValuePair<string, Func<object>>> { new KeyValuePair<string, Func<object>>("", null) } : receivers;
                foreach (var r in rs)
                    foreach (var combo in Combos(ps.Select(p => p.Length).ToArray()))
                    {
                        var mm = m; var cb = combo; var rf = r.Value; var pp = pis;
                        yield return new Case
                        {
                            Id = (m.IsStatic ? "" : r.Key + " . ") + Sig(m) + "#" + string.Join(".", cb.Select(x => x.ToString()).ToArray()),
                            Ret = m.ReturnType,
                            Run = () =>
                            {
                                object recv = rf == null ? null : rf();
                                object[] args = cb.Select((x, i) => ps[i][x]()).ToArray();
                                object res = mm.Invoke(recv, args);
                                var outs = new StringBuilder();
                                for (int i = 0; i < pp.Length; i++) if (pp[i].ParameterType.IsByRef) outs.Append(" ;").Append(Fmt(args[i], pp[i].ParameterType.GetElementType(), 0));
                                if (!mm.IsStatic && recv != null && recv.GetType().IsValueType == false && (recv is StringBuilder || recv is MemoryStream || recv is StringWriter)) outs.Append(" ;recv=").Append(Fmt(recv, null, 0));
                                return Fmt(res, mm.ReturnType, 0) + outs;
                            },
                        };
                    }
            }
        }
    }

    static void Main(string[] args)
    {
        InitPool();
        string only = Environment.GetEnvironmentVariable("FUZZ_ASSEMBLIES");
        string[] asms = (only ?? "mscorlib,System,System.Core,System.Xml,System.Numerics").Split(',');
        string token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=";
        var keys = new Dictionary<string, string> { { "System.Drawing", "b03f5f7f11d50a3a" }, { "System.Configuration", "b03f5f7f11d50a3a" } };
        int deadline = int.Parse(Environment.GetEnvironmentVariable("FUZZ_BUDGET_S") ?? "100000");
        int start = Environment.TickCount;
        foreach (string a in asms)
        {
            string key; if (!keys.TryGetValue(a, out key)) key = "b77a5c561934e089";
            string path = "fuzz_" + a + ".txt", done = path + ".done";
            if (File.Exists(done)) continue;
            Assembly asm = Assembly.Load(a + token + key);
            int skip = 0;
            if (File.Exists(path))
            {
                var lines = File.ReadAllLines(path, Encoding.ASCII);
                skip = lines.Length;
                if (skip > 0 && lines[skip - 1].IndexOf('\t') < 0) { var l = lines[skip - 1]; lines[skip - 1] = l + "\tCRASH-OR-HANG"; File.WriteAllLines(path, lines, Encoding.ASCII); }
            }
            using (var w = new StreamWriter(path, true, Encoding.ASCII) { AutoFlush = true, NewLine = "\n" })
            {
                int idx = 0;
                foreach (Case c in Cases(asm))
                {
                    if (idx++ < skip) continue;
                    if (Environment.TickCount - start > deadline * 1000) { Environment.Exit(0); }
                    w.Write(Esc(c.Id, 400));
                    string result = null;
                    var th = new Thread(() =>
                    {
                        try { result = "\t" + c.Run(); }
                        catch (TargetInvocationException e) { result = "\tTHROW " + e.InnerException.GetType().FullName + (Environment.GetEnvironmentVariable("FUZZ_MESSAGES") == "1" ? ": " + Esc((e.InnerException.Message ?? "").Replace("\r", "").Replace("\n", "|"), 160) : ""); }
                        catch (Exception e) { result = "\tHARNESS " + e.GetType().Name; }
                    }, 16 * 1024 * 1024);
                    th.Start();
                    if (!th.Join(TimeoutMs)) { w.Write("\tTIMEOUT\n"); Environment.Exit(3); }
                    w.Write(result.Length > 600 ? result.Substring(0, 600) + "\n" : result + "\n");
                }
            }
            File.WriteAllText(done, "ok");
        }
    }
}
