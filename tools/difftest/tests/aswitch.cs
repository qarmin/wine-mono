using System;
using System.Reflection.Emit;
// switch fed by values of other stack types (wine-mono issue 240: CefSharp.Internals.CefBrowserHostWrapper:GetCefKeyboardModifiers (ulong,long) failed with InvalidProgramException at a switch).
class P {
    static void T(string id, Func<object> a) { try { Console.WriteLine(id + "\t" + a()); } catch (Exception e) { Console.WriteLine(id + "\t" + e.GetType().Name); } }
    static object Run(Type arg, Action<ILGenerator> push, object value, bool sub = false) {
        var dm = new DynamicMethod("f", typeof(int), new[] { arg }, typeof(P).Module, true);
        var il = dm.GetILGenerator();
        Label l0 = il.DefineLabel(), l1 = il.DefineLabel(), l2 = il.DefineLabel(), d = il.DefineLabel();
        il.Emit(OpCodes.Ldarg_0);
        push(il);
        if (sub) { il.Emit(OpCodes.Ldarg_0); }
        il.Emit(OpCodes.Switch, new[] { l0, l1, l2 });
        il.Emit(OpCodes.Br, d);
        il.MarkLabel(l0); il.Emit(OpCodes.Ldc_I4, 10); il.Emit(OpCodes.Ret);
        il.MarkLabel(l1); il.Emit(OpCodes.Ldc_I4, 11); il.Emit(OpCodes.Ret);
        il.MarkLabel(l2); il.Emit(OpCodes.Ldc_I4, 12); il.Emit(OpCodes.Ret);
        il.MarkLabel(d); il.Emit(OpCodes.Ldc_I4, -1); il.Emit(OpCodes.Ret);
        return dm.CreateDelegate(typeof(Func<,>).MakeGenericType(arg, typeof(int))).DynamicInvoke(value);
    }
    static void Main() {
        T("i4", () => Run(typeof(int), il => { }, 1));
        T("i4.neg", () => Run(typeof(int), il => { }, -1));
        T("i4.big", () => Run(typeof(int), il => { }, 7));
        T("u4", () => Run(typeof(uint), il => { }, 2u));
        T("i8", () => Run(typeof(long), il => { }, 1L));
        T("i8.big", () => Run(typeof(long), il => { }, 0x100000001L));
        T("u8", () => Run(typeof(ulong), il => { }, 2UL));
        T("i8.sub", () => Run(typeof(long), il => { il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldc_I8, 5L); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Sub); }, 6L));
        T("native", () => Run(typeof(IntPtr), il => { }, new IntPtr(1)));
        T("native.conv", () => Run(typeof(int), il => { il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Conv_I); }, 1));
        T("native.convu", () => Run(typeof(int), il => { il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Conv_U); }, 2));
        T("i2", () => Run(typeof(short), il => { }, (short)1));
        T("u1", () => Run(typeof(byte), il => { }, (byte)2));
        T("bool", () => Run(typeof(bool), il => { }, true));
        T("char", () => Run(typeof(char), il => { }, (char)1));
    }
}
