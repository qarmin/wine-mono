using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web;

// Seeded generated cases, part 2: System.dll collections/ComponentModel/Net types, compression, crypto wrappers.
public static class GenC
{
    static ulong s = 0xDA3E39CB94B95BDBUL;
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
    static string Exc(Exception e)
    {
        var sb = new StringBuilder();
        for (int d = 0; e != null && d < 4; d++, e = e.InnerException) sb.Append(d > 0 ? " <- " : "").Append(e.GetType().FullName).Append(": ").Append(e.Message.Replace("\r", "").Replace("\n", "|"));
        return sb.ToString();
    }
    static void Run(string kind, string input, Func<object> f)
    {
        string r;
        try { r = Fmt(f()); } catch (Exception e) { r = "THROW " + Exc(e); }
        Console.Out.Write(kind + "." + (n++).ToString("d5") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }
    static string Hex(byte[] b) { return b == null ? "null" : BitConverter.ToString(b).Replace("-", ""); }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + (string)o + "\"";
        if (o is byte[]) return "bytes:" + Hex((byte[])o);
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
    static byte[] Bytes(int len, int mode)
    {
        var b = new byte[len];
        for (int i = 0; i < len; i++) b[i] = mode == 0 ? (byte)R(256) : mode == 1 ? (byte)(R(4) + 'a') : mode == 2 ? (byte)0 : (byte)(i % 7);
        return b;
    }

    static readonly string[] ConvTok = { "1", "0", "-1", "12.5", "1,5", "a", "true", "True", "false", "2020-01-02", "10:20", "1.2.3.4", "{00000000-0000-0000-0000-000000000000}", "red", "Red", "#ff0000", "255, 0, 0", "10, 20", "1;2", ",", " ", "", "null", "(none)", "Left", "Left, Right", "pl-PL", "en-US", "http://x/y", "Arial", "Arial, 10pt", "Microsoft Sans Serif; 8.25pt", "10pt", "bold", "1e3", "0x10", "NaN", "é", "System.String" };
    static readonly Type[] ConvTypes = { typeof(int), typeof(double), typeof(decimal), typeof(bool), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Guid), typeof(Version), typeof(Uri), typeof(CultureInfo), typeof(int?), typeof(DayOfWeek), typeof(FileAccess), typeof(byte), typeof(char), typeof(string), typeof(Type), typeof(int[]), typeof(Point2), typeof(float), typeof(long), typeof(sbyte), typeof(ushort), typeof(Enum1), typeof(IntPtr), typeof(System.Drawing.Color), typeof(System.Drawing.Point), typeof(System.Drawing.Size), typeof(System.Drawing.Rectangle), typeof(System.Drawing.Font), typeof(System.Drawing.SizeF), typeof(System.Drawing.PointF), typeof(System.Drawing.RectangleF), typeof(System.Drawing.Icon), typeof(System.Drawing.Image), typeof(System.Windows.Forms.Padding), typeof(System.Windows.Forms.Keys), typeof(System.Windows.Forms.DockStyle), typeof(System.Windows.Forms.Cursor), typeof(System.Windows.Forms.AnchorStyles), typeof(System.Windows.Forms.ImageList), typeof(System.Windows.Forms.TreeNode), typeof(System.Windows.Forms.Padding?), typeof(System.ComponentModel.BindingList<int>) };
    public class Point2 { public int X { get; set; } }
    [Flags] public enum Enum1 { None = 0, A = 1, B = 2, C = 4, AB = 3 }

