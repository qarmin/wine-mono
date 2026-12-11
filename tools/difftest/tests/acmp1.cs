using System;
using System.Globalization;
using System.Text;
class P {
    static void Main() {
        var ci = CultureInfo.InvariantCulture.CompareInfo;
        string[] refs = { "", " ", "!", "0", "a", "é", "z" };
        for (int blk = 0; blk < 0x10000; blk += 256) {
            var sb = new StringBuilder();
            for (int i = 0; i < 256; i++) {
                int cp = blk + i;
                if (cp >= 0xD800 && cp < 0xE000) { sb.Append("-------"); continue; }
                string s = ((char)cp).ToString();
                foreach (var r in refs) sb.Append(Math.Sign(ci.Compare(s, r)) + 1);
            }
            Console.WriteLine("y." + blk.ToString("x4") + "\t" + sb);
        }
    }
}
