using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

// Every public enum of the framework assemblies: defined names/values (in Enum.GetNames order) and the string Enum.ToString/GetName
// picks for each value, which differs for aliased values (HatchStyle.Cross/LargeGrid/Max) unless the sort order matches the CLR's.
static class Enums
{
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=";
    static readonly string[] Assemblies =
    {
        "mscorlib,b77a5c561934e089", "System,b77a5c561934e089", "System.Core,b77a5c561934e089", "System.Xml,b77a5c561934e089",
        "System.Data,b77a5c561934e089", "System.Drawing,b03f5f7f11d50a3a", "System.Windows.Forms,b77a5c561934e089",
        "System.Configuration,b03f5f7f11d50a3a", "System.Runtime.Serialization,b77a5c561934e089", "System.ServiceModel,b77a5c561934e089",
        "WindowsBase,31bf3856ad364e35", "PresentationCore,31bf3856ad364e35", "PresentationFramework,31bf3856ad364e35", "System.Net.Http,b03f5f7f11d50a3a",
    };

    static string ToU(object v) { try { return Convert.ToUInt64(v).ToString(); } catch (OverflowException) { return Convert.ToInt64(v).ToString(); } }

    static void Main()
    {
        var sb = new StringBuilder();
        foreach (string spec in Assemblies)
        {
            string[] p = spec.Split(',');
            Type[] types;
            try { Assembly a = Assembly.Load(p[0] + Token + p[1]); try { types = a.GetTypes(); } catch (ReflectionTypeLoadException e) { types = Array.FindAll(e.Types, t => t != null); } }
            catch (Exception) { continue; }
            var list = new List<Type>(types);
            list.Sort((x, y) => string.CompareOrdinal(x.FullName, y.FullName));
            foreach (Type t in list)
            {
                if (!t.IsEnum || !t.IsVisible) continue;
                var line = new StringBuilder();
                try
                {
                    Type under = Enum.GetUnderlyingType(t);
                    line.Append(under.Name).Append('|');
                    string[] names = Enum.GetNames(t);
                    Array values = Enum.GetValues(t);
                    for (int i = 0; i < names.Length; i++)
                    {
                        object v = values.GetValue(i);
                        line.Append(names[i]).Append('=').Append(ToU(v)).Append(':').Append(v.ToString()).Append(':').Append(Enum.GetName(t, v)).Append(';');
                    }
                    line.Append('|').Append(Enum.Format(t, Enum.ToObject(t, 0), "G")).Append('|').Append(Enum.IsDefined(t, 0));
                }
                catch (Exception e) { line.Append("THROW ").Append(e.GetType().Name); }
                sb.Append(t.FullName).Append('\t').Append(line.ToString().Replace("\r", "\\r").Replace("\n", "\\n")).Append('\n');
            }
        }
        Console.Out.Write(sb.ToString());
    }
}
