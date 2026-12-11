using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Data.Common;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Ipc;
using System.Runtime.Remoting.Channels.Tcp;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Drawing.Printing;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Permissions;
using System.Security.Policy;
using System.Security.Principal;

// Cases distilled from open wine-mono issues (#241 StringBuilder marshaling, #239 GetNearestColor, #206 non-public
// members used by reflection hacks, #64 remoting channel security, #186 machine.config, #154 apartment state,
// #209 COM interop). Each case prints id<TAB>result like bcl.cs.
static class Issues
{
    static readonly StringBuilder Out = new StringBuilder();
    static void Case(string id, Func<object> body)
    {
        string r = null;
        Action run = () => { try { r = Fmt(body()); } catch (Exception e) { r = "THROW " + e.GetType().FullName; } };
        if (id.StartsWith("thread.main.")) run();
        else
        {
            var t = new Thread(() => run());
            t.IsBackground = true; t.Start();
            if (!t.Join(20000)) r = "HANG";
        }
        var line = id + "\t" + r + "\n";
        Out.Append(line);
        Console.Out.Write(line); Console.Out.Flush();
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + Esc((string)o) + "\"";
        if (o is System.Collections.IEnumerable) return "[" + string.Join(",", ((System.Collections.IEnumerable)o).Cast<object>().Select(Fmt).ToArray()) + "]";
        return o.GetType().Name + ":" + Esc(Convert.ToString(o, CultureInfo.InvariantCulture));
    }
    static string Esc(string s)
    {
        var b = new StringBuilder();
        foreach (char c in s) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }

    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr lstrcpyA(StringBuilder dst, string src);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr lstrcpyW(StringBuilder dst, string src);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern int GetWindowsDirectoryA(StringBuilder sb, int size);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetEnvironmentVariableW(string name, StringBuilder sb, int size);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern int lstrlenA(StringBuilder sb);

    static string Visibility(MethodAttributes a)
    {
        switch (a & MethodAttributes.MemberAccessMask)
        {
            case MethodAttributes.Public: return "public";
            case MethodAttributes.Family: return "protected";
            case MethodAttributes.Assembly: return "internal";
            case MethodAttributes.FamORAssem: return "protected internal";
            case MethodAttributes.FamANDAssem: return "private protected";
            default: return "private";
        }
    }
    static string Visibility(FieldAttributes a) { return Visibility((MethodAttributes)((int)a & 7)); }

    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const BindingFlags NonPub = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    // what a reflection hack sees when it looks a member up from a (possibly derived) type
    static string Lookup(Type t, string name)
    {
        var res = new List<string>();
        foreach (var m in t.GetMember(name, All))
        {
            var f = m as FieldInfo; var me = m as MethodBase; var p = m as PropertyInfo; var ty = m as Type;
            string vis = f != null ? Visibility(f.Attributes) : me != null ? Visibility(me.Attributes) : p != null ? Visibility((p.GetGetMethod(true) ?? p.GetSetMethod(true)).Attributes) : "nested";
            string shape = f != null ? "field:" + f.FieldType.Name : me != null ? "method:" + ((MethodInfo)me).ReturnType.Name + "(" + string.Join(",", me.GetParameters().Select(x => x.ParameterType.Name).ToArray()) + ")" : p != null ? "prop:" + p.PropertyType.Name : "type";
            bool isStatic = f != null ? f.IsStatic : me != null ? me.IsStatic : p != null && (p.GetGetMethod(true) ?? p.GetSetMethod(true)).IsStatic;
            res.Add(vis + (isStatic ? " static " : " ") + shape + " in " + m.DeclaringType.Name);
        }
        res.Sort(StringComparer.Ordinal);
        return res.Count == 0 ? "missing" : string.Join(" | ", res.ToArray());
    }
    static void Refl(Type t, params string[] names)
    {
        foreach (var n in names) { var tt = t; var nn = n; Case("refl." + t.Name + "." + n, () => Lookup(tt, nn)); }
    }

    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

        // #241: P/Invoke out-marshaling into a reused, already chunked StringBuilder
        Case("sb.pinvoke.replace.ansi", () =>
        {
            var sb = new StringBuilder(512); var r = new List<string>();
            foreach (var s in new[] { "a -1 b", "a -1 -2 b", "-", "x" }) { lstrcpyA(sb, s); sb.Replace("-", "_m"); r.Add(sb.ToString()); }
            return r;
        });
        Case("sb.pinvoke.replace.unicode", () =>
        {
            var sb = new StringBuilder(512); var r = new List<string>();
            foreach (var s in new[] { "zażółć -1 b", "a -1 -2 -3 b", "" }) { lstrcpyW(sb, s); sb.Replace("-", "__"); r.Add(sb.ToString() + "/" + sb.Length); }
            return r;
        });
        Case("sb.pinvoke.shrink.append", () =>
        {
            var sb = new StringBuilder(8); sb.Append(new string('q', 100)).Insert(3, "<<<>>>").Replace("q", "qq");
            lstrcpyA(sb, "short"); sb.Append("+tail").Insert(0, "[").Replace("t", "TT");
            return sb.ToString() + "/" + sb.Length;
        });
        Case("sb.pinvoke.chunks", () =>
        {
            var sb = new StringBuilder(4);
            for (int i = 0; i < 20; i++) sb.Append(i).Append(',');
            lstrcpyA(sb, "ab,cd"); var a = sb.ToString(); sb.Replace(",", ";;"); var b = sb.ToString();
            sb.Insert(2, "ZZ").Remove(0, 1); return new[] { a, b, sb.ToString(), sb.Length.ToString(), sb.ToString(1, 3) };
        });
        Case("sb.pinvoke.capacity", () =>
        {
            var sb = new StringBuilder(); var n = GetWindowsDirectoryA(sb, sb.Capacity);
            return new object[] { n, sb.Length, sb.Capacity >= 16 };
        });
        Case("sb.pinvoke.small.then.long", () =>
        {
            var sb = new StringBuilder(2); GetEnvironmentVariableW("PATH", sb, 2);
            var l1 = sb.Length; sb.Capacity = 4096; var n = GetEnvironmentVariableW("PATH", sb, 4096);
            return new object[] { l1, sb.Length == n, sb.ToString().Length == n };
        });
        Case("sb.pinvoke.lstrlen", () => { var sb = new StringBuilder("hello"); return lstrlenA(sb); });

