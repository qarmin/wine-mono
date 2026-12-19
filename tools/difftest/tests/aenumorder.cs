using System;
using System.Linq;
using System.Reflection;
using System.Text;
// Probe (not compared): declaration order (GetFields) vs Enum.GetNames order of every public enum, used to work out the CLR's sort for aliased values.
static class P {
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=";
    static void Main() {
        foreach (string spec in new[] { "mscorlib,b77a5c561934e089", "System,b77a5c561934e089", "System.Core,b77a5c561934e089", "System.Xml,b77a5c561934e089", "System.Data,b77a5c561934e089", "System.Drawing,b03f5f7f11d50a3a", "System.Windows.Forms,b77a5c561934e089" }) {
            var p = spec.Split(',');
            Assembly a;
            try { a = Assembly.Load(p[0] + Token + p[1]); } catch { continue; }
            foreach (var t in a.GetTypes().Where(x => x.IsEnum && (x.IsPublic || x.IsNestedPublic)).OrderBy(x => x.FullName, StringComparer.Ordinal)) {
                try {
                    var f = t.GetFields(BindingFlags.Public | BindingFlags.Static);
                    var names = Enum.GetNames(t);
                    if (names.Distinct().Count() == names.Length && f.Select(x => Convert.ToDecimal(x.GetRawConstantValue())).Distinct().Count() == f.Length) continue;
                    Console.WriteLine(t.FullName + "\t" + string.Join(",", f.Select(x => x.Name + "=" + Convert.ToUInt64(unchecked((ulong)Convert.ToInt64(x.GetRawConstantValue())))))
                        + "\t" + string.Join(",", names));
                } catch (Exception e) { Console.WriteLine(t.FullName + "\tEXC " + e.GetType().Name); }
            }
        }
    }
}
