using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Archives.Tar;
using SharpCompress.Common;
using SharpCompress.Compressors;
using SharpCompress.Compressors.BZip2;
using SharpCompress.Compressors.LZMA;
using SharpCompress.Readers;
using SharpCompress.Writers;
using QRCoder;
using ZXing;
using ZXing.Common;
using Bogus;
using Sprache;
using K4os.Compression.LZ4;
using MoreLinq;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
// Third set of NuGet libraries (SharpCompress, QRCoder, ZXing.Net, Bogus, Sprache, LZ4, MoreLinq, Google.Protobuf, Svg.NET); run through apps.sh LAUNCH=libs4.exe on both runtimes.
class P {
    static string Sha(byte[] b) { using (var s = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").Substring(0, 16); }
    static void T(string id, Func<object> a) {
        string r;
        try { r = Convert.ToString(a(), System.Globalization.CultureInfo.InvariantCulture); } catch (Exception e) { var x = e; while (x.InnerException != null && x is System.Reflection.TargetInvocationException) x = x.InnerException; r = "THROW " + x.GetType().FullName + " | " + x.Message; }
        Console.WriteLine(id + "\t" + (r ?? "null").Replace("\r", "").Replace("\n", "\\n")); Console.Out.Flush();
    }
    static byte[] Data(int n, int seed) { var r = new Random(seed); var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = (byte)(r.Next(8) < 6 ? 'a' + r.Next(6) : r.Next(256)); return b; }
    static string BmpHash(Bitmap b) { var ms = new MemoryStream(); var raw = new List<byte>(); for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { var c = b.GetPixel(x, y); raw.Add(c.A); raw.Add(c.R); raw.Add(c.G); raw.Add(c.B); } return Sha(raw.ToArray()); }
    static void Main() {
        T("sc.zip.roundtrip", () => {
            var ms = new MemoryStream();
            using (var z = ZipArchive.Create()) { z.AddEntry("a.txt", new MemoryStream(Data(5000, 1))); z.AddEntry("dir/b.bin", new MemoryStream(Data(70000, 2))); z.SaveTo(ms, new WriterOptions(CompressionType.Deflate)); }
            ms.Position = 0; var sb = new StringBuilder();
            using (var z = ZipArchive.Open(ms)) foreach (var e in z.Entries) { var o = new MemoryStream(); using (var s = e.OpenEntryStream()) s.CopyTo(o); sb.Append(e.Key + ":" + e.Size + ":" + e.CompressedSize + ":" + Sha(o.ToArray()) + ";"); }
            return sb.ToString() + ms.Length;
        });
        T("sc.zip.deflate.size", () => { var ms = new MemoryStream(); using (var z = ZipArchive.Create()) { z.AddEntry("a", new MemoryStream(Data(20000, 3))); z.SaveTo(ms, CompressionType.Deflate); } return ms.Length + " " + Sha(ms.ToArray().Skip(30).Take(100).ToArray()); });
        T("sc.tar.roundtrip", () => {
            var ms = new MemoryStream();
            using (var t = TarArchive.Create()) { t.AddEntry("x/y.txt", new MemoryStream(Data(1234, 4))); t.SaveTo(ms, new WriterOptions(CompressionType.None)); }
            ms.Position = 0; var sb = new StringBuilder();
            using (var t = TarArchive.Open(ms)) foreach (var e in t.Entries) sb.Append(e.Key + ":" + e.Size + ";");
            return sb + " " + ms.Length;
        });
        T("sc.bzip2", () => { var src = Data(30000, 5); var ms = new MemoryStream(); using (var b = new BZip2Stream(ms, CompressionMode.Compress, true)) b.Write(src, 0, src.Length); var comp = ms.ToArray(); var o = new MemoryStream(); using (var b = new BZip2Stream(new MemoryStream(comp), CompressionMode.Decompress, false)) b.CopyTo(o); return comp.Length + " " + Sha(comp) + " " + (Sha(o.ToArray()) == Sha(src)); });
        T("sc.lzma", () => { var src = Data(30000, 6); var ms = new MemoryStream(); var enc = new LzmaStream(new LzmaEncoderProperties(), false, ms); enc.Write(src, 0, src.Length); enc.Dispose(); var comp = ms.ToArray(); return comp.Length + " " + Sha(comp); });
        T("sc.gzip.reader", () => {
            var ms = new MemoryStream(); using (var g = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Compress, true)) { var d = Data(5000, 7); g.Write(d, 0, d.Length); }
            ms.Position = 0; using (var r = ReaderFactory.Open(ms)) { var n = 0; while (r.MoveToNextEntry()) { var o = new MemoryStream(); r.WriteEntryTo(o); n += (int)o.Length; } return n + " " + r.ArchiveType; }
        });
        T("qr.matrix", () => {
            var sb = new StringBuilder();
            foreach (var ecc in new[] { QRCodeGenerator.ECCLevel.L, QRCodeGenerator.ECCLevel.M, QRCodeGenerator.ECCLevel.Q, QRCodeGenerator.ECCLevel.H })
                using (var g = new QRCodeGenerator()) using (var d = g.CreateQrCode("Hello, wine-mono 12345 ąę", ecc)) { var m = d.ModuleMatrix; var bytes = new List<byte>(); foreach (var row in m) foreach (bool bit in row) bytes.Add((byte)(bit ? 1 : 0)); sb.Append(m.Count + ":" + Sha(bytes.ToArray()) + ";"); }
            return sb.ToString();
        });
        T("qr.bitmap", () => { using (var g = new QRCodeGenerator()) using (var d = g.CreateQrCode("https://example.com/path?q=1", QRCodeGenerator.ECCLevel.M)) using (var q = new QRCode(d)) using (var bmp = q.GetGraphic(6)) return bmp.Width + "x" + bmp.Height + " " + BmpHash(bmp); });
        T("qr.ascii", () => { using (var g = new QRCodeGenerator()) using (var d = g.CreateQrCode("abc", QRCodeGenerator.ECCLevel.L)) return Sha(Encoding.UTF8.GetBytes(string.Join("\n", new AsciiQRCode(d).GetGraphic(1)))); });
        T("zxing.encode", () => {
            var sb = new StringBuilder();
            foreach (var f in new[] { BarcodeFormat.QR_CODE, BarcodeFormat.CODE_128, BarcodeFormat.EAN_13, BarcodeFormat.DATA_MATRIX, BarcodeFormat.PDF_417, BarcodeFormat.AZTEC, BarcodeFormat.CODE_39, BarcodeFormat.ITF }) {
                try { var w = new BarcodeWriter<BitMatrix>() ; var bm = new MultiFormatWriter().encode(f == BarcodeFormat.EAN_13 ? "5901234123457" : f == BarcodeFormat.ITF ? "12345670" : "HELLO 123", f, 120, 120); var bytes = new List<byte>(); for (int y = 0; y < bm.Height; y++) for (int x = 0; x < bm.Width; x++) bytes.Add((byte)(bm[x, y] ? 1 : 0)); sb.Append(f + ":" + bm.Width + "x" + bm.Height + ":" + Sha(bytes.ToArray()) + ";"); }
                catch (Exception e) { sb.Append(f + ":THROW " + e.GetType().Name + ";"); }
            }
            return sb.ToString();
        });
        T("zxing.decode", () => {
            using (var g = new QRCodeGenerator()) using (var d = g.CreateQrCode("round trip é中", QRCodeGenerator.ECCLevel.M)) using (var q = new QRCode(d)) using (var bmp = q.GetGraphic(8)) {
                var rd = new BarcodeReader<Bitmap>(b => null); var lum = new RGBLuminanceSource(ToRgb(bmp), bmp.Width, bmp.Height, RGBLuminanceSource.BitmapFormat.RGB24);
                var res = new MultiFormatReader().decode(new BinaryBitmap(new ZXing.Common.HybridBinarizer(lum)));
                return res.Text + " " + res.BarcodeFormat + " " + res.ResultPoints.Length;
            }
        });
        T("bogus.person", () => { Randomizer.Seed = new Random(8675309); var f = new Faker("en"); var sb = new StringBuilder(); for (int i = 0; i < 5; i++) sb.Append(f.Name.FullName() + "|" + f.Internet.Email() + "|" + f.Address.City() + "|" + f.Date.Past(5, new DateTime(2020, 1, 1)).ToString("o") + "|" + f.Finance.Amount() + ";"); return sb.ToString(); });
        T("bogus.polish", () => { Randomizer.Seed = new Random(42); var f = new Faker("pl"); return f.Name.FullName() + "|" + f.Address.StreetAddress() + "|" + f.Phone.PhoneNumber() + "|" + f.Lorem.Sentence(); });
        T("bogus.rules", () => { var faker = new Faker<Item>().UseSeed(5).RuleFor(o => o.Id, f => f.IndexFaker).RuleFor(o => o.Name, f => f.Commerce.ProductName()).RuleFor(o => o.Score, f => f.Random.Double()); return string.Join(";", faker.Generate(4).Select(i => i.Id + "," + i.Name + "," + i.Score)); });
        T("sprache.arith", () => {
            Parser<int> number = Parse.Digit.AtLeastOnce().Text().Select(int.Parse).Token();
            Parser<int> expr = null;
            Parser<int> factor = number.Or(Parse.Char('(').Token().Then(_ => Parse.Ref(() => expr)).Then(e => Parse.Char(')').Token().Return(e)));
            Parser<int> term = Parse.ChainOperator(Parse.Char('*').Token().Or(Parse.Char('/').Token()), factor, (op, a, b) => op == '*' ? a * b : a / b);
            expr = Parse.ChainOperator(Parse.Char('+').Token().Or(Parse.Char('-').Token()), term, (op, a, b) => op == '+' ? a + b : a - b);
            var ok = expr.End().Parse("2 + 3 * (4 - 1) / 3");
            var fail = expr.End().TryParse("2 + * 3");
            return ok + " " + fail.WasSuccessful + " " + fail.Message + " " + string.Join(",", fail.Expectations);
        });
        T("lz4", () => {
            var src = Data(100000, 9); var sb = new StringBuilder();
            foreach (var lvl in new[] { LZ4Level.L00_FAST, LZ4Level.L03_HC, LZ4Level.L09_HC, LZ4Level.L12_MAX }) { var dst = new byte[LZ4Codec.MaximumOutputSize(src.Length)]; var n = LZ4Codec.Encode(src, 0, src.Length, dst, 0, dst.Length, lvl); var back = new byte[src.Length]; LZ4Codec.Decode(dst, 0, n, back, 0, back.Length); sb.Append(lvl + ":" + n + ":" + Sha(dst.Take(n).ToArray()) + ":" + (Sha(back) == Sha(src)) + ";"); }
            return sb.ToString();
        });
        T("lz4.pickle", () => { var src = Data(5000, 10); var p = LZ4Pickler.Pickle(src); return p.Length + " " + Sha(p) + " " + (Sha(LZ4Pickler.Unpickle(p)) == Sha(src)); });
        T("morelinq", () => {
            var a = Enumerable.Range(1, 20);
            return string.Join(",", a.Batch(6).Select(b => b.Sum())) + "|" + string.Join(",", a.Pairwise((x, y) => y - x).Take(3)) + "|" + string.Join(",", a.Shuffle(new Random(3)).Take(5).Select(x => 0)) + "|" + string.Join(",", a.Windowed(4).Select(w => w.Sum()).Take(3)) + "|" + string.Join(",", a.Scan((x, y) => x + y).Skip(15)) + "|" + a.MaxBy(x => -x).First() + "|" + string.Join(",", new[] { "a", "bb", "cc", "d" }.DistinctBy(s => s.Length)) + "|" + string.Join(",", new[] { 1, 2 }.Cartesian(new[] { 3, 4 }, (x, y) => x * y));
        });
        T("protobuf.wkt", () => {
            var ts = Timestamp.FromDateTime(new DateTime(2021, 3, 4, 5, 6, 7, 123, DateTimeKind.Utc)); var d = Duration.FromTimeSpan(TimeSpan.FromSeconds(90.5));
            var s = new Struct(); s.Fields["a"] = Value.ForNumber(1.5); s.Fields["b"] = Value.ForString("x\"yą"); s.Fields["c"] = Value.ForList(Value.ForBool(true), Value.ForNull());
            return JsonFormatter.Default.Format(ts) + "|" + JsonFormatter.Default.Format(d) + "|" + JsonFormatter.Default.Format(s) + "|" + Convert.ToBase64String(ts.ToByteArray()) + "|" + Convert.ToBase64String(s.ToByteArray()).Length + "|" + Any.Pack(ts).TypeUrl + "|" + FieldMask.FromString("a.b,c").ToString() + "|" + ts.ToDateTime().ToString("o");
        });
        T("protobuf.coded", () => { var ms = new MemoryStream(); var o = new CodedOutputStream(ms); o.WriteInt32(-5); o.WriteUInt64(ulong.MaxValue); o.WriteString("zażółć"); o.WriteDouble(Math.PI); o.WriteFloat(1.1f); o.WriteSInt64(-123456789012L); o.WriteFixed32(77); o.Flush(); var i = new CodedInputStream(ms.ToArray()); return Sha(ms.ToArray()) + " " + i.ReadInt32() + " " + i.ReadUInt64() + " " + i.ReadString() + " " + i.ReadDouble() + " " + i.ReadFloat() + " " + i.ReadSInt64() + " " + i.ReadFixed32(); });
        T("protobuf.bytestring", () => { var b = ByteString.CopyFromUtf8("zażółć gęślą"); return b.ToBase64() + " " + b.Length + " " + b.ToStringUtf8() + " " + b.GetHashCode(); });
        T("svg.render", () => {
            var xml = "<svg xmlns='http://www.w3.org/2000/svg' width='100' height='80'><rect x='5' y='5' width='60' height='40' fill='#336699' stroke='black' stroke-width='3'/><circle cx='70' cy='50' r='20' fill='rgba(255,0,0,0.5)'/><path d='M10 70 Q 50 10 90 70' stroke='green' fill='none' stroke-width='2'/><text x='10' y='78' font-size='10'>Hi</text></svg>";
            var doc = Svg.SvgDocument.FromSvg<Svg.SvgDocument>(xml); using (var bmp = doc.Draw()) return bmp.Width + "x" + bmp.Height + " " + BmpHash(bmp);
        });
        T("svg.gradient", () => {
            var xml = "<svg xmlns='http://www.w3.org/2000/svg' width='64' height='64'><defs><linearGradient id='g' x1='0' y1='0' x2='1' y2='1'><stop offset='0' stop-color='yellow'/><stop offset='1' stop-color='blue'/></linearGradient></defs><rect width='64' height='64' rx='8' fill='url(#g)' transform='rotate(10 32 32)'/></svg>";
            var doc = Svg.SvgDocument.FromSvg<Svg.SvgDocument>(xml); using (var bmp = doc.Draw(128, 128)) return bmp.Width + "x" + bmp.Height + " " + BmpHash(bmp);
        });
    }
    static byte[] ToRgb(Bitmap b) { var l = new List<byte>(); for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { var c = b.GetPixel(x, y); l.Add(c.R); l.Add(c.G); l.Add(c.B); } return l.ToArray(); }
}
class Item { public int Id { get; set; } public string Name { get; set; } public double Score { get; set; } }
