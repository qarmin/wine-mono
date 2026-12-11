using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.Remoting;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.Win32;

// Operating-system facing behaviour that real applications depend on: registry, processes, environment, time zones,
// file system corner cases, pipes, HTTP, serialization. One line per case like bcl.cs, 20 s watchdog per case.
static class Sys
{
    static void Case(string id, Func<object> body)
    {
        string r = null;
        var t = new Thread(() => { try { r = Fmt(body()); } catch (Exception e) { r = "THROW " + e.GetType().FullName; } });
        t.IsBackground = true; t.Start();
        if (!t.Join(20000)) r = "HANG";
        Console.Out.Write(id + "\t" + r + "\n"); Console.Out.Flush();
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
    static string Tmp(string ext) { return Path.Combine(Path.GetTempPath(), "difftest-sys-" + Guid.NewGuid().ToString("N") + ext); }

    [DataContract] public class Person { [DataMember] public string Name; [DataMember(Order = 1)] public int Age; [DataMember] public DateTime Born; [DataMember] public List<string> Tags; }
    [Serializable] public class Bin { public string S; public int[] A; public Dictionary<string, int> D; [NonSerialized] public int Skip = 5; }
    public class Xml1 { public string Name { get; set; } public int[] Nums { get; set; } [XmlAttribute] public bool Flag { get; set; } public DateTime When { get; set; } }

    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

        // registry
        Case("reg.hklm.productname.exists", () => Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", null) != null);
        Case("reg.hklm.currentversion.type", () => Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", null).GetType().Name);
        Case("reg.hklm.missing.value", () => Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DifftestNope", "dflt"));
        Case("reg.hklm.missing.key", () => Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\DifftestNopeKey", "x", "dflt"));
        Case("reg.hkcu.roundtrip", () =>
        {
            var name = "Software\\DifftestSys" + Guid.NewGuid().ToString("N");
            using (var k = Registry.CurrentUser.CreateSubKey(name))
            {
                k.SetValue("s", "txt"); k.SetValue("i", 42); k.SetValue("q", 1L << 40, RegistryValueKind.QWord); k.SetValue("b", new byte[] { 1, 2, 3 });
                k.SetValue("m", new[] { "a", "b" }); k.SetValue("e", "%PATH%", RegistryValueKind.ExpandString);
                var r = new object[] { k.GetValue("s"), k.GetValue("i"), k.GetValue("q"), k.GetValue("b"), k.GetValue("m"), k.GetValueKind("e"), k.GetValue("e", null, RegistryValueOptions.DoNotExpandEnvironmentNames), k.ValueCount, k.GetValueNames().OrderBy(x => x, StringComparer.Ordinal).ToArray() };
                Registry.CurrentUser.DeleteSubKeyTree(name); return r;
            }
        });
        Case("reg.hkcu.subkeys", () =>
        {
            var name = "Software\\DifftestSys" + Guid.NewGuid().ToString("N");
            using (var k = Registry.CurrentUser.CreateSubKey(name))
            {
                k.CreateSubKey("b").Close(); k.CreateSubKey("a\\deep").Close();
                var r = new object[] { k.SubKeyCount, k.GetSubKeyNames().OrderBy(x => x, StringComparer.Ordinal).ToArray(), k.OpenSubKey("a").GetSubKeyNames(), k.OpenSubKey("zz") == null, k.Name.StartsWith("HKEY_CURRENT_USER\\Software\\DifftestSys") };
                Registry.CurrentUser.DeleteSubKeyTree(name); return r;
            }
        });
        Case("reg.hkcu.defaultvalue", () =>
        {
            var name = "Software\\DifftestSys" + Guid.NewGuid().ToString("N");
            using (var k = Registry.CurrentUser.CreateSubKey(name)) { k.SetValue("", "dv"); var r = new object[] { k.GetValue(""), k.GetValueNames(), k.GetValue(null) }; Registry.CurrentUser.DeleteSubKeyTree(name); return r; }
        });
        Case("reg.hkcu.deletevalue.missing", () =>
        {
            var name = "Software\\DifftestSys" + Guid.NewGuid().ToString("N");
            using (var k = Registry.CurrentUser.CreateSubKey(name)) { try { k.DeleteValue("nope"); return "no throw"; } finally { Registry.CurrentUser.DeleteSubKeyTree(name); } }
        });
        Case("reg.writable.false.write", () =>
        {
            var name = "Software\\DifftestSys" + Guid.NewGuid().ToString("N");
            Registry.CurrentUser.CreateSubKey(name).Close();
            try { using (var k = Registry.CurrentUser.OpenSubKey(name, false)) { k.SetValue("x", 1); return "no throw"; } } finally { Registry.CurrentUser.DeleteSubKeyTree(name); }
        });
        Case("reg.view64", () => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion") != null);
        Case("reg.view32.wow6432", () => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32).OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion") != null);
        Case("reg.hklm.write.denied", () =>
        {
            try { using (var k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\DifftestSys")) { var w = k != null; Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\DifftestSys", false); return w; } }
            catch (Exception e) { return e.GetType().Name; }
        });
        Case("reg.userenv.path", () => Registry.CurrentUser.OpenSubKey("Environment") != null);
        Case("reg.classes.txt", () => Registry.ClassesRoot.OpenSubKey(".txt") != null);
        Case("reg.classes.clsid.fso", () => Registry.ClassesRoot.OpenSubKey(@"CLSID\{0D43FE01-F093-11CF-8940-00A0C9054228}") != null);
        Case("reg.keyname.long", () => { try { Registry.CurrentUser.CreateSubKey(new string('a', 300)); return "no throw"; } catch (Exception e) { return e.GetType().Name; } });

        // environment
        Case("env.osversion.platform", () => Environment.OSVersion.Platform);
        Case("env.osversion.major", () => Environment.OSVersion.Version.Major);
        Case("env.is64bit.os", () => Environment.Is64BitOperatingSystem);
        Case("env.is64bit.process", () => Environment.Is64BitProcess);
        Case("env.processorcount.pos", () => Environment.ProcessorCount > 0);
        Case("env.newline", () => Environment.NewLine);
        Case("env.var.expand", () => Environment.ExpandEnvironmentVariables("%SystemRoot%\\x%DIFFTEST_NOPE%").EndsWith("\\x%DIFFTEST_NOPE%"));
        Case("env.var.case", () => { Environment.SetEnvironmentVariable("DiffTestVar", "v"); return new object[] { Environment.GetEnvironmentVariable("DIFFTESTVAR"), Environment.GetEnvironmentVariables().Contains("difftestvar") }; });
        Case("env.var.empty.removes", () => { Environment.SetEnvironmentVariable("DiffTestVar2", "v"); Environment.SetEnvironmentVariable("DiffTestVar2", ""); return Environment.GetEnvironmentVariable("DiffTestVar2"); });
        Case("env.var.process.is.visible.to.child", () =>
        {
            Environment.SetEnvironmentVariable("DIFFTEST_CHILD", "yes");
            var psi = new ProcessStartInfo("cmd.exe", "/c echo %DIFFTEST_CHILD%") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return o; }
        });
        Case("env.var.target.user", () => { Environment.SetEnvironmentVariable("DIFFTEST_U", "1", EnvironmentVariableTarget.User); var v = Environment.GetEnvironmentVariable("DIFFTEST_U", EnvironmentVariableTarget.User); Environment.SetEnvironmentVariable("DIFFTEST_U", null, EnvironmentVariableTarget.User); return v; });
        Case("env.var.target.machine.read", () => Environment.GetEnvironmentVariable("windir", EnvironmentVariableTarget.Machine) != null);
        Case("env.machinename.eq.computername", () => Environment.MachineName == Environment.GetEnvironmentVariable("COMPUTERNAME"));
        Case("env.username.eq.var", () => string.Equals(Environment.UserName, Environment.GetEnvironmentVariable("USERNAME"), StringComparison.OrdinalIgnoreCase));
        Case("env.userdomain.nonempty", () => Environment.UserDomainName.Length > 0);
        Case("env.interactive", () => Environment.UserInteractive);
        Case("env.systemdir", () => Environment.SystemDirectory.EndsWith("System32", StringComparison.OrdinalIgnoreCase) || Environment.SystemDirectory.EndsWith("SysWOW64", StringComparison.OrdinalIgnoreCase));
        Case("env.currentdir.exists", () => Directory.Exists(Environment.CurrentDirectory));
        Case("env.commandline.nonempty", () => Environment.CommandLine.Length > 0);
        Case("env.getcommandlineargs.len", () => Environment.GetCommandLineArgs().Length);
        Case("env.version", () => new object[] { Environment.Version.Major, Environment.Version.Minor });
        Case("env.tickcount.positive", () => Environment.TickCount != 0);
        Case("env.workingset", () => Environment.WorkingSet > 0);
        Case("env.stacktrace.nonempty", () => Environment.StackTrace.Length > 0);
        Case("env.specialfolder.all", () => Enum.GetValues(typeof(Environment.SpecialFolder)).Cast<Environment.SpecialFolder>().Select(f => f + "=" + (Environment.GetFolderPath(f).Length > 0)).ToArray());
        Case("env.specialfolder.names", () => new[] { Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.Windows, Environment.SpecialFolder.System, Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.Startup, Environment.SpecialFolder.Fonts }.Select(f => Path.GetFileName(Environment.GetFolderPath(f).TrimEnd('\\'))).ToArray());
        Case("env.specialfolder.create", () => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify).Length > 0);
        Case("env.specialfolder.programfilesx86", () => Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)));
        Case("env.specialfolder.commonprogramfiles", () => Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles)));

        // processes
        Case("proc.cmd.echo", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo hello") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return new object[] { o, p.ExitCode }; } });
        Case("proc.cmd.exitcode", () => { var psi = new ProcessStartInfo("cmd.exe", "/c exit 7") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; } });
        Case("proc.cmd.stderr", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo err 1>&2") { UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardError.ReadToEnd(); p.WaitForExit(); return o; } });
        Case("proc.cmd.stdin", () => { var psi = new ProcessStartInfo("findstr.exe", "x") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.StandardInput.WriteLine("axb"); p.StandardInput.WriteLine("zzz"); p.StandardInput.Close(); var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o; } });
        Case("proc.missing.exe", () => { try { Process.Start(new ProcessStartInfo("difftest-no-such.exe") { UseShellExecute = false }); return "started"; } catch (Exception e) { return e.GetType().Name + ":" + ((e as System.ComponentModel.Win32Exception) != null ? ((System.ComponentModel.Win32Exception)e).NativeErrorCode.ToString() : "-"); } });
        Case("proc.shellexecute.exe", () => { var psi = new ProcessStartInfo("cmd.exe", "/c exit 0") { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden }; using (var p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; } });
        Case("proc.current.name", () => Process.GetCurrentProcess().ProcessName.Length > 0);
        Case("proc.current.id", () => Process.GetCurrentProcess().Id == GetCurrentProcessId());
        Case("proc.current.mainmodule", () => Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName).Length > 0);
        Case("proc.current.starttime", () => (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMinutes < 30);
        Case("proc.current.modules", () => Process.GetCurrentProcess().Modules.Count > 3);
        Case("proc.current.threads", () => Process.GetCurrentProcess().Threads.Count > 0);
        Case("proc.current.handles", () => Process.GetCurrentProcess().HandleCount > 0);
        Case("proc.current.priority", () => Process.GetCurrentProcess().PriorityClass);
        Case("proc.current.sessionid", () => Process.GetCurrentProcess().SessionId >= 0);
        Case("proc.current.workingset", () => Process.GetCurrentProcess().WorkingSet64 > 0);
        Case("proc.getbyname.cmd", () => { var psi = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var n = Process.GetProcessesByName("cmd").Length; p.Kill(); p.WaitForExit(); return n >= 1; } });
        Case("proc.kill.exitcode", () => { var psi = new ProcessStartInfo("cmd.exe", "/c ping -n 20 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.Kill(); p.WaitForExit(); return new object[] { p.HasExited, p.ExitCode }; } });
        Case("proc.waitforexit.timeout", () => { var psi = new ProcessStartInfo("cmd.exe", "/c ping -n 20 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var r = p.WaitForExit(200); p.Kill(); return r; } });
        Case("proc.exited.event", () => { var psi = new ProcessStartInfo("cmd.exe", "/c exit 3") { UseShellExecute = false, CreateNoWindow = true }; var ev = new ManualResetEvent(false); int code = -1; using (var p = new Process { StartInfo = psi, EnableRaisingEvents = true }) { p.Exited += (s, e) => { code = ((Process)s).ExitCode; ev.Set(); }; p.Start(); return new object[] { ev.WaitOne(10000), code }; } });
        Case("proc.outputdata.event", () =>
        {
            var psi = new ProcessStartInfo("cmd.exe", "/c echo a& echo b") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            var lines = new List<string>(); var done = new ManualResetEvent(false);
            using (var p = new Process { StartInfo = psi }) { p.OutputDataReceived += (s, e) => { if (e.Data == null) done.Set(); else lock (lines) lines.Add(e.Data); }; p.Start(); p.BeginOutputReadLine(); done.WaitOne(10000); p.WaitForExit(); return lines.ToArray(); }
        });
        Case("proc.workingdir", () => { var psi = new ProcessStartInfo("cmd.exe", "/c cd") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return string.Equals(o, Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase); } });
        Case("proc.args.quoting", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo \"a b\" c") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o; } });
        Case("proc.stdout.encoding", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo \u00e9") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.GetEncoding(850) }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o; } });
        Case("proc.verb.list", () => new ProcessStartInfo("cmd.exe") { UseShellExecute = true }.Verbs.Length >= 0);
        Case("proc.startinfo.defaults", () => { var s = new ProcessStartInfo("x"); return new object[] { s.UseShellExecute, s.CreateNoWindow, s.WindowStyle, s.ErrorDialog, s.LoadUserProfile, s.RedirectStandardInput, s.Arguments, s.WorkingDirectory }; });
        Case("proc.mutex.named", () => { bool created; using (var m = new Mutex(true, "difftest-sys-" + Guid.NewGuid().ToString("N"), out created)) { m.ReleaseMutex(); return created; } });
        Case("proc.mutex.abandoned", () =>
        {
            var m = new Mutex(false, "difftest-sys-ab-" + Guid.NewGuid().ToString("N"));
            var t = new Thread(() => m.WaitOne()); t.Start(); t.Join();
            try { return m.WaitOne(1000); } catch (AbandonedMutexException) { return "abandoned"; }
        });
        Case("proc.semaphore.named", () => { bool c; using (var s = new Semaphore(1, 2, "difftest-sys-" + Guid.NewGuid().ToString("N"), out c)) return new object[] { c, s.WaitOne(0), s.WaitOne(0) }; });
        Case("proc.eventwait.named.open", () => { var n = "difftest-sys-" + Guid.NewGuid().ToString("N"); using (var e = new EventWaitHandle(false, EventResetMode.ManualReset, n)) { var o = EventWaitHandle.OpenExisting(n); e.Set(); return o.WaitOne(0); } });
        Case("proc.eventwait.openmissing", () => EventWaitHandle.OpenExisting("difftest-sys-nope"));
        Case("proc.job.console.title", () => { try { return Console.Title.Length >= 0; } catch (Exception e) { return e.GetType().Name; } });

        // time and time zones
        Case("tz.local.id.nonempty", () => TimeZoneInfo.Local.Id.Length > 0);
        Case("tz.utc.id", () => TimeZoneInfo.Utc.Id);
        Case("tz.warsaw.find", () => TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").BaseUtcOffset);
        Case("tz.warsaw.names", () => { var z = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time"); return new object[] { z.DisplayName, z.StandardName, z.DaylightName }; });
        Case("tz.warsaw.dst.summer", () => TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").GetUtcOffset(new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Unspecified)));
        Case("tz.warsaw.dst.winter", () => TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").GetUtcOffset(new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified)));
        Case("tz.warsaw.transition.ambiguous", () => { var z = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time"); var d = new DateTime(2024, 10, 27, 2, 30, 0); return new object[] { z.IsAmbiguousTime(d), z.GetAmbiguousTimeOffsets(d).Length }; });
        Case("tz.warsaw.transition.invalid", () => { var z = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time"); return z.IsInvalidTime(new DateTime(2024, 3, 31, 2, 30, 0)); });
        Case("tz.warsaw.convert", () => TimeZoneInfo.ConvertTimeFromUtc(new DateTime(2024, 7, 1, 10, 0, 0, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time")).ToString("o"));
        Case("tz.pacific.convert", () => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(new DateTime(2024, 3, 10, 9, 59, 0, DateTimeKind.Utc), "Pacific Standard Time").ToString("o"));
        Case("tz.adjustment.rules", () => TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").GetAdjustmentRules().Length > 0);
        Case("tz.supports.dst", () => TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").SupportsDaylightSavingTime);
        Case("tz.india.half", () => TimeZoneInfo.FindSystemTimeZoneById("India Standard Time").BaseUtcOffset);
        Case("tz.nepal.quarter", () => TimeZoneInfo.FindSystemTimeZoneById("Nepal Standard Time").BaseUtcOffset);
        Case("tz.missing", () => TimeZoneInfo.FindSystemTimeZoneById("Difftest/Nope"));
        Case("tz.all.count.reasonable", () => TimeZoneInfo.GetSystemTimeZones().Count > 50);
        Case("tz.all.ids.sample", () => new[] { "UTC", "W. Europe Standard Time", "Tokyo Standard Time", "Samoa Standard Time" }.Select(id => TimeZoneInfo.FindSystemTimeZoneById(id).BaseUtcOffset.ToString()).ToArray());
        Case("tz.datetime.local.kind", () => new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Local).ToUniversalTime().Kind);
        Case("tz.datetimeoffset.local", () => new DateTimeOffset(2024, 7, 1, 12, 0, 0, TimeSpan.Zero).ToLocalTime().Offset == TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Utc)));
        Case("tz.id.roundtrip.serialize", () => TimeZoneInfo.FromSerializedString(TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time").ToSerializedString()).Id);
        Case("tz.createcustom", () => TimeZoneInfo.CreateCustomTimeZone("x", TimeSpan.FromHours(5.5), "X", "X").GetUtcOffset(DateTime.UtcNow));
        Case("time.stopwatch.freq", () => new object[] { Stopwatch.IsHighResolution, Stopwatch.Frequency > 1000 });
        Case("time.datetime.now.vs.utc", () => Math.Abs((DateTime.Now - DateTime.UtcNow - TimeZoneInfo.Local.GetUtcOffset(DateTime.Now)).TotalSeconds) < 2);
        Case("time.filetime.roundtrip", () => DateTime.FromFileTimeUtc(133500000000000000L).ToString("o"));
        Case("time.oadate", () => new DateTime(2024, 2, 29).ToOADate());
        Case("time.tickcount.monotonic", () => { var a = Environment.TickCount; Thread.Sleep(30); return Environment.TickCount - a >= 20; });
        Case("time.sleep.accuracy", () => { var sw = Stopwatch.StartNew(); Thread.Sleep(100); return sw.ElapsedMilliseconds >= 95 && sw.ElapsedMilliseconds < 400; });
        Case("time.timer.ticks", () => { int n = 0; using (var t = new System.Threading.Timer(_ => Interlocked.Increment(ref n), null, 0, 20)) { Thread.Sleep(300); } return n >= 5 && n <= 20; });
        Case("time.win.timer.forms", () => { var t = new System.Timers.Timer(20); int n = 0; t.Elapsed += (s, e) => Interlocked.Increment(ref n); t.Start(); Thread.Sleep(300); t.Stop(); return n >= 5; });
        Case("time.waitableTimer.delay", () => { var sw = Stopwatch.StartNew(); Task.Delay(120).Wait(); return sw.ElapsedMilliseconds >= 100; });

        // file system
        Case("fs.path.getfullpath.relative", () => Path.GetFullPath(@"a\..\b").EndsWith(@"\b"));
        Case("fs.path.getfullpath.unc", () => Path.GetFullPath(@"\\server\share\a\..\b"));
        Case("fs.path.getfullpath.drive.relative", () => Path.GetFullPath(@"C:foo").StartsWith(@"C:\"));
        Case("fs.path.getfullpath.trailing.dot", () => Path.GetFullPath(@"C:\a\b. "));
        Case("fs.path.getfullpath.device", () => Path.GetFullPath(@"\\?\C:\a\..\b"));
        Case("fs.path.getfullpath.colon", () => Path.GetFullPath(@"C:\a:b"));
        Case("fs.path.getfullpath.wildcard", () => Path.GetFullPath(@"C:\a*b"));
        Case("fs.path.combine.rooted", () => Path.Combine(@"C:\a", @"D:\b"));
        Case("fs.path.combine.slash", () => Path.Combine(@"C:\a", @"\b"));
        Case("fs.path.getdirectoryname.root", () => Path.GetDirectoryName(@"C:\"));
        Case("fs.path.getdirectoryname.unc", () => Path.GetDirectoryName(@"\\server\share\f.txt"));
        Case("fs.path.getpathroot", () => new[] { Path.GetPathRoot(@"C:\a"), Path.GetPathRoot(@"\\s\sh\a"), Path.GetPathRoot(@"a"), Path.GetPathRoot(@"\a"), Path.GetPathRoot(@"\\?\C:\a") });
        Case("fs.path.extension", () => new[] { Path.GetExtension("a.tar.gz"), Path.GetExtension("a."), Path.GetExtension(".hidden"), Path.GetExtension(@"a.b\c"), Path.ChangeExtension("a.txt", null), Path.ChangeExtension("a", "x"), Path.ChangeExtension("a.txt", ".y") });
        Case("fs.path.tempfilename", () => new object[] { Path.GetFileName(Path.GetTempFileName()).Length, File.Exists(Path.GetTempFileName()) });
        Case("fs.path.getrandomfilename", () => new object[] { Path.GetRandomFileName().Length, Path.GetRandomFileName().Contains(".") });
        Case("fs.path.invalid.chars", () => string.Join("", Path.GetInvalidPathChars().Select(c => (int)c).Take(40)));
        Case("fs.path.ispathrooted", () => new[] { Path.IsPathRooted(@"C:a"), Path.IsPathRooted(@"\a"), Path.IsPathRooted(@"a\b"), Path.IsPathRooted("//a") });
        Case("fs.path.longpath", () => { try { return Path.GetFullPath(@"C:\" + new string('a', 270)).Length; } catch (Exception e) { return e.GetType().Name; } });
        Case("fs.path.longpath.prefix", () => { var d = Tmp(""); var p = @"\\?\" + d + @"\" + new string('a', 100) + @"\" + new string('b', 100) + @"\" + new string('c', 100); try { Directory.CreateDirectory(p); var e = Directory.Exists(p); Directory.Delete(@"\\?\" + d, true); return e; } catch (Exception e) { return e.GetType().Name; } });
        Case("fs.dir.create.nested.exists", () => { var d = Tmp(""); var n = Path.Combine(d, "a", "b"); Directory.CreateDirectory(n); Directory.CreateDirectory(n); var r = Directory.Exists(n); Directory.Delete(d, true); return r; });
        Case("fs.dir.delete.nonempty", () => { var d = Tmp(""); Directory.CreateDirectory(Path.Combine(d, "a")); try { Directory.Delete(d); return "no throw"; } catch (IOException e) { Directory.Delete(d, true); return e.GetType().Name; } });
        Case("fs.dir.delete.missing", () => { Directory.Delete(Tmp("")); return "no throw"; });
        Case("fs.dir.enumerate.pattern", () => { var d = Tmp(""); Directory.CreateDirectory(d); foreach (var n in new[] { "a.txt", "b.txt", "c.doc", "d.txtx", "e" }) File.WriteAllText(Path.Combine(d, n), "x"); var r = new object[] { Directory.GetFiles(d, "*.txt").Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray(), Directory.GetFiles(d, "*.???").Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray(), Directory.GetFiles(d, "*.").Select(Path.GetFileName).ToArray(), Directory.GetFiles(d, "?.txt").Length }; Directory.Delete(d, true); return r; });
        Case("fs.dir.enumerate.order", () => { var d = Tmp(""); Directory.CreateDirectory(d); foreach (var n in new[] { "b", "B", "a", "_c", "10", "9", "\u00e9" }) File.WriteAllText(Path.Combine(d, n), "x"); var r = Directory.GetFiles(d).Select(Path.GetFileName).ToArray(); Directory.Delete(d, true); return r; });
        Case("fs.dir.enumerate.recursive", () => { var d = Tmp(""); Directory.CreateDirectory(Path.Combine(d, "s", "t")); File.WriteAllText(Path.Combine(d, "s", "t", "f.txt"), "x"); File.WriteAllText(Path.Combine(d, "g.txt"), "x"); var r = new object[] { Directory.GetFiles(d, "*", SearchOption.AllDirectories).Length, Directory.GetDirectories(d, "*", SearchOption.AllDirectories).Length, Directory.GetFileSystemEntries(d).Length }; Directory.Delete(d, true); return r; });
        Case("fs.dir.enumerate.missing", () => Directory.GetFiles(Tmp("")));
        Case("fs.dir.getlogicaldrives", () => Directory.GetLogicalDrives().Contains(@"C:\"));
        Case("fs.dir.getdirectoryroot", () => Directory.GetDirectoryRoot(@"C:\a\b"));
        Case("fs.dir.move", () => { var d = Tmp(""); Directory.CreateDirectory(d + "1"); Directory.Move(d + "1", d + "2"); var r = new[] { Directory.Exists(d + "1"), Directory.Exists(d + "2") }; Directory.Delete(d + "2"); return r; });
        Case("fs.dir.currentdirectory.set", () => { var old = Directory.GetCurrentDirectory(); try { Directory.SetCurrentDirectory(Environment.SystemDirectory); return string.Equals(Directory.GetCurrentDirectory(), Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFullPath("x"), Path.Combine(Environment.SystemDirectory, "x"), StringComparison.OrdinalIgnoreCase); } finally { Directory.SetCurrentDirectory(old); } });
        Case("fs.dir.driveinfo", () => { var d = new DriveInfo("C"); return new object[] { d.DriveType, d.IsReady, d.DriveFormat, d.TotalSize > 0, d.RootDirectory.FullName, d.Name }; });
        Case("fs.dir.driveinfo.all", () => DriveInfo.GetDrives().Any(d => d.Name == @"C:\"));
        Case("fs.dir.driveinfo.missing", () => { var d = new DriveInfo("Q"); try { return d.IsReady; } catch (Exception e) { return e.GetType().Name; } });
        Case("fs.file.attributes", () => { var f = Tmp(".txt"); File.WriteAllText(f, "x"); File.SetAttributes(f, FileAttributes.ReadOnly | FileAttributes.Hidden); var a = File.GetAttributes(f); try { File.Delete(f); return "deleted"; } catch (Exception e) { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); return new object[] { a, e.GetType().Name }; } });
        Case("fs.file.times", () => { var f = Tmp(".txt"); File.WriteAllText(f, "x"); var t = new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc); File.SetLastWriteTimeUtc(f, t); File.SetCreationTimeUtc(f, t); var r = new object[] { File.GetLastWriteTimeUtc(f).ToString("o"), File.GetCreationTimeUtc(f).ToString("o") }; File.Delete(f); return r; });
        Case("fs.file.times.precision", () => { var f = Tmp(".txt"); File.WriteAllText(f, "x"); var t = new DateTime(2020, 5, 6, 7, 8, 9, 123, DateTimeKind.Utc).AddTicks(4567); File.SetLastWriteTimeUtc(f, t); var r = File.GetLastWriteTimeUtc(f).Ticks - t.Ticks; File.Delete(f); return r; });
        Case("fs.file.lastaccess.missing", () => File.GetLastAccessTimeUtc(Tmp("")).ToString("o"));
        Case("fs.file.readalllines.endings", () => { var f = Tmp(".txt"); File.WriteAllBytes(f, Encoding.ASCII.GetBytes("a\r\nb\nc\rd\r\n")); var r = File.ReadAllLines(f); File.Delete(f); return r; });
        Case("fs.file.encoding.bom.detect", () => { var f = Tmp(".txt"); File.WriteAllBytes(f, new byte[] { 0xFF, 0xFE, 0x61, 0x00, 0x62, 0x00 }); var r = File.ReadAllText(f); File.Delete(f); return r; });
        Case("fs.file.encoding.utf8.bom.written", () => { var f = Tmp(".txt"); File.WriteAllText(f, "a", Encoding.UTF8); var r = File.ReadAllBytes(f); File.Delete(f); return r; });
        Case("fs.file.encoding.default.write", () => { var f = Tmp(".txt"); File.WriteAllText(f, "z\u0105"); var r = File.ReadAllBytes(f); File.Delete(f); return r; });
        Case("fs.file.encoding.default.name", () => new object[] { Encoding.Default.WebName, Encoding.Default.CodePage, Encoding.GetEncoding(0).CodePage });
        Case("fs.file.copy.overwrite", () => { var a = Tmp(".txt"); var b = Tmp(".txt"); File.WriteAllText(a, "1"); File.WriteAllText(b, "2"); try { File.Copy(a, b); return "no throw"; } catch (IOException e) { File.Copy(a, b, true); var r = new object[] { e.GetType().Name, File.ReadAllText(b) }; File.Delete(a); File.Delete(b); return r; } });
        Case("fs.file.move.overwrite", () => { var a = Tmp(".txt"); var b = Tmp(".txt"); File.WriteAllText(a, "1"); File.WriteAllText(b, "2"); try { File.Move(a, b); return "no throw"; } catch (IOException e) { File.Delete(a); File.Delete(b); return e.GetType().Name; } });
        Case("fs.file.replace", () => { var a = Tmp(".txt"); var b = Tmp(".txt"); var c = Tmp(".bak"); File.WriteAllText(a, "new"); File.WriteAllText(b, "old"); File.Replace(a, b, c); var r = new object[] { File.ReadAllText(b), File.ReadAllText(c), File.Exists(a) }; File.Delete(b); File.Delete(c); return r; });
        Case("fs.file.openwrite.truncate", () => { var f = Tmp(".txt"); File.WriteAllText(f, "123456"); using (var s = File.OpenWrite(f)) s.Write(new byte[] { 65 }, 0, 1); var r = File.ReadAllText(f); File.Delete(f); return r; });
        Case("fs.file.append", () => { var f = Tmp(".txt"); File.WriteAllText(f, "a"); File.AppendAllText(f, "b"); File.AppendAllLines(f, new[] { "c" }); var r = File.ReadAllText(f); File.Delete(f); return r; });
        Case("fs.file.large.seek", () => { var f = Tmp(".bin"); using (var s = new FileStream(f, FileMode.Create)) { s.Seek(2200000000L, SeekOrigin.Begin); s.WriteByte(1); } var l = new FileInfo(f).Length; File.Delete(f); return l; });
        Case("fs.file.setlength", () => { var f = Tmp(".bin"); using (var s = new FileStream(f, FileMode.Create)) { s.SetLength(1000); s.SetLength(10); return new object[] { s.Length, s.Position }; } });
        Case("fs.file.filestream.share", () => { var f = Tmp(".bin"); using (var a = new FileStream(f, FileMode.Create, FileAccess.Write, FileShare.Read)) { try { using (var b = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read)) return "ok"; } catch (IOException e) { return e.GetType().Name; } } });
        Case("fs.file.filestream.async", () => { var f = Tmp(".bin"); using (var s = new FileStream(f, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 4096, true)) { s.WriteAsync(new byte[] { 1, 2, 3 }, 0, 3).Wait(); s.Position = 0; var b = new byte[3]; var n = s.ReadAsync(b, 0, 3).Result; return new object[] { n, b, s.IsAsync }; } });
        Case("fs.file.filestream.lock", () => { var f = Tmp(".bin"); File.WriteAllBytes(f, new byte[100]); using (var a = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite)) using (var b = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite)) { a.Lock(0, 50); try { b.Position = 10; b.ReadByte(); return "read ok"; } catch (IOException e) { return e.GetType().Name; } finally { a.Unlock(0, 50); } } });
        Case("fs.file.filestream.flush.disk", () => { var f = Tmp(".bin"); using (var s = new FileStream(f, FileMode.Create)) { s.WriteByte(1); s.Flush(true); return new FileInfo(f).Length; } });
        Case("fs.file.filestream.deleteonclose", () => { var f = Tmp(".bin"); using (new FileStream(f, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose)) { } return File.Exists(f); });
        Case("fs.file.filestream.invalid.name", () => new FileStream(@"C:\a|b", FileMode.Create));
        Case("fs.file.filestream.reserved.name", () => { try { using (var s = new FileStream("NUL", FileMode.Open)) return s.CanWrite; } catch (Exception e) { return e.GetType().Name; } });
        Case("fs.file.filestream.directory", () => new FileStream(Environment.SystemDirectory, FileMode.Open));
        Case("fs.file.filestream.com", () => { try { new FileStream("COM1", FileMode.Open).Dispose(); return "opened"; } catch (Exception e) { return e.GetType().Name; } });
        Case("fs.file.exists.dir", () => File.Exists(Environment.SystemDirectory));
        Case("fs.dir.exists.file", () => Directory.Exists(Path.Combine(Environment.SystemDirectory, "kernel32.dll")));
        Case("fs.file.exists.invalid", () => new[] { File.Exists(null), File.Exists(""), File.Exists("a|b"), File.Exists(new string('x', 300)) });
        Case("fs.fileinfo.props", () => { var f = Tmp(".txt"); File.WriteAllText(f, "abc"); var i = new FileInfo(f); var r = new object[] { i.Length, i.Extension, i.IsReadOnly, i.Directory.Exists, i.Exists, i.Attributes }; File.Delete(f); return r; });
        Case("fs.fileinfo.length.missing", () => new FileInfo(Tmp(".nope")).Length);
        Case("fs.fileinfo.refresh", () => { var f = Tmp(".txt"); var i = new FileInfo(f); var a = i.Exists; File.WriteAllText(f, "x"); var b = i.Exists; i.Refresh(); var c = i.Exists; File.Delete(f); return new[] { a, b, c }; });
        Case("fs.fileinfo.moveto", () => { var f = Tmp(".txt"); File.WriteAllText(f, "abc"); var i = new FileInfo(f); i.MoveTo(f + "2"); var r = new object[] { i.FullName.EndsWith("2"), i.Exists }; File.Delete(f + "2"); return r; });
        Case("fs.dirinfo.props", () => { var d = Tmp(""); Directory.CreateDirectory(d); var i = new DirectoryInfo(d); var r = new object[] { i.Exists, i.Parent.FullName == Path.GetTempPath().TrimEnd('\\'), i.Root.FullName.Length, i.Attributes }; Directory.Delete(d); return r; });
        Case("fs.dirinfo.getfiles.sorted", () => { var d = Tmp(""); Directory.CreateDirectory(d); foreach (var n in new[] { "z", "a", "m" }) File.WriteAllText(Path.Combine(d, n), "x"); var r = new DirectoryInfo(d).GetFiles().Select(f => f.Name).ToArray(); Directory.Delete(d, true); return r; });
        Case("fs.filesystemwatcher.created", () =>
        {
            var d = Tmp(""); Directory.CreateDirectory(d); var ev = new ManualResetEvent(false); string name = null;
            using (var w = new FileSystemWatcher(d)) { w.Created += (s, e) => { name = e.Name; ev.Set(); }; w.EnableRaisingEvents = true; File.WriteAllText(Path.Combine(d, "w.txt"), "x"); var ok = ev.WaitOne(5000); Thread.Sleep(50); w.EnableRaisingEvents = false; Directory.Delete(d, true); return new object[] { ok, name }; }
        });
        Case("fs.filesystemwatcher.changed.rename", () =>
        {
            var d = Tmp(""); Directory.CreateDirectory(d); var f = Path.Combine(d, "a.txt"); File.WriteAllText(f, "x"); var ev = new ManualResetEvent(false); string oldn = null, newn = null;
            using (var w = new FileSystemWatcher(d)) { w.Renamed += (s, e) => { oldn = e.OldName; newn = e.Name; ev.Set(); }; w.EnableRaisingEvents = true; File.Move(f, Path.Combine(d, "b.txt")); var ok = ev.WaitOne(5000); w.EnableRaisingEvents = false; Directory.Delete(d, true); return new object[] { ok, oldn, newn }; }
        });
        Case("fs.filesystemwatcher.subdirs.filter", () =>
        {
            var d = Tmp(""); Directory.CreateDirectory(Path.Combine(d, "sub")); var ev = new ManualResetEvent(false); var got = new List<string>();
            using (var w = new FileSystemWatcher(d, "*.log") { IncludeSubdirectories = true }) { w.Created += (s, e) => { lock (got) got.Add(e.Name); ev.Set(); }; w.EnableRaisingEvents = true; File.WriteAllText(Path.Combine(d, "sub", "x.txt"), "x"); File.WriteAllText(Path.Combine(d, "sub", "x.log"), "x"); ev.WaitOne(5000); Thread.Sleep(200); w.EnableRaisingEvents = false; Directory.Delete(d, true); lock (got) return got.ToArray(); }
        });
        Case("fs.filesystemwatcher.missing.dir", () => new FileSystemWatcher(Tmp("")));
        Case("fs.symlink.hardlink", () => { var f = Tmp(".txt"); File.WriteAllText(f, "x"); var ok = CreateHardLink(f + ".lnk", f, IntPtr.Zero); var r = new object[] { ok, ok && File.ReadAllText(f + ".lnk") == "x" }; File.Delete(f); if (ok) File.Delete(f + ".lnk"); return r; });
        Case("fs.symlink.junction.attributes", () => { var d = Tmp(""); Directory.CreateDirectory(d); var a = File.GetAttributes(d); Directory.Delete(d); return a; });
        Case("fs.streams.ads", () => { var f = Tmp(".txt"); File.WriteAllText(f, "main"); try { File.WriteAllText(f + ":ads", "alt"); var r = new object[] { File.ReadAllText(f + ":ads"), File.ReadAllText(f) }; File.Delete(f); return r; } catch (Exception e) { File.Delete(f); return e.GetType().Name; } });
        Case("fs.case.insensitive", () => { var f = Tmp(".txt"); File.WriteAllText(f, "x"); var r = File.Exists(f.ToUpperInvariant()); File.Delete(f); return r; });
        Case("fs.trailing.dot.space", () => { var d = Tmp(""); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "a.txt. "), "x"); var r = Directory.GetFiles(d).Select(Path.GetFileName).ToArray(); Directory.Delete(d, true); return r; });
        Case("fs.shortpath.8dot3", () => { var d = Tmp(""); Directory.CreateDirectory(d); var f = Path.Combine(d, "a long file name.txt"); File.WriteAllText(f, "x"); var sb = new StringBuilder(260); var n = GetShortPathName(f, sb, 260); var r = n > 0 ? Path.GetFileName(sb.ToString()).Contains("~") : (object)"unsupported"; Directory.Delete(d, true); return r; });
        Case("fs.longpath.windows", () => { var d = Tmp(""); Directory.CreateDirectory(d); var p = d; for (int i = 0; i < 6; i++) p = Path.Combine(p, new string('d', 60)); try { Directory.CreateDirectory(p); var e = Directory.Exists(p); Directory.Delete(d, true); return e; } catch (Exception e) { try { Directory.Delete(@"\\?\" + d, true); } catch { } return e.GetType().Name; } });
        Case("fs.temp.path", () => Path.GetTempPath().EndsWith("\\"));
        Case("fs.known.folder.desktop.exists", () => Directory.Exists(Environment.GetFolderPath(Environment.SpecialFolder.Desktop)));
        Case("fs.mmap.roundtrip", () => { var f = Tmp(".bin"); File.WriteAllBytes(f, new byte[4096]); using (var m = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateFromFile(f, FileMode.Open)) using (var v = m.CreateViewAccessor()) { v.Write(0, 0x12345678); var r = v.ReadInt32(0); v.Dispose(); m.Dispose(); File.Delete(f); return r; } });
        Case("fs.mmap.named", () => { var n = "difftest-sys-" + Guid.NewGuid().ToString("N"); using (var a = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(n, 4096)) { using (var v = a.CreateViewAccessor()) v.Write(0, 77); using (var b = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(n)) using (var w = b.CreateViewAccessor()) return w.ReadInt32(0); } });
        Case("fs.pipe.named.roundtrip", () =>
        {
            var n = "difftest-sys-" + Guid.NewGuid().ToString("N"); string got = null;
            using (var srv = new NamedPipeServerStream(n, PipeDirection.InOut))
            {
                var t = new Thread(() => { srv.WaitForConnection(); var r = new StreamReader(srv); got = r.ReadLine(); var w = new StreamWriter(srv) { AutoFlush = true }; w.WriteLine("pong"); }); t.Start();
                using (var cli = new NamedPipeClientStream(".", n, PipeDirection.InOut)) { cli.Connect(5000); var w = new StreamWriter(cli) { AutoFlush = true }; w.WriteLine("ping"); var resp = new StreamReader(cli).ReadLine(); t.Join(); return new object[] { got, resp, cli.IsConnected }; }
            }
        });
        Case("fs.pipe.named.missing", () => { using (var c = new NamedPipeClientStream(".", "difftest-sys-missing", PipeDirection.In)) { c.Connect(300); return "connected"; } });
        Case("fs.pipe.anonymous", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.ClientSafePipeHandle)) { s.WriteByte(9); s.WaitForPipeDrain(); return c.ReadByte(); } });
        Case("fs.pipe.message.mode", () => { var n = "difftest-sys-" + Guid.NewGuid().ToString("N"); using (var srv = new NamedPipeServerStream(n, PipeDirection.InOut, 1, PipeTransmissionMode.Message)) return srv.TransmissionMode; });

        // compression and crypto
        Case("zip.gzip.roundtrip", () => { var ms = new MemoryStream(); using (var g = new GZipStream(ms, CompressionMode.Compress, true)) { var b = Encoding.UTF8.GetBytes(new string('a', 1000)); g.Write(b, 0, b.Length); } var c = ms.ToArray(); ms.Position = 0; using (var g = new GZipStream(ms, CompressionMode.Decompress)) return new object[] { c.Length < 100, new StreamReader(g).ReadToEnd().Length }; });
        Case("zip.gzip.header", () => { var ms = new MemoryStream(); using (var g = new GZipStream(ms, CompressionMode.Compress, true)) g.WriteByte(1); return ms.ToArray().Take(4).ToArray(); });
        Case("zip.deflate.bytes", () => { var ms = new MemoryStream(); using (var g = new DeflateStream(ms, CompressionMode.Compress, true)) { var b = Encoding.ASCII.GetBytes("hello hello hello hello"); g.Write(b, 0, b.Length); } return ms.ToArray(); });
        Case("zip.gzip.invalid", () => { using (var g = new GZipStream(new MemoryStream(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }), CompressionMode.Decompress)) return g.ReadByte(); });
        Case("zip.archive.create.read", () => { var ms = new MemoryStream(); using (var a = new ZipArchive(ms, ZipArchiveMode.Create, true)) { var e = a.CreateEntry("d/x.txt"); using (var w = new StreamWriter(e.Open())) w.Write("hello"); } ms.Position = 0; using (var a = new ZipArchive(ms)) return a.Entries.Select(e => e.FullName + ":" + e.Length + ":" + new StreamReader(e.Open()).ReadToEnd()).ToArray(); });
        Case("zip.archive.entry.names.unicode", () => { var ms = new MemoryStream(); using (var a = new ZipArchive(ms, ZipArchiveMode.Create, true)) a.CreateEntry("zażółć.txt"); ms.Position = 0; using (var a = new ZipArchive(ms)) return a.Entries[0].Name; });
        Case("crypto.md5", () => BitConverter.ToString(MD5.Create().ComputeHash(Encoding.ASCII.GetBytes("abc"))));
        Case("crypto.sha256.managed", () => BitConverter.ToString(new SHA256Managed().ComputeHash(Encoding.ASCII.GetBytes("abc"))));
        Case("crypto.sha512.csp", () => BitConverter.ToString(new SHA512CryptoServiceProvider().ComputeHash(Encoding.ASCII.GetBytes("abc"))).Substring(0, 20));
        Case("crypto.hmac", () => BitConverter.ToString(new HMACSHA256(new byte[] { 1, 2, 3 }).ComputeHash(new byte[] { 4, 5 })));
        Case("crypto.aes.cbc", () => { using (var a = Aes.Create()) { a.Key = new byte[16]; a.IV = new byte[16]; a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7; return BitConverter.ToString(a.CreateEncryptor().TransformFinalBlock(Encoding.ASCII.GetBytes("hello"), 0, 5)); } });
        Case("crypto.aes.cng", () => { using (var a = new AesCng()) { return a.KeySize; } });
        Case("crypto.aes.ecb.nopadding.bad", () => { using (var a = Aes.Create()) { a.Key = new byte[16]; a.Mode = CipherMode.ECB; a.Padding = PaddingMode.None; return a.CreateEncryptor().TransformFinalBlock(new byte[5], 0, 5); } });
        Case("crypto.aes.decrypt.badpadding", () => { using (var a = Aes.Create()) { a.Key = new byte[16]; a.IV = new byte[16]; return a.CreateDecryptor().TransformFinalBlock(new byte[16], 0, 16); } });
        Case("crypto.des.weak", () => { using (var d = DES.Create()) { try { d.Key = new byte[8]; return "no throw"; } catch (Exception e) { return e.GetType().Name; } } });
        Case("crypto.tripledes", () => { using (var d = TripleDES.Create()) { d.Key = Enumerable.Range(1, 24).Select(i => (byte)i).ToArray(); d.IV = new byte[8]; return BitConverter.ToString(d.CreateEncryptor().TransformFinalBlock(new byte[] { 1, 2, 3 }, 0, 3)); } });
        Case("crypto.rc2", () => { using (var d = RC2.Create()) { d.Key = new byte[16]; d.IV = new byte[8]; return BitConverter.ToString(d.CreateEncryptor().TransformFinalBlock(new byte[] { 1 }, 0, 1)); } });
        Case("crypto.rsa.keysize", () => { using (var r = new RSACryptoServiceProvider(1024)) return new object[] { r.KeySize, r.ToXmlString(false).StartsWith("<RSAKeyValue>"), r.PublicOnly }; });
        Case("crypto.rsa.encrypt.oaep", () => { using (var r = new RSACryptoServiceProvider(2048)) { var c = r.Encrypt(new byte[] { 1, 2, 3 }, true); return new object[] { c.Length, r.Decrypt(c, true) }; } });
        Case("crypto.rsa.sign.sha256", () => { using (var r = new RSACryptoServiceProvider(2048)) { var s = r.SignData(new byte[] { 1 }, "SHA256"); return new object[] { s.Length, r.VerifyData(new byte[] { 1 }, "SHA256", s), r.VerifyData(new byte[] { 2 }, "SHA256", s) }; } });
        Case("crypto.rsa.import.params", () => { using (var a = new RSACryptoServiceProvider(1024)) using (var b = new RSACryptoServiceProvider()) { b.ImportParameters(a.ExportParameters(true)); return a.ToXmlString(true) == b.ToXmlString(true); } });
        Case("crypto.rsa.persisted.key", () => { var cp = new CspParameters { KeyContainerName = "difftest-" + Guid.NewGuid().ToString("N"), Flags = CspProviderFlags.UseMachineKeyStore }; try { using (var r = new RSACryptoServiceProvider(1024, cp)) { r.PersistKeyInCsp = false; return r.CspKeyContainerInfo.Exportable; } } catch (Exception e) { return e.GetType().Name; } });
        Case("crypto.dsa.sign", () => { using (var d = new DSACryptoServiceProvider(1024)) { var s = d.SignData(new byte[] { 1, 2 }); return new object[] { s.Length, d.VerifyData(new byte[] { 1, 2 }, s) }; } });
        Case("crypto.ecdsa.p256", () => { using (var e = new ECDsaCng(256)) { var s = e.SignData(new byte[] { 1 }); return new object[] { s.Length, e.VerifyData(new byte[] { 1 }, s) }; } });
        Case("crypto.ecdh.p256", () => { using (var a = new ECDiffieHellmanCng(256)) using (var b = new ECDiffieHellmanCng(256)) return a.DeriveKeyMaterial(b.PublicKey).SequenceEqual(b.DeriveKeyMaterial(a.PublicKey)); });
        Case("crypto.rng.bytes", () => { var b = new byte[16]; new RNGCryptoServiceProvider().GetBytes(b); return b.Any(x => x != 0); });
        Case("crypto.rng.nonzero", () => { var b = new byte[64]; new RNGCryptoServiceProvider().GetNonZeroBytes(b); return b.All(x => x != 0); });
        Case("crypto.pbkdf2", () => BitConverter.ToString(new Rfc2898DeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, 1000).GetBytes(16)));
        Case("crypto.pbkdf2.sha256", () => BitConverter.ToString(new Rfc2898DeriveBytes("pw", new byte[8], 10, HashAlgorithmName.SHA256).GetBytes(8)));
        Case("crypto.pbkdf1", () => BitConverter.ToString(new PasswordDeriveBytes("pw", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }).GetBytes(8)));
        Case("crypto.protecteddata.user", () => { var d = ProtectedData.Protect(new byte[] { 1, 2, 3 }, new byte[] { 9 }, DataProtectionScope.CurrentUser); return new object[] { d.Length > 3, ProtectedData.Unprotect(d, new byte[] { 9 }, DataProtectionScope.CurrentUser) }; });
        Case("crypto.protecteddata.wrongentropy", () => { var d = ProtectedData.Protect(new byte[] { 1 }, new byte[] { 9 }, DataProtectionScope.CurrentUser); return ProtectedData.Unprotect(d, new byte[] { 8 }, DataProtectionScope.CurrentUser); });
        Case("crypto.protecteddata.machine", () => ProtectedData.Unprotect(ProtectedData.Protect(new byte[] { 1 }, null, DataProtectionScope.LocalMachine), null, DataProtectionScope.LocalMachine));
        Case("crypto.cryptoconfig.names", () => new[] { "SHA1", "SHA256", "MD5", "RSA", "AES", "HMACSHA1", "System.Security.Cryptography.SHA384", "RIPEMD160", "DSA" }.Select(n => { var o = CryptoConfig.CreateFromName(n); return o == null ? "null" : o.GetType().Name; }).ToArray());
        Case("crypto.cryptoconfig.oid", () => new[] { "SHA1", "SHA256", "MD5", "SHA512" }.Select(n => CryptoConfig.MapNameToOID(n)).ToArray());
        Case("crypto.hashalgorithm.create.default", () => HashAlgorithm.Create().GetType().Name);
        Case("crypto.symmetric.create.default", () => SymmetricAlgorithm.Create().GetType().Name);
        Case("crypto.asymmetric.create.default", () => AsymmetricAlgorithm.Create().GetType().Name);
        Case("crypto.cng.sha", () => BitConverter.ToString(new SHA256Cng().ComputeHash(new byte[] { 1 })).Substring(0, 11));
        Case("crypto.cng.key.create", () => { var n = "difftest" + Guid.NewGuid().ToString("N"); try { using (var k = CngKey.Create(CngAlgorithm.Rsa, n)) return k.Algorithm.Algorithm; } finally { try { CngKey.Open(n).Delete(); } catch { } } });
        Case("crypto.cng.provider", () => CngProvider.MicrosoftSoftwareKeyStorageProvider.Provider);
        Case("crypto.fips.flag", () => CryptoConfig.AllowOnlyFipsAlgorithms);
        Case("crypto.stream.cryptostream", () => { using (var a = Aes.Create()) { a.Key = new byte[16]; a.IV = new byte[16]; var ms = new MemoryStream(); using (var cs = new CryptoStream(ms, a.CreateEncryptor(), CryptoStreamMode.Write)) cs.Write(new byte[20], 0, 20); return ms.ToArray().Length; } });
        Case("crypto.cryptostream.no.final", () => { using (var a = Aes.Create()) { a.Key = new byte[16]; a.IV = new byte[16]; var ms = new MemoryStream(); var cs = new CryptoStream(ms, a.CreateEncryptor(), CryptoStreamMode.Write); cs.Write(new byte[20], 0, 20); cs.Flush(); return ms.Length; } });
        Case("crypto.xml.signedxml", () =>
        {
            var d = new XmlDocument { PreserveWhitespace = true }; d.LoadXml("<a><b>x</b></a>");
            using (var rsa = new RSACryptoServiceProvider(1024))
            {
                var s = new System.Security.Cryptography.Xml.SignedXml(d) { SigningKey = rsa }; var r = new System.Security.Cryptography.Xml.Reference(""); r.AddTransform(new System.Security.Cryptography.Xml.XmlDsigEnvelopedSignatureTransform()); s.AddReference(r); s.ComputeSignature();
                d.DocumentElement.AppendChild(d.ImportNode(s.GetXml(), true));
                var v = new System.Security.Cryptography.Xml.SignedXml(d); v.LoadXml((XmlElement)d.GetElementsByTagName("Signature")[0]); return v.CheckSignature(rsa);
            }
        });

        // serialization
        Case("ser.datacontract.xml", () => { var s = new DataContractSerializer(typeof(Person)); var ms = new MemoryStream(); s.WriteObject(ms, new Person { Name = "A", Age = 3, Born = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc), Tags = new List<string> { "x", "y" } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("ser.datacontract.roundtrip", () => { var s = new DataContractSerializer(typeof(Person)); var ms = new MemoryStream(); s.WriteObject(ms, new Person { Name = "A\u0105", Age = 3, Tags = null }); ms.Position = 0; var p = (Person)s.ReadObject(ms); return new object[] { p.Name, p.Age, p.Tags, p.Born }; });
        Case("ser.datacontract.json", () => { var s = new DataContractJsonSerializer(typeof(Person)); var ms = new MemoryStream(); s.WriteObject(ms, new Person { Name = "A", Age = 3, Born = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc), Tags = new List<string> { "x" } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("ser.datacontract.json.date.local", () => { var s = new DataContractJsonSerializer(typeof(DateTime)); var ms = new MemoryStream(); s.WriteObject(ms, new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Local)); return Encoding.UTF8.GetString(ms.ToArray()).Substring(0, 9); });
        Case("ser.datacontract.json.parse.bad", () => (Person)new DataContractJsonSerializer(typeof(Person)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes("{bad"))));
        Case("ser.datacontract.json.dictionary", () => { var s = new DataContractJsonSerializer(typeof(Dictionary<string, int>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }); var ms = new MemoryStream(); s.WriteObject(ms, new Dictionary<string, int> { { "a", 1 }, { "b", 2 } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("ser.binary.roundtrip", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, new Bin { S = "s", A = new[] { 1, 2 }, D = new Dictionary<string, int> { { "k", 1 } } }); ms.Position = 0; var b = (Bin)f.Deserialize(ms); return new object[] { b.S, b.A, b.D["k"], b.Skip }; });
        Case("ser.binary.size", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, new Bin { S = "s" }); return ms.Length; });
        Case("ser.binary.header", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, 5); return ms.ToArray(); });
        Case("ser.binary.exception", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, new InvalidOperationException("m", new ArgumentException("i"))); ms.Position = 0; var e = (Exception)f.Deserialize(ms); return new object[] { e.GetType().Name, e.Message, e.InnerException.Message }; });
        Case("ser.binary.notserializable", () => { new BinaryFormatter().Serialize(new MemoryStream(), new Thread(() => { })); return "no throw"; });
        Case("ser.binary.datetime.kinds", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, new[] { new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Local) }); ms.Position = 0; return ((DateTime[])f.Deserialize(ms)).Select(d => d.Kind).ToArray(); });
        Case("ser.binary.typeload.missing", () => { var f = new BinaryFormatter(); var ms = new MemoryStream(); f.Serialize(ms, new Bin()); var b = ms.ToArray(); var s = Encoding.ASCII.GetString(b).Replace("Sys+Bin", "Sys+Bix"); return f.Deserialize(new MemoryStream(Encoding.ASCII.GetBytes(s))); });
        Case("ser.soap.available", () => typeof(System.Runtime.Serialization.Formatters.Soap.SoapFormatter).FullName);
        Case("ser.xml.serializer", () => { var x = new XmlSerializer(typeof(Xml1)); var sw = new StringWriter(); x.Serialize(sw, new Xml1 { Name = "n", Nums = new[] { 1, 2 }, Flag = true, When = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc) }); return sw.ToString(); });
        Case("ser.xml.roundtrip", () => { var x = new XmlSerializer(typeof(Xml1)); var sw = new StringWriter(); x.Serialize(sw, new Xml1 { Name = "n<>&", Nums = new[] { 1 } }); var o = (Xml1)x.Deserialize(new StringReader(sw.ToString())); return new object[] { o.Name, o.Nums, o.Flag }; });
        Case("ser.xml.deserialize.bad", () => new XmlSerializer(typeof(Xml1)).Deserialize(new StringReader("<Xml1><Nums><int>x</int></Nums></Xml1>")));
        Case("ser.xml.unknown.element.event", () => { var x = new XmlSerializer(typeof(Xml1)); int n = 0; x.UnknownElement += (s, e) => n++; x.Deserialize(new StringReader("<Xml1><Zzz/><Name>a</Name></Xml1>")); return n; });
        Case("ser.xml.generic.list", () => { var x = new XmlSerializer(typeof(List<int>)); var sw = new StringWriter(); x.Serialize(sw, new List<int> { 1, 2 }); return sw.ToString(); });
        Case("ser.xml.interface.fail", () => new XmlSerializer(typeof(IDisposable)));
        Case("ser.xml.override.attrs", () => { var o = new XmlAttributeOverrides(); var a = new XmlAttributes { XmlIgnore = true }; o.Add(typeof(Xml1), "Name", a); var x = new XmlSerializer(typeof(Xml1), o); var sw = new StringWriter(); x.Serialize(sw, new Xml1 { Name = "n" }); return sw.ToString().Contains("<Name>"); });
        Case("ser.xml.fromtypes.assembly", () => XmlSerializer.FromTypes(new[] { typeof(Xml1), typeof(Person) }).Length);
        Case("ser.xml.mapping", () => { var m = new SoapReflectionImporter().ImportTypeMapping(typeof(Xml1)); return m.ElementName; });
        Case("ser.xmlreader.settings.dtd", () => { var s = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }; try { XmlReader.Create(new StringReader("<!DOCTYPE a [<!ENTITY e 'x'>]><a>&e;</a>"), s).Read(); return "ok"; } catch (XmlException) { return "XmlException"; } });
        Case("ser.xmlreader.xxe.resolver", () => { var s = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null }; var r = XmlReader.Create(new StringReader("<!DOCTYPE a [<!ENTITY e SYSTEM \"file:///C:/Windows/win.ini\">]><a>&e;</a>"), s); try { while (r.Read()) { } return "read"; } catch (Exception e) { return e.GetType().Name; } });
        Case("ser.xmldocument.default.resolver", () => { var d = new XmlDocument(); d.XmlResolver = null; d.LoadXml("<!DOCTYPE a [<!ENTITY e 'x'>]><a>&e;</a>"); return d.DocumentElement.InnerText; });
        Case("ser.xmlwriter.indent.newline", () => { var sb = new StringBuilder(); using (var w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = false })) { w.WriteStartElement("a"); w.WriteElementString("b", "c"); w.WriteEndElement(); } return sb.ToString(); });
        Case("ser.xmlwriter.encoding.decl", () => { var ms = new MemoryStream(); using (var w = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = Encoding.GetEncoding(1250) })) { w.WriteStartElement("a"); w.WriteString("\u0105"); w.WriteEndElement(); } return new object[] { Encoding.GetEncoding(1250).GetString(ms.ToArray()), ms.ToArray().Length }; });
        Case("ser.xslt.transform", () => { var x = new System.Xml.Xsl.XslCompiledTransform(); x.Load(XmlReader.Create(new StringReader("<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform'><xsl:output method='text'/><xsl:template match='/'><xsl:value-of select='count(//i)'/>:<xsl:value-of select='sum(//i)'/></xsl:template></xsl:stylesheet>"))); var sw = new StringWriter(); x.Transform(XmlReader.Create(new StringReader("<r><i>1</i><i>2</i></r>")), null, sw); return sw.ToString(); });
        Case("ser.xslt.script.msxsl", () => { var x = new System.Xml.Xsl.XslCompiledTransform(); try { x.Load(XmlReader.Create(new StringReader("<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform' xmlns:ms='urn:schemas-microsoft-com:xslt' xmlns:u='urn:u'><ms:script language='C#' implements-prefix='u'>public string F() { return \"z\"; }</ms:script><xsl:output method='text'/><xsl:template match='/'><xsl:value-of select='u:F()'/></xsl:template></xsl:stylesheet>")), new System.Xml.Xsl.XsltSettings(false, true), null); var sw = new StringWriter(); x.Transform(XmlReader.Create(new StringReader("<r/>")), null, sw); return sw.ToString(); } catch (Exception e) { return e.GetType().Name; } });
        Case("ser.xpath.eval", () => { var d = new System.Xml.XPath.XPathDocument(new StringReader("<r><i v='1'/><i v='2.5'/></r>")); var n = d.CreateNavigator(); return new object[] { n.Evaluate("sum(//i/@v)"), n.Evaluate("count(//i)"), n.Evaluate("string(//i[2]/@v)"), n.Evaluate("1 div 3"), n.Evaluate("number('x')") }; });
        Case("ser.linq.xml.parse.save", () => { var x = System.Xml.Linq.XDocument.Parse("<a x='1'><b>t</b></a>"); return new object[] { x.ToString(System.Xml.Linq.SaveOptions.DisableFormatting), x.Declaration == null, x.Root.Attribute("x").Value }; });
        Case("ser.linq.xml.declaration", () => { var x = new System.Xml.Linq.XDocument(new System.Xml.Linq.XDeclaration("1.0", "utf-16", "yes"), new System.Xml.Linq.XElement("a")); var sw = new StringWriter(); x.Save(sw); return sw.ToString(); });
        Case("ser.convert.base64", () => new object[] { Convert.ToBase64String(new byte[] { 1, 2, 3, 4 }, Base64FormattingOptions.InsertLineBreaks), Convert.ToBase64String(new byte[100], Base64FormattingOptions.InsertLineBreaks).Split('\n').Length, Convert.FromBase64String("AQID"), Convert.ToBase64String(new byte[0]) });
        Case("ser.convert.base64.invalid", () => Convert.FromBase64String("A"));
        Case("ser.convert.base64.whitespace", () => Convert.FromBase64String(" AQ ID \r\n"));
        Case("ser.uri.escape", () => new object[] { Uri.EscapeDataString("a b/\u0105&=+"), Uri.EscapeUriString("a b/\u0105&=+"), Uri.UnescapeDataString("%C4%85%20%2B"), new Uri("http://h/a%20b/\u0105?q=1#f").AbsoluteUri, new Uri("http://h/a b").LocalPath, new Uri(@"C:\a b\c.txt").AbsoluteUri, new Uri("file://server/share/a").LocalPath });
        Case("ser.uri.dotsegments", () => new object[] { new Uri("http://h/a/../b/./c").AbsolutePath, new Uri("http://h/a/%2e%2e/b").AbsolutePath, new Uri(new Uri("http://h/a/b"), "../c?x").ToString(), new Uri("HTTP://H:80/").ToString(), new Uri("http://h:8080").Port, new Uri("http://[::1]:5/").Host, new Uri("mailto:a@b.c").UserInfo });
        Case("ser.uri.unc.trailing", () => new object[] { new Uri(@"\\server\share\f").IsUnc, new Uri(@"\\server\share\f").Host, new Uri("file:///C:/a/b").IsFile, new Uri("http://h/a").Segments.Length });
        Case("ser.uri.tryCreate", () => { Uri u; return new object[] { Uri.TryCreate("a/b", UriKind.Relative, out u), Uri.TryCreate("a/b", UriKind.Absolute, out u), Uri.TryCreate("http://", UriKind.Absolute, out u), Uri.IsWellFormedUriString("http://h/a b", UriKind.Absolute) }; });
        Case("ser.uri.idn", () => new object[] { new Uri("http://b\u00fccher.de/").Host, new Uri("http://b\u00fccher.de/").IdnHost, new Uri("http://b\u00fccher.de/").DnsSafeHost });
        Case("ser.uri.userinfo.query", () => { var u = new Uri("http://u:p@h:81/p?a=1&b=2#fr"); return new object[] { u.UserInfo, u.Query, u.Fragment, u.Authority, u.GetLeftPart(UriPartial.Authority), u.PathAndQuery, u.OriginalString }; });
        Case("ser.uri.compare", () => new object[] { new Uri("http://h/a") == new Uri("HTTP://H/a"), new Uri("http://h/a").Equals(new Uri("http://h/a/")), new Uri("http://h/a").IsBaseOf(new Uri("http://h/a/b")), new Uri("http://h/a/b").MakeRelativeUri(new Uri("http://h/c")).ToString() });
        Case("ser.webutility.html", () => new object[] { WebUtility.HtmlEncode("<a href=\"x\">&'\u00e9</a>"), WebUtility.HtmlDecode("&lt;&amp;&#233;&eacute;&nbsp;"), WebUtility.UrlEncode("a b&\u0105~*'()"), WebUtility.UrlDecode("a+b%20c%u0105") });
        Case("ser.httputility.parse", () => { var q = System.Web.HttpUtility.ParseQueryString("a=1&b=2&a=3&c"); return new object[] { q["a"], q.GetValues("a").Length, q["c"], q.AllKeys }; });

        // networking: HTTP stack against a local listener
        Case("http.client.get", () => WithServer(c => { c.Response.StatusCode = 200; c.Response.ContentType = "text/plain"; Write(c, "hi"); }, url => { using (var h = new HttpClient()) { var r = h.GetAsync(url).Result; return new object[] { (int)r.StatusCode, r.Content.Headers.ContentType.ToString(), r.Content.ReadAsStringAsync().Result, r.Version.ToString() }; } }));
        Case("http.client.post.form", () => WithServer(c => { var body = new StreamReader(c.Request.InputStream).ReadToEnd(); Write(c, c.Request.HttpMethod + "|" + c.Request.ContentType + "|" + body); }, url => { using (var h = new HttpClient()) return h.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string> { { "a", "1 2" }, { "b", "\u0105" } })).Result.Content.ReadAsStringAsync().Result; }));
        Case("http.client.headers.sent", () => WithServer(c => { Write(c, string.Join(";", new[] { "User-Agent", "Accept", "Host", "Connection", "X-A", "Accept-Encoding", "Expect" }.Select(h => h + "=" + c.Request.Headers[h]))); }, url => { using (var h = new HttpClient()) { h.DefaultRequestHeaders.Add("X-A", "v"); h.DefaultRequestHeaders.UserAgent.ParseAdd("difftest/1"); return h.GetStringAsync(url).Result.Replace(url.Split('/')[2], "HOST"); } }));
        Case("http.client.404", () => WithServer(c => { c.Response.StatusCode = 404; Write(c, "no"); }, url => { using (var h = new HttpClient()) { var r = h.GetAsync(url).Result; try { r.EnsureSuccessStatusCode(); return "ok"; } catch (HttpRequestException e) { return new object[] { (int)r.StatusCode, r.ReasonPhrase, e.Message }; } } }));
        Case("http.client.timeout", () => WithServer(c => { Thread.Sleep(2000); try { Write(c, "late"); } catch { } }, url => { using (var h = new HttpClient { Timeout = TimeSpan.FromMilliseconds(300) }) { try { return h.GetStringAsync(url).Result; } catch (AggregateException e) { return e.InnerException.GetType().Name; } } }));
        Case("http.client.refused", () => { using (var h = new HttpClient()) { try { return h.GetStringAsync("http://127.0.0.1:1/").Result; } catch (AggregateException e) { return new object[] { e.InnerException.GetType().Name, e.InnerException.InnerException == null ? "-" : e.InnerException.InnerException.GetType().Name, e.InnerException.Message }; } } });
        Case("http.client.invalid.host", () => { using (var h = new HttpClient()) { try { return h.GetStringAsync("http://no-such-host.invalid/").Result; } catch (AggregateException e) { return new object[] { e.InnerException.GetType().Name, e.InnerException.InnerException == null ? "-" : e.InnerException.InnerException.GetType().Name, e.InnerException.Message }; } } });
        Case("http.client.redirect", () => { int n = 0; return WithServer(c => { if (c.Request.Url.AbsolutePath == "/") { c.Response.StatusCode = 302; c.Response.RedirectLocation = "/t"; c.Response.Close(); } else Write(c, "target"); }, url => { using (var h = new HttpClient()) { var r = h.GetAsync(url).Result; return new object[] { r.Content.ReadAsStringAsync().Result, r.RequestMessage.RequestUri.AbsolutePath }; } }, 2); });
        Case("http.client.redirect.disabled", () => WithServer(c => { c.Response.StatusCode = 301; c.Response.RedirectLocation = "/t"; c.Response.Close(); }, url => { using (var h = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })) { var r = h.GetAsync(url).Result; return new object[] { (int)r.StatusCode, r.Headers.Location.ToString() }; } }));
        Case("http.client.gzip", () => WithServer(c => { c.Response.AddHeader("Content-Encoding", "gzip"); using (var g = new GZipStream(c.Response.OutputStream, CompressionMode.Compress)) { var b = Encoding.UTF8.GetBytes("zipped"); g.Write(b, 0, b.Length); } c.Response.Close(); }, url => { using (var h = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip })) return h.GetStringAsync(url).Result; }));
        Case("http.client.chunked", () => WithServer(c => { c.Response.SendChunked = true; Write(c, "chunk"); }, url => { using (var h = new HttpClient()) { var r = h.GetAsync(url).Result; return new object[] { r.Content.ReadAsStringAsync().Result, r.Headers.TransferEncodingChunked, r.Content.Headers.ContentLength }; } }));
        Case("http.client.cookies", () => WithServer(c => { if (c.Request.Cookies["a"] == null) { c.Response.AppendCookie(new Cookie("a", "1")); Write(c, "set"); } else Write(c, "got " + c.Request.Cookies["a"].Value); }, url => { using (var h = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() })) return new[] { h.GetStringAsync(url).Result, h.GetStringAsync(url).Result }; }, 2));
        Case("http.client.basicauth", () => WithServer(c => { Write(c, c.Request.Headers["Authorization"]); }, url => { using (var h = new HttpClient(new HttpClientHandler { Credentials = new NetworkCredential("u", "p"), PreAuthenticate = true })) { return h.GetStringAsync(url).Result; } }));
        Case("http.client.proxy.none", () => WithServer(c => Write(c, "direct"), url => { using (var h = new HttpClient(new HttpClientHandler { UseProxy = false })) return h.GetStringAsync(url).Result; }));
        Case("http.client.defaultheaders.accept", () => new HttpClient().DefaultRequestHeaders.Accept.Count);
        Case("http.client.maxresponse", () => new HttpClient().MaxResponseContentBufferSize);
        Case("http.client.cancel", () => WithServer(c => { Thread.Sleep(1500); try { Write(c, "x"); } catch { } }, url => { using (var h = new HttpClient()) { var cts = new CancellationTokenSource(200); try { return h.GetAsync(url, cts.Token).Result.StatusCode.ToString(); } catch (AggregateException e) { return e.InnerException.GetType().Name; } } }));
        Case("http.client.large.body", () => WithServer(c => { var b = new byte[3 * 1024 * 1024]; c.Response.ContentLength64 = b.Length; c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close(); }, url => { using (var h = new HttpClient()) return h.GetByteArrayAsync(url).Result.Length; }));
        Case("http.client.put.stream", () => WithServer(c => { var ms = new MemoryStream(); c.Request.InputStream.CopyTo(ms); Write(c, c.Request.HttpMethod + ms.Length + c.Request.ContentLength64 + c.Request.Headers["Transfer-Encoding"]); }, url => { using (var h = new HttpClient()) return h.PutAsync(url, new StreamContent(new MemoryStream(new byte[1000]))).Result.Content.ReadAsStringAsync().Result; }));
        Case("http.client.multipart", () => WithServer(c => { var ct = c.Request.ContentType; var body = new StreamReader(c.Request.InputStream).ReadToEnd(); Write(c, ct.Substring(0, 19) + "|" + body.Contains("name=f1") + "|" + body.Contains("filename=")); }, url => { using (var h = new HttpClient()) { var m = new MultipartFormDataContent(); m.Add(new StringContent("v"), "f1"); m.Add(new ByteArrayContent(new byte[3]), "f2", "x.bin"); return h.PostAsync(url, m).Result.Content.ReadAsStringAsync().Result; } }));
        Case("http.webrequest.get", () => WithServer(c => { c.Response.AddHeader("X-R", "1"); Write(c, "wr"); }, url => { var r = (HttpWebRequest)WebRequest.Create(url); using (var rs = (HttpWebResponse)r.GetResponse()) return new object[] { rs.StatusCode, rs.Headers["X-R"], new StreamReader(rs.GetResponseStream()).ReadToEnd(), rs.ContentLength, rs.ProtocolVersion.ToString(), rs.Server }; }));
        Case("http.webrequest.404", () => WithServer(c => { c.Response.StatusCode = 404; Write(c, "x"); }, url => { try { ((HttpWebRequest)WebRequest.Create(url)).GetResponse(); return "ok"; } catch (WebException e) { return new object[] { e.Status, ((HttpWebResponse)e.Response).StatusCode, e.Message }; } }));
        Case("http.webrequest.timeout", () => WithServer(c => { Thread.Sleep(1500); try { Write(c, "x"); } catch { } }, url => { var r = (HttpWebRequest)WebRequest.Create(url); r.Timeout = 300; try { r.GetResponse(); return "ok"; } catch (WebException e) { return new object[] { e.Status, e.Message }; } }));
        Case("http.webrequest.refused", () => { try { WebRequest.Create("http://127.0.0.1:1/").GetResponse(); return "ok"; } catch (WebException e) { return new object[] { e.Status, e.Message }; } });
        Case("http.webrequest.dnsfail", () => { try { WebRequest.Create("http://no-such-host.invalid/").GetResponse(); return "ok"; } catch (WebException e) { return new object[] { e.Status, e.Message }; } });
        Case("http.webrequest.post.body", () => WithServer(c => { Write(c, new StreamReader(c.Request.InputStream).ReadToEnd() + c.Request.Headers["Expect"] + c.Request.ContentType); }, url => { var r = (HttpWebRequest)WebRequest.Create(url); r.Method = "POST"; r.ContentType = "text/x"; var b = Encoding.UTF8.GetBytes("body\u0105"); r.ContentLength = b.Length; using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length); return new StreamReader(r.GetResponse().GetResponseStream()).ReadToEnd(); }));
        Case("http.webrequest.keepalive.headers", () => WithServer(c => { Write(c, c.Request.KeepAlive + "|" + c.Request.Headers["Connection"] + "|" + c.Request.ProtocolVersion); }, url => { var r = (HttpWebRequest)WebRequest.Create(url); return new StreamReader(r.GetResponse().GetResponseStream()).ReadToEnd(); }));
        Case("http.webrequest.defaults", () => { var r = (HttpWebRequest)WebRequest.Create("http://h/"); return new object[] { r.Timeout, r.ReadWriteTimeout, r.KeepAlive, r.AllowAutoRedirect, r.MaximumAutomaticRedirections, r.UserAgent, r.Method, r.ProtocolVersion.ToString(), r.AutomaticDecompression, r.Pipelined, r.PreAuthenticate, r.ContentLength, r.SendChunked, r.AllowWriteStreamBuffering, r.MaximumResponseHeadersLength, r.Accept, r.Proxy == null }; });
        Case("http.webrequest.headers.restricted", () => { var r = (HttpWebRequest)WebRequest.Create("http://h/"); try { r.Headers["Host"] = "x"; return "no throw"; } catch (Exception e) { return e.GetType().Name; } });
        Case("http.webrequest.headers.userAgent.set", () => WithServer(c => Write(c, c.Request.UserAgent), url => { var r = (HttpWebRequest)WebRequest.Create(url); r.UserAgent = "ua/1"; return new StreamReader(r.GetResponse().GetResponseStream()).ReadToEnd(); }));
        Case("http.webrequest.async", () => WithServer(c => Write(c, "async"), url => { var r = (HttpWebRequest)WebRequest.Create(url); return new StreamReader(r.GetResponseAsync().Result.GetResponseStream()).ReadToEnd(); }));
        Case("http.webrequest.abort", () => WithServer(c => { Thread.Sleep(1500); try { Write(c, "x"); } catch { } }, url => { var r = (HttpWebRequest)WebRequest.Create(url); var t = Task.Run(() => { try { r.GetResponse(); return "ok"; } catch (WebException e) { return e.Status.ToString(); } }); Thread.Sleep(200); r.Abort(); return t.Result; }));
        Case("http.webrequest.file", () => { var f = Tmp(".txt"); File.WriteAllText(f, "filereq"); var r = WebRequest.Create(new Uri(f).AbsoluteUri); using (var rs = r.GetResponse()) { var t = new StreamReader(rs.GetResponseStream()).ReadToEnd(); File.Delete(f); return new object[] { t, rs.ContentLength, rs.GetType().Name }; } });
        Case("http.webrequest.ftp.create", () => WebRequest.Create("ftp://h/x").GetType().Name);
        Case("http.webrequest.unsupported.scheme", () => WebRequest.Create("gopher://h/"));
        Case("http.webclient.downloadstring", () => WithServer(c => Write(c, "wc\u0105"), url => new WebClient().DownloadString(url)));
        Case("http.webclient.downloadstring.encoding", () => WithServer(c => { c.Response.ContentType = "text/plain; charset=windows-1250"; var b = Encoding.GetEncoding(1250).GetBytes("\u0105"); c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close(); }, url => new WebClient().DownloadString(url)));
        Case("http.webclient.downloadfile", () => WithServer(c => Write(c, "file"), url => { var f = Tmp(".dl"); new WebClient().DownloadFile(url, f); var r = File.ReadAllText(f); File.Delete(f); return r; }));
        Case("http.webclient.uploadstring", () => WithServer(c => Write(c, c.Request.HttpMethod + new StreamReader(c.Request.InputStream).ReadToEnd()), url => new WebClient().UploadString(url, "data")));
        Case("http.webclient.uploadvalues", () => WithServer(c => Write(c, c.Request.ContentType + "|" + new StreamReader(c.Request.InputStream).ReadToEnd()), url => { var v = new System.Collections.Specialized.NameValueCollection { { "a", "1" } }; return Encoding.UTF8.GetString(new WebClient().UploadValues(url, v)); }));
        Case("http.webclient.headers.response", () => WithServer(c => { c.Response.AddHeader("X-W", "1"); Write(c, "x"); }, url => { var w = new WebClient(); w.DownloadString(url); return new object[] { w.ResponseHeaders["X-W"], w.ResponseHeaders.Count > 2 }; }));
        Case("http.webclient.baseaddress", () => WithServer(c => Write(c, c.Request.Url.PathAndQuery), url => new WebClient { BaseAddress = url }.DownloadString("p?q=1")));
        Case("http.webclient.async.completed", () => WithServer(c => Write(c, "ev"), url => { var w = new WebClient(); var ev = new ManualResetEvent(false); string r = null; w.DownloadStringCompleted += (s, e) => { r = e.Result; ev.Set(); }; w.DownloadStringAsync(new Uri(url)); return new object[] { ev.WaitOne(10000), r }; }));
        Case("http.webclient.error", () => { try { new WebClient().DownloadString("http://127.0.0.1:1/"); return "ok"; } catch (WebException e) { return new object[] { e.Status, e.Message }; } });
        Case("http.webclient.encoding.default", () => new WebClient().Encoding.WebName);
        Case("http.servicepoint.connections", () => WithServer(c => Write(c, "sp"), url => { var sp = ServicePointManager.FindServicePoint(new Uri(url)); return new object[] { sp.ConnectionLimit, sp.MaxIdleTime, sp.Expect100Continue, sp.UseNagleAlgorithm, sp.ConnectionLeaseTimeout, sp.SupportsPipelining, sp.Address.Port > 0 }; }));
        Case("http.servicepoint.count", () => { ServicePointManager.FindServicePoint(new Uri("http://difftest-sp1.example/")); return ServicePointManager.MaxServicePoints; });
        Case("http.httplistener.prefix.invalid", () => { var l = new HttpListener(); l.Prefixes.Add("http://127.0.0.1:1/noslash"); return l.Prefixes.Count; });
        Case("http.httplistener.auth", () => { var l = new HttpListener(); l.AuthenticationSchemes = AuthenticationSchemes.Basic; return l.AuthenticationSchemes; });
        Case("http.httplistener.twice", () => { var p = "http://127.0.0.1:" + (31000 + Process.GetCurrentProcess().Id % 1000) + "/"; var a = new HttpListener(); a.Prefixes.Add(p); a.Start(); try { var b = new HttpListener(); b.Prefixes.Add(p); b.Start(); return "no throw"; } catch (HttpListenerException e) { return e.ErrorCode; } finally { a.Close(); } });
        Case("http.httplistener.stop.getcontext", () => { var p = "http://127.0.0.1:" + (32000 + Process.GetCurrentProcess().Id % 1000) + "/"; var l = new HttpListener(); l.Prefixes.Add(p); l.Start(); var t = Task.Run(() => { try { l.GetContext(); return "ctx"; } catch (Exception e) { return e.GetType().Name; } }); Thread.Sleep(200); l.Stop(); return t.Result; });
        Case("http.httplistener.request.props", () => WithServer(c => { var r = c.Request; Write(c, string.Join("|", new object[] { r.HttpMethod, r.RawUrl, r.Url.Query, r.QueryString["a"], r.IsLocal, r.UserHostName == r.Url.Authority, r.RemoteEndPoint.Address, r.ProtocolVersion, r.Headers["User-Agent"] != null, r.HasEntityBody, r.ContentEncoding.WebName, r.AcceptTypes == null ? "-" : r.AcceptTypes.Length.ToString() })); }, url => { using (var h = new HttpClient()) return h.GetStringAsync(url + "x?a=%C4%85").Result; }));
        Case("http.listener.websocket", () => { try { var l = new HttpListener(); return HttpListener.IsSupported; } catch (Exception e) { return e.GetType().Name; } });
        Case("http.sockets.tcp.options", () => { using (var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp)) return new object[] { s.NoDelay, s.ReceiveBufferSize > 0, s.SendBufferSize > 0, s.Blocking, s.LingerState.Enabled, s.ExclusiveAddressUse, s.Ttl, s.DontFragment }; });
        Case("http.sockets.ipv6.loopback", () => { var l = new System.Net.Sockets.TcpListener(IPAddress.IPv6Loopback, 0); try { l.Start(); return "started"; } catch (Exception e) { return e.GetType().Name; } finally { l.Stop(); } });
        Case("http.sockets.accept.async", () => { var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); try { var t = l.AcceptTcpClientAsync(); using (var c = new System.Net.Sockets.TcpClient()) { c.Connect(IPAddress.Loopback, ((IPEndPoint)l.LocalEndpoint).Port); return t.Wait(5000); } } finally { l.Stop(); } });
        Case("http.sockets.select", () => { var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); try { using (var c = new System.Net.Sockets.TcpClient()) { c.Connect(IPAddress.Loopback, ((IPEndPoint)l.LocalEndpoint).Port); var list = new List<System.Net.Sockets.Socket> { l.Server }; System.Net.Sockets.Socket.Select(list, null, null, 2000000); return list.Count; } } finally { l.Stop(); } });
        Case("http.sockets.dualmode", () => { using (var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetworkV6, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp)) { s.DualMode = true; return s.DualMode; } });
        Case("http.sockets.connect.timeout", () => { var sw = Stopwatch.StartNew(); using (var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp)) { var r = s.BeginConnect(new IPEndPoint(IPAddress.Parse("10.255.255.1"), 81), null, null); var ok = r.AsyncWaitHandle.WaitOne(500); return new object[] { ok || sw.ElapsedMilliseconds < 4000 }; } });
        Case("http.sockets.udp.broadcast.flag", () => { using (var u = new System.Net.Sockets.UdpClient()) { u.EnableBroadcast = true; return u.EnableBroadcast; } });
        Case("http.ipaddress.parse", () => new object[] { IPAddress.Parse("::ffff:1.2.3.4").IsIPv4MappedToIPv6, IPAddress.Parse("127.1").ToString(), IPAddress.TryParse("256.1.1.1", out var _), IPAddress.Loopback.GetAddressBytes(), IPAddress.HostToNetworkOrder(1L), IPAddress.Parse("fe80::1%3").ScopeId });
        Case("http.dns.reverse", () => { try { return Dns.GetHostEntry(IPAddress.Loopback).HostName.Length > 0; } catch (Exception e) { return e.GetType().Name; } });
        Case("http.dns.gethostentry.localhost", () => Dns.GetHostEntry("localhost").AddressList.Length > 0);
        Case("http.dns.async", () => Dns.GetHostAddressesAsync("localhost").Result.Length > 0);
        Case("http.mail.message", () => { var m = new System.Net.Mail.MailMessage("a@b.c", "d@e.f", "subj \u0105", "body"); return new object[] { m.From.Address, m.To.Count, m.Subject, m.IsBodyHtml, m.BodyEncoding.WebName, m.SubjectEncoding == null ? "-" : m.SubjectEncoding.WebName, m.Priority }; });
        Case("http.mail.address.parse", () => { var a = new System.Net.Mail.MailAddress("Name <a@b.c>"); return new object[] { a.DisplayName, a.User, a.Host, a.Address, a.ToString() }; });
        Case("http.mail.address.invalid", () => new System.Net.Mail.MailAddress("not an address"));
        Case("http.mail.smtp.defaults", () => { var c = new System.Net.Mail.SmtpClient(); return new object[] { c.Port, c.EnableSsl, c.Timeout, c.DeliveryMethod, c.UseDefaultCredentials }; });
        Case("http.mail.smtp.send.local", () =>
        {
            var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); var log = new StringBuilder();
            var t = new Thread(() => { try { using (var c = l.AcceptTcpClient()) { var s = c.GetStream(); var r = new StreamReader(s); var w = new StreamWriter(s) { AutoFlush = true, NewLine = "\r\n" }; w.WriteLine("220 hi"); string line; bool data = false; while ((line = r.ReadLine()) != null) { if (data) { if (line == ".") { data = false; w.WriteLine("250 ok"); } else log.AppendLine(line); continue; } var cmd = line.Split(' ')[0].ToUpperInvariant(); log.AppendLine("C:" + cmd); if (cmd == "EHLO") w.WriteLine("250 ok"); else if (cmd == "DATA") { w.WriteLine("354 go"); data = true; } else if (cmd == "QUIT") { w.WriteLine("221 bye"); break; } else w.WriteLine("250 ok"); } } } catch { } });
            t.Start();
            try { new System.Net.Mail.SmtpClient("127.0.0.1", ((IPEndPoint)l.LocalEndpoint).Port).Send("a@b.c", "d@e.f", "s", "body"); t.Join(5000); var s = log.ToString(); return new object[] { s.Contains("C:EHLO") || s.Contains("C:HELO"), s.Contains("C:MAIL"), s.Contains("C:RCPT"), s.Contains("Subject: s"), s.Contains("body") }; }
            finally { l.Stop(); }
        });

        // async, tasks, threading
        Case("task.run.result", () => Task.Run(() => 42).Result);
        Case("task.whenall", () => Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() => i * 2))).Result.Sum());
        Case("task.continuewith.ctx", () => Task.Run(() => 1).ContinueWith(t => t.Result + 1).Result);
        Case("task.exception.aggregate", () => { try { Task.Run(() => { throw new InvalidOperationException("x"); }).Wait(); return "ok"; } catch (AggregateException e) { return e.InnerExceptions.Select(x => x.GetType().Name).ToArray(); } });
        Case("task.exception.unobserved.event", () => { var ev = new ManualResetEvent(false); EventHandler<UnobservedTaskExceptionEventArgs> h = (s, e) => { e.SetObserved(); ev.Set(); }; TaskScheduler.UnobservedTaskException += h; try { Task.Run(() => { throw new Exception("u"); }); Thread.Sleep(100); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return ev.WaitOne(3000); } finally { TaskScheduler.UnobservedTaskException -= h; } });
        Case("task.cancel", () => { var c = new CancellationTokenSource(); var t = Task.Run(() => { while (true) { c.Token.ThrowIfCancellationRequested(); Thread.Sleep(5); } }, c.Token); c.Cancel(); try { t.Wait(); return "ok"; } catch (AggregateException e) { return new object[] { e.InnerException.GetType().Name, t.Status }; } });
        Case("task.delay.cancel", () => { var c = new CancellationTokenSource(50); try { Task.Delay(5000, c.Token).Wait(); return "ok"; } catch (AggregateException e) { return e.InnerException.GetType().Name; } });
        Case("task.parallel.for", () => { int s = 0; Parallel.For(0, 1000, i => Interlocked.Add(ref s, i)); return s; });
        Case("task.parallel.foreach.exception", () => { try { Parallel.ForEach(Enumerable.Range(0, 10), i => { if (i == 5) throw new ArgumentException("e"); }); return "ok"; } catch (AggregateException e) { return e.InnerException.GetType().Name; } });
        Case("task.plinq", () => Enumerable.Range(0, 1000).AsParallel().Where(i => i % 3 == 0).Sum());
        Case("task.plinq.ordered", () => Enumerable.Range(0, 20).AsParallel().AsOrdered().Select(i => i * i).Take(5).ToArray());
        Case("task.async.void.sync.ctx", () => { var c = SynchronizationContext.Current; return c == null ? "null" : c.GetType().Name; });
        Case("task.threadpool.thread.names", () => Task.Run(() => Thread.CurrentThread.Name).Result);
        Case("task.threadpool.culture", () => { var old = CultureInfo.DefaultThreadCurrentCulture; CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("de-DE"); try { return Task.Run(() => CultureInfo.CurrentCulture.Name).Result; } finally { CultureInfo.DefaultThreadCurrentCulture = old; } });
        Case("task.lazy.threadsafe", () => { int n = 0; var l = new Lazy<int>(() => Interlocked.Increment(ref n)); Parallel.For(0, 50, i => { var v = l.Value; }); return n; });
        Case("task.concurrent.dictionary", () => { var d = new System.Collections.Concurrent.ConcurrentDictionary<int, int>(); Parallel.For(0, 1000, i => d.AddOrUpdate(i % 10, 1, (k, v) => v + 1)); return d.Values.Sum(); });
        Case("task.concurrent.queue", () => { var q = new System.Collections.Concurrent.ConcurrentQueue<int>(); Parallel.For(0, 1000, i => q.Enqueue(i)); return q.Count; });
        Case("task.blockingcollection", () => { var b = new System.Collections.Concurrent.BlockingCollection<int>(); var t = Task.Run(() => { for (int i = 0; i < 5; i++) b.Add(i); b.CompleteAdding(); }); return b.GetConsumingEnumerable().ToArray(); });
        Case("task.semaphoreslim.async", () => { var s = new SemaphoreSlim(1); s.WaitAsync().Wait(); var t = s.WaitAsync(); var a = t.IsCompleted; s.Release(); return new object[] { a, t.Wait(1000) }; });
        Case("task.readerwriterlock", () => { var l = new ReaderWriterLockSlim(); l.EnterReadLock(); var r = l.TryEnterWriteLock(10); l.ExitReadLock(); return r; });
        Case("task.monitor.wait.pulse", () => { var o = new object(); bool got = false; var t = new Thread(() => { lock (o) { got = Monitor.Wait(o, 3000); } }); t.Start(); Thread.Sleep(100); lock (o) Monitor.Pulse(o); t.Join(); return got; });
        Case("task.thread.abort", () => { var t = new Thread(() => { try { Thread.Sleep(5000); } catch (ThreadAbortException) { Thread.ResetAbort(); } }); t.Start(); Thread.Sleep(50); t.Abort(); t.Join(2000); return t.ThreadState; });
        Case("task.thread.interrupt", () => { string r = null; var t = new Thread(() => { try { Thread.Sleep(5000); } catch (ThreadInterruptedException) { r = "interrupted"; } }); t.Start(); Thread.Sleep(50); t.Interrupt(); t.Join(); return r; });
        Case("task.thread.priority", () => { var t = new Thread(() => { }); t.Priority = ThreadPriority.Highest; return t.Priority; });
        Case("task.thread.stacksize", () => { int depth = 0; Action rec = null; rec = () => { depth++; if (depth < 5000) rec(); }; var t = new Thread(() => rec(), 16 * 1024 * 1024); t.Start(); t.Join(); return depth; });
        Case("task.thread.culture.inherit", () => { var old = Thread.CurrentThread.CurrentCulture; Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR"); string r = null; var t = new Thread(() => r = Thread.CurrentThread.CurrentCulture.Name); t.Start(); t.Join(); Thread.CurrentThread.CurrentCulture = old; return r; });
        Case("task.thread.local", () => { var l = new ThreadLocal<int>(() => Thread.CurrentThread.ManagedThreadId); var t = Task.Run(() => l.Value).Result; return t != l.Value; });
        Case("task.thread.static", () => { StaticHolder.V = 1; int r = -1; var t = new Thread(() => r = StaticHolder.V); t.Start(); t.Join(); return r; });
        Case("task.thread.exception.unhandled.event", () => { return AppDomain.CurrentDomain.GetType().Name; });
        Case("task.executioncontext.flow", () => { var l = new AsyncLocalHolder(); return l.Test(); });
        Case("task.callcontext.logical", () => { System.Runtime.Remoting.Messaging.CallContext.LogicalSetData("k", "v"); return Task.Run(() => System.Runtime.Remoting.Messaging.CallContext.LogicalGetData("k")).Result; });
        Case("task.timer.dispose.callback", () => { int n = 0; var t = new System.Threading.Timer(_ => Interlocked.Increment(ref n), null, 0, 10); Thread.Sleep(100); t.Dispose(); var a = n; Thread.Sleep(100); return n - a <= 1; });
        Case("task.gc.collect.finalizer", () => { Fin.Count = 0; for (int i = 0; i < 100; i++) new Fin(); GC.Collect(); GC.WaitForPendingFinalizers(); return Fin.Count > 50; });
        Case("task.gc.weakref", () => { var w = MakeWeak(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return w.IsAlive; });
        Case("task.gc.gettotalmemory", () => GC.GetTotalMemory(true) > 0);
        Case("task.gc.latency", () => { var m = System.Runtime.GCSettings.LatencyMode; return m; });
        Case("task.gc.server", () => System.Runtime.GCSettings.IsServerGC);
        Case("task.gc.maxgeneration", () => GC.MaxGeneration);
        Case("task.gc.addmemorypressure", () => { GC.AddMemoryPressure(1000); GC.RemoveMemoryPressure(1000); return "ok"; });
        Case("task.gc.handle.pinned", () => { var a = new byte[10]; var h = GCHandle.Alloc(a, GCHandleType.Pinned); var p = h.AddrOfPinnedObject(); h.Free(); return p != IntPtr.Zero; });
        Case("task.gc.handle.weak", () => { var o = new object(); var h = GCHandle.Alloc(o, GCHandleType.Weak); var r = h.Target == o; h.Free(); return r; });
        Case("task.appdomain.create", () => { var d = AppDomain.CreateDomain("difftest"); try { return new object[] { d.FriendlyName, d.IsDefaultAppDomain(), AppDomain.CurrentDomain.IsDefaultAppDomain() }; } finally { AppDomain.Unload(d); } });
        Case("task.appdomain.execute", () => { var d = AppDomain.CreateDomain("difftest2"); try { d.SetData("k", "v"); d.DoCallBack(new System.CrossAppDomainDelegate(Cb)); return d.GetData("k2"); } finally { AppDomain.Unload(d); } });
        Case("task.appdomain.createinstance", () => { var d = AppDomain.CreateDomain("difftest3"); try { var o = (Remote)d.CreateInstanceAndUnwrap(typeof(Remote).Assembly.FullName, typeof(Remote).FullName); return new object[] { o.Where(), RemotingServicesIsProxy(o) }; } finally { AppDomain.Unload(d); } });
        Case("task.appdomain.unload.thread.abort", () => { var d = AppDomain.CreateDomain("difftest4"); var o = (Remote)d.CreateInstanceAndUnwrap(typeof(Remote).Assembly.FullName, typeof(Remote).FullName); Task.Run(() => { try { o.Sleep(); } catch (Exception) { } }); Thread.Sleep(200); AppDomain.Unload(d); return "unloaded"; });
        Case("task.appdomain.assemblyresolve", () => { ResolveEventHandler h = (s, a) => null; AppDomain.CurrentDomain.AssemblyResolve += h; try { Assembly.Load("Difftest.Missing"); return "loaded"; } catch (Exception e) { return e.GetType().Name; } finally { AppDomain.CurrentDomain.AssemblyResolve -= h; } });
        Case("task.appdomain.unhandled.event.exists", () => { UnhandledExceptionEventHandler h = (s, e) => { }; AppDomain.CurrentDomain.UnhandledException += h; AppDomain.CurrentDomain.UnhandledException -= h; return "ok"; });
        Case("task.appdomain.firstchance", () => { int n = 0; EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> h = (s, e) => n++; AppDomain.CurrentDomain.FirstChanceException += h; try { try { throw new Exception(); } catch { } } finally { AppDomain.CurrentDomain.FirstChanceException -= h; } return n; });
        Case("task.appdomain.processexit", () => { EventHandler h = (s, e) => { }; AppDomain.CurrentDomain.ProcessExit += h; AppDomain.CurrentDomain.ProcessExit -= h; return "ok"; });
        Case("task.appdomain.basedirectory", () => Directory.Exists(AppDomain.CurrentDomain.BaseDirectory));
        Case("task.appdomain.setupinfo", () => { var s = AppDomain.CurrentDomain.SetupInformation; return new object[] { s.ApplicationBase.EndsWith("\\") || s.ApplicationBase.Length > 0, s.ConfigurationFile != null, s.ShadowCopyFiles == null }; });
        Case("task.appdomain.getassemblies", () => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name).Contains("mscorlib"));
        Case("task.appdomain.dynamic.assembly", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("DiffDyn"), System.Reflection.Emit.AssemblyBuilderAccess.Run); var mb = ab.DefineDynamicModule("m"); var tb = mb.DefineType("T", TypeAttributes.Public); var m = tb.DefineMethod("F", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(System.Reflection.Emit.OpCodes.Ldc_I4, 42); il.Emit(System.Reflection.Emit.OpCodes.Ret); return tb.CreateType().GetMethod("F").Invoke(null, null); });
        Case("task.reflection.emit.dynamicmethod", () => { var dm = new System.Reflection.Emit.DynamicMethod("dm", typeof(int), new[] { typeof(int) }); var il = dm.GetILGenerator(); il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0); il.Emit(System.Reflection.Emit.OpCodes.Ldc_I4_2); il.Emit(System.Reflection.Emit.OpCodes.Mul); il.Emit(System.Reflection.Emit.OpCodes.Ret); return ((Func<int, int>)dm.CreateDelegate(typeof(Func<int, int>)))(21); });
        Case("task.reflection.assembly.load.bytes", () => Assembly.Load(File.ReadAllBytes(Assembly.GetExecutingAssembly().Location)).GetName().Name);
        Case("task.reflection.assembly.loadfrom", () => Assembly.LoadFrom(Assembly.GetExecutingAssembly().Location) == Assembly.GetExecutingAssembly());
        Case("task.reflection.assembly.loadfile.twice", () => Assembly.LoadFile(Assembly.GetExecutingAssembly().Location) == Assembly.GetExecutingAssembly());
        Case("task.reflection.getentry", () => Assembly.GetEntryAssembly() != null);
        Case("task.reflection.codebase", () => new Uri(Assembly.GetExecutingAssembly().CodeBase).IsFile);
        Case("task.reflection.customattr.inherit", () => new object[] { typeof(Derived).GetCustomAttributes(typeof(MyAttr), true).Length, typeof(Derived).GetCustomAttributes(typeof(MyAttr), false).Length });
        Case("task.reflection.generic.names", () => new[] { typeof(Dictionary<string, List<int>>).FullName, typeof(Dictionary<string, List<int>>).Name, typeof(int[][]).Name, typeof(int[,]).FullName, typeof(Nested.Inner).FullName, typeof(Nested.Inner).AssemblyQualifiedName.Split(',')[0] });
        Case("task.reflection.members.order", () => typeof(Ordered).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).ToArray());
        Case("task.reflection.fields.order", () => typeof(Ordered).GetFields().Select(m => m.Name).ToArray());
        Case("task.reflection.props.order", () => typeof(Ordered).GetProperties().Select(m => m.Name).ToArray());
        Case("task.reflection.methods.object", () => typeof(Ordered).GetMethods().Where(m => m.DeclaringType == typeof(object)).Select(m => m.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Case("task.reflection.enum.names.order", () => Enum.GetNames(typeof(Dup)));
        Case("task.reflection.enum.parse.flags", () => Enum.Parse(typeof(FileAttributes), "ReadOnly, Hidden").ToString());
        Case("task.reflection.invoke.exception", () => { try { typeof(Ordered).GetMethod("Boom").Invoke(new Ordered(), null); return "ok"; } catch (TargetInvocationException e) { return e.InnerException.GetType().Name; } });
        Case("task.reflection.invoke.paramcount", () => typeof(Ordered).GetMethod("Boom").Invoke(new Ordered(), new object[] { 1 }));
        Case("task.reflection.invoke.nullargs.valuetype", () => typeof(Ordered).GetMethod("Val").Invoke(new Ordered(), new object[] { null }));
        Case("task.reflection.invoke.byref", () => { var a = new object[] { 1 }; typeof(Ordered).GetMethod("Ref").Invoke(new Ordered(), a); return a[0]; });
        Case("task.reflection.createinstance.private", () => Activator.CreateInstance(typeof(Priv), true) != null);
        Case("task.reflection.createinstance.nopublic", () => Activator.CreateInstance(typeof(Priv)));
        Case("task.reflection.createinstance.abstract", () => Activator.CreateInstance(typeof(Stream)));
        Case("task.reflection.type.gettype.partial", () => new object[] { Type.GetType("System.String") != null, Type.GetType("System.Uri") != null, Type.GetType("System.Uri, System") != null, Type.GetType("System.Windows.Forms.Form") != null, Type.GetType("system.string", false, true) != null, Type.GetType("System.Nope") });
        Case("task.reflection.type.gettype.throw", () => Type.GetType("System.Nope", true));
        Case("task.reflection.typehandle.token", () => typeof(string).MetadataToken);
        Case("task.reflection.module.guid.nonempty", () => typeof(string).Module.ModuleVersionId != Guid.Empty);
        Case("task.reflection.assembly.name.corlib", () => typeof(object).Assembly.GetName().Name);
        Case("task.reflection.assembly.attrs", () => new object[] { typeof(object).Assembly.GetCustomAttributes(typeof(AssemblyCompanyAttribute), false).Length, typeof(object).Assembly.GetCustomAttributes(typeof(AssemblyFileVersionAttribute), false).Length > 0 });
        Case("task.reflection.assembly.fileversion", () => FileVersionInfo.GetVersionInfo(typeof(object).Assembly.Location).FileVersion.Split('.')[0]);
        Case("task.reflection.fileversioninfo.kernel32", () => { var v = FileVersionInfo.GetVersionInfo(Path.Combine(Environment.SystemDirectory, "kernel32.dll")); return new object[] { v.CompanyName, v.FileMajorPart, v.OriginalFilename, v.IsDebug }; });
        Case("task.reflection.fileversioninfo.missing", () => FileVersionInfo.GetVersionInfo(Tmp(".dll")));
        Case("task.reflection.resources.manifest", () => Assembly.GetExecutingAssembly().GetManifestResourceNames().Length);
        Case("task.reflection.resourcemanager.corlib", () => new System.Resources.ResourceManager("mscorlib", typeof(object).Assembly).GetString("Arg_ArgumentException") != null);
        Case("task.reflection.resourcemanager.missing", () => new System.Resources.ResourceManager("Nope.Res", Assembly.GetExecutingAssembly()).GetString("x"));
        Case("task.reflection.satellite.culture.fallback", () => { var c = Thread.CurrentThread.CurrentUICulture; Thread.CurrentThread.CurrentUICulture = new CultureInfo("pl-PL"); try { return new ArgumentNullException("x").Message; } finally { Thread.CurrentThread.CurrentUICulture = c; } });
        Case("task.exception.messages", () => new[] { new ArgumentNullException("p").Message, new ArgumentOutOfRangeException("p", 5, "msg").Message, new KeyNotFoundException().Message, new InvalidCastException().Message, new FormatException().Message, new IndexOutOfRangeException().Message, new DivideByZeroException().Message, new OverflowException().Message, new FileNotFoundException("m", "f.txt").Message, new FileNotFoundException().Message, new DirectoryNotFoundException().Message, new NotSupportedException().Message, new ObjectDisposedException("o").Message, new TimeoutException().Message, new ArithmeticException().Message });
        Case("task.exception.runtime.messages", () => { var r = new List<string>(); try { int[] a = new int[1]; var i = 5; a[i] = 1; } catch (Exception e) { r.Add(e.Message); } try { object o = "s"; var n = (int)o; } catch (Exception e) { r.Add(e.Message); } try { string s = null; var l = s.Length; } catch (Exception e) { r.Add(e.Message); } try { var d = new Dictionary<int, int>(); var v = d[1]; } catch (Exception e) { r.Add(e.Message); } try { checked { int x = int.MaxValue; x++; } } catch (Exception e) { r.Add(e.Message); } try { var z = 0; var q = 1 / z; } catch (Exception e) { r.Add(e.Message); } try { Convert.ToInt32("x"); } catch (Exception e) { r.Add(e.Message); } try { new List<int>().First(); } catch (Exception e) { r.Add(e.Message); } try { Enum.Parse(typeof(Dup), "zz"); } catch (Exception e) { r.Add(e.Message); } try { new Uri("x"); } catch (Exception e) { r.Add(e.Message); } try { int.Parse(""); } catch (Exception e) { r.Add(e.Message); } try { DateTime.Parse("x"); } catch (Exception e) { r.Add(e.Message); } try { Activator.CreateInstance(typeof(Priv)); } catch (Exception e) { r.Add(e.Message); } try { ((object)null).ToString(); } catch (Exception e) { r.Add(e.Message); } try { Guid.Parse("x"); } catch (Exception e) { r.Add(e.Message); } try { var neg = -1; new int[neg].ToString(); } catch (Exception e) { r.Add(e.Message); } try { "x".Substring(5); } catch (Exception e) { r.Add(e.Message); } try { new StringBuilder().Append("x", 5, 1); } catch (Exception e) { r.Add(e.Message); } try { Array.Copy(new int[1], new int[0], 1); } catch (Exception e) { r.Add(e.Message); } try { new List<int> { 1 }.GetRange(2, 5); } catch (Exception e) { r.Add(e.Message); } try { var l = new List<int> { 1 }; foreach (var x in l) l.Add(1); } catch (Exception e) { r.Add(e.Message); } try { File.ReadAllText(@"C:\no\such.txt"); } catch (Exception e) { r.Add(e.Message); } try { Directory.GetFiles(@"C:\no\such"); } catch (Exception e) { r.Add(e.Message); } try { new FileStream(@"C:\no\such\f", FileMode.Open); } catch (Exception e) { r.Add(e.Message); } try { Path.Combine("a", null); } catch (Exception e) { r.Add(e.Message); } try { Encoding.GetEncoding("nope"); } catch (Exception e) { r.Add(e.Message); } try { Type.GetType("A.B", true); } catch (Exception e) { r.Add(e.Message); } try { Delegate.CreateDelegate(typeof(Action), typeof(Sys), "Nope"); } catch (Exception e) { r.Add(e.Message); } try { typeof(Sys).GetMethod("Nope").Invoke(null, null); } catch (Exception e) { r.Add(e.Message); } return r; });
        Case("task.exception.tostring", () => { try { throw new InvalidOperationException("m", new ArgumentException("inner")); } catch (Exception e) { return e.ToString().Split('\n').Where(l => !l.Contains(" in ") && !l.TrimStart().StartsWith("at ")).Select(l => l.TrimEnd()).ToArray(); } });
        Case("task.exception.data.hresult", () => new object[] { new Exception().HResult, new ArgumentException().HResult, new InvalidOperationException().HResult, new FileNotFoundException().HResult, new NotImplementedException().HResult, new UnauthorizedAccessException().HResult, new IOException().HResult, new OutOfMemoryException().HResult, new NullReferenceException().HResult, new FormatException().HResult, new TimeoutException().HResult });
        Case("task.exception.win32", () => { var e = new System.ComponentModel.Win32Exception(5); return new object[] { e.Message, e.NativeErrorCode, e.ErrorCode.ToString("x8") }; });
        Case("task.exception.win32.unknown", () => new System.ComponentModel.Win32Exception(0x7fffffff).Message);
        Case("task.exception.win32.lasterror", () => { CreateFileW(@"C:\no\such\x", 0x80000000, 1, IntPtr.Zero, 3, 0, IntPtr.Zero); var e = Marshal.GetLastWin32Error(); return new object[] { e, new System.ComponentModel.Win32Exception(e).Message }; });
        Case("task.exception.win32.lasterror.preserved", () => { CreateFileW(@"C:\no\such\x", 0x80000000, 1, IntPtr.Zero, 3, 0, IntPtr.Zero); GC.Collect(); var s = "x".ToString(); return Marshal.GetLastWin32Error(); });
        Case("task.exception.hresult.io", () => { try { File.ReadAllText(@"C:\no\such.txt"); return 0; } catch (IOException e) { return Marshal.GetHRForException(e).ToString("x8"); } });
        Case("task.exception.filter", () => { try { try { throw new ArgumentException("x"); } catch (ArgumentException e) when (e.Message == "y") { return "wrong"; } } catch (Exception) { return "outer"; } });
        Case("task.exception.finally.order", () => { var l = new List<string>(); try { try { l.Add("t"); throw new Exception(); } finally { l.Add("f1"); } } catch { l.Add("c"); } finally { l.Add("f2"); } return l; });
        Case("task.exception.rethrow.stack", () => { try { try { throw new Exception("a"); } catch { throw; } } catch (Exception e) { return e.StackTrace.Split('\n').Length > 0; } });
        Case("task.exception.preserve.dispatchinfo", () => { try { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new InvalidOperationException("e")).Throw(); return "no"; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.exception.stacktrace.format", () => { try { Thrower(); return "no"; } catch (Exception e) { return e.StackTrace.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("at Sys.")).Select(l => l.Split(new[] { " in " }, StringSplitOptions.None)[0].Split('(')[0]).ToArray(); } });
        Case("task.exception.targetsite", () => { try { Thrower(); return "no"; } catch (Exception e) { return e.TargetSite.Name + ":" + e.TargetSite.DeclaringType.Name; } });
        Case("task.exception.source", () => { try { Thrower(); return "no"; } catch (Exception e) { return e.Source; } });
        Case("task.exception.getbaseexception", () => new Exception("o", new Exception("m", new Exception("i"))).GetBaseException().Message);
        Case("task.stacktrace.frames", () => { var st = new StackTrace(false); return st.GetFrame(0).GetMethod().Name; });
        Case("task.stacktrace.callerinfo", () => CallerInfo());
        Case("task.debug.isattached", () => Debugger.IsAttached);
        Case("task.debug.trace.listeners", () => Trace.Listeners.Count);
        Case("task.debug.assert.nothrow", () => { Debug.Assert(true); return "ok"; });
        Case("task.debug.eventlog.exists", () => { try { return EventLog.SourceExists("Application"); } catch (Exception e) { return e.GetType().Name; } });
        Case("task.debug.eventlog.write", () => { try { using (var l = new EventLog("Application")) return l.Entries.Count >= 0; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.debug.perfcounter.cpu", () => { try { using (var c = new PerformanceCounter("Processor", "% Processor Time", "_Total")) { c.NextValue(); return c.CounterType; } } catch (Exception e) { return e.GetType().Name; } });
        Case("task.debug.perfcounter.category.exists", () => { try { return PerformanceCounterCategory.Exists("Process"); } catch (Exception e) { return e.GetType().Name; } });
        Case("task.debug.perfcounter.process.instances", () => { try { return new PerformanceCounterCategory("Process").GetInstanceNames().Length > 0; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.debug.tracesource", () => { var s = new TraceSource("difftest"); return new object[] { s.Switch.Level, s.Listeners.Count }; });
        Case("task.debug.stopwatch", () => { var s = Stopwatch.StartNew(); Thread.Sleep(10); s.Stop(); return s.ElapsedTicks > 0; });
        Case("task.debug.process.getprocessbyid.self", () => Process.GetProcessById(Process.GetCurrentProcess().Id).ProcessName.Length > 0);
        Case("task.debug.process.getprocessbyid.missing", () => Process.GetProcessById(999999));
        Case("task.debug.process.startinfo.environment", () => new ProcessStartInfo("x").EnvironmentVariables.ContainsKey("PATH"));
        Case("task.console.out.encoding", () => Console.OutputEncoding.CodePage > 0);
        Case("task.console.in.redirected", () => Console.IsInputRedirected);
        Case("task.console.keyavailable.redirected", () => { try { return Console.KeyAvailable; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.windowwidth.redirected", () => { try { return Console.WindowWidth > 0; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.cursor.redirected", () => { try { return Console.CursorLeft >= 0; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.color", () => { try { return Console.ForegroundColor; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.title.set", () => { try { Console.Title = "difftest"; return Console.Title; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.beep.nothrow", () => { try { Console.Beep(); return "ok"; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.newline.out", () => Console.Out.NewLine);
        Case("task.console.writeline.formats", () => { var sw = new StringWriter(); Console.SetOut(sw); try { Console.WriteLine("{0:N2}|{1,5}|{2:d}", 1234.5, "ab", new DateTime(2000, 1, 2)); Console.WriteLine((object)null); Console.WriteLine(new[] { 1, 2 }); Console.Write('c'); Console.Write(1.5f); } finally { var o = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true }; Console.SetOut(o); } return sw.ToString(); });
        Case("task.console.standardstreams.open", () => new object[] { Console.OpenStandardInput() != null, Console.OpenStandardError().CanWrite, Console.OpenStandardOutput().CanWrite });
        Case("task.console.error.writeline", () => { Console.Error.WriteLine("difftest-stderr"); return "ok"; });
        Case("task.console.cancelkeypress", () => { ConsoleCancelEventHandler h = (s, e) => { }; Console.CancelKeyPress += h; Console.CancelKeyPress -= h; return "ok"; });
        Case("task.console.treatcontrolcasinput", () => { try { return Console.TreatControlCAsInput; } catch (Exception e) { return e.GetType().Name; } });
        Case("task.console.attach.free", () => { var a = AttachConsole(unchecked((uint)-1)); return a || Marshal.GetLastWin32Error() >= 0; });
        Case("task.console.getconsolewindow", () => GetConsoleWindow() == IntPtr.Zero || true);
        Case("task.console.setconsolectrlhandler", () => SetConsoleCtrlHandler(IntPtr.Zero, false));
        Case("task.console.cp", () => new object[] { GetConsoleCP() >= 0, GetConsoleOutputCP() >= 0 });

        Console.Out.Flush();
        Environment.Exit(0);
    }

    static object CallerInfo([System.Runtime.CompilerServices.CallerMemberName] string m = null, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0, [System.Runtime.CompilerServices.CallerFilePath] string f = null)
    {
        return new object[] { m, line > 0, Path.GetFileName(f) };
    }

    static void Thrower() { Thrower2(); }
    static void Thrower2() { throw new InvalidOperationException("t"); }
    static void Cb() { AppDomain.CurrentDomain.SetData("k2", "set-in-domain:" + AppDomain.CurrentDomain.GetData("k")); }
    static bool RemotingServicesIsProxy(object o) { return System.Runtime.Remoting.RemotingServices.IsTransparentProxy(o); }
    static WeakReference MakeWeak() { return new WeakReference(new object()); }

    static object WithServer(Action<HttpListenerContext> handler, Func<string, object> client, int requests = 1)
    {
        var l = new HttpListener();
        int port = 20000 + new Random(Process.GetCurrentProcess().Id + Environment.TickCount).Next(20000);
        string url = "http://127.0.0.1:" + port + "/";
        l.Prefixes.Add(url); l.Start();
        var t = new Thread(() => { try { for (int i = 0; i < requests; i++) { var c = l.GetContext(); try { handler(c); } catch { } try { c.Response.Close(); } catch { } } } catch { } });
        t.IsBackground = true; t.Start();
        try { return client(url); } finally { try { l.Abort(); } catch { } }
    }
    static void Write(HttpListenerContext c, string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); c.Response.OutputStream.Write(b, 0, b.Length); }

    [DllImport("kernel32")] static extern int GetCurrentProcessId();
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateHardLink(string newFile, string existing, IntPtr sa);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetShortPathName(string path, StringBuilder buf, int len);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);
    [DllImport("kernel32")] static extern bool AttachConsole(uint pid);
    [DllImport("kernel32")] static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32")] static extern bool SetConsoleCtrlHandler(IntPtr h, bool add);
    [DllImport("kernel32")] static extern uint GetConsoleCP();
    [DllImport("kernel32")] static extern uint GetConsoleOutputCP();

    public static class StaticHolder { [ThreadStatic] public static int V; }
    public class Fin { public static int Count; ~Fin() { Interlocked.Increment(ref Count); } }
    public class Remote : MarshalByRefObject { public string Where() { return AppDomain.CurrentDomain.FriendlyName; } public void Sleep() { Thread.Sleep(10000); } }
    class AsyncLocalHolder { public object Test() { var l = new AsyncLocal<string>(); l.Value = "v"; return Task.Run(() => l.Value).Result; } }
    [AttributeUsage(AttributeTargets.Class, Inherited = true)] public class MyAttr : Attribute { }
    [MyAttr] public class Base { }
    public class Derived : Base { }
    public class Nested { public class Inner { } }
    public class Ordered { public int Z; public int A; public int M { get; set; } public int B { get; set; } public void Boom() { throw new InvalidOperationException(); } public void Val(int i) { } public void Ref(ref int i) { i++; } }
    class Priv { Priv() { } }
    public enum Dup { A = 1, B = 1, C = 2 }
}
