using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Resources;
using System.Text;
// Manifest resources and ResourceManager with obfuscator style type/resource names (Wine Bugzilla 48303, SofTalk: MissingManifestResourceException for a type named with characters like ` * { ( #).
class P {
    static void T(string id, Func<object> a) { try { Console.WriteLine(id + "\t" + a()); } catch (Exception e) { Console.WriteLine(id + "\t" + e.GetType().Name + ": " + e.Message.Split('\n')[0]); } }
    static byte[] ResBytes(string key, string val) { var ms = new MemoryStream(); var w = new ResourceWriter(ms); w.AddResource(key, val); w.Generate(); return ms.ToArray(); }
    static string Esc(string n) { var sb = new StringBuilder(); foreach (char c in n) { if (",+&*[]\\".IndexOf(c) >= 0) sb.Append('\\'); sb.Append(c); } return sb.ToString(); }
    static void Main() {
        string dir = Path.Combine(Path.GetTempPath(), "aresx" + Environment.TickCount);
        Directory.CreateDirectory(dir);
        string[] names = { "UZo>`TR$RWIv jFA2*{7q_(#", "plain", "A.B.C", "with space", "q?mark", "star*", "brace{0}", "hash#x", "tick`1", "plus+nested", "back\\slash", "unié中", "comma,x", "amp&x", "pct%41", "lt<gt>", "semi;colon", "brack[et]", "eq=uals", "quote\"x", "dollar$", "caret^", "tilde~", "bang!", "at@x", "pipe|x", "colon:x", "slash/x", "ctrl\u0001x" };
        var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("ResAsm"), AssemblyBuilderAccess.RunAndSave, dir);
        var mb = ab.DefineDynamicModule("ResAsm", "ResAsm.dll");
        for (int i = 0; i < names.Length; i++) {
            var tb = mb.DefineType("NS." + names[i], TypeAttributes.Public | TypeAttributes.Class);
            tb.DefineDefaultConstructor(MethodAttributes.Public);
            tb.CreateType();
            var rw = mb.DefineResource("NS." + Esc(names[i]) + ".resources", "res" + i);
            var ms = new MemoryStream(); var w = new ResourceWriter(ms); w.AddResource("k", "value" + i); w.Generate();
            rw.AddResource("k", "value" + i);
        }
        ab.Save("ResAsm.dll");
        var asm = Assembly.LoadFrom(Path.Combine(dir, "ResAsm.dll"));
        T("names.count", () => asm.GetManifestResourceNames().Length);
        for (int i = 0; i < names.Length; i++) {
            int n = i; string id = "r" + i.ToString("00");
            T(id + ".type", () => asm.GetType("NS." + names[n]) != null);
            T(id + ".typename", () => { var t = asm.GetTypes()[n]; return t.Name + "|" + t.FullName + "|" + t.Namespace; });
            T(id + ".stream", () => asm.GetManifestResourceStream("NS." + Esc(names[n]) + ".resources") != null);
            T(id + ".stream.type", () => { var t = asm.GetTypes()[n]; return asm.GetManifestResourceStream(t, t.Name + ".resources") != null; });
            T(id + ".rm", () => new ResourceManager(asm.GetTypes()[n]).GetString("k"));
            T(id + ".rm.name", () => new ResourceManager("NS." + Esc(names[n]), asm).GetString("k"));
        }
        T("names.list", () => { var l = new System.Collections.Generic.List<string>(Array.ConvertAll(asm.GetManifestResourceNames(), s => s.Replace("\u0001", "^A"))); l.Sort(StringComparer.Ordinal); return string.Join("|", l); });
        try { Directory.Delete(dir, true); } catch { }
    }
}
