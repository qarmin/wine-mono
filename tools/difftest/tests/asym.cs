using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

// Symmetric algorithm error behaviour per algorithm/mode/padding: decrypt/encrypt with bad lengths and bad padding.
public static class ASym
{
    static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", ""); }
    static void Run(string id, Func<object> f)
    {
        string r;
        try { r = Convert.ToString(f()); }
        catch (Exception e) { r = "THROW " + e.GetType().FullName + ": " + e.Message.Replace("\r", "\\r").Replace("\n", "\\n"); }
        Console.WriteLine(id + "\t" + r);
    }
    public static void Main()
    {
        var algs = new Dictionary<string, Func<SymmetricAlgorithm>> {
            { "Aes", () => Aes.Create() }, { "DES", () => DES.Create() }, { "3DES", () => TripleDES.Create() }, { "RC2", () => RC2.Create() },
            { "Rijndael", () => Rijndael.Create() }, { "RijndaelManaged", () => new RijndaelManaged() }, { "AesCSP", () => new AesCryptoServiceProvider() }, { "AesManaged", () => new AesManaged() },
            { "DESCSP", () => new DESCryptoServiceProvider() }, { "3DESCSP", () => new TripleDESCryptoServiceProvider() }, { "RC2CSP", () => new RC2CryptoServiceProvider() } };
        foreach (var kv in algs)
        foreach (CipherMode mode in new[] { CipherMode.CBC, CipherMode.ECB, CipherMode.CFB, CipherMode.OFB, CipherMode.CTS })
        foreach (PaddingMode pad in Enum.GetValues(typeof(PaddingMode)))
        foreach (int len in new[] { 0, 1, 7, 8, 15, 16, 17, 24, 32, 33 })
        {
            string tag = kv.Key + "|" + mode + "|" + pad + "|" + len;
            Func<SymmetricAlgorithm> mk = kv.Value;
            Func<SymmetricAlgorithm> cfg = () => { var a = mk(); a.Mode = mode; a.Padding = pad; a.Key = new byte[a.KeySize / 8].Select((x, i) => (byte)(i + 1)).ToArray(); a.IV = new byte[a.BlockSize / 8]; if (mode == CipherMode.CFB) a.FeedbackSize = 8; return a; };
            var data = new byte[len]; for (int i = 0; i < len; i++) data[i] = (byte)(i * 7 + 3);
            Run("enc|" + tag, () => { using (var a = cfg()) using (var e = a.CreateEncryptor()) { var ct = e.TransformFinalBlock(data, 0, data.Length); return pad == PaddingMode.ISO10126 ? ct.Length.ToString() : Hex(ct); } });
            Run("dec|" + tag, () => { using (var a = cfg()) using (var e = a.CreateDecryptor()) return Hex(e.TransformFinalBlock(data, 0, data.Length)); });
            Run("round|" + tag, () => { using (var a = cfg()) { var ct = a.CreateEncryptor().TransformFinalBlock(data, 0, data.Length); return Hex(a.CreateDecryptor().TransformFinalBlock(ct, 0, ct.Length)); } });
        }
        foreach (var alg in new[] { "DES", "3DES", "TripleDES", "RC2", "AES", "AES128", "AES256", "RC4", "Foo", null })
        foreach (var hn in new[] { "MD5", "SHA1", "SHA256", "SHA512", "Foo", null })
        foreach (int bits in new[] { 0, 40, 64, 128, 192, 256, 384, 1024, -8 })
        {
            string a = alg, h = hn; int b = bits;
            Run("cdk|" + a + "|" + h + "|" + b, () => { var p = new PasswordDeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }); return Hex(p.CryptDeriveKey(a, h, b, new byte[8])); });
            Run("cdk2|" + a + "|" + h + "|" + b, () => { var p = new Rfc2898DeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, 10); return Hex(p.CryptDeriveKey(a, h, b, new byte[8])); });
        }
        foreach (var hn in new[] { "MD5", "SHA1", "SHA256" })
            Run("hashnull|" + hn, () => { using (var h = HashAlgorithm.Create(hn)) return Hex(h.Hash); });
    }
}
