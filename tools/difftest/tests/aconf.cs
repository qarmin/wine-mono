using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

// System.Configuration: ConfigurationManager (default and mapped exe configuration), custom sections/elements/collections/validators, saved XML text, section handlers, application/user settings.
public enum Mode { Fast, Slow, Auto }

public class ServerElement : ConfigurationElement {
    [ConfigurationProperty("name", IsRequired = true, IsKey = true)] public string Name { get { return (string)this["name"]; } set { this["name"] = value; } }
    [ConfigurationProperty("port", DefaultValue = 80)] [IntegerValidator(MinValue = 1, MaxValue = 65535)] public int Port { get { return (int)this["port"]; } set { this["port"] = value; } }
    [ConfigurationProperty("mode", DefaultValue = Mode.Auto)] public Mode Mode { get { return (Mode)this["mode"]; } set { this["mode"] = value; } }
    [ConfigurationProperty("timeout", DefaultValue = "00:00:30")] public TimeSpan Timeout { get { return (TimeSpan)this["timeout"]; } set { this["timeout"] = value; } }
}

public class ServerCollection : ConfigurationElementCollection {
    protected override ConfigurationElement CreateNewElement() { return new ServerElement(); }
    protected override object GetElementKey(ConfigurationElement element) { return ((ServerElement)element).Name; }
    public override ConfigurationElementCollectionType CollectionType { get { return ConfigurationElementCollectionType.BasicMap; } }
    protected override string ElementName { get { return "server"; } }
    public ServerElement this[int i] { get { return (ServerElement)BaseGet(i); } }
    public void Add(ServerElement e) { BaseAdd(e); }
    public void Remove(string name) { BaseRemove(name); }
    public void Clear() { BaseClear(); }
}

public class AddRemoveCollection : ConfigurationElementCollection {
    protected override ConfigurationElement CreateNewElement() { return new ServerElement(); }
    protected override object GetElementKey(ConfigurationElement element) { return ((ServerElement)element).Name; }
    public void Add(ServerElement e) { BaseAdd(e); }
}

public class AppSection : ConfigurationSection {
    [ConfigurationProperty("title", DefaultValue = "none")] [StringValidator(MinLength = 1, MaxLength = 20)] public string Title { get { return (string)this["title"]; } set { this["title"] = value; } }
    [ConfigurationProperty("enabled", DefaultValue = true)] public bool Enabled { get { return (bool)this["enabled"]; } set { this["enabled"] = value; } }
    [ConfigurationProperty("ratio", DefaultValue = 1.5)] public double Ratio { get { return (double)this["ratio"]; } set { this["ratio"] = value; } }
    [ConfigurationProperty("servers")] public ServerCollection Servers { get { return (ServerCollection)this["servers"]; } }
    [ConfigurationProperty("primary")] public ServerElement Primary { get { return (ServerElement)this["primary"]; } }
    [ConfigurationProperty("items", IsDefaultCollection = false)] [ConfigurationCollection(typeof(AddRemoveCollection))] public AddRemoveCollection Items { get { return (AddRemoveCollection)this["items"]; } }
    [ConfigurationProperty("required", IsRequired = true)] public string Required { get { return (string)this["required"]; } set { this["required"] = value; } }
}

public class StrictSection : ConfigurationSection {
    [ConfigurationProperty("a", DefaultValue = "x")] public string A { get { return (string)this["a"]; } set { this["a"] = value; } }
    protected override bool OnDeserializeUnrecognizedAttribute(string name, string value) { Seen = (Seen ?? "") + "attr:" + name + "=" + value + ";"; return true; }
    protected override bool OnDeserializeUnrecognizedElement(string elementName, System.Xml.XmlReader reader) { Seen = (Seen ?? "") + "elem:" + elementName + ";"; reader.Skip(); return true; }
    public string Seen;
}

class AppSettingsX : ApplicationSettingsBase {
    [UserScopedSetting] [DefaultSettingValue("hello")] public string Greeting { get { return (string)this["Greeting"]; } set { this["Greeting"] = value; } }
    [UserScopedSetting] [DefaultSettingValue("5")] public int Count { get { return (int)this["Count"]; } set { this["Count"] = value; } }
    [ApplicationScopedSetting] [DefaultSettingValue("srv")] public string Server { get { return (string)this["Server"]; } }
    [UserScopedSetting] [DefaultSettingValue("0, 0")] public System.Drawing.Size Size { get { return (System.Drawing.Size)this["Size"]; } set { this["Size"] = value; } }
    [UserScopedSetting] [SettingsSerializeAs(SettingsSerializeAs.Binary)] [DefaultSettingValue("")] public List<string> Names { get { return (List<string>)this["Names"]; } set { this["Names"] = value; } }
    [UserScopedSetting] [SettingsSerializeAs(SettingsSerializeAs.Xml)] public string[] Arr { get { return (string[])this["Arr"]; } set { this["Arr"] = value; } }
    [UserScopedSetting] [DefaultSettingValue("2024-01-02")] public DateTime When { get { return (DateTime)this["When"]; } set { this["When"] = value; } }
}

