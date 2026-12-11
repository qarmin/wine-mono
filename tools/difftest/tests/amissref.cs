using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
class P {
    static void T(string id, Func<object> a) { try { Console.WriteLine(id + "\t" + a()); } catch (Exception e) { Console.WriteLine(id + "\t" + e.GetType().Name); } }
    static void Main() {
        string dir = Path.Combine(Path.GetTempPath(), "amissref" + Environment.TickCount);
        Directory.CreateDirectory(dir);
        var b = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("MissB"), AssemblyBuilderAccess.RunAndSave, dir);
        var bm = b.DefineDynamicModule("MissB", "MissB.dll");
        var miss = bm.DefineType("Missing", TypeAttributes.Public | TypeAttributes.Class);
        miss.DefineDefaultConstructor(MethodAttributes.Public);
        Type missT = miss.CreateType();
        b.Save("MissB.dll");
        var a = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("MissA"), AssemblyBuilderAccess.RunAndSave, dir);
        var am = a.DefineDynamicModule("MissA", "MissA.dll");
        var u = am.DefineType("Uses", TypeAttributes.Public | TypeAttributes.Class);
        u.DefineDefaultConstructor(MethodAttributes.Public);
        var ok = u.DefineMethod("Ok", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes);
        var il = ok.GetILGenerator(); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Ret);
        var par = u.DefineMethod("Par", MethodAttributes.Public | MethodAttributes.Static, typeof(void), new[] { missT });
        il = par.GetILGenerator(); il.Emit(OpCodes.Ret);
        var ret = u.DefineMethod("Ret", MethodAttributes.Public | MethodAttributes.Static, missT, Type.EmptyTypes);
        il = ret.GetILGenerator(); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ret);
        u.CreateType();
        a.Save("MissA.dll");
        File.Delete(Path.Combine(dir, "MissB.dll"));
        var asm = Assembly.LoadFrom(Path.Combine(dir, "MissA.dll"));
        Type t = asm.GetType("Uses");
        foreach (string n in new[] { "Ok", "Par", "Ret" }) {
            MethodInfo m = null;
            T(n + ".get", () => { m = t.GetMethod(n); return m != null; });
            if (m == null) continue;
            T(n + ".isgeneric", () => m.IsGenericMethod);
            T(n + ".containsgp", () => m.ContainsGenericParameters);
            T(n + ".declaring", () => m.DeclaringType);
            T(n + ".attrs", () => (int)m.Attributes);
            T(n + ".genargs", () => m.GetGenericArguments().Length);
            T(n + ".body", () => m.GetMethodBody() != null);
            T(n + ".params", () => m.GetParameters().Length);
            if (n != "Ret") T(n + ".prepare", () => { RuntimeHelpers.PrepareMethod(m.MethodHandle); return "ok"; });
            T(n + ".invoke", () => m.Invoke(null, n == "Par" ? new object[] { null } : null));
        }
        T("getmethods", () => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length);
        try { Directory.Delete(dir, true); } catch { }
    }
}
