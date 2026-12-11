using System; using System.Globalization; using System.Text;
class ASortKeySweep {
 static string Hex(byte[] b) { var sb = new StringBuilder(); foreach (byte x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }
 static void Main() {
  var ci = CultureInfo.InvariantCulture;
  string[] cn = { "", "ja-JP", "ko-KR", "zh-CN", "zh-TW", "de-DE", "tr-TR" };
  foreach (string name in cn) {
   var c = CultureInfo.GetCultureInfo(name);
   for (int cp = 0; cp < 0x10000; cp++) { if (cp >= 0xD800 && cp < 0xE000) continue;
    if (name != "" && cp >= 0x3000 ? false : false) continue;
    string s = ((char)cp).ToString();
    try { Console.WriteLine("sk." + name + "." + cp.ToString("x4") + "\t" + Hex(c.CompareInfo.GetSortKey(s, CompareOptions.None).KeyData) + "," + Hex(c.CompareInfo.GetSortKey(s, CompareOptions.IgnoreCase | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType).KeyData)); } catch (Exception e) { Console.WriteLine("sk." + name + "." + cp.ToString("x4") + "\tTHROW " + e.GetType().Name); } }
  }
 } }
