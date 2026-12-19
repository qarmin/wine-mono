using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.IO;
using System.IO.IsolatedStorage;
using System.Linq;
using System.Text;
using System.Threading;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

// Diagnostics (TraceSource/listeners/Debug/Stopwatch/Process/EventSource/Contracts), IsolatedStorage, BufferedStream, UnmanagedMemory*, IdnMapping, RegionInfo, StringInfo, Partitioner, Progress, Lazy, Tuple, WeakReference, GC, Environment, StackTrace.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static string Hex(byte[] b) { return BitConverter.ToString(b); }
    static string J(IEnumerable e) { var l = new List<string>(); foreach (var x in e) l.Add(Convert.ToString(x, CultureInfo.InvariantCulture)); return string.Join(",", l.ToArray()); }

    class ListL : TraceListener {
        public StringBuilder Sb = new StringBuilder();
        public override void Write(string m) { Sb.Append(m); }
        public override void WriteLine(string m) { Sb.Append(m).Append("\n"); }
    }
    [EventSource(Name = "DifftestSource")]
    sealed class MyEs : EventSource {
        public static MyEs Log = new MyEs();
        [Event(1, Level = EventLevel.Informational, Message = "hello {0}")] public void Hello(string name) { WriteEvent(1, name); }
        [Event(2, Level = EventLevel.Error)] public void Fail(int code, string why) { WriteEvent(2, code, why); }
    }
    class EL : EventListener {
        public List<string> Got = new List<string>();
        protected override void OnEventSourceCreated(EventSource s) { if (s.Name == "DifftestSource") EnableEvents(s, EventLevel.Verbose); }
        protected override void OnEventWritten(EventWrittenEventArgs e) { Got.Add(e.EventId + ":" + e.EventName + ":" + e.Level + ":" + (e.Message ?? "null") + ":" + string.Join("/", (e.Payload ?? new System.Collections.ObjectModel.ReadOnlyCollection<object>(new object[0])).Select(x => Convert.ToString(x)).ToArray()) + ":" + string.Join("/", e.PayloadNames ?? new System.Collections.ObjectModel.ReadOnlyCollection<string>(new string[0]))); }
    }

    static void Main(string[] args) {
        if (args.Length > 1 && args[0] == "mmfchild") {
            try { using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(args[1])) using (var v = mm.CreateViewAccessor()) { var x = v.ReadInt32(0); v.Write(4, x + 1); Console.Out.Write("child read " + x); } } catch (Exception e) { Console.Out.Write("child THROW " + e.GetType().Name); }
            return;
        }
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });

        // TraceSource / listeners
        Case("trace.source.basic", () => { var ts = new TraceSource("x", SourceLevels.All); var l = new ListL(); ts.Listeners.Clear(); ts.Listeners.Add(l); ts.TraceEvent(TraceEventType.Warning, 7, "w {0}", 1); ts.TraceInformation("info"); ts.TraceData(TraceEventType.Error, 3, "a", "b"); return l.Sb.ToString().Replace("\n", "|"); });
        Case("trace.source.level", () => { var ts = new TraceSource("x", SourceLevels.Warning); return ts.Switch.Level + "|" + ts.Switch.ShouldTrace(TraceEventType.Information) + "|" + ts.Switch.ShouldTrace(TraceEventType.Error); });
        Case("trace.source.name.null", () => new TraceSource(null));
        Case("trace.source.name.empty", () => new TraceSource(""));
        Case("trace.source.defaultlisteners", () => { var ts = new TraceSource("x"); return ts.Listeners.Count + ":" + ts.Listeners[0].GetType().Name + ":" + ts.Switch.Level; });
        Case("trace.listener.text", () => { var sw = new StringWriter(); var l = new TextWriterTraceListener(sw); l.TraceOutputOptions = TraceOptions.None; l.TraceEvent(null, "src", TraceEventType.Information, 5, "msg"); l.Flush(); return sw.ToString().Replace("\n", "|"); });
        Case("trace.listener.text.indent", () => { var sw = new StringWriter(); var l = new TextWriterTraceListener(sw); l.IndentLevel = 2; l.IndentSize = 3; l.WriteLine("a\nb"); l.Write("c"); l.WriteLine("d"); return sw.ToString().Replace("\n", "|"); });
        Case("trace.listener.name", () => { var l = new TextWriterTraceListener(new StringWriter()); var a = l.Name; l.Name = "z"; return (a == null ? "null" : a) + "|" + l.Name; });
        Case("trace.listener.fail", () => { var sw = new StringWriter(); var l = new TextWriterTraceListener(sw); l.Fail("m", "d"); return sw.ToString().Replace("\n", "|"); });
        Case("trace.listener.data", () => { var sw = new StringWriter(); var l = new TextWriterTraceListener(sw); l.TraceData(null, "s", TraceEventType.Verbose, 1, new object[] { 1, "x", null }); return sw.ToString().Replace("\n", "|"); });
        Case("trace.listener.transfer", () => { var sw = new StringWriter(); var l = new TextWriterTraceListener(sw); l.TraceTransfer(null, "s", 1, "m", Guid.Empty); return sw.ToString().Replace("\n", "|"); });
        Case("trace.console.listener", () => { var l = new ConsoleTraceListener(); return l.GetType().Name + l.Name; });
        Case("trace.delimited", () => { var sw = new StringWriter(); var l = new DelimitedListTraceListener(sw); l.TraceEvent(null, "s", TraceEventType.Information, 1, "a;b"); l.Flush(); return sw.ToString().Replace("\n", "|") + "|" + l.Delimiter; });
        Case("trace.default.count", () => { return Trace.Listeners.Count + ":" + Trace.Listeners[0].GetType().Name; });
        Case("trace.indent", () => { Trace.IndentSize = 4; Trace.IndentLevel = 0; Trace.Indent(); Trace.Indent(); var r = Trace.IndentLevel; Trace.Unindent(); Trace.Unindent(); Trace.Unindent(); return r + ":" + Trace.IndentLevel + ":" + Trace.IndentSize; });
        Case("trace.write", () => { var l = new ListL(); Trace.Listeners.Add(l); try { Trace.Write("a"); Trace.WriteLine("b", "cat"); Trace.WriteIf(false, "no"); Trace.WriteLineIf(true, "yes"); Trace.TraceWarning("w{0}", 1); } finally { Trace.Listeners.Remove(l); } return l.Sb.ToString().Replace("\n", "|"); });
        Case("debug.write", () => { var l = new ListL(); Debug.Listeners.Add(l); try { Debug.Write("a"); Debug.WriteLine("b"); Debug.Print("p{0}", 1); } finally { Debug.Listeners.Remove(l); } return l.Sb.ToString().Replace("\n", "|"); });
        Case("debug.assert.false", () => { var l = new ListL(); Trace.Listeners.Clear(); Trace.Listeners.Add(l); try { Trace.Assert(false, "boom", "det"); } finally { Trace.Listeners.Clear(); } return l.Sb.ToString().Replace("\n", "|"); });
        Case("switch.bool", () => { var s = new BooleanSwitch("b", "d"); var r = s.Enabled + ":" + s.DisplayName + ":" + s.Description; s.Enabled = true; return r + ":" + s.Enabled; });
        Case("switch.source", () => { var s = new SourceSwitch("s", "Warning"); return s.Level + ":" + s.ShouldTrace(TraceEventType.Warning) + ":" + s.ShouldTrace(TraceEventType.Information); });
        Case("switch.trace", () => { var s = new TraceSwitch("t", "d"); var a = s.Level; s.Level = TraceLevel.Verbose; return a + ":" + s.TraceInfo + ":" + s.TraceVerbose + ":" + s.TraceError; });
        Case("switch.trace.bad", () => { var s = new TraceSwitch("t", "d"); s.Level = (TraceLevel)99; return s.Level; });
        Case("trace.eventcache", () => { var c = new TraceEventCache(); return (c.ProcessId == Process.GetCurrentProcess().Id) + ":" + (c.ThreadId != null) + ":" + (c.Callstack != null) + ":" + (c.Timestamp > 0) + ":" + (c.LogicalOperationStack != null); });
        Case("correlation", () => { var m = Trace.CorrelationManager; var a = m.ActivityId; m.StartLogicalOperation("op"); var r = m.LogicalOperationStack.Count + ":" + m.LogicalOperationStack.Peek(); m.StopLogicalOperation(); return a + ":" + r + ":" + m.LogicalOperationStack.Count; });
        Case("trace.autoflush", () => Trace.AutoFlush + ":" + Trace.UseGlobalLock);
        Case("trace.eventtype.values", () => J(Enum.GetValues(typeof(TraceEventType)).Cast<object>().Select(x => x + "=" + (int)x)));
        Case("trace.sourcelevels.values", () => J(Enum.GetValues(typeof(SourceLevels)).Cast<object>().Select(x => x + "=" + (int)x)));
        Case("trace.sourcelevels.tostring", () => ((SourceLevels)0x13).ToString() + "|" + (SourceLevels.Warning).ToString() + "|" + SourceLevels.All);

        // Stopwatch
        Case("stopwatch.static", () => Stopwatch.IsHighResolution + ":" + (Stopwatch.Frequency > 0) + ":" + (Stopwatch.GetTimestamp() > 0));
        Case("stopwatch.state", () => { var s = new Stopwatch(); var a = s.IsRunning + ":" + s.ElapsedTicks; s.Start(); s.Stop(); s.Reset(); return a + ":" + s.IsRunning + ":" + s.ElapsedTicks + ":" + s.Elapsed; });
        Case("stopwatch.startnew", () => { var s = Stopwatch.StartNew(); Thread.Sleep(30); s.Stop(); return (s.ElapsedMilliseconds >= 25) + ":" + (s.ElapsedMilliseconds < 500); });
        Case("stopwatch.restart", () => { var s = Stopwatch.StartNew(); Thread.Sleep(20); s.Restart(); return s.ElapsedMilliseconds < 15; });
        Case("stopwatch.tostring", () => { var s = new Stopwatch(); return s.ToString(); });

        // Process
        Case("process.current", () => { var p = Process.GetCurrentProcess(); return (p.Id > 0) + ":" + p.HasExited + ":" + (p.MainModule != null) + ":" + (p.Threads.Count > 0) + ":" + (p.StartTime < DateTime.Now) + ":" + (p.WorkingSet64 > 0) + ":" + p.BasePriority + ":" + p.PriorityClass + ":" + p.SessionId + ":" + (p.MachineName); });
        Case("process.name", () => Process.GetCurrentProcess().ProcessName.ToLowerInvariant());
        Case("process.main.module", () => Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName).ToLowerInvariant() + ":" + Process.GetCurrentProcess().MainModule.ModuleName.ToLowerInvariant());
        Case("process.modules", () => Process.GetCurrentProcess().Modules.Count > 3);
        Case("process.start.cmd", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo hi") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim() + ":" + p.ExitCode + ":" + p.HasExited; } });
        Case("process.start.exitcode", () => { var psi = new ProcessStartInfo("cmd.exe", "/c exit 7") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; } });
        Case("process.start.stderr", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo err 1>&2") { RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardError.ReadToEnd(); p.WaitForExit(); return o.Trim(); } });
        Case("process.start.stdin", () => { var psi = new ProcessStartInfo("findstr.exe", "x*") { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.StandardInput.WriteLine("axb"); p.StandardInput.Close(); var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim(); } });
        Case("process.start.missing", () => Process.Start(new ProcessStartInfo("nosuchfile_xyz.exe") { UseShellExecute = false }));
        Case("process.start.missing.shell", () => Process.Start(new ProcessStartInfo("nosuchfile_xyz.exe") { UseShellExecute = true }));
        Case("process.start.empty", () => Process.Start(new ProcessStartInfo("")));
        Case("process.start.env", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo %DIFFVAR%") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; psi.EnvironmentVariables["DIFFVAR"] = "val ue"; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim(); } });
        Case("process.start.workdir", () => { var psi = new ProcessStartInfo("cmd.exe", "/c cd") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim().ToLowerInvariant(); } });
        Case("process.start.baddir", () => Process.Start(new ProcessStartInfo("cmd.exe", "/c exit") { UseShellExecute = false, WorkingDirectory = @"C:\nonexistent_dir_xyz" }));
        Case("process.start.encoding", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo \u00e9") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.GetEncoding(850) }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return Hex(Encoding.UTF8.GetBytes(o.Trim())); } });
        Case("process.start.asyncread", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo a& echo b") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; var got = new List<string>(); var done = new ManualResetEvent(false); using (var p = new Process { StartInfo = psi }) { p.OutputDataReceived += (s, e) => { if (e.Data == null) done.Set(); else lock (got) got.Add(e.Data); }; p.Start(); p.BeginOutputReadLine(); p.WaitForExit(); done.WaitOne(5000); } return string.Join("|", got.ToArray()); });
        Case("process.start.exited.event", () => { var ev = new ManualResetEvent(false); var psi = new ProcessStartInfo("cmd.exe", "/c exit 3") { UseShellExecute = false, CreateNoWindow = true }; using (var p = new Process { StartInfo = psi, EnableRaisingEvents = true }) { p.Exited += (s, e) => ev.Set(); p.Start(); var ok = ev.WaitOne(10000); return ok + ":" + p.ExitCode; } });
        Case("process.kill", () => { var psi = new ProcessStartInfo("ping.exe", "-n 20 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { Thread.Sleep(200); p.Kill(); p.WaitForExit(); return p.ExitCode + ":" + p.HasExited; } });
        Case("process.wait.timeout", () => { var psi = new ProcessStartInfo("ping.exe", "-n 5 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var r = p.WaitForExit(100); p.Kill(); return r; } });
        Case("process.exitcode.running", () => { var psi = new ProcessStartInfo("ping.exe", "-n 3 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { try { return p.ExitCode; } finally { p.Kill(); } } });
        Case("process.getbyid.bad", () => Process.GetProcessById(0x7fffff));
        Case("process.getbyname", () => Process.GetProcessesByName("nosuchprocess_xyz").Length);
        Case("process.getprocesses", () => Process.GetProcesses().Length > 10);
        Case("process.startinfo.defaults", () => { var s = new ProcessStartInfo(); return s.UseShellExecute + ":" + s.CreateNoWindow + ":" + s.WindowStyle + ":" + (s.FileName == "" ? "empty" : s.FileName) + ":" + s.Arguments.Length + ":" + s.RedirectStandardOutput + ":" + s.ErrorDialog + ":" + s.LoadUserProfile + ":" + s.Verb.Length + ":" + s.EnvironmentVariables.Count.GetType().Name; });
        Case("process.startinfo.verbs", () => new ProcessStartInfo("x.txt").Verbs.Length >= 0);
        Case("process.startinfo.env.case", () => { var s = new ProcessStartInfo(); s.EnvironmentVariables["abc"] = "1"; return s.EnvironmentVariables.ContainsKey("ABC") + ":" + s.EnvironmentVariables["ABC"]; });
        Case("process.startinfo.env.dup", () => { var s = new ProcessStartInfo(); s.EnvironmentVariables.Add("a", "1"); s.EnvironmentVariables.Add("A", "2"); return 1; });
        Case("process.startinfo.redirect.shell", () => Process.Start(new ProcessStartInfo("cmd.exe") { RedirectStandardOutput = true, UseShellExecute = true }));
        Case("process.startinfo.verb.nonshell", () => { var s = new ProcessStartInfo("cmd.exe") { Verb = "runas" }; return s.Verb; });
        Case("process.id.notstarted", () => new Process().Id);
        Case("process.hasexited.notstarted", () => new Process().HasExited);
        Case("process.stdout.notredirected", () => { var psi = new ProcessStartInfo("cmd.exe", "/c exit") { UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { p.WaitForExit(); return p.StandardOutput; } });
        Case("process.processname.notstarted", () => new Process().ProcessName);
        Case("process.exited.nothandler", () => new Process().EnableRaisingEvents);
        Case("process.tostring", () => new Process().ToString());
        Case("process.start.args.quote", () => { var psi = new ProcessStartInfo("cmd.exe", "/c echo \"a b\" c") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim(); } });
        Case("process.start.path.search", () => { var psi = new ProcessStartInfo("where", "cmd") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o.Trim().ToLowerInvariant(); } });
        Case("process.start.static", () => { using (var p = Process.Start("cmd.exe", "/c exit 5")) { p.WaitForExit(); return p.ExitCode; } });
        Case("process.start.cmd.args.null", () => { using (var p = Process.Start(new ProcessStartInfo("cmd.exe") { Arguments = null, UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true })) { p.StandardInput.WriteLine("exit 9"); p.WaitForExit(); return p.ExitCode; } });

        // EventSource / Contracts
        Case("eventsource.name", () => MyEs.Log.Name + ":" + MyEs.Log.Guid + ":" + MyEs.Log.IsEnabled());
        Case("eventsource.guid.name", () => EventSource.GetGuid(typeof(MyEs)) + ":" + EventSource.GetName(typeof(MyEs)));
        Case("eventsource.listener", () => { var l = new EL(); MyEs.Log.Hello("w"); MyEs.Log.Fail(3, "why"); var r = string.Join("|", l.Got.ToArray()); l.Dispose(); return r; });
        Case("eventsource.manifest", () => { var m = EventSource.GenerateManifest(typeof(MyEs), "x.dll"); return m.Length > 100 && m.Contains("DifftestSource") && m.Contains("Hello"); });
        Case("eventsource.settings", () => { var s = new EventSource("Plain"); return s.Name + ":" + s.Settings + ":" + s.IsEnabled(EventLevel.Error, EventKeywords.None); });
        Case("eventsource.name.null", () => new EventSource(null));
        Case("eventsource.currentthread", () => EventSource.CurrentThreadActivityId != Guid.Empty);
        Case("contract.require.ok", () => { Contract.Requires(true); return 1; });
        Case("contract.assert", () => { try { Contract.Assert(false, "msg"); return "none"; } catch (Exception e) { return e.GetType().FullName; } });
        Case("contract.event", () => { var got = ""; EventHandler<ContractFailedEventArgs> h = (s, e) => { got = e.FailureKind + ":" + e.Message + ":" + e.Condition; e.SetHandled(); }; Contract.ContractFailed += h; try { Contract.Assert(false, "msg"); } catch (Exception e) { got += "|" + e.GetType().Name; } finally { Contract.ContractFailed -= h; } return got; });
        Case("contract.kinds", () => J(Enum.GetValues(typeof(ContractFailureKind)).Cast<object>().Select(x => x + "=" + (int)x)));
        Case("contract.exception", () => { try { Contract.Assert(false); } catch (Exception e) { return e.GetType().FullName + ":" + e.Message; } return "n"; });

        // IsolatedStorage
        Case("isolated.user.app", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { using (var f = new IsolatedStorageFileStream("difftest_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".txt", FileMode.Create, s)) { f.WriteByte(1); } return s.Scope + ":" + (s.AvailableFreeSpace > 0) + ":" + s.GetFileNames("*difftest_*").Length; } });
        Case("isolated.roundtrip", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { var n = "rt.dat"; using (var w = new StreamWriter(new IsolatedStorageFileStream(n, FileMode.Create, s))) w.Write("héllo"); string r; using (var rd = new StreamReader(new IsolatedStorageFileStream(n, FileMode.Open, s))) r = rd.ReadToEnd(); var ex = s.FileExists(n); s.DeleteFile(n); return r + ":" + ex + ":" + s.FileExists(n); } });
        Case("isolated.dirs", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { s.CreateDirectory("d1/d2"); var r = s.DirectoryExists("d1/d2") + ":" + J(s.GetDirectoryNames("d*")); s.DeleteDirectory("d1/d2"); s.DeleteDirectory("d1"); return r; } });
        Case("isolated.missing", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) return new IsolatedStorageFileStream("nofile.x", FileMode.Open, s); });
        Case("isolated.badpath", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) return new IsolatedStorageFileStream("..\\x", FileMode.Create, s); });
        Case("isolated.delete.missing", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { s.DeleteFile("nonexistent.x"); return 1; } });
        Case("isolated.machine", () => { using (var s = IsolatedStorageFile.GetMachineStoreForAssembly()) return s.Scope; });
        Case("isolated.appdomain", () => { using (var s = IsolatedStorageFile.GetUserStoreForDomain()) return s.Scope; });
        Case("isolated.closed", () => { var s = IsolatedStorageFile.GetUserStoreForAssembly(); s.Close(); return s.FileExists("a"); });
        Case("isolated.quota", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) return (s.Quota > 0) + ":" + (s.UsedSize >= 0); });
        Case("isolated.movefile", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { using (new IsolatedStorageFileStream("mv1.x", FileMode.Create, s)) { } s.MoveFile("mv1.x", "mv2.x"); var r = s.FileExists("mv1.x") + ":" + s.FileExists("mv2.x"); s.DeleteFile("mv2.x"); return r; } });
        Case("isolated.copyfile", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { using (new IsolatedStorageFileStream("cp1.x", FileMode.Create, s)) { } s.CopyFile("cp1.x", "cp2.x"); var r = s.FileExists("cp1.x") + ":" + s.FileExists("cp2.x"); try { s.CopyFile("cp1.x", "cp2.x"); } catch (Exception e) { r += ":" + e.GetType().Name; } s.DeleteFile("cp1.x"); s.DeleteFile("cp2.x"); return r; } });
        Case("isolated.stream.props", () => { using (var s = IsolatedStorageFile.GetUserStoreForAssembly()) { using (var f = new IsolatedStorageFileStream("pr.x", FileMode.Create, s)) { f.Write(new byte[10], 0, 10); var r = f.Length + ":" + f.Position + ":" + f.CanRead + ":" + f.CanWrite + ":" + f.CanSeek + ":" + f.Name.Length.GetType().Name; f.Dispose(); s.DeleteFile("pr.x"); return r; } } });

        // BufferedStream
        Case("buffered.basic", () => { var m = new MemoryStream(); var b = new BufferedStream(m, 4); b.Write(new byte[] { 1, 2, 3 }, 0, 3); var a = m.Length; b.Write(new byte[] { 4, 5 }, 0, 2); var c = m.Length; b.Flush(); return a + ":" + c + ":" + m.Length + ":" + b.Position + ":" + b.Length; });
        Case("buffered.read", () => { var b = new BufferedStream(new MemoryStream(Enumerable.Range(0, 20).Select(q => (byte)q).ToArray()), 8); var buf = new byte[5]; var n = b.Read(buf, 0, 5); b.Seek(2, SeekOrigin.Begin); var x = b.ReadByte(); return n + ":" + Hex(buf) + ":" + x + ":" + b.Position; });
        Case("buffered.size.zero", () => new BufferedStream(new MemoryStream(), 0));
        Case("buffered.size.neg", () => new BufferedStream(new MemoryStream(), -1));
        Case("buffered.stream.null", () => new BufferedStream(null));
        Case("buffered.dispose.inner", () => { var m = new MemoryStream(); var b = new BufferedStream(m); b.Dispose(); return m.CanRead; });
        Case("buffered.closed", () => { var b = new BufferedStream(new MemoryStream()); b.Close(); return b.Length; });
        Case("buffered.setlength", () => { var m = new MemoryStream(); var b = new BufferedStream(m); b.SetLength(10); return m.Length + ":" + b.Length; });
        Case("buffered.seek.beyond", () => { var b = new BufferedStream(new MemoryStream(new byte[4])); b.Seek(10, SeekOrigin.Begin); return b.Position + ":" + b.ReadByte(); });
        Case("buffered.seek.neg", () => { var b = new BufferedStream(new MemoryStream(new byte[4])); return b.Seek(-1, SeekOrigin.Begin); });
        Case("buffered.write.readonly", () => { var b = new BufferedStream(new MemoryStream(new byte[4], false)); b.WriteByte(1); return b.Length; });
        Case("buffered.copyto", () => { var b = new BufferedStream(new MemoryStream(new byte[100])); var o = new MemoryStream(); b.CopyTo(o, 7); return o.Length; });
        Case("buffered.readwrite.mix", () => { var m = new MemoryStream(new byte[] { 1, 2, 3, 4, 5, 6 }); var b = new BufferedStream(m, 4); b.ReadByte(); b.WriteByte(9); b.Flush(); return Hex(m.ToArray()) + ":" + b.Position; });
        Case("buffered.async", () => { var m = new MemoryStream(); var b = new BufferedStream(m, 4); b.WriteAsync(new byte[] { 1, 2, 3, 4, 5 }, 0, 5).Wait(); b.FlushAsync().Wait(); return m.Length; });
        Case("buffered.args", () => { var b = new BufferedStream(new MemoryStream(new byte[4])); return b.Read(new byte[2], 1, 2); });
        Case("buffered.write.args", () => { var b = new BufferedStream(new MemoryStream(new byte[4])); b.Write(null, 0, 1); return 1; });
        Case("buffered.timeout", () => { var b = new BufferedStream(new MemoryStream()); return b.CanTimeout; });
        Case("buffered.timeout.get", () => { var b = new BufferedStream(new MemoryStream()); return b.ReadTimeout; });

        // UnmanagedMemory*
        Case("ums.basic", () => { var h = System.Runtime.InteropServices.Marshal.AllocHGlobal(16); try { unsafe_ums(h); return UmsTest(h); } finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(h); } });
        Case("ums.bad", () => { var h = System.Runtime.InteropServices.Marshal.AllocHGlobal(8); try { return UmsBad(h); } finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(h); } });
        Case("mmf.create", () => { var f = Path.GetTempFileName(); try { File.WriteAllBytes(f, new byte[64]); using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateFromFile(f, FileMode.Open)) using (var v = mm.CreateViewAccessor()) { v.Write(0, 123456789); return v.ReadInt32(0) + ":" + v.Capacity + ":" + v.CanRead + ":" + v.CanWrite + ":" + v.PointerOffset; } } finally { File.Delete(f); } });
        Case("mmf.named", () => { using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew("difftest_mmf_" + Environment.TickCount, 4096)) using (var s = mm.CreateViewStream()) { s.WriteByte(5); s.Position = 0; return s.ReadByte() + ":" + s.Length + ":" + s.Capacity; } });
        Case("mmf.crossprocess", () => { var name = "difftest_mmf_x" + Environment.TickCount; using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(name, 4096)) using (var v = mm.CreateViewAccessor()) { v.Write(0, 41); var psi = new ProcessStartInfo(System.Reflection.Assembly.GetEntryAssembly().Location.ToLowerInvariant().Contains("monohost") ? System.Reflection.Assembly.GetEntryAssembly().Location : System.Reflection.Assembly.GetEntryAssembly().Location, "mmfchild " + name) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o + ":" + v.ReadInt32(4); } } });
        Case("mmf.openexisting.missing", () => System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting("difftest_nonexistent_mmf"));
        Case("mmf.create.zerolength", () => { var f = Path.GetTempFileName(); try { return System.IO.MemoryMappedFiles.MemoryMappedFile.CreateFromFile(f, FileMode.Open); } finally { File.Delete(f); } });
        Case("mmf.view.offset", () => { using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(null, 8192)) using (var v = mm.CreateViewAccessor(4096, 100)) return v.Capacity + ":" + v.PointerOffset; });
        Case("mmf.view.bad", () => { using (var mm = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(null, 100)) return mm.CreateViewAccessor(0, 1 << 20).Capacity; });

        // Globalization pieces
        Case("idn.ascii", () => { var i = new IdnMapping(); return i.GetAscii("b\u00fccher.de") + ":" + i.GetAscii("\u4f8b\u3048.jp") + ":" + i.GetAscii("a.b") + ":" + i.GetAscii("") + ":" + i.GetAscii("x\u00e9") + ":" + i.GetAscii("EXAMPLE.com"); });
        Case("idn.unicode", () => { var i = new IdnMapping(); return i.GetUnicode("xn--bcher-kva.de") + ":" + i.GetUnicode("xn--r8jz45g.jp") + ":" + i.GetUnicode("abc") + ":" + i.GetUnicode("XN--BCHER-KVA.de"); });
        Case("idn.bad.dot", () => new IdnMapping().GetAscii("a..b"));
        Case("idn.bad.long", () => new IdnMapping().GetAscii(new string('a', 64)));
        Case("idn.bad.hyphen", () => new IdnMapping().GetAscii("-a.com"));
        Case("idn.bad.hyphen2", () => new IdnMapping().GetAscii("a-.com"));
        Case("idn.bad.null", () => new IdnMapping().GetAscii(null));
        Case("idn.bad.unicode", () => new IdnMapping().GetUnicode("xn--"));
        Case("idn.bad.punycode", () => new IdnMapping().GetUnicode("xn--a-\u00e9"));
        Case("idn.props", () => { var i = new IdnMapping(); i.AllowUnassigned = true; i.UseStd3AsciiRules = true; return i.AllowUnassigned + ":" + i.UseStd3AsciiRules; });
        Case("idn.std3", () => { var i = new IdnMapping { UseStd3AsciiRules = true }; return i.GetAscii("a_b.com"); });
        Case("idn.std3.off", () => { var i = new IdnMapping(); return i.GetAscii("a_b.com"); });
        Case("idn.dots", () => new IdnMapping().GetAscii("a\u3002b\uff0ec"));
        Case("idn.trailing.dot", () => new IdnMapping().GetAscii("a.b."));
        Case("idn.index", () => new IdnMapping().GetAscii("abc.d\u00e9", 2));
        Case("idn.index.bad", () => new IdnMapping().GetAscii("abc", 5));
        Case("idn.equals", () => new IdnMapping().Equals(new IdnMapping()) + ":" + new IdnMapping().GetHashCode().GetType().Name);
        Case("idn.nfkc", () => new IdnMapping().GetAscii("\uff21\uff22.com"));
        Case("idn.mixed.case.ace", () => new IdnMapping().GetUnicode("xn--BCHER-kva.de"));
        Case("idn.emoji", () => new IdnMapping().GetAscii("\U0001F600.com"));
        Case("idn.longlabel.unicode", () => new IdnMapping().GetAscii(new string('\u00e9', 60)));
        Case("region.us", () => { var r = new RegionInfo("US"); return r.Name + ":" + r.EnglishName + ":" + r.TwoLetterISORegionName + ":" + r.ThreeLetterISORegionName + ":" + r.CurrencySymbol + ":" + r.ISOCurrencySymbol + ":" + r.IsMetric + ":" + r.CurrencyEnglishName + ":" + r.GeoId; });
        Case("region.pl", () => { var r = new RegionInfo("pl-PL"); return r.Name + ":" + r.EnglishName + ":" + r.NativeName + ":" + r.CurrencySymbol + ":" + r.ISOCurrencySymbol + ":" + r.DisplayName + ":" + r.CurrencyNativeName + ":" + r.ThreeLetterWindowsRegionName; });
        Case("region.bad", () => new RegionInfo("zz-ZZ"));
        Case("region.bad.neutral", () => new RegionInfo("en"));
        Case("region.lcid", () => { var r = new RegionInfo(0x0415); return r.Name + ":" + r.EnglishName; });
        Case("region.lcid.neutral", () => new RegionInfo(9));
        Case("region.lcid.invariant", () => new RegionInfo(127));
        Case("region.current", () => RegionInfo.CurrentRegion.Name);
        Case("region.tostring", () => new RegionInfo("DE").ToString() + ":" + new RegionInfo("DE").Equals(new RegionInfo("de")) + ":" + (new RegionInfo("DE").GetHashCode() == new RegionInfo("de").GetHashCode()));
        Case("region.many", () => string.Join("|", new[] { "JP", "CN", "BR", "RU", "FR", "IN", "SA", "IL", "TR", "EG", "ZA", "MX", "KR", "AU", "CA", "CH", "GB", "IE", "SE", "NO" }.Select(c => { var r = new RegionInfo(c); return r.ISOCurrencySymbol + "," + r.CurrencySymbol + "," + r.IsMetric + "," + r.GeoId + "," + r.ThreeLetterISORegionName + "," + r.EnglishName; }).ToArray()));
        Case("region.many2", () => string.Join("|", new[] { "ja-JP", "zh-CN", "pt-BR", "ru-RU", "fr-FR", "hi-IN", "ar-SA", "he-IL", "tr-TR", "es-MX", "ko-KR", "en-AU", "de-CH", "en-GB", "sv-SE" }.Select(c => { var r = new RegionInfo(c); return r.NativeName + "," + r.CurrencyNativeName + "," + r.DisplayName + "," + r.ThreeLetterWindowsRegionName; }).ToArray()));
        Case("stringinfo.basic", () => { var s = new StringInfo("a\u0301b\U0001F600c"); return s.LengthInTextElements + ":" + s.SubstringByTextElements(1, 2).Length + ":" + s.String.Length + ":" + s.GetHashCode().GetType().Name; });
        Case("stringinfo.elements", () => { var e = StringInfo.GetTextElementEnumerator("a\u0301\U0001F600\r\nb"); var l = new List<string>(); while (e.MoveNext()) l.Add(e.ElementIndex + "=" + ((string)e.Current).Length + "/" + e.GetTextElement().Length); return string.Join(",", l.ToArray()); });
        Case("stringinfo.parse", () => J(StringInfo.ParseCombiningCharacters("a\u0301b\u0308\u0308c")));
        Case("stringinfo.next", () => StringInfo.GetNextTextElement("\u0e01\u0e33x") + ":" + StringInfo.GetNextTextElement("\r\n").Length + ":" + StringInfo.GetNextTextElement("\ud800x").Length);
        Case("stringinfo.next.empty", () => StringInfo.GetNextTextElement("").Length);
        Case("stringinfo.next.index", () => StringInfo.GetNextTextElement("abc", 5));
        Case("stringinfo.hangul", () => { var e = StringInfo.GetTextElementEnumerator("\u1100\u1161\u11a8\uac00\u11a8x"); var n = 0; while (e.MoveNext()) n++; return n; });
        Case("stringinfo.indic", () => { var e = StringInfo.GetTextElementEnumerator("\u0915\u094d\u0937\u093f\u0e01\u0e48\u0e33"); var n = 0; while (e.MoveNext()) n++; return n; });
        Case("stringinfo.flags", () => { var e = StringInfo.GetTextElementEnumerator("\U0001F1E9\U0001F1EA\U0001F1FA\U0001F1F8"); var n = 0; while (e.MoveNext()) n++; return n; });
        Case("stringinfo.emoji.zwj", () => { var e = StringInfo.GetTextElementEnumerator("\U0001F468\u200d\U0001F469\u200d\U0001F467"); var n = 0; while (e.MoveNext()) n++; return n; });
        Case("stringinfo.emoji.mod", () => { var e = StringInfo.GetTextElementEnumerator("\U0001F44D\U0001F3FD"); var n = 0; while (e.MoveNext()) n++; return n; });
        Case("stringinfo.ctor.null", () => new StringInfo(null).String);
        Case("stringinfo.ctor.set", () => { var s = new StringInfo(); s.String = null; return 1; });
        Case("stringinfo.substring.bad", () => new StringInfo("abc").SubstringByTextElements(5));
        Case("stringinfo.substring.len", () => new StringInfo("abc").SubstringByTextElements(1, 5));
        Case("stringinfo.enum.reset", () => { var e = StringInfo.GetTextElementEnumerator("ab"); e.MoveNext(); e.MoveNext(); var f = e.MoveNext(); e.Reset(); e.MoveNext(); return f + ":" + e.ElementIndex; });
        Case("stringinfo.enum.before", () => StringInfo.GetTextElementEnumerator("ab").Current);
        Case("stringinfo.enum.after", () => { var e = StringInfo.GetTextElementEnumerator("a"); e.MoveNext(); e.MoveNext(); return e.Current; });
        Case("stringinfo.enum.index.before", () => StringInfo.GetTextElementEnumerator("ab").ElementIndex);
        Case("stringinfo.enum.start", () => { var e = StringInfo.GetTextElementEnumerator("ab", 1); e.MoveNext(); return e.ElementIndex + ":" + e.Current; });
        Case("stringinfo.enum.start.bad", () => StringInfo.GetTextElementEnumerator("ab", 3));
        Case("stringinfo.enum.null", () => StringInfo.GetTextElementEnumerator(null));
        Case("stringinfo.parse.null", () => StringInfo.ParseCombiningCharacters(null));

        // Concurrent / misc framework types
        Case("partitioner.range", () => J(Partitioner.Create(0, 10, 3).GetPartitions(2).SelectMany(p => { var l = new List<string>(); using (p) while (p.MoveNext()) l.Add(p.Current.Item1 + "-" + p.Current.Item2); return l; })));
        Case("partitioner.range.dyn", () => { var d = Partitioner.Create(0, 10, 4).GetDynamicPartitions(); var l = new List<string>(); foreach (var x in d) l.Add(x.Item1 + "-" + x.Item2); return string.Join(",", l.ToArray()) + ":" + Partitioner.Create(0, 10, 4).SupportsDynamicPartitions; });
        Case("partitioner.range.default", () => { var l = Partitioner.Create(0, 100000).GetDynamicPartitions().Take(3).Select(x => x.Item1 + "-" + x.Item2); return string.Join(",", l.ToArray()); });
        Case("partitioner.range.bad", () => Partitioner.Create(5, 1));
        Case("partitioner.range.size.bad", () => Partitioner.Create(0, 10, 0));
        Case("partitioner.list", () => { var p = Partitioner.Create(new List<int> { 1, 2, 3, 4, 5, 6, 7 }, true); var ps = p.GetPartitions(3); return string.Join("|", ps.Select(x => { var l = new List<int>(); using (x) while (x.MoveNext()) l.Add(x.Current); return string.Join(",", l.Select(i => i.ToString()).ToArray()); }).ToArray()); });
        Case("partitioner.array.ordered", () => { var p = Partitioner.Create(new[] { 1, 2, 3, 4, 5 }, false); return p.KeysOrderedAcrossPartitions + ":" + p.KeysOrderedInEachPartition + ":" + p.KeysNormalized; });
        Case("partitioner.enumerable", () => { var p = Partitioner.Create(Enumerable.Range(0, 10)); var ps = p.GetPartitions(2); var n = 0; foreach (var x in ps) using (x) while (x.MoveNext()) n++; return n + ":" + p.SupportsDynamicPartitions; });
        Case("partitioner.enumerable.nobuffer", () => { var p = Partitioner.Create(Enumerable.Range(0, 10), EnumerablePartitionerOptions.NoBuffering); return p.GetOrderablePartitions(2).Count; });
        Case("partitioner.parts.bad", () => Partitioner.Create(new[] { 1 }).GetPartitions(0));
        Case("progress.basic", () => { var l = new List<int>(); var ev = new ManualResetEvent(false); var p = new Progress<int>(x => { lock (l) l.Add(x); ev.Set(); }); ((IProgress<int>)p).Report(5); ev.WaitOne(5000); return J(l); });
        Case("progress.null", () => new Progress<int>(null));
        Case("progress.event", () => { var ev = new ManualResetEvent(false); var got = 0; var p = new Progress<int>(); p.ProgressChanged += (s, v) => { got = v; ev.Set(); }; ((IProgress<int>)p).Report(8); ev.WaitOne(5000); return got; });
        Case("lazy.basic", () => { var n = 0; var l = new Lazy<int>(() => ++n); var a = l.IsValueCreated; var v = l.Value + l.Value; return a + ":" + v + ":" + l.IsValueCreated + ":" + l.ToString(); });
        Case("lazy.exception", () => { var n = 0; var l = new Lazy<int>(() => { n++; throw new InvalidOperationException("boom" + n); }); string r = ""; for (int i = 0; i < 2; i++) try { var v = l.Value; } catch (Exception e) { r += e.Message + ";"; } return r + l.IsValueCreated; });
        Case("lazy.exception.nocache", () => { var n = 0; var l = new Lazy<int>(() => { n++; throw new InvalidOperationException("boom" + n); }, LazyThreadSafetyMode.PublicationOnly); string r = ""; for (int i = 0; i < 2; i++) try { var v = l.Value; } catch (Exception e) { r += e.Message + ";"; } return r; });
        Case("lazy.recursion", () => { Lazy<int> l = null; l = new Lazy<int>(() => l.Value); return l.Value; });
        Case("lazy.tostring.notcreated", () => new Lazy<int>(() => 1).ToString());
        Case("lazy.mode", () => { var l = new Lazy<int>(() => 1, LazyThreadSafetyMode.None); return l.Value; });
        Case("lazy.mode.bad", () => new Lazy<int>(() => 1, (LazyThreadSafetyMode)9));
        Case("lazy.null.func", () => new Lazy<int>((Func<int>)null));
        Case("lazy.default.ctor", () => { var l = new Lazy<List<int>>(); return l.Value.Count; });
        Case("lazy.default.ctor.nodefault", () => { var l = new Lazy<NoDefault>(); return l.Value; });
        Case("tuple.basic", () => { var t = Tuple.Create(1, "a", 2.5); return t.ToString() + ":" + t.GetHashCode().GetType().Name + ":" + t.Equals(Tuple.Create(1, "a", 2.5)) + ":" + ((IComparable)t).CompareTo(Tuple.Create(1, "b", 0.0)); });
        Case("tuple.compare.bad", () => ((IComparable)Tuple.Create(1)).CompareTo(Tuple.Create("a")));
        Case("tuple.compare.size", () => ((IComparable)Tuple.Create(1)).CompareTo(Tuple.Create(1, 2)));
        Case("tuple.structural", () => ((IStructuralEquatable)Tuple.Create(1, 2)).Equals(Tuple.Create(1, 2), StructuralComparisons.StructuralEqualityComparer) + ":" + ((IStructuralComparable)Tuple.Create(1, 2)).CompareTo(Tuple.Create(1, 3), Comparer<object>.Default));
        Case("tuple.rest", () => { var t = new Tuple<int, int, int, int, int, int, int, Tuple<int, int>>(1, 2, 3, 4, 5, 6, 7, Tuple.Create(8, 9)); return t.ToString() + ":" + t.Rest.Item2; });
        Case("tuple.rest.bad", () => new Tuple<int, int, int, int, int, int, int, int>(1, 2, 3, 4, 5, 6, 7, 8));
        Case("tuple.null.item", () => Tuple.Create<string, string>(null, null).ToString() + ":" + Tuple.Create<string>(null).GetHashCode());
        Case("tuple.hash", () => Tuple.Create(1, 2).GetHashCode() + ":" + Tuple.Create("a", "b").GetHashCode() + ":" + Tuple.Create(1).GetHashCode() + ":" + Tuple.Create(1, 2, 3).GetHashCode());
        Case("valuetuple.basic", () => { var t = (1, "a"); return t.ToString() + ":" + t.Equals((1, "a")) + ":" + t.CompareTo((1, "b")); });
        Case("structcomp", () => { var c = StructuralComparisons.StructuralComparer; return c.Compare(new[] { 1, 2 }, new[] { 1, 3 }) + ":" + StructuralComparisons.StructuralEqualityComparer.Equals(new[] { 1 }, new[] { 1 }); });
        Case("structcomp.hash", () => StructuralComparisons.StructuralEqualityComparer.GetHashCode(new[] { 1, 2 }) + ":" + StructuralComparisons.StructuralEqualityComparer.GetHashCode(new[] { 2, 1 }));
        Case("array.structural", () => ((IStructuralEquatable)new[] { 1, 2 }).Equals(new[] { 1, 2 }, EqualityComparer<int>.Default) + ":" + ((IStructuralEquatable)new[] { 1, 2 }).GetHashCode(EqualityComparer<int>.Default));
        Case("weakref.basic", () => { var o = new object(); var w = new WeakReference(o); var a = w.IsAlive + ":" + w.TrackResurrection + ":" + (w.Target == o); GC.KeepAlive(o); return a; });
        Case("weakref.collected", () => { var w = MakeWeak(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return w.IsAlive + ":" + (w.Target == null); });
        Case("weakref.generic", () => { var o = new object(); var w = new WeakReference<object>(o); object t; var r = w.TryGetTarget(out t); GC.KeepAlive(o); return r + ":" + (t == o); });
        Case("weakref.generic.collected", () => { var w = MakeWeakG(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); object t; return w.TryGetTarget(out t); });
        Case("weakref.settarget", () => { var w = new WeakReference(null); w.Target = "x"; return w.Target + ":" + w.IsAlive; });
        Case("gc.basic", () => GC.MaxGeneration + ":" + GC.GetGeneration(new object()) + ":" + GC.GetGeneration(1) + ":" + (GC.GetTotalMemory(false) > 0) + ":" + GC.CollectionCount(0).GetType().Name);
        Case("gc.collect.bad", () => { GC.Collect(-1); return 1; });
        Case("gc.collect.gen.big", () => { GC.Collect(5); return 1; });
        Case("gc.collect.mode.bad", () => { GC.Collect(0, (GCCollectionMode)9); return 1; });
        Case("gc.addpressure.bad", () => { GC.AddMemoryPressure(0); return 1; });
        Case("gc.removepressure.bad", () => { GC.RemoveMemoryPressure(1 << 20); return 1; });
        Case("gc.suppress.null", () => { GC.SuppressFinalize(null); return 1; });
        Case("gc.reregister.null", () => { GC.ReRegisterForFinalize(null); return 1; });
        Case("gc.latency", () => System.Runtime.GCSettings.LatencyMode + ":" + System.Runtime.GCSettings.IsServerGC);
        Case("gc.nogcregion", () => { var r = GC.TryStartNoGCRegion(1 << 20); if (r) GC.EndNoGCRegion(); return r; });
        Case("gc.endnogcregion.bad", () => { GC.EndNoGCRegion(); return 1; });
        Case("gc.getgeneration.weak", () => GC.GetGeneration(new WeakReference(new object())));
        Case("gc.alloc.handle", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc("x"); var r = h.IsAllocated + ":" + h.Target; h.Free(); return r + ":" + h.IsAllocated; });
        Case("gc.handle.pinned.bad", () => System.Runtime.InteropServices.GCHandle.Alloc("x", System.Runtime.InteropServices.GCHandleType.Pinned));
        Case("gc.handle.pinned.array", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc(new int[4], System.Runtime.InteropServices.GCHandleType.Pinned); var r = h.AddrOfPinnedObject() != IntPtr.Zero; h.Free(); return r; });
        Case("gc.handle.free.twice", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc("x"); h.Free(); h.Free(); return 1; });
        Case("gc.handle.target.freed", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc("x"); h.Free(); return h.Target; });
        Case("gc.handle.fromintptr", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc("abc"); var p = System.Runtime.InteropServices.GCHandle.ToIntPtr(h); var h2 = System.Runtime.InteropServices.GCHandle.FromIntPtr(p); var r = h2.Target; h.Free(); return r; });
        Case("gc.handle.fromintptr.zero", () => System.Runtime.InteropServices.GCHandle.FromIntPtr(IntPtr.Zero));
        Case("gc.handle.equals", () => { var h = System.Runtime.InteropServices.GCHandle.Alloc("abc"); var r = h.Equals(h) + ":" + (h == System.Runtime.InteropServices.GCHandle.FromIntPtr((IntPtr)h)); h.Free(); return r; });

        // Environment / StackTrace
        Case("env.basic", () => Environment.NewLine.Length + ":" + Environment.Is64BitProcess + ":" + Environment.Is64BitOperatingSystem + ":" + Environment.ProcessorCount.GetType().Name + ":" + Environment.UserInteractive + ":" + Environment.HasShutdownStarted + ":" + Environment.TickCount.GetType().Name + ":" + Environment.SystemPageSize + ":" + Environment.CurrentManagedThreadId.GetType().Name);
        Case("env.os", () => Environment.OSVersion.Platform + ":" + Environment.OSVersion.Version.Major + ":" + Environment.OSVersion.ServicePack.Length.GetType().Name + ":" + (Environment.OSVersion.VersionString.StartsWith("Microsoft Windows NT")));
        Case("env.clr.version", () => Environment.Version.Major + "." + Environment.Version.Minor);
        Case("env.dirs", () => Environment.SystemDirectory.ToLowerInvariant() + ":" + Environment.GetFolderPath(Environment.SpecialFolder.System).ToLowerInvariant() + ":" + Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant() + ":" + Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).ToLowerInvariant() + ":" + Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86).ToLowerInvariant() + ":" + Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData).ToLowerInvariant());
        Case("env.dirs.user", () => Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Programs)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Startup)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Favorites)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Recent)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.SendTo)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Templates)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.InternetCache)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Cookies)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.History)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.Fonts)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.AdminTools)) + ":" + Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
        Case("env.dirs.common", () => string.Join("|", new[] { Environment.SpecialFolder.CommonProgramFiles, Environment.SpecialFolder.CommonProgramFilesX86, Environment.SpecialFolder.CommonStartMenu, Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.CommonStartup, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonDocuments, Environment.SpecialFolder.CommonTemplates, Environment.SpecialFolder.CommonMusic, Environment.SpecialFolder.CommonPictures, Environment.SpecialFolder.CommonVideos, Environment.SpecialFolder.CommonAdminTools, Environment.SpecialFolder.SystemX86, Environment.SpecialFolder.Resources, Environment.SpecialFolder.LocalizedResources, Environment.SpecialFolder.CDBurning, Environment.SpecialFolder.NetworkShortcuts, Environment.SpecialFolder.PrinterShortcuts, Environment.SpecialFolder.MyComputer, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Personal, Environment.SpecialFolder.CommonOemLinks, Environment.SpecialFolder.ProgramFilesX86 }.Select(f => f + "=" + Environment.GetFolderPath(f).ToLowerInvariant()).ToArray()));
        Case("env.dirs.create", () => Environment.GetFolderPath(Environment.SpecialFolder.Desktop, Environment.SpecialFolderOption.DoNotVerify).Length > 0);
        Case("env.dirs.bad", () => Environment.GetFolderPath((Environment.SpecialFolder)12345));
        Case("env.vars", () => { Environment.SetEnvironmentVariable("DIFF_A", "1"); var r = Environment.GetEnvironmentVariable("diff_a") + ":" + Environment.ExpandEnvironmentVariables("%DIFF_A%x%NOPE_X%") + ":" + Environment.GetEnvironmentVariables().Contains("DIFF_A"); Environment.SetEnvironmentVariable("DIFF_A", null); return r + ":" + Environment.GetEnvironmentVariable("DIFF_A"); });
        Case("env.vars.empty", () => { Environment.SetEnvironmentVariable("DIFF_B", ""); return Environment.GetEnvironmentVariable("DIFF_B") == null; });
        Case("env.vars.bad", () => { Environment.SetEnvironmentVariable("A=B", "1"); return 1; });
        Case("env.vars.bad.empty", () => { Environment.SetEnvironmentVariable("", "1"); return 1; });
        Case("env.vars.bad.null", () => { Environment.SetEnvironmentVariable(null, "1"); return 1; });
        Case("env.vars.bad.nul", () => { Environment.SetEnvironmentVariable("A\0B", "1"); return 1; });
        Case("env.vars.long", () => { Environment.SetEnvironmentVariable("DIFF_C", new string('x', 40000)); var r = Environment.GetEnvironmentVariable("DIFF_C").Length; Environment.SetEnvironmentVariable("DIFF_C", null); return r; });
        Case("env.vars.target.user", () => { Environment.SetEnvironmentVariable("DIFF_D", "v", EnvironmentVariableTarget.User); var r = Environment.GetEnvironmentVariable("DIFF_D", EnvironmentVariableTarget.User) + ":" + Environment.GetEnvironmentVariable("DIFF_D"); Environment.SetEnvironmentVariable("DIFF_D", null, EnvironmentVariableTarget.User); return r; });
        Case("env.vars.target.machine.get", () => Environment.GetEnvironmentVariable("windir", EnvironmentVariableTarget.Machine) + ":" + (Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine) != null));
        Case("env.vars.process.dict", () => Environment.GetEnvironmentVariables(EnvironmentVariableTarget.Process).Count > 3);
        Case("env.vars.user.dict", () => Environment.GetEnvironmentVariables(EnvironmentVariableTarget.User).GetType().Name);
        Case("env.expand.bad", () => Environment.ExpandEnvironmentVariables(null));
        Case("env.expand.cases", () => Environment.ExpandEnvironmentVariables("%") + "|" + Environment.ExpandEnvironmentVariables("%%") + "|" + Environment.ExpandEnvironmentVariables("%windir") + "|" + Environment.ExpandEnvironmentVariables("a%WINDIR%b%SYSTEMROOT%").ToLowerInvariant() + "|" + Environment.ExpandEnvironmentVariables("%NOPE_Y%x%WINDIR%").ToLowerInvariant());
        Case("env.cmdline", () => Environment.CommandLine.Length > 0 && Environment.GetCommandLineArgs().Length >= 1);
        Case("env.machine", () => (Environment.MachineName.Length > 0) + ":" + (Environment.UserName.Length > 0) + ":" + (Environment.UserDomainName.Length > 0));
        Case("env.curdir", () => { var o = Environment.CurrentDirectory; Environment.CurrentDirectory = Environment.SystemDirectory; var r = Environment.CurrentDirectory.ToLowerInvariant() + ":" + Directory.GetCurrentDirectory().ToLowerInvariant(); Environment.CurrentDirectory = o; return r; });
        Case("env.curdir.bad", () => { Environment.CurrentDirectory = @"C:\nonexistent_dir_xyz"; return 1; });
        Case("env.curdir.file", () => { var f = Path.GetTempFileName(); try { Environment.CurrentDirectory = f; return 1; } finally { File.Delete(f); } });
        Case("env.curdir.empty", () => { Environment.CurrentDirectory = ""; return 1; });
        Case("env.curdir.null", () => { Environment.CurrentDirectory = null; return 1; });
        Case("env.logicaldrives", () => Environment.GetLogicalDrives().Any(d => d.ToUpperInvariant() == @"C:\"));
        Case("env.exit.code", () => { Environment.ExitCode = 3; var r = Environment.ExitCode; Environment.ExitCode = 0; return r; });
        Case("env.stacktrace", () => Environment.StackTrace.Contains("Environment.get_StackTrace") || Environment.StackTrace.Contains("get_StackTrace"));
        Case("env.workingset", () => Environment.WorkingSet > 0);
        Case("env.version.build", () => Environment.Version.Build + ":" + Environment.Version.Revision.GetType().Name);
        Case("stack.basic", () => { var st = new StackTrace(false); var f = st.GetFrame(0); return st.FrameCount > 0 && f.GetMethod() != null; });
        Case("stack.skip", () => { var a = new StackTrace(0, false).FrameCount; var b = new StackTrace(1, false).FrameCount; return a - b; });
        Case("stack.method.names", () => { var st = new StackTrace(false); return st.GetFrame(0).GetMethod().Name.Length > 0; });
        Case("stack.exception", () => { try { Thrower(); } catch (Exception e) { var st = new StackTrace(e, false); return st.FrameCount + ":" + st.GetFrame(0).GetMethod().Name + ":" + e.StackTrace.Split('\n')[0].Trim().Split('(')[0]; } return ""; });
        Case("stack.exception.string", () => { try { Thrower(); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim(); } return ""; });
        Case("stack.exception.lines", () => { try { Thrower2(); } catch (Exception e) { return string.Join("|", e.StackTrace.Split('\n').Select(l => l.Trim()).Where(l => l.Contains("Thrower")).Select(l => System.Text.RegularExpressions.Regex.Replace(l, @" in .*", "")).ToArray()); } return ""; });
        Case("stack.exception.nested.type", () => { try { new NestedThrower().Go<int>(5); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.lambda", () => { try { Action a = () => { throw new Exception("x"); }; a(); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.ctor", () => { try { new ThrowCtor(); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.property", () => { try { var x = new ThrowCtor(0).Prop; } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.static", () => { try { var x = ThrowCtor.StaticProp; } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.generic.method", () => { try { GenThrow<string, int>("a", 1); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.params", () => { try { ParamThrow(1, "a", new[] { 1 }, null, 2.5, 'c', new object(), true, 3L); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.ref", () => { try { int i = 0; string s = ""; RefThrow(ref i, out s); } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.iterator", () => { try { foreach (var x in Iter()) { } } catch (Exception e) { return e.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.async", () => { try { AsyncThrow().Wait(); } catch (AggregateException e) { return e.InnerException.StackTrace.Split('\n')[0].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.rethrow", () => { try { try { Thrower(); } catch { throw; } } catch (Exception e) { return e.StackTrace.Split('\n').Length + ":" + e.StackTrace.Contains("---"); } return ""; });
        Case("stack.exception.rethrow.ex", () => { try { try { Thrower(); } catch (Exception e0) { throw e0; } } catch (Exception e) { return e.StackTrace.Split('\n').Length; } return ""; });
        Case("stack.exception.inner.trace", () => { try { try { Thrower(); } catch (Exception e0) { throw new Exception("o", e0); } } catch (Exception e) { return e.StackTrace.Split('\n').Length + ":" + e.InnerException.StackTrace.Split('\n').Length; } return ""; });
        Case("stack.exception.tostring", () => { try { Thrower(); } catch (Exception e) { var s = e.ToString().Split('\n'); return s[0].Trim() + "|" + s[1].Trim().Split(new[] { " in " }, StringSplitOptions.None)[0]; } return ""; });
        Case("stack.exception.targetsite", () => { try { Thrower(); } catch (Exception e) { return e.TargetSite.Name + ":" + e.TargetSite.DeclaringType.Name + ":" + e.Source; } return ""; });
        Case("stack.exception.data", () => { var e = new Exception("x"); e.Data["k"] = 1; return e.Data.Count + ":" + e.Data.IsReadOnly + ":" + e.Data.GetType().Name; });
        Case("stack.exception.data.bad", () => { var e = new Exception("x"); e.Data[new object()] = new object(); return 1; });
        Case("stack.exception.hresult", () => new Exception().HResult + ":" + new ArgumentException().HResult + ":" + new IOException().HResult + ":" + new FileNotFoundException().HResult + ":" + new InvalidOperationException().HResult + ":" + new NullReferenceException().HResult + ":" + new DivideByZeroException().HResult + ":" + new OverflowException().HResult + ":" + new NotImplementedException().HResult + ":" + new TimeoutException().HResult + ":" + new UnauthorizedAccessException().HResult + ":" + new OutOfMemoryException().HResult + ":" + new StackOverflowException().HResult + ":" + new FormatException().HResult + ":" + new InvalidCastException().HResult + ":" + new KeyNotFoundException().HResult + ":" + new ObjectDisposedException("x").HResult + ":" + new NotSupportedException().HResult + ":" + new IndexOutOfRangeException().HResult + ":" + new ArgumentOutOfRangeException().HResult + ":" + new ArgumentNullException().HResult + ":" + new PathTooLongException().HResult + ":" + new DirectoryNotFoundException().HResult + ":" + new EndOfStreamException().HResult + ":" + new Win32Exception(5).HResult);
        Case("stack.full.generic.class", () => TraceOf(() => new GenC<int>().M(1, new List<int>(), new int[0], ref gint)));
        Case("stack.full.generic.class.ref", () => TraceOf(() => new GenC<string>().M("a", null, null, ref gstr)));
        Case("stack.full.generic.method", () => TraceOf(() => new GenC<int>().G<string, List<int>>("a", null)));
        Case("stack.full.nested", () => TraceOf(() => new Outer.Inner().M(1)));
        Case("stack.full.explicit.iface", () => TraceOf(() => ((IFoo)new FooImpl()).Do(2)));
        Case("stack.full.static.ctor", () => TraceOf(() => { var x = StaticBoom.V; }));
        Case("stack.full.params.types", () => TraceOf(() => TypesThrow(1, 2L, "s", new[] { "a" }, new int[2, 2], null, (object)null, 'c', 1.5f, 2.5, true, (byte)1, null, null, null, null)));
        Case("stack.full.async.wait", () => TraceOf(() => AsyncFoo().Wait()));
        Case("stack.full.async.getresult", () => TraceOf(() => AsyncFoo().GetAwaiter().GetResult()));
        Case("stack.full.async.nested", () => TraceOf(() => AsyncOuter().Wait()));
        Case("stack.full.rethrow.dispatch", () => TraceOf(() => { try { Thrower2(); } catch (Exception e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e).Throw(); } }));
        Case("stack.full.rethrow.throw", () => TraceOf(() => { try { Thrower2(); } catch { throw; } }));
        Case("stack.full.inner", () => { try { try { Thrower2(); } catch (Exception e) { throw new Exception("outer", e); } } catch (Exception e) { return Filt(e.ToString()); } return ""; });
        Case("stack.full.aggregate", () => { try { Task.Run(() => Thrower2()).Wait(); } catch (Exception e) { return Filt(e.ToString()); } return ""; });
        Case("stack.full.lambda.nested", () => TraceOf(() => { Action a = () => { Action b = () => Thrower2(); b(); }; a(); }));
        Case("stack.full.delegate.invoke", () => TraceOf(() => { Action a = Thrower2; a.DynamicInvoke(); }));
        Case("stack.full.reflection.invoke", () => TraceOf(() => typeof(P).GetMethod("Thrower2", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null)));
        Case("stack.full.linq", () => TraceOf(() => new[] { 1, 2 }.Select(i => { Thrower2(); return i; }).ToList()));
        Case("stack.full.finalizer.dispose", () => TraceOf(() => { using (new DispThrow()) { } }));
        Case("stack.full.property.indexer", () => TraceOf(() => { var x = new Indexer()[3]; }));
        Case("stack.full.operator", () => TraceOf(() => { var x = new Indexer() + new Indexer(); }));
        Case("stack.full.event", () => TraceOf(() => { var i = new Indexer(); i.E += (s, e) => Thrower2(); i.Raise(); }));
        Case("stack.full.threadpool", () => { Exception ex = null; var ev = new ManualResetEvent(false); ThreadPool.QueueUserWorkItem(_ => { try { Thrower2(); } catch (Exception e) { ex = e; } ev.Set(); }); ev.WaitOne(); return Filt(ex.StackTrace); });
        Case("stack.full.tostring.frames", () => { try { Thrower2(); } catch (Exception e) { var st = new StackTrace(e, false); return string.Join("|", st.GetFrames().Select(f => f.GetMethod().Name + ":" + (f.GetFileName() == null) + ":" + f.GetILOffset().GetType().Name).ToArray()); } return ""; });
        Case("stack.frame.tostring", () => { var f = new StackFrame(0, false); return f.GetMethod().Name + ":" + f.GetFileName() + ":" + f.GetFileLineNumber() + ":" + f.GetFileColumnNumber(); });
        Case("stack.frame.skip", () => new StackFrame(1000).GetMethod() == null);
        Case("stack.exception.messages", () => string.Join("|", new Exception[] { new Exception(), new ArgumentException(), new IOException(), new FileNotFoundException(), new InvalidOperationException(), new NullReferenceException(), new DivideByZeroException(), new OverflowException(), new NotImplementedException(), new TimeoutException(), new UnauthorizedAccessException(), new OutOfMemoryException(), new FormatException(), new InvalidCastException(), new KeyNotFoundException(), new ObjectDisposedException(null), new NotSupportedException(), new IndexOutOfRangeException(), new ArgumentOutOfRangeException(), new ArgumentNullException(), new PathTooLongException(), new DirectoryNotFoundException(), new EndOfStreamException(), new ArithmeticException(), new ArrayTypeMismatchException(), new RankException(), new TypeLoadException(), new MissingMethodException(), new MissingFieldException(), new MemberAccessException(), new ApplicationException(), new SystemException(), new AccessViolationException(), new AppDomainUnloadedException(), new BadImageFormatException(), new CannotUnloadAppDomainException(), new ContextMarshalException(), new DataMisalignedException(), new DllNotFoundException(), new DuplicateWaitObjectException(), new EntryPointNotFoundException(), new ExecutionEngineException(), new FieldAccessException(), new InsufficientExecutionStackException(), new InsufficientMemoryException(), new InvalidProgramException(), new InvalidTimeZoneException(), new MethodAccessException(), new MulticastNotSupportedException(), new NotFiniteNumberException(), new OperationCanceledException(), new PlatformNotSupportedException(), new TypeInitializationException("T", null), new TypeUnloadedException(), new UriFormatException(), new Win32Exception(), new Win32Exception(2), new Win32Exception(1223), new Win32Exception(0), new Win32Exception(87), new Win32Exception(1400), new Win32Exception(-1), new System.Security.SecurityException(), new System.Security.VerificationException(), new System.Security.Cryptography.CryptographicException(), new ThreadInterruptedException(), new ThreadStateException(), new SynchronizationLockException(), new SemaphoreFullException(), new WaitHandleCannotBeOpenedException(), new System.Runtime.InteropServices.COMException(), new System.Runtime.InteropServices.ExternalException(), new System.Runtime.InteropServices.InvalidComObjectException(), new System.Runtime.InteropServices.InvalidOleVariantTypeException(), new System.Runtime.InteropServices.MarshalDirectiveException(), new System.Runtime.InteropServices.SafeArrayRankMismatchException(), new System.Runtime.InteropServices.SafeArrayTypeMismatchException(), new System.Runtime.InteropServices.SEHException(), new System.Runtime.Serialization.SerializationException(), new System.Reflection.AmbiguousMatchException(), new System.Reflection.CustomAttributeFormatException(), new System.Reflection.InvalidFilterCriteriaException(), new System.Reflection.TargetException(), new System.Reflection.TargetInvocationException(null), new System.Reflection.TargetParameterCountException(), new System.Reflection.ReflectionTypeLoadException(null, null), new System.IO.InternalBufferOverflowException(), new System.IO.InvalidDataException(), new System.IO.FileLoadException(), new System.IO.IsolatedStorage.IsolatedStorageException(), new System.Net.WebException(), new System.Net.ProtocolViolationException(), new System.Net.Sockets.SocketException(10054), new System.Net.Sockets.SocketException(10060), new System.Net.Sockets.SocketException(10061), new System.Net.Sockets.SocketException(10048), new System.Net.Sockets.SocketException(11001), new System.Net.CookieException(), new System.Net.HttpListenerException(), new System.Net.NetworkInformation.NetworkInformationException(), new System.Net.NetworkInformation.PingException("x"), new System.Net.Mail.SmtpException(), new System.Configuration.ConfigurationErrorsException(), new System.Data.DataException(), new System.Data.ConstraintException(), new System.Data.DBConcurrencyException(), new System.Data.DeletedRowInaccessibleException(), new System.Data.DuplicateNameException(), new System.Data.EvaluateException(), new System.Data.InRowChangingEventException(), new System.Data.InvalidConstraintException(), new System.Data.InvalidExpressionException(), new System.Data.MissingPrimaryKeyException(), new System.Data.NoNullAllowedException(), new System.Data.ReadOnlyException(), new System.Data.RowNotInTableException(), new System.Data.StrongTypingException(), new System.Data.SyntaxErrorException(), new System.Data.VersionNotFoundException(), new System.Xml.XmlException(), new System.Xml.XPath.XPathException(), new System.Xml.Xsl.XsltException(), new System.Xml.Schema.XmlSchemaException(), new System.ComponentModel.InvalidAsynchronousStateException(), new System.ComponentModel.InvalidEnumArgumentException(), new System.ComponentModel.LicenseException(typeof(int)), new System.ComponentModel.WarningException("x"), new System.ComponentModel.Design.CheckoutException(), new System.Collections.Generic.KeyNotFoundException(), new System.Text.EncoderFallbackException(), new System.Text.DecoderFallbackException(), new System.Threading.Tasks.TaskCanceledException(), new System.Threading.Tasks.TaskSchedulerException(), new System.AggregateException(), new System.Threading.BarrierPostPhaseException(), new System.Threading.LockRecursionException(), new System.Globalization.CultureNotFoundException(), new System.Drawing.Printing.InvalidPrinterException(new System.Drawing.Printing.PrinterSettings()), new System.Security.Authentication.AuthenticationException(), new System.Security.Authentication.InvalidCredentialException(), new System.Security.Policy.PolicyException(), new System.Security.HostProtectionException(), new System.Security.Principal.IdentityNotMappedException(), new System.Security.AccessControl.PrivilegeNotHeldException(), new System.Security.Cryptography.CryptographicUnexpectedOperationException(), new System.Security.XmlSyntaxException(), new System.Runtime.Remoting.RemotingException(), new System.Runtime.Remoting.RemotingTimeoutException(), new System.Runtime.Remoting.ServerException(), new System.Runtime.Serialization.InvalidDataContractException(), new System.Runtime.Serialization.SerializationException(), new System.Transactions.TransactionException(), new System.Transactions.TransactionAbortedException(), new System.Transactions.TransactionInDoubtException(), new System.Transactions.TransactionManagerCommunicationException(), new System.Transactions.TransactionPromotionException() }.Select(e => e.GetType().Name + "=" + e.Message.Replace("\r\n", "~").Replace("\n", "~") + "/" + e.HResult.ToString("x")).ToArray()));
    }

    static int gint; static string gstr;
    static string Filt(string st) { return string.Join("|", st.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Contains(" P") || l.Contains("---") || l.Contains("Exception:") || l.Contains("Exception ")).Select(l => System.Text.RegularExpressions.Regex.Replace(l, @" in .*$", "")).ToArray()); }
    static string TraceOf(Action a) { try { a(); } catch (Exception e) { var x = e is AggregateException && e.InnerException != null ? e.InnerException : e; return Filt(x.StackTrace); } return "none"; }
    class GenC<T> { [MethodImpl(MethodImplOptions.NoInlining)] public void M(T a, List<T> l, T[] arr, ref T r) { Thrower2(); } [MethodImpl(MethodImplOptions.NoInlining)] public void G<U, V>(U u, V v) { Thrower2(); } }
    class Outer { public class Inner { [MethodImpl(MethodImplOptions.NoInlining)] public void M(int x) { Thrower2(); } } }
    interface IFoo { void Do(int x); }
    class FooImpl : IFoo { [MethodImpl(MethodImplOptions.NoInlining)] void IFoo.Do(int x) { Thrower2(); } }
    class StaticBoom { public static int V = Boom(); [MethodImpl(MethodImplOptions.NoInlining)] static int Boom() { throw new Exception("sb"); } }
    [MethodImpl(MethodImplOptions.NoInlining)] static void TypesThrow(int a, long b, string c, string[] d, int[,] e, int[][] f, object g, char h, float i, double j, bool k, byte l, List<int> m, Dictionary<string, int> n, IEnumerable<int> o, Action<int> p) { Thrower2(); }
    [MethodImpl(MethodImplOptions.NoInlining)] static async Task AsyncFoo() { await Task.Delay(1); Thrower2(); }
    [MethodImpl(MethodImplOptions.NoInlining)] static async Task AsyncOuter() { await AsyncFoo(); }
    class DispThrow : IDisposable { [MethodImpl(MethodImplOptions.NoInlining)] public void Dispose() { Thrower2(); } }
    class Indexer { public event EventHandler E; public int this[int i] { [MethodImpl(MethodImplOptions.NoInlining)] get { Thrower2(); return 0; } } [MethodImpl(MethodImplOptions.NoInlining)] public static Indexer operator +(Indexer a, Indexer b) { Thrower2(); return a; } [MethodImpl(MethodImplOptions.NoInlining)] public void Raise() { E(this, EventArgs.Empty); } }
    class NoDefault { public NoDefault(int x) { } }
    static WeakReference MakeWeak() { return new WeakReference(new object()); }
    static WeakReference<object> MakeWeakG() { return new WeakReference<object>(new object()); }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Thrower() { throw new InvalidOperationException("t"); }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Thrower2() { Thrower(); }
    class NestedThrower { [MethodImpl(MethodImplOptions.NoInlining)] public void Go<T>(T x) { throw new Exception("n"); } }
    class ThrowCtor { [MethodImpl(MethodImplOptions.NoInlining)] public ThrowCtor() { throw new Exception("c"); } public ThrowCtor(int x) { } public int Prop { [MethodImpl(MethodImplOptions.NoInlining)] get { throw new Exception("p"); } } public static int StaticProp { [MethodImpl(MethodImplOptions.NoInlining)] get { throw new Exception("sp"); } } }
    [MethodImpl(MethodImplOptions.NoInlining)] static void GenThrow<A, B>(A a, B b) { throw new Exception("g"); }
    [MethodImpl(MethodImplOptions.NoInlining)] static void ParamThrow(int a, string b, int[] c, object d, double e, char f, object g, bool h, long i) { throw new Exception("pt"); }
    [MethodImpl(MethodImplOptions.NoInlining)] static void RefThrow(ref int a, out string b) { b = null; throw new Exception("r"); }
    static IEnumerable<int> Iter() { yield return 1; throw new Exception("it"); }
    static System.Threading.Tasks.Task AsyncThrow() { return System.Threading.Tasks.Task.Run(() => { throw new Exception("as"); }); }
    static unsafe void unsafe_ums(IntPtr h) { }
    static unsafe string UmsTest(IntPtr h) {
        var s = new UnmanagedMemoryStream((byte*)h, 16, 16, FileAccess.ReadWrite);
        s.Write(new byte[] { 1, 2, 3 }, 0, 3); s.Position = 0;
        var r = s.ReadByte() + ":" + s.Length + ":" + s.Capacity + ":" + s.Position + ":" + s.CanRead + ":" + s.CanWrite + ":" + s.CanSeek + ":" + s.PositionPointer->ToString();
        s.Seek(0, SeekOrigin.End); try { s.WriteByte(1); } catch (Exception e) { r += ":" + e.GetType().Name + "|" + e.Message; }
        try { s.SetLength(32); } catch (Exception e) { r += ":" + e.GetType().Name + "|" + e.Message; }
        s.SetLength(8); r += ":" + s.Length;
        try { s.Position = -1; } catch (Exception e) { r += ":" + e.GetType().Name + "|" + e.Message; }
        try { s.Seek(-100, SeekOrigin.Begin); } catch (Exception e) { r += ":" + e.GetType().Name + "|" + e.Message; }
        s.Dispose(); try { s.ReadByte(); } catch (Exception e) { r += ":" + e.GetType().Name + "|" + e.Message; }
        return r;
    }
    static unsafe string UmsBad(IntPtr h) {
        var r = "";
        try { new UnmanagedMemoryStream((byte*)h, -1); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { new UnmanagedMemoryStream((byte*)h, 10, 5, FileAccess.Read); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { new UnmanagedMemoryStream((byte*)0, 5); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8, 8, FileAccess.Read); s.WriteByte(1); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8, 8, FileAccess.Write); s.ReadByte(); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8); s.Read(null, 0, 1); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8); s.Read(new byte[2], 1, 5); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8); s.Seek(0, (SeekOrigin)9); } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        try { var s = new UnmanagedMemoryStream((byte*)h, 8); s.PositionPointer = null; } catch (Exception e) { r += e.GetType().Name + "|" + e.Message + ";"; }
        return r;
    }
}
