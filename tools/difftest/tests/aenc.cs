using System; using System.Collections.Generic; using System.Text;
class AEnc {
 static readonly string[] FULL = { };
 static readonly int[] ONLY = { };
 static string H(string key, StringBuilder sb) { foreach (var f in FULL) if (key.Contains(f)) return sb.ToString(); var m = System.Security.Cryptography.MD5.Create(); return BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", ""); }
 static string Hex(byte[] b) { var sb = new StringBuilder(); foreach (byte x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }
 static string Hs(string s) { var sb = new StringBuilder(); foreach (char c in s) sb.Append(((int)c).ToString("x4")); return sb.ToString(); }
 static void Main() {
  for (int cp = 1; cp < 65536; cp++) {
   Encoding e, er, ee;
   if (ONLY.Length > 0 && Array.IndexOf(ONLY, cp) < 0) continue;
   try { e = Encoding.GetEncoding(cp); } catch (Exception) { continue; }
   string id = "ea." + cp.ToString("d5");
   try {
    er = Encoding.GetEncoding(cp, new EncoderReplacementFallback("<?>"), new DecoderReplacementFallback("<!>"));
    ee = Encoding.GetEncoding(cp, new EncoderExceptionFallback(), new DecoderExceptionFallback());
    Console.WriteLine(id + ".props\t" + e.IsSingleByte + "|" + e.GetMaxByteCount(10) + "|" + e.GetMaxCharCount(10) + "|" + e.WebName + "|" + e.EncodingName + "|" + e.BodyName + "|" + e.HeaderName + "|" + e.IsBrowserDisplay + e.IsBrowserSave + e.IsMailNewsDisplay + e.IsMailNewsSave + "|" + e.GetType().Name + "|" + e.EncoderFallback.GetType().Name + "|" + e.DecoderFallback.GetType().Name + "|" + Hex(e.GetPreamble()) + "|" + e.GetMaxByteCount(0) + "|" + e.GetMaxCharCount(0));
    if (cp >= 1200 && cp <= 1201 || cp == 12000 || cp == 12001 || cp == 65001 || cp == 65000) continue;
    for (int b = 0; b < 0x10000; b += 256) {
     var sb = new StringBuilder(); var sr = new StringBuilder(); var se = new StringBuilder();
     for (int c = b; c < b + 256; c++) {
      string s = ((char)c).ToString();
      try { sb.Append(Hex(e.GetBytes(s))).Append(','); } catch (Exception x) { sb.Append("EX,"); }
      try { sr.Append(Hex(er.GetBytes(s))).Append(','); } catch (Exception x) { sr.Append("EX,"); }
      try { se.Append(Hex(ee.GetBytes(s))).Append(','); } catch (Exception x) { se.Append("EX,"); }
     }
     Console.WriteLine(id + ".enc" + b.ToString("x4") + "\t" + H(id + ".enc" + b.ToString("x4"), sb));
     Console.WriteLine(id + ".rep" + b.ToString("x4") + "\t" + H(id + ".rep" + b.ToString("x4"), sr));
     Console.WriteLine(id + ".exc" + b.ToString("x4") + "\t" + H(id + ".exc" + b.ToString("x4"), se));
    }
    for (int lead = 0; lead < 256; lead++) {
     var sb = new StringBuilder(); var sr = new StringBuilder(); var se = new StringBuilder();
     for (int tr = 0; tr < 256; tr++) {
      byte[] by = { (byte)lead, (byte)tr };
      try { sb.Append(Hs(e.GetString(by))).Append(','); } catch (Exception x) { sb.Append("EX,"); }
      try { sr.Append(Hs(er.GetString(by))).Append(','); } catch (Exception x) { sr.Append("EX,"); }
      try { se.Append(Hs(ee.GetString(by))).Append(','); } catch (Exception x) { se.Append("EX,"); }
     }
     Console.WriteLine(id + ".dec" + lead.ToString("x2") + "\t" + H(id + ".dec" + lead.ToString("x2"), sb));
     Console.WriteLine(id + ".drp" + lead.ToString("x2") + "\t" + H(id + ".drp" + lead.ToString("x2"), sr));
     Console.WriteLine(id + ".dex" + lead.ToString("x2") + "\t" + H(id + ".dex" + lead.ToString("x2"), se));
    }
   } catch (Exception x) { Console.WriteLine(id + ".fail\t" + x.GetType().Name); }
  }
 } }
