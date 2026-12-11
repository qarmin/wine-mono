using System;
using System.Collections;
class Foo { } class Bar : Foo { } struct S { } enum E { A }
class P {
    static void T(string id, Action a) { try { a(); Console.WriteLine(id + "\tOK"); } catch (Exception e) { Console.WriteLine(id + "\t" + e.GetType().Name + ": " + e.Message); } }
    static void Main() {
        object o = "s", i5 = 5, foo = new Foo(); object arr = new int[1];
        T("cls.foo", () => { var x = (Bar)foo; });
        T("cls.str", () => { var x = (string)i5; });
        T("cls.array", () => { var x = (Array)i5; });
        T("cls.iconv", () => { var x = (IConvertible)new object(); });
        T("cls.ilist", () => { var x = (IList)o; });
        T("cls.arr", () => { var x = (long[])arr; });
        T("cls.null", () => { var x = (Bar)null; });
        T("unbox.int", () => { var x = (int)o; });
        T("unbox.long", () => { var x = (long)i5; });
        T("unbox.struct", () => { var x = (S)o; });
        T("unbox.enum", () => { var x = (E)o; });
        T("unbox.nullable", () => { var x = (int?)o; });
        T("generic", () => G<Bar>(foo));
        T("as.cast.iface", () => { var x = (IDisposable)foo; });
    }
    static T G<T>(object o) { return (T)o; }
}
