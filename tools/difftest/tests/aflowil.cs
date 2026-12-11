using System;
using System.Reflection.Emit;
// IL (as produced by obfuscators) whose block is reached with a non-empty stack only by a later backward branch, plus a constant branch guarding a block that must not be imported.
class P {
    static void T(string id, Func<object> a) { try { Console.WriteLine(id + "\t" + a()); } catch (Exception e) { Console.WriteLine(id + "\t" + e.GetType().Name); } }
    static void Main() {
        T("backward.stack", () => {
            var dm = new DynamicMethod("f", typeof(int), Type.EmptyTypes, typeof(P).Module, true);
            var il = dm.GetILGenerator();
            Label block = il.DefineLabel(), start = il.DefineLabel();
            il.Emit(OpCodes.Br, start);
            il.MarkLabel(block);
            il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ret);
            il.MarkLabel(start);
            il.Emit(OpCodes.Ldc_I4_5); il.Emit(OpCodes.Br, block);
            return ((Func<int>)dm.CreateDelegate(typeof(Func<int>)))();
        });
        T("backward.two", () => {
            var dm = new DynamicMethod("f", typeof(int), new[] { typeof(int) }, typeof(P).Module, true);
            var il = dm.GetILGenerator();
            Label a = il.DefineLabel(), b = il.DefineLabel(), start = il.DefineLabel();
            il.Emit(OpCodes.Br, start);
            il.MarkLabel(a);
            il.Emit(OpCodes.Ldc_I4, 100); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ret);
            il.MarkLabel(b);
            il.Emit(OpCodes.Ldc_I4_2); il.Emit(OpCodes.Mul); il.Emit(OpCodes.Br, a);
            il.MarkLabel(start);
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Br, b);
            return ((Func<int, int>)dm.CreateDelegate(typeof(Func<int, int>)))(21);
        });
        T("constbranch", () => {
            var dm = new DynamicMethod("f", typeof(int), Type.EmptyTypes, typeof(P).Module, true);
            var il = dm.GetILGenerator();
            Label end = il.DefineLabel();
            il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Brtrue, end);
            il.Emit(OpCodes.Ldc_I4, 42); il.Emit(OpCodes.Ret);
            il.MarkLabel(end);
            il.Emit(OpCodes.Ldc_I4_7); il.Emit(OpCodes.Ret);
            return ((Func<int>)dm.CreateDelegate(typeof(Func<int>)))();
        });
    }
}
