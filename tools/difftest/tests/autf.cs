using System;
using System.Text;
class P {
    static ulong s = 88172645463325252UL;
    static uint Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (uint)(s >> 11); }
    static byte[] Pool = { 0x00, 0x41, 0x7f, 0x80, 0xbf, 0xc0, 0xc1, 0xc2, 0xdf, 0xe0, 0xed, 0xef, 0xf0, 0xf4, 0xf5, 0xf8, 0xfc, 0xfe, 0xff, 0x9f, 0xa0, 0xbb, 0x8f, 0x90, 0x2b, 0x2d, 0x2e, 0x7e, 0xd8, 0xdc, 0xdb, 0xdf, 0xfd };
    static string H(byte[] b) { var sb = new StringBuilder(); foreach (var x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }
    static string E(string t) { var sb = new StringBuilder(); foreach (char c in t) sb.Append(c < 0x20 || c > 0x7e ? "\\u" + ((int)c).ToString("x4") : c.ToString()); return sb.ToString(); }
    static string Run(Func<object> f) { try { var r = f(); if (r is byte[]) return "B:" + H((byte[])r); if (r is string) return "S:" + E((string)r); return "" + r; } catch (Exception e) { return "THROW " + e.GetType().Name; } }
    static void Main() {
        string[] names = { "utf-8", "utf-16", "utf-16BE", "utf-32", "utf-32BE", "utf-7", "us-ascii", "iso-8859-1" };
        for (int i = 0; i < 6000; i++) {
            int n = (int)(Next() % 9);
            var b = new byte[n];
            for (int k = 0; k < n; k++) b[k] = Next() % 4 == 0 ? (byte)Next() : Pool[Next() % Pool.Length];
            string en = names[Next() % names.Length];
            int mode = (int)(Next() % 3);
            int cut = n == 0 ? 0 : (int)(Next() % (uint)(n + 1));
            string id = en + "|" + mode + "|" + cut + "|" + H(b);
            Func<Encoding> mk = () => {
                var enc = Encoding.GetEncoding(en);
                if (mode == 0) return enc;
                if (mode == 1) return Encoding.GetEncoding(en, new EncoderReplacementFallback("?!"), new DecoderReplacementFallback("<>"));
                return Encoding.GetEncoding(en, new EncoderExceptionFallback(), new DecoderExceptionFallback());
            };
            Console.WriteLine("dec." + i + " " + id + "\t" + Run(() => mk().GetString(b)) + "|" + Run(() => mk().GetCharCount(b)) + "|" + Run(() => mk().GetMaxCharCount(n)) + "|" + Run(() => {
                var d = mk().GetDecoder(); var o = new char[64]; int c1 = d.GetChars(b, 0, cut, o, 0, false); int c2 = d.GetChars(b, cut, n - cut, o, c1, true); return new string(o, 0, c1 + c2); }));
            string str; { var sb = new StringBuilder(); int m = (int)(Next() % 6); char[] cp = { 'a', 'é', 'Ā', '\ud800', '\udc00', '\ud83d', '\ude00', '€', '￾', '\u0000', 'あ' }; for (int k = 0; k < m; k++) sb.Append(cp[Next() % cp.Length]); str = sb.ToString(); }
            Console.WriteLine("enc." + i + " " + en + "|" + mode + "|" + E(str) + "\t" + Run(() => mk().GetBytes(str)) + "|" + Run(() => mk().GetByteCount(str)) + "|" + Run(() => mk().GetMaxByteCount(str.Length)) + "|" + Run(() => {
                var e = mk().GetEncoder(); var o = new byte[64]; int sc = str.Length == 0 ? 0 : (int)(Next() % (uint)str.Length) ; int c1 = e.GetBytes(str.ToCharArray(), 0, sc, o, 0, false); int c2 = e.GetBytes(str.ToCharArray(), sc, str.Length - sc, o, c1, true); var r = new byte[c1 + c2]; Array.Copy(o, r, r.Length); return r; }));
        }
    }
}
