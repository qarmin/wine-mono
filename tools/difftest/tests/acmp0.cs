using System;
using System.Globalization;
using System.Text;
class P {
    static void Main() {
        var ci = CultureInfo.InvariantCulture.CompareInfo;
        var opts = new[] { CompareOptions.None, CompareOptions.IgnoreSymbols, CompareOptions.IgnoreNonSpace };
        for (int blk = 0; blk < 0x10000; blk += 256) {
            var sb = new StringBuilder();
            foreach (var o in opts) {
                for (int i = 0; i < 256; i++) { string s = ((char)(blk + i)).ToString(); sb.Append(Math.Sign(ci.Compare("", s, o)) + 1); sb.Append(Math.Sign(ci.Compare("a", s, o)) + 1); }
                sb.Append('|');
            }
            Console.WriteLine("z." + blk.ToString("x4") + "\t" + sb);
        }
        for (int cp = 0x10000; cp < 0x110000; cp += 97) {
            string s = char.ConvertFromUtf32(cp);
            Console.WriteLine("s." + cp.ToString("x6") + "\t" + (Math.Sign(ci.Compare("", s)) + 1) + (Math.Sign(ci.Compare("a", s)) + 1) + (Math.Sign(ci.Compare("一", s)) + 1));
        }
    }
}
