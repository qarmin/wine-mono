using System;
using System.Globalization;
using System.Text;
class P {
    static void Main() {
        string[] ss = { "", "a", "z", "0", ".", "­", "ä", "あ", "\ud800", "\udc00", "\ud83d", "\ude00", "😀", "😁", "𐀀", "𐀁", "𠀀", "￿", "�", "", "͸", "ሀ", "一", "㐀" };
        foreach (var cn in new[] { "", "en-US", "th-TH", "hi-IN", "ja-JP" }) {
            var ci = CultureInfo.GetCultureInfo(cn).CompareInfo;
            for (int i = 0; i < ss.Length; i++) {
                var sb = new StringBuilder();
                foreach (var o in new[] { CompareOptions.None, CompareOptions.IgnoreCase, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType, CompareOptions.IgnoreSymbols })
                    for (int j = 0; j < ss.Length; j++) sb.Append(Math.Sign(ci.Compare(ss[i], ss[j], o))+1);
                Console.WriteLine("cmp." + cn + "." + i + "\t" + sb);
                Console.WriteLine("idx." + cn + "." + i + "\t" + ci.IndexOf("x" + ss[i] + "y", "y") + "," + ci.IndexOf("x" + ss[i] + "y", ss[i]) + "," + ci.IsPrefix(ss[i] + "x", "x") + "," + ci.IsSuffix("x" + ss[i], "x") + "," + ci.IsPrefix("x", ss[i]) + "," + ci.LastIndexOf("x" + ss[i] + "y", ss[i]));
            }
        }
    }
}