    static readonly string[] MailTok = { "a@b.com", "\"x y\" <a@b.c>", "Name <a@b.c>", "a@[1.2.3.4]", "a@b", "@", "<", ">", "a b@c.d", "é@x.com", "a@é.com", ",", ";", "(c)", "a.@b.c", ".a@b.c", "a..b@c.d", "\"a\"@b.c", "a@b.c.", " ", "=?utf-8?B?w6k=?= <a@b.c>", "\\", "a@b..c" };
    static readonly string[] CtTok = { "text/plain", "text/html; charset=utf-8", "application/xml", "a/b; c=d", "a/b; c=\"d e\"", ";", "=", "/", " ", "multipart/form-data; boundary=x", "a", "charset=", "\"", "name=é", "image/png;q=0.5", "text/*", "a/b;c=d;e=f", "*/*" };
    static readonly string[] CookTok = { "a=b", "a=b; path=/", "a=b; domain=.x.com", "a=b; expires=Wed, 09 Jun 2021 10:18:14 GMT", "a=b; max-age=10", "a=b; secure", "a=b; httponly", "a=\"b c\"", "a=b,c", "; ", "=", "a", ",", "$Version=1", "b=c", "a=b; version=1", "a=b; port=\"80\"", "a=b; comment=x", "a=b;;", "é=x" };
    static readonly string[] HdrTok = { "a", "Content-Type", "Cookie", "Set-Cookie", "Host", "Accept", "Content-Length", "x-y", ": ", "\r\n", "\n", "v", "1", ",", " ", "é", "\t", "Connection", "Transfer-Encoding", "User-Agent", "Range", "bytes=0-1", "Date", "Expect", "100-continue", "keep-alive", "close" };
    static readonly string[] QsTok = { "a=b", "&", "=", "a", "b=c&d=e", "%20", "+", "%zz", "%C3%A9", "%u00e9", ";", "?", "a[]=1", "a=b=c", " ", "é" };

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        for (int i = 0; i < 600; i++)
        {
            string t = Tok(ConvTok, 4); var ty = Pick(ConvTypes); var c = CultureInfo.GetCultureInfo(Pick(new[] { "", "en-US", "pl-PL", "de-DE", "fr-FR", "ja-JP", "tr-TR" }));
            Run("tcfrom", ty.Name + "|" + c.Name + "|" + t, () => TypeDescriptor.GetConverter(ty).ConvertFromString(null, c, t));
            Run("tcfromcan", ty.Name + "|" + t, () => { var tc = TypeDescriptor.GetConverter(ty); return new object[] { tc.GetType().Name, tc.CanConvertFrom(typeof(string)), tc.CanConvertTo(typeof(string)), tc.CanConvertTo(typeof(int)), tc.GetStandardValuesSupported(), tc.GetPropertiesSupported(), tc.IsValid(t), tc.GetCreateInstanceSupported() }; });
            Run("tcto", ty.Name + "|" + c.Name + "|" + t, () => { var tc = TypeDescriptor.GetConverter(ty); object v = tc.ConvertFromString(null, CultureInfo.InvariantCulture, t); return tc.ConvertToString(null, c, v); });
            Run("tcstd", ty.Name, () => { var tc = TypeDescriptor.GetConverter(ty); var sv = tc.GetStandardValues(); return sv == null ? null : sv.Cast<object>().Select(x => tc.ConvertToString(null, CultureInfo.InvariantCulture, x)).Take(40).ToArray(); });
            Run("tcprops", ty.Name, () => TypeDescriptor.GetProperties(ty).Cast<PropertyDescriptor>().Select(p => p.Name + ":" + p.PropertyType.Name + ":" + p.IsReadOnly + ":" + p.Category + ":" + p.DisplayName + ":" + p.Attributes.Count + ":" + p.ShouldSerializeValue(null)).Take(50).ToArray());
            Run("tcattr", ty.Name, () => TypeDescriptor.GetAttributes(ty).Cast<Attribute>().Where(a => a.GetType().Namespace == "System.ComponentModel" || a.GetType().Namespace == "System.Drawing.Design").Select(a => a.GetType().Name).OrderBy(x => x).ToArray());
        }
        for (int i = 0; i < 500; i++)
        {
            string t = Tok(MailTok, 5);
            Run("mailaddr", t, () => { var m = new MailAddress(t); return new object[] { m.Address, m.DisplayName, m.Host, m.User, m.ToString() }; });
            Run("mailcoll", t, () => { var m = new MailAddressCollection(); m.Add(t); return m.Count + ":" + m.ToString(); });
            string ct = Tok(CtTok, 5);
            Run("ctype", ct, () => { var c = new ContentType(ct); return new object[] { c.MediaType, c.CharSet, c.Name, c.Boundary, c.Parameters.Count, string.Join(",", c.Parameters.Keys.Cast<string>().ToArray()), c.ToString() }; });
            Run("cdisp", ct, () => { var c = new ContentDisposition(ct); return new object[] { c.DispositionType, c.FileName, c.Inline, c.Size, c.ToString() }; });
            string ck = Tok(CookTok, 4);
            Run("cookie", ck, () => { var c = new Cookie(); var p = ck.Split(new[] { '=' }, 2); c.Name = p[0]; c.Value = p.Length > 1 ? p[1] : ""; return new object[] { c.Name, c.Value, c.ToString(), c.Path, c.Domain, c.Secure, c.HttpOnly, c.Expired, c.Version, c.Port }; });
            Run("cookiecont", ck, () => { var cc = new CookieContainer(); cc.SetCookies(new Uri("http://www.x.com/a/b"), ck); var u = new Uri("http://www.x.com/a/b"); return cc.Count + ":" + cc.GetCookieHeader(u) + ":" + string.Join("|", cc.GetCookies(u).Cast<Cookie>().Select(c => c.ToString() + c.Domain + c.Path).ToArray()); });
            Run("cookieparse", ck, () => { var cc = new CookieContainer(); cc.SetCookies(new Uri("http://x.com/"), ck + "; path=/"); return cc.GetCookies(new Uri("http://x.com/")).Cast<Cookie>().Select(c => c.Name + "=" + c.Value + ";" + (c.Expires.Ticks > 0 ? 1 : 0)).ToArray(); });
            string h = Tok(HdrTok, 3), hv = Tok(HdrTok, 3);
            Run("whc", h + "|" + hv, () => { var w = new WebHeaderCollection(); w.Add(h, hv); return new object[] { w.Count, w.ToString(), w.AllKeys, w[h], w.GetValues(h) }; });
            Run("whcraw", h + "|" + hv, () => { var w = new WebHeaderCollection(); w.Add(h + ": " + hv); return new object[] { w.Count, w.ToString(), w.AllKeys }; });
            Run("whcset", h + "|" + hv, () => { var w = new WebHeaderCollection(); w[h] = hv; w.Set(h, hv + "x"); w.Remove(h); return new object[] { w.Count, w.ToString(), HttpRequestHeader.Accept.ToString(), WebHeaderCollection.IsRestricted(h), WebHeaderCollection.IsRestricted(h, true) }; });
            string q = Tok(QsTok, 6);
            Run("qs", q, () => { var nv = HttpUtility.ParseQueryString(q); return new object[] { nv.Count, nv.ToString(), nv.AllKeys.Select(k => (k ?? "<null>") + "=" + string.Join("/", nv.GetValues(k) ?? new string[0])).ToArray() }; });
            Run("htmlenc", q, () => new object[] { HttpUtility.HtmlEncode(q), HttpUtility.HtmlDecode(q), HttpUtility.UrlEncode(q), HttpUtility.UrlDecode(q), HttpUtility.UrlPathEncode(q), HttpUtility.JavaScriptStringEncode(q), HttpUtility.HtmlAttributeEncode(q), HttpUtility.UrlEncodeUnicode(q), HttpUtility.UrlEncode(q, Encoding.GetEncoding(28591)) });
            Run("hdrparse", h, () => new object[] { WebRequest.Create("http://x/").GetType().Name, new Uri("http://x/" + h).PathAndQuery, HttpWebRequest.Create("http://x/").Method });
            Run("webreqhdr", h + "|" + hv, () => { var r = (HttpWebRequest)WebRequest.Create("http://localhost:1/"); r.Headers[h] = hv; r.Headers.Add("X-T", hv); return new object[] { r.Headers.Count, r.Headers.ToString(), r.UserAgent, r.Accept, r.ContentType, r.Host, r.KeepAlive, r.Expect, r.Referer, r.ContentLength }; });
            Run("webreqset", h + "|" + hv, () => { var r = (HttpWebRequest)WebRequest.Create("http://localhost:1/x?" + q); switch (R(8)) { case 0: r.ContentType = hv; break; case 1: r.Accept = hv; break; case 2: r.UserAgent = hv; break; case 3: r.Host = hv; break; case 4: r.Referer = hv; break; case 5: r.Method = hv; break; case 6: r.Expect = hv; break; default: r.TransferEncoding = hv; break; } return new object[] { r.Headers.ToString(), r.Method, r.Host, r.Address }; });
        }
        for (int i = 0; i < 300; i++)
        {
            int len = R(3) == 0 ? R(5) : R(3000); var data = Bytes(len, R(4)); var lvl = (CompressionLevel)R(3);
            string d = len + "|" + Hex(data.Take(8).ToArray()) + "|" + lvl;
            Run("deflate", d, () => { var ms = new MemoryStream(); using (var ds = new DeflateStream(ms, lvl, true)) ds.Write(data, 0, data.Length); return ms.Length + ":" + Hex(System.Security.Cryptography.MD5.Create().ComputeHash(ms.ToArray())); });
            Run("gzip", d, () => { var ms = new MemoryStream(); using (var ds = new GZipStream(ms, lvl, true)) ds.Write(data, 0, data.Length); var arr = ms.ToArray(); arr[4] = arr[5] = arr[6] = arr[7] = 0; return arr.Length + ":" + Hex(MD5.Create().ComputeHash(arr)) + ":" + Hex(arr.Take(10).ToArray()); });
            Run("gzround", d, () => { var ms = new MemoryStream(); using (var ds = new GZipStream(ms, lvl, true)) ds.Write(data, 0, data.Length); ms.Position = 0; var o = new MemoryStream(); using (var ds = new GZipStream(ms, CompressionMode.Decompress)) ds.CopyTo(o); return o.Length == data.Length && o.ToArray().SequenceEqual(data); });
            Run("inflatebad", d, () => { var bad = Bytes(R(20), 0); var o = new MemoryStream(); using (var ds = new DeflateStream(new MemoryStream(bad), CompressionMode.Decompress)) ds.CopyTo(o); return Hex(o.ToArray()); });
            Run("gzbad", d, () => { var bad = Bytes(R(30), 0); if (bad.Length > 2 && R(2) == 0) { bad[0] = 0x1f; bad[1] = 0x8b; } var o = new MemoryStream(); using (var ds = new GZipStream(new MemoryStream(bad), CompressionMode.Decompress)) ds.CopyTo(o); return Hex(o.ToArray()); });
            Run("ziparch", d, () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = z.CreateEntry("a/b" + len + ".txt", lvl); e.LastWriteTime = new DateTimeOffset(2020, 1, 2, 3, 4, 6, TimeSpan.Zero); using (var w = e.Open()) w.Write(data, 0, data.Length); } var arr = ms.ToArray(); return arr.Length + ":" + Hex(MD5.Create().ComputeHash(arr)); });
            Run("zipread", d, () => { var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) { z.CreateEntry("x.txt"); var e = z.CreateEntry("d/"); var f = z.CreateEntry("y.bin"); using (var w = f.Open()) w.Write(data, 0, data.Length); } ms.Position = 0; using (var z = new ZipArchive(ms, ZipArchiveMode.Read)) return string.Join(",", z.Entries.Select(e => e.FullName + ":" + e.Name + ":" + e.Length + ":" + e.CompressedLength + ":" + e.Crc32().ToString()).ToArray()); });
        }
        for (int i = 0; i < 400; i++)
        {
            var data = Bytes(R(100), R(4)); var key = Bytes(32, 0); var iv = Bytes(16, 0);
            var mode = (CipherMode)Pick(new[] { 1, 2, 3, 4, 5 }); var pad = (PaddingMode)R(6);
            string d = data.Length + "|" + mode + "|" + pad;
            Func<SymmetricAlgorithm>[] algs = { () => Aes.Create(), () => DES.Create(), () => TripleDES.Create(), () => RC2.Create(), () => new RijndaelManaged(), () => new AesCryptoServiceProvider(), () => new AesManaged() };
            var mk = Pick(algs);
            Run("symenc", d, () => { using (var a = mk()) { a.Mode = mode; a.Padding = pad; a.Key = key.Take(a.KeySize / 8).ToArray(); a.IV = iv.Take(a.BlockSize / 8).ToArray(); using (var e = a.CreateEncryptor()) { var ct = e.TransformFinalBlock(data, 0, data.Length); return a.GetType().Name + ":" + Hex(ct); } } });
            Run("symround", d, () => { using (var a = mk()) { a.Mode = mode; a.Padding = pad; a.Key = key.Take(a.KeySize / 8).ToArray(); a.IV = iv.Take(a.BlockSize / 8).ToArray(); byte[] ct; using (var e = a.CreateEncryptor()) ct = e.TransformFinalBlock(data, 0, data.Length); using (var de = a.CreateDecryptor()) return Hex(de.TransformFinalBlock(ct, 0, ct.Length)); } });
            Run("symdecbad", d, () => { using (var a = mk()) { a.Mode = mode; a.Padding = pad; a.Key = key.Take(a.KeySize / 8).ToArray(); a.IV = iv.Take(a.BlockSize / 8).ToArray(); var ct = Bytes(R(5) * a.BlockSize / 8 + R(2), 0); using (var de = a.CreateDecryptor()) return Hex(de.TransformFinalBlock(ct, 0, ct.Length)); } });
            Run("symkey", d, () => { using (var a = mk()) { int ks = R(300); try { a.KeySize = ks; return a.KeySize; } catch (Exception e) { return Exc(e) + a.KeySize + ":" + string.Join(",", a.LegalKeySizes.Select(k => k.MinSize + "-" + k.MaxSize + "/" + k.SkipSize).ToArray()) + ":" + string.Join(",", a.LegalBlockSizes.Select(k => k.MinSize + "-" + k.MaxSize + "/" + k.SkipSize).ToArray()); } } });
            Run("symbadkey", d, () => { using (var a = mk()) { a.Key = Bytes(R(40), 0); return a.KeySize; } });
            Run("symbadiv", d, () => { using (var a = mk()) { a.IV = Bytes(R(40), 0); return a.IV.Length; } });
            var hs = new Func<HashAlgorithm>[] { () => MD5.Create(), () => SHA1.Create(), () => SHA256.Create(), () => SHA384.Create(), () => SHA512.Create(), () => new SHA256Cng(), () => new SHA1CryptoServiceProvider(), () => new MD5CryptoServiceProvider(), () => new SHA256Managed(), () => new HMACSHA1(key), () => new HMACSHA256(key), () => new HMACMD5(key), () => new HMACSHA512(key), () => new HMACSHA384(key.Take(R(40)).ToArray()), () => RIPEMD160.Create() };
            var hf = Pick(hs);
            Run("hash", d, () => { using (var h = hf()) return h.GetType().Name + ":" + Hex(h.ComputeHash(data)) + ":" + h.HashSize + ":" + h.InputBlockSize + ":" + h.OutputBlockSize + ":" + h.CanReuseTransform + ":" + h.CanTransformMultipleBlocks; });
            Run("hashpart", d, () => { using (var h = hf()) { int o = R(data.Length + 1), l = R(data.Length - o + 1); return Hex(h.ComputeHash(data, o, l)); } });
            Run("hashblock", d, () => { using (var h = hf()) { h.TransformBlock(data, 0, data.Length / 2, null, 0); h.TransformFinalBlock(data, data.Length / 2, data.Length - data.Length / 2); return Hex(h.Hash); } });
            Run("hashhashnull", d, () => { using (var h = hf()) return Hex(h.Hash); });
            Run("hashbad", d, () => { using (var h = hf()) return Hex(h.ComputeHash(data, R(data.Length + 5) - 2, R(20) - 3)); });
            Run("kdf", d, () => { var r = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes("pw" + data.Length), Bytes(8 + R(10), 0).Select(b => b).ToArray(), 1 + R(20)); return Hex(r.GetBytes(1 + R(50))) + r.IterationCount; });
            Run("kdfstr", d, () => { var r = new Rfc2898DeriveBytes("pw" + data.Length, Math.Max(8, R(14)), 1 + R(10)); return r.Salt.Length + ":" + r.GetBytes(20).Length + ":" + r.IterationCount; });
            Run("pdb", d, () => { var r = new PasswordDeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, "SHA1", 2); return Hex(r.GetBytes(1 + R(30))); });
            Run("pdbcsp", d, () => { var r = new PasswordDeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }); return Hex(r.CryptDeriveKey("RC2", "MD5", 128, new byte[8])); });
            Run("rng", d, () => { var b = new byte[R(10)]; RandomNumberGenerator.Create().GetBytes(b); return b.Length + ":" + new RNGCryptoServiceProvider().GetType().Name; });
            Run("b64", d, () => { var tr = new ToBase64Transform(); var fb = new FromBase64Transform((FromBase64TransformMode)R(2)); var enc = tr.TransformFinalBlock(data, 0, data.Length); string str = Encoding.ASCII.GetString(enc); return str + ":" + Hex(fb.TransformFinalBlock(enc, 0, enc.Length)) + ":" + tr.InputBlockSize + tr.OutputBlockSize + fb.InputBlockSize; });
            Run("cryptostream", d, () => { using (var a = Aes.Create()) { a.Key = key; a.IV = iv; a.Mode = mode; a.Padding = pad; var ms = new MemoryStream(); using (var cs = new CryptoStream(ms, a.CreateEncryptor(), CryptoStreamMode.Write)) cs.Write(data, 0, data.Length); return Hex(ms.ToArray()); } });
            Run("cryptoconfig", d, () => { var names = new[] { "SHA1", "MD5", "SHA256", "SHA-256", "RSA", "DSA", "AES", "DES", "3DES", "TripleDES", "RC2", "Rijndael", "HMACSHA1", "System.Security.Cryptography.SHA512", "sha512", "RIPEMD160", "ECDSA", "ECDH", "X509Chain", "Foo", "http://www.w3.org/2001/04/xmlenc#sha256", "http://www.w3.org/2000/09/xmldsig#sha1", "1.3.14.3.2.26", "2.16.840.1.101.3.4.2.1", "RandomNumberGenerator", "AesCryptoServiceProvider", "System.Security.Cryptography.AesCng", "SHA256Cng", "HMAC", "KeyedHashAlgorithm", "HashAlgorithm", "SymmetricAlgorithm", "AsymmetricAlgorithm", "DSASignatureDescription", "RSAPKCS1SHA1SignatureDescription", "http://www.w3.org/2000/09/xmldsig#rsa-sha1", "http://www.w3.org/2001/10/xml-exc-c14n#" }; var nm = Pick(names); object o = CryptoConfig.CreateFromName(nm); string oid = null; try { oid = CryptoConfig.MapNameToOID(nm); } catch (Exception e) { oid = "T:" + e.GetType().Name; } return nm + ":" + (o == null ? "null" : o.GetType().FullName) + ":" + oid; });
        }
        for (int i = 0; i < 100; i++)
        {
            var data = Bytes(R(200), 0); string d = data.Length.ToString();
            using (var rsa = new RSACryptoServiceProvider(1024))
            {
                var p = new RSAParameters { Modulus = Convert.FromBase64String("yMNPGlg7M1sX2f2d8k2fP4S+9iu2rXx4S4s6pKBZ3Y8w1gQ2H1M9GNb7n8e9Xa4sQxGgq0Yhm9Cj2kQxJ6iWm3z2cQ1f5sT2R1x0yS8dQmV1f4b8cP3a5jNn8GkK2t9R4vZ0pHqL1mXs3W6uYd7oB5eA9cF2hI4jTlUqVrWxYzAaBcDeFg=="), Exponent = new byte[] { 1, 0, 1 } };
                try { rsa.ImportParameters(p); } catch { }
            }
        }
        for (int i = 0; i < 500; i++)
        {
            int op = R(24);
            var ints = Enumerable.Range(0, R(10)).Select(_ => R(20) - 5).ToArray(); int k = R(8) - 2;
            string d = op + "|" + string.Join(",", ints) + "|" + k;
            switch (op)
            {
                case 0: Run("coll", d, () => { var l = new SortedList<int, int>(); foreach (var v in ints) l[v] = v; return new object[] { l.Count, l.Keys.ToArray(), l.IndexOfKey(k), l.ElementAtOrDefaultCheck(k), l.Values[k] }; }); break;
                case 1: Run("coll", d, () => { var l = new SortedList(); foreach (var v in ints) l.Add(v, v); return new object[] { l.Count, l.GetKey(k), l.IndexOfValue(k) }; }); break;
                case 2: Run("coll", d, () => { var l = new SortedSet<int>(ints); return new object[] { l.Min, l.Max, l.GetViewBetween(k, k + 5).Count, l.Reverse().ToArray(), l.Remove(k), l.Count }; }); break;
                case 3: Run("coll", d, () => { var l = new SortedDictionary<int, int>(); foreach (var v in ints) l.Add(v, v); return new object[] { l.Count, l.Keys.ToArray(), l[k] }; }); break;
                case 4: Run("coll", d, () => { var l = new LinkedList<int>(ints); var node = l.First; for (int j = 0; j < k && node != null; j++) node = node.Next; l.AddAfter(node, 99); return new object[] { l.Count, l.ToArray(), l.Last.Value, l.Find(k).Value }; }); break;
                case 5: Run("coll", d, () => { var q = new Queue<int>(ints); var st = new Stack<int>(ints); return new object[] { q.Dequeue(), st.Pop(), q.Peek(), st.Peek(), q.Contains(k), st.ToArray(), q.ToArray() }; }); break;
                case 6: Run("coll", d, () => { var h = new Hashtable(); foreach (var v in ints) h.Add(v, v); return new object[] { h.Count, h[k], h.ContainsKey(k), h.Keys.Count }; }); break;
                case 7: Run("coll", d, () => { var b = new BitArray(ints.Length * 3 + 1); for (int j = 0; j < ints.Length; j++) b[Math.Abs(ints[j]) % b.Length] = true; return new object[] { b.Count, b.Get(k), new BitArray(b).Not().Cast<bool>().Count(x => x), b.And(new BitArray(b.Length + k)).Count }; }); break;
                case 8: Run("coll", d, () => { var nv = new NameValueCollection(); foreach (var v in ints) nv.Add("k" + v, "v" + v); return new object[] { nv.Count, nv.AllKeys, nv.GetKey(k), nv[k], nv.Get(k), nv.GetValues("k" + k) }; }); break;
                case 9: Run("coll", d, () => { var od = new OrderedDictionary(); foreach (var v in ints) od.Add(v, v); od.Insert(k, 77, 77); return new object[] { od.Count, od[k], od.Keys.Count }; }); break;
                case 10: Run("coll", d, () => { var sc = new StringCollection(); foreach (var v in ints) sc.Add("s" + v); sc.RemoveAt(k); return new object[] { sc.Count, sc.IndexOf("s" + ints.FirstOrDefault()), sc[k] }; }); break;
                case 11: Run("coll", d, () => { var l = new List<int>(ints); l.RemoveRange(k, k); l.InsertRange(k, ints); l.Sort((a, b) => b - a); return new object[] { l.Count, l.ToArray(), l.BinarySearch(k), l.GetRange(k, k + 2).Count, l.FindLastIndex(x => x > k) }; }); break;
                case 12: Run("coll", d, () => { var l = new BindingList<int>(ints); l.AllowNew = false; l.Insert(k, 5); return new object[] { l.Count, l.ToArray() }; }); break;
                case 13: Run("coll", d, () => { var l = new ObservableCollectionX(); foreach (var v in ints) l.Add(v); l.Move(k, k + 1); return new object[] { l.Count, l.ToArray(), l.Log }; }); break;
                case 14: Run("coll", d, () => { var bv = new BitVector32(k); var sec = BitVector32.CreateSection((short)(R(10) + 1)); bv[sec] = ints.Length; return new object[] { bv.ToString(), bv[sec], bv.Data }; }); break;
                case 15: Run("coll", d, () => { var l = new SynchronizedKeyCollectionHelper(ints, k); return l.Run(); }); break;
                case 16: Run("coll", d, () => { var l = new HybridDictionary(); foreach (var v in ints) l[v] = v; var ls = new ListDictionary(); foreach (var v in ints) ls[v] = v; return new object[] { l.Count, ls.Count, l[k], ls[k], l.Contains(k) }; }); break;
                case 17: Run("coll", d, () => { var l = new Dictionary<int, int>(); foreach (var v in ints) l[v] = v; var arr = new KeyValuePair<int, int>[k + 3]; ((ICollection<KeyValuePair<int, int>>)l).CopyTo(arr, k); return new object[] { l.Count, arr.Length, l.Keys.ToArray(), l.Values.ToArray(), l.TryGetValue(k, out int outv), outv, l.ElementAt(k) }; }); break;
                case 18: Run("coll", d, () => { var l = new HashSet<int>(ints); l.ExceptWith(new[] { k }); l.SymmetricExceptWith(ints.Skip(k)); return new object[] { l.Count, l.ToArray(), l.IsSubsetOf(ints), l.Overlaps(new[] { k }), l.SetEquals(ints), l.RemoveWhere(x => x > k) }; }); break;
                case 19: Run("coll", d, () => { var l = new System.Collections.ObjectModel.Collection<int>(ints); l.Insert(k, 4); l.RemoveAt(k); var ro = new System.Collections.ObjectModel.ReadOnlyCollection<int>(ints); return new object[] { l.Count, ro[k], ((IList)ro).IsFixedSize, ro.IndexOf(k) }; }); break;
                case 20: Run("coll", d, () => { var l = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (var v in ints) l["K" + v] = v; var c = new CollectionBase2(); return new object[] { l.Count, l["k" + k], string.Join(",", l.Keys.ToArray()) }; }); break;
                case 21: Run("coll", d, () => { var pq = new PriorityTest(ints); return pq.Go(k); }); break;
                case 22: Run("coll", d, () => { var arr = (int[])ints.Clone(); Array.Sort(arr, k, k + 2); Array.Resize(ref arr, k + 3); return new object[] { arr, Array.IndexOf(arr, k, k), Array.BinarySearch(arr, 0, k, 3) }; }); break;
                default: Run("coll", d, () => { var lazy = new Lazy<int>(() => 1 / k); var t = new Tuple<int, string>(k, "x"); return new object[] { lazy.Value, t.ToString(), ((IComparable)t).CompareTo(new Tuple<int, string>(k, "y")), ((IStructuralEquatable)t).GetHashCode(EqualityComparer<object>.Default) }; }); break;
            }
        }
    }
    static object ElementAtOrDefaultCheck<TK, TV>(this SortedList<TK, TV> l, int i) { return i < l.Count && i >= 0 ? (object)l.Keys[i] : "none"; }
    class ObservableCollectionX : System.Collections.ObjectModel.ObservableCollection<int>
    {
        public string Log = "";
        public ObservableCollectionX() { CollectionChanged += (s, e) => Log += e.Action + ":" + e.NewStartingIndex + ":" + e.OldStartingIndex + ";"; }
    }
    class SynchronizedKeyCollectionHelper
    {
        int[] a; int k;
        public SynchronizedKeyCollectionHelper(int[] a, int k) { this.a = a; this.k = k; }
        public object Run() { var l = new List<int>(a); var e = l.GetEnumerator(); e.MoveNext(); l.Add(1); try { e.MoveNext(); } catch (Exception ex) { return ex.Message; } return "ok"; }
    }
    class CollectionBase2 : CollectionBase { }
    class PriorityTest
    {
        int[] a; public PriorityTest(int[] a) { this.a = a; }
        public object Go(int k) { var st = new System.Collections.Concurrent.ConcurrentDictionary<int, int>(); foreach (var v in a) st.AddOrUpdate(v, 1, (x, y) => y + 1); var bag = new System.Collections.Concurrent.ConcurrentQueue<int>(a); int o; bag.TryDequeue(out o); return new object[] { st.Count, st.Keys.OrderBy(x => x).ToArray(), st[k], o, bag.Count }; }
    }
    static uint Crc32(this ZipArchiveEntry e) { return 0; }
}
