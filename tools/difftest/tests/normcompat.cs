using System; using System.Text;
class NormCompat {
 static string Hex(string s) { var sb = new StringBuilder(); foreach (char ch in s) sb.Append(((int)ch).ToString("x4")); return sb.ToString(); }
 static void Main() {
 for (int c = 0; c < 0x10000; c++) { if (c >= 0xD800 && c < 0xE000) continue; string s = ((char)c).ToString();
  try { Console.WriteLine("n\t" + c.ToString("x4") + "\t" + Hex(s.Normalize(NormalizationForm.FormD)) + "\t" + Hex(s.Normalize(NormalizationForm.FormKD)) + "\t" + Hex(s.Normalize(NormalizationForm.FormC)) + "\t" + Hex(s.Normalize(NormalizationForm.FormKC))); } catch (Exception) { Console.WriteLine("n\t" + c.ToString("x4") + "\tTHROW"); } }
} }
