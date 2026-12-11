using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

static class Bcl
{
    static readonly StringBuilder Out = new StringBuilder();
    static void Case(string id, Func<object> body)
    {
        string r;
        try { r = Fmt(body()); } catch (Exception e) { r = "THROW " + e.GetType().FullName; }
        Out.Append(id).Append('\t').Append(r).Append('\n');
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + Esc((string)o) + "\"";
        if (o is System.Collections.IEnumerable) return "[" + string.Join(",", ((System.Collections.IEnumerable)o).Cast<object>().Select(Fmt).ToArray()) + "]";
        return o.GetType().Name + ":" + Esc(Convert.ToString(o, CultureInfo.InvariantCulture));
    }
    static string Esc(string s)
    {
        var b = new StringBuilder();
        foreach (char c in s) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }

    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        var pl = new CultureInfo("pl-PL"); var de = new CultureInfo("de-DE"); var tr = new CultureInfo("tr-TR");
        Case("fmt.double.R", () => 0.1 + 0.2);
        Case("fmt.double.pl", () => (1234567.891).ToString("N2", pl));
        Case("fmt.double.de.C", () => (1234.5).ToString("C", de));
        Case("fmt.float", () => 1.1f * 3);
        Case("fmt.decimal", () => 79228162514264337593543950335m / 3);
        Case("fmt.int.hex", () => (-255).ToString("X8"));
        Case("fmt.datetime.pl", () => new DateTime(2024, 2, 29, 13, 5, 9).ToString("F", pl));
        Case("fmt.datetime.de", () => new DateTime(2024, 2, 29, 13, 5, 9).ToString("D", de));
        Case("fmt.datetime.o", () => new DateTime(2024, 2, 29, 13, 5, 9, DateTimeKind.Utc).ToString("o"));
        Case("fmt.timespan", () => TimeSpan.FromSeconds(100000.5).ToString());
        Case("fmt.guid", () => new Guid("00112233-4455-6677-8899-aabbccddeeff").ToString("B"));
        Case("parse.double.pl", () => double.Parse("1 234,5", NumberStyles.Any, pl));
        Case("parse.date", () => DateTime.Parse("29/02/2024 10:11", de).Ticks);
        Case("parse.int.bad", () => int.Parse("12x"));
        Case("parse.tryparse", () => { int v; return new object[] { int.TryParse(" 42 ", out v), v }; });
        Case("str.upper.tr", () => "title ı i".ToUpper(tr));
        Case("str.compare.pl", () => string.Compare("ą", "b", pl, CompareOptions.None));
        Case("str.compare.ordic", () => string.Compare("Abc", "aBC", StringComparison.OrdinalIgnoreCase));
        Case("str.normalize", () => "\u00e9".Normalize(NormalizationForm.FormD).Length);
        Case("str.indexof.culture", () => "hello\u0000world".IndexOf("world", StringComparison.CurrentCulture));
        Case("str.format", () => string.Format("{0,10:F3}|{1,-8}|{2:P1}", Math.PI, "ab", 0.256));
        Case("enc.utf8.invalid", () => Encoding.UTF8.GetString(new byte[] { 0xff, 0x41, 0xc3 }));
        Case("enc.cp1250", () => Encoding.GetEncoding(1250).GetBytes("zażółć"));
        Case("enc.utf7", () => Encoding.UTF7.GetString(Encoding.UTF7.GetBytes("zażółć +")));
        Case("math.round", () => new object[] { Math.Round(2.5), Math.Round(-0.5), Math.Round(1.005, 2), Math.Round(2.675m, 2, MidpointRounding.AwayFromZero) });
        Case("math.special", () => new object[] { Math.Pow(0, 0), Math.Sqrt(-1), Math.Atan2(0, -0.0), double.MaxValue * 2 });
        Case("math.bigint", () => System.Numerics.BigInteger.Pow(7, 100).ToString());
        Case("conv.overflow", () => Convert.ToByte(300));
        Case("conv.base64", () => Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5 }, Base64FormattingOptions.InsertLineBreaks));
        Case("conv.double.nan", () => unchecked((int)Math.Sqrt(-1)));
        Case("path.combine", () => Path.Combine(@"C:\a", @"..\b", "c.txt"));
        Case("path.getfull", () => Path.GetFullPath(@"C:\a\..\b\.\c"));
        Case("path.invalid", () => Path.GetInvalidFileNameChars().Length);
        Case("path.ext", () => Path.GetExtension("a.b.c"));
        Case("uri.parse", () => { var u = new Uri("http://User@Example.COM:80/a/%7Eb/../c?x=1#f"); return new object[] { u.AbsoluteUri, u.Host, u.Port, u.PathAndQuery, u.Fragment }; });
        Case("uri.file", () => new Uri(@"C:\a b\c#d.txt").AbsoluteUri);
        Case("regex.basic", () => Regex.Replace("a1b22c333", @"\d+", m => "<" + m.Length + ">"));
        Case("regex.unicode", () => Regex.Matches("zażółć gęślą", @"\w+").Count);
        Case("regex.options", () => Regex.IsMatch("ABC", "abc", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        Case("linq.group", () => Enumerable.Range(1, 20).GroupBy(x => x % 3).Select(g => g.Key + ":" + g.Sum()));
        Case("linq.orderby", () => new[] { "b", "B", "a", "A", "ą" }.OrderBy(x => x, StringComparer.Create(pl, false)));
        Case("coll.dict.order", () => { var d = new Dictionary<int, int>(); for (int i = 0; i < 5; i++) d[i] = i; d.Remove(2); d[9] = 9; return d.Keys; });
        Case("coll.hash.string", () => "abc".GetHashCode() == "abc".GetHashCode());
        Case("coll.sortedset", () => new SortedSet<string>(new[] { "x", "a", "m" }));
        Case("xml.parse", () => { var d = new XmlDocument(); d.LoadXml("<a x='1'><b>t&amp;</b><!--c--></a>"); return d.OuterXml; });
        Case("xml.write", () => { var sw = new StringWriter(); using (var w = XmlWriter.Create(sw, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true })) { w.WriteStartElement("r"); w.WriteAttributeString("a", "<\">"); w.WriteString("x\ty"); w.WriteEndElement(); } return sw.ToString(); });
        Case("xml.bad", () => { var d = new XmlDocument(); d.LoadXml("<a><b></a>"); return 1; });
        Case("xml.serializer", () => { var s = new System.Xml.Serialization.XmlSerializer(typeof(List<int>)); var sw = new StringWriter(); s.Serialize(sw, new List<int> { 1, 2 }); return sw.ToString(); });
        Case("io.file", () => { string p = Path.GetTempFileName(); File.WriteAllText(p, "a\r\nb\n", Encoding.UTF8); var r = new object[] { File.ReadAllBytes(p).Length, File.ReadAllLines(p).Length }; File.Delete(p); return r; });
        Case("io.notfound", () => File.ReadAllText(@"C:\definitely\missing.txt"));
        Case("io.memory", () => { var ms = new MemoryStream(); var bw = new BinaryWriter(ms); bw.Write(1.5); bw.Write("zażółć"); return ms.ToArray(); });
        Case("io.gzip", () => { var ms = new MemoryStream(); using (var g = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Compress, true)) g.Write(new byte[1000], 0, 1000); return ms.Length > 10; });
        Case("refl.types", () => typeof(object).Assembly.GetTypes().Length > 1000);
        Case("refl.int", () => typeof(int).GetMethods().Select(m => m.Name).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        Case("refl.assembly", () => typeof(object).Assembly.GetName().Version.ToString());
        Case("env.version", () => Environment.Version.ToString());
        Case("env.newline", () => Environment.NewLine.Length);
        Case("env.os", () => Environment.OSVersion.Platform.ToString());
        Case("sec.sha1", () => BitConverter.ToString(System.Security.Cryptography.SHA1.Create().ComputeHash(new byte[] { 1, 2, 3 })));
        Case("sec.aes", () => { using (var a = System.Security.Cryptography.Aes.Create()) { a.Key = new byte[16]; a.IV = new byte[16]; return BitConverter.ToString(a.CreateEncryptor().TransformFinalBlock(new byte[16], 0, 16)); } });
        Case("sec.rsa", () => { using (var r = new System.Security.Cryptography.RSACryptoServiceProvider(1024)) return r.KeySize; });
        Case("sec.identity", () => System.Security.Principal.WindowsIdentity.GetCurrent().IsAuthenticated);
        Case("thread.pool", () => { int n = 0; var cd = new System.Threading.CountdownEvent(8); for (int i = 0; i < 8; i++) System.Threading.ThreadPool.QueueUserWorkItem(_ => { System.Threading.Interlocked.Increment(ref n); cd.Signal(); }); cd.Wait(); return n; });
        Case("task.basic", () => System.Threading.Tasks.Task.Run(() => 6 * 7).Result);
        Case("task.exc", () => System.Threading.Tasks.Task.Run<int>((Func<int>)(() => { throw new InvalidOperationException(); })).Result);
        Case("exc.stack", () => { try { throw new ArgumentNullException("p"); } catch (Exception e) { return new object[] { e.Message, ((ArgumentException)e).ParamName, e.HResult }; } });
        Case("exc.hresult", () => new object[] { new System.IO.FileNotFoundException().HResult, new UnauthorizedAccessException().HResult, new DivideByZeroException().HResult });
        Case("exc.int.div", () => { int z = 0; return 1 / z; });
        Case("exc.cast", () => { object o = "s"; return (int)o; });
        Case("exc.msg.nullref", () => { string s = null; try { return s.Length; } catch (NullReferenceException e) { return e.Message; } });
        Case("gc.collect", () => { GC.Collect(); GC.WaitForPendingFinalizers(); return GC.MaxGeneration; });
        Case("delegate.multicast", () => { var l = new List<int>(); Action a = () => l.Add(1); a += () => l.Add(2); a(); return l; });
        Case("ser.binary", () => { var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, new List<string> { "a", "b" }); ms.Position = 0; return bf.Deserialize(ms); });
        Case("ser.datacontract", () => { var s = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(int[])); var ms = new MemoryStream(); s.WriteObject(ms, new[] { 1, 2 }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("appdomain.create", () => { var d = AppDomain.CreateDomain("x"); string n = d.FriendlyName; AppDomain.Unload(d); return n; });
        Case("reg.read", () => Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion").GetValue("ProductName") != null);
        Case("pinvoke.kernel32", () => { var sb = new StringBuilder(260); return GetSystemDirectory(sb, 260) > 0; });
        Case("config.appsettings", () => System.Configuration.ConfigurationManager.AppSettings.Count);
        Case("tz.local", () => new object[] { TimeZoneInfo.Local.Id, TimeZoneInfo.Local.BaseUtcOffset.ToString(), TimeZoneInfo.Local.SupportsDaylightSavingTime, TimeZoneInfo.Local.StandardName, TimeZoneInfo.Local.DisplayName });
        Case("tz.offset", () => new object[] { TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 7, 1)).ToString(), TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 1, 1)).ToString(), TimeZone.CurrentTimeZone.StandardName });
        Case("tz.find", () => { var z = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time"); return new object[] { z.BaseUtcOffset.ToString(), z.GetUtcOffset(new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Utc)).ToString(), z.DaylightName }; });
        Case("tz.legacy", () => new object[] { TimeZone.CurrentTimeZone.GetUtcOffset(new DateTime(2024, 2, 29, 13, 5, 9)).ToString(), TimeZone.CurrentTimeZone.IsDaylightSavingTime(new DateTime(2024, 7, 1)) });
        Case("xmlconvert.unspec", () => System.Xml.XmlConvert.ToString(new DateTime(2024, 2, 29, 13, 5, 9)));
        Case("xmlconvert.utc", () => System.Xml.XmlConvert.ToString(new DateTime(2024, 2, 29, 13, 5, 9, DateTimeKind.Utc)));
        Case("xmlconvert.local", () => System.Xml.XmlConvert.ToString(new DateTime(2024, 2, 29, 13, 5, 9, DateTimeKind.Local)));
        Case("xmlconvert.local.mode", () => System.Xml.XmlConvert.ToString(new DateTime(2024, 2, 29, 13, 5, 9), System.Xml.XmlDateTimeSerializationMode.Local));
        Case("xmlconvert.roundtrip", () => System.Xml.XmlConvert.ToString(new DateTime(2024, 2, 29, 13, 5, 9), System.Xml.XmlDateTimeSerializationMode.RoundtripKind));
        Case("xmlconvert.todatetime", () => System.Xml.XmlConvert.ToDateTime("2024-02-29T13:05:09+05:00", System.Xml.XmlDateTimeSerializationMode.Local).ToString("o"));
        Case("tz.list", () => TimeZoneInfo.GetSystemTimeZones().Count > 50);
        Case("tz.convert", () => TimeZoneInfo.ConvertTimeFromUtc(new DateTime(2024, 3, 31, 1, 30, 0, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time")).ToString("o"));
        Case("tz.datetime.local", () => new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc).ToLocalTime().ToString("o"));
        Case("net.dns.local", () => System.Net.Dns.GetHostEntry("localhost").AddressList.Length > 0);
        Case("net.ipaddress", () => System.Net.IPAddress.Parse("::1").ToString());

        Console.OutputEncoding = Encoding.ASCII;
        Console.Out.Write(Out.ToString());
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetSystemDirectory(StringBuilder sb, int n);
}
