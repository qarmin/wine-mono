using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Humanizer;
using Autofac;
using Ninject;
using Polly;
using Markdig;
using FluentValidation;
// Exercises popular NuGet libraries (net4x/netstandard2.0 builds) and prints deterministic results; run through apps.sh LAUNCH=libs1.exe on both runtimes.
class Poco { public int Id { get; set; } public string Name { get; set; } public DateTime When { get; set; } public decimal Price { get; set; } public List<string> Tags { get; set; } public double[] Vals { get; set; } }
class P {
    static void T(string id, Func<object> a) {
        string r;
        try { r = Convert.ToString(a(), System.Globalization.CultureInfo.InvariantCulture); } catch (Exception e) { var x = e; while (x.InnerException != null && (x is System.Reflection.TargetInvocationException || x is TypeInitializationException)) x = x.InnerException; r = "EXC " + x.GetType().Name + ": " + x.Message.Split('\n')[0]; }
        Console.WriteLine(id + "\t" + (r ?? "null").Replace("\r", "\\r").Replace("\n", "\\n"));
        Console.Out.Flush();
    }
    static Poco Sample() { return new Poco { Id = 7, Name = "caf\u00e9 \"q\"", When = new DateTime(2020, 2, 29, 13, 5, 7, DateTimeKind.Utc), Price = 12.50m, Tags = new List<string> { "a", "b" }, Vals = new[] { 1.5, 2.25, 1e-7 } }; }
    static void Main() {
        T("json.serialize", () => Newtonsoft.Json.JsonConvert.SerializeObject(Sample()));
        T("json.serialize.indented", () => Newtonsoft.Json.JsonConvert.SerializeObject(Sample(), Newtonsoft.Json.Formatting.Indented));
        T("json.roundtrip", () => { var p = Newtonsoft.Json.JsonConvert.DeserializeObject<Poco>(Newtonsoft.Json.JsonConvert.SerializeObject(Sample())); return p.Name + p.When.Ticks + p.Price + p.Tags.Count + p.Vals[2]; });
        T("json.jobject", () => { var o = Newtonsoft.Json.Linq.JObject.Parse("{\"a\":[1,2,{\"b\":null}],\"c\":1.0E+3,\"d\":\"2020-01-01T00:00:00Z\"}"); return o["a"][2]["b"].Type + " " + o["c"] + " " + o["d"].Type + " " + o.SelectToken("$.a[1]"); });
        T("json.dynamic", () => { dynamic d = Newtonsoft.Json.JsonConvert.DeserializeObject("{\"x\":{\"y\":[3,4]}}"); return d.x.y[1] + 1; });
        T("json.dictionary", () => string.Join(",", Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, int>>("{\"b\":2,\"a\":1}").Select(kv => kv.Key + kv.Value)));
        T("json.bson", () => { var ms = new MemoryStream(); new Newtonsoft.Json.Bson.BsonWriter(ms).WriteValue(1); return ms.Length; });
        T("json.datetime.local", () => Newtonsoft.Json.JsonConvert.SerializeObject(new DateTime(2020, 5, 5, 5, 5, 5, DateTimeKind.Local)));
        T("json.error", () => { try { Newtonsoft.Json.JsonConvert.DeserializeObject<Poco>("{\"Id\":\"abc\"}"); return "no"; } catch (Newtonsoft.Json.JsonException e) { return e.Message; } });
        T("json.schema.like", () => Newtonsoft.Json.JsonConvert.SerializeObject(new { A = 1, B = new[] { 1, 2 }, C = (string)null }, new Newtonsoft.Json.JsonSerializerSettings { NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore, ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() }));
        T("csv.write", () => { var sw = new StringWriter(); using (var c = new CsvHelper.CsvWriter(sw, System.Globalization.CultureInfo.InvariantCulture)) c.WriteRecords(new[] { Sample() }); return sw.ToString(); });
        T("csv.read", () => { var r = new CsvHelper.CsvReader(new StringReader("Id,Name,Price\n1,\"a,b\",3.5\n2,c,4\n"), new CsvHelper.Configuration.CsvConfiguration(System.Globalization.CultureInfo.InvariantCulture) { HeaderValidated = null, MissingFieldFound = null }); return string.Join("|", r.GetRecords<Poco>().Select(p => p.Id + p.Name + p.Price)); });
        T("yaml.serialize", () => new YamlDotNet.Serialization.SerializerBuilder().Build().Serialize(new Dictionary<string, object> { { "a", 1 }, { "b", new[] { "x", "y" } }, { "c", Sample().Name } }));
        T("yaml.deserialize", () => new YamlDotNet.Serialization.DeserializerBuilder().Build().Deserialize<Dictionary<string, object>>("a: 1\nb: [x, y]\nc: 'q'\n").Count);
        T("markdig", () => Markdig.Markdown.ToHtml("# Hi\n\n* a\n* **b** `c`\n\n| x | y |\n|---|---|\n| 1 | 2 |\n", new Markdig.MarkdownPipelineBuilder().UseAdvancedExtensions().Build()));
        T("html.agility", () => { var d = new HtmlAgilityPack.HtmlDocument(); d.LoadHtml("<html><body><div class=a><p>x</p><p>y &amp; z</p></div></body></html>"); return string.Join("|", d.DocumentNode.SelectNodes("//div[@class='a']/p").Select(n => n.InnerText)); });
        T("humanizer", () => "some_underscored-text".Humanize() + "|" + 1234.ToWords() + "|" + "person".Pluralize() + "|" + TimeSpan.FromMinutes(135).Humanize() + "|" + 1.5.Megabytes().ToString());
        T("jint", () => new Jint.Engine().Evaluate("var s=0; for (var i=0;i<10;i++) s+=i*i; var o={a:[1,2,3].map(function(x){return x*2}), t:'x'.repeat(3)}; JSON.stringify(o)+s").ToString());
        T("ncalc", () => new NCalc.Expression("2 * (3 + Max(4, 5)) / 4 + Sqrt(16)").Evaluate());
        T("mathnet.matrix", () => { var m = MathNet.Numerics.LinearAlgebra.Matrix<double>.Build.DenseOfArray(new double[,] { { 4, 3 }, { 6, 3 } }); return m.Inverse().ToString() + m.Determinant() + m.Svd().S.ToString(); });
        T("mathnet.stats", () => { var d = new double[] { 1, 2, 3, 4, 10.5 }; return MathNet.Numerics.Statistics.Statistics.StandardDeviation(d) + " " + MathNet.Numerics.Statistics.Statistics.Median(d) + " " + MathNet.Numerics.SpecialFunctions.Gamma(5.5) + " " + MathNet.Numerics.Fit.Line(new double[] { 1, 2, 3 }, new double[] { 2, 4.1, 5.9 }).Item2; });
        T("mathnet.fft", () => { var c = Enumerable.Range(0, 8).Select(i => new System.Numerics.Complex(i, 0)).ToArray(); MathNet.Numerics.IntegralTransforms.Fourier.Forward(c); return string.Join(" ", c.Select(x => x.ToString("F3"))); });
        T("mathnet.distribution", () => { var n = new MathNet.Numerics.Distributions.Normal(0, 1, new Random(5)); return n.Sample() + " " + MathNet.Numerics.Distributions.Normal.CDF(0, 1, 1.96) + " " + new MathNet.Numerics.Distributions.Poisson(3, new Random(1)).Sample(); });
        T("sharpziplib", () => { var ms = new MemoryStream(); using (var z = new ICSharpCode.SharpZipLib.Zip.ZipOutputStream(ms) { IsStreamOwner = false }) { z.PutNextEntry(new ICSharpCode.SharpZipLib.Zip.ZipEntry("a.txt") { DateTime = new DateTime(2020, 1, 1) }); var b = Encoding.UTF8.GetBytes(new string('x', 1000)); z.Write(b, 0, b.Length); z.CloseEntry(); } ms.Position = 0; var zf = new ICSharpCode.SharpZipLib.Zip.ZipInputStream(ms); var e = zf.GetNextEntry(); var o = new MemoryStream(); zf.CopyTo(o); return e.Name + o.Length + " " + ms.Length; });
        T("sharpziplib.gzip", () => { var ms = new MemoryStream(); using (var g = new ICSharpCode.SharpZipLib.GZip.GZipOutputStream(ms) { IsStreamOwner = false }) { var b = Encoding.UTF8.GetBytes(new string('y', 5000)); g.Write(b, 0, b.Length); } return ms.Length; });
        T("sharpziplib.tar", () => { var ms = new MemoryStream(); using (var t = new ICSharpCode.SharpZipLib.Tar.TarOutputStream(ms, Encoding.UTF8) { IsStreamOwner = false }) { var e = ICSharpCode.SharpZipLib.Tar.TarEntry.CreateTarEntry("f.txt"); e.Size = 3; e.ModTime = new DateTime(2020, 1, 1); t.PutNextEntry(e); t.Write(new byte[] { 1, 2, 3 }, 0, 3); t.CloseEntry(); } return ms.Length; });
        T("automapper", () => { var cfg = new AutoMapper.MapperConfiguration(c => c.CreateMap<Poco, Poco>().ForMember(d => d.Name, o => o.MapFrom(s => s.Name.ToUpper()))); return cfg.CreateMapper().Map<Poco>(Sample()).Name; });
        T("castle.proxy", () => { var g = new Castle.DynamicProxy.ProxyGenerator(); var log = new List<string>(); var p = g.CreateClassProxy<List<int>>(new Interceptor(log)); p.Add(1); return string.Join(",", log) + p.Count; });
        T("moq", () => { var m = new Moq.Mock<IDisposable>(); m.Object.Dispose(); m.Verify(x => x.Dispose(), Moq.Times.Once()); var f = new Moq.Mock<IComparable<int>>(); f.Setup(x => x.CompareTo(Moq.It.IsAny<int>())).Returns(42); return f.Object.CompareTo(5); });
        T("autofac", () => { var b = new Autofac.ContainerBuilder(); b.RegisterType<Svc>().As<ISvc>().SingleInstance(); b.Register(c => new Cons(c.Resolve<ISvc>())); var c2 = b.Build(); return c2.Resolve<Cons>().S.Name() + (c2.Resolve<ISvc>() == c2.Resolve<ISvc>()); });
        T("ninject", () => { using (var k = new Ninject.StandardKernel()) { k.Bind<ISvc>().To<Svc>(); return k.Get<ISvc>().Name(); } });
        T("nlog", () => { var cfg = new NLog.Config.LoggingConfiguration(); var mt = new NLog.Targets.MemoryTarget("m") { Layout = "${level}|${message}|${logger}" }; cfg.AddRule(NLog.LogLevel.Debug, NLog.LogLevel.Fatal, mt); NLog.LogManager.Configuration = cfg; var l = NLog.LogManager.GetLogger("L"); l.Info("hi {0}", 5); l.Error(new Exception("boom"), "bad"); return string.Join(";", mt.Logs); });
        T("log4net", () => { var repo = log4net.LogManager.CreateRepository("r"); var app = new log4net.Appender.MemoryAppender { Layout = new log4net.Layout.PatternLayout("%level %logger %message") }; app.ActivateOptions(); log4net.Config.BasicConfigurator.Configure(repo, app); log4net.LogManager.GetLogger("r", "X").Warn("careful"); return app.GetEvents().Length + " " + app.GetEvents()[0].RenderedMessage; });
        T("fluentvalidation", () => { var v = new PocoValidator(); var r = v.Validate(new Poco { Id = -1, Name = "" }); return string.Join("|", r.Errors.Select(e => e.PropertyName + ":" + e.ErrorMessage)); });
        T("polly", () => { int n = 0; var res = Polly.Policy.Handle<InvalidOperationException>().Retry(3).Execute(() => { if (++n < 3) throw new InvalidOperationException(); return n; }); return res; });
        T("dapper.types", () => { var cn = new System.Data.SqlClient.SqlConnection(); return Dapper.SqlMapper.GetTypeMap(typeof(Poco)).GetMember("Name") != null; });
        T("protobuf", () => { var ms = new MemoryStream(); ProtoBuf.Serializer.Serialize(ms, new PB { A = 150, B = "testing", C = new[] { 1, 2, 3 } }); var d = ProtoBuf.Serializer.Deserialize<PB>(new MemoryStream(ms.ToArray())); return BitConverter.ToString(ms.ToArray()) + d.B + d.C.Length; });
        T("messagepack", () => { var b = MessagePack.MessagePackSerializer.Serialize(new MP { A = 5, B = "x\u00e9", C = new List<double> { 1.5 } }); return BitConverter.ToString(b) + MessagePack.MessagePackSerializer.Deserialize<MP>(b).B; });
        T("litedb", () => { using (var db = new LiteDB.LiteDatabase(new MemoryStream())) { var c = db.GetCollection<Poco>("p"); c.Insert(Sample()); c.EnsureIndex(x => x.Name); return c.Count() + c.FindOne(x => x.Id == 7).Name; } });
        T("antlr", () => { var s = new Antlr4.Runtime.AntlrInputStream("hello world"); return s.Size + " " + s.GetText(Antlr4.Runtime.Misc.Interval.Of(0, 4)); });
        T("cecil", () => { var a = Mono.Cecil.AssemblyDefinition.ReadAssembly(typeof(P).Assembly.Location); return a.Name.Name + " " + a.MainModule.Types.Count + " " + a.MainModule.GetType("P").Methods.Count; });
        T("cecil.mscorlib", () => { var a = Mono.Cecil.AssemblyDefinition.ReadAssembly(typeof(object).Assembly.Location); return a.MainModule.Types.Count > 100; });
        T("nunit", () => { try { NUnit.Framework.Assert.That(1 + 1, NUnit.Framework.Is.EqualTo(3)); return "no"; } catch (NUnit.Framework.AssertionException e) { return e.Message.Replace("\n", "|"); } });
        T("pdfsharp", () => { var d = new PdfSharp.Pdf.PdfDocument(); d.Info.Title = "t"; var pg = d.AddPage(); var g = PdfSharp.Drawing.XGraphics.FromPdfPage(pg); g.DrawString("Hello", new PdfSharp.Drawing.XFont("Arial", 20), PdfSharp.Drawing.XBrushes.Black, 50, 50); var ms = new MemoryStream(); d.Save(ms, false); return ms.Length > 500; });
        T("npoi.xls", () => { var wb = new NPOI.HSSF.UserModel.HSSFWorkbook(); var s = wb.CreateSheet("S"); s.CreateRow(0).CreateCell(0).SetCellValue(3.5); s.GetRow(0).CreateCell(1).SetCellFormula("A1*2"); var ms = new MemoryStream(); wb.Write(ms); var wb2 = new NPOI.HSSF.UserModel.HSSFWorkbook(new MemoryStream(ms.ToArray())); var e = new NPOI.HSSF.UserModel.HSSFFormulaEvaluator(wb2); return ms.Length + " " + e.Evaluate(wb2.GetSheetAt(0).GetRow(0).GetCell(1)).NumberValue; });
        T("npoi.xlsx", () => { var wb = new NPOI.XSSF.UserModel.XSSFWorkbook(); var s = wb.CreateSheet("S"); s.CreateRow(0).CreateCell(0).SetCellValue("txt"); var ms = new MemoryStream(); wb.Write(ms, true); var wb2 = new NPOI.XSSF.UserModel.XSSFWorkbook(new MemoryStream(ms.ToArray())); return wb2.GetSheetAt(0).GetRow(0).GetCell(0).StringCellValue; });
        T("closedxml", () => { var wb = new ClosedXML.Excel.XLWorkbook(); var ws = wb.AddWorksheet("S"); ws.Cell("A1").Value = 5; ws.Cell("A2").FormulaA1 = "A1*3"; ws.Cell("B1").Value = new DateTime(2020, 1, 2); var ms = new MemoryStream(); wb.SaveAs(ms); var wb2 = new ClosedXML.Excel.XLWorkbook(new MemoryStream(ms.ToArray())); return wb2.Worksheet(1).Cell("A2").Value + " " + wb2.Worksheet(1).Cell("A1").Value; });
        T("epplus", () => { using (var p = new OfficeOpenXml.ExcelPackage()) { var ws = p.Workbook.Worksheets.Add("S"); ws.Cells["A1"].Value = 2; ws.Cells["A2"].Formula = "A1+5"; return ws.Cells["A2"].Formula; } });
        T("roslyn", () => { var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("class C { public static int F(int x) { return x * 6; } }"); var comp = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("dyn", new[] { tree }, new[] { Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }, new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary)); var ms = new MemoryStream(); var r = comp.Emit(ms); if (!r.Success) return string.Join("|", r.Diagnostics.Select(d => d.ToString())); var a = System.Reflection.Assembly.Load(ms.ToArray()); return a.GetType("C").GetMethod("F").Invoke(null, new object[] { 7 }); });
        T("roslyn.diag", () => { var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("class C { int x = \"s\"; void M() { undefined(); } }"); var comp = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("dyn", new[] { tree }, new[] { Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }); return string.Join("|", comp.GetDiagnostics().Select(d => d.Id)); });
    }
}
class Interceptor : Castle.DynamicProxy.IInterceptor { List<string> l; public Interceptor(List<string> l) { this.l = l; } public void Intercept(Castle.DynamicProxy.IInvocation i) { l.Add(i.Method.Name); i.Proceed(); } }
interface ISvc { string Name(); } class Svc : ISvc { public string Name() { return "svc"; } } class Cons { public ISvc S; public Cons(ISvc s) { S = s; } }
class PocoValidator : FluentValidation.AbstractValidator<Poco> { public PocoValidator() { RuleFor(x => x.Id).GreaterThan(0); RuleFor(x => x.Name).NotEmpty().MinimumLength(3); } }
[ProtoBuf.ProtoContract] class PB { [ProtoBuf.ProtoMember(1)] public int A; [ProtoBuf.ProtoMember(2)] public string B; [ProtoBuf.ProtoMember(3)] public int[] C; }
[MessagePack.MessagePackObject] public class MP { [MessagePack.Key(0)] public int A; [MessagePack.Key(1)] public string B; [MessagePack.Key(2)] public List<double> C; }