        // #239: GetNearestColor must look at its argument
        Case("drawing.nearestcolor.bitmap", () =>
        {
            using (var bmp = new Bitmap(4, 4)) using (var g = Graphics.FromImage(bmp))
                return new[] { Color.White, Color.Transparent, Color.FromArgb(unchecked((int)0xfff1efe2)), Color.FromArgb(10, 20, 30, 40), SystemColors.Control }
                    .Select(c => g.GetNearestColor(c).ToArgb().ToString("x8")).ToArray();
        });
        Case("drawing.nearestcolor.hwnd", () =>
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
                return new[] { Color.Red, Color.FromArgb(unchecked((int)0xfff1efe2)), Color.Transparent }.Select(c => g.GetNearestColor(c).ToArgb().ToString("x8")).ToArray();
        });
        Case("drawing.nearestcolor.indexed", () =>
        {
            using (var bmp = new Bitmap(4, 4, System.Drawing.Imaging.PixelFormat.Format16bppRgb565)) using (var g = Graphics.FromImage(bmp))
                return new[] { Color.White, Color.FromArgb(255, 1, 2, 3), Color.FromArgb(255, 250, 251, 252) }.Select(c => g.GetNearestColor(c).ToArgb().ToString("x8")).ToArray();
        });

        // #206: non-public members that applications reach by reflection (visibility and declaring type matter)
        Refl(typeof(OpenFileDialog), "OnBeforeVistaDialog", "CreateVistaDialog", "GetOptions", "SetDialogProperties", "ProcessVistaFiles", "RunDialogVista", "RunDialogOld", "Options", "EventFileOk");
        Refl(typeof(FolderBrowserDialog), "RunDialog", "RunDialogVista", "RunDialogOld", "rootFolder");
        Refl(typeof(Control), "SetStyle", "GetStyle", "SetState", "GetState", "DoubleBuffered", "ResizeRedraw", "Events", "CreateParams", "WndProc",
            "DefWndProc", "UpdateStyles", "InvokeMarshaledCallbacks", "EventClick", "EventPaint", "EventResize", "SetVisibleCore", "SetTopLevel", "ScaleControl",
            "RecreateHandle", "OnNotifyMessage", "ReflectMessage", "SendMessage", "controlStyle", "window", "text", "CanEnableIme", "ShowParams", "Handle", "ProcessCmdKey");
        Refl(typeof(Form), "EventShown", "EventLoad", "EventClosing", "SetVisibleCore", "formState", "CreateHandle", "Active", "ShowWithoutActivation", "ApplyClientSize");
        Refl(typeof(ListView), "SetStyle", "DoubleBuffered", "OnNotifyMessage", "WndProc", "UpdateExtendedStyles", "EventItemActivate", "listItemsArray");
        Refl(typeof(DataGridView), "SetStyle", "DoubleBuffered", "horizScrollBar", "vertScrollBar", "GetCellInstance", "EventCellClick", "BeginEditInternal");
        Refl(typeof(TextBoxBase), "EventTextChanged", "SetSelectionOnHandle", "textBoxFlags", "ClearUndo", "GetSelectionStart");
        Refl(typeof(ComboBox), "EventDropDown", "EventSelectedIndexChanged", "FindStringInternal", "childEdit", "childListBox");
        Refl(typeof(ToolStrip), "SetStyle", "DoubleBuffered", "EventItemClicked", "OnPaintBackground", "Events");
        Refl(typeof(ToolStripRenderer), "EventRenderButtonBackground", "EventRenderMenuItemBackground", "DrawArrow", "Initialize");
        Refl(typeof(Application), "ThreadContext", "ComponentManager", "MessageLoop", "EnableVisualStyles", "SetCompatibleTextRenderingDefault");
        Refl(typeof(Cursor), "handle", "ownHandle", "resourceId", "GetHandle");
        Refl(typeof(Screen), "hmonitor", "bounds", "FromHandleInternal");
        Refl(typeof(Exception), "_remoteStackTraceString", "InternalPreserveStackTrace", "_message", "_innerException", "_stackTrace", "_stackTraceString", "_HResult", "_className", "_data");
        Refl(typeof(string), "m_stringLength", "m_firstChar", "FastAllocateString", "wstrcpy", "CreateString", "Ctor", "InternalCopy", "SetChar");
        Refl(typeof(List<int>), "_items", "_size", "_version");
        Refl(typeof(Dictionary<int, int>), "buckets", "entries", "count", "version", "freeList", "comparer");
        Refl(typeof(HashSet<int>), "m_buckets", "m_slots", "m_count", "m_version");
        Refl(typeof(StringBuilder), "m_ChunkChars", "m_ChunkLength", "m_ChunkOffset", "m_ChunkPrevious", "m_MaxCapacity", "FindChunkForIndex");
        Refl(typeof(DateTime), "dateData", "InternalTicks", "ticks");
        Refl(typeof(TimeSpan), "_ticks", "ticks");
        Refl(typeof(Decimal), "flags", "hi", "lo", "mid", "lo64");
        Refl(typeof(Guid), "_a", "_b", "_c", "_d", "_k");
        Refl(typeof(CultureInfo), "m_cultureData", "m_isReadOnly", "m_name", "m_userDefaultCulture", "m_consoleFallbackCulture");
        Refl(typeof(NumberFormatInfo), "isReadOnly", "numberDecimalSeparator", "currencySymbol");
        Refl(typeof(DateTimeFormatInfo), "m_isReadOnly", "abbreviatedDayNames", "fullTimeSpanPositivePattern");
        Refl(typeof(Delegate), "_target", "_methodPtr", "method_info", "GetMethodImpl");
        Refl(typeof(Thread), "m_ManagedThreadId", "m_Name", "InternalCulture", "m_CurrentCulture", "ResetAbortNative");
        Refl(typeof(AppDomain), "_domainManager", "SetupInformationNoCopy", "InternalGetDomainManager");
        Refl(typeof(Environment), "GetResourceString", "GetResourceStringLocal", "internalGetHome");
        Refl(typeof(Array), "GetRawArrayData", "InternalGetValue");
        Refl(typeof(MemberInfo), "m_handle", "m_declaringType");
        Refl(typeof(Type), "TypeHandle", "m_handle", "GetTypeFromHandleUnsafe", "GenericCache");
        Refl(typeof(System.Net.ServicePointManager), "s_ServicePointTable", "s_MaxServicePoints", "s_UserChangedLimit");
        Refl(typeof(System.Net.HttpWebRequest), "_Timeout", "m_Timeout", "_ServicePoint", "_HttpWriteMode", "_OriginUri", "m_ServicePoint");
        Refl(typeof(System.Net.WebHeaderCollection), "AddWithoutValidate", "InnerCollection", "m_InnerCollection", "IsRestricted");
        Refl(typeof(System.Uri), "m_String", "m_Flags", "m_Info", "m_Syntax", "Unescape", "UnescapeDataString");
        Refl(typeof(System.IO.Path), "InvalidPathChars", "GetFullPathInternal", "NormalizePath", "CheckInvalidPathChars");
        Refl(typeof(System.IO.FileStream), "_handle", "handle", "_fileName", "m_fileName", "_pos", "_exposedHandle");
        Refl(typeof(System.IO.TextReader), "Null", "_closed");
        Refl(typeof(Console), "InternalSyncRoot", "s_InternalSyncObject", "_in", "_out", "stdout");
        Refl(typeof(ConfigurationManager), "s_initState", "s_configSystem", "s_initLock", "SetConfigurationSystem", "RefreshSection");
        Refl(typeof(ConfigurationElement), "_bReadOnly", "SetReadOnly", "IsReadOnly", "_values", "Properties");
        Refl(typeof(NameValueCollection), "IsReadOnly", "BaseGet", "_readOnly");
        Refl(typeof(System.ComponentModel.TypeDescriptor), "NodeFor", "s_providerTable", "_providerTable", "Refresh");
        Refl(typeof(Marshal), "GetExceptionForHRInternal", "ReadByte", "GetFunctionPointerForDelegateInternal", "IsComObject", "SizeOfHelper");
        Refl(typeof(GC), "GetGeneration", "_CollectionCount", "RunFinalizers");
        Refl(typeof(System.Runtime.CompilerServices.RuntimeHelpers), "GetObjectValue", "SizeOf", "FixedAddressValueAttribute", "PrepareConstrainedRegions");
        Refl(typeof(System.Diagnostics.StackFrame), "method", "offset", "GetMethodBase", "InitMembers");
        Refl(typeof(System.Diagnostics.Process), "SafeGetProcessName", "machineName", "OnExited", "m_processId");
        Refl(typeof(System.Xml.XmlDocument), "xmlResolver", "implementation", "baseURI", "reportValidity");
        Refl(typeof(System.Data.DataTable), "_rowBuilder", "rowBuilder", "recordManager", "_nextRowID", "NewRowFromBuilder");

        // #64: remoting channels and the ensureSecurity flag
        Case("remoting.ipc.register.security", () =>
        {
            var ch = new IpcChannel("difftest-ipc-" + Guid.NewGuid().ToString("N"));
            try { ChannelServices.RegisterChannel(ch, true); return "ok:" + ChannelServices.RegisteredChannels.Length; }
            finally { try { ChannelServices.UnregisterChannel(ch); } catch { } }
        });
        Case("remoting.ipc.register.nosecurity", () =>
        {
            var ch = new IpcChannel("difftest-ipc-" + Guid.NewGuid().ToString("N"));
            try { ChannelServices.RegisterChannel(ch, false); return "ok"; }
            finally { try { ChannelServices.UnregisterChannel(ch); } catch { } }
        });
        Case("remoting.ipc.server.props", () =>
        {
            var props = new System.Collections.Hashtable { { "portName", "difftest-" + Guid.NewGuid().ToString("N") }, { "authorizedGroup", "Everyone" } };
            var ch = new IpcServerChannel(props, null);
            return new object[] { ch.ChannelName, ch.ChannelPriority, ch.GetChannelUri().StartsWith("ipc://"), ch.GetUrlsForUri("x").Length };
        });
        Case("remoting.ipc.client.name", () => new IpcClientChannel().ChannelName);
        Case("remoting.tcp.register.security", () =>
        {
            var ch = new TcpChannel(0);
            try { ChannelServices.RegisterChannel(ch, true); return "ok"; }
            finally { try { ChannelServices.UnregisterChannel(ch); } catch { } }
        });
        Case("remoting.tcp.register.nosecurity", () =>
        {
            var ch = new TcpChannel(0);
            try { ChannelServices.RegisterChannel(ch, false); return "ok"; }
            finally { try { ChannelServices.UnregisterChannel(ch); } catch { } }
        });
        Case("remoting.register.twice", () =>
        {
            var name = "difftest-ipc-" + Guid.NewGuid().ToString("N");
            var a = new IpcChannel(name); ChannelServices.RegisterChannel(a, false);
            try { ChannelServices.RegisterChannel(new IpcChannel(name), false); return "no throw"; }
            finally { ChannelServices.UnregisterChannel(a); }
        });
        Case("remoting.ipc.roundtrip", () =>
        {
            var name = "difftest-rt-" + Guid.NewGuid().ToString("N");
            var ch = new IpcChannel(name); ChannelServices.RegisterChannel(ch, false);
            try
            {
                RemotingConfiguration.RegisterWellKnownServiceType(typeof(Svc), "svc", WellKnownObjectMode.Singleton);
                var proxy = (Svc)Activator.GetObject(typeof(Svc), "ipc://" + name + "/svc");
                return new object[] { proxy.Add(2, 3), RemotingServices.IsTransparentProxy(proxy) };
            }
            finally { ChannelServices.UnregisterChannel(ch); }
        });

        // #186: machine.config and the runtime directory layout installers rely on
        Case("config.machine.opened", () => ConfigurationManager.OpenMachineConfiguration().HasFile);
        Case("config.machine.filename", () => Path.GetFileName(ConfigurationManager.OpenMachineConfiguration().FilePath));
        Case("config.machine.dir", () => Path.GetFileName(Path.GetDirectoryName(ConfigurationManager.OpenMachineConfiguration().FilePath)).ToUpperInvariant());
        Case("config.machine.exists", () => File.Exists(ConfigurationManager.OpenMachineConfiguration().FilePath));
        Case("config.machine.sysconfigfile", () => Path.GetFileName(RuntimeEnvironment.SystemConfigurationFile));
        Case("config.machine.sysconfigdir", () => Path.GetFileName(Path.GetDirectoryName(RuntimeEnvironment.SystemConfigurationFile)).ToUpperInvariant());
        Case("config.machine.rtdir.version", () => Path.GetFileName(RuntimeEnvironment.GetRuntimeDirectory().TrimEnd('\\', '/')).Substring(0, 2));
        Case("config.machine.sections", () => ConfigurationManager.OpenMachineConfiguration().Sections.Cast<ConfigurationSection>().Select(s => s == null ? "<null>" : s.SectionInformation.Name).Where(n => !n.StartsWith("system.web") && !n.StartsWith("system.serviceModel") && !n.StartsWith("system.runtime.serialization")).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Case("config.machine.sectiongroups", () => ConfigurationManager.OpenMachineConfiguration().SectionGroups.Cast<ConfigurationSectionGroup>().Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Case("config.machine.dbproviders", () => DbProviderFactories.GetFactoryClasses().Rows.Cast<System.Data.DataRow>().Select(r => (string)r["InvariantName"]).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Case("config.machine.dbproviders.columns", () => DbProviderFactories.GetFactoryClasses().Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToArray());
        Case("config.machine.dbprovider.sql", () => DbProviderFactories.GetFactory("System.Data.SqlClient").GetType().FullName);
        Case("config.machine.dbprovider.missing", () => DbProviderFactories.GetFactory("System.Data.SqlServerCe.3.5").GetType().FullName);
        Case("config.machine.connectionstrings", () => ConfigurationManager.ConnectionStrings.Cast<ConnectionStringSettings>().Select(c => c.Name + "=" + c.ProviderName).ToArray());
        Case("config.machine.xml.loadable", () => { var d = new System.Xml.XmlDocument(); d.Load(ConfigurationManager.OpenMachineConfiguration().FilePath); return d.DocumentElement.Name; });
        Case("config.exe.file", () => Path.GetFileName(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile));
        Case("config.exe.opened", () => ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).HasFile);
        Case("config.appsettings.empty", () => ConfigurationManager.AppSettings.Count);
        Case("config.appsettings.readonly", () => { ConfigurationManager.AppSettings["x"] = "y"; return ConfigurationManager.AppSettings["x"]; });

        // #154: apartment state of threads
        Case("thread.main.apartment", () => Thread.CurrentThread.GetApartmentState());
        Case("thread.main.set.sta", () => { var t = Thread.CurrentThread; return new object[] { t.TrySetApartmentState(ApartmentState.STA), t.GetApartmentState() }; });
        Case("thread.main.set.same", () => Thread.CurrentThread.TrySetApartmentState(Thread.CurrentThread.GetApartmentState()));
        Case("thread.main.set.throws", () => { Thread.CurrentThread.SetApartmentState(ApartmentState.MTA); return "no throw"; });
        Case("thread.new.sta", () => { var t = new Thread(() => { }); t.SetApartmentState(ApartmentState.STA); return t.GetApartmentState(); });
        Case("thread.new.sta.twice", () => { var t = new Thread(() => { }); t.SetApartmentState(ApartmentState.STA); return t.TrySetApartmentState(ApartmentState.MTA); });
        Case("thread.new.unknown", () => new Thread(() => { }).GetApartmentState());
        Case("thread.new.unknown.set", () => { var t = new Thread(() => { }); return t.TrySetApartmentState(ApartmentState.Unknown); });
        Case("thread.running.set", () =>
        {
            var gate = new ManualResetEvent(false); var t = new Thread(() => gate.WaitOne()); t.Start();
            try { return new object[] { t.GetApartmentState(), t.TrySetApartmentState(ApartmentState.STA) }; }
            finally { gate.Set(); t.Join(); }
        });
        Case("thread.running.set.throws", () =>
        {
            var gate = new ManualResetEvent(false); var t = new Thread(() => gate.WaitOne()); t.Start();
            try { t.SetApartmentState(ApartmentState.STA); return "no throw"; }
            finally { gate.Set(); t.Join(); }
        });
        Case("thread.finished.set", () => { var t = new Thread(() => { }); t.Start(); t.Join(); return new object[] { t.GetApartmentState(), t.TrySetApartmentState(ApartmentState.STA) }; });
        Case("thread.sta.inside", () => { ApartmentState s = ApartmentState.Unknown; var t = new Thread(() => s = Thread.CurrentThread.GetApartmentState()); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return s; });
        Case("thread.mta.inside", () => { ApartmentState s = ApartmentState.Unknown; var t = new Thread(() => s = Thread.CurrentThread.GetApartmentState()); t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join(); return s; });
        Case("thread.threadpool.apartment", () => { ApartmentState s = ApartmentState.Unknown; var e = new ManualResetEvent(false); ThreadPool.QueueUserWorkItem(_ => { s = Thread.CurrentThread.GetApartmentState(); e.Set(); }); e.WaitOne(); return s; });
        Case("thread.sta.control.ctor", () => { string r = null; var t = new Thread(() => { try { new Label().Dispose(); r = "ok"; } catch (Exception e) { r = e.GetType().Name; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return r; });
        Case("thread.mta.control.ctor", () => { string r = null; var t = new Thread(() => { try { new Label().Dispose(); r = "ok"; } catch (Exception e) { r = e.GetType().Name; } }); t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join(); return r; });
        Case("thread.mta.clipboard", () => { string r = null; var t = new Thread(() => { try { Clipboard.GetDataObject(); r = "ok"; } catch (Exception e) { r = e.GetType().Name; } }); t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join(); return r; });
        Case("thread.mta.fileDialog", () => { string r = null; var t = new Thread(() => { try { new OpenFileDialog().Dispose(); r = "ok"; } catch (Exception e) { r = e.GetType().Name; } }); t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join(); return r; });

        // #209: COM interop
        Case("com.progid.clsid", () => Type.GetTypeFromProgID("Scripting.FileSystemObject").GUID);
        Case("com.progid.missing", () => Type.GetTypeFromProgID("No.Such.ProgId.Difftest"));
        Case("com.progid.missing.throw", () => Type.GetTypeFromProgID("No.Such.ProgId.Difftest", true));
        Case("com.type.iscom", () => Type.GetTypeFromProgID("Scripting.FileSystemObject").IsCOMObject);
        Case("com.type.name", () => Type.GetTypeFromProgID("Scripting.FileSystemObject").FullName);
        Case("com.fso.create", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); try { return new object[] { Marshal.IsComObject(o), o.GetType().FullName }; } finally { Marshal.ReleaseComObject(o); } });
        Case("com.fso.invoke", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t);
            try { return new object[] { t.InvokeMember("GetBaseName", BindingFlags.InvokeMethod, null, o, new object[] { @"C:\a\b\file.txt" }), t.InvokeMember("GetExtensionName", BindingFlags.InvokeMethod, null, o, new object[] { @"C:\a\b\file.txt" }), t.InvokeMember("FileExists", BindingFlags.InvokeMethod, null, o, new object[] { @"C:\no\such\file" }) }; }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.fso.invoke.bad", () => { var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t); try { return t.InvokeMember("NoSuchMember", BindingFlags.InvokeMethod, null, o, null); } finally { Marshal.ReleaseComObject(o); } });
        Case("com.shell.application", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); try { return Marshal.IsComObject(o); } finally { Marshal.ReleaseComObject(o); } });
        Case("com.wscript.shell", () =>
        {
            var t = Type.GetTypeFromProgID("WScript.Shell"); var o = Activator.CreateInstance(t);
            try { return t.InvokeMember("ExpandEnvironmentStrings", BindingFlags.InvokeMethod, null, o, new object[] { "%DIFFTEST_NOPE%" }); } finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.releasecount", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); Marshal.AddRef(Marshal.GetIUnknownForObject(o)); var n = Marshal.ReleaseComObject(o); Marshal.FinalReleaseComObject(o); return n >= 0; });
        Case("com.rcw.release", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); return Marshal.ReleaseComObject(o) >= 0; });
        Case("com.rcw.finalrelease", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); return Marshal.FinalReleaseComObject(o); });
        Case("com.rcw.finalrelease.then.use", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); Marshal.FinalReleaseComObject(o); try { return o.GetType().InvokeMember("GetBaseName", BindingFlags.InvokeMethod, null, o, new object[] { "x.y" }); } catch (Exception e) { return e.GetType().Name; } });
        Case("com.iunknown.addref.release", () => { var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); var p = Marshal.GetIUnknownForObject(o); var a = Marshal.AddRef(p); var r = Marshal.Release(p); Marshal.Release(p); Marshal.ReleaseComObject(o); return new object[] { a - r }; });
        Case("com.dict.property.put", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("Item", BindingFlags.SetProperty, null, o, new object[] { "k", "v" }); return new object[] { t.InvokeMember("Item", BindingFlags.GetProperty, null, o, new object[] { "k" }), t.InvokeMember("Count", BindingFlags.GetProperty, null, o, null) }; }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.dict.property.compare", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("CompareMode", BindingFlags.SetProperty, null, o, new object[] { 1 }); return t.InvokeMember("CompareMode", BindingFlags.GetProperty, null, o, null); }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.dict.named.args", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("Add", BindingFlags.InvokeMethod, null, o, new object[] { 7, "key" }, null, null, new[] { "Item", "Key" }); return t.InvokeMember("Item", BindingFlags.GetProperty, null, o, new object[] { "key" }); }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.dict.exists.types", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("Add", BindingFlags.InvokeMethod, null, o, new object[] { "a", 1.5 }); return new object[] { t.InvokeMember("Exists", BindingFlags.InvokeMethod, null, o, new object[] { "a" }), t.InvokeMember("Exists", BindingFlags.InvokeMethod, null, o, new object[] { "b" }), t.InvokeMember("Item", BindingFlags.GetProperty, null, o, new object[] { "a" }) }; }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.fso.wrongargs", () => { var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t); try { return t.InvokeMember("GetBaseName", BindingFlags.InvokeMethod, null, o, new object[0]); } finally { Marshal.ReleaseComObject(o); } });
        Case("com.fso.disp.returns.object", () => { var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t); try { var d = t.InvokeMember("GetDrive", BindingFlags.InvokeMethod, null, o, new object[] { "C" }); try { return new object[] { Marshal.IsComObject(d), d.GetType().InvokeMember("DriveLetter", BindingFlags.GetProperty, null, d, null) }; } finally { Marshal.ReleaseComObject(d); } } finally { Marshal.ReleaseComObject(o); } });
        Case("com.debug.stack", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("GetBaseName", BindingFlags.InvokeMethod, null, o, new object[] { "x.y" }); return "ok"; }
            catch (Exception e) { return e.GetType().Name + " | " + string.Join(" <- ", e.StackTrace.Split('\n').Take(5).Select(x => x.Trim()).ToArray()); }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.debug.returned.object", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.FileSystemObject"); var o = Activator.CreateInstance(t);
            try { var d = t.InvokeMember("GetDrive", BindingFlags.InvokeMethod, null, o, new object[] { "C" }); return new object[] { d.GetType().FullName, d.GetType().IsCOMObject, Marshal.IsComObject(d), d.GetType() == t }; }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.iunknown.query", () =>
        {
            var o = Activator.CreateInstance(Type.GetTypeFromProgID("Scripting.FileSystemObject")); var unk = Marshal.GetIUnknownForObject(o);
            try { IntPtr disp; var hr = Marshal.QueryInterface(unk, ref IID_IDispatch, out disp); if (hr == 0) Marshal.Release(disp); return hr; } finally { Marshal.Release(unk); Marshal.ReleaseComObject(o); }
        });
        Case("com.guid.generate", () => Marshal.GenerateGuidForType(typeof(Svc)).ToString());
        Case("com.progid.generate", () => Marshal.GenerateProgIdForType(typeof(Svc)));
        Case("com.guid.attr", () => Marshal.GenerateGuidForType(typeof(IDisposable)).ToString());
        Case("com.isa.comobject.managed", () => Marshal.IsComObject(new object()));
        Case("com.getobject.moniker", () => Marshal.BindToMoniker("winmgmts:").GetType().FullName);
        Case("com.getactiveobject.missing", () => Marshal.GetActiveObject("No.Such.ProgId.Difftest"));
        Case("com.hr.exception", () => Marshal.GetExceptionForHR(unchecked((int)0x80004005)).GetType().FullName);
        Case("com.hr.exception.msg", () => Marshal.GetExceptionForHR(unchecked((int)0x80070057)).Message);
        Case("com.hr.exception.com", () => Marshal.GetExceptionForHR(unchecked((int)0x80040154)).GetType().FullName);
        Case("com.hr.throw", () => { Marshal.ThrowExceptionForHR(unchecked((int)0x80070005)); return "no throw"; });
        Case("com.bstr.roundtrip", () => { var p = Marshal.StringToBSTR("zażółć"); try { return new object[] { Marshal.PtrToStringBSTR(p), Marshal.ReadInt32(p, -4) }; } finally { Marshal.FreeBSTR(p); } });
        Case("com.variant.nativevariant", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(42, p); var r = Marshal.GetObjectForNativeVariant(p); return new object[] { r.GetType().Name, r }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.string", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject("ąę", p); var vt = Marshal.ReadInt16(p); var r = Marshal.GetObjectForNativeVariant(p); return new object[] { vt, r }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.datetime", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(new DateTime(2024, 2, 29), p); return new object[] { Marshal.ReadInt16(p), Marshal.GetObjectForNativeVariant(p) }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.decimal", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(12.5m, p); return new object[] { Marshal.ReadInt16(p), Marshal.GetObjectForNativeVariant(p) }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.bool", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(true, p); return new object[] { Marshal.ReadInt16(p), Marshal.ReadInt16(p, 8), Marshal.GetObjectForNativeVariant(p) }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.missing", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(Type.Missing, p); return Marshal.ReadInt16(p); } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.dbnull", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(DBNull.Value, p); return Marshal.ReadInt16(p); } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.variant.array", () =>
        {
            var p = Marshal.AllocCoTaskMem(16);
            try { Marshal.GetNativeVariantForObject(new int[] { 1, 2, 3 }, p); var r = (Array)Marshal.GetObjectForNativeVariant(p); return new object[] { r.GetType().Name, r }; } finally { Marshal.FreeCoTaskMem(p); }
        });
        Case("com.fso.safearray.dict", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try
            {
                t.InvokeMember("Add", BindingFlags.InvokeMethod, null, o, new object[] { "k", 5 });
                return new object[] { t.InvokeMember("Count", BindingFlags.GetProperty, null, o, null), ((object[])t.InvokeMember("Keys", BindingFlags.InvokeMethod, null, o, null))[0], t.InvokeMember("Item", BindingFlags.GetProperty, null, o, new object[] { "k" }) };
            }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.fso.safearray.dict.duplicate", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.Dictionary"); var o = Activator.CreateInstance(t);
            try { t.InvokeMember("Add", BindingFlags.InvokeMethod, null, o, new object[] { "k", 5 }); t.InvokeMember("Add", BindingFlags.InvokeMethod, null, o, new object[] { "k", 6 }); return "no throw"; }
            catch (TargetInvocationException e) { return e.InnerException.GetType().Name + ":" + Marshal.GetHRForException(e.InnerException).ToString("x8"); }
            finally { Marshal.ReleaseComObject(o); }
        });
        Case("com.ole32.cocreate.clsid", () => new Guid("{0D43FE01-F093-11CF-8940-00A0C9054228}") == Type.GetTypeFromProgID("Scripting.FileSystemObject").GUID);
        Case("com.typefromclsid", () => Type.GetTypeFromCLSID(new Guid("{0D43FE01-F093-11CF-8940-00A0C9054228}")).IsCOMObject);
        Case("com.typefromclsid.progid", () => Marshal.GenerateProgIdForType(Type.GetTypeFromCLSID(new Guid("{0D43FE01-F093-11CF-8940-00A0C9054228}"))));

        // #198: file handles must be released by Dispose / WriteAllText
        Case("file.dispose.releases", () =>
        {
            var f = TmpName(".txt");
            using (var fs = new FileStream(f, FileMode.Create)) fs.Write(new byte[] { 1, 2, 3 }, 0, 3);
            using (var fs2 = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            File.Delete(f); return File.Exists(f);
        });
        Case("file.writealltext.then.delete", () =>
        {
            var r = new List<bool>();
            for (int i = 0; i < 50; i++) { var f = TmpName(".txt"); File.WriteAllText(f, "x" + i); File.Delete(f); r.Add(File.Exists(f)); }
            return r.Distinct().ToArray();
        });
        Case("file.writealltext.then.move", () => { var f = TmpName(".txt"); var g = f + ".moved"; File.WriteAllText(f, "abc"); File.Move(f, g); var c = File.ReadAllText(g); File.Delete(g); return c; });
        Case("file.streamwriter.then.exclusive", () =>
        {
            var f = TmpName(".txt");
            using (var w = new StreamWriter(f)) w.WriteLine("line");
            using (var x = File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) { }
            File.Delete(f); return "ok";
        });
        Case("file.sharing.violation", () =>
        {
            var f = TmpName(".txt");
            using (var a = new FileStream(f, FileMode.Create, FileAccess.ReadWrite, FileShare.Read))
            {
                try { new FileStream(f, FileMode.Open, FileAccess.Write, FileShare.None).Dispose(); return "no throw"; }
                catch (IOException e) { return e.GetType().Name + ":" + Marshal.GetHRForException(e).ToString("x8"); }
                finally { a.Dispose(); File.Delete(f); }
            }
        });
        Case("file.delete.open", () =>
        {
            var f = TmpName(".txt"); var fs = new FileStream(f, FileMode.Create);
            try { File.Delete(f); return "no throw"; } catch (Exception e) { return e.GetType().Name; } finally { fs.Dispose(); File.Delete(f); }
        });
        Case("file.handle.safe", () => { var f = TmpName(".txt"); var fs = new FileStream(f, FileMode.Create); var h = fs.SafeFileHandle; fs.Dispose(); try { return new object[] { h.IsClosed, h.IsInvalid }; } finally { File.Delete(f); } });

        // #156: ACL inheritance/propagation flag validation
        Case("acl.rule.propagation.noinherit", () => new FileSystemAccessRule("Everyone", FileSystemRights.Read, InheritanceFlags.None, PropagationFlags.InheritOnly, AccessControlType.Allow).PropagationFlags);
        Case("acl.rule.propagation.ok", () => new FileSystemAccessRule("Everyone", FileSystemRights.Read, InheritanceFlags.ContainerInherit, PropagationFlags.InheritOnly, AccessControlType.Allow).PropagationFlags);
        Case("acl.rule.sid", () => new FileSystemAccessRule(new SecurityIdentifier("S-1-1-0"), FileSystemRights.FullControl, AccessControlType.Allow).IdentityReference.Value);
        Case("acl.rule.account.translate", () => new FileSystemAccessRule("Everyone", FileSystemRights.Read, AccessControlType.Allow).IdentityReference.Value);
        Case("acl.dir.getaccesscontrol", () =>
        {
            var d = TmpName(""); Directory.CreateDirectory(d);
            try { var sec = new DirectoryInfo(d).GetAccessControl(); return new object[] { sec.GetAccessRules(true, true, typeof(SecurityIdentifier)).Count > 0, sec.AreAccessRulesProtected, sec.GetSecurityDescriptorSddlForm(AccessControlSections.Access).StartsWith("D:") }; }
            finally { Directory.Delete(d); }
        });
        Case("acl.dir.addrule", () =>
        {
            var d = TmpName(""); Directory.CreateDirectory(d);
            try
            {
                var di = new DirectoryInfo(d); var sec = di.GetAccessControl();
                sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-1-0"), FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                di.SetAccessControl(sec);
                return di.GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().Any(r => r.IdentityReference.Value == "S-1-1-0" && r.FileSystemRights == FileSystemRights.Modify);
            }
            finally { Directory.Delete(d); }
        });
        Case("acl.file.owner", () => { var f = TmpName(""); File.WriteAllText(f, "x"); try { return new FileInfo(f).GetAccessControl().GetOwner(typeof(SecurityIdentifier)).Value.StartsWith("S-1-5-"); } finally { File.Delete(f); } });
        Case("acl.mutex.security", () =>
        {
            bool created; var sec = new MutexSecurity();
            sec.AddAccessRule(new MutexAccessRule(new SecurityIdentifier("S-1-1-0"), MutexRights.FullControl, AccessControlType.Allow));
            using (var m = new Mutex(false, "difftest-" + Guid.NewGuid().ToString("N"), out created, sec)) return new object[] { created, m.GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).Count > 0 };
        });
        Case("acl.principal.windows", () => WindowsIdentity.GetCurrent().User.Value.StartsWith("S-1-5-"));
        Case("acl.principal.isinrole.builtin", () => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.User));
        Case("acl.sid.translate.world", () => new SecurityIdentifier(WellKnownSidType.WorldSid, null).Translate(typeof(NTAccount)).Value);

        // #127 printing, #114 PrintDialog, #118 clipboard
        Case("print.settings.default.valid", () => new PrinterSettings().IsValid);
        Case("print.settings.papersizes", () =>
        {
            var ps = new PrinterSettings(); if (!ps.IsValid) return "no printer";
            return ps.PaperSizes.Cast<PaperSize>().Select(x => x.PaperName + ":" + x.Width + "x" + x.Height).Take(12).ToArray();
        });
        Case("print.settings.papersources", () => { var ps = new PrinterSettings(); return ps.IsValid ? (object)(ps.PaperSources.Count > 0) : "no printer"; });
        Case("print.settings.resolutions", () => { var ps = new PrinterSettings(); return ps.IsValid ? (object)(ps.PrinterResolutions.Count > 0) : "no printer"; });
        Case("print.settings.copies", () => { var ps = new PrinterSettings(); return new object[] { ps.Copies, ps.Collate, ps.Duplex, ps.FromPage, ps.ToPage, ps.MaximumPage, ps.PrintRange }; });
        Case("print.pagesettings", () => { var ps = new PageSettings(); return new object[] { ps.Landscape, ps.Margins.ToString(), ps.Color }; });
        Case("print.pagesettings.bounds", () => { var ps = new PageSettings(); return new object[] { ps.Bounds.Width > 0 || !ps.PrinterSettings.IsValid, ps.PaperSize.Kind }; });
        Case("print.document.default", () => { var d = new PrintDocument(); return new object[] { d.DocumentName, d.OriginAtMargins, d.PrintController.GetType().Name }; });
        Case("print.dialog.new", () => { using (var d = new PrintDialog()) return new object[] { d.AllowSelection, d.AllowSomePages, d.AllowPrintToFile, d.PrintToFile, d.UseEXDialog, d.ShowHelp, d.ShowNetwork }; });
        Case("print.dialog.document", () => { using (var d = new PrintDialog()) { d.Document = new PrintDocument(); return d.PrinterSettings != null; } });
        Case("print.dialog.reset", () => { using (var d = new PrintDialog()) { d.Reset(); return d.AllowCurrentPage; } });
        Case("print.pagesetup.new", () => { using (var d = new PageSetupDialog()) return new object[] { d.AllowMargins, d.AllowOrientation, d.AllowPaper, d.AllowPrinter, d.EnableMetric, d.MinMargins == null }; });
        Case("print.preview.control", () => { using (var c = new PrintPreviewControl()) return new object[] { c.Columns, c.Rows, c.Zoom, c.AutoZoom, c.UseAntiAlias }; });
        Case("print.preview.dialog", () => { using (var d = new PrintPreviewDialog()) return new object[] { d.UseAntiAlias, d.PrintPreviewControl != null }; });
        Case("clipboard.roundtrip.text", () => OnSta(() => { Clipboard.SetText("zażółć\r\nline2"); return new object[] { Clipboard.ContainsText(), Clipboard.GetText() }; }));
        Case("clipboard.roundtrip.unicode", () => OnSta(() => { Clipboard.SetText("\u0105", TextDataFormat.UnicodeText); return Clipboard.GetText(TextDataFormat.UnicodeText); }));
        Case("clipboard.roundtrip.html", () => OnSta(() => { Clipboard.SetText("<b>x</b>", TextDataFormat.Html); return new object[] { Clipboard.ContainsText(TextDataFormat.Html), Clipboard.GetText(TextDataFormat.Html).Contains("<b>x</b>") }; }));
        Case("clipboard.roundtrip.rtf", () => OnSta(() => { Clipboard.SetText(@"{\rtf1 x}", TextDataFormat.Rtf); return Clipboard.GetText(TextDataFormat.Rtf); }));
        Case("clipboard.roundtrip.image", () => OnSta(() => { using (var b = new Bitmap(3, 2)) { Clipboard.SetImage(b); return new object[] { Clipboard.ContainsImage(), Clipboard.GetImage().Size.ToString() }; } }));
        Case("clipboard.roundtrip.filedrop", () => OnSta(() => { var c = new StringCollection(); c.Add(@"C:\a.txt"); Clipboard.SetFileDropList(c); return Clipboard.GetFileDropList().Cast<string>().ToArray(); }));
        Case("clipboard.roundtrip.dataobject", () => OnSta(() =>
        {
            var d = new DataObject(); d.SetData("difftest.fmt", "v"); d.SetText("t"); Clipboard.SetDataObject(d, true); var g = Clipboard.GetDataObject();
            return new object[] { g.GetDataPresent("difftest.fmt"), g.GetData("difftest.fmt"), g.GetDataPresent(DataFormats.Text), g.GetDataPresent(DataFormats.UnicodeText), g.GetDataPresent(DataFormats.OemText) };
        }));
        Case("clipboard.formats.text", () => OnSta(() => { Clipboard.SetText("x"); return Clipboard.GetDataObject().GetFormats().OrderBy(x => x, StringComparer.Ordinal).ToArray(); }));
        Case("clipboard.formats.text.native", () => OnSta(() => { Clipboard.SetText("x"); return Clipboard.GetDataObject().GetFormats(false).OrderBy(x => x, StringComparer.Ordinal).ToArray(); }));
        Case("clipboard.clear", () => OnSta(() => { Clipboard.SetText("x"); Clipboard.Clear(); return new object[] { Clipboard.ContainsText(), Clipboard.GetText() }; }));
        Case("clipboard.empty.gettext", () => OnSta(() => { Clipboard.Clear(); return Clipboard.GetText(); }));
        Case("clipboard.serializable", () => OnSta(() => { Clipboard.SetData("difftest.ser", new Point(3, 4)); return Clipboard.GetData("difftest.ser"); }));
        Case("clipboard.settext.null", () => OnSta(() => { Clipboard.SetText(null); return "no throw"; }));
        Case("clipboard.settext.empty", () => OnSta(() => { Clipboard.SetText(""); return "no throw"; }));
        Case("clipboard.audio", () => OnSta(() => { Clipboard.SetAudio(new byte[] { 1, 2, 3 }); return new object[] { Clipboard.ContainsAudio(), Clipboard.GetAudioStream().Length }; }));
        Case("dataobject.standalone", () => { var d = new DataObject("fmt", "val"); return new object[] { d.GetDataPresent("fmt"), d.GetData("fmt"), d.GetFormats().Length }; });
        Case("dataobject.text.formats", () => { var d = new DataObject(); d.SetText("t"); return d.GetFormats().OrderBy(x => x, StringComparer.Ordinal).ToArray(); });
        Case("dataobject.image.formats", () => { var d = new DataObject(); d.SetImage(new Bitmap(1, 1)); return d.GetFormats().OrderBy(x => x, StringComparer.Ordinal).ToArray(); });
        Case("dataobject.filedrop.formats", () => { var d = new DataObject(); var c = new StringCollection(); c.Add("a"); d.SetFileDropList(c); return d.GetFormats().OrderBy(x => x, StringComparer.Ordinal).ToArray(); });
        Case("dataobject.convert", () => { var d = new DataObject(); d.SetData(DataFormats.Text, "abc"); return new object[] { d.GetData(DataFormats.UnicodeText), d.GetData(DataFormats.StringFormat), d.GetData(DataFormats.OemText) }; });
        Case("dataobject.noautoconvert", () => { var d = new DataObject(); d.SetData(DataFormats.Text, false, "abc"); return new object[] { d.GetData(DataFormats.UnicodeText), d.GetData(DataFormats.Text) }; });
        Case("dataformats.ids", () => new[] { DataFormats.Text, DataFormats.Bitmap, DataFormats.FileDrop, DataFormats.Html, DataFormats.Rtf, DataFormats.CommaSeparatedValue, DataFormats.Dib }.Select(n => DataFormats.GetFormat(n).Id).ToArray());
        Case("dataformats.custom.id", () => DataFormats.GetFormat("difftest.custom").Id >= 0xC000);

        // #23 WMI, #46 evidence, #62 threadpool, #116 TCP, #138 GAC, #28 certificates
        Case("wmi.os.version", () => { using (var s = new ManagementObjectSearcher("SELECT Caption, Version FROM Win32_OperatingSystem")) return s.Get().Cast<ManagementObject>().Select(o => ((string)o["Version"]).Split('.')[0]).ToArray(); });
        Case("wmi.computersystem.count", () => { using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_ComputerSystem")) return s.Get().Count; });
        Case("wmi.bad.query", () => { using (var s = new ManagementObjectSearcher("SELECT * FROM Win32_NoSuchClassDifftest")) return s.Get().Count; });
        Case("wmi.processor.logical", () => { using (var s = new ManagementObjectSearcher("SELECT NumberOfLogicalProcessors FROM Win32_Processor")) return s.Get().Cast<ManagementObject>().Sum(o => Convert.ToInt32(o["NumberOfLogicalProcessors"])) > 0; });
        Case("wmi.scope.connect", () => { var sc = new ManagementScope(@"\\.\root\cimv2"); sc.Connect(); return sc.IsConnected; });
        Case("wmi.class.get", () => new ManagementClass("Win32_Process").Properties.Count > 0);
        Case("evidence.hostevidence", () => { var e = new Evidence(); e.AddHostEvidence(new Zone(SecurityZone.MyComputer)); return e.GetHostEvidence<Zone>().SecurityZone; });
        Case("evidence.hostevidence.missing", () => new Evidence().GetHostEvidence<Zone>());
        Case("evidence.empty.count", () => new Evidence().Count);
        Case("evidence.assembly.current", () => Assembly.GetExecutingAssembly().Evidence != null);
        Case("evidence.appdomain.host", () => AppDomain.CurrentDomain.Evidence.GetHostEnumerator().MoveNext());
        Case("security.policy.levels", () => { var e = SecurityManager.PolicyHierarchy(); int n = 0; while (e.MoveNext()) n++; return n >= 0; });
        Case("security.isgranted", () => SecurityManager.IsGranted(new FileIOPermission(PermissionState.Unrestricted)));
        Case("security.appdomain.fulltrust", () => AppDomain.CurrentDomain.IsFullyTrusted);
        Case("security.assembly.fulltrust", () => Assembly.GetExecutingAssembly().IsFullyTrusted);
        Case("security.permission.demand", () => { new FileIOPermission(PermissionState.Unrestricted).Demand(); return "ok"; });
        Case("threadpool.limits", () => { int a, b, c, d; ThreadPool.GetMinThreads(out a, out b); ThreadPool.GetMaxThreads(out c, out d); return new object[] { a == Environment.ProcessorCount, b > 0, c >= a, d >= b }; });
        Case("threadpool.available", () => { int w, io, mw, mio; ThreadPool.GetAvailableThreads(out w, out io); ThreadPool.GetMaxThreads(out mw, out mio); return new object[] { w <= mw, io <= mio, w > 0 }; });
        Case("threadpool.many.items", () => { int n = 0; var ev = new CountdownEvent(500); for (int i = 0; i < 500; i++) ThreadPool.QueueUserWorkItem(_ => { Interlocked.Increment(ref n); ev.Signal(); }); return new object[] { ev.Wait(20000), n }; });
        Case("threadpool.setmin", () => { int w, io; ThreadPool.GetMinThreads(out w, out io); return ThreadPool.SetMinThreads(w, io); });
        Case("threadpool.setmax.low", () => ThreadPool.SetMaxThreads(1, 1));
        Case("threadpool.registerwait", () => { var e = new ManualResetEvent(false); var done = new ManualResetEvent(false); bool timedOut = true; ThreadPool.RegisterWaitForSingleObject(e, (st, to) => { timedOut = to; done.Set(); }, null, 5000, true); e.Set(); done.WaitOne(10000); return timedOut; });
        Case("threadpool.registerwait.timeout", () => { var e = new ManualResetEvent(false); var done = new ManualResetEvent(false); bool timedOut = false; ThreadPool.RegisterWaitForSingleObject(e, (st, to) => { timedOut = to; done.Set(); }, null, 50, true); done.WaitOne(10000); return timedOut; });
        Case("threadpool.isbackground", () => { bool b = false; var e = new ManualResetEvent(false); ThreadPool.QueueUserWorkItem(_ => { b = Thread.CurrentThread.IsBackground; e.Set(); }); e.WaitOne(); return b; });
        Case("tcp.loopback", () =>
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            try
            {
                int port = ((IPEndPoint)l.LocalEndpoint).Port; string got = null;
                var t = new Thread(() => { using (var c = l.AcceptTcpClient()) { var buf = new byte[16]; int n = c.GetStream().Read(buf, 0, 16); got = Encoding.ASCII.GetString(buf, 0, n); c.GetStream().Write(new byte[] { 9, 8 }, 0, 2); } }); t.Start();
                using (var c = new TcpClient("127.0.0.1", port)) { var s = c.GetStream(); s.Write(Encoding.ASCII.GetBytes("hello"), 0, 5); var r = new byte[2]; int n = s.Read(r, 0, 2); t.Join(); return new object[] { got, n, r[0], r[1] }; }
            }
            finally { l.Stop(); }
        });
        Case("tcp.refused", () => { try { new TcpClient("127.0.0.1", 1).Close(); return "connected"; } catch (SocketException e) { return e.SocketErrorCode; } });
        Case("tcp.timeout.recv", () =>
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            try
            {
                using (var c = new TcpClient("127.0.0.1", ((IPEndPoint)l.LocalEndpoint).Port))
                {
                    c.ReceiveTimeout = 100;
                    try { c.GetStream().ReadByte(); return "read"; }
                    catch (IOException e) { var se = e.InnerException as SocketException; return se != null ? se.SocketErrorCode.ToString() : "io"; }
                }
            }
            finally { l.Stop(); }
        });
        Case("tcp.shutdown.eof", () =>
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            try { using (var c = new TcpClient("127.0.0.1", ((IPEndPoint)l.LocalEndpoint).Port)) using (var s = l.AcceptTcpClient()) { s.Client.Shutdown(SocketShutdown.Send); return c.GetStream().Read(new byte[4], 0, 4); } }
            finally { l.Stop(); }
        });
        Case("udp.loopback", () =>
        {
            using (var a = new UdpClient(0)) using (var b = new UdpClient())
            {
                var ep = new IPEndPoint(IPAddress.Loopback, ((IPEndPoint)a.Client.LocalEndPoint).Port);
                b.Send(new byte[] { 1, 2, 3 }, 3, ep); a.Client.ReceiveTimeout = 5000; var from = new IPEndPoint(IPAddress.Any, 0); return a.Receive(ref from);
            }
        });
        Case("dns.localhost", () => Dns.GetHostAddresses("localhost").Any(x => IPAddress.IsLoopback(x)));
        Case("dns.hostname.nonempty", () => Dns.GetHostName().Length > 0);
        Case("dns.invalid", () => { try { Dns.GetHostAddresses("no-such-host.invalid"); return "resolved"; } catch (SocketException e) { return e.SocketErrorCode; } });
        Case("net.nic.loopback", () => NetworkInterface.GetAllNetworkInterfaces().Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Loopback));
        Case("net.ipglobal.hostname", () => IPGlobalProperties.GetIPGlobalProperties().HostName.Length > 0);
        Case("net.ping.loopback", () => new Ping().Send("127.0.0.1", 3000).Status);
        Case("net.httplistener.supported", () => HttpListener.IsSupported);
        Case("net.httplistener.roundtrip", () =>
        {
            var l = new HttpListener(); var prefix = "http://127.0.0.1:" + (20000 + System.Diagnostics.Process.GetCurrentProcess().Id % 1000) + "/"; l.Prefixes.Add(prefix); l.Start();
            try
            {
                var t = new Thread(() => { var c = l.GetContext(); var b = Encoding.ASCII.GetBytes("pong"); c.Response.StatusCode = 201; c.Response.OutputStream.Write(b, 0, 4); c.Response.Close(); }); t.Start();
                var rq = (HttpWebRequest)WebRequest.Create(prefix + "x?q=1");
                using (var rs = (HttpWebResponse)rq.GetResponse()) { t.Join(); return new object[] { (int)rs.StatusCode, new StreamReader(rs.GetResponseStream()).ReadToEnd(), rs.ContentLength }; }
            }
            finally { l.Close(); }
        });
        Case("assembly.gac.corlib", () => typeof(object).Assembly.GlobalAssemblyCache);
        Case("assembly.gac.system", () => typeof(Uri).Assembly.GlobalAssemblyCache);
        Case("assembly.gac.winforms", () => typeof(Form).Assembly.GlobalAssemblyCache);
        Case("assembly.load.partial", () => Assembly.Load("System.Data").GetName().Version.ToString());
        Case("assembly.load.partial.token", () => BitConverter.ToString(Assembly.Load("System.Data").GetName().GetPublicKeyToken()));
        Case("assembly.load.fullname", () => Assembly.Load("System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetName().Name);
        Case("assembly.load.missing", () => Assembly.Load("Difftest.No.Such.Assembly"));
        Case("assembly.loadwithpartialname", () => Assembly.LoadWithPartialName("System.Drawing").GetName().Name);
        Case("assembly.runtimeversion", () => typeof(object).Assembly.ImageRuntimeVersion);
        Case("assembly.version.corlib", () => typeof(object).Assembly.GetName().Version.ToString());
        Case("assembly.version.winforms", () => typeof(Form).Assembly.GetName().Version.ToString());
        Case("assembly.location.basename", () => Path.GetFileName(typeof(Form).Assembly.Location).ToLowerInvariant());
        Case("assembly.codebase.scheme", () => new Uri(typeof(Form).Assembly.CodeBase).Scheme);
        Case("assembly.references", () => Assembly.GetExecutingAssembly().GetReferencedAssemblies().Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Case("cert.store.root.user", () => StoreCount(StoreName.Root, StoreLocation.CurrentUser) > 0);
        Case("cert.store.root.machine", () => StoreCount(StoreName.Root, StoreLocation.LocalMachine) > 0);
        Case("cert.store.my.open", () => { var s = new X509Store(StoreName.My, StoreLocation.CurrentUser); s.Open(OpenFlags.ReadWrite); s.Close(); return "ok"; });
        Case("cert.store.my.open.msg", () => { try { var s = new X509Store(StoreName.My, StoreLocation.CurrentUser); s.Open(OpenFlags.ReadWrite); s.Close(); return "ok"; } catch (Exception e) { return e.GetType().Name + ": " + e.Message + " / " + (e.InnerException == null ? "-" : e.InnerException.GetType().Name + ": " + e.InnerException.Message); } });
        Case("cert.store.my.readonly", () => { var s = new X509Store(StoreName.My, StoreLocation.CurrentUser); s.Open(OpenFlags.ReadOnly); var c = s.Certificates.Count; s.Close(); return c >= 0; });
        Case("cert.store.my.addremove", () =>
        {
            var c = new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
            var s = new X509Store(StoreName.My, StoreLocation.CurrentUser); s.Open(OpenFlags.ReadWrite);
            try { s.Add(c); var found = s.Certificates.Find(X509FindType.FindByThumbprint, c.Thumbprint, false).Count; s.Remove(c); return new object[] { found, s.Certificates.Find(X509FindType.FindByThumbprint, c.Thumbprint, false).Count }; }
            finally { s.Close(); }
        });
        Case("cert.store.my.dir", () => { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @".mono\certs\My"); return Directory.Exists(d) ? Directory.GetFiles(d).Select(f => Path.GetFileName(f) + ":" + new FileInfo(f).Length).Take(10).ToArray() : new string[] { "no dir" }; });
        Case("cert.store.my.open.stack", () => { try { var s = new X509Store(StoreName.My, StoreLocation.CurrentUser); s.Open(OpenFlags.ReadOnly); s.Close(); return "ok"; } catch (Exception e) { return string.Join(" <- ", e.StackTrace.Split('\n').Take(8).Select(x => x.Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]).ToArray()); } });
        Case("cert.store.my.cert.count.native", () => { var h = CertOpenSystemStore(IntPtr.Zero, "MY"); int n = 0; if (h != IntPtr.Zero) { IntPtr c = IntPtr.Zero; while ((c = CertEnumCertificatesInStore(h, c)) != IntPtr.Zero) n++; CertCloseStore(h, 0); } return n; });
        Case("cert.chain.root", () =>
        {
            var s = new X509Store(StoreName.Root, StoreLocation.LocalMachine); s.Open(OpenFlags.ReadOnly);
            try
            {
                var c = s.Certificates.Cast<X509Certificate2>().OrderBy(x => x.Thumbprint, StringComparer.Ordinal).First(x => x.NotAfter > DateTime.Now);
                var ch = new X509Chain(); ch.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                return new object[] { ch.Build(c), ch.ChainElements.Count, c.Verify() };
            }
            finally { s.Close(); }
        });
        Case("cert.selfsigned.chain.untrusted", () =>
        {
            var c = new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.Exportable);
            var ch = new X509Chain(); ch.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            return new object[] { ch.Build(c), ch.ChainStatus.Select(x => x.Status.ToString()).OrderBy(x => x, StringComparer.Ordinal).ToArray(), c.Subject, c.HasPrivateKey };
        });
        Case("cert.pkcs12.import", () => { var c = new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.DefaultKeySet); return new object[] { c.HasPrivateKey, c.SerialNumber.Length > 0, c.SignatureAlgorithm.FriendlyName, c.PublicKey.Oid.FriendlyName }; });
        Case("cert.pkcs12.import.machine", () => new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet).HasPrivateKey);
        Case("cert.pkcs12.import.badpassword", () => new X509Certificate2(SelfSignedPfx, "wrong").Subject);
        Case("cert.pkcs12.export.roundtrip", () =>
        {
            var c = new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.Exportable);
            var d = new X509Certificate2(c.Export(X509ContentType.Pfx, "pw"), "pw"); return new object[] { d.Thumbprint == c.Thumbprint, d.HasPrivateKey };
        });
        Case("cert.rsa.sign", () =>
        {
            var c = new X509Certificate2(SelfSignedPfx, "", X509KeyStorageFlags.Exportable);
            var rsa = (RSACryptoServiceProvider)c.PrivateKey; var data = new byte[] { 1, 2, 3 }; var oid = CryptoConfig.MapNameToOID("SHA1");
            var sig = rsa.SignData(data, oid); return new object[] { sig.Length, rsa.VerifyData(data, oid, sig), rsa.KeySize };
        });
        Case("cert.securityprotocol.default", () => ServicePointManager.SecurityProtocol.ToString());
        Case("cert.servicepoint.defaults", () => new object[] { ServicePointManager.DefaultConnectionLimit, ServicePointManager.Expect100Continue, ServicePointManager.UseNagleAlgorithm, ServicePointManager.MaxServicePointIdleTime, ServicePointManager.CheckCertificateRevocationList, ServicePointManager.DnsRefreshTimeout });

        Console.Out.Flush();
        Environment.Exit(0);
    }

    static string TmpName(string ext) { return Path.Combine(Path.GetTempPath(), "difftest-" + Guid.NewGuid().ToString("N") + ext); }

    static int StoreCount(StoreName n, StoreLocation l)
    {
        var s = new X509Store(n, l); s.Open(OpenFlags.ReadOnly);
        try { return s.Certificates.Count; } finally { s.Close(); }
    }

    static object OnSta(Func<object> f)
    {
        object r = null; Exception ex = null;
        var t = new Thread(() => { try { r = f(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        if (ex != null) throw ex;
        return r;
    }

    static readonly byte[] SelfSignedPfx = Convert.FromBase64String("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");

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CertOpenSystemStore(IntPtr prov, string name);
    [DllImport("crypt32.dll")] static extern IntPtr CertEnumCertificatesInStore(IntPtr store, IntPtr prev);
    [DllImport("crypt32.dll")] static extern bool CertCloseStore(IntPtr store, uint flags);

    static Guid IID_IDispatch = new Guid("00020400-0000-0000-C000-000000000046");

    public class Svc : MarshalByRefObject { public int Add(int a, int b) { return a + b; } }
}
