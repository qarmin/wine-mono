using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

// Loads every managed assembly in a directory and JIT-compiles every method: surfaces invalid IL (obfuscators), missing members/types
// and loader errors the same way for the native CLR and Mono. Output: one `id<TAB>result` line per problem plus a summary per assembly.
static class JitAll
{
    static readonly BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    static readonly Regex Paths = new Regex(@"[A-Za-z]:[\\/][^\s'""]*", RegexOptions.Compiled);
    static StreamWriter Out;

    static string Short(Exception e)
    {
        string m = e.Message ?? "";
        int nl = m.IndexOfAny(new[] { '\r', '\n' }); if (nl >= 0) m = m.Substring(0, nl);
        return e.GetType().Name + ": " + Paths.Replace(m, "<path>");
    }

    static void Line(string id, string v) { Out.WriteLine(id + "\t" + v); Out.Flush(); }

    static void Main(string[] args)
    {
        string dir = Path.GetFullPath(args[0]);
        Environment.CurrentDirectory = dir;
        Environment.SetEnvironmentVariable("PATH", dir + ";" + Environment.GetEnvironmentVariable("PATH"));
        Out = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string n = new AssemblyName(e.Name).Name;
            foreach (string ext in new[] { ".dll", ".exe" }) { string p = Path.Combine(dir, n + ext); if (File.Exists(p)) return Assembly.LoadFrom(p); }
            return null;
        };
        var files = new List<string>(Directory.GetFiles(dir, "*.dll")); files.AddRange(Directory.GetFiles(dir, "*.exe"));
        files.Sort(StringComparer.OrdinalIgnoreCase);
        foreach (string f in files)
        {
            string name = Path.GetFileName(f);
            try { AssemblyName.GetAssemblyName(f); } catch (BadImageFormatException) { Line(name + "|kind", "native"); continue; } catch (Exception e) { Line(name + "|kind", Short(e)); continue; }
            Assembly a;
            try { a = Assembly.LoadFrom(f); } catch (Exception e) { Line(name + "|load", Short(e)); continue; }
            Type[] types;
            try { types = a.GetTypes(); }
            catch (ReflectionTypeLoadException e)
            {
                foreach (Exception le in e.LoaderExceptions) Line(name + "|typeload", Short(le));
                types = Array.FindAll(e.Types, t => t != null);
            }
            catch (Exception e) { Line(name + "|gettypes", Short(e)); continue; }
            int methods = 0, failed = 0;
            foreach (Type t in types)
            {
                if (t.ContainsGenericParameters) continue;
                MethodBase[] ms;
                try
                {
                    var l = new List<MethodBase>(t.GetMethods(All)); l.AddRange(t.GetConstructors(All));
                    ConstructorInfo cc = t.TypeInitializer; if (cc != null && !l.Contains(cc)) l.Add(cc);
                    ms = l.ToArray();
                }
                catch (Exception e) { Line(name + "|members|" + t.FullName, Short(e)); continue; }
                foreach (MethodBase m in ms)
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0) continue;
                    methods++;
                    try
                    {
                        if (m.GetMethodBody() == null) { methods--; continue; }
                        RuntimeHelpers.PrepareMethod(m.MethodHandle);
                    }
                    catch (Exception e) { failed++; Line(name + "|jit|" + t.FullName + "::" + m.Name, Short(e)); }
                }
            }
            Line(name + "|summary", "types=" + types.Length + " methods=" + methods + " failed=" + failed);
        }
        Line("done", "1");
    }
}
