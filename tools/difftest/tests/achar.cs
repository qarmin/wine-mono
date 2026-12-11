using System;
using System.Globalization;
using System.Text;
class P {
    static void Main() {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        for (int cp = 0; cp < 0x10000; cp++) {
            if (cp >= 0xD800 && cp < 0xE000) continue;
            char ch = (char)cp;
            var o = new StringBuilder();
            o.Append((int)char.GetUnicodeCategory(ch)).Append(',');
            o.Append(((int)char.ToUpperInvariant(ch)).ToString("x")).Append(',').Append(((int)char.ToLowerInvariant(ch)).ToString("x")).Append(',');
            o.Append(((int)char.ToUpper(ch, tr)).ToString("x")).Append(',').Append(((int)char.ToLower(ch, tr)).ToString("x")).Append(',');
            o.Append(char.GetNumericValue(ch).ToString("R", CultureInfo.InvariantCulture)).Append(',');
            o.Append(CharUnicodeInfo.GetDecimalDigitValue(ch)).Append(',').Append(CharUnicodeInfo.GetDigitValue(ch)).Append(',');
            o.Append(char.IsWhiteSpace(ch) ? 'W' : '-').Append(char.IsControl(ch) ? 'C' : '-').Append(',').Append(CompareInfo.IsSortable(ch) ? 'S' : '-');
            Console.WriteLine("c." + cp.ToString("x4") + "\t" + o);
        }
    }
}
