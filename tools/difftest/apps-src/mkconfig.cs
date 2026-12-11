using System; using System.IO; using System.Reflection; using System.Text;
// usage: mkconfig.exe <dir> <exe-name>: writes <exe>.config with binding redirects to the versions of the strong-named assemblies in <dir>.
class P { static void Main(string[] a) {
    var sb = new StringBuilder("<?xml version=\"1.0\"?>\n<configuration><runtime><assemblyBinding xmlns=\"urn:schemas-microsoft-com:asm.v1\">\n");
    foreach (var f in Directory.GetFiles(a[0], "*.dll")) {
        try {
            var n = AssemblyName.GetAssemblyName(f); var t = n.GetPublicKeyToken();
            if (t == null || t.Length == 0) continue;
            sb.AppendFormat("<dependentAssembly><assemblyIdentity name=\"{0}\" publicKeyToken=\"{1}\" culture=\"neutral\"/><bindingRedirect oldVersion=\"0.0.0.0-{2}\" newVersion=\"{2}\"/></dependentAssembly>\n", n.Name, BitConverter.ToString(t).Replace("-", "").ToLower(), n.Version);
        } catch { }
    }
    sb.Append("</assemblyBinding></runtime><startup><supportedRuntime version=\"v4.0\"/></startup></configuration>\n");
    File.WriteAllText(Path.Combine(a[0], a[1] + ".config"), sb.ToString());
} }
