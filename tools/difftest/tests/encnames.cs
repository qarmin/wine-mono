using System; using System.Text; using System.Globalization;
class EncNames { static void Main() {
 foreach (var i in Encoding.GetEncodings()) { string n; try { n = Encoding.GetEncoding(i.CodePage).EncodingName; } catch (Exception e) { n = "THROW"; }
  Console.WriteLine("e\t" + i.CodePage + "\t" + i.Name + "\t" + i.DisplayName + "\t" + n); }
} }
