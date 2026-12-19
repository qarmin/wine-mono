using System;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Collections;

// Dumps every string resource of the framework assemblies (a source for diffing Mono's compiled-in SR constants; only the ref side is meaningful).
static class ResDump
{
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 && c != '\\' ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static void Main()
    {
        var w = new StreamWriter("resdump.txt", false, new UTF8Encoding(false));
        string[] names = { "Microsoft.CSharp", "mscorlib", "System", "System.Core", "System.Xml", "System.Data", "System.Runtime.Serialization", "System.Web", "System.Configuration", "System.Drawing", "System.Windows.Forms", "System.Xml.Linq", "System.Numerics", "System.Net.Http", "System.IO.Compression", "System.ServiceModel", "System.Transactions", "System.Data.SqlXml", "System.Security", "System.Management", "System.Runtime.Remoting", "System.Data.Linq", "System.ComponentModel.DataAnnotations", "System.Web.Services", "System.Web.Extensions", "System.EnterpriseServices" };
        foreach (var n in names)
        {
            Assembly a;
            try { a = Assembly.Load(n + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"); } catch { try { a = Assembly.Load(n + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"); } catch { try { a = Assembly.Load(n + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35"); } catch { try { a = Assembly.Load(n); } catch (Exception e) { w.WriteLine("#fail " + n + " " + e.Message); continue; } } } }
            foreach (var r in a.GetManifestResourceNames())
            {
                if (!r.EndsWith(".resources")) continue;
                try
                {
                    using (var rr = new ResourceReader(a.GetManifestResourceStream(r)))
                        foreach (DictionaryEntry de in rr)
                        {
                            var s = de.Value as string;
                            if (s != null) w.WriteLine(n + "|" + r + "|" + de.Key + "\t" + Esc(s));
                        }
                }
                catch (Exception e) { w.WriteLine("#fail " + n + " " + r + " " + e.Message); }
            }
        }
        w.Close();
    }
}