public class Runner : MarshalByRefObject {
    public string Eval(string what) {
        try {
            switch (what) {
                case "appsettings": return string.Join(",", ConfigurationManager.AppSettings.AllKeys.Select(k => k + "=" + ConfigurationManager.AppSettings[k]).ToArray()) + "|" + ConfigurationManager.AppSettings.Count + "|" + ConfigurationManager.AppSettings["missing"];
                case "connstrings": return string.Join(",", ConfigurationManager.ConnectionStrings.Cast<ConnectionStringSettings>().Select(c => c.Name + "=" + c.ConnectionString + "/" + c.ProviderName).ToArray());
                case "section.app": { var s = (AppSection)ConfigurationManager.GetSection("app"); return Dump(s); }
                case "section.nv": { var nv = (NameValueCollection)ConfigurationManager.GetSection("nv"); return string.Join(",", nv.AllKeys.Select(k => k + "=" + nv[k]).ToArray()); }
                case "section.dict": { var d = (IDictionary)ConfigurationManager.GetSection("dict"); return string.Join(",", d.Keys.Cast<string>().OrderBy(x => x, StringComparer.Ordinal).Select(k => k + "=" + d[k]).ToArray()); }
                case "section.single": { var d = (IDictionary)ConfigurationManager.GetSection("single"); return string.Join(",", d.Keys.Cast<string>().OrderBy(x => x, StringComparer.Ordinal).Select(k => k + "=" + d[k]).ToArray()); }
                case "section.missing": return Convert.ToString(ConfigurationManager.GetSection("nosuch"));
                case "section.group": { var s = ConfigurationManager.GetSection("grp/inner"); return s == null ? "null" : s.GetType().Name; }
                case "section.strict": { var s = (StrictSection)ConfigurationManager.GetSection("strict"); return s.A + "|" + s.Seen; }
                case "section.bad": return Convert.ToString(ConfigurationManager.GetSection("badsec"));
                case "section.bad2": return Convert.ToString(ConfigurationManager.GetSection("badtype"));
                case "configfile": return Path.GetFileName(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile);
                case "refresh": { var before = ConfigurationManager.AppSettings["a"]; File.WriteAllText(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile, File.ReadAllText(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile).Replace("value=\"1\"", "value=\"2\"")); var same = ConfigurationManager.AppSettings["a"]; ConfigurationManager.RefreshSection("appSettings"); return before + "|" + same + "|" + ConfigurationManager.AppSettings["a"]; }
                case "legacy": return Convert.ToString(System.Configuration.ConfigurationSettings.AppSettings["a"]) + "|" + Convert.ToString(System.Configuration.ConfigurationSettings.GetConfig("appSettings"));
                case "settings.read": { var s = new AppSettingsX(); return s.Greeting + "|" + s.Count + "|" + s.Server + "|" + s.When.ToString("o", CultureInfo.InvariantCulture) + "|" + Convert.ToString(s.Size) + "|" + (s.Names == null ? "null" : s.Names.Count.ToString()) + "|" + (s.Arr == null ? "null" : s.Arr.Length.ToString()); }
                case "settings.save": {
                    var s = new AppSettingsX(); s.Greeting = "changed"; s.Count = 7; s.Size = new System.Drawing.Size(3, 4); s.Names = new List<string> { "a", "b" }; s.Arr = new[] { "x", "y" }; s.When = new DateTime(2020, 5, 6, 7, 8, 9);
                    s.Save();
                    var path = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming).FilePath;
                    var text = File.Exists(path) ? File.ReadAllText(path) : "nofile";
                    var s2 = new AppSettingsX(); s2.Reload();
                    return Norm(text) + "|" + s2.Greeting + "|" + s2.Count + "|" + s2.Size + "|" + s2.Names.Count + "|" + string.Join(",", s2.Arr) + "|" + s2.When.ToString("o", CultureInfo.InvariantCulture) + "|" + Path.GetFileName(path);
                }
                case "settings.reset": { var s = new AppSettingsX(); s.Greeting = "x"; s.Save(); s.Reset(); var a = s.Greeting; s.Greeting = "y"; s.Reload(); return a + "|" + s.Greeting; }
                case "settings.props": { var s = new AppSettingsX(); return string.Join(",", s.Properties.Cast<SettingsProperty>().OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Name + ":" + p.PropertyType.Name + ":" + p.IsReadOnly + ":" + p.DefaultValue + ":" + p.SerializeAs + ":" + p.Provider.GetType().Name + ":" + p.Attributes.Count).ToArray()) + "|" + s.Context.Count + "|" + s.SettingsKey + "|" + s.Providers.Count + "|" + string.Join(",", s.Providers.Cast<SettingsProvider>().Select(p => p.Name + "/" + p.ApplicationName).ToArray()); }
                case "settings.events": { var s = new AppSettingsX(); var log = new StringBuilder(); s.PropertyChanged += (o, e) => log.Append("pc:" + e.PropertyName + ";"); s.SettingChanging += (o, e) => { log.Append("sc:" + e.SettingName + "=" + e.NewValue + ";"); if ((string)e.NewValue == "cancel") e.Cancel = true; }; s.SettingsSaving += (o, e) => log.Append("saving;"); s.SettingsLoaded += (o, e) => log.Append("loaded;"); s.Greeting = "g1"; s.Greeting = "cancel"; s.Save(); s.Reload(); return log + s.Greeting; }
                case "settings.upgrade": { var s = new AppSettingsX(); s.Upgrade(); return s.Greeting; }
                case "settings.sync": { var s = new AppSettingsX(); s.Greeting = "a"; return Convert.ToString(s["Greeting"]) + "|" + s.PropertyValues["Greeting"].IsDirty + "|" + s.PropertyValues.Count; }
                case "settings.missingkey": { var s = new AppSettingsX(); return Convert.ToString(s["Nope"]); }
                case "settings.setmissing": { var s = new AppSettingsX(); s["Nope"] = 1; return "ok"; }
                case "settings.readonly": { var s = new AppSettingsX(); s["Server"] = "other"; return s.Server; }
                case "settings.type": { var s = new AppSettingsX(); s["Count"] = "abc"; return Convert.ToString(s.Count); }
                case "settings.badint": { var s = new AppSettingsX(); s.Count = 9; s.Save(); var path = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming).FilePath; File.WriteAllText(path, File.ReadAllText(path).Replace("<value>9</value>", "<value>zz</value>")); var s2 = new AppSettingsX(); return Convert.ToString(s2.Count); }
                case "settings.corrupt": { var s = new AppSettingsX(); s.Count = 9; s.Save(); var path = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming).FilePath; File.WriteAllText(path, "<<not xml"); var s2 = new AppSettingsX(); return Convert.ToString(s2.Count); }
            }
            return "unknown";
        } catch (Exception e) { return "THROW " + Chain(e); }
    }
    static string Chain(Exception e) { var sb = new StringBuilder(); for (; e != null; e = e.InnerException) { sb.Append(e.GetType().FullName + ": " + e.Message); if (e is ConfigurationErrorsException) { var c = (ConfigurationErrorsException)e; sb.Append(" [" + Safe(() => Path.GetFileName(c.Filename ?? "")) + ":" + Safe(() => c.Line.ToString()) + "]"); } sb.Append(" || "); } return sb.ToString(); }
    static string Safe(Func<string> f) { try { return f(); } catch (Exception e) { return "!" + e.GetType().Name; } }
    static string Norm(string s) { return s.Replace("\r", "").Replace("\n", "\\n"); }
    static string Dump(AppSection s) {
        return s.Title + "|" + s.Enabled + "|" + s.Ratio + "|" + s.Servers.Count + ":" + string.Join(";", s.Servers.Cast<ServerElement>().Select(e => e.Name + "/" + e.Port + "/" + e.Mode + "/" + e.Timeout).ToArray()) + "|" + s.Primary.Name + "/" + s.Primary.Port + "|" + s.Items.Count + "|" + s.Required + "|" + s.SectionInformation.Name + "|" + s.SectionInformation.Type.Split(',')[0] + "|" + s.SectionInformation.IsDeclared + "|" + s.SectionInformation.AllowDefinition + "|" + s.SectionInformation.RestartOnExternalChanges + "|" + s.ElementInformation.IsPresent + "|" + s.ElementInformation.Properties.Count + "|" + (s.ElementInformation.Source == null ? "null" : "path");
    }
}

