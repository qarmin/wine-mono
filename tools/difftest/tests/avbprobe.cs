using System;
using System.IO;
using System.Text;
using Microsoft.VisualBasic;
class P {
    static void T(string id, Func<object> f) { try { Console.WriteLine(id + "\t" + f()); } catch (Exception e) { Console.WriteLine(id + "\tTHROW " + e.GetType().Name + " " + e.Message); } }
    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        T("a", () => Strings.Format("abc", ">"));
        T("b", () => Strings.Format((object)"abc", ">"));
        T("c", () => Strings.Format("hello", "<"));
        T("d", () => Strings.Format("abc", "@@@@@"));
        T("e", () => Strings.Format("abc", "&&&&&"));
        T("f", () => Strings.Format("12.5", "0.00"));
        T("g", () => Strings.Format(12.5, "0.00"));
        T("h", () => Strings.Format("abc"));
        T("i", () => Strings.Format("abc", ""));
        T("j", () => Strings.Format("abc", "General"));
    }
}
