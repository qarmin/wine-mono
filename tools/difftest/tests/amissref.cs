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
        var missI = bm.DefineType("IMissing", TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract);
        missI.DefineMethod("M", MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual | MethodAttributes.NewSlot | MethodAttributes.HideBySig, typeof(void), Type.EmptyTypes);
        Type missIT = missI.CreateType();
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
        var fi = am.DefineType("FieldInst", TypeAttributes.Public | TypeAttributes.Class);
        fi.DefineDefaultConstructor(MethodAttributes.Public);
        fi.DefineField("f", missT, FieldAttributes.Public);
        fi.CreateType();
        var fs = am.DefineType("FieldStat", TypeAttributes.Public | TypeAttributes.Class);
        fs.DefineDefaultConstructor(MethodAttributes.Public);
        fs.DefineField("f", missT, FieldAttributes.Public | FieldAttributes.Static);
        fs.CreateType();
        var bs = am.DefineType("BaseMissing", TypeAttributes.Public | TypeAttributes.Class, missT);
        bs.DefineDefaultConstructor(MethodAttributes.Public);
        bs.CreateType();
        var im = am.DefineType("ImplMissing", TypeAttributes.Public | TypeAttributes.Class, typeof(object), new[] { missIT });
        im.DefineDefaultConstructor(MethodAttributes.Public);
        var imm = im.DefineMethod("M", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(void), Type.EmptyTypes);
        imm.GetILGenerator().Emit(OpCodes.Ret);
        im.CreateType();
        var vm = am.DefineType("VirtMissing", TypeAttributes.Public | TypeAttributes.Class);
        vm.DefineDefaultConstructor(MethodAttributes.Public);
        var vmm = vm.DefineMethod("V", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.NewSlot | MethodAttributes.HideBySig, typeof(void), new[] { missT });
        vmm.GetILGenerator().Emit(OpCodes.Ret);
        var vmr = vm.DefineMethod("R", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.NewSlot | MethodAttributes.HideBySig, missT, Type.EmptyTypes);
        il = vmr.GetILGenerator(); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ret);
        vm.CreateType();
        var gen = am.DefineType("GenField", TypeAttributes.Public | TypeAttributes.Class);
        gen.DefineDefaultConstructor(MethodAttributes.Public);
        gen.DefineField("f", typeof(System.Collections.Generic.List<>).MakeGenericType(missT), FieldAttributes.Public);
        gen.CreateType();
        var lu = am.DefineType("LocalUse", TypeAttributes.Public | TypeAttributes.Class);
        lu.DefineDefaultConstructor(MethodAttributes.Public);
        var lm = lu.DefineMethod("Run", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes);
        il = lm.GetILGenerator(); il.DeclareLocal(missT); il.Emit(OpCodes.Ldc_I4_5); il.Emit(OpCodes.Ret);
        var cm = lu.DefineMethod("Create", MethodAttributes.Public | MethodAttributes.Static, typeof(object), Type.EmptyTypes);
        il = cm.GetILGenerator(); il.Emit(OpCodes.Newobj, missT.GetConstructor(Type.EmptyTypes)); il.Emit(OpCodes.Ret);
        var tm = lu.DefineMethod("TryCatch", MethodAttributes.Public | MethodAttributes.Static, typeof(string), Type.EmptyTypes);
        il = tm.GetILGenerator(); il.DeclareLocal(typeof(string));
        il.BeginExceptionBlock();
        il.Emit(OpCodes.Call, cm); il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldstr, "created"); il.Emit(OpCodes.Stloc_0);
        il.BeginCatchBlock(typeof(Exception));
        il.Emit(OpCodes.Callvirt, typeof(object).GetMethod("GetType")); il.Emit(OpCodes.Callvirt, typeof(Type).GetProperty("Name").GetGetMethod()); il.Emit(OpCodes.Stloc_0);
        il.EndExceptionBlock();
        il.Emit(OpCodes.Ldloc_0); il.Emit(OpCodes.Ret);
        lu.CreateType();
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
        foreach (string n in new[] { "FieldInst", "FieldStat", "BaseMissing", "ImplMissing", "GenField", "VirtMissing", "LocalUse" }) {
            Type ct = null;
            T(n + ".gettype", () => { ct = asm.GetType(n); return ct != null; });
            if (ct == null) continue;
            T(n + ".create", () => Activator.CreateInstance(ct) != null);
            T(n + ".create2", () => Activator.CreateInstance(ct) != null);
            T(n + ".getfields", () => ct.GetFields().Length);
            T(n + ".getmethods", () => ct.GetMethods().Length);
            T(n + ".getinterfaces", () => ct.GetInterfaces().Length);
            T(n + ".basetype", () => ct.BaseType.Name);
            T(n + ".members", () => ct.GetMembers().Length);
            T(n + ".runcctor", () => { RuntimeHelpers.RunClassConstructor(ct.TypeHandle); return "ok"; });
            T(n + ".sizeof", () => System.Runtime.InteropServices.Marshal.SizeOf(ct));
        }
        {
            Type lut = asm.GetType("LocalUse");
            T("LocalUse.Run", () => lut.GetMethod("Run").Invoke(null, null));
            T("LocalUse.Create", () => lut.GetMethod("Create").Invoke(null, null));
            T("LocalUse.TryCatch", () => lut.GetMethod("TryCatch").Invoke(null, null));
        }
        T("asm.gettypes", () => asm.GetTypes().Length);
        T("asm.gettypes.rtle", () => { try { asm.GetTypes(); return "none"; } catch (ReflectionTypeLoadException e) { return e.Types.Length + "/" + e.LoaderExceptions.Length; } });
        T("getmethods", () => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length);
        try { Directory.Delete(dir, true); } catch { }
    }
}
