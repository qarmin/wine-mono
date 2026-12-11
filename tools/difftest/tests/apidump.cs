using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

static class ApiDump
{
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=";
    static readonly string[] Assemblies =
    {
        "mscorlib,b77a5c561934e089", "System,b77a5c561934e089", "System.Core,b77a5c561934e089",
        "System.Xml,b77a5c561934e089", "System.Xml.Linq,b77a5c561934e089", "System.Data,b77a5c561934e089",
        "System.Drawing,b03f5f7f11d50a3a", "System.Windows.Forms,b77a5c561934e089",
        "System.Configuration,b03f5f7f11d50a3a", "System.Runtime.Serialization,b77a5c561934e089",
        "System.ServiceModel,b77a5c561934e089", "System.Numerics,b77a5c561934e089",
        "WindowsBase,31bf3856ad364e35", "PresentationCore,31bf3856ad364e35",
        "PresentationFramework,31bf3856ad364e35", "System.Net.Http,b03f5f7f11d50a3a",
    };

    static bool IsNoiseAttr(string n)
    {
        return n.StartsWith("__") || n.StartsWith("Mono") || n.StartsWith("Security") || n.StartsWith("Reliability") || n.StartsWith("Debugger")
            || n == "CompilerGeneratedAttribute" || n == "TargetedPatchingOptOutAttribute" || n == "ExcludeFromCodeCoverageAttribute"
            || n == "MethodImplAttribute" || n == "CLSCompliantAttribute" || n == "AssemblyKeyFileAttribute" || n == "ComVisibleAttribute"
            || n.EndsWith("PermissionAttribute") || n.StartsWith("Permission") || n == "PrePrepareMethodAttribute" || n == "HostProtectionAttribute" || n == "TypeForwardedFromAttribute" || n == "NonVersionableAttribute"
            || n == "ClassInterfaceAttribute" || n == "EditorAttribute" || n == "DesignerAttribute" || n.StartsWith("ToolboxItem") || n == "ResDescriptionAttribute"
            || n == "IsReadOnlyAttribute" || n == "TypeDependencyAttribute" || n == "GuidAttribute" || n == "ExtensionAttribute" || n == "DefaultMemberAttribute";
    }

    static string Attrs(MemberInfo m)
    {
        var names = new List<string>();
        try { foreach (object a in m.GetCustomAttributes(false)) { string n = a.GetType().Name; if (!IsNoiseAttr(n)) names.Add(n); } } catch (Exception) { names.Add("?"); }
        names.Sort(StringComparer.Ordinal);
        return string.Join(",", names.ToArray());
    }

    static void Meta(List<string> o, Type t)
    {
        string id = t.FullName;
        var ifs = new List<string>();
        foreach (Type i in t.GetInterfaces()) if (i.IsVisible && !i.Name.StartsWith("_") && i.Name != "IAsyncDisposable" && i.Name != "IEquatable`1") ifs.Add(i.ToString());
        ifs.Sort(StringComparer.Ordinal);
        o.Add("TYPE " + id + " attrs=" + ((int)t.Attributes & ~(0x40000 | 0x100000 | (t.IsEnum ? 0x2000 : 0))) + " ifaces=" + string.Join(",", ifs.ToArray()) + " custom=" + Attrs(t));
        if (t.IsGenericTypeDefinition)
            foreach (Type g in t.GetGenericArguments())
            {
                var cs = new List<string>();
                foreach (Type c in g.GetGenericParameterConstraints()) cs.Add(c.ToString());
                o.Add("GEN " + id + " " + g.Name + " " + (int)g.GenericParameterAttributes + " " + string.Join(",", cs.ToArray()));
            }
        if (t.IsEnum)
            foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                o.Add("ENUM " + id + "." + f.Name + "=" + Convert.ToInt64(f.GetRawConstantValue()));
        BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (FieldInfo f in t.GetFields(bf))
        {
            if (!(f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly) || t.IsEnum) continue;
            string v = "";
            if (f.IsLiteral) { try { v = "=" + f.GetRawConstantValue(); } catch (Exception) { v = "=?"; } }
            o.Add("FIELD " + id + "::" + f.Name + " " + f.FieldType + " " + (int)f.Attributes + v);
        }
        foreach (MemberInfo mi in t.GetMembers(bf))
        {
            MethodBase mb = mi as MethodBase;
            if (mb == null || !(mb.IsPublic || mb.IsFamily || mb.IsFamilyOrAssembly)) continue;
            var ps = new List<string>();
            foreach (ParameterInfo p in mb.GetParameters()) ps.Add(p.Name + ":" + (int)p.Attributes + (p.IsOptional && p.RawDefaultValue != null ? "=" + p.RawDefaultValue : ""));
            o.Add("METH " + id + "::" + mb + " " + ((int)mb.Attributes & ~0x4000) + " params=" + string.Join(",", ps.ToArray()) + " custom=" + Attrs(mb));
        }
    }

    static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        foreach (string spec in Assemblies)
        {
            string[] p = spec.Split(',');
            var lines = new List<string>();
            var meta = new List<string>();
            try
            {
                Assembly a = Assembly.Load(p[0] + Token + p[1]);
                Type[] types;
                try { types = a.GetTypes(); } catch (ReflectionTypeLoadException e) { types = Array.FindAll(e.Types, t => t != null); }
                foreach (Type t in types)
                {
                    if (!t.IsVisible) continue;
                    lines.Add("T " + t.FullName + " : " + (t.BaseType == null ? "-" : t.BaseType.FullName));
                    Meta(meta, t);
                    BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    foreach (MemberInfo m in t.GetMembers(f))
                    {
                        MethodBase mb = m as MethodBase;
                        if (mb != null && !(mb.IsPublic || mb.IsFamily || mb.IsFamilyOrAssembly)) continue;
                        FieldInfo fi = m as FieldInfo;
                        if (fi != null && !(fi.IsPublic || fi.IsFamily || fi.IsFamilyOrAssembly)) continue;
                        if (m is Type) continue;
                        lines.Add("M " + t.FullName + "::" + m.MemberType + " " + m.ToString());
                    }
                }
            }
            catch (Exception e) { lines.Add("LOADFAIL " + e.GetType().Name); }
            lines.Sort(StringComparer.Ordinal);
            meta.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(dir, "meta-" + p[0] + ".txt"), meta.ToArray(), Encoding.ASCII);
            File.WriteAllLines(Path.Combine(dir, "api-" + p[0] + ".txt"), lines.ToArray(), Encoding.ASCII);
        }
    }
}
