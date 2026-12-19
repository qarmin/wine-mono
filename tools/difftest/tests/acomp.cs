using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
// Compression byte output and zip metadata (GZipStream/DeflateStream/ZipArchive), plus crypto primitives with fixed inputs.
class P {
    static string H(byte[] b) { using (var m = MD5.Create()) return BitConverter.ToString(m.ComputeHash(b)).Replace("-", "").Substring(0, 16) + "/" + b.Length; }
    static void T(string id, Func<object> f) {
        string s;
        try { var o = f(); s = o is byte[] ? H((byte[])o) : o is System.Collections.IEnumerable && !(o is string) ? string.Join("|", ((System.Collections.IEnumerable)o).Cast<object>()) : Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception e) { s = "EXC " + e.GetType().Name + " " + e.Message.Replace("\r", "\\r").Replace("\n", "\\n"); }
        Console.WriteLine(id + "\t" + s); Console.Out.Flush();
    }
    static byte[] Input(int kind, int n) {
        var r = new Random(kind * 1000 + n); var b = new byte[n];
        switch (kind) {
            case 0: break;
            case 1: r.NextBytes(b); break;
            case 2: for (int i = 0; i < n; i++) b[i] = (byte)"the quick brown fox jumps over the lazy dog "[i % 44]; break;
            case 3: for (int i = 0; i < n; i++) b[i] = (byte)(r.Next(4) + 'a'); break;
            case 4: for (int i = 0; i < n; i++) b[i] = (byte)(i / 7); break;
            case 5: for (int i = 0; i < n; i++) b[i] = (byte)(r.Next(100) < 90 ? 0 : r.Next(256)); break;
        }
        return b;
    }
    static byte[] Compress(byte[] data, bool gzip, CompressionLevel lvl, int chunk) {
        var ms = new MemoryStream();
        using (Stream s = gzip ? (Stream)new GZipStream(ms, lvl, true) : new DeflateStream(ms, lvl, true)) {
            for (int i = 0; i < data.Length; i += chunk) s.Write(data, i, Math.Min(chunk, data.Length - i));
        }
        return ms.ToArray();
    }
    static void Main() {
        foreach (int kind in new[] { 0, 1, 2, 3, 4, 5 })
            foreach (int n in new[] { 0, 1, 10, 100, 1000, 5000, 70000, 300000 }) {
                if (kind == 0 && n != 0) continue;
                int k = kind, nn = n;
                foreach (var lvl in new[] { CompressionLevel.Optimal, CompressionLevel.Fastest, CompressionLevel.NoCompression }) {
                    var l = lvl;
                    T("deflate." + kind + "." + n + "." + lvl, () => Compress(Input(k, nn), false, l, 1 << 20));
                    if (n <= 5000 || lvl == CompressionLevel.Optimal) T("gzip." + kind + "." + n + "." + lvl, () => Compress(Input(k, nn), true, l, 1 << 20));
                }
                T("deflate.chunked.7." + kind + "." + n, () => Compress(Input(k, nn), false, CompressionLevel.Optimal, 7));
                T("deflate.chunked.4096." + kind + "." + n, () => Compress(Input(k, nn), false, CompressionLevel.Optimal, 4096));
                T("roundtrip." + kind + "." + n, () => { var d = Input(k, nn); var c = Compress(d, true, CompressionLevel.Optimal, 1 << 20); var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(c), CompressionMode.Decompress)) g.CopyTo(o); return o.ToArray().SequenceEqual(d); });
            }
        T("gzip.header", () => BitConverter.ToString(Compress(Input(2, 100), true, CompressionLevel.Optimal, 100).Take(12).ToArray()));
        T("gzip.trailer", () => BitConverter.ToString(Compress(Input(2, 100), true, CompressionLevel.Optimal, 100).Skip(Compress(Input(2, 100), true, CompressionLevel.Optimal, 100).Length - 8).ToArray()));
        T("gzip.concatenated", () => { var a = Compress(Input(2, 100), true, CompressionLevel.Optimal, 100); var b = Compress(Input(3, 50), true, CompressionLevel.Optimal, 50); var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(a.Concat(b).ToArray()), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("gzip.truncated", () => { var a = Compress(Input(2, 1000), true, CompressionLevel.Optimal, 1000); var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(a.Take(a.Length - 5).ToArray()), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("gzip.corrupt.crc", () => { var a = Compress(Input(2, 1000), true, CompressionLevel.Optimal, 1000); a[a.Length - 6] ^= 0xFF; var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(a), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("gzip.notgzip", () => { var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(Encoding.ASCII.GetBytes("hello world, not gzip")), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("gzip.empty.input", () => { var o = new MemoryStream(); using (var g = new GZipStream(new MemoryStream(new byte[0]), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("deflate.garbage", () => { var o = new MemoryStream(); using (var g = new DeflateStream(new MemoryStream(Input(1, 100)), CompressionMode.Decompress)) g.CopyTo(o); return o.Length; });
        T("deflate.read.write.only", () => { using (var d = new DeflateStream(new MemoryStream(), CompressionMode.Compress)) return d.Read(new byte[1], 0, 1); });
        T("deflate.write.read.only", () => { using (var d = new DeflateStream(new MemoryStream(Compress(Input(2, 10), false, CompressionLevel.Optimal, 10)), CompressionMode.Decompress)) { d.Write(new byte[1], 0, 1); return 1; } });
        T("deflate.props", () => { using (var d = new DeflateStream(new MemoryStream(), CompressionMode.Compress)) return d.CanRead + " " + d.CanWrite + " " + d.CanSeek + " " + d.CanTimeout; });
        T("deflate.length", () => { using (var d = new DeflateStream(new MemoryStream(), CompressionMode.Compress)) return d.Length; });
        T("deflate.position", () => { using (var d = new DeflateStream(new MemoryStream(), CompressionMode.Compress)) return d.Position; });
        T("deflate.basestream", () => { var ms = new MemoryStream(); var d = new DeflateStream(ms, CompressionMode.Compress); return ReferenceEquals(d.BaseStream, ms); });
        T("deflate.dispose.leaveopen", () => { var ms = new MemoryStream(); new DeflateStream(ms, CompressionMode.Compress, true).Dispose(); return ms.CanRead + " " + ms.Length; });
        T("deflate.dispose.empty", () => { var ms = new MemoryStream(); new DeflateStream(ms, CompressionMode.Compress, true).Dispose(); return BitConverter.ToString(ms.ToArray()); });
        T("deflate.flush.partial", () => { var ms = new MemoryStream(); using (var d = new DeflateStream(ms, CompressionMode.Compress, true)) { d.Write(Input(2, 100), 0, 100); d.Flush(); long a = ms.Length; d.Write(Input(2, 100), 0, 100); d.Flush(); return a + " " + ms.Length; } });
        T("deflate.read.small", () => { var c = Compress(Input(2, 5000), false, CompressionLevel.Optimal, 5000); using (var d = new DeflateStream(new MemoryStream(c), CompressionMode.Decompress)) { var b = new byte[3]; var r = new List<int>(); int n; while ((n = d.Read(b, 0, 3)) > 0 && r.Count < 6) r.Add(n); return string.Join(",", r); } });
        T("deflate.readbyte", () => { var c = Compress(Input(2, 100), false, CompressionLevel.Optimal, 100); using (var d = new DeflateStream(new MemoryStream(c), CompressionMode.Decompress)) return d.ReadByte() + " " + d.ReadByte(); });
        T("deflate.nullstream", () => new DeflateStream(null, CompressionMode.Compress));
        T("deflate.badmode", () => new DeflateStream(new MemoryStream(), (CompressionMode)5));
        T("deflate.unreadable.base", () => { var ms = new MemoryStream(); ms.Dispose(); return new DeflateStream(ms, CompressionMode.Decompress); });
        T("deflate.copyto.small.buffer", () => { var c = Compress(Input(2, 5000), false, CompressionLevel.Optimal, 5000); var o = new MemoryStream(); using (var d = new DeflateStream(new MemoryStream(c), CompressionMode.Decompress)) d.CopyTo(o, 1); return o.Length; });
        T("deflate.async", () => { var ms = new MemoryStream(); using (var d = new DeflateStream(ms, CompressionMode.Compress, true)) { var b = Input(2, 5000); d.WriteAsync(b, 0, b.Length).Wait(); } return ms.ToArray(); });
        T("deflate.trailing.data", () => { var c = Compress(Input(2, 100), false, CompressionLevel.Optimal, 100); var ms = new MemoryStream(c.Concat(new byte[] { 1, 2, 3, 4 }).ToArray()); var o = new MemoryStream(); using (var d = new DeflateStream(ms, CompressionMode.Decompress)) d.CopyTo(o); return o.Length + " " + ms.Position; });
        T("deflate.base.position", () => { var c = Compress(Input(2, 100000), false, CompressionLevel.Optimal, 100000); var ms = new MemoryStream(c); using (var d = new DeflateStream(ms, CompressionMode.Decompress)) { d.ReadByte(); return ms.Position + "/" + c.Length; } });
        // zip
        Func<ZipArchiveMode, Func<ZipArchive, object>, Func<MemoryStream>, object> run = null;
        T("zip.bytes.basic", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a.txt"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); using (var w = new StreamWriter(e.Open())) w.Write("hello hello hello hello"); } return ms.ToArray(); });
        T("zip.bytes.levels", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { foreach (var l in new[] { CompressionLevel.Optimal, CompressionLevel.Fastest, CompressionLevel.NoCompression }) { var e = z.CreateEntry("f" + l + ".bin", l); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); var b = Input(2, 3000); using (var s = e.Open()) s.Write(b, 0, b.Length); } } return ms.ToArray(); });
        T("zip.bytes.unicode", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("\u4e2d\u6587/\u00e9.txt"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); using (var s = e.Open()) s.WriteByte(1); } return ms.ToArray(); });
        T("zip.bytes.unicode.enc", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true, Encoding.GetEncoding(852))) { var e = z.CreateEntry("\u0105\u0107.txt"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); using (var s = e.Open()) s.WriteByte(1); } return ms.ToArray(); });
        T("zip.bytes.dir.comment", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("d/"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); e.ExternalAttributes = 0x10; } return ms.ToArray(); });
        T("zip.bytes.empty", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { } return ms.ToArray(); });
        T("zip.bytes.large", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("big.bin"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); var b = Input(3, 300000); using (var s = e.Open()) s.Write(b, 0, b.Length); } return ms.ToArray(); });
        T("zip.bytes.update", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a.txt"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); using (var s = e.Open()) s.WriteByte(1); } using (var z = new ZipArchive(ms, ZipArchiveMode.Update, true)) { z.CreateEntry("b.txt").LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); z.GetEntry("a.txt").Delete(); } return ms.ToArray(); });
        T("zip.entry.props", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("x/y.txt"); e.LastWriteTime = new DateTimeOffset(2021, 12, 31, 23, 59, 59, TimeSpan.FromHours(1)); using (var s = e.Open()) s.Write(Input(2, 1000), 0, 1000); } ms.Position = 0; using (var z = new ZipArchive(ms)) { var e = z.Entries[0]; return e.Name + "|" + e.FullName + "|" + e.Length + "|" + e.CompressedLength + "|" + e.LastWriteTime + "|" + e.ExternalAttributes + "|" + z.Mode; } });
        T("zip.entry.lastwrite.range", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a"); e.LastWriteTime = new DateTimeOffset(1979, 1, 1, 0, 0, 0, TimeSpan.Zero); return 1; } });
        T("zip.entry.lastwrite.odd", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a"); e.LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 11, TimeSpan.Zero); using (e.Open()) { } } ms.Position = 0; using (var z = new ZipArchive(ms)) return z.Entries[0].LastWriteTime.ToString("o"); });
        T("zip.entry.name.empty", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) return z.CreateEntry("").FullName; });
        T("zip.entry.name.null", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) return z.CreateEntry(null).FullName; });
        T("zip.entry.name.backslash", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a\\b.txt"); using (e.Open()) { } } ms.Position = 0; using (var z = new ZipArchive(ms)) return z.Entries[0].FullName + "|" + z.Entries[0].Name; });
        T("zip.entry.dup", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) { z.CreateEntry("a"); z.CreateEntry("a"); return z.Entries.Count; } });
        T("zip.entry.length.write", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) return z.CreateEntry("a").Length; });
        T("zip.entry.open.twice", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) { var e = z.CreateEntry("a"); e.Open(); e.Open(); return 1; } });
        T("zip.entry.read.in.create", () => { using (var z = new ZipArchive(new MemoryStream(), ZipArchiveMode.Create)) { var e = z.CreateEntry("a"); using (var s = e.Open()) return s.CanRead + " " + s.CanWrite + " " + s.CanSeek; } });
        T("zip.entry.stream.props.read", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a"); using (var s = e.Open()) s.WriteByte(1); } ms.Position = 0; using (var z = new ZipArchive(ms)) using (var s = z.Entries[0].Open()) return s.CanRead + " " + s.CanWrite + " " + s.CanSeek + " " + s.GetType().Name; });
        T("zip.read.notzip", () => new ZipArchive(new MemoryStream(Input(1, 100))));
        T("zip.read.empty", () => new ZipArchive(new MemoryStream(new byte[0])).Entries.Count);
        T("zip.read.emptyzip", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { } ms.Position = 0; return new ZipArchive(ms).Entries.Count; });
        T("zip.read.mode.create.stream", () => new ZipArchive(new MemoryStream(new byte[100]), ZipArchiveMode.Create));
        T("zip.read.readonly.stream.update", () => new ZipArchive(new MemoryStream(new byte[100], false), ZipArchiveMode.Update));
        T("zip.dispose.entries", () => { var ms = new MemoryStream(); var z = new ZipArchive(ms, ZipArchiveMode.Create); z.Dispose(); return z.Entries.Count; });
        T("zip.comment.set", () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { z.CreateEntry("a").LastWriteTime = new DateTimeOffset(2020, 5, 6, 7, 8, 10, TimeSpan.Zero); } return ms.Length; });
        T("zipfile.create.extract", () => { string d = Path.Combine(Directory.GetCurrentDirectory(), "ac_" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(d + "\\src\\sub"); File.WriteAllText(d + "\\src\\a.txt", "A"); File.WriteAllText(d + "\\src\\sub\\b.txt", "B"); ZipFile.CreateFromDirectory(d + "\\src", d + "\\t.zip", CompressionLevel.Optimal, true); using (var z = ZipFile.OpenRead(d + "\\t.zip")) { var names = string.Join(",", z.Entries.Select(e => e.FullName)); ZipFile.ExtractToDirectory(d + "\\t.zip", d + "\\out"); var files = string.Join(",", Directory.GetFiles(d + "\\out", "*", SearchOption.AllDirectories).Select(f => f.Substring(d.Length))); try { Directory.Delete(d, true); } catch { } return names + "|" + files; } });
        T("zipfile.extract.traversal", () => { string d = Path.Combine(Directory.GetCurrentDirectory(), "ac_" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(d); var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { using (var s = z.CreateEntry("..\\evil.txt").Open()) s.WriteByte(1); } File.WriteAllBytes(d + "\\t.zip", ms.ToArray()); try { ZipFile.ExtractToDirectory(d + "\\t.zip", d + "\\out"); return "no error " + File.Exists(d + "\\evil.txt"); } finally { try { Directory.Delete(d, true); } catch { } } });
        T("zipfile.extract.existing", () => { string d = Path.Combine(Directory.GetCurrentDirectory(), "ac_" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(d); var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { using (var s = z.CreateEntry("a.txt").Open()) s.WriteByte(1); } File.WriteAllBytes(d + "\\t.zip", ms.ToArray()); try { ZipFile.ExtractToDirectory(d + "\\t.zip", d + "\\out"); ZipFile.ExtractToDirectory(d + "\\t.zip", d + "\\out"); return "no error"; } finally { try { Directory.Delete(d, true); } catch { } } });
        // crypto
        var key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray(); var iv = Enumerable.Range(100, 16).Select(i => (byte)i).ToArray(); var data = Input(2, 100);
        foreach (var mode in new[] { CipherMode.CBC, CipherMode.ECB, CipherMode.CFB, CipherMode.OFB, CipherMode.CTS })
            foreach (var pad in new[] { PaddingMode.PKCS7, PaddingMode.Zeros, PaddingMode.None, PaddingMode.ANSIX923, PaddingMode.ISO10126 }) {
                var m = mode; var p = pad;
                T("aes." + mode + "." + pad, () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; a.Mode = m; a.Padding = p; if (m == CipherMode.CFB) a.FeedbackSize = 8; var d = p == PaddingMode.None ? data.Take(96).ToArray() : data; var e = a.CreateEncryptor().TransformFinalBlock(d, 0, d.Length); return p == PaddingMode.ISO10126 ? (object)e.Length : e; } });
                T("aes.dec." + mode + "." + pad, () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; a.Mode = m; a.Padding = p; if (m == CipherMode.CFB) a.FeedbackSize = 8; var d = p == PaddingMode.None ? data.Take(96).ToArray() : data; var e = a.CreateEncryptor().TransformFinalBlock(d, 0, d.Length); var r = a.CreateDecryptor().TransformFinalBlock(e, 0, e.Length); return r.Length + " " + r.Take(d.Length).SequenceEqual(d); } });
            }
        T("aes.cfb128", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; a.Mode = CipherMode.CFB; a.FeedbackSize = 128; a.Padding = PaddingMode.None; return a.CreateEncryptor().TransformFinalBlock(data, 0, 96); } });
        T("aes.badkey", () => { using (var a = Aes.Create()) { a.Key = new byte[5]; return 1; } });
        T("aes.badiv", () => { using (var a = Aes.Create()) { a.IV = new byte[5]; return 1; } });
        T("aes.keysizes", () => { using (var a = Aes.Create()) return string.Join(",", a.LegalKeySizes.Select(k => k.MinSize + "-" + k.MaxSize + "/" + k.SkipSize)) + " " + a.KeySize + " " + a.BlockSize + " " + a.Mode + " " + a.Padding; });
        T("aes.keysize.set", () => { using (var a = Aes.Create()) { a.KeySize = 192; return a.Key.Length + " " + (a.IV.Length); } });
        T("aes.baddata.decrypt", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; return a.CreateDecryptor().TransformFinalBlock(new byte[17], 0, 17); } });
        T("aes.badpad.decrypt", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; return a.CreateDecryptor().TransformFinalBlock(new byte[16], 0, 16); } });
        T("aes.none.unaligned", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; a.Padding = PaddingMode.None; return a.CreateEncryptor().TransformFinalBlock(new byte[17], 0, 17); } });
        T("aes.gcm.exists", () => typeof(AesCng).Name + " " + typeof(AesManaged).Name + " " + Aes.Create().GetType().Name);
        T("des", () => { using (var d = DES.Create()) { d.Key = key.Take(8).ToArray(); d.IV = iv.Take(8).ToArray(); return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("des.weakkey", () => { using (var d = DES.Create()) { d.Key = new byte[8]; return 1; } });
        T("des.weak.check", () => DES.IsWeakKey(new byte[8]) + " " + DES.IsSemiWeakKey(new byte[] { 1, 0xFE, 1, 0xFE, 1, 0xFE, 1, 0xFE }));
        T("3des", () => { using (var d = TripleDES.Create()) { d.Key = key.Take(24).ToArray(); d.IV = iv.Take(8).ToArray(); return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("3des.2key", () => { using (var d = TripleDES.Create()) { d.Key = key.Take(16).ToArray(); d.IV = iv.Take(8).ToArray(); return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("rc2", () => { using (var d = RC2.Create()) { d.Key = key.Take(16).ToArray(); d.IV = iv.Take(8).ToArray(); return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("rc2.effective", () => { using (var d = RC2.Create()) { d.Key = key.Take(16).ToArray(); d.EffectiveKeySize = 40; d.IV = iv.Take(8).ToArray(); return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("rijndael.blocks", () => { using (var d = Rijndael.Create()) { d.BlockSize = 256; d.Key = key; d.IV = new byte[32]; return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        T("rijndael.192", () => { using (var d = Rijndael.Create()) { d.BlockSize = 192; d.Key = key.Take(24).ToArray(); d.IV = new byte[24]; return d.CreateEncryptor().TransformFinalBlock(data, 0, 100); } });
        foreach (var hn in new[] { "MD5", "SHA1", "SHA256", "SHA384", "SHA512", "RIPEMD160", "SHA-256", "System.Security.Cryptography.SHA1", "MD5Cng", "SHA1Cng", "SHA256Cng", "SHA1CryptoServiceProvider", "SHA512Managed", "sha1", "HMACSHA1", "HMACMD5", "MACTripleDES" }) {
            string n = hn;
            T("hash.byname." + hn, () => { var h = HashAlgorithm.Create(n); return h == null ? "null" : h.GetType().Name + " " + BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").Substring(0, 16) + " " + h.HashSize; });
        }
        foreach (var cn in new[] { "RSA", "DSA", "ECDsa", "AES", "DES", "TripleDES", "RC2", "Rijndael", "SHA1", "HMACSHA256", "RandomNumberGenerator", "X509Chain", "1.3.14.3.2.26", "http://www.w3.org/2000/09/xmldsig#sha1", "SHA1Managed", "System.Security.Cryptography.AesManaged", "ECDH", "ECDiffieHellman", "PBKDF2", "System.Security.Cryptography.Rfc2898DeriveBytes", "Foo" }) {
            string n = cn;
            T("config.create." + cn, () => { var o = CryptoConfig.CreateFromName(n); return o == null ? "null" : o.GetType().FullName; });
            T("config.oid." + cn, () => { try { return CryptoConfig.MapNameToOID(n); } catch (Exception e) { return e.GetType().Name; } });
        }
        T("hmac.keys", () => { using (var h = new HMACSHA256(key)) return h.ComputeHash(data); });
        T("hmac.empty.key", () => { using (var h = new HMACSHA256(new byte[0])) return h.ComputeHash(data); });
        T("hmac.longkey", () => { using (var h = new HMACSHA256(new byte[200])) return h.ComputeHash(data); });
        T("hmacsha1.bug", () => { using (var h = new HMACSHA512(key)) { h.ProduceLegacyHmacValues = true; return h.ComputeHash(new byte[200]); } });
        T("hmacsha384.default", () => { using (var h = new HMACSHA384(new byte[100])) return h.ComputeHash(data); });
        T("pbkdf2", () => { using (var d = new Rfc2898DeriveBytes("password", Encoding.UTF8.GetBytes("saltsalt"), 1000)) return d.GetBytes(40); });
        T("pbkdf2.steps", () => { using (var d = new Rfc2898DeriveBytes("password", Encoding.UTF8.GetBytes("saltsalt"), 10)) return d.GetBytes(7).Concat(d.GetBytes(30)).ToArray(); });
        T("pbkdf2.shortsalt", () => { using (var d = new Rfc2898DeriveBytes("password", new byte[4], 1000)) return d.GetBytes(10); });
        T("pbkdf2.iter0", () => { using (var d = new Rfc2898DeriveBytes("password", new byte[8], 0)) return d.GetBytes(10); });
        T("pbkdf2.saltsize", () => { using (var d = new Rfc2898DeriveBytes("password", 16)) return d.Salt.Length + " " + d.IterationCount; });
        T("pbkdf2.reset", () => { using (var d = new Rfc2898DeriveBytes("password", new byte[8], 10)) { var a = d.GetBytes(10); d.Reset(); return a.SequenceEqual(d.GetBytes(10)); } });
        T("pbkdf1", () => { using (var d = new PasswordDeriveBytes("password", new byte[8])) return d.GetBytes(20); });
        T("pbkdf1.cryptderive", () => { using (var d = new PasswordDeriveBytes("password", new byte[8], "SHA1", 100)) return d.CryptDeriveKey("RC2", "SHA1", 128, new byte[8]); });
        T("pbkdf1.cryptderive.3des", () => { using (var d = new PasswordDeriveBytes("password", new byte[8], "SHA1", 100)) return d.CryptDeriveKey("TripleDES", "SHA1", 192, new byte[8]); });
        T("rng.length", () => { var b = new byte[16]; RandomNumberGenerator.Create().GetBytes(b); return b.Any(x => x != 0); });
        T("rng.nonzero", () => { var b = new byte[64]; RandomNumberGenerator.Create().GetNonZeroBytes(b); return b.All(x => x != 0); });
        T("rng.null", () => { RandomNumberGenerator.Create().GetBytes(null); return 1; });
        T("rng.zero", () => { RandomNumberGenerator.Create().GetBytes(new byte[0]); return 1; });
        T("base64.transform", () => Convert.ToBase64String(Input(1, 100), Base64FormattingOptions.InsertLineBreaks).Length);
        T("base64.crypto", () => { using (var t = new ToBase64Transform()) { var b = Input(2, 30); return Encoding.ASCII.GetString(t.TransformFinalBlock(b, 0, 30)); } });
        T("frombase64.crypto", () => { using (var t = new FromBase64Transform()) { var b = Encoding.ASCII.GetBytes("aGVsbG8gd29ybGQ="); return Encoding.ASCII.GetString(t.TransformFinalBlock(b, 0, b.Length)); } });
        T("frombase64.whitespace", () => { using (var t = new FromBase64Transform(FromBase64TransformMode.IgnoreWhiteSpaces)) { var b = Encoding.ASCII.GetBytes("aGVs bG8g\r\nd29ybGQ="); return Encoding.ASCII.GetString(t.TransformFinalBlock(b, 0, b.Length)); } });
        T("cryptostream.read", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; var enc = a.CreateEncryptor().TransformFinalBlock(data, 0, 100); using (var cs = new CryptoStream(new MemoryStream(enc), a.CreateDecryptor(), CryptoStreamMode.Read)) { var o = new MemoryStream(); cs.CopyTo(o); return o.ToArray().SequenceEqual(data); } } });
        T("cryptostream.write.noflush", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; var ms = new MemoryStream(); var cs = new CryptoStream(ms, a.CreateEncryptor(), CryptoStreamMode.Write); cs.Write(data, 0, 100); long before = ms.Length; cs.Dispose(); return before + " " + ms.Length; } });
        T("cryptostream.flushfinal.twice", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; var ms = new MemoryStream(); var cs = new CryptoStream(ms, a.CreateEncryptor(), CryptoStreamMode.Write); cs.Write(data, 0, 100); cs.FlushFinalBlock(); cs.FlushFinalBlock(); return 1; } });
        T("cryptostream.badpad", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; using (var cs = new CryptoStream(new MemoryStream(new byte[32]), a.CreateDecryptor(), CryptoStreamMode.Read)) { var o = new MemoryStream(); cs.CopyTo(o); return o.Length; } } });
        T("cryptostream.props", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; using (var cs = new CryptoStream(new MemoryStream(), a.CreateEncryptor(), CryptoStreamMode.Write)) return cs.CanRead + " " + cs.CanWrite + " " + cs.CanSeek + " " + cs.HasFlushedFinalBlock; } });
        T("cryptostream.length", () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; using (var cs = new CryptoStream(new MemoryStream(), a.CreateEncryptor(), CryptoStreamMode.Write)) return cs.Length; } });
        T("hash.incremental", () => { using (var h = SHA256.Create()) { h.TransformBlock(data, 0, 50, null, 0); h.TransformFinalBlock(data, 50, 50); return h.Hash; } });
        T("hash.reuse", () => { using (var h = SHA1.Create()) { var a = h.ComputeHash(data); var b = h.ComputeHash(data); return a.SequenceEqual(b); } });
        T("hash.stream", () => { using (var h = SHA1.Create()) return h.ComputeHash(new MemoryStream(data)); });
        T("hash.hash.before", () => { using (var h = SHA1.Create()) return h.Hash; });
        T("hash.dispose.use", () => { var h = SHA1.Create(); h.Dispose(); return h.ComputeHash(data); });
        T("hash.sizes", () => string.Join(",", new HashAlgorithm[] { MD5.Create(), SHA1.Create(), SHA256.Create(), SHA384.Create(), SHA512.Create(), RIPEMD160.Create() }.Select(h => h.HashSize + ":" + h.InputBlockSize + ":" + h.OutputBlockSize + ":" + h.CanTransformMultipleBlocks + ":" + h.CanReuseTransform)));
        T("crc", () => { var c = new System.Security.Cryptography.HMACSHA1(key); return c.HashName + " " + c.HashSize; });
        T("hmac.hashname.set", () => { var c = new System.Security.Cryptography.HMACSHA1(key); c.HashName = "System.Security.Cryptography.SHA256"; return BitConverter.ToString(c.ComputeHash(data)).Substring(0, 20); });
        T("rsa.fixed.sign", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.SignData(data, "SHA1"); } });
        T("rsa.fixed.sign256", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.SignData(data, SHA256.Create()); } });
        T("rsa.fixed.verify", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); var s = r.SignData(data, "SHA1"); return r.VerifyData(data, "SHA1", s) + " " + r.VerifyData(data.Reverse().ToArray(), "SHA1", s); } });
        T("rsa.fixed.encrypt.size", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); var e = r.Encrypt(data.Take(20).ToArray(), false); var d = r.Decrypt(e, false); return e.Length + " " + d.SequenceEqual(data.Take(20)); } });
        T("rsa.fixed.encrypt.oaep", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); var e = r.Encrypt(data.Take(20).ToArray(), true); var d = r.Decrypt(e, true); return e.Length + " " + d.SequenceEqual(data.Take(20)); } });
        T("rsa.toxml", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.ToXmlString(true).Length + " " + r.ToXmlString(false).Substring(0, 40); } });
        T("rsa.toxml.public", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.ToXmlString(false); } });
        T("rsa.blob", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.ExportCspBlob(true); } });
        T("rsa.blob.public", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.ExportCspBlob(false); } });
        T("rsa.props", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.KeySize + " " + r.SignatureAlgorithm + " " + r.KeyExchangeAlgorithm + " " + r.PublicOnly + " " + r.PersistKeyInCsp; } });
        T("rsa.legalkeysizes", () => { using (var r = new RSACryptoServiceProvider(1024)) return string.Join(",", r.LegalKeySizes.Select(k => k.MinSize + "-" + k.MaxSize + "/" + k.SkipSize)); });
        T("rsa.toobig", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.Encrypt(new byte[200], false); } });
        T("rsa.sig.wrongalg", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.SignData(data, "NoSuchAlg"); } });
        T("rsa.nopriv.sign", () => { using (var r = new RSACryptoServiceProvider(1024)) { var p = Fixed(); r.ImportParameters(new RSAParameters { Modulus = p.Modulus, Exponent = p.Exponent }); return r.SignData(data, "SHA1"); } });
        T("rsa.hashsign", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); return r.SignHash(SHA1.Create().ComputeHash(data), "1.3.14.3.2.26"); } });
        T("rsa.pkcs1formatter", () => { using (var r = new RSACryptoServiceProvider(1024)) { r.ImportParameters(Fixed()); var f = new RSAPKCS1SignatureFormatter(r); f.SetHashAlgorithm("SHA256"); return f.CreateSignature(SHA256.Create().ComputeHash(data)); } });
        T("dsa.fixed.params", () => { using (var d = new DSACryptoServiceProvider(1024)) return d.KeySize + " " + d.SignatureAlgorithm; });
        T("ecdsa.fixed", () => { using (var e = ECDsa.Create(ECCurve.NamedCurves.nistP256)) return e.KeySize + " " + e.GetType().Name; });
        T("ecdsa.sign.verify", () => { using (var e = ECDsa.Create(ECCurve.NamedCurves.nistP256)) { var s = e.SignData(data, HashAlgorithmName.SHA256); return s.Length + " " + e.VerifyData(data, s, HashAlgorithmName.SHA256); } });
        T("ecdh.derive", () => { using (var a = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256)) using (var b = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256)) { var k1 = a.DeriveKeyMaterial(b.PublicKey); var k2 = b.DeriveKeyMaterial(a.PublicKey); return k1.Length + " " + k1.SequenceEqual(k2); } });
        T("protecteddata", () => { var e = ProtectedData.Protect(data, new byte[] { 1 }, DataProtectionScope.CurrentUser); return ProtectedData.Unprotect(e, new byte[] { 1 }, DataProtectionScope.CurrentUser).SequenceEqual(data); });
        T("protecteddata.wrongentropy", () => { var e = ProtectedData.Protect(data, new byte[] { 1 }, DataProtectionScope.CurrentUser); return ProtectedData.Unprotect(e, new byte[] { 2 }, DataProtectionScope.CurrentUser).Length; });
        T("protecteddata.empty", () => ProtectedData.Protect(new byte[0], null, DataProtectionScope.CurrentUser).Length > 0);
        T("protecteddata.machine", () => ProtectedData.Unprotect(ProtectedData.Protect(data, null, DataProtectionScope.LocalMachine), null, DataProtectionScope.LocalMachine).Length);
    }
    static RSAParameters Fixed() {
        // 1024 bit test key
        return new RSAParameters {
            Modulus = Convert.FromBase64String("zT2Ft8mbIlkDjVNqE4NGhD9YtnVYvXKU4rSLDQmUkkBL3DUGt6y6kaPSd1/Bdw/gEUzXK4OhSBZVVqKI3KIO2I0WAWZmv9zV+iLKrtYgcI2U4MsA4rtGhI9jUD1Ve35U/NQFRs2slYmvXA9R5dTwpTSKdaD3KzV5rjQpIbVJzZk="),
            Exponent = new byte[] { 1, 0, 1 },
            D = Convert.FromBase64String("Fn22sEeQ9wzpYbUq6S1v2lYI1Z9FBd+n4Tgt0nsXIDK4V8aKm1w+h8XRUb4wTUc5lz6GhNmgN2vN9YyT2R8W1bQJ8RUp2VWG2rKZVQ+kJ9nVQ0cPVYz1l1XtlZ0Sj5mZGJc8+9fT8h9qW2UQwtDyoK1xVJ+eZ8YkO9XvA7cpm0E="),
            P = Convert.FromBase64String("7R5aXk4M0DE+rWZ3V3Hh3kSjV+dQQ0P2jtVtqZxS+t8Ci6Pq/xuDw3NdR3NV9Qd0Y7TnEXm8IW2m8ZR2D0nJhw=="),
            Q = Convert.FromBase64String("3c2rmwHn5Fh9QkVYY8J7T2iU9d9n4C9S8hBP6dB1iWQ1uVKdE0o3XhCpVvhmkQ1sT7Y0L0hdp0zL1Kc0r2dFtw=="),
            DP = Convert.FromBase64String("EWpVQ5QZlqD8kD1m3SY2tqzG+YlJtU7mV0b4m8Cbu0XH4vD3k2fbR4oWdXk1m8Kj6cJ9o8ZB3mY5v9Q4B7vD1w=="),
            DQ = Convert.FromBase64String("T3bC1eD6V0yQ7R7jM1o4Gk6cX3mZ5sX2aPqT0hV9uJ4oD7y1W6nQ3bL8cE2gT5pY8vK0rM4wZ1xN6hA9sB3uOw=="),
            InverseQ = Convert.FromBase64String("W2m6Z0vJ9n4Q1oX8cR3tB5yL7pD2aK6hU0sE4wG9fT1jM3zV8bN5xC7qY2kA0rH6uI4oP1dS9lF3eZ5gT7wQw==")
        };
    }
}
