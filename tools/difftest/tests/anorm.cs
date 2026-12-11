using System; using System.Text;
class ANorm {
 static void Main() {
  for (int c = 0; c < 0x10000; c++) { if (c >= 0xD800 && c < 0xE000) continue; string s = ((char)c).ToString();
   var sb = new StringBuilder();
   foreach (var f in new[] { NormalizationForm.FormC, NormalizationForm.FormD, NormalizationForm.FormKC, NormalizationForm.FormKD }) { try { sb.Append(s.IsNormalized(f) ? '1' : '0'); } catch (Exception) { sb.Append('x'); } }
   Console.WriteLine("q" + c.ToString("x4") + "\t" + sb);
  }
 } }