class P {
    static string dir;
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + ": " + e.Message; if (e is ConfigurationErrorsException) { var c = (ConfigurationErrorsException)e; r += " [" + Safe(() => Path.GetFileName(c.Filename ?? "")) + ":" + Safe(() => c.Line.ToString()) + "|" + Safe(() => c.BareMessage) + "|" + Safe(() => c.Errors.Count.ToString()) + "]"; } if (e.InnerException != null) r += " || " + e.InnerException.GetType().FullName + ": " + e.InnerException.Message; } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + Mask(r.Replace("\r", "").Replace("\n", "\\n")));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static string Norm(string s) { return s.Replace("\r", "").Replace("\n", "\\n"); }
    static string Safe(Func<string> f) { try { return f(); } catch (Exception e) { return "!" + e.GetType().Name; } }
    static string Mask(string s) { return s.Replace(dir, "<dir>").Replace(dir.Replace('\\', '/'), "<dir>"); }

    const string Header = "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n<configuration>\n";
    const string DeclApp = "<configSections>\n<section name=\"app\" type=\"AppSection, aconf\" />\n</configSections>\n";
    static string Cfg(string body) { return Header + body + "\n</configuration>\n"; }

    static string AppDomainCase(string name, string config, string what, Action<string> prep = null) {
        var d = Path.Combine(dir, name); Directory.CreateDirectory(d);
        var exe = Path.Combine(d, "aconf.exe"); File.Copy(typeof(P).Assembly.Location, exe, true);
        var cfg = exe + ".config"; File.WriteAllText(cfg, config);
        if (prep != null) prep(d);
        var setup = new AppDomainSetup { ApplicationBase = d, ConfigurationFile = cfg, ApplicationName = "aconf" + name };
        var ad = AppDomain.CreateDomain("cfg" + name, null, setup);
        try {
            var r = (Runner)ad.CreateInstanceFromAndUnwrap(exe, "Runner");
            return r.Eval(what);
        } finally { AppDomain.Unload(ad); }
    }

    static int mappedCount;

    static string Mapped(string config, Func<Configuration, string> f) {
        var file = Path.Combine(dir, "m" + (++mappedCount) + ".config");
        File.WriteAllText(file, config);
        var map = new ExeConfigurationFileMap { ExeConfigFilename = file };
        var c = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None);
        return f(c);
    }

    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        dir = Path.Combine(Path.GetTempPath(), "aconf_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(dir);
        string appFull = Cfg(DeclApp + "<appSettings><add key=\"a\" value=\"1\" /><add key=\"b\" value=\"two\" /><add key=\"a\" value=\"dup\" /></appSettings>\n<connectionStrings><clear /><add name=\"c1\" connectionString=\"Data Source=x\" providerName=\"System.Data.SqlClient\" /><add name=\"c2\" connectionString=\"y\" /></connectionStrings>\n" +
            "<app title=\"T\" enabled=\"false\" ratio=\"2.25\" required=\"r\"><servers><server name=\"s1\" port=\"8080\" mode=\"Fast\" timeout=\"00:01:00\" /><server name=\"s2\" /></servers><primary name=\"p\" port=\"9\" /><items><add name=\"i1\" /><add name=\"i2\" port=\"5\" /><remove name=\"i1\" /></items></app>");
        string[] sectionNames = { "section.app", "section.nv", "section.dict", "section.single", "section.missing", "section.group", "section.strict", "section.bad", "section.bad2" };
        string handlers = "<configSections><section name=\"app\" type=\"AppSection, aconf\" /><section name=\"nv\" type=\"System.Configuration.NameValueSectionHandler\" /><section name=\"dict\" type=\"System.Configuration.DictionarySectionHandler\" /><section name=\"single\" type=\"System.Configuration.SingleTagSectionHandler\" />" +
            "<sectionGroup name=\"grp\"><section name=\"inner\" type=\"System.Configuration.NameValueSectionHandler\" /></sectionGroup><section name=\"strict\" type=\"StrictSection, aconf\" /><section name=\"badsec\" type=\"NoSuchType, aconf\" /><section name=\"badtype\" type=\"System.String\" /></configSections>\n";
        string body = "<nv><add key=\"k1\" value=\"v1\" /><add key=\"k1\" value=\"v2\" /><remove key=\"zz\" /><add key=\"k2\" value=\"v3\" /></nv>\n<dict><add key=\"d1\" value=\"x\" /><add key=\"d2\" value=\"y\" /></dict>\n<single a=\"1\" b=\"2\" />\n<grp><inner><add key=\"g\" value=\"h\" /></inner></grp>\n<strict a=\"q\" extra=\"1\"><child /></strict>\n<badsec x=\"1\" />\n<badtype />\n";
        string full = Cfg(handlers + "<appSettings><add key=\"a\" value=\"1\" /></appSettings>\n<connectionStrings><add name=\"c\" connectionString=\"cs\" /></connectionStrings>\n" + body.Replace("<badtype />\n", "<badtype />\n") + "<app title=\"T\" required=\"r\" />");
        int n = 0;
        Func<string, string, string> run = (nm, what) => AppDomainCase(nm + (n++), nm.StartsWith("full") ? full : appFull, what);
        foreach (var w in new[] { "appsettings", "connstrings", "section.app", "configfile", "legacy", "refresh" }) { var ww = w; Case("domain.app." + w, () => AppDomainCase("a" + (n++), appFull, ww)); }
        foreach (var w in sectionNames.Concat(new[] { "appsettings", "connstrings" })) { var ww = w; Case("domain.full." + w, () => AppDomainCase("f" + (n++), full, ww)); }
        Case("domain.empty.appsettings", () => AppDomainCase("e" + (n++), Cfg(""), "appsettings"));
        Case("domain.empty.connstrings", () => AppDomainCase("e" + (n++), Cfg(""), "connstrings"));
        Case("domain.invalidxml", () => AppDomainCase("x" + (n++), "<configuration><appSettings>", "appsettings"));
        Case("domain.noroot", () => AppDomainCase("x" + (n++), "<?xml version=\"1.0\"?><notconfig/>", "appsettings"));
        Case("domain.unknownsection", () => AppDomainCase("x" + (n++), Cfg("<mystery a=\"1\" />"), "appsettings"));
        Case("domain.duplicatesection", () => AppDomainCase("x" + (n++), Cfg("<configSections><section name=\"app\" type=\"AppSection, aconf\" /><section name=\"app\" type=\"AppSection, aconf\" /></configSections>"), "appsettings"));
        Case("domain.appsettings.file", () => AppDomainCase("x" + (n++), Cfg("<appSettings file=\"extra.config\"><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings", d => File.WriteAllText(Path.Combine(d, "extra.config"), "<appSettings><add key=\"a\" value=\"over\" /><add key=\"z\" value=\"9\" /></appSettings>")));
        Case("domain.appsettings.filemissing", () => AppDomainCase("x" + (n++), Cfg("<appSettings file=\"nope.config\"><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.appsettings.clear", () => AppDomainCase("x" + (n++), Cfg("<appSettings><add key=\"a\" value=\"1\" /><clear /><add key=\"b\" value=\"2\" /></appSettings>"), "appsettings"));
        Case("domain.appsettings.remove", () => AppDomainCase("x" + (n++), Cfg("<appSettings><add key=\"a\" value=\"1\" /><remove key=\"a\" /></appSettings>"), "appsettings"));
        Case("domain.appsettings.badattr", () => AppDomainCase("x" + (n++), Cfg("<appSettings><add key=\"a\" val=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.appsettings.empty.key", () => AppDomainCase("x" + (n++), Cfg("<appSettings><add key=\"\" value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.appsettings.nokey", () => AppDomainCase("x" + (n++), Cfg("<appSettings><add value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.conn.dup", () => AppDomainCase("x" + (n++), Cfg("<connectionStrings><add name=\"c\" connectionString=\"1\" /><add name=\"c\" connectionString=\"2\" /></connectionStrings>"), "connstrings"));
        Case("domain.conn.default", () => AppDomainCase("x" + (n++), Cfg(""), "connstrings"));
        Case("domain.conn.noname", () => AppDomainCase("x" + (n++), Cfg("<connectionStrings><add connectionString=\"1\" /></connectionStrings>"), "connstrings"));
        Case("domain.entities", () => AppDomainCase("x" + (n++), "<!DOCTYPE configuration [<!ENTITY e \"v\">]>" + Cfg("<appSettings><add key=\"a\" value=\"&e;\" /></appSettings>"), "appsettings"));
        Case("domain.comments", () => AppDomainCase("x" + (n++), Cfg("<!-- c --><appSettings><!-- c --><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.bom", () => AppDomainCase("x" + (n++), "﻿" + Cfg("<appSettings><add key=\"a\" value=\"ä\" /></appSettings>"), "appsettings"));
        Case("domain.location", () => AppDomainCase("x" + (n++), Cfg("<location path=\"x\"><appSettings><add key=\"a\" value=\"loc\" /></appSettings></location><appSettings><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.runtime", () => AppDomainCase("x" + (n++), Cfg("<runtime><gcServer enabled=\"false\" /></runtime><appSettings><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings"));
        Case("domain.startup", () => AppDomainCase("x" + (n++), Cfg("<startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\" /></startup><appSettings><add key=\"a\" value=\"1\" /></appSettings>"), "appsettings"));
        foreach (var w in new[] { "settings.read", "settings.save", "settings.reset", "settings.props", "settings.events", "settings.upgrade", "settings.sync", "settings.missingkey", "settings.setmissing", "settings.readonly", "settings.type", "settings.badint", "settings.corrupt" }) {
            var ww = w; Case("domain.settings." + w, () => { var s = AppDomainCase("s" + (n++), Cfg("<appSettings><add key=\"a\" value=\"1\" /></appSettings>"), ww); return System.Text.RegularExpressions.Regex.Replace(s.Replace(Environment.UserName, "<user>"), "_Url_[a-z0-9]+", "_Url_<h>"); });
        }
        Case("domain.settings.override", () => AppDomainCase("s" + (n++), Cfg("<configSections><sectionGroup name=\"applicationSettings\"><section name=\"AppSettingsX\" type=\"System.Configuration.ClientSettingsSection\" /></sectionGroup></configSections><applicationSettings><AppSettingsX><setting name=\"Server\" serializeAs=\"String\"><value>fromcfg</value></setting></AppSettingsX></applicationSettings>"), "settings.read"));
        Case("domain.settings.userdefault", () => AppDomainCase("s" + (n++), Cfg("<configSections><sectionGroup name=\"userSettings\"><section name=\"AppSettingsX\" type=\"System.Configuration.ClientSettingsSection\" allowExeDefinition=\"MachineToLocalUser\" /></sectionGroup></configSections><userSettings><AppSettingsX><setting name=\"Greeting\" serializeAs=\"String\"><value>fromuser</value></setting><setting name=\"Count\" serializeAs=\"String\"><value>42</value></setting></AppSettingsX></userSettings>"), "settings.read"));

        string decl = DeclApp;
        Case("mapped.read", () => Mapped(Cfg(decl + "<app title=\"T\" required=\"r\"><servers><server name=\"s1\" /></servers></app>"), c => { var s = (AppSection)c.GetSection("app"); return s.Title + "|" + s.Servers.Count + "|" + c.FilePath.Replace(dir, "<dir>") + "|" + c.HasFile + "|" + c.Sections.Count + "|" + c.SectionGroups.Count + "|" + string.Join(",", c.Sections.Cast<ConfigurationSection>().Select(x => x.SectionInformation.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray()); }));
        Case("mapped.defaults", () => Mapped(Cfg(decl + "<app required=\"r\" />"), c => { var s = (AppSection)c.GetSection("app"); return s.Title + "|" + s.Enabled + "|" + s.Ratio + "|" + s.Servers.Count + "|" + s.Primary.Port + "|" + s.Primary.Mode + "|" + s.Primary.Timeout + "|" + s.ElementInformation.Properties["title"].ValueOrigin + "|" + s.ElementInformation.Properties["title"].Type.Name + "|" + s.ElementInformation.Properties["title"].DefaultValue; }));
        Case("mapped.required.missing", () => Mapped(Cfg(decl + "<app title=\"T\" />"), c => { var s = (AppSection)c.GetSection("app"); return s.Title; }));
        Case("mapped.badint", () => Mapped(Cfg(decl + "<app required=\"r\"><primary name=\"p\" port=\"abc\" /></app>"), c => ((AppSection)c.GetSection("app")).Primary.Port.ToString()));
        Case("mapped.range", () => Mapped(Cfg(decl + "<app required=\"r\"><primary name=\"p\" port=\"70000\" /></app>"), c => ((AppSection)c.GetSection("app")).Primary.Port.ToString()));
        Case("mapped.stringlen", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"" + new string('x', 30) + "\" />"), c => ((AppSection)c.GetSection("app")).Title));
        Case("mapped.stringempty", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"\" />"), c => ((AppSection)c.GetSection("app")).Title));
        Case("mapped.badenum", () => Mapped(Cfg(decl + "<app required=\"r\"><primary name=\"p\" mode=\"Nope\" /></app>"), c => ((AppSection)c.GetSection("app")).Primary.Mode.ToString()));
        Case("mapped.badbool", () => Mapped(Cfg(decl + "<app required=\"r\" enabled=\"maybe\" />"), c => ((AppSection)c.GetSection("app")).Enabled.ToString()));
        Case("mapped.badtimespan", () => Mapped(Cfg(decl + "<app required=\"r\"><primary name=\"p\" timeout=\"xx\" /></app>"), c => ((AppSection)c.GetSection("app")).Primary.Timeout.ToString()));
        Case("mapped.unrecognized.attr", () => Mapped(Cfg(decl + "<app required=\"r\" bogus=\"1\" />"), c => ((AppSection)c.GetSection("app")).Title));
        Case("mapped.unrecognized.elem", () => Mapped(Cfg(decl + "<app required=\"r\"><bogus /></app>"), c => ((AppSection)c.GetSection("app")).Title));
        Case("mapped.dupkey", () => Mapped(Cfg(decl + "<app required=\"r\"><servers><server name=\"s\" /><server name=\"s\" /></servers></app>"), c => ((AppSection)c.GetSection("app")).Servers.Count.ToString()));
        Case("mapped.badmap.remove", () => Mapped(Cfg(decl + "<app required=\"r\"><servers><remove name=\"s\" /></servers></app>"), c => ((AppSection)c.GetSection("app")).Servers.Count.ToString()));
        Case("mapped.addremove", () => Mapped(Cfg(decl + "<app required=\"r\"><items><add name=\"i1\" /><add name=\"i2\" /><remove name=\"i1\" /><add name=\"i3\" /></items></app>"), c => { var s = (AppSection)c.GetSection("app"); return string.Join(",", s.Items.Cast<ServerElement>().Select(e => e.Name).ToArray()); }));
        Case("mapped.addremove.clear", () => Mapped(Cfg(decl + "<app required=\"r\"><items><add name=\"i1\" /><clear /><add name=\"i3\" /></items></app>"), c => { var s = (AppSection)c.GetSection("app"); return string.Join(",", s.Items.Cast<ServerElement>().Select(e => e.Name).ToArray()); }));
        Case("mapped.save.modify", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var s = (AppSection)c.GetSection("app"); s.Title = "new"; s.Servers.Add(new ServerElement { Name = "n1", Port = 5 }); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.save.minimal", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var s = (AppSection)c.GetSection("app"); s.Title = "new"; c.Save(ConfigurationSaveMode.Minimal); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.save.full", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var s = (AppSection)c.GetSection("app"); s.Title = "new"; c.Save(ConfigurationSaveMode.Full); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.save.modified", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var s = (AppSection)c.GetSection("app"); s.Title = "new"; c.Save(ConfigurationSaveMode.Modified); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.save.nochange", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var before = File.ReadAllText(c.FilePath); c.Save(); return (before == File.ReadAllText(c.FilePath)) + "|" + Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.saveas", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\" />"), c => { var p = Path.Combine(dir, "saveas.config"); c.SaveAs(p); return Norm(File.ReadAllText(p)); }));
        Case("mapped.appsettings.add", () => Mapped(Cfg(""), c => { c.AppSettings.Settings.Add("k", "v"); c.AppSettings.Settings.Add("k2", "v2"); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.appsettings.dupadd", () => Mapped(Cfg(""), c => { c.AppSettings.Settings.Add("k", "v"); c.AppSettings.Settings.Add("k", "v2"); return c.AppSettings.Settings["k"].Value; }));
        Case("mapped.appsettings.remove", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"v\" /><add key=\"j\" value=\"w\" /></appSettings>"), c => { c.AppSettings.Settings.Remove("k"); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.appsettings.removeall", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"v\" /></appSettings>"), c => { c.AppSettings.Settings.Clear(); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.appsettings.xml", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"a&amp;b&lt;&quot;\" /></appSettings>"), c => { c.AppSettings.Settings["k"].Value = "x<y>&\"'"; c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.conn.add", () => Mapped(Cfg(""), c => { c.ConnectionStrings.ConnectionStrings.Add(new ConnectionStringSettings("n", "cs", "prov")); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.conn.modify", () => Mapped(Cfg("<connectionStrings><add name=\"n\" connectionString=\"a\" /></connectionStrings>"), c => { c.ConnectionStrings.ConnectionStrings["n"].ConnectionString = "b"; c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.conn.inherited", () => Mapped(Cfg(""), c => string.Join(",", c.ConnectionStrings.ConnectionStrings.Cast<ConnectionStringSettings>().Select(x => x.Name + "/" + x.ProviderName).ToArray())));
        Case("mapped.sectionadd", () => Mapped(Cfg(""), c => { var s = new AppSection { Title = "added", Required = "q" }; c.Sections.Add("app", s); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.sectionremove", () => Mapped(Cfg(decl + "<app required=\"r\" />"), c => { c.Sections.Remove("app"); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.sectiongroup.add", () => Mapped(Cfg(""), c => { var g = new ConfigurationSectionGroup(); c.SectionGroups.Add("g", g); g.Sections.Add("app", new AppSection { Required = "r" }); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.sectioninfo", () => Mapped(Cfg(decl + "<app required=\"r\" />"), c => { var si = c.GetSection("app").SectionInformation; return si.Name + "|" + si.SectionName + "|" + si.IsLocked + "|" + si.IsProtected + "|" + si.InheritInChildApplications + "|" + si.AllowLocation + "|" + si.AllowOverride + "|" + si.AllowExeDefinition + "|" + si.ForceSave + "|" + si.RequirePermission + "|" + si.ConfigSource + "|" + si.IsDeclared + "|" + si.IsDeclarationRequired; }));
        Case("mapped.getrawxml", () => Mapped(Cfg(decl + "<app required=\"r\" title=\"T\"><servers><server name=\"s1\" /></servers></app>"), c => Norm(c.GetSection("app").SectionInformation.GetRawXml())));
        Case("mapped.setrawxml", () => Mapped(Cfg(decl + "<app required=\"r\" />"), c => { c.GetSection("app").SectionInformation.SetRawXml("<app required=\"z\" title=\"raw\" />"); c.Save(); return Norm(File.ReadAllText(c.FilePath)) + "|" + ((AppSection)c.GetSection("app")).Title; }));
        Case("mapped.configsource", () => Mapped(Cfg("<appSettings configSource=\"ext.config\" />"), c => { File.WriteAllText(Path.Combine(dir, "ext.config"), "<appSettings><add key=\"e\" value=\"1\" /></appSettings>"); var c2 = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = c.FilePath }, ConfigurationUserLevel.None); return string.Join(",", c2.AppSettings.Settings.AllKeys); }));
        Case("mapped.configsource.missing", () => Mapped(Cfg("<appSettings configSource=\"nonexist.config\" />"), c => string.Join(",", c.AppSettings.Settings.AllKeys)));
        Case("mapped.configsource.badpath", () => Mapped(Cfg("<appSettings configSource=\"..\\ext.config\" />"), c => string.Join(",", c.AppSettings.Settings.AllKeys)));
        Case("mapped.protect.dpapi", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"secret\" /></appSettings>"), c => { var s = c.AppSettings; s.SectionInformation.ProtectSection("DataProtectionConfigurationProvider"); c.Save(); var t = File.ReadAllText(c.FilePath); var p = s.SectionInformation.IsProtected; var c2 = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = c.FilePath }, ConfigurationUserLevel.None); return p + "|" + t.Contains("secret") + "|" + t.Contains("EncryptedData") + "|" + t.Contains("DataProtectionConfigurationProvider") + "|" + c2.AppSettings.Settings["k"].Value + "|" + c2.AppSettings.SectionInformation.IsProtected; }));
        Case("mapped.protect.unprotect", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"secret\" /></appSettings>"), c => { var s = c.AppSettings; s.SectionInformation.ProtectSection("DataProtectionConfigurationProvider"); c.Save(); s.SectionInformation.UnprotectSection(); c.Save(); return Norm(File.ReadAllText(c.FilePath)); }));
        Case("mapped.protect.unknownprovider", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"secret\" /></appSettings>"), c => { c.AppSettings.SectionInformation.ProtectSection("NoSuchProvider"); return "ok"; }));
        Case("mapped.protect.providers", () => string.Join(",", System.Configuration.ProtectedConfiguration.Providers.Cast<ProtectedConfigurationProvider>().Select(p => p.Name + ":" + p.GetType().Name).ToArray()) + "|" + System.Configuration.ProtectedConfiguration.DefaultProvider);
        Case("mapped.rsa.protect", () => Mapped(Cfg("<appSettings><add key=\"k\" value=\"secret\" /></appSettings>"), c => { c.AppSettings.SectionInformation.ProtectSection("RsaProtectedConfigurationProvider"); c.Save(); var t = File.ReadAllText(c.FilePath); return t.Contains("secret") + "|" + t.Contains("EncryptedData"); }));
        Case("mapped.rsa.provider.props", () => { var p = System.Configuration.ProtectedConfiguration.Providers["RsaProtectedConfigurationProvider"]; var r = (RsaProtectedConfigurationProvider)p; return r.KeyContainerName + "|" + r.CspProviderName + "|" + r.UseMachineContainer + "|" + r.UseOAEP + "|" + r.RsaPublicKey.Modulus.Length * 8; });
        Case("mapped.machine", () => { var c = ConfigurationManager.OpenMachineConfiguration(); return Path.GetFileName(c.FilePath) + "|" + c.HasFile + "|" + c.SectionGroups.Count + "|" + string.Join(",", c.SectionGroups.Cast<ConfigurationSectionGroup>().Select(g => g.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray()); });
        Case("mapped.machine.sections", () => { var c = ConfigurationManager.OpenMachineConfiguration(); return string.Join(",", c.Sections.Cast<ConfigurationSection>().Select(x => x.SectionInformation.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray()); });
        Case("mapped.machine.groups.types", () => { var c = ConfigurationManager.OpenMachineConfiguration(); return string.Join(",", c.SectionGroups.Cast<ConfigurationSectionGroup>().OrderBy(g => g.Name, StringComparer.Ordinal).Select(g => g.Name + ":" + (g.Type ?? "").Split(',')[0] + ":" + g.Sections.Count + ":" + g.SectionGroups.Count).ToArray()); });
        Case("mapped.machine.group.sections", () => { var c = ConfigurationManager.OpenMachineConfiguration(); return string.Join(";", c.SectionGroups.Cast<ConfigurationSectionGroup>().OrderBy(g => g.Name, StringComparer.Ordinal).Select(g => g.Name + "=" + string.Join(",", g.Sections.Cast<ConfigurationSection>().Select(x => x.SectionInformation.Name + ":" + x.GetType().Name).OrderBy(x => x, StringComparer.Ordinal).ToArray()) + "/" + string.Join(",", g.SectionGroups.Cast<ConfigurationSectionGroup>().Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray())).ToArray()); });
        Case("mapped.machine.web", () => { var c = ConfigurationManager.OpenMachineConfiguration(); var g = c.GetSectionGroup("system.web"); return g == null ? "null" : string.Join(",", g.Sections.Cast<ConfigurationSection>().Select(s => s.SectionInformation.Name.Replace("system.web/", "")).OrderBy(x => x, StringComparer.Ordinal).Take(8).ToArray()); });
        Case("mapped.machine.sectiontypes", () => { var c = ConfigurationManager.OpenMachineConfiguration(); return string.Join(",", c.Sections.Cast<ConfigurationSection>().OrderBy(s => s.SectionInformation.Name, StringComparer.Ordinal).Select(s => s.SectionInformation.Name + ":" + s.GetType().Name).ToArray()); });
        Case("mapped.exe.current", () => { var c = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None); return Path.GetFileName(c.FilePath) + "|" + c.HasFile + "|" + c.AppSettings.Settings.Count; });
        Case("mapped.exe.peruser", () => { var c = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal); return Path.GetFileName(c.FilePath) + "|" + c.HasFile + "|" + c.EvaluationContext.IsMachineLevel; });
        Case("mapped.exe.path", () => { var c = ConfigurationManager.OpenExeConfiguration(Path.Combine(dir, "other.exe")); return c.FilePath.Replace(dir, "<dir>") + "|" + c.HasFile; });
        Case("mapped.exe.path.empty", () => { var c = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming); return Path.GetFileName(c.FilePath) + "|" + c.HasFile; });
        Case("mapped.namespace", () => Mapped(Cfg(decl + "<app required=\"r\" />"), c => c.NamespaceDeclared + "|" + (c.EvaluationContext != null) + "|" + c.EvaluationContext.IsMachineLevel));
        Case("mapped.sectiongroup.get", () => Mapped(Cfg("<configSections><sectionGroup name=\"g\"><section name=\"s\" type=\"System.Configuration.NameValueSectionHandler\" /></sectionGroup></configSections><g><s><add key=\"a\" value=\"b\" /></s></g>"), c => { var g = c.GetSectionGroup("g"); return g.Name + "|" + g.SectionGroupName + "|" + g.Sections.Count + "|" + g.Sections["s"].GetType().Name + "|" + g.IsDeclared + "|" + g.IsDeclared + "|" + c.GetSection("g/s").GetType().Name; }));
        Case("mapped.nvsection.types", () => Mapped(Cfg("<configSections><section name=\"s\" type=\"System.Configuration.NameValueSectionHandler\" /></configSections><s><add key=\"a\" value=\"b\" /></s>"), c => c.GetSection("s").GetType().FullName));
        Case("mapped.appsettingssection", () => Mapped(Cfg("<appSettings><add key=\"a\" value=\"1\" /></appSettings>"), c => c.AppSettings.GetType().Name + "|" + c.AppSettings.File + "|" + c.AppSettings.Settings.Count + "|" + c.AppSettings.Settings["a"].Key + "|" + c.AppSettings.Settings.AllKeys.Length + "|" + c.AppSettings.SectionInformation.Name));
        Case("mapped.keyvalue.elem", () => Mapped(Cfg("<appSettings><add key=\"a\" value=\"1\" /></appSettings>"), c => { var e = c.AppSettings.Settings["a"]; return e.ElementInformation.LineNumber + "|" + (e.ElementInformation.Source == null ? "null" : "path") + "|" + e.ElementInformation.IsPresent + "|" + e.ElementInformation.IsLocked + "|" + e.ElementInformation.Properties.Count + "|" + e.ElementInformation.Type.Name + "|" + e.ElementInformation.Validator.GetType().Name; }));
        Case("mapped.errors.info", () => Mapped(Cfg(decl + "<app required=\"r\" ratio=\"zzz\" />"), c => { try { return ((AppSection)c.GetSection("app")).Ratio.ToString(); } catch (ConfigurationErrorsException e) { return Safe(() => e.Filename.Replace(dir, "<dir>")) + "|" + Safe(() => e.Line.ToString()) + "|" + Safe(() => e.BareMessage) + "|" + Safe(() => e.Errors.Count.ToString()) + "|" + e.Message; } }));
        Case("mapped.errors.unrecognized.info", () => Mapped(Cfg(decl + "<app required=\"r\" qq=\"1\" />"), c => { try { return ((AppSection)c.GetSection("app")).Title; } catch (ConfigurationErrorsException e) { return Safe(() => e.Filename.Replace(dir, "<dir>")) + "|" + Safe(() => e.Line.ToString()) + "|" + Safe(() => e.BareMessage) + "|" + Safe(() => e.Errors.Count.ToString()); } }));
        Case("static.getfilename", () => ConfigurationErrorsException.GetFilename(System.Xml.XmlReader.Create(new StringReader("<a/>"))));
        Case("static.getlinenumber", () => ConfigurationErrorsException.GetLineNumber(System.Xml.XmlReader.Create(new StringReader("<a/>"))));
        Case("exception.ctor.default", () => new ConfigurationErrorsException().Message + "|" + new ConfigurationErrorsException().Line + "|" + new ConfigurationErrorsException().Filename);
        Case("exception.ctor.msg", () => new ConfigurationErrorsException("m", "f.config", 5).Message + "|" + new ConfigurationErrorsException("m", "f.config", 5).Line + "|" + new ConfigurationErrorsException("m", "f.config", 5).Filename + "|" + new ConfigurationErrorsException("m", "f.config", 5).BareMessage);
        Case("exception.ctor.inner", () => new ConfigurationErrorsException("m", new Exception("i")).Message + "|" + new ConfigurationErrorsException("m", new Exception("i")).InnerException.Message);
        Case("exception.ctor.noargs.errors", () => new ConfigurationErrorsException().Errors.Count);
        Case("exception.configexc", () => new ConfigurationException("m", "f", 3).Message + "|" + new ConfigurationException("m", "f", 3).Filename + "|" + new ConfigurationException("m", "f", 3).Line + "|" + new ConfigurationException("m").Filename);
        Case("validators.int", () => { var v = new IntegerValidator(1, 10); v.Validate(5); v.Validate(11); });
        Case("validators.int.exclusive", () => { var v = new IntegerValidator(1, 10, true); v.Validate(5); });
        Case("validators.int.canvalidate", () => new IntegerValidator(1, 10).CanValidate(typeof(int)) + "|" + new IntegerValidator(1, 10).CanValidate(typeof(string)));
        Case("validators.int.badrange", () => new IntegerValidator(10, 1));
        Case("validators.long", () => { var v = new LongValidator(1, 10); v.Validate(5L); v.Validate(0L); });
        Case("validators.string", () => { var v = new StringValidator(2, 5, "!"); v.Validate("ab"); v.Validate("a!b"); });
        Case("validators.string.short", () => new StringValidator(2, 5).Validate("a"));
        Case("validators.string.long", () => new StringValidator(2, 5).Validate("abcdef"));
        Case("validators.string.null", () => new StringValidator(2, 5).Validate(null));
        Case("validators.string.badtype", () => new StringValidator(2, 5).Validate(5));
        Case("validators.timespan", () => { var v = new TimeSpanValidator(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10)); v.Validate(TimeSpan.FromSeconds(5)); v.Validate(TimeSpan.FromSeconds(11)); });
        Case("validators.regex", () => { var v = new RegexStringValidator("^a+$"); v.Validate("aaa"); v.Validate("b"); });
        Case("validators.regex.null", () => new RegexStringValidator("^a+$").Validate(null));
        Case("validators.callback", () => { var v = new CallbackValidator(typeof(string), o => { if ((string)o == "no") throw new ArgumentException("custom"); }); v.Validate("yes"); v.Validate("no"); });
        Case("validators.default", () => new DefaultValidator().CanValidate(typeof(int)) + "|" + new DefaultValidator().CanValidate(typeof(object)));
        Case("validators.positive", () => { var v = new PositiveTimeSpanValidator(); v.Validate(TimeSpan.FromSeconds(1)); v.Validate(TimeSpan.Zero); });
        Case("validators.subclass", () => { var v = new SubclassTypeValidator(typeof(Exception)); v.Validate(typeof(ArgumentException)); v.Validate(typeof(string)); });
        Case("validators.nullable", () => { var v = new ConfigurationValidatorBase[] { new IntegerValidator(1, 5) }; return v[0].CanValidate(typeof(int?)); });
        Case("converters.timespan.min", () => { var c = new TimeSpanMinutesConverter(); return c.ConvertFromString("5") + "|" + c.ConvertToString(TimeSpan.FromMinutes(5)); });
        Case("converters.timespan.minorinf", () => { var c = new TimeSpanMinutesOrInfiniteConverter(); return c.ConvertFromString("Infinite") + "|" + c.ConvertToString(TimeSpan.MaxValue) + "|" + c.ConvertFromString("2"); });
        Case("converters.timespan.sec", () => { var c = new TimeSpanSecondsConverter(); return c.ConvertFromString("90") + "|" + c.ConvertToString(TimeSpan.FromSeconds(90)); });
        Case("converters.timespan.secorinf", () => { var c = new TimeSpanSecondsOrInfiniteConverter(); return c.ConvertFromString("infinite") + "|" + c.ConvertToString(TimeSpan.MaxValue); });
        Case("converters.infiniteint", () => { var c = new InfiniteIntConverter(); return c.ConvertFromString("Infinite") + "|" + c.ConvertToString(int.MaxValue) + "|" + c.ConvertFromString("5"); });
        Case("converters.infinitetimespan", () => { var c = new InfiniteTimeSpanConverter(); return c.ConvertFromString("Infinite") + "|" + c.ConvertToString(TimeSpan.MaxValue) + "|" + c.ConvertFromString("00:00:05"); });
        Case("converters.commadelimited", () => { var c = new CommaDelimitedStringCollectionConverter(); var col = (CommaDelimitedStringCollection)c.ConvertFromString("a, b,c"); return col.Count + "|" + string.Join("/", col.Cast<string>().ToArray()) + "|" + c.ConvertToString(col); });
        Case("converters.whitespace", () => { var c = new WhiteSpaceTrimStringConverter(); return "[" + c.ConvertFromString("  a b ") + "]" + "[" + c.ConvertToString(" x ") + "]"; });
        Case("converters.generic", () => { var c = new GenericEnumConverter(typeof(Mode)); return c.ConvertFromString("Fast") + "|" + c.ConvertToString(Mode.Slow); });
        Case("converters.generic.bad", () => new GenericEnumConverter(typeof(Mode)).ConvertFromString("Nope"));
        Case("converters.generic.int", () => new GenericEnumConverter(typeof(Mode)).ConvertFromString("1"));
        Case("converters.type", () => { var c = new TypeNameConverter(); return c.ConvertFromString("System.String").ToString() + "|" + c.ConvertToString(typeof(int)); });
        Case("converters.type.bad", () => new TypeNameConverter().ConvertFromString("No.Such.Type"));
        Case("commadelimited.ops", () => { var c = new CommaDelimitedStringCollection(); c.Add("a"); c.AddRange(new[] { "b", "c" }); c.Insert(0, "z"); c.Remove("b"); return c.ToString() + "|" + c.Count + "|" + c.IsModified + "|" + c.IsReadOnly + "|" + c.IndexOf("c") + "|" + c.Contains("z"); });
        Case("commadelimited.add.comma", () => { var c = new CommaDelimitedStringCollection(); c.Add("a,b"); return c.ToString() + "|" + c.Count; });
        Case("commadelimited.setreadonly", () => { var c = new CommaDelimitedStringCollection(); c.Add("a"); c.SetReadOnly(); c.Add("b"); });
        Case("commadelimited.clone", () => { var c = new CommaDelimitedStringCollection(); c.Add("a"); var d = c.Clone(); return d.ToString() + "|" + d.IsModified + "|" + d.GetType().Name; });
        Case("commadelimited.sethasmodified", () => { var c = new CommaDelimitedStringCollection(); c.Add("a"); c.SetReadOnly(); return c.IsModified + "|" + c.IsReadOnly; });
        Case("keyvalue.collection", () => { var c = new KeyValueConfigurationCollection(); c.Add("a", "1"); c.Add(new KeyValueConfigurationElement("b", "2")); c.Add("a", "3"); return c.Count + "|" + c["a"].Value + "|" + string.Join(",", c.AllKeys) + "|" + c.IsReadOnly() + "|" + c.CollectionType; });
        Case("keyvalue.element", () => { var e = new KeyValueConfigurationElement("k", "v"); return e.Key + "|" + e.Value + "|" + e.ElementInformation.IsPresent; });
        Case("keyvalue.collection.remove.missing", () => { var c = new KeyValueConfigurationCollection(); c.Remove("nope"); return c.Count; });
        Case("keyvalue.collection.clear", () => { var c = new KeyValueConfigurationCollection(); c.Add("a", "1"); c.Clear(); return c.Count; });
        Case("keyvalue.collection.null", () => { var c = new KeyValueConfigurationCollection(); c.Add((KeyValueConfigurationElement)null); });
        Case("conn.settings", () => { var s = new ConnectionStringSettings("n", "cs", "p"); return s.Name + "|" + s.ConnectionString + "|" + s.ProviderName + "|" + s.ToString() + "|" + s.ElementInformation.IsPresent; });
        Case("conn.settings.defaults", () => { var s = new ConnectionStringSettings(); return "[" + s.Name + "][" + s.ConnectionString + "][" + s.ProviderName + "]"; });
        Case("conn.collection", () => { var c = new ConnectionStringSettingsCollection(); c.Add(new ConnectionStringSettings("a", "1")); c.Add(new ConnectionStringSettings("a", "2")); return c.Count; });
        Case("conn.collection.indexof", () => { var c = new ConnectionStringSettingsCollection(); c.Add(new ConnectionStringSettings("a", "1")); c.Add(new ConnectionStringSettings("b", "2")); return c.IndexOf(c["b"]) + "|" + c[1].Name + "|" + (c["nope"] == null); });
        Case("conn.collection.remove", () => { var c = new ConnectionStringSettingsCollection(); c.Add(new ConnectionStringSettings("a", "1")); c.Remove("a"); c.Remove("zz"); return c.Count; });
        Case("conn.collection.at", () => { var c = new ConnectionStringSettingsCollection(); return c[0].Name; });
        Case("conn.manager.static", () => ConfigurationManager.ConnectionStrings.Count + "|" + string.Join(",", ConfigurationManager.ConnectionStrings.Cast<ConnectionStringSettings>().Select(c => c.Name + ":" + c.ProviderName).ToArray()));
        Case("manager.appsettings.static", () => ConfigurationManager.AppSettings.Count + "|" + ConfigurationManager.AppSettings.GetType().Name);
        Case("manager.appsettings.readonly", () => { ConfigurationManager.AppSettings["x"] = "1"; return "ok"; });
        Case("manager.getsection.appsettings", () => ConfigurationManager.GetSection("appSettings").GetType().Name);
        Case("manager.getsection.connstrings", () => ConfigurationManager.GetSection("connectionStrings").GetType().Name);
        Case("manager.getsection.null", () => ConfigurationManager.GetSection(null));
        Case("manager.getsection.empty", () => ConfigurationManager.GetSection(""));
        Case("manager.getsection.runtime", () => Convert.ToString(ConfigurationManager.GetSection("runtime")));
        Case("manager.getsection.system.net", () => ConfigurationManager.GetSection("system.net/settings").GetType().Name);
        Case("manager.getsection.system.web", () => Convert.ToString(ConfigurationManager.GetSection("system.web/httpRuntime")));
        Case("manager.getsection.mailsettings", () => ConfigurationManager.GetSection("system.net/mailSettings/smtp").GetType().Name);
        Case("manager.getsection.diagnostics", () => ConfigurationManager.GetSection("system.diagnostics").GetType().Name);
        Case("manager.getsection.startup", () => ConfigurationManager.GetSection("startup").GetType().Name);
        Case("manager.getsection.userSettings", () => Convert.ToString(ConfigurationManager.GetSection("userSettings")));
        Case("manager.getsection.appSettingsCase", () => ConfigurationManager.GetSection("APPSETTINGS") == null);
        Case("manager.getsection.system.serviceModel", () => ConfigurationManager.GetSection("system.serviceModel/bindings").GetType().Name);
        Case("manager.getsection.system.runtime.serialization", () => ConfigurationManager.GetSection("system.runtime.serialization/dataContractSerializer").GetType().Name);
        Case("manager.getsection.system.xml.serialization", () => Convert.ToString(ConfigurationManager.GetSection("system.xml.serialization/xmlSerializer")));
        Case("manager.getsection.windows.forms", () => ConfigurationManager.GetSection("system.windows.forms").GetType().Name);
        Case("manager.getsection.system.codedom", () => ConfigurationManager.GetSection("system.codedom").GetType().Name);
        Case("manager.getsection.system.data", () => ConfigurationManager.GetSection("system.data").GetType().Name);
        Case("manager.getsection.system.transactions", () => ConfigurationManager.GetSection("system.transactions/machineSettings").GetType().Name);
        Case("manager.getsection.system.data.dataset", () => ConfigurationManager.GetSection("system.data.dataset") == null);
        Case("manager.getsection.system.diagnostics.sources", () => ConfigurationManager.GetSection("system.diagnostics/sources").GetType().Name);
        Case("manager.getsection.system.net.defaultProxy", () => ConfigurationManager.GetSection("system.net/defaultProxy").GetType().Name);
        Case("manager.getsection.system.net.connectionManagement", () => ConfigurationManager.GetSection("system.net/connectionManagement").GetType().Name);
        Case("manager.getsection.system.net.authenticationModules", () => ConfigurationManager.GetSection("system.net/authenticationModules").GetType().Name);
        Case("manager.getsection.system.net.webRequestModules", () => ConfigurationManager.GetSection("system.net/webRequestModules").GetType().Name);
        Case("manager.getsection.system.net.requestCaching", () => ConfigurationManager.GetSection("system.net/requestCaching").GetType().Name);
        Case("manager.getsection.system.net.sockets", () => ConfigurationManager.GetSection("system.net/settings").GetType().FullName);
        Case("manager.getsection.system.web.webservices", () => Convert.ToString(ConfigurationManager.GetSection("system.web/webServices")));
        Case("manager.getsection.mscorlib", () => Convert.ToString(ConfigurationManager.GetSection("mscorlib")));
        Case("manager.getsection.system.runtime.remoting", () => Convert.ToString(ConfigurationManager.GetSection("system.runtime.remoting")));
        Case("manager.getsection.uri", () => ConfigurationManager.GetSection("uri").GetType().Name);
        Case("manager.getsection.system.xml.xslt", () => Convert.ToString(ConfigurationManager.GetSection("system.xml/xmlReader")));
        Case("manager.getsection.system.serviceModel.services", () => ConfigurationManager.GetSection("system.serviceModel/services").GetType().Name);
        Case("manager.getsection.system.serviceModel.client", () => ConfigurationManager.GetSection("system.serviceModel/client").GetType().Name);
        Case("manager.getsection.system.serviceModel.behaviors", () => ConfigurationManager.GetSection("system.serviceModel/behaviors").GetType().Name);
        Case("manager.getsection.system.serviceModel.diagnostics", () => ConfigurationManager.GetSection("system.serviceModel/diagnostics").GetType().Name);
        Case("manager.getsection.system.serviceModel.extensions", () => ConfigurationManager.GetSection("system.serviceModel/extensions").GetType().Name);
        Case("manager.getsection.system.serviceModel.protocolMapping", () => ConfigurationManager.GetSection("system.serviceModel/protocolMapping").GetType().Name);
        Case("manager.getsection.system.serviceModel.serviceHostingEnvironment", () => ConfigurationManager.GetSection("system.serviceModel/serviceHostingEnvironment").GetType().Name);
        Case("manager.getsection.system.web.extensions", () => Convert.ToString(ConfigurationManager.GetSection("system.web.extensions")));
        Case("manager.getsection.system.webServer", () => Convert.ToString(ConfigurationManager.GetSection("system.webServer")));
        Case("manager.getsection.system.web.compilation", () => ConfigurationManager.GetSection("system.web/compilation").GetType().Name);
        Case("manager.getsection.system.web.httpModules", () => ConfigurationManager.GetSection("system.web/httpModules").GetType().Name);
        Case("manager.getsection.system.web.authentication", () => ConfigurationManager.GetSection("system.web/authentication").GetType().Name);
        Case("manager.getsection.system.web.membership", () => ConfigurationManager.GetSection("system.web/membership").GetType().Name);
        Case("manager.getsection.system.web.pages", () => ConfigurationManager.GetSection("system.web/pages").GetType().Name);
        Case("manager.getsection.system.web.sessionState", () => ConfigurationManager.GetSection("system.web/sessionState").GetType().Name);
        Case("manager.getsection.system.web.globalization", () => ConfigurationManager.GetSection("system.web/globalization").GetType().Name);
        Case("manager.getsection.system.web.customErrors", () => ConfigurationManager.GetSection("system.web/customErrors").GetType().Name);
        try { Directory.Delete(dir, true); } catch { }
    }
}
