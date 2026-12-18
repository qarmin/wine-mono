using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Security;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// Core runtime and language-support APIs not covered elsewhere: FormattableString, AppContext, ArgIterator, UnmanagedMemory*, ConsoleKeyInfo, SafeHandle/CriticalHandle, data slots, Contract, CallerInfo, custom attributes, Type name parsing, delegates, Nullable boxing, WeakReference, GCHandle, Interlocked/Volatile, string interning, enum/flags helpers, struct layout.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " | INNER " + e.InnerException.GetType().FullName + " | " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static string J(IEnumerable<object> e) { return string.Join(",", e.Select(x => x == null ? "null" : Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray()); }
    static object WithView(Func<System.IO.MemoryMappedFiles.MemoryMappedViewAccessor, object> f) { using (var mf = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(null, 4096)) using (var a = mf.CreateViewAccessor()) return f(a); }
    static string Hex(byte[] b) { return BitConverter.ToString(b); }

    [Flags] enum F : byte { None = 0, A = 1, B = 2, C = 4, AB = 3 }
    enum E : short { X = -1, Y = 0, Z = 5 }
    enum EL : long { Big = long.MaxValue, Neg = long.MinValue }
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = false)] class MyAttr : Attribute { public string N; public int V; public MyAttr(string n) { N = n; } public override string ToString() { return "MyAttr(" + N + "," + V + ")"; } }
    [AttributeUsage(AttributeTargets.All, Inherited = true)] class InhAttr : Attribute { public int Z; }
    [MyAttr("a", V = 1), MyAttr("b"), InhAttr(Z = 3)] class Tagged { [MyAttr("m")] public void M() { } }
    class Derived : Tagged { }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Packed { public byte A; public int B; public short C; }
    [StructLayout(LayoutKind.Explicit)] struct Union { [FieldOffset(0)] public int I; [FieldOffset(0)] public float F; [FieldOffset(0)] public byte B0; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WithStr { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)] public string S; public int N; }
    class MyHandle : SafeHandleZeroOrMinusOneIsInvalid { public static int Released; public MyHandle() : base(true) { } public MyHandle(IntPtr h) : base(true) { SetHandle(h); } protected override bool ReleaseHandle() { Released++; return true; } }
    class MyCrit : CriticalHandleMinusOneIsInvalid { public void Set(IntPtr p) { SetHandle(p); } public static int Released; protected override bool ReleaseHandle() { Released++; return true; } }
    delegate int Op(int a, int b);
    static int Add(int a, int b) { return a + b; }
    int inst = 10;
    int AddInst(int a, int b) { return a + b + inst; }
    static string Caller([CallerMemberName] string m = null, [CallerLineNumber] int l = 0, [CallerFilePath] string f = null) { return m + "|" + (l > 0) + "|" + (f != null && f.EndsWith(".cs")); }
    static int ArgSum(__arglist) { var it = new ArgIterator(__arglist); int s = 0; int n = it.GetRemainingCount(); while (it.GetRemainingCount() > 0) s += (int)TypedReference.ToObject(it.GetNextArg()); return s * 100 + n; }
    static string ArgTypes(__arglist) { var it = new ArgIterator(__arglist); var l = new List<string>(); while (it.GetRemainingCount() > 0) { var tr = it.GetNextArg(); l.Add(__reftype(tr).Name); } return string.Join(",", l.ToArray()); }

    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });

        // FormattableString / interpolation
        Case("fs.basic", () => { FormattableString f = $"a{1}b{2.5}c"; return f.Format + "|" + f.ArgumentCount + "|" + f.GetArgument(1) + "|" + ((IFormattable)f).ToString(null, new CultureInfo("de-DE")) + "|" + f.ToString(); });
        Case("fs.invariant", () => FormattableString.Invariant($"{1.5} {DateTime.MinValue}"));
        Case("fs.format.spec", () => { FormattableString f = $"{255:X4}|{3.14159:F2}|{-5,6}|{7,-4}|"; return f.Format + "|" + f; });
        Case("fs.argout", () => { FormattableString f = $"{1}"; f.GetArgument(1); return 0; });
        Case("fs.getarguments", () => { FormattableString f = $"{1}{"x"}{null}"; return J(f.GetArguments()); });
        Case("fs.factory", () => FormattableStringFactory.Create("{0}-{1}", 1, "z").ToString());
        Case("fs.factory.null", () => FormattableStringFactory.Create(null, 1));
        Case("fs.tostring.fmt", () => { FormattableString f = $"{1}"; return ((IFormattable)f).ToString("x", CultureInfo.InvariantCulture); });
        Case("string.format.null.arg", () => string.Format("{0}|{1}", null, "x"));
        Case("string.format.bad", () => string.Format("{0} {1}", 1));
        Case("string.format.unclosed", () => string.Format("{0", 1));
        Case("string.format.brace", () => string.Format("{{0}} }}{{ {0}", 1));
        Case("string.format.brace.bad", () => string.Format("}", 1));
        Case("string.format.align", () => string.Format("[{0,5}][{0,-5}][{0,5:D3}]", 42));
        Case("string.format.nullformat", () => string.Format(null, 1));
        Case("string.format.nullargs", () => string.Format("x", (object[])null));
        Case("string.format.provider", () => string.Format(new CultureInfo("fr-FR"), "{0:N2}|{0:C}|{1:d}", 1234.5, new DateTime(2020, 3, 4)));
        Case("string.concat.objects", () => string.Concat(1, null, "a", 2.5, 'c', true));
        Case("string.join.objects", () => string.Join("-", new object[] { 1, null, "x" }));
        Case("string.join.null", () => string.Join(null, new[] { "a", "b" }));

        // AppContext
        Case("appctx.basedir", () => AppContext.BaseDirectory.EndsWith("\\"));
        Case("appctx.targetfw", () => AppContext.TargetFrameworkName);
        Case("appctx.switch.undefined", () => { bool v; return AppContext.TryGetSwitch("nope.x", out v) + "," + v; });
        Case("appctx.switch.set", () => { AppContext.SetSwitch("alang.sw", true); bool v; return AppContext.TryGetSwitch("alang.sw", out v) + "," + v; });
        Case("appctx.switch.null", () => { bool v; AppContext.TryGetSwitch(null, out v); return v; });
        Case("appctx.switch.empty", () => { AppContext.SetSwitch("", true); return 0; });
        Case("appctx.data", () => AppContext.GetData("APP_CONTEXT_BASE_DIRECTORY") != null);
        Case("appctx.data.fw", () => AppContext.GetData("TargetFrameworkName"));
        Case("appctx.data.unknown", () => AppContext.GetData("zzz"));
        Case("appctx.appdomain.data", () => { AppDomain.CurrentDomain.SetData("k1", 5); return AppDomain.CurrentDomain.GetData("k1") + "," + AppContext.GetData("k1"); });

        // ArgIterator / __arglist
        Case("arglist.sum", () => ArgSum(__arglist(1, 2, 3)));
        Case("arglist.empty", () => ArgSum(__arglist()));
        Case("arglist.types", () => ArgTypes(__arglist(1, "x", 2.5, 'c', 3L)));
        Case("arglist.refany", () => { int v = 5; TypedReference tr = __makeref(v); return __reftype(tr).Name + "," + TypedReference.ToObject(tr); });
        Case("arglist.refvalue", () => { int v = 5; TypedReference tr = __makeref(v); __refvalue(tr, int) = 9; return v; });
        Case("typedref.settypedobject", () => { int v = 5; TypedReference tr = __makeref(v); TypedReference.SetTypedReference(tr, 7); return v; });

        // UnmanagedMemoryStream / Accessor
        Case("ums.accessor.basic", () => WithView(a => { a.Write(0, 0x01020304); a.Write(4, 1.5); a.Write(12, (short)-2); a.Write(14, true); return a.ReadInt32(0) + "|" + a.ReadDouble(4) + "|" + a.ReadInt16(12) + "|" + a.CanRead + a.CanWrite + "|" + a.ReadByte(15) + "|" + a.ReadBoolean(14); }));
        Case("ums.accessor.oob", () => WithView(a => a.ReadInt32(a.Capacity - 2)));
        Case("ums.accessor.neg", () => WithView(a => a.ReadInt32(-1)));
        Case("ums.accessor.struct", () => WithView(a => { var s = new Packed { A = 1, B = 2, C = 3 }; a.Write(0, ref s); Packed r; a.Read(0, out r); return r.A + "," + r.B + "," + r.C + "," + a.ReadInt32(1); }));
        Case("ums.accessor.array", () => WithView(a => { a.WriteArray(0, new int[] { 1, 2, 3 }, 0, 3); var r = new int[3]; var n = a.ReadArray(0, r, 0, 3); return n + "|" + J(r.Cast<object>()); }));
        Case("ums.accessor.array.bad", () => WithView(a => { a.WriteArray(0, new int[2], 1, 5); return 0; }));
        Case("ums.accessor.array.null", () => WithView(a => { a.WriteArray<int>(0, null, 0, 1); return 0; }));
        Case("ums.accessor.array.neg", () => WithView(a => { a.ReadArray(0, new int[2], -1, 1); return 0; }));
        Case("ums.accessor.disposed", () => { var f = MemoryMappedFile.CreateNew(null, 4096); var a = f.CreateViewAccessor(); a.Dispose(); return a.ReadInt32(0); });
        Case("ums.accessor.props", () => WithView(a => a.Capacity + "," + a.CanRead + "," + a.CanWrite + "," + a.PointerOffset + "," + (a.SafeMemoryMappedViewHandle != null)));
        Case("ums.accessor.view.size", () => { var f = MemoryMappedFile.CreateNew(null, 5000); var a = f.CreateViewAccessor(0, 100); var b = f.CreateViewAccessor(0, 0); return a.Capacity + "," + b.Capacity + "," + a.PointerOffset; });
        Case("ums.accessor.view.offset", () => { var f = MemoryMappedFile.CreateNew(null, 200000); var a = f.CreateViewAccessor(70000, 100); return a.Capacity + "," + a.PointerOffset; });
        Case("ums.accessor.view.over", () => { var f = MemoryMappedFile.CreateNew(null, 4096); return f.CreateViewAccessor(0, 8192); });
        Case("ums.accessor.view.neg", () => { var f = MemoryMappedFile.CreateNew(null, 4096); return f.CreateViewAccessor(-1, 8); });
        Case("ums.accessor.view.access", () => { var f = MemoryMappedFile.CreateNew(null, 4096); var a = f.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read); a.Write(0, 1); return 0; });
        Case("ums.accessor.view.access.bad", () => { var f = MemoryMappedFile.CreateNew(null, 4096, MemoryMappedFileAccess.Read); return f.CreateViewAccessor(0, 0, MemoryMappedFileAccess.ReadWrite); });
        Case("ums.accessor.view.stream", () => { var f = MemoryMappedFile.CreateNew(null, 4096); var s = f.CreateViewStream(0, 100); s.Write(new byte[] { 1, 2, 3 }, 0, 3); return s.Length + "," + s.CanSeek + "," + s.Position + "," + s.GetType().Name; });
        Case("ums.accessor.view.stream.zero", () => { var f = MemoryMappedFile.CreateNew(null, 4096); var s = f.CreateViewStream(); return s.Length + "," + s.Capacity; });
        Case("mmf.createnew.zero", () => MemoryMappedFile.CreateNew(null, 0));
        Case("mmf.createnew.neg", () => MemoryMappedFile.CreateNew(null, -1));
        Case("mmf.createnew.access.bad", () => MemoryMappedFile.CreateNew(null, 10, MemoryMappedFileAccess.Write));
        Case("mmf.named", () => { var f = MemoryMappedFile.CreateNew("alang_mmf_1", 4096); var g = MemoryMappedFile.OpenExisting("alang_mmf_1"); using (var a = f.CreateViewAccessor()) a.Write(0, 77); using (var b = g.CreateViewAccessor()) return b.ReadInt32(0); });
        Case("mmf.named.dup", () => { var f = MemoryMappedFile.CreateNew("alang_mmf_2", 4096); var g = MemoryMappedFile.CreateNew("alang_mmf_2", 4096); return 0; });
        Case("mmf.open.missing", () => MemoryMappedFile.OpenExisting("alang_mmf_missing"));
        Case("mmf.open.null", () => MemoryMappedFile.OpenExisting(null));
        Case("mmf.open.empty", () => MemoryMappedFile.OpenExisting(""));
        Case("mmf.createnew.name.long", () => MemoryMappedFile.CreateNew(new string('a', 300), 4096));
        Case("mmf.createoropen", () => { var f = MemoryMappedFile.CreateOrOpen("alang_mmf_3", 4096); var g = MemoryMappedFile.CreateOrOpen("alang_mmf_3", 4096); return f.SafeMemoryMappedFileHandle.IsInvalid + "," + g.SafeMemoryMappedFileHandle.IsInvalid; });
        Case("mmf.createoropen.size", () => { var f = MemoryMappedFile.CreateOrOpen("alang_mmf_4", 4096); var g = MemoryMappedFile.CreateOrOpen("alang_mmf_4", 8192); return g.CreateViewAccessor().Capacity; });
        Case("mmf.fromfile", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var f = MemoryMappedFile.CreateFromFile(p)) using (var a = f.CreateViewAccessor()) return a.Capacity; } finally { File.Delete(p); } });
        Case("mmf.fromfile.size", () => { var p = Path.GetTempFileName(); try { using (var f = MemoryMappedFile.CreateFromFile(p, FileMode.Open, null, 200)) using (var a = f.CreateViewAccessor()) return a.Capacity + "," + new FileInfo(p).Length; } finally { File.Delete(p); } });
        Case("mmf.fromfile.empty", () => { var p = Path.GetTempFileName(); try { using (var f = MemoryMappedFile.CreateFromFile(p)) return 0; } finally { File.Delete(p); } });
        Case("mmf.fromfile.small", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var f = MemoryMappedFile.CreateFromFile(p, FileMode.Open, null, 10)) return 0; } finally { File.Delete(p); } });
        Case("mmf.fromfile.append", () => { var p = Path.GetTempFileName(); try { using (var f = MemoryMappedFile.CreateFromFile(p, FileMode.Append, null, 10)) return 0; } finally { File.Delete(p); } });
        Case("mmf.fromfile.truncate", () => { var p = Path.GetTempFileName(); try { using (var f = MemoryMappedFile.CreateFromFile(p, FileMode.Truncate, null, 10)) return 0; } finally { File.Delete(p); } });
        Case("mmf.fromfile.missing", () => MemoryMappedFile.CreateFromFile("C:\\alang_no_such_dir\\x.bin"));
        Case("mmf.fromfile.null", () => MemoryMappedFile.CreateFromFile((string)null));
        Case("mmf.fromfile.readonly.write", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var f = MemoryMappedFile.CreateFromFile(p, FileMode.Open, null, 0, MemoryMappedFileAccess.Read)) using (var a = f.CreateViewAccessor(0, 0, MemoryMappedFileAccess.ReadWrite)) return 0; } finally { File.Delete(p); } });
        Case("mmf.fromfile.stream", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var fs = new FileStream(p, FileMode.Open)) using (var f = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.Read, null, HandleInheritability.None, false)) using (var a = f.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read)) return a.Capacity + "," + fs.CanRead; } finally { File.Delete(p); } });
        Case("mmf.fromfile.stream.leaveopen", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var fs = new FileStream(p, FileMode.Open)) { var f = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.Read, null, HandleInheritability.None, true); f.Dispose(); return fs.CanRead; } } finally { File.Delete(p); } });
        Case("mmf.fromfile.stream.noleave", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); var fs = new FileStream(p, FileMode.Open); var f = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.Read, null, HandleInheritability.None, false); f.Dispose(); return fs.CanRead; } finally { File.Delete(p); } });
        Case("mmf.view.persist", () => { var p = Path.GetTempFileName(); try { File.WriteAllBytes(p, new byte[100]); using (var f = MemoryMappedFile.CreateFromFile(p)) using (var a = f.CreateViewAccessor()) { a.Write(0, 0x11223344); a.Flush(); } return Hex(File.ReadAllBytes(p).Take(4).ToArray()); } finally { File.Delete(p); } });
        Case("mmf.security", () => { var f = MemoryMappedFile.CreateNew(null, 4096); return f.GetAccessControl().GetType().Name; });
        Case("mmf.handle.inherit", () => { var f = MemoryMappedFile.CreateNew(null, 4096, MemoryMappedFileAccess.ReadWrite, MemoryMappedFileOptions.None, HandleInheritability.Inheritable); return f.SafeMemoryMappedFileHandle.IsClosed; });
        Case("mmf.options.bad", () => MemoryMappedFile.CreateNew(null, 4096, MemoryMappedFileAccess.ReadWrite, (MemoryMappedFileOptions)5, HandleInheritability.None));
        Case("mmf.inherit.bad", () => MemoryMappedFile.CreateNew(null, 4096, MemoryMappedFileAccess.ReadWrite, MemoryMappedFileOptions.None, (HandleInheritability)5));
        Case("ums.stream.basic", () => 0);
        Case("ums.stream.rw", () => { var buf = new byte[8]; unsafe { fixed (byte* p = buf) { using (var u = new UnmanagedMemoryStream(p, 4, 8, FileAccess.ReadWrite)) { u.Write(new byte[] { 1, 2, 3, 4, 5 }, 0, 5); return Hex(buf) + "|" + u.Length + "|" + u.Capacity + "|" + u.Position; } } } });
        Case("ums.stream.over", () => { var buf = new byte[8]; unsafe { fixed (byte* p = buf) { using (var u = new UnmanagedMemoryStream(p, 4, 4, FileAccess.ReadWrite)) { u.Write(new byte[5], 0, 5); return 0; } } } });
        Case("ums.stream.setlength", () => { var buf = new byte[8]; unsafe { fixed (byte* p = buf) { using (var u = new UnmanagedMemoryStream(p, 4, 8, FileAccess.ReadWrite)) { u.SetLength(6); var l = u.Length; u.SetLength(9); return l; } } } });
        Case("ums.stream.seek", () => { var buf = new byte[8]; unsafe { fixed (byte* p = buf) { using (var u = new UnmanagedMemoryStream(p, 8, 8, FileAccess.Read)) { u.Seek(-1, SeekOrigin.Begin); return 0; } } } });
        Case("ums.stream.closed", () => { var buf = new byte[8]; unsafe { fixed (byte* p = buf) { var u = new UnmanagedMemoryStream(p, 8, 8, FileAccess.Read); u.Close(); return u.Length; } } });
        Case("ums.stream.neg", () => { unsafe { var u = new UnmanagedMemoryStream((byte*)0, -1); return 0; } });
        Case("ums.stream.lenbig", () => { unsafe { byte b = 0; var u = new UnmanagedMemoryStream(&b, 5, 2, FileAccess.Read); return 0; } });

        // ConsoleKeyInfo
        Case("cki.basic", () => { var k = new ConsoleKeyInfo('a', ConsoleKey.A, true, false, true); return k.Key + "," + k.KeyChar + "," + k.Modifiers + "," + k.ToString().Length; });
        Case("cki.equals", () => new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false).Equals(new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false)));
        Case("cki.equals.obj", () => new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false).Equals((object)"x"));
        Case("cki.badkey", () => new ConsoleKeyInfo('a', (ConsoleKey)0, false, false, false));
        Case("cki.badkey.hi", () => new ConsoleKeyInfo('a', (ConsoleKey)256, false, false, false));
        Case("cki.hash", () => new ConsoleKeyInfo('a', ConsoleKey.A, true, false, false).GetHashCode());
        Case("cki.ops", () => (new ConsoleKeyInfo('a', ConsoleKey.A, true, false, false) == new ConsoleKeyInfo('a', ConsoleKey.A, true, false, false)) + "," + (new ConsoleKeyInfo('a', ConsoleKey.A, true, false, false) != default(ConsoleKeyInfo)));
        Case("consolekey.names", () => string.Join(",", Enum.GetNames(typeof(ConsoleKey)).Take(40).ToArray()));
        Case("consolemodifiers", () => (ConsoleModifiers.Alt | ConsoleModifiers.Shift).ToString());
        Case("consolespecialkey", () => ConsoleSpecialKey.ControlC + "," + (int)ConsoleSpecialKey.ControlBreak);

        // SafeHandle / CriticalHandle
        Case("sh.basic", () => { var h = new MyHandle((IntPtr)5); var a = h.IsInvalid + "," + h.IsClosed + "," + h.DangerousGetHandle(); h.Dispose(); return a + "," + h.IsClosed; });
        Case("sh.invalid", () => { var h = new MyHandle(); var a = h.IsInvalid; MyHandle.Released = 0; h.Dispose(); return a + "," + MyHandle.Released; });
        Case("sh.release.count", () => { MyHandle.Released = 0; var h = new MyHandle((IntPtr)7); h.Dispose(); h.Dispose(); h.Close(); return MyHandle.Released; });
        Case("sh.addref", () => { var h = new MyHandle((IntPtr)7); bool ok = false; h.DangerousAddRef(ref ok); h.DangerousRelease(); h.Dispose(); bool ok2 = false; try { h.DangerousAddRef(ref ok2); } catch (Exception e) { return ok + "," + e.GetType().Name + "," + e.Message; } return ok + ",no"; });
        Case("sh.setinvalid", () => { MyHandle.Released = 0; var h = new MyHandle((IntPtr)7); h.SetHandleAsInvalid(); h.Dispose(); return MyHandle.Released + "," + h.IsClosed + "," + h.DangerousGetHandle(); });
        Case("sh.minus1", () => { var h = new MyHandle((IntPtr)(-1)); return h.IsInvalid; });
        Case("sh.marshal", () => { var h = new MyHandle((IntPtr)9); return Marshal.GetHRForException(new Exception()) != 0; });
        Case("sh.waithandle", () => { var e = new ManualResetEvent(false); var s = e.SafeWaitHandle; return s.IsInvalid + "," + s.IsClosed + "," + (s.DangerousGetHandle() != IntPtr.Zero); });
        Case("sh.waithandle.set", () => { var e = new ManualResetEvent(false); var e2 = new ManualResetEvent(true); e.SafeWaitHandle = e2.SafeWaitHandle; return e.WaitOne(0); });
        Case("sh.waithandle.null", () => { var e = new ManualResetEvent(false); e.SafeWaitHandle = null; return 0; });
        Case("sh.waithandle.dispose", () => { var e = new ManualResetEvent(false); e.Dispose(); return e.SafeWaitHandle.IsClosed; });
        Case("sh.waithandle.closed", () => { var e = new ManualResetEvent(false); e.Close(); return e.WaitOne(0); });
        Case("sh.waithandle.invalidhandle", () => { var e = new ManualResetEvent(false); return e.Handle != IntPtr.Zero; });
        Case("sh.waithandle.invalid", () => { var e = new ManualResetEvent(false); e.Handle = new IntPtr(-1); return 0; });
        Case("ch.basic", () => { MyCrit.Released = 0; var h = new MyCrit(); var a = h.IsInvalid; h.Set((IntPtr)4); var b = h.IsInvalid + "," + h.IsClosed; h.Dispose(); return a + "," + b + "," + MyCrit.Released + "," + h.IsClosed; });
        Case("ch.setinvalid", () => { MyCrit.Released = 0; var h = new MyCrit(); h.Set((IntPtr)4); h.SetHandleAsInvalid(); h.Dispose(); return MyCrit.Released; });
        Case("sh.regkey", () => { var k = Microsoft.Win32.Registry.CurrentUser; return k.Handle.IsInvalid + "," + k.Handle.IsClosed; });
        Case("sh.file", () => { var f = Path.GetTempFileName(); try { using (var s = new FileStream(f, FileMode.Open)) { var h = s.SafeFileHandle; return h.IsInvalid + "," + (s.Handle == h.DangerousGetHandle()); } } finally { File.Delete(f); } });
        Case("sh.file.closed", () => { var f = Path.GetTempFileName(); try { var s = new FileStream(f, FileMode.Open); var h = s.SafeFileHandle; s.Dispose(); return h.IsClosed; } finally { File.Delete(f); } });
        Case("sh.file.fromhandle", () => { var f = Path.GetTempFileName(); try { using (var s = new FileStream(f, FileMode.Open)) using (var s2 = new FileStream(s.SafeFileHandle, FileAccess.Read)) { return s2.CanRead + "," + s2.CanSeek + "," + s2.Name; } } finally { File.Delete(f); } });
        Case("sh.file.fromhandle.badaccess", () => { var f = Path.GetTempFileName(); try { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read)) using (var s2 = new FileStream(s.SafeFileHandle, FileAccess.ReadWrite)) { return s2.CanWrite; } } finally { File.Delete(f); } });
        Case("sh.file.fromhandle.invalid", () => { var s = new FileStream(new SafeFileHandle(IntPtr.Zero, false), FileAccess.Read); return 0; });
        Case("sh.file.fromhandle.buf", () => { var f = Path.GetTempFileName(); try { using (var s = new FileStream(f, FileMode.Open)) { var s2 = new FileStream(s.SafeFileHandle, FileAccess.Read, 0); return 0; } } finally { File.Delete(f); } });

        // Thread data slots / thread statics
        Case("slot.basic", () => { var s = Thread.AllocateDataSlot(); Thread.SetData(s, "v"); return Thread.GetData(s); });
        Case("slot.named", () => { var s = Thread.AllocateNamedDataSlot("alang.n"); Thread.SetData(s, 5); var g = Thread.GetNamedDataSlot("alang.n"); var r = Thread.GetData(g); Thread.FreeNamedDataSlot("alang.n"); return r; });
        Case("slot.named.dup", () => { Thread.AllocateNamedDataSlot("alang.d"); Thread.AllocateNamedDataSlot("alang.d"); return 0; });
        Case("slot.named.get.new", () => { var s = Thread.GetNamedDataSlot("alang.new"); return Thread.GetData(s) == null; });
        Case("slot.thread.isolation", () => { var s = Thread.AllocateDataSlot(); Thread.SetData(s, 1); object seen = "unset"; var t = new Thread(() => seen = Thread.GetData(s)); t.Start(); t.Join(); return seen == null; });
        Case("slot.null", () => { Thread.GetData(null); return 0; });
        Case("slot.tostring", () => Thread.AllocateDataSlot().GetType().FullName);
        Case("tls.threadstatic", () => { int r = 0; var t = new Thread(() => { TS.V = 5; r = TS.V; }); t.Start(); t.Join(); return r + "," + TS.V; });
        Case("tls.threadstatic.init", () => { int r = -1; var t = new Thread(() => r = TS.Init); t.Start(); t.Join(); return r + "," + TS.Init; });
        Case("threadlocal", () => { var l = new ThreadLocal<int>(() => 7); int r = 0; var t = new Thread(() => { l.Value = 3; r = l.Value; }); t.Start(); t.Join(); return r + "," + l.Value + "," + l.IsValueCreated; });
        Case("threadlocal.tracking", () => { var l = new ThreadLocal<int>(() => 7, true); var t = new Thread(() => { l.Value = 3; }); t.Start(); t.Join(); l.Value = 1; return J(l.Values.Cast<object>().OrderBy(x => x)); });
        Case("threadlocal.nontracking.values", () => { var l = new ThreadLocal<int>(); return l.Values.Count; });
        Case("threadlocal.disposed", () => { var l = new ThreadLocal<int>(); l.Dispose(); return l.Value; });
        Case("threadlocal.factory.throws", () => { var l = new ThreadLocal<int>(() => { throw new InvalidOperationException("boom"); }); try { return l.Value; } catch (Exception e) { return e.GetType().Name + "," + e.Message; } });
        Case("threadlocal.tostring", () => { var l = new ThreadLocal<int>(() => 4); return l.ToString() + "," + l.IsValueCreated; });

        // Code Contracts (no rewriter: only the runtime helpers)
        Case("contract.assert", () => { Contract.Assert(true); return 0; });
        Case("contract.requires.true", () => { Contract.Requires(true); return 0; });
        Case("contract.assume", () => { Contract.Assume(true); return 0; });
        Case("contract.forall", () => Contract.ForAll(0, 5, i => i < 5) + "," + Contract.ForAll(new[] { 1, 2, 3 }, i => i > 1) + "," + Contract.Exists(0, 5, i => i == 3) + "," + Contract.Exists(new[] { 1, 2 }, i => i == 9));
        Case("contract.forall.null", () => Contract.ForAll((IEnumerable<int>)null, i => true));
        Case("contract.forall.bad", () => Contract.ForAll(5, 0, i => true));
        Case("contract.result", () => Contract.Result<int>());
        Case("contract.oldvalue", () => Contract.OldValue(5));
        Case("contract.valueatreturn", () => { int x; return Contract.ValueAtReturn(out x); });
        Case("contract.failed.event", () => { Contract.ContractFailed += (s, e) => { e.SetHandled(); }; try { Contract.Assert(false, "msg"); return "no throw"; } catch (Exception e) { return e.GetType().Name; } });
        Case("contract.failed.unhandled", () => { try { System.Diagnostics.Contracts.Contract.Assume(false, "um"); return "no throw"; } catch (Exception e) { return e.GetType().Name + "," + e.Message; } });

        // CallerInfo, attributes
        Case("caller.info", () => Caller());
        Case("caller.info.explicit", () => Caller("x", 5, "f"));
        Case("attr.getcustom", () => J(typeof(Tagged).GetCustomAttributes(typeof(MyAttr), false).Cast<object>().Select(a => a.ToString()).OrderBy(x => x).Cast<object>()));
        Case("attr.inherit", () => typeof(Derived).GetCustomAttributes(true).Length + "," + typeof(Derived).GetCustomAttributes(false).Length + "," + typeof(Derived).GetCustomAttributes(typeof(MyAttr), true).Length);
        Case("attr.isdefined", () => Attribute.IsDefined(typeof(Derived), typeof(InhAttr)) + "," + Attribute.IsDefined(typeof(Derived), typeof(InhAttr), false) + "," + Attribute.IsDefined(typeof(Derived), typeof(MyAttr)));
        Case("attr.getcustom.multi", () => Attribute.GetCustomAttribute(typeof(Tagged), typeof(MyAttr)));
        Case("attr.data", () => J(CustomAttributeData.GetCustomAttributes(typeof(Tagged)).Select(a => a.ToString()).OrderBy(x => x).Cast<object>()));
        Case("attr.data.args", () => { var a = CustomAttributeData.GetCustomAttributes(typeof(Tagged)).First(x => x.AttributeType == typeof(MyAttr) && x.NamedArguments.Count == 1); return a.ConstructorArguments[0].Value + "," + a.NamedArguments[0].MemberName + "," + a.NamedArguments[0].TypedValue.Value + "," + a.Constructor.DeclaringType.Name; });
        Case("attr.method", () => typeof(Tagged).GetMethod("M").GetCustomAttributes(false).Length);
        Case("attr.usage", () => { var u = (AttributeUsageAttribute)typeof(MyAttr).GetCustomAttributes(typeof(AttributeUsageAttribute), false)[0]; return u.ValidOn + "," + u.AllowMultiple + "," + u.Inherited; });
        Case("attr.usage.default", () => { var u = (AttributeUsageAttribute)Attribute.GetCustomAttribute(typeof(DefaultUsage), typeof(AttributeUsageAttribute)); return u == null ? "null" : u.ValidOn + "," + u.AllowMultiple + "," + u.Inherited; });
        Case("attr.equals", () => new MyAttr("a").Equals(new MyAttr("a")) + "," + new MyAttr("a").GetHashCode().Equals(new MyAttr("a").GetHashCode()) + "," + new InhAttr().Equals(new InhAttr()) + "," + new InhAttr { Z = 1 }.Equals(new InhAttr { Z = 2 }));
        Case("attr.match", () => new MyAttr("a").Match(new MyAttr("a")) + "," + new InhAttr().IsDefaultAttribute());
        Case("attr.typeid", () => new MyAttr("a").TypeId == (object)typeof(MyAttr));
        Case("attr.assembly", () => typeof(P).Assembly.GetCustomAttributes(false).Length > 0);
        Case("attr.obsolete", () => { var o = new ObsoleteAttribute("m", true); return o.Message + "," + o.IsError; });
        Case("attr.conditional", () => typeof(ConditionalAttribute).GetCustomAttributes(typeof(AttributeUsageAttribute), false).Length);
        Case("attr.flags", () => typeof(FlagsAttribute).GetCustomAttributes(typeof(AttributeUsageAttribute), true).Length + "," + ((AttributeUsageAttribute)typeof(FlagsAttribute).GetCustomAttributes(typeof(AttributeUsageAttribute), true)[0]).ValidOn);
        Case("attr.clscompliant", () => typeof(string).Assembly.IsDefined(typeof(CLSCompliantAttribute), false));
        Case("attr.param.marshalas", () => string.Join(",", typeof(Marshal).GetMethod("PtrToStringAnsi", new[] { typeof(IntPtr) }).GetParameters().Select(p => p.GetCustomAttributes(false).Length.ToString()).ToArray()));

        // Type name parsing / resolving
        Case("type.gettype.generic", () => Type.GetType("System.Collections.Generic.List`1[[System.Int32, mscorlib]]"));
        Case("type.gettype.array", () => Type.GetType("System.Int32[]") + "," + Type.GetType("System.Int32[,]") + "," + Type.GetType("System.Int32[][]") + "," + Type.GetType("System.Int32&") + "," + Type.GetType("System.Int32*"));
        Case("type.gettype.nested", () => Type.GetType("System.Environment+SpecialFolder") + "," + Type.GetType("System.Environment/SpecialFolder"));
        Case("type.gettype.case", () => Type.GetType("system.string") + "," + Type.GetType("system.string", false, true));
        Case("type.gettype.missing.throw", () => Type.GetType("System.Nope", true));
        Case("type.gettype.badname.throw", () => Type.GetType("System.[", true));
        Case("type.gettype.empty", () => Type.GetType(""));
        Case("type.gettype.empty.throw", () => Type.GetType("", true));
        Case("type.gettype.null", () => Type.GetType(null));
        Case("type.gettype.asm", () => Type.GetType("System.Uri, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").AssemblyQualifiedName);
        Case("type.gettype.asm.badver", () => Type.GetType("System.Uri, System, Version=9.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", true));
        Case("type.gettype.asm.partial", () => Type.GetType("System.Uri, System"));
        Case("type.gettype.asm.missing", () => Type.GetType("System.Uri, NoSuchAsm", true));
        Case("type.gettype.resolver", () => Type.GetType("X.Y, Z", a => typeof(P).Assembly, (a, n, c) => typeof(int)));
        Case("type.gettype.generic.open", () => Type.GetType("System.Collections.Generic.Dictionary`2"));
        Case("type.gettype.generic.wrongarity", () => Type.GetType("System.Collections.Generic.List`2", true));
        Case("type.gettype.generic.args.bad", () => Type.GetType("System.Collections.Generic.List`1[System.Int32]", true));
        Case("type.gettype.escaped", () => Type.GetType("System.Collections.Generic.List`1[[System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089]]").FullName);
        Case("type.reflectiononly", () => Type.ReflectionOnlyGetType("System.Int32, mscorlib", false, false));
        Case("type.names", () => { var t = typeof(Dictionary<string, List<int[]>>); return t.Name + "|" + t.FullName + "|" + t.ToString(); });
        Case("type.names.nested", () => { var t = typeof(Dictionary<int, int>.KeyCollection); return t.Name + "|" + t.FullName + "|" + t.ToString() + "|" + t.DeclaringType; });
        Case("type.names.byref", () => { var t = typeof(int).MakeByRefType(); return t.Name + "|" + t.FullName + "|" + t.AssemblyQualifiedName.Substring(0, 12); });
        Case("type.names.ptr", () => { var t = typeof(int).MakePointerType().MakePointerType(); return t.Name + "|" + t.FullName; });
        Case("type.names.arr", () => { var t = typeof(int).MakeArrayType(3); return t.Name + "|" + t.FullName + "|" + t.GetArrayRank(); });
        Case("type.names.vector", () => typeof(int).MakeArrayType(1).Name + "," + (typeof(int).MakeArrayType(1) == typeof(int[])));
        Case("type.names.genericparam", () => typeof(List<>).GetGenericArguments()[0].Name + "," + typeof(List<>).GetGenericArguments()[0].FullName + "," + typeof(List<>).GetGenericArguments()[0].DeclaringType + "," + typeof(List<>).GetGenericArguments()[0].GenericParameterPosition);
        Case("type.names.openconstructed", () => typeof(List<>).ToString() + "," + typeof(List<>).FullName + "," + typeof(Dictionary<,>).Name);
        Case("type.makegeneric.bad", () => typeof(int).MakeGenericType(typeof(int)));
        Case("type.makegeneric.arity", () => typeof(List<>).MakeGenericType(typeof(int), typeof(int)));
        Case("type.makegeneric.constraint", () => typeof(Nullable<>).MakeGenericType(typeof(string)));
        Case("type.makegeneric.byref", () => typeof(List<>).MakeGenericType(typeof(int).MakeByRefType()));
        Case("type.makegeneric.void", () => typeof(List<>).MakeGenericType(typeof(void)));
        Case("type.makearray.void", () => typeof(void).MakeArrayType());
        Case("type.makearray.byref", () => typeof(int).MakeByRefType().MakeArrayType());
        Case("type.makebyref.byref", () => typeof(int).MakeByRefType().MakeByRefType());
        Case("type.makepointer.byref", () => typeof(int).MakeByRefType().MakePointerType());
        Case("type.array.rank0", () => typeof(int).MakeArrayType(0));
        Case("type.array.rank.neg", () => typeof(int).MakeArrayType(-1));
        Case("type.isassignable", () => typeof(IEnumerable<object>).IsAssignableFrom(typeof(List<string>)) + "," + typeof(object).IsAssignableFrom(typeof(int)) + "," + typeof(int?).IsAssignableFrom(typeof(int)) + "," + typeof(long).IsAssignableFrom(typeof(int)) + "," + typeof(object[]).IsAssignableFrom(typeof(string[])) + "," + typeof(int[]).IsAssignableFrom(typeof(uint[])) + "," + typeof(IList).IsAssignableFrom(typeof(int[])));
        Case("type.isassignable.null", () => typeof(object).IsAssignableFrom(null));
        Case("type.issubclass", () => typeof(object).IsSubclassOf(typeof(object)) + "," + typeof(int).IsSubclassOf(typeof(ValueType)) + "," + typeof(IEnumerable).IsSubclassOf(typeof(object)));
        Case("type.isinstance", () => typeof(IList).IsInstanceOfType(new int[0]) + "," + typeof(int).IsInstanceOfType(null) + "," + typeof(int?).IsInstanceOfType(5));
        Case("type.interfaces.order", () => string.Join(",", typeof(List<int>).GetInterfaces().Select(i => i.Name).ToArray()));
        Case("type.interfaces.array", () => string.Join(",", typeof(int[]).GetInterfaces().Select(i => i.Name).OrderBy(x => x).ToArray()));
        Case("type.interfaces.string", () => string.Join(",", typeof(string).GetInterfaces().Select(i => i.Name).OrderBy(x => x).ToArray()));
        Case("type.interfaces.dict", () => string.Join(",", typeof(Dictionary<int, int>).GetInterfaces().Select(i => i.Name).ToArray()));
        Case("type.basetype.chain", () => { var l = new List<string>(); for (var t = typeof(ArgumentNullException); t != null; t = t.BaseType) l.Add(t.Name); return string.Join(",", l.ToArray()); });
        Case("type.guid", () => typeof(int).GUID + "," + typeof(string).GUID + "," + typeof(IDisposable).GUID + "," + typeof(object).GUID + "," + typeof(Exception).GUID + "," + typeof(IEnumerable).GUID);
        Case("type.guid.generic", () => typeof(List<int>).GUID == typeof(List<string>).GUID);
        Case("type.guid.user", () => typeof(Tagged).GUID == Guid.Empty);
        Case("type.metadatatoken", () => typeof(int).MetadataToken > 0);
        Case("type.module", () => typeof(int).Module.Name + "," + typeof(int).Module.ScopeName + "," + typeof(List<int>).Module.Name);
        Case("type.module.asm", () => typeof(Uri).Module.Name + "," + typeof(Uri).Module.Assembly.GetName().Name);
        Case("type.structlayout", () => typeof(Packed).StructLayoutAttribute.Pack + "," + typeof(Packed).StructLayoutAttribute.Value + "," + typeof(Union).StructLayoutAttribute.Value + "," + typeof(WithStr).StructLayoutAttribute.CharSet + "," + typeof(Tagged).StructLayoutAttribute.Value + "," + typeof(int).StructLayoutAttribute.Value);
        Case("type.attributes", () => typeof(string).Attributes + "|" + typeof(IDisposable).Attributes + "|" + typeof(Tagged).Attributes + "|" + typeof(int).Attributes + "|" + typeof(Dictionary<int, int>.KeyCollection).Attributes + "|" + typeof(Environment).Attributes);
        Case("type.istypes", () => { Func<Type, string> f = t => (t.IsClass ? "C" : "") + (t.IsValueType ? "V" : "") + (t.IsInterface ? "I" : "") + (t.IsEnum ? "E" : "") + (t.IsAbstract ? "A" : "") + (t.IsSealed ? "S" : "") + (t.IsPrimitive ? "P" : "") + (t.IsPublic ? "U" : "") + (t.IsNested ? "N" : "") + (t.IsGenericType ? "G" : "") + (t.IsGenericTypeDefinition ? "D" : "") + (t.IsArray ? "R" : "") + (t.IsByRef ? "B" : "") + (t.IsPointer ? "O" : "") + (t.IsSerializable ? "Z" : "") + (t.IsMarshalByRef ? "M" : "") + (t.IsCOMObject ? "O" : "") + (t.ContainsGenericParameters ? "X" : ""); return string.Join(" ", new[] { typeof(int), typeof(string), typeof(object), typeof(IDisposable), typeof(DayOfWeek), typeof(Enum), typeof(ValueType), typeof(Array), typeof(int[]), typeof(List<>), typeof(List<int>), typeof(Nullable<>), typeof(int?), typeof(Delegate), typeof(Action), typeof(Environment), typeof(Math), typeof(MarshalByRefObject), typeof(Thread), typeof(Stream), typeof(IntPtr), typeof(void), typeof(Tagged), typeof(Tagged[]), typeof(Packed), typeof(int).MakeByRefType(), typeof(int*), typeof(TypedReference), typeof(ArgIterator) }.Select(t => t.Name + "=" + f(t)).ToArray()); });
        Case("type.isbyreflike", () => typeof(TypedReference).IsPrimitive + "," + typeof(IntPtr).IsPrimitive + "," + typeof(UIntPtr).IsPrimitive + "," + typeof(decimal).IsPrimitive + "," + typeof(DateTime).IsPrimitive + "," + typeof(char).IsPrimitive + "," + typeof(double).IsPrimitive);
        Case("type.typecode", () => string.Join(",", new[] { typeof(int), typeof(string), typeof(object), typeof(DBNull), typeof(DayOfWeek), typeof(decimal), typeof(DateTime), typeof(IntPtr), typeof(char), typeof(bool), typeof(int?), typeof(F) }.Select(t => Type.GetTypeCode(t).ToString()).ToArray()));
        Case("type.typecode.null", () => Type.GetTypeCode(null));
        Case("type.typehandle", () => Type.GetTypeFromHandle(typeof(int).TypeHandle) == typeof(int));
        Case("type.typehandle.default", () => Type.GetTypeFromHandle(default(RuntimeTypeHandle)));
        Case("type.typehandle.equals", () => typeof(int).TypeHandle.Equals(typeof(int).TypeHandle) + "," + typeof(int).TypeHandle.Equals((object)5) + "," + typeof(int).TypeHandle.GetHashCode().Equals(typeof(int).TypeHandle.GetHashCode()));
        Case("type.progid", () => Type.GetTypeFromProgID("Scripting.FileSystemObject") != null);
        Case("type.progid.bad", () => Type.GetTypeFromProgID("No.Such.Prog.ID"));
        Case("type.clsid", () => Type.GetTypeFromCLSID(new Guid("0D43FE01-F093-11CF-8940-00A0C9054228")).Name);
        Case("type.defaultbinder", () => Type.DefaultBinder.GetType().Name + "," + Type.Delimiter + "," + Type.EmptyTypes.Length + "," + Type.Missing + "," + Type.FilterName.GetType().Name);
        Case("type.filters", () => string.Join(",", typeof(string).FindMembers(MemberTypes.Method, BindingFlags.Public | BindingFlags.Instance, Type.FilterName, "Trim*").Select(m => m.Name).Distinct().OrderBy(x => x).ToArray()));
        Case("type.filters.case", () => string.Join(",", typeof(string).FindMembers(MemberTypes.Method, BindingFlags.Public | BindingFlags.Instance, Type.FilterNameIgnoreCase, "trim").Select(m => m.Name).Distinct().ToArray()));
        Case("type.filters.attr", () => string.Join(",", typeof(Math).FindMembers(MemberTypes.Field, BindingFlags.Public | BindingFlags.Static, Type.FilterAttribute, FieldAttributes.Literal).Select(m => m.Name).OrderBy(x => x).ToArray()));
        Case("type.findinterfaces", () => string.Join(",", typeof(List<int>).FindInterfaces(Module.FilterTypeName, "IList*").Select(m => m.Name).OrderBy(x => x).ToArray()));

        // Delegates
        Case("deleg.basic", () => { Op o = Add; return o(1, 2) + "," + o.Method.Name + "," + o.Target + "," + o.GetInvocationList().Length; });
        Case("deleg.instance", () => { var p = new P(); Op o = p.AddInst; return o(1, 2) + "," + (o.Target == p) + "," + o.Method.DeclaringType.Name; });
        Case("deleg.combine", () => { Action a = () => { }; Action b = () => { }; var c = a + b; var d = c - a; return c.GetInvocationList().Length + "," + d.GetInvocationList().Length + "," + ((a + a) - a).GetInvocationList().Length + "," + ((Action)null - a == null); });
        Case("deleg.remove.last", () => { Action a = () => { }; var c = a + a + a; return (c - a).GetInvocationList().Length; });
        Case("deleg.combine.types", () => Delegate.Combine(new Action(() => { }), new Action<int>(i => { })));
        Case("deleg.combine.null", () => Delegate.Combine((Delegate)null, null) == null);
        Case("deleg.combine.array.null", () => Delegate.Combine((Delegate[])null) == null);
        Case("deleg.remove.all", () => Delegate.RemoveAll(null, null) == null);
        Case("deleg.createdelegate", () => Delegate.CreateDelegate(typeof(Op), typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic)).DynamicInvoke(3, 4));
        Case("deleg.createdelegate.bad", () => Delegate.CreateDelegate(typeof(Func<int>), typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic)));
        Case("deleg.createdelegate.nothrow", () => Delegate.CreateDelegate(typeof(Func<int>), typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic), false) == null);
        Case("deleg.createdelegate.closed", () => { var p = new P(); return Delegate.CreateDelegate(typeof(Func<int, int, int>), p, "AddInst").DynamicInvoke(1, 1); });
        Case("deleg.createdelegate.closed.missing", () => Delegate.CreateDelegate(typeof(Func<int, int, int>), new P(), "Nope"));
        Case("deleg.createdelegate.type", () => Delegate.CreateDelegate(typeof(Func<int, int, int>), typeof(P), "Add").DynamicInvoke(5, 6));
        Case("deleg.createdelegate.null", () => Delegate.CreateDelegate(null, typeof(P), "Add"));
        Case("deleg.createdelegate.notdelegate", () => Delegate.CreateDelegate(typeof(int), typeof(P), "Add"));
        Case("deleg.createdelegate.abstract", () => Delegate.CreateDelegate(typeof(Delegate), typeof(P), "Add"));
        Case("deleg.createdelegate.open", () => { var m = typeof(P).GetMethod("AddInst", BindingFlags.Instance | BindingFlags.NonPublic); var d = (Func<P, int, int, int>)Delegate.CreateDelegate(typeof(Func<P, int, int, int>), m); return d(new P(), 1, 2); });
        Case("deleg.createdelegate.covariance", () => { Func<object> f = (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), typeof(P).GetMethod("Str", BindingFlags.Static | BindingFlags.NonPublic)); return f(); });
        Case("deleg.createdelegate.valuetype.ret", () => { Func<object> f = (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), typeof(P).GetMethod("IntRet", BindingFlags.Static | BindingFlags.NonPublic)); return f(); });
        Case("deleg.dynamicinvoke.args", () => { Op o = Add; return o.DynamicInvoke(1); });
        Case("deleg.dynamicinvoke.type", () => { Op o = Add; return o.DynamicInvoke("a", 2); });
        Case("deleg.dynamicinvoke.null.valuetype", () => { Op o = Add; return o.DynamicInvoke(null, 2); });
        Case("deleg.dynamicinvoke.throws", () => { Action o = () => { throw new InvalidOperationException("inner"); }; return o.DynamicInvoke(); });
        Case("deleg.equals", () => { Op a = Add, b = Add; return a.Equals(b) + "," + (a == b) + "," + ReferenceEquals(a, b) + "," + (a.GetHashCode() == b.GetHashCode()); });
        Case("deleg.equals.lambda", () => { Action a = () => { }; Action b = () => { }; return a.Equals(b); });
        Case("deleg.tostring", () => { Op o = Add; return o.ToString(); });
        Case("deleg.method.lambda", () => { int c = 0; Action a = () => c++; return a.Method.Name.StartsWith("<") + "," + (a.Target != null) + "," + a.Method.DeclaringType.Name.StartsWith("<>"); });
        Case("deleg.beginend", () => { Op o = Add; var r = o.BeginInvoke(1, 2, null, null); return o.EndInvoke(r) + "," + r.IsCompleted + "," + r.CompletedSynchronously + "," + (r.AsyncState == null); });
        Case("deleg.beginend.callback", () => { Op o = Add; var ev = new ManualResetEvent(false); object st = null; o.BeginInvoke(1, 2, ar => { st = ar.AsyncState; ev.Set(); }, "state"); ev.WaitOne(5000); return st; });
        Case("deleg.endinvoke.twice", () => { Op o = Add; var r = o.BeginInvoke(1, 2, null, null); o.EndInvoke(r); return o.EndInvoke(r); });
        Case("deleg.endinvoke.wrong", () => { Op o = Add; Op o2 = Add; var r = o.BeginInvoke(1, 2, null, null); return o2.EndInvoke(r); });
        Case("deleg.endinvoke.throws", () => { Action a = () => { throw new InvalidOperationException("x"); }; var r = a.BeginInvoke(null, null); r.AsyncWaitHandle.WaitOne(); try { a.EndInvoke(r); return "none"; } catch (Exception e) { return e.GetType().Name + "," + e.Message; } });
        Case("deleg.multicast.ret", () => { Func<int> a = () => 1; Func<int> b = () => 2; return (a + b)(); });
        Case("deleg.multicast.throw", () => { int n = 0; Action a = () => { n++; throw new Exception("a"); }; Action b = () => n += 10; try { (a + b)(); } catch (Exception) { } return n; });
        Case("deleg.invoke.null", () => { Action a = null; a(); return 0; });
        Case("deleg.getinvocation.null", () => { Action a = null; return a.GetInvocationList(); });
        Case("deleg.ctor.nullmethod", () => Activator.CreateInstance(typeof(Action), (object)null, (IntPtr)0));
        Case("deleg.serialize", () => { var d = new Func<int, int, int>(Add); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, d); ms.Position = 0; var r = (Func<int, int, int>)bf.Deserialize(ms); return r(2, 3); });
        Case("deleg.serialize.lambda", () => { Action d = () => { }; var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, d); return ms.Length > 0; });
        Case("deleg.serialize.nonserializable.target", () => { var d = new Func<int>(new NonSer().Get); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); bf.Serialize(new MemoryStream(), d); return 0; });
        Case("deleg.getobjectdata", () => { var d = new Func<int, int, int>(Add); var info = new SerializationInfo(d.GetType(), new FormatterConverter()); d.GetObjectData(info, new StreamingContext()); return info.MemberCount + "," + info.FullTypeName + "," + info.MemberCount; });

        // Nullable boxing
        Case("nullable.box", () => { int? a = 5; int? b = null; object x = a; object y = b; return x.GetType() + "," + (y == null) + "," + x.Equals(5) + "," + a.GetHashCode() + "," + b.GetHashCode() + "," + a.ToString() + "," + "[" + b.ToString() + "]"; });
        Case("nullable.getvalue", () => { int? a = null; return a.Value; });
        Case("nullable.getvalueordefault", () => { int? a = null; return a.GetValueOrDefault(7) + "," + a.GetValueOrDefault(); });
        Case("nullable.unbox.null", () => { object o = null; return (int)o; });
        Case("nullable.unbox.nullable", () => { object o = null; return ((int?)o).HasValue; });
        Case("nullable.unbox.wrong", () => { object o = 5L; return (int?)o; });
        Case("nullable.unbox.enum", () => { object o = E.Z; return (int?)o; });
        Case("nullable.unbox.enum2", () => { object o = 5; return (E?)o; });
        Case("nullable.unbox.enum3", () => { object o = 5; return (E)o; });
        Case("nullable.compare", () => Nullable.Compare<int>(null, 5) + "," + Nullable.Compare<int>(5, null) + "," + Nullable.Compare<int>(null, null) + "," + Nullable.Equals<int>(null, null) + "," + Nullable.Equals<int>(1, null));
        Case("nullable.underlying", () => Nullable.GetUnderlyingType(typeof(int?)) + "," + Nullable.GetUnderlyingType(typeof(int)) + "," + Nullable.GetUnderlyingType(typeof(Nullable<>)) + "," + Nullable.GetUnderlyingType(typeof(List<int>)));
        Case("nullable.underlying.null", () => Nullable.GetUnderlyingType(null));
        Case("nullable.activator", () => Activator.CreateInstance(typeof(int?)) == null);
        Case("nullable.activator.args", () => Activator.CreateInstance(typeof(int?), 5));
        Case("nullable.activator.args.null", () => Activator.CreateInstance(typeof(int?), (object)null) == null);
        Case("nullable.ctor.invoke", () => typeof(int?).GetConstructor(new[] { typeof(int) }).Invoke(new object[] { 5 }));
        Case("nullable.field.invoke", () => typeof(int?).GetProperty("HasValue").GetValue(null, null));
        Case("nullable.generic.instance", () => typeof(int?).GetProperty("HasValue").GetValue((int?)5, null));
        Case("nullable.equals.boxed", () => { int? a = 5; return a.Equals((object)5) + "," + a.Equals(null) + "," + ((int?)null).Equals(null) + "," + ((int?)null).Equals((object)5); });
        Case("nullable.convert", () => Convert.ChangeType((int?)5, typeof(long)));
        Case("nullable.convert.to", () => Convert.ChangeType(5, typeof(long?)));
        Case("nullable.convert.null", () => Convert.ChangeType(null, typeof(long?)) == null);
        Case("nullable.convert.null.value", () => Convert.ChangeType(null, typeof(long)));
        Case("nullable.enum.parse", () => Enum.Parse(typeof(E?), "Z"));
        Case("nullable.enum.type", () => typeof(E?).IsEnum + "," + typeof(E?).IsValueType + "," + typeof(E?).GetGenericTypeDefinition().Name);
        Case("nullable.getenumunderlying", () => Enum.GetUnderlyingType(typeof(E?)));
        Case("nullable.typecode", () => Type.GetTypeCode(typeof(int?)));
        Case("nullable.isnullable.default", () => default(int?).GetType());
        Case("nullable.gettype.null", () => ((int?)null).GetType());
        Case("nullable.box.struct", () => { Nullable<KV> k = new KV { A = 1 }; object o = k; return o.GetType().Name; });
        Case("nullable.compareto", () => ((IComparable)(int?)5).CompareTo(6));
        Case("nullable.compareto.null", () => ((IComparable)(int?)5).CompareTo(null));
        Case("nullable.cast.interface", () => { IComparable c = 5; var n = (int?)c; return n; });
        Case("nullable.is", () => { object o = 5; return (o is int?) + "," + (o is long?) + "," + ((object)null is int?); });
        Case("nullable.as", () => { object o = "x"; return (o as int?) == null; });

        // WeakReference, GCHandle, GC
        Case("weak.basic", () => { var o = new object(); var w = new WeakReference(o); var r = w.IsAlive + "," + (w.Target == o) + "," + w.TrackResurrection; GC.KeepAlive(o); return r; });
        Case("weak.collected", () => { var w = MakeWeak(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return w.IsAlive + "," + (w.Target == null); });
        Case("weak.generic", () => { var o = new object(); var w = new WeakReference<object>(o); object t; var r = w.TryGetTarget(out t) + "," + (t == o); w.SetTarget(null); object t2; return r + "," + w.TryGetTarget(out t2) + "," + (t2 == null); });
        Case("weak.settarget", () => { var w = new WeakReference(new object()); w.Target = "x"; return w.Target; });
        Case("weak.trackres", () => new WeakReference(new object(), true).TrackResurrection);
        Case("weak.serialize", () => { var w = new WeakReference("x"); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, w); ms.Position = 0; return ((WeakReference)bf.Deserialize(ms)).Target; });
        Case("weak.generic.serialize", () => { var w = new WeakReference<string>("x"); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, w); ms.Position = 0; string t; ((WeakReference<string>)bf.Deserialize(ms)).TryGetTarget(out t); return t; });
        Case("gch.normal", () => { var o = new object(); var h = GCHandle.Alloc(o); var r = h.IsAllocated + "," + (h.Target == o) + "," + (GCHandle.FromIntPtr(GCHandle.ToIntPtr(h)).Target == o); h.Free(); return r + "," + h.IsAllocated; });
        Case("gch.pinned", () => { var a = new byte[4]; var h = GCHandle.Alloc(a, GCHandleType.Pinned); var p = h.AddrOfPinnedObject(); Marshal.WriteByte(p, 1, 9); h.Free(); return a[1]; });
        Case("gch.pinned.nonblittable", () => { var h = GCHandle.Alloc(new object[1], GCHandleType.Pinned); return 0; });
        Case("gch.pinned.string", () => { var h = GCHandle.Alloc("abc", GCHandleType.Pinned); var p = h.AddrOfPinnedObject(); var r = Marshal.ReadInt16(p, 2); h.Free(); return r; });
        Case("gch.pinned.struct.object", () => { var h = GCHandle.Alloc(new Packed(), GCHandleType.Pinned); h.Free(); return 0; });
        Case("gch.addr.normal", () => { var h = GCHandle.Alloc(new object()); try { return h.AddrOfPinnedObject(); } finally { h.Free(); } });
        Case("gch.free.twice", () => { var h = GCHandle.Alloc(new object()); h.Free(); h.Free(); return 0; });
        Case("gch.default.free", () => { default(GCHandle).Free(); return 0; });
        Case("gch.default.target", () => default(GCHandle).Target);
        Case("gch.weak", () => { var o = new object(); var h = GCHandle.Alloc(o, GCHandleType.Weak); var r = h.Target == o; h.Free(); GC.KeepAlive(o); return r; });
        Case("gch.weaktrack", () => { var h = GCHandle.Alloc(new object(), GCHandleType.WeakTrackResurrection); h.Free(); return 0; });
        Case("gch.equals", () => { var o = new object(); var h = GCHandle.Alloc(o); var h2 = GCHandle.FromIntPtr(GCHandle.ToIntPtr(h)); var r = (h == h2) + "," + h.Equals(h2) + "," + (h != default(GCHandle)); h.Free(); return r; });
        Case("gch.fromintptr.zero", () => GCHandle.FromIntPtr(IntPtr.Zero).IsAllocated);
        Case("gch.settarget", () => { var h = GCHandle.Alloc("a"); h.Target = "b"; var r = h.Target; h.Free(); return r; });
        Case("gch.settarget.pinned", () => { var h = GCHandle.Alloc(new byte[1], GCHandleType.Pinned); try { h.Target = new byte[2]; return 0; } finally { h.Free(); } });
        Case("gch.alloc.null.pinned", () => { var h = GCHandle.Alloc(null, GCHandleType.Pinned); var r = h.AddrOfPinnedObject(); h.Free(); return r; });
        Case("gch.explicit", () => { var h = GCHandle.Alloc("z"); var i = (IntPtr)h; var h2 = (GCHandle)i; var r = h2.Target; h.Free(); return r; });
        Case("gc.collect.bad", () => { GC.Collect(-1); return 0; });
        Case("gc.collect.high", () => { GC.Collect(5); return 0; });
        Case("gc.collect.mode.bad", () => { GC.Collect(0, (GCCollectionMode)9); return 0; });
        Case("gc.collectioncount", () => { var c = GC.CollectionCount(0); GC.Collect(0); return GC.CollectionCount(0) > c; });
        Case("gc.collectioncount.bad", () => GC.CollectionCount(-1));
        Case("gc.maxgeneration", () => GC.MaxGeneration);
        Case("gc.addmemorypressure", () => { GC.AddMemoryPressure(1000); GC.RemoveMemoryPressure(1000); return 0; });
        Case("gc.addmemorypressure.bad", () => { GC.AddMemoryPressure(0); return 0; });
        Case("gc.removememorypressure.bad", () => { GC.RemoveMemoryPressure(-5); return 0; });
        Case("gc.removememorypressure.over", () => { GC.RemoveMemoryPressure(long.MaxValue); return 0; });
        Case("gc.suppressfinalize.null", () => { GC.SuppressFinalize(null); return 0; });
        Case("gc.reregister.null", () => { GC.ReRegisterForFinalize(null); return 0; });
        Case("gc.keepalive.null", () => { GC.KeepAlive(null); return 0; });
        Case("gc.gettotalmemory", () => GC.GetTotalMemory(true) > 0);
        Case("gc.isserver", () => GCSettings.IsServerGC);
        Case("gc.registerforfullnotification.bad", () => { GC.RegisterForFullGCNotification(0, 10); return 0; });
        Case("gc.registerforfullnotification.bad2", () => { GC.RegisterForFullGCNotification(10, 100); return 0; });
        Case("gc.waitforfull.notregistered", () => GC.WaitForFullGCApproach(0));
        Case("gc.trystartnogc.bad", () => GC.TryStartNoGCRegion(long.MaxValue));
        Case("gc.endnogc.notin", () => { GC.EndNoGCRegion(); return 0; });
        Case("gc.collect.optimized", () => { GC.Collect(0, GCCollectionMode.Optimized); GC.Collect(0, GCCollectionMode.Forced); return 0; });
        Case("gc.collect.blocking", () => { GC.Collect(0, GCCollectionMode.Forced, true); return 0; });
        Case("gc.collect.blocking.bad", () => { GC.Collect(0, GCCollectionMode.Optimized, false); return 0; });
        Case("gc.totalpause", () => GC.GetTotalMemory(false) > 0);
        Case("gc.allocateuninit", () => 0);

        // Interlocked / Volatile / MemoryBarrier
        Case("interlocked.basic", () => { int a = 5; long b = 5; var r = Interlocked.Increment(ref a) + "," + Interlocked.Decrement(ref b) + "," + Interlocked.Add(ref a, 10) + "," + Interlocked.Exchange(ref a, 1) + "," + Interlocked.CompareExchange(ref a, 9, 1) + "," + a; return r; });
        Case("interlocked.overflow", () => { int a = int.MaxValue; return Interlocked.Increment(ref a); });
        Case("interlocked.read", () => { long a = 1L << 40; return Interlocked.Read(ref a); });
        Case("interlocked.exchange.float", () => { float f = 1.5f; var o = Interlocked.Exchange(ref f, 2.5f); return o + "," + f; });
        Case("interlocked.exchange.double", () => { double f = 1.5; var o = Interlocked.Exchange(ref f, 2.5); return o + "," + f; });
        Case("interlocked.cmpxchg.double", () => { double f = 1.5; var o = Interlocked.CompareExchange(ref f, 2.5, 1.5); return o + "," + f; });
        Case("interlocked.cmpxchg.object", () => { object f = "a"; var o = Interlocked.CompareExchange(ref f, "b", "a"); return o + "," + f; });
        Case("interlocked.cmpxchg.generic", () => { string f = "a"; var o = Interlocked.CompareExchange<string>(ref f, "b", "a"); return o + "," + f; });
        Case("interlocked.exchange.generic.valuetype", () => { int f = 1; return typeof(Interlocked).GetMethod("Exchange", new[] { typeof(int).MakeByRefType(), typeof(int) }) != null; });
        Case("interlocked.exchange.intptr", () => { IntPtr p = (IntPtr)5; return Interlocked.Exchange(ref p, (IntPtr)6) + "," + p; });
        Case("interlocked.methods.count", () => typeof(Interlocked).GetMethods().Length);
        Case("volatile.basic", () => { int a = 5; var r = Volatile.Read(ref a); Volatile.Write(ref a, 6); return r + "," + a; });
        Case("volatile.methods", () => string.Join(",", typeof(Volatile).GetMethods().Where(m => m.DeclaringType == typeof(Volatile)).Select(m => m.Name + "/" + m.GetParameters().Length).OrderBy(x => x).ToArray()));
        Case("thread.memorybarrier", () => { Thread.MemoryBarrier(); Thread.VolatileRead(ref TS.Plain); Thread.VolatileWrite(ref TS.Plain, 3); return TS.Plain; });
        Case("thread.spinwait", () => { Thread.SpinWait(10); Thread.SpinWait(0); Thread.SpinWait(-1); return 0; });
        Case("thread.sleep.bad", () => { Thread.Sleep(-2); return 0; });
        Case("thread.sleep.infinite.ts", () => { Thread.Sleep(TimeSpan.FromMilliseconds(-2)); return 0; });
        Case("thread.sleep.big", () => { Thread.Sleep(TimeSpan.FromMilliseconds((double)int.MaxValue + 10)); return 0; });
        Case("thread.yield", () => Thread.Yield() || true);
        Case("thread.priority", () => { var t = new Thread(() => { }); var a = t.Priority; t.Priority = ThreadPriority.Highest; return a + "," + t.Priority; });
        Case("thread.priority.bad", () => { var t = new Thread(() => { }); t.Priority = (ThreadPriority)9; return 0; });
        Case("thread.name.twice", () => { var t = new Thread(() => { }); t.Name = "a"; t.Name = "b"; return t.Name; });
        Case("thread.name.null.twice", () => { var t = new Thread(() => { }); t.Name = null; t.Name = "b"; t.Name = null; return t.Name; });
        Case("thread.state", () => { var ev = new ManualResetEvent(false); var t = new Thread(() => ev.WaitOne()); var a = t.ThreadState; t.IsBackground = true; var b = t.ThreadState; t.Start(); Thread.Sleep(100); var c = t.ThreadState; ev.Set(); t.Join(); return a + "," + b + "," + c + "," + t.ThreadState; });
        Case("thread.start.twice", () => { var t = new Thread(() => { }); t.Start(); t.Join(); t.Start(); return 0; });
        Case("thread.join.notstarted", () => { var t = new Thread(() => { }); t.Join(); return 0; });
        Case("thread.join.timeout", () => { var ev = new ManualResetEvent(false); var t = new Thread(() => ev.WaitOne()); t.IsBackground = true; t.Start(); var r = t.Join(10); ev.Set(); return r; });
        Case("thread.join.bad", () => { var t = new Thread(() => { }); t.Start(); return t.Join(-5); });
        Case("thread.abort.notstarted", () => { var t = new Thread(() => { }); t.Abort(); return t.ThreadState; });
        Case("thread.abort.state", () => { var t = new Thread(() => { try { Thread.Sleep(5000); } catch (ThreadAbortException e) { Thread.ResetAbort(); } }); t.Start(); Thread.Sleep(50); t.Abort("st"); t.Join(); return t.ThreadState; });
        Case("thread.abort.exceptionstate", () => { object st = null; var t = new Thread(() => { try { Thread.Sleep(5000); } catch (ThreadAbortException e) { st = e.ExceptionState; Thread.ResetAbort(); } }); t.Start(); Thread.Sleep(50); t.Abort("zzz"); t.Join(); return st; });
        Case("thread.abort.reset.notaborting", () => { Thread.ResetAbort(); return 0; });
        Case("thread.suspend", () => { var t = new Thread(() => Thread.Sleep(300)); t.IsBackground = true; t.Start(); Thread.Sleep(50); t.Suspend(); var s = t.ThreadState; t.Resume(); t.Join(); return s; });
        Case("thread.interrupt", () => { var t = new Thread(() => { try { Thread.Sleep(5000); } catch (ThreadInterruptedException e) { Thread.CurrentThread.Name = e.Message; } }); t.Start(); Thread.Sleep(50); t.Interrupt(); t.Join(); return t.Name; });
        Case("thread.interrupt.pending", () => { Thread.CurrentThread.Interrupt(); try { Thread.Sleep(1); return "no"; } catch (ThreadInterruptedException e) { return "interrupted:" + e.Message; } });
        Case("thread.current.name", () => Thread.CurrentThread.Name);
        Case("thread.current.ids", () => (Thread.CurrentThread.ManagedThreadId > 0) + "," + Thread.CurrentThread.IsAlive + "," + Thread.CurrentThread.IsThreadPoolThread + "," + Thread.CurrentThread.IsBackground);
        Case("thread.apartment", () => Thread.CurrentThread.GetApartmentState() + "," + Thread.CurrentThread.TrySetApartmentState(ApartmentState.STA));
        Case("thread.apartment.set", () => { var t = new Thread(() => { }); t.SetApartmentState(ApartmentState.STA); var a = t.GetApartmentState(); try { t.SetApartmentState(ApartmentState.MTA); return a + ",no"; } catch (Exception e) { return a + "," + e.GetType().Name + "," + e.Message; } });
        Case("thread.apartment.unknown", () => { var t = new Thread(() => { }); t.SetApartmentState(ApartmentState.Unknown); return t.GetApartmentState(); });
        Case("thread.culture", () => { var t = new Thread(() => { }); return t.CurrentCulture.Name == CultureInfo.CurrentCulture.Name; });
        Case("thread.culture.set.neutral", () => { Thread.CurrentThread.CurrentCulture = new CultureInfo("de"); return 0; });
        Case("thread.culture.set.invariant.ui", () => { Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture; return Thread.CurrentThread.CurrentUICulture.Name == ""; });
        Case("thread.culture.set.null", () => { Thread.CurrentThread.CurrentCulture = null; return 0; });
        Case("thread.maxstack.small", () => { var t = new Thread(() => { }, 1); t.Start(); t.Join(); return 0; });
        Case("thread.maxstack.neg", () => new Thread(() => { }, -1));
        Case("thread.ctor.null", () => new Thread((ThreadStart)null));
        Case("thread.ctor.parameterized", () => { object got = null; var t = new Thread(o => got = o); t.Start("p"); t.Join(); return got; });
        Case("thread.ctor.parameterized.nostart", () => { var t = new Thread(o => { }); t.Start(); t.Join(); return 0; });
        Case("thread.getdomain", () => Thread.GetDomain().FriendlyName.Length > 0);
        Case("thread.getdomainid", () => Thread.GetDomainID() >= 0);
        Case("thread.principal", () => Thread.CurrentPrincipal == null ? "null" : Thread.CurrentPrincipal.GetType().Name + "," + Thread.CurrentPrincipal.Identity.IsAuthenticated);
        Case("thread.principal.set.null", () => { Thread.CurrentPrincipal = null; return 0; });
        Case("thread.executioncontext", () => Thread.CurrentThread.ExecutionContext == null);
        Case("thread.beginendcritical", () => { Thread.BeginCriticalRegion(); Thread.EndCriticalRegion(); Thread.BeginThreadAffinity(); Thread.EndThreadAffinity(); return 0; });
        Case("thread.unhandled.name", () => { var t = new Thread(() => { }); return t.ManagedThreadId > 0 && t.Name == null; });
        Case("thread.gethashcode", () => { var t = new Thread(() => { }); return t.GetHashCode() == t.ManagedThreadId; });
        Case("thread.tostring", () => new Thread(() => { }).ToString());
        Case("thread.disablecomobjecteagerCleanup", () => { Thread.CurrentThread.DisableComObjectEagerCleanup(); return 0; });
        Case("thread.getcompressedstack", () => Thread.CurrentThread.GetCompressedStack() == null);

        // Misc object model
        Case("object.memberwiseclone", () => { var c = new Cl { A = 1, L = new List<int>() }; var d = c.Clone(); return (d.A == 1) + "," + ReferenceEquals(c.L, d.L) + "," + ReferenceEquals(c, d); });
        Case("object.gettype.hash", () => typeof(int).GetHashCode() == typeof(int).GetHashCode());
        Case("object.tostring", () => new object().ToString() + "," + new Tagged().ToString() + "," + typeof(Tagged).ToString());
        Case("object.equals.static", () => object.Equals(null, null) + "," + object.Equals(1, 1L) + "," + object.Equals(1, 1) + "," + object.ReferenceEquals(1, 1) + "," + object.ReferenceEquals("a", "a"));
        Case("valuetype.equals", () => new KV { A = 1, B = "x" }.Equals(new KV { A = 1, B = "x" }) + "," + new KV { A = 1, B = "x" }.Equals(new KV { A = 2, B = "x" }) + "," + new KV { A = 1, B = null }.Equals(new KV { A = 1, B = null }));
        Case("valuetype.equals.float", () => new FS { F = float.NaN }.Equals(new FS { F = float.NaN }) + "," + new FS { F = 0f }.Equals(new FS { F = -0f }) + "," + new FD { D = double.NaN }.Equals(new FD { D = double.NaN }) + "," + new FD { D = 0.0 }.Equals(new FD { D = -0.0 }));
        Case("valuetype.equals.nested", () => new Outer { I = new KV { A = 1, B = "q" } }.Equals(new Outer { I = new KV { A = 1, B = "q" } }));
        Case("valuetype.equals.ref", () => { var l = new List<int>(); return new RS { L = l }.Equals(new RS { L = l }) + "," + new RS { L = l }.Equals(new RS { L = new List<int>() }); });
        Case("valuetype.equals.wrongtype", () => new KV().Equals(new FS()));
        Case("valuetype.equals.padding", () => new Padded { A = 1, B = 2 }.Equals(new Padded { A = 1, B = 2 }));
        Case("valuetype.hash.float", () => new FS { F = 0f }.GetHashCode() == new FS { F = -0f }.GetHashCode());
        Case("valuetype.tostring", () => new KV().ToString() + "," + default(Packed).ToString());
        Case("valuetype.default", () => default(KV).A + "," + (default(KV).B == null));
        Case("enum.format", () => string.Join(",", new object[] { F.AB, (F)8, (F)7, (F)0, E.X, (E)3, EL.Big, EL.Neg }.Select(o => o.ToString()).ToArray()));
        Case("enum.format.x", () => F.AB.ToString("X") + "," + E.X.ToString("X") + "," + EL.Neg.ToString("X") + "," + E.Z.ToString("D") + "," + F.AB.ToString("G") + "," + F.AB.ToString("F") + "," + ((F)9).ToString("F") + "," + ((F)8).ToString("F"));
        Case("enum.format.bad", () => E.X.ToString("Q"));
        Case("enum.format.empty", () => E.X.ToString(""));
        Case("enum.format.null", () => E.X.ToString((string)null));
        Case("enum.format.lower", () => E.X.ToString("g"));
        Case("enum.parse.num", () => Enum.Parse(typeof(E), "-1") + "," + Enum.Parse(typeof(E), " 5 ") + "," + Enum.Parse(typeof(F), "A, B") + "," + Enum.Parse(typeof(F), "a", true) + "," + Enum.Parse(typeof(F), "7"));
        Case("enum.parse.overflow", () => Enum.Parse(typeof(F), "300"));
        Case("enum.parse.overflow.neg", () => Enum.Parse(typeof(F), "-1"));
        Case("enum.parse.empty", () => Enum.Parse(typeof(F), ""));
        Case("enum.parse.ws", () => Enum.Parse(typeof(F), "   "));
        Case("enum.parse.null", () => Enum.Parse(typeof(F), null));
        Case("enum.parse.nulltype", () => Enum.Parse(null, "A"));
        Case("enum.parse.nonenum", () => Enum.Parse(typeof(int), "1"));
        Case("enum.parse.trailing.comma", () => Enum.Parse(typeof(F), "A,"));
        Case("enum.parse.leading.comma", () => Enum.Parse(typeof(F), ",A"));
        Case("enum.parse.double.comma", () => Enum.Parse(typeof(F), "A,,B"));
        Case("enum.parse.mixed", () => Enum.Parse(typeof(F), "1, B"));
        Case("enum.parse.hex", () => Enum.Parse(typeof(F), "0x1"));
        Case("enum.parse.plus", () => Enum.Parse(typeof(E), "+5"));
        Case("enum.parse.unicode.digits", () => Enum.Parse(typeof(E), "\u0665"));
        Case("enum.tryparse", () => { F f; E e; return Enum.TryParse("A,B", out f) + "," + f + "," + Enum.TryParse("zzz", out e) + "," + e + "," + Enum.TryParse("5", out e) + "," + Enum.TryParse("99", out e) + "," + e; });
        Case("enum.tryparse.nonenum", () => { int i; return Enum.TryParse("1", out i); });
        Case("enum.tryparse.null", () => { F f; return Enum.TryParse(null, out f); });
        Case("enum.tryparse.empty", () => { F f; return Enum.TryParse("", out f); });
        Case("enum.tryparse.ignorecase", () => { F f; return Enum.TryParse("ab", true, out f) + "," + f + "," + Enum.TryParse("ab", false, out f); });
        Case("enum.isdefined", () => Enum.IsDefined(typeof(F), 1) + "," + Enum.IsDefined(typeof(F), "AB") + "," + Enum.IsDefined(typeof(F), F.AB) + "," + Enum.IsDefined(typeof(F), (byte)3) + "," + Enum.IsDefined(typeof(F), 7));
        Case("enum.isdefined.wrongtype", () => Enum.IsDefined(typeof(F), E.X));
        Case("enum.isdefined.wrongint", () => Enum.IsDefined(typeof(F), 1L));
        Case("enum.isdefined.null", () => Enum.IsDefined(typeof(F), null));
        Case("enum.isdefined.nonenum", () => Enum.IsDefined(typeof(int), 1));
        Case("enum.isdefined.case", () => Enum.IsDefined(typeof(F), "a"));
        Case("enum.getname", () => Enum.GetName(typeof(F), 3) + "," + Enum.GetName(typeof(F), 7) + "," + Enum.GetName(typeof(F), (byte)1) + "," + Enum.GetName(typeof(E), (short)-1));
        Case("enum.getname.wrongtype", () => Enum.GetName(typeof(F), 1L));
        Case("enum.getname.null", () => Enum.GetName(typeof(F), null));
        Case("enum.getvalues.order", () => J(Enum.GetValues(typeof(F)).Cast<object>()));
        Case("enum.getvalues.type", () => Enum.GetValues(typeof(F)).GetType() + "," + Enum.GetValues(typeof(E)).Length);
        Case("enum.getnames.order", () => string.Join(",", Enum.GetNames(typeof(E)).ToArray()));
        Case("enum.getvalues.nonenum", () => Enum.GetValues(typeof(int)));
        Case("enum.toobject", () => Enum.ToObject(typeof(F), 300) + "," + Enum.ToObject(typeof(F), -1) + "," + Enum.ToObject(typeof(E), 99999) + "," + Enum.ToObject(typeof(EL), ulong.MaxValue));
        Case("enum.toobject.wrongtype", () => Enum.ToObject(typeof(F), "a"));
        Case("enum.toobject.bool", () => Enum.ToObject(typeof(F), true));
        Case("enum.toobject.char", () => Enum.ToObject(typeof(F), 'a'));
        Case("enum.toobject.double", () => Enum.ToObject(typeof(F), 1.0));
        Case("enum.toobject.enum", () => Enum.ToObject(typeof(F), E.Z));
        Case("enum.toobject.null", () => Enum.ToObject(typeof(F), null));
        Case("enum.toobject.nonenum", () => Enum.ToObject(typeof(int), 1));
        Case("enum.hasflag", () => F.AB.HasFlag(F.A) + "," + F.A.HasFlag(F.AB) + "," + F.A.HasFlag(F.None));
        Case("enum.hasflag.wrongtype", () => F.A.HasFlag((Enum)E.Z));
        Case("enum.hasflag.null", () => F.A.HasFlag(null));
        Case("enum.compareto", () => F.A.CompareTo(F.B) + "," + F.A.CompareTo(null));
        Case("enum.compareto.wrong", () => F.A.CompareTo(E.Z));
        Case("enum.compareto.underlying", () => F.A.CompareTo((byte)1));
        Case("enum.equals", () => F.A.Equals((byte)1) + "," + F.A.Equals(F.A) + "," + F.A.Equals(E.Y) + "," + F.None.Equals(E.Y));
        Case("enum.gettypecode", () => F.A.GetTypeCode() + "," + E.X.GetTypeCode() + "," + EL.Big.GetTypeCode());
        Case("enum.underlying", () => Enum.GetUnderlyingType(typeof(F)) + "," + Enum.GetUnderlyingType(typeof(EL)) + "," + Enum.GetUnderlyingType(typeof(DayOfWeek)));
        Case("enum.underlying.nonenum", () => Enum.GetUnderlyingType(typeof(int)));
        Case("enum.format.static", () => Enum.Format(typeof(F), F.AB, "G") + "," + Enum.Format(typeof(F), 3, "G") + "," + Enum.Format(typeof(F), (byte)3, "X"));
        Case("enum.format.static.wrong", () => Enum.Format(typeof(F), 3L, "G"));
        Case("enum.format.static.badfmt", () => Enum.Format(typeof(F), F.A, "ab"));
        Case("enum.format.static.nullfmt", () => Enum.Format(typeof(F), F.A, null));
        Case("enum.convert", () => ((IConvertible)F.AB).ToInt32(null) + "," + Convert.ToInt32(F.AB) + "," + Convert.ToString(F.AB) + "," + ((IConvertible)F.AB).ToString(null) + "," + Convert.ChangeType(F.AB, typeof(string)) + "," + Convert.ChangeType(F.AB, typeof(long)));
        Case("enum.convert.bool", () => ((IConvertible)F.AB).ToBoolean(null));
        Case("enum.convert.datetime", () => ((IConvertible)F.AB).ToDateTime(null));
        Case("enum.convert.char", () => ((IConvertible)F.AB).ToChar(null));
        Case("enum.convert.double", () => ((IConvertible)F.AB).ToDouble(null));
        Case("enum.convert.ctype.enum", () => Convert.ChangeType("A", typeof(F)));
        Case("enum.convert.ctype.int", () => Convert.ChangeType(3, typeof(F)));
        Case("enum.activator", () => Activator.CreateInstance(typeof(F)) + "," + Activator.CreateInstance(typeof(F), true));
        Case("enum.ctor.reflection", () => typeof(F).GetConstructors().Length + "," + typeof(F).GetFields().Length + "," + typeof(F).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length + "," + typeof(F).GetField("value__").Attributes);
        Case("enum.field.getvalue", () => typeof(F).GetField("A").GetValue(null) + "," + typeof(F).GetField("A").GetRawConstantValue() + "," + typeof(F).GetField("A").GetRawConstantValue().GetType());
        Case("enum.field.setvalue", () => { typeof(F).GetField("A").SetValue(null, F.B); return 0; });
        Case("enum.members.count", () => typeof(F).GetMembers().Length + "," + typeof(F).GetMethods().Length + "," + typeof(F).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance).Length);
        Case("enum.bitops", () => { F f = F.A; f |= F.C; f &= ~F.A; f ^= F.B; return f + "," + (int)f + "," + (F)((int)f << 1); });
        Case("enum.getunderlying.flags", () => typeof(F).IsDefined(typeof(FlagsAttribute), false));
        Case("enum.typedef", () => typeof(F).BaseType + "," + typeof(F).IsEnum + "," + typeof(Enum).IsEnum + "," + typeof(F).IsValueType + "," + typeof(Enum).IsValueType + "," + typeof(F).IsSealed + "," + typeof(F).Attributes);
        Case("enum.sbyte.names", () => ((SByteE)(-1)).ToString() + "," + ((SByteE)(-128)).ToString() + "," + ((SByteE)127).ToString() + "," + ((SByteE)(-3)).ToString());
        Case("enum.ulong.names", () => ((ULongE)ulong.MaxValue).ToString() + "," + ((ULongE)(ulong.MaxValue - 1)).ToString() + "," + ((ULongE)1).ToString() + "," + ((ULongE)5).ToString());
        Case("enum.ulong.flags", () => ((ULongF)(ulong.MaxValue)).ToString() + "," + ((ULongF)3).ToString() + "," + ((ULongF)(1UL << 63)).ToString() + "," + ((ULongF)(1UL << 62 | 1UL << 63)).ToString());
        Case("enum.char.underlying", () => 0);
        Case("enum.dupvalues", () => ((Dup)1).ToString() + "," + ((Dup)2).ToString() + "," + Dup.A + "," + Dup.B + "," + string.Join("/", Enum.GetNames(typeof(Dup))) + "," + Enum.GetName(typeof(Dup), 1) + "," + ((Dup)3).ToString());
        Case("enum.negflags", () => ((NegF)(-1)).ToString() + "," + ((NegF)(-2)).ToString() + "," + ((NegF)0).ToString() + "," + ((NegF)3).ToString());
        Case("enum.zeroflag.name", () => ((ZF)0).ToString() + "," + ((ZF)1).ToString() + "," + ((ZF)3).ToString() + "," + ((ZF)2).ToString());

        // Struct layout / marshal sizes
        Case("marshal.sizeof", () => Marshal.SizeOf(typeof(Packed)) + "," + Marshal.SizeOf(typeof(Union)) + "," + Marshal.SizeOf(typeof(WithStr)) + "," + Marshal.SizeOf(typeof(int)) + "," + Marshal.SizeOf(typeof(bool)) + "," + Marshal.SizeOf(typeof(char)) + "," + Marshal.SizeOf(typeof(DayOfWeek)) + "," + Marshal.SizeOf(typeof(decimal)) + "," + Marshal.SizeOf(typeof(Guid)) + "," + Marshal.SizeOf(typeof(DateTime)) + "," + Marshal.SizeOf(typeof(IntPtr)));
        Case("marshal.sizeof.string", () => Marshal.SizeOf(typeof(string)));
        Case("marshal.sizeof.object", () => Marshal.SizeOf(typeof(object)));
        Case("marshal.sizeof.generic", () => Marshal.SizeOf(typeof(List<int>)));
        Case("marshal.sizeof.array", () => Marshal.SizeOf(typeof(int[])));
        Case("marshal.sizeof.nonblittable", () => Marshal.SizeOf(typeof(KV)));
        Case("marshal.offsetof", () => Marshal.OffsetOf(typeof(Packed), "B") + "," + Marshal.OffsetOf(typeof(Packed), "C") + "," + Marshal.OffsetOf(typeof(Union), "F"));
        Case("marshal.offsetof.bad", () => Marshal.OffsetOf(typeof(Packed), "Z"));
        Case("marshal.offsetof.type", () => Marshal.OffsetOf(typeof(List<int>), "_size"));
        Case("marshal.structtoptr", () => { var p = Marshal.AllocHGlobal(16); try { Marshal.StructureToPtr(new Packed { A = 1, B = 2, C = 3 }, p, false); var r = Marshal.PtrToStructure<Packed>(p); return r.A + "," + r.B + "," + r.C + "," + Marshal.ReadInt32(p, 1); } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.structtoptr.str", () => { var p = Marshal.AllocHGlobal(32); try { Marshal.StructureToPtr(new WithStr { S = "hi", N = 5 }, p, false); var r = (WithStr)Marshal.PtrToStructure(p, typeof(WithStr)); return r.S + "," + r.N + "," + Marshal.ReadInt16(p, 4) + "," + Marshal.ReadInt16(p, 6) + "," + Marshal.ReadInt32(p, 16); } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.structtoptr.str.long", () => { var p = Marshal.AllocHGlobal(32); try { Marshal.StructureToPtr(new WithStr { S = "0123456789", N = 5 }, p, false); var r = (WithStr)Marshal.PtrToStructure(p, typeof(WithStr)); return r.S + "," + r.N + "," + Marshal.ReadInt16(p, 14); } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.structtoptr.null", () => { var p = Marshal.AllocHGlobal(16); try { Marshal.StructureToPtr(null, p, false); return 0; } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.structtoptr.zero", () => { Marshal.StructureToPtr(new Packed(), IntPtr.Zero, false); return 0; });
        Case("marshal.ptrtostructure.zero", () => Marshal.PtrToStructure(IntPtr.Zero, typeof(Packed)));
        Case("marshal.ptrtostructure.null", () => Marshal.PtrToStructure((IntPtr)8, (Type)null));
        Case("marshal.ptrtostructure.string", () => { var p = Marshal.AllocHGlobal(16); try { return Marshal.PtrToStructure(p, typeof(string)); } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.ptrtostructure.generic", () => { var p = Marshal.AllocHGlobal(16); try { return Marshal.PtrToStructure(p, typeof(List<int>)); } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.ptrtostructure.object", () => { var p = Marshal.AllocHGlobal(16); try { Marshal.WriteInt32(p, 77); var o = new Packedc(); Marshal.PtrToStructure(p, o); return o.A; } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.ptrtostructure.object.valuetype", () => { var p = Marshal.AllocHGlobal(16); try { Marshal.PtrToStructure(p, (object)new Packed()); return 0; } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.destroystructure", () => { var p = Marshal.AllocHGlobal(32); try { Marshal.StructureToPtr(new WithStr { S = "hi", N = 5 }, p, false); Marshal.DestroyStructure(p, typeof(WithStr)); return 0; } finally { Marshal.FreeHGlobal(p); } });
        Case("marshal.allocfree", () => { var p = Marshal.AllocHGlobal(10); Marshal.WriteByte(p, 9, 5); var r = Marshal.ReadByte(p, 9); p = Marshal.ReAllocHGlobal(p, (IntPtr)100); r += Marshal.ReadByte(p, 9); Marshal.FreeHGlobal(p); return r; });
        Case("marshal.alloc.neg", () => Marshal.AllocHGlobal(-1));
        Case("marshal.alloc.zero", () => Marshal.AllocHGlobal(0) != IntPtr.Zero);
        Case("marshal.free.zero", () => { Marshal.FreeHGlobal(IntPtr.Zero); return 0; });
        Case("marshal.cotaskmem", () => { var p = Marshal.AllocCoTaskMem(8); Marshal.WriteInt64(p, 5L); var r = Marshal.ReadInt64(p); Marshal.FreeCoTaskMem(p); return r; });
        Case("marshal.cotaskmem.neg", () => Marshal.AllocCoTaskMem(-1));
        Case("marshal.stringtohglobal", () => { var p = Marshal.StringToHGlobalAnsi("héllo"); var r = Marshal.PtrToStringAnsi(p) + "," + Marshal.ReadByte(p, 1) + "," + Marshal.PtrToStringAnsi(p, 2); Marshal.FreeHGlobal(p); return r; });
        Case("marshal.stringtohglobal.uni", () => { var p = Marshal.StringToHGlobalUni("a\0b"); var r = Marshal.PtrToStringUni(p) + "," + Marshal.PtrToStringUni(p, 3).Length + "," + Marshal.ReadInt16(p, 4); Marshal.FreeHGlobal(p); return r; });
        Case("marshal.stringtobstr", () => { var p = Marshal.StringToBSTR("abc"); var r = Marshal.ReadInt32(p, -4) + "," + Marshal.PtrToStringBSTR(p); Marshal.FreeBSTR(p); return r; });
        Case("marshal.stringtobstr.null", () => Marshal.StringToBSTR(null));
        Case("marshal.ptrtostring.zero", () => Marshal.PtrToStringAnsi(IntPtr.Zero) == null);
        Case("marshal.ptrtostring.neg", () => Marshal.PtrToStringAnsi((IntPtr)8, -1));
        Case("marshal.ptrtostring.uni.zero", () => Marshal.PtrToStringUni(IntPtr.Zero) == null);
        Case("marshal.ptrtostring.auto", () => { var p = Marshal.StringToHGlobalAuto("xyz"); var r = Marshal.PtrToStringAuto(p); Marshal.FreeHGlobal(p); return r; });
        Case("marshal.read.zero", () => Marshal.ReadInt32(IntPtr.Zero));
        Case("marshal.copy", () => { var p = Marshal.AllocHGlobal(8); var a = new byte[] { 1, 2, 3, 4 }; Marshal.Copy(a, 1, p, 3); var b = new byte[4]; Marshal.Copy(p, b, 0, 3); Marshal.FreeHGlobal(p); return Hex(b); });
        Case("marshal.copy.bad", () => { Marshal.Copy(new byte[2], 0, (IntPtr)8, 5); return 0; });
        Case("marshal.copy.null", () => { Marshal.Copy((byte[])null, 0, (IntPtr)8, 5); return 0; });
        Case("marshal.copy.zeroptr", () => { Marshal.Copy(new byte[2], 0, IntPtr.Zero, 1); return 0; });
        Case("marshal.copy.neg", () => { Marshal.Copy(new byte[2], -1, (IntPtr)8, 1); return 0; });
        Case("marshal.unsafeaddrofpinned", () => { var a = new int[2]; var h = GCHandle.Alloc(a, GCHandleType.Pinned); var r = Marshal.UnsafeAddrOfPinnedArrayElement(a, 1).ToInt64() - h.AddrOfPinnedObject().ToInt64(); h.Free(); return r; });
        Case("marshal.unsafeaddrofpinned.oob", () => Marshal.UnsafeAddrOfPinnedArrayElement(new int[2], 5) != IntPtr.Zero);
        Case("marshal.systemdefaultcharsize", () => Marshal.SystemDefaultCharSize + "," + Marshal.SystemMaxDBCSCharSize);
        Case("marshal.gethrforexception", () => Marshal.GetHRForException(new ArgumentException()) + "," + Marshal.GetHRForException(new System.IO.FileNotFoundException()) + "," + Marshal.GetHRForException(new NotImplementedException()) + "," + Marshal.GetHRForException(new OutOfMemoryException()) + "," + Marshal.GetHRForException(new UnauthorizedAccessException()));
        Case("marshal.gethrforexception.null", () => Marshal.GetHRForException(null));
        Case("marshal.getexceptionforhr", () => Marshal.GetExceptionForHR(unchecked((int)0x80070057)).GetType().Name + "," + Marshal.GetExceptionForHR(unchecked((int)0x80004001)).GetType().Name + "," + Marshal.GetExceptionForHR(unchecked((int)0x8007000E)).GetType().Name + "," + Marshal.GetExceptionForHR(unchecked((int)0x80070005)).GetType().Name + "," + Marshal.GetExceptionForHR(0) + "," + Marshal.GetExceptionForHR(1));
        Case("marshal.getexceptionforhr.msg", () => Marshal.GetExceptionForHR(unchecked((int)0x80070057)).Message + "|" + Marshal.GetExceptionForHR(unchecked((int)0x80070002)).Message + "|" + Marshal.GetExceptionForHR(unchecked((int)0x80041234)).Message);
        Case("marshal.throwexceptionforhr", () => { Marshal.ThrowExceptionForHR(unchecked((int)0x80070057)); return 0; });
        Case("marshal.throwexceptionforhr.ok", () => { Marshal.ThrowExceptionForHR(0); Marshal.ThrowExceptionForHR(1); return 0; });
        Case("marshal.getlastwin32error.msg", () => new System.ComponentModel.Win32Exception(5).Message + "|" + new System.ComponentModel.Win32Exception(2).Message + "|" + new System.ComponentModel.Win32Exception(0).Message + "|" + new System.ComponentModel.Win32Exception(1234567).Message);
        Case("marshal.win32exception.props", () => { var e = new System.ComponentModel.Win32Exception(5); return e.NativeErrorCode + "," + e.ErrorCode + "," + e.HResult; });
        Case("marshal.win32exception.msg", () => { var e = new System.ComponentModel.Win32Exception(5, "custom"); return e.Message; });
        Case("marshal.getcomslot", () => 0);
        Case("marshal.isCom", () => Marshal.IsComObject(new object()) + "," + Marshal.IsComObject(5));
        Case("marshal.iscom.null", () => Marshal.IsComObject(null));
        Case("marshal.getiunknown", () => Marshal.GetIUnknownForObject(new object()) != IntPtr.Zero);
        Case("marshal.getiunknown.null", () => Marshal.GetIUnknownForObject(null));
        Case("marshal.getobjectforiunknown.zero", () => Marshal.GetObjectForIUnknown(IntPtr.Zero));
        Case("marshal.release.zero", () => Marshal.Release(IntPtr.Zero));
        Case("marshal.addref.zero", () => Marshal.AddRef(IntPtr.Zero));
        Case("marshal.queryinterface.zero", () => { IntPtr o; var g = Guid.Empty; return Marshal.QueryInterface(IntPtr.Zero, ref g, out o); });
        Case("marshal.getdelegateforfp.null", () => Marshal.GetDelegateForFunctionPointer(IntPtr.Zero, typeof(Action)));
        Case("marshal.getdelegateforfp.generic", () => Marshal.GetDelegateForFunctionPointer((IntPtr)8, typeof(Action<int>)));
        Case("marshal.getfpfordelegate.null", () => Marshal.GetFunctionPointerForDelegate((Delegate)null));
        Case("marshal.getfpfordelegate.generic", () => Marshal.GetFunctionPointerForDelegate(new Action<int>(i => { })));
        Case("marshal.getfpfordelegate", () => Marshal.GetFunctionPointerForDelegate(new Action(() => { })) != IntPtr.Zero);
        Case("marshal.getfpfordelegate.roundtrip", () => { var d = new Op(Add); var p = Marshal.GetFunctionPointerForDelegate(d); var d2 = (Op)Marshal.GetDelegateForFunctionPointer(p, typeof(Op)); var r = d2(3, 4); GC.KeepAlive(d); return r; });
        Case("marshal.typelibs", () => Marshal.GenerateProgIdForType(typeof(Tagged)) + "," + Marshal.GenerateGuidForType(typeof(Tagged)).Equals(Guid.Empty));
        Case("marshal.prelink", () => { Marshal.Prelink(typeof(P).GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic)); return 0; });
        Case("marshal.prelinkall", () => { Marshal.PrelinkAll(typeof(Packed)); return 0; });
        Case("marshal.prelinkall.null", () => { Marshal.PrelinkAll(null); return 0; });
        Case("marshal.securestring", () => { var s = new SecureString(); s.AppendChar('a'); s.AppendChar('b'); var p = Marshal.SecureStringToGlobalAllocUnicode(s); var r = Marshal.PtrToStringUni(p) + "," + s.Length; Marshal.ZeroFreeGlobalAllocUnicode(p); return r; });
        Case("marshal.securestring.readonly", () => { var s = new SecureString(); s.MakeReadOnly(); s.AppendChar('x'); return 0; });
        Case("marshal.securestring.disposed", () => { var s = new SecureString(); s.Dispose(); return s.Length; });
        Case("marshal.securestring.insert.bad", () => { var s = new SecureString(); s.InsertAt(5, 'a'); return 0; });
        Case("marshal.securestring.remove.bad", () => { var s = new SecureString(); s.RemoveAt(0); return 0; });
        Case("marshal.securestring.setat.bad", () => { var s = new SecureString(); s.SetAt(0, 'a'); return 0; });
        Case("marshal.securestring.copy", () => { var s = new SecureString(); s.AppendChar('q'); s.MakeReadOnly(); var c = s.Copy(); return c.IsReadOnly() + "," + s.IsReadOnly() + "," + c.Length; });
        Case("marshal.securestring.ptr", () => { unsafe { var cs = new char[] { 'a', 'b' }; fixed (char* p = cs) { var s = new SecureString(p, 2); return s.Length; } } });
        Case("marshal.securestring.ptr.big", () => { unsafe { var cs = new char[] { 'a', 'b' }; fixed (char* p = cs) { var s = new SecureString(p, 70000); return s.Length; } } });
        Case("marshal.securestring.append.big", () => { var s = new SecureString(); for (int i = 0; i < 65537; i++) s.AppendChar('a'); return s.Length; });
        Case("marshal.securestring.bstr", () => { var s = new SecureString(); s.AppendChar('z'); var p = Marshal.SecureStringToBSTR(s); var r = Marshal.PtrToStringBSTR(p); Marshal.ZeroFreeBSTR(p); return r; });
        Case("marshal.securestring.ansi", () => { var s = new SecureString(); s.AppendChar('z'); var p = Marshal.SecureStringToGlobalAllocAnsi(s); var r = Marshal.PtrToStringAnsi(p); Marshal.ZeroFreeGlobalAllocAnsi(p); return r; });
        Case("marshal.securestring.cotaskmem", () => { var s = new SecureString(); s.AppendChar('z'); var p = Marshal.SecureStringToCoTaskMemUnicode(s); var r = Marshal.PtrToStringUni(p); Marshal.ZeroFreeCoTaskMemUnicode(p); return r; });
        Case("marshal.securestring.null", () => Marshal.SecureStringToBSTR(null));
        Case("marshal.securestring.clear", () => { var s = new SecureString(); s.AppendChar('a'); s.Clear(); return s.Length; });
        Case("marshal.securestring.insert", () => { var s = new SecureString(); s.AppendChar('a'); s.InsertAt(0, 'b'); s.InsertAt(2, 'c'); s.SetAt(1, 'z'); s.RemoveAt(0); var p = Marshal.SecureStringToGlobalAllocUnicode(s); var r = Marshal.PtrToStringUni(p); Marshal.ZeroFreeGlobalAllocUnicode(p); return r; });
        Case("marshal.securestring.tostring", () => new SecureString().ToString());

        // IntPtr / UIntPtr
        Case("intptr.basic", () => IntPtr.Size + "," + IntPtr.Zero + "," + new IntPtr(5) + "," + new IntPtr(-1) + "," + new IntPtr(-1).ToInt64() + "," + UIntPtr.Size + "," + new UIntPtr(5u) + "," + IntPtr.Zero.ToString("X"));
        Case("intptr.int64.overflow", () => new IntPtr(1L << 40));
        Case("intptr.toint32.overflow", () => { var p = IntPtr.Zero; return p.ToInt32(); });
        Case("intptr.arith", () => IntPtr.Add(new IntPtr(5), 3) + "," + (new IntPtr(5) + 3) + "," + (new IntPtr(5) - 3) + "," + IntPtr.Subtract(new IntPtr(5), 6) + "," + (new IntPtr(5) == new IntPtr(5)) + "," + (new IntPtr(5) != IntPtr.Zero));
        Case("intptr.arith.overflow", () => IntPtr.Add(new IntPtr(int.MaxValue), 1));
        Case("intptr.equals", () => new IntPtr(5).Equals(new IntPtr(5)) + "," + new IntPtr(5).Equals(5) + "," + new IntPtr(5).Equals(null) + "," + new IntPtr(5).GetHashCode() + "," + new IntPtr(-5).GetHashCode());
        Case("intptr.explicit", () => (int)new IntPtr(5) + "," + (long)new IntPtr(5) + "," + (IntPtr)5 + "," + (IntPtr)5L);
        Case("intptr.explicit.over", () => (IntPtr)(1L << 40));
        Case("intptr.tostring.fmt", () => new IntPtr(255).ToString("X4") + "," + new IntPtr(255).ToString("D") + "," + new IntPtr(-255).ToString("D"));
        Case("intptr.tostring.bad", () => new IntPtr(255).ToString("Q"));
        Case("intptr.serialize", () => { var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, new IntPtr(5)); ms.Position = 0; return bf.Deserialize(ms); });
        Case("intptr.size.const", () => IntPtr.Size == 4);
        Case("intptr.uintptr", () => UIntPtr.Zero + "," + new UIntPtr(uint.MaxValue) + "," + new UIntPtr(5).ToUInt32() + "," + (uint)new UIntPtr(5) + "," + (UIntPtr)5u + "," + UIntPtr.Add(new UIntPtr(5), 1));
        Case("intptr.uintptr.over", () => new UIntPtr(1UL << 40));
        Case("intptr.uintptr.arith.over", () => UIntPtr.Subtract(UIntPtr.Zero, 1));
        Case("intptr.uintptr.hash", () => new UIntPtr(5).GetHashCode() + "," + new UIntPtr(5).Equals(new UIntPtr(5)) + "," + new UIntPtr(5).Equals(5u));
        Case("intptr.compareto", () => ((IComparable)new IntPtr(1)).GetType());
        Case("intptr.unsafe", () => { unsafe { int x = 5; var p = (IntPtr)(&x); return *(int*)p; } });
        Case("intptr.topointer", () => { unsafe { var p = new IntPtr(16); return (long)p.ToPointer() + "," + (long)new UIntPtr(16).ToPointer(); } });

        // Misc BCL entry points
        Case("environment.newline", () => Codes(Environment.NewLine));
        Case("environment.stacktrace", () => Environment.StackTrace.Contains("alang") || Environment.StackTrace.Length > 0);
        Case("environment.stacktrace.first", () => Environment.StackTrace.Split('\n')[0].Trim());
        Case("environment.stacktrace.second", () => Environment.StackTrace.Split('\n')[1].Trim().Substring(0, 20));
        Case("environment.tickcount", () => Environment.TickCount != 0);
        Case("environment.exitcode", () => { Environment.ExitCode = 7; var r = Environment.ExitCode; Environment.ExitCode = 0; return r; });
        Case("environment.fail.fast.args", () => 0);
        Case("environment.getcommandlineargs", () => Environment.GetCommandLineArgs().Length + "," + Environment.CommandLine.Length.CompareTo(0));
        Case("environment.getenv.null", () => Environment.GetEnvironmentVariable(null));
        Case("environment.getenv.empty", () => Environment.GetEnvironmentVariable(""));
        Case("environment.getenv.eq", () => Environment.GetEnvironmentVariable("a=b"));
        Case("environment.setenv.empty", () => { Environment.SetEnvironmentVariable("", "x"); return 0; });
        Case("environment.setenv.eq", () => { Environment.SetEnvironmentVariable("a=b", "x"); return 0; });
        Case("environment.setenv.zero", () => { Environment.SetEnvironmentVariable("\0a", "x"); return 0; });
        Case("environment.setenv.delete", () => { Environment.SetEnvironmentVariable("ALANG_X", "1"); var a = Environment.GetEnvironmentVariable("ALANG_X"); Environment.SetEnvironmentVariable("ALANG_X", null); var b = Environment.GetEnvironmentVariable("ALANG_X"); Environment.SetEnvironmentVariable("ALANG_X", "2"); Environment.SetEnvironmentVariable("ALANG_X", ""); return a + "," + (b == null) + "," + (Environment.GetEnvironmentVariable("ALANG_X") == null); });
        Case("environment.setenv.nullname", () => { Environment.SetEnvironmentVariable(null, "x"); return 0; });
        Case("environment.setenv.long", () => { Environment.SetEnvironmentVariable("ALANG_L", new string('x', 40000)); return Environment.GetEnvironmentVariable("ALANG_L").Length; });
        Case("environment.setenv.longname", () => { Environment.SetEnvironmentVariable(new string('x', 40000), "v"); return 0; });
        Case("environment.setenv.target", () => { Environment.SetEnvironmentVariable("ALANG_T", "1", EnvironmentVariableTarget.Process); return Environment.GetEnvironmentVariable("ALANG_T", EnvironmentVariableTarget.Process) + "," + Environment.GetEnvironmentVariable("ALANG_T", EnvironmentVariableTarget.User); });
        Case("environment.setenv.badtarget", () => { Environment.SetEnvironmentVariable("ALANG_T", "1", (EnvironmentVariableTarget)9); return 0; });
        Case("environment.expand", () => Environment.ExpandEnvironmentVariables("%ALANG_NOT_SET%|%%|%|a%b|%USERNAME%".Replace("%USERNAME%", "x")));
        Case("environment.expand.null", () => Environment.ExpandEnvironmentVariables(null));
        Case("environment.expand.empty", () => Environment.ExpandEnvironmentVariables(""));
        Case("environment.expand.set", () => { Environment.SetEnvironmentVariable("ALANG_E", "val"); return Environment.ExpandEnvironmentVariables("[%ALANG_E%][%alang_e%][%ALANG_E][%%ALANG_E%%]"); });
        Case("environment.getenvs.copy", () => { var d = Environment.GetEnvironmentVariables(); d["alang_copy"] = "1"; return Environment.GetEnvironmentVariable("alang_copy") == null; });
        Case("environment.getenvs.type", () => Environment.GetEnvironmentVariables().GetType().FullName + "," + Environment.GetEnvironmentVariables().Contains("path") + "," + Environment.GetEnvironmentVariables().Contains("PATH"));
        Case("environment.machinename", () => Environment.MachineName.Length > 0);
        Case("environment.processorcount", () => Environment.ProcessorCount > 0);
        Case("environment.is64", () => Environment.Is64BitProcess + "," + Environment.Is64BitOperatingSystem);
        Case("environment.version", () => Environment.Version.ToString().Substring(0, 2) + "," + Environment.Version.Major);
        Case("environment.osversion", () => Environment.OSVersion.Platform + "," + Environment.OSVersion.Version.Major + "," + Environment.OSVersion.ServicePack.Length);
        Case("environment.userinteractive", () => Environment.UserInteractive + "," + (Environment.UserName.Length > 0) + "," + (Environment.UserDomainName.Length > 0));
        Case("environment.systemdirectory", () => Environment.SystemDirectory.ToLowerInvariant());
        Case("environment.systempagesize", () => Environment.SystemPageSize);
        Case("environment.workingset", () => Environment.WorkingSet > 0);
        Case("environment.hasshutdownstarted", () => Environment.HasShutdownStarted);
        Case("environment.getlogicaldrives", () => Environment.GetLogicalDrives().Any(d => d.ToUpperInvariant() == "C:\\"));
        Case("environment.currentmanagedthreadid", () => Environment.CurrentManagedThreadId == Thread.CurrentThread.ManagedThreadId);
        Case("environment.specialfolder.count", () => Enum.GetNames(typeof(Environment.SpecialFolder)).Length);
        Case("environment.specialfolder.bad", () => Environment.GetFolderPath((Environment.SpecialFolder)99999));
        Case("environment.specialfolder.some", () => string.Join("|", new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.System, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.Fonts, Environment.SpecialFolder.SystemX86, Environment.SpecialFolder.Cookies, Environment.SpecialFolder.History, Environment.SpecialFolder.Programs, Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.Startup, Environment.SpecialFolder.SendTo, Environment.SpecialFolder.Templates, Environment.SpecialFolder.CommonProgramFiles }.Select(f => Environment.GetFolderPath(f).ToLowerInvariant().Replace(Environment.UserName.ToLowerInvariant(), "<u>")).ToArray()));
        Case("environment.specialfolder.options", () => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify).Length > 0);
        Case("environment.specialfolder.options.bad", () => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, (Environment.SpecialFolderOption)7));
        Case("environment.specialfolder.virtual", () => Environment.GetFolderPath(Environment.SpecialFolder.Desktop).Length > 0 && Environment.GetFolderPath(Environment.SpecialFolder.MyComputer).Length == 0);
        Case("environment.specialfolder.more", () => string.Join("|", new[] { Environment.SpecialFolder.Favorites, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.NetworkShortcuts, Environment.SpecialFolder.PrinterShortcuts, Environment.SpecialFolder.Recent, Environment.SpecialFolder.AdminTools, Environment.SpecialFolder.CommonAdminTools, Environment.SpecialFolder.CDBurning, Environment.SpecialFolder.CommonDocuments, Environment.SpecialFolder.CommonMusic, Environment.SpecialFolder.CommonOemLinks, Environment.SpecialFolder.CommonPictures, Environment.SpecialFolder.CommonProgramFilesX86, Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.CommonStartMenu, Environment.SpecialFolder.CommonStartup, Environment.SpecialFolder.CommonTemplates, Environment.SpecialFolder.CommonVideos, Environment.SpecialFolder.LocalizedResources, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.Resources, Environment.SpecialFolder.InternetCache, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.Personal }.Select(f => f + "=" + Environment.GetFolderPath(f).ToLowerInvariant().Replace(Environment.UserName.ToLowerInvariant(), "<u>")).ToArray()));

        // Random / Guid / Version / misc value types
        Case("random.seeded", () => { var r = new Random(42); return J(Enumerable.Range(0, 5).Select(i => (object)r.Next()).Concat(new object[] { r.Next(100), r.Next(5, 10), r.NextDouble() })); });
        Case("random.seeded.neg", () => { var r = new Random(-5); return r.Next() + "," + r.Next(10); });
        Case("random.seeded.minvalue", () => { var r = new Random(int.MinValue); return r.Next() + "," + r.Next(10); });
        Case("random.seeded.bytes", () => { var r = new Random(7); var b = new byte[8]; r.NextBytes(b); return Hex(b); });
        Case("random.range.bad", () => new Random(1).Next(5, 1));
        Case("random.max.neg", () => new Random(1).Next(-1));
        Case("random.range.equal", () => new Random(1).Next(5, 5));
        Case("random.range.large", () => { var r = new Random(3); return r.Next(int.MinValue, int.MaxValue) + "," + r.Next(0, int.MaxValue) + "," + r.Next(-5, 5); });
        Case("random.bytes.null", () => { new Random(1).NextBytes(null); return 0; });
        Case("random.sample", () => new RandomSub(5).S());
        Case("random.zero", () => new Random(0).Next());
        Case("random.double", () => { var r = new Random(11); return r.NextDouble() + "," + r.NextDouble(); });
        Case("random.next.distribution", () => { var r = new Random(99); long s = 0; for (int i = 0; i < 1000; i++) s += r.Next(1000); return s; });
        Case("guid.parse", () => Guid.Parse("{00112233-4455-6677-8899-aabbccddeeff}") + "," + Guid.Parse("00112233445566778899aabbccddeeff") + "," + Guid.Parse("(00112233-4455-6677-8899-aabbccddeeff)") + "," + Guid.Parse("{0x00112233,0x4455,0x6677,{0x88,0x99,0xaa,0xbb,0xcc,0xdd,0xee,0xff}}"));
        Case("guid.parse.bad", () => Guid.Parse("00112233-4455-6677-8899-aabbccddeef"));
        Case("guid.parse.bad2", () => Guid.Parse("{00112233-4455-6677-8899-aabbccddeeff"));
        Case("guid.parse.bad3", () => Guid.Parse("00112233-4455-6677-8899-aabbccddeeffx"));
        Case("guid.parse.bad4", () => Guid.Parse("g0112233-4455-6677-8899-aabbccddeeff"));
        Case("guid.parse.bad5", () => Guid.Parse(" 00112233-4455-6677-8899-aabbccddeeff "));
        Case("guid.parse.null", () => Guid.Parse(null));
        Case("guid.parseexact", () => Guid.ParseExact("00112233445566778899aabbccddeeff", "N") + "," + Guid.ParseExact("{00112233-4455-6677-8899-aabbccddeeff}", "B") + "," + Guid.ParseExact("(00112233-4455-6677-8899-aabbccddeeff)", "P"));
        Case("guid.parseexact.mismatch", () => Guid.ParseExact("00112233445566778899aabbccddeeff", "D"));
        Case("guid.parseexact.badfmt", () => Guid.ParseExact("00112233445566778899aabbccddeeff", "Q"));
        Case("guid.parseexact.badfmt.empty", () => Guid.ParseExact("00112233445566778899aabbccddeeff", ""));
        Case("guid.parseexact.null", () => Guid.ParseExact("00112233445566778899aabbccddeeff", null));
        Case("guid.tostring", () => { var g = new Guid("00112233-4455-6677-8899-aabbccddeeff"); return g.ToString("N") + "|" + g.ToString("D") + "|" + g.ToString("B") + "|" + g.ToString("P") + "|" + g.ToString("X") + "|" + g.ToString("") + "|" + g.ToString(null) + "|" + g.ToString("n") + "|" + g.ToString("x"); });
        Case("guid.tostring.bad", () => new Guid().ToString("Z"));
        Case("guid.tostring.long", () => new Guid().ToString("DD"));
        Case("guid.bytes", () => Hex(new Guid("00112233-4455-6677-8899-aabbccddeeff").ToByteArray()) + "," + new Guid(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }));
        Case("guid.bytes.bad", () => new Guid(new byte[5]));
        Case("guid.bytes.null", () => new Guid((byte[])null));
        Case("guid.ctor.parts", () => new Guid(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11) + "," + new Guid(unchecked((int)0xFFFFFFFF), unchecked((short)0xFFFF), unchecked((short)0xFFFF), new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        Case("guid.ctor.parts.badarray", () => new Guid(1, 2, 3, new byte[7]));
        Case("guid.compare", () => new Guid("00000000-0000-0000-0000-000000000001").CompareTo(new Guid("00000000-0000-0000-0000-000000000002")) + "," + new Guid("00000001-0000-0000-0000-000000000000").CompareTo(new Guid("00000000-0001-0000-0000-000000000000")) + "," + new Guid("80000000-0000-0000-0000-000000000000").CompareTo(new Guid("00000001-0000-0000-0000-000000000000")) + "," + new Guid("00000000-0000-0000-0000-000000000080").CompareTo(new Guid("00000000-0000-0000-0000-000000000001")));
        Case("guid.compare.obj", () => new Guid().CompareTo((object)"x"));
        Case("guid.compare.null", () => new Guid().CompareTo(null));
        Case("guid.equals.obj", () => new Guid().Equals("x") + "," + new Guid().Equals(null) + "," + new Guid().Equals((object)Guid.Empty));
        Case("guid.hash", () => new Guid("00112233-4455-6677-8899-aabbccddeeff").GetHashCode());
        Case("guid.newguid.version", () => Guid.NewGuid().ToString()[14] + "," + "89ab".Contains(Guid.NewGuid().ToString()[19]));
        Case("guid.tryparse", () => { Guid g; return Guid.TryParse("zz", out g) + "," + g + "," + Guid.TryParse("{00112233-4455-6677-8899-aabbccddeeff}", out g) + "," + g + "," + Guid.TryParse(null, out g) + "," + Guid.TryParse("", out g); });
        Case("guid.tryparseexact", () => { Guid g; return Guid.TryParseExact("00112233445566778899aabbccddeeff", "N", out g) + "," + Guid.TryParseExact("x", "N", out g) + "," + Guid.TryParseExact("00112233445566778899aabbccddeeff", "D", out g); });
        Case("guid.tryparseexact.badfmt", () => { Guid g; return Guid.TryParseExact("00112233445566778899aabbccddeeff", "Q", out g); });
        Case("guid.empty", () => Guid.Empty + "," + Guid.Empty.GetHashCode() + "," + (Guid.Empty == new Guid()) + "," + (Guid.Empty != Guid.NewGuid()));
        Case("guid.format.x.nested", () => new Guid("00112233-4455-6677-8899-aabbccddeeff").ToString("X"));
        Case("guid.format.provider", () => new Guid("00112233-4455-6677-8899-aabbccddeeff").ToString("B", CultureInfo.InvariantCulture));
        Case("guid.iformattable", () => string.Format("{0:N}|{0:B}|{0}", new Guid("00112233-4455-6677-8899-aabbccddeeff")));
        Case("guid.serialize", () => { var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, new Guid("00112233-4455-6677-8899-aabbccddeeff")); ms.Position = 0; return bf.Deserialize(ms) + "," + ms.Length; });
        Case("guid.convert", () => Convert.ChangeType(Guid.Empty, typeof(string)));
        Case("guid.typeconverter", () => TypeDescriptor.GetConverter(typeof(Guid)).ConvertFromString("00112233-4455-6677-8899-aabbccddeeff") + "," + TypeDescriptor.GetConverter(typeof(Guid)).ConvertToString(Guid.Empty));
        Case("guid.typeconverter.bad", () => TypeDescriptor.GetConverter(typeof(Guid)).ConvertFromString("nope"));
        Case("guid.typeconverter.canconvert", () => { var c = TypeDescriptor.GetConverter(typeof(Guid)); return c.CanConvertFrom(typeof(string)) + "," + c.CanConvertFrom(typeof(byte[])) + "," + c.CanConvertTo(typeof(string)) + "," + c.CanConvertTo(typeof(byte[])) + "," + c.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)); });
        Case("guid.typeconverter.instancedescriptor", () => { var c = TypeDescriptor.GetConverter(typeof(Guid)); var d = (System.ComponentModel.Design.Serialization.InstanceDescriptor)c.ConvertTo(new Guid("00112233-4455-6677-8899-aabbccddeeff"), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)); return d.MemberInfo + "," + d.Arguments.Count; });
        Case("version.parse", () => Version.Parse("1.2") + "," + Version.Parse("1.2.3") + "," + Version.Parse("1.2.3.4") + "," + Version.Parse(" 1.2 ") + "," + Version.Parse("1.2").Build + "," + Version.Parse("1.2").Revision + "," + Version.Parse("1.2.3").Revision);
        Case("version.parse.bad", () => Version.Parse("1"));
        Case("version.parse.bad2", () => Version.Parse("1.2.3.4.5"));
        Case("version.parse.bad3", () => Version.Parse("1.-2"));
        Case("version.parse.bad4", () => Version.Parse("1.a"));
        Case("version.parse.bad5", () => Version.Parse(""));
        Case("version.parse.bad6", () => Version.Parse("1.2147483648"));
        Case("version.parse.plus", () => Version.Parse("1.+2"));
        Case("version.parse.null", () => Version.Parse(null));
        Case("version.parse.dots", () => Version.Parse("1..2"));
        Case("version.parse.trailing", () => Version.Parse("1.2."));
        Case("version.parse.ws.inner", () => Version.Parse("1. 2"));
        Case("version.parse.hex", () => Version.Parse("1.0x2"));
        Case("version.parse.leadingzero", () => Version.Parse("01.002"));
        Case("version.ctor", () => new Version(1, 2) + "," + new Version(1, 2, 3) + "," + new Version(1, 2, 3, 4) + "," + new Version() + "," + new Version("1.2").Major);
        Case("version.ctor.neg", () => new Version(-1, 0));
        Case("version.ctor.neg2", () => new Version(1, 0, -1));
        Case("version.ctor.neg3", () => new Version(1, 0, 0, -1));
        Case("version.ctor.neg4", () => new Version(1, -1));
        Case("version.tostring.fieldcount", () => new Version(1, 2, 3, 4).ToString(0) + "," + new Version(1, 2, 3, 4).ToString(1) + "," + new Version(1, 2, 3, 4).ToString(4));
        Case("version.tostring.fieldcount.bad", () => new Version(1, 2).ToString(3));
        Case("version.tostring.fieldcount.bad2", () => new Version(1, 2, 3, 4).ToString(5));
        Case("version.tostring.fieldcount.bad3", () => new Version(1, 2).ToString(-1));
        Case("version.compare", () => new Version(1, 2).CompareTo(new Version(1, 2, 0)) + "," + new Version(1, 2, 0).CompareTo(new Version(1, 2, 0, 0)) + "," + new Version(1, 2).Equals(new Version(1, 2, 0)) + "," + (new Version(1, 2) < new Version(1, 2, 0)) + "," + (new Version(1, 2) == new Version(1, 2)) + "," + (null == (Version)null) + "," + (new Version(1, 2) > null));
        Case("version.compare.obj", () => new Version(1, 2).CompareTo((object)"x"));
        Case("version.compare.null", () => new Version(1, 2).CompareTo(null));
        Case("version.lt.null", () => (null as Version) < new Version(1, 2));
        Case("version.ge.null", () => (null as Version) >= (null as Version));
        Case("version.hash", () => new Version(1, 2, 3, 4).GetHashCode() + "," + new Version(1, 2).GetHashCode());
        Case("version.majorminor", () => { var v = new Version(1, 2, 3, 4); return v.MajorRevision + "," + v.MinorRevision + "," + new Version(65537, 1, 1, 65537).MajorRevision + "," + new Version(1, 1, 1, -0).MinorRevision + "," + new Version(1, 1, 1, 70000).MajorRevision + "," + new Version(1, 1, 1, 70000).MinorRevision; });
        Case("version.clone", () => { var v = new Version(1, 2); var c = (Version)v.Clone(); return ReferenceEquals(v, c) + "," + (v == c); });
        Case("version.tryparse", () => { Version v; return Version.TryParse("1.2", out v) + "," + v + "," + Version.TryParse("x", out v) + "," + (v == null) + "," + Version.TryParse(null, out v); });
        Case("version.convert", () => TypeDescriptor.GetConverter(typeof(Version)).ConvertFromString("1.2.3") + "," + TypeDescriptor.GetConverter(typeof(Version)).GetType().Name);
        Case("version.serialize", () => { var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, new Version(1, 2, 3)); ms.Position = 0; return bf.Deserialize(ms) + "," + ms.Length; });
        Case("version.icomparable", () => ((IComparable)new Version(1, 2)).CompareTo(new Version(1, 3)));
        Case("version.iformattable", () => string.Format("{0}|{0:X}", new Version(1, 2)));
        Case("assemblyname.version", () => new AssemblyName("a, Version=1.2.3.4").Version + "," + new AssemblyName("a, Version=1.2").Version);
        Case("assemblyname.version.bad", () => new AssemblyName("a, Version=x"));
        Case("assemblyname.version.5", () => new AssemblyName("a, Version=1.2.3.4.5"));
        Case("assemblyname.version.single", () => new AssemblyName("a, Version=1"));
        Case("assemblyname.version.max", () => new AssemblyName("a, Version=65535.65535.65535.65535").Version);
        Case("assemblyname.version.over", () => new AssemblyName("a, Version=65536.0.0.0").Version);
        Case("assemblyname.version.neg", () => new AssemblyName("a, Version=-1.0.0.0").Version);
        Case("assemblyname.version.wild", () => new AssemblyName("a, Version=1.*").Version);

        // TimeSpan/DateTime edge: kept short, deep coverage is in gen
        Case("timespan.ticks", () => TimeSpan.FromTicks(1) + "," + TimeSpan.MaxValue + "," + TimeSpan.MinValue + "," + TimeSpan.Zero);
        Case("timespan.negate.min", () => TimeSpan.MinValue.Negate());
        Case("timespan.duration.min", () => TimeSpan.MinValue.Duration());
        Case("timespan.fromdays.nan", () => TimeSpan.FromDays(double.NaN));
        Case("timespan.fromdays.inf", () => TimeSpan.FromDays(double.PositiveInfinity));
        Case("timespan.fromms.round", () => TimeSpan.FromMilliseconds(1.5).Ticks + "," + TimeSpan.FromMilliseconds(-1.5).Ticks + "," + TimeSpan.FromMilliseconds(0.4).Ticks + "," + TimeSpan.FromSeconds(0.00004).Ticks + "," + TimeSpan.FromMinutes(0.0000001).Ticks + "," + TimeSpan.FromDays(1e-10).Ticks);
        Case("timespan.add.overflow", () => TimeSpan.MaxValue + TimeSpan.FromTicks(1));
        Case("timespan.sub.overflow", () => TimeSpan.MinValue - TimeSpan.FromTicks(1));
        Case("timespan.ctor.overflow", () => new TimeSpan(int.MaxValue, 0, 0, 0));
        Case("timespan.ctor.ms", () => new TimeSpan(0, 0, 0, 0, 1500) + "," + new TimeSpan(1, 25, 61, 61, 1001));
        Case("timespan.tostring.c", () => new TimeSpan(1, 2, 3, 4, 5).ToString("c") + "," + new TimeSpan(1, 2, 3, 4, 5).ToString("g") + "," + new TimeSpan(1, 2, 3, 4, 5).ToString("G") + "," + new TimeSpan(0, 2, 3, 4, 5).ToString("g") + "," + new TimeSpan(-1, -2, -3).ToString("g") + "," + new TimeSpan(-1, -2, -3).ToString("c"));
        Case("timespan.tostring.custom", () => new TimeSpan(1, 2, 3, 4, 5).ToString("d\\.hh\\:mm\\:ss\\.fff") + "," + new TimeSpan(1, 2, 3, 4, 5).ToString("%d") + "," + new TimeSpan(-1, 2, 3, 4, 5).ToString("hh\\:mm") + "," + new TimeSpan(1, 2, 3, 4, 5).ToString("ddd"));
        Case("timespan.tostring.custom.bad", () => new TimeSpan(1, 2, 3, 4, 5).ToString("dddddddddd"));
        Case("timespan.tostring.custom.bad2", () => new TimeSpan(1, 2, 3, 4, 5).ToString("HH"));
        Case("timespan.tostring.custom.bad3", () => new TimeSpan(1, 2, 3, 4, 5).ToString("hh:mm"));
        Case("timespan.tostring.custom.bad4", () => new TimeSpan(1, 2, 3, 4, 5).ToString("ffffffff"));
        Case("timespan.parse.variants", () => TimeSpan.Parse("1") + "," + TimeSpan.Parse("1.2:3") + "," + TimeSpan.Parse("-1:2:3") + "," + TimeSpan.Parse("1:2:3.5") + "," + TimeSpan.Parse("  1:2  ") + "," + TimeSpan.Parse("10675199.02:48:05.4775807") + "," + TimeSpan.Parse("00:00:00.1234567"));
        Case("timespan.parse.bad", () => TimeSpan.Parse("1:2:3:4:5"));
        Case("timespan.parse.bad2", () => TimeSpan.Parse("25:00:00"));
        Case("timespan.parse.bad3", () => TimeSpan.Parse("1:60:00"));
        Case("timespan.parse.bad4", () => TimeSpan.Parse("0:0:0.12345678"));
        Case("timespan.parse.bad5", () => TimeSpan.Parse("10675199.02:48:05.4775808"));
        Case("timespan.parse.bad6", () => TimeSpan.Parse(":"));
        Case("timespan.parse.bad7", () => TimeSpan.Parse("1.2.3"));
        Case("timespan.parse.bad8", () => TimeSpan.Parse("1:"));
        Case("timespan.parse.bad9", () => TimeSpan.Parse("-"));
        Case("timespan.parse.bad10", () => TimeSpan.Parse("1:-2"));
        Case("timespan.parse.bad11", () => TimeSpan.Parse("--1"));
        Case("timespan.parse.bad12", () => TimeSpan.Parse("1,5"));
        Case("timespan.parse.culture", () => TimeSpan.Parse("1:2:3,5", new CultureInfo("de-DE")) + "," + TimeSpan.Parse("1:2:3.5", CultureInfo.InvariantCulture));
        Case("timespan.parseexact", () => TimeSpan.ParseExact("1:02", "h\\:mm", null) + "," + TimeSpan.ParseExact("01:02:03.5", "c", null) + "," + TimeSpan.ParseExact("1.02:03:04", "g", null) + "," + TimeSpan.ParseExact("1:2:3", "g", null) + "," + TimeSpan.ParseExact("-1:2:3", "g", null));
        Case("timespan.parseexact.bad", () => TimeSpan.ParseExact("1:02", "hh\\:mm", null));
        Case("timespan.parseexact.styles", () => TimeSpan.ParseExact("1:02", "h\\:mm", null, TimeSpanStyles.AssumeNegative) + "," + TimeSpan.ParseExact("-1:02", "h\\:mm", null, TimeSpanStyles.AssumeNegative));
        Case("timespan.parseexact.styles.bad", () => TimeSpan.ParseExact("1:02", "h\\:mm", null, (TimeSpanStyles)5));
        Case("timespan.parseexact.multi", () => TimeSpan.ParseExact("1:02", new[] { "hh\\:mm", "h\\:mm" }, null));
        Case("timespan.parseexact.multi.empty", () => TimeSpan.ParseExact("1:02", new string[0], null));
        Case("timespan.parseexact.fmt.null", () => TimeSpan.ParseExact("1:02", (string)null, null));
        Case("timespan.parseexact.input.null", () => TimeSpan.ParseExact(null, "c", null));
        Case("timespan.tryparse", () => { TimeSpan t; return TimeSpan.TryParse("x", out t) + "," + t + "," + TimeSpan.TryParse("1:2", out t) + "," + t + "," + TimeSpan.TryParse(null, out t); });
        Case("timespan.tryparseexact", () => { TimeSpan t; return TimeSpan.TryParseExact("1:02", "h\\:mm", null, out t) + "," + t + "," + TimeSpan.TryParseExact("1:02", "Q", null, out t); });
        Case("timespan.compare", () => TimeSpan.Compare(TimeSpan.Zero, TimeSpan.FromTicks(1)) + "," + TimeSpan.Zero.CompareTo((object)null) + "," + TimeSpan.Zero.Equals((object)"x") + "," + TimeSpan.Zero.GetHashCode() + "," + TimeSpan.FromTicks(1L << 32).GetHashCode());
        Case("timespan.compare.obj", () => TimeSpan.Zero.CompareTo((object)"x"));
        Case("timespan.props", () => { var t = new TimeSpan(1, 2, 3, 4, 5); return t.Days + "," + t.Hours + "," + t.Minutes + "," + t.Seconds + "," + t.Milliseconds + "," + t.TotalDays + "," + t.TotalHours + "," + t.TotalMinutes + "," + t.TotalSeconds + "," + t.TotalMilliseconds; });
        Case("timespan.totalms.max", () => TimeSpan.MaxValue.TotalMilliseconds + "," + TimeSpan.MinValue.TotalMilliseconds + "," + TimeSpan.MaxValue.TotalDays);
        Case("timespan.serialize", () => { var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, new TimeSpan(5)); ms.Position = 0; return bf.Deserialize(ms) + "," + ms.Length; });
        Case("timespan.converter", () => TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFromString("1:2:3") + "," + TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertToString(new TimeSpan(1, 2, 3)));
        Case("timespan.converter.bad", () => TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFromString("x"));
        Case("timespan.timeout", () => Timeout.Infinite + "," + Timeout.InfiniteTimeSpan);
        Case("timespan.timeout.neg", () => { var t = new System.Threading.Timer(s => { }, null, TimeSpan.FromMilliseconds(-2), TimeSpan.Zero); return 0; });
        Case("timespan.timeout.big", () => { var t = new System.Threading.Timer(s => { }, null, TimeSpan.FromMilliseconds(4294967295.0), TimeSpan.Zero); return 0; });
        Case("timespan.timeout.big2", () => { var t = new System.Threading.Timer(s => { }, null, TimeSpan.FromMilliseconds(4294967296.0), TimeSpan.Zero); return 0; });

        // Activator / reflection invocation
        Case("activator.noctor", () => Activator.CreateInstance(typeof(NoCtor)));
        Case("activator.privatector", () => Activator.CreateInstance(typeof(PrivCtor)));
        Case("activator.privatector.nonpublic", () => Activator.CreateInstance(typeof(PrivCtor), true) != null);
        Case("activator.abstract", () => Activator.CreateInstance(typeof(Abs)));
        Case("activator.interface", () => Activator.CreateInstance(typeof(IDisposable)));
        Case("activator.openggeneric", () => Activator.CreateInstance(typeof(List<>)));
        Case("activator.string", () => Activator.CreateInstance(typeof(string)));
        Case("activator.string.args", () => Activator.CreateInstance(typeof(string), new object[] { new[] { 'a', 'b' } }));
        Case("activator.array", () => Activator.CreateInstance(typeof(int[])));
        Case("activator.array.args", () => Activator.CreateInstance(typeof(int[]), 3).GetType() + "," + ((int[])Activator.CreateInstance(typeof(int[]), 3)).Length);
        Case("activator.void", () => Activator.CreateInstance(typeof(void)));
        Case("activator.byref", () => Activator.CreateInstance(typeof(int).MakeByRefType()));
        Case("activator.pointer", () => Activator.CreateInstance(typeof(int*)));
        Case("activator.typedref", () => Activator.CreateInstance(typeof(TypedReference)));
        Case("activator.null", () => Activator.CreateInstance((Type)null));
        Case("activator.ctor.throws", () => Activator.CreateInstance(typeof(Thrower)));
        Case("activator.ctor.args.wrong", () => Activator.CreateInstance(typeof(Args), "x"));
        Case("activator.ctor.args.ambiguous", () => Activator.CreateInstance(typeof(Args), new object[] { null }));
        Case("activator.ctor.args.conv", () => Activator.CreateInstance(typeof(Args), (short)5));
        Case("activator.ctor.args.none", () => Activator.CreateInstance(typeof(Args), new object[0]));
        Case("activator.generic", () => Activator.CreateInstance<List<int>>().Count + "," + Activator.CreateInstance<int>());
        Case("activator.generic.noctor", () => Activator.CreateInstance<NoCtor>());
        Case("activator.generic.throws", () => Activator.CreateInstance<Thrower>());
        Case("activator.assemblyname", () => Activator.CreateInstance("mscorlib", "System.Text.StringBuilder").Unwrap().GetType());
        Case("activator.assemblyname.bad", () => Activator.CreateInstance("mscorlib", "System.Nope"));
        Case("activator.assemblyname.badasm", () => Activator.CreateInstance("NoAsm", "System.Nope"));
        Case("activator.assemblyname.null", () => Activator.CreateInstance("mscorlib", null));
        Case("activator.createcominstancefrom", () => Activator.CreateComInstanceFrom("nope.dll", "x"));
        Case("activator.getobject", () => Activator.GetObject(typeof(MarshalByRefObject), "tcp://localhost:1/x"));
        Case("activator.getobject.bad", () => Activator.GetObject(typeof(MarshalByRefObject), "x"));
        Case("activator.getobject.null", () => Activator.GetObject(null, "tcp://localhost:1/x"));
        Case("activator.createinstance.nonpublic.generic", () => Activator.CreateInstance(typeof(PrivCtor), BindingFlags.NonPublic | BindingFlags.Instance, null, null, null) != null);
        Case("activator.createinstance.bindingattr.bad", () => Activator.CreateInstance(typeof(PrivCtor), BindingFlags.Public | BindingFlags.Instance, null, null, null));
        Case("activator.createinstance.static.ctor", () => Activator.CreateInstance(typeof(StaticOnly)));
        Case("activator.createinstance.struct.noargs", () => Activator.CreateInstance(typeof(KV)));
        Case("activator.createinstance.struct.args", () => Activator.CreateInstance(typeof(KV), 1));
        Case("activator.createinstance.nullable.args", () => Activator.CreateInstance(typeof(DateTime?), new DateTime(2000, 1, 1)));
        Case("activator.createinstance.enum.args", () => Activator.CreateInstance(typeof(F), 1));
        Case("activator.createinstance.delegate", () => Activator.CreateInstance(typeof(Action), new P(), typeof(P).GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle.GetFunctionPointer()));
        Case("activator.createinstance.mbr", () => Activator.CreateInstance(typeof(MBR)).GetType());
        Case("activator.createinstance.contextbound", () => Activator.CreateInstance(typeof(CBO)).GetType());
        Case("activator.createinstance.activationattr", () => Activator.CreateInstance(typeof(NoCtor), null, new object[] { new System.Runtime.Remoting.Activation.UrlAttribute("tcp://x") }));
        Case("activator.createinstance.domain", () => AppDomain.CurrentDomain.CreateInstanceAndUnwrap("mscorlib", "System.Text.StringBuilder").GetType());
        Case("activator.createinstance.domain.bad", () => AppDomain.CurrentDomain.CreateInstanceAndUnwrap("mscorlib", "System.Nope"));
        Case("activator.createinstance.domain.nonserializable", () => AppDomain.CurrentDomain.CreateInstanceAndUnwrap("mscorlib", "System.Text.StringBuilder"));
        Case("activator.createinstancefrom.bad", () => Activator.CreateInstanceFrom("nope.dll", "x"));
        Case("activator.createinstancefrom.null", () => Activator.CreateInstanceFrom(null, "x"));
        Case("activator.createinstancefrom.empty", () => Activator.CreateInstanceFrom("", "x"));
        Case("activator.createinstancefrom.nullname", () => Activator.CreateInstanceFrom("mscorlib.dll", null));

        // Reflection invoke
        Case("invoke.static.null.target", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 1, 2 }));
        Case("invoke.static.target.ignored", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke("x", new object[] { 1, 2 }));
        Case("invoke.instance.null.target", () => typeof(P).GetMethod("AddInst", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(null, new object[] { 1, 2 }));
        Case("invoke.instance.wrong.target", () => typeof(P).GetMethod("AddInst", BindingFlags.Instance | BindingFlags.NonPublic).Invoke("x", new object[] { 1, 2 }));
        Case("invoke.args.null", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null));
        Case("invoke.args.count", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 1 }));
        Case("invoke.args.type", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { "a", 2 }));
        Case("invoke.args.widen", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { (short)1, (byte)2 }));
        Case("invoke.args.narrow", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 1L, 2 }));
        Case("invoke.args.null.valuetype", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { null, 2 }));
        Case("invoke.args.enum.underlying", () => typeof(P).GetMethod("TakesE", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { (short)5 }));
        Case("invoke.args.enum.int", () => typeof(P).GetMethod("TakesE", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 5 }));
        Case("invoke.args.enum.other", () => typeof(P).GetMethod("TakesE", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { F.A }));
        Case("invoke.args.enum.param", () => typeof(P).GetMethod("TakesInt", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { E.Z }));
        Case("invoke.args.missing", () => typeof(P).GetMethod("Opt", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { Type.Missing }));
        Case("invoke.args.missing.nodefault", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { Type.Missing, 1 }));
        Case("invoke.args.byref", () => { var a = new object[] { 5 }; typeof(P).GetMethod("Inc", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, a); return a[0]; });
        Case("invoke.args.byref.null", () => { var a = new object[] { null }; typeof(P).GetMethod("SetStr", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, a); return a[0]; });
        Case("invoke.args.out", () => { var a = new object[] { null }; var r = typeof(int).GetMethod("TryParse", new[] { typeof(string), typeof(int).MakeByRefType() }).Invoke(null, new object[] { "5", 0 }); return r; });
        Case("invoke.args.out.array", () => { var a = new object[] { "5", 0 }; var r = typeof(int).GetMethod("TryParse", new[] { typeof(string), typeof(int).MakeByRefType() }).Invoke(null, a); return r + "," + a[1]; });
        Case("invoke.args.params", () => typeof(P).GetMethod("Params", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 1, 2, 3 }));
        Case("invoke.args.params.array", () => typeof(P).GetMethod("Params", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { new[] { 1, 2, 3 } }));
        Case("invoke.args.params.binder", () => typeof(P).InvokeMember("Params", BindingFlags.InvokeMethod | BindingFlags.Static | BindingFlags.NonPublic, null, null, new object[] { 1, 2, 3 }));
        Case("invoke.args.params.binder.arr", () => typeof(P).InvokeMember("Params", BindingFlags.InvokeMethod | BindingFlags.Static | BindingFlags.NonPublic, null, null, new object[] { new[] { 1, 2, 3 } }));
        Case("invoke.throws.wrapped", () => typeof(P).GetMethod("Boom", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null));
        Case("invoke.void.ret", () => typeof(P).GetMethod("Void", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null));
        Case("invoke.ctor.static", () => typeof(StaticOnly).TypeInitializer.Invoke(null, null));
        Case("invoke.ctor.instance", () => typeof(Args).GetConstructor(new[] { typeof(int) }).Invoke(new object[] { 5 }));
        Case("invoke.ctor.instance.existing", () => { var a = new Args(1); typeof(Args).GetConstructor(new[] { typeof(int) }).Invoke(a, new object[] { 9 }); return a.V; });
        Case("invoke.ctor.abstract", () => typeof(Abs).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null).Invoke(null));
        Case("invoke.generic.open", () => typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 1 }));
        Case("invoke.generic.closed", () => typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int)).Invoke(null, new object[] { 1 }));
        Case("invoke.generic.makebad", () => typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int), typeof(int)));
        Case("invoke.generic.makeconstraint", () => typeof(P).GetMethod("GenC", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(string)));
        Case("invoke.generic.makenonmethod", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int)));
        Case("invoke.generic.name", () => typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int)).ToString() + "," + typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).ToString());
        Case("invoke.field.get", () => typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
        Case("invoke.field.set.wrongtype", () => { typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, "x"); return 0; });
        Case("invoke.field.set.conv", () => { typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, (short)7); return sf; });
        Case("invoke.field.set.null.valuetype", () => { typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null); return sf; });
        Case("invoke.field.get.instance.null", () => typeof(P).GetField("inst", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(null));
        Case("invoke.field.get.instance.wrong", () => typeof(P).GetField("inst", BindingFlags.Instance | BindingFlags.NonPublic).GetValue("x"));
        Case("invoke.field.readonly.set", () => { typeof(P).GetField("ro", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 9); return ro; });
        Case("invoke.field.const.set", () => { typeof(P).GetField("K", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 9); return 0; });
        Case("invoke.field.const.get", () => typeof(P).GetField("K", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
        Case("invoke.field.const.rawvalue", () => typeof(P).GetField("K", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue() + "," + typeof(P).GetField("K", BindingFlags.Static | BindingFlags.NonPublic).IsLiteral);
        Case("invoke.field.static.readonly.attr", () => typeof(P).GetField("ro", BindingFlags.Static | BindingFlags.NonPublic).Attributes);
        Case("invoke.field.volatile", () => typeof(P).GetField("vol", BindingFlags.Static | BindingFlags.NonPublic).GetRequiredCustomModifiers().Length + "," + typeof(P).GetField("vol", BindingFlags.Static | BindingFlags.NonPublic).GetRequiredCustomModifiers()[0].Name);
        Case("invoke.field.fixed", () => typeof(FixedBuf).GetField("b").FieldType);
        Case("invoke.field.typedref", () => typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).GetValueDirect(__makeref(sf)));
        Case("invoke.field.setvaluedirect", () => { var f = typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic); int t = 0; f.SetValueDirect(__makeref(t), 5); return 0; });
        Case("invoke.field.generic", () => typeof(GenHolder<int>).GetField("F").GetValue(null) + "," + typeof(GenHolder<string>).GetField("F").GetValue(null));
        Case("invoke.field.generic.open", () => typeof(GenHolder<>).GetField("F").GetValue(null));
        Case("invoke.property.get", () => typeof(P).GetProperty("Prop", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null));
        Case("invoke.property.set.readonly", () => { typeof(P).GetProperty("Prop", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 1, null); return 0; });
        Case("invoke.property.index", () => typeof(P).GetProperty("Item").GetValue(new P(), new object[] { 3 }));
        Case("invoke.property.index.noargs", () => typeof(P).GetProperty("Item").GetValue(new P(), null));
        Case("invoke.property.index.wrongcount", () => typeof(P).GetProperty("Item").GetValue(new P(), new object[] { 1, 2 }));
        Case("invoke.property.nonindex.args", () => typeof(P).GetProperty("Prop", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, new object[] { 1 }));
        Case("invoke.property.item.names", () => string.Join(",", typeof(List<int>).GetProperties().Select(p => p.Name + ":" + p.GetIndexParameters().Length).OrderBy(x => x).ToArray()));
        Case("invoke.property.defaultmember", () => typeof(P).GetDefaultMembers()[0].Name + "," + typeof(List<int>).GetDefaultMembers()[0].Name + "," + typeof(string).GetDefaultMembers()[0].Name + "," + typeof(Dictionary<int, int>).GetDefaultMembers().Length);
        Case("invoke.event.add", () => { var e = typeof(P).GetEvent("Ev", BindingFlags.Static | BindingFlags.NonPublic); e.AddEventHandler(null, new EventHandler((s, a) => { })); e.RemoveEventHandler(null, new EventHandler((s, a) => { })); return e.EventHandlerType + "," + e.IsMulticast + "," + e.GetAddMethod(true).Name + "," + e.GetRaiseMethod(true) + "," + e.Attributes; });
        Case("invoke.event.add.wrongtype", () => typeof(P).GetEvent("Ev", BindingFlags.Static | BindingFlags.NonPublic).AddEventHandler(null, new Action(() => { })));
        Case("invoke.event.add.null.instance", () => typeof(Evs).GetEvent("E").AddEventHandler(null, new EventHandler((s, a) => { })));
        Case("invoke.event.builtin", () => string.Join(",", typeof(AppDomain).GetEvents().Select(e => e.Name).OrderBy(x => x).ToArray()));
        Case("invoke.event.process", () => string.Join(",", typeof(Process).GetEvents().Select(e => e.Name).OrderBy(x => x).ToArray()));
        Case("invoke.method.basedecl", () => typeof(Derived2).GetMethod("V").GetBaseDefinition().DeclaringType.Name + "," + typeof(Derived2).GetMethod("V").DeclaringType.Name + "," + typeof(Derived2).GetMethod("V").ReflectedType.Name + "," + typeof(Derived3).GetMethod("V").DeclaringType.Name + "," + typeof(Derived3).GetMethod("V").ReflectedType.Name);
        Case("invoke.method.virtual.dispatch", () => typeof(Base2).GetMethod("V").Invoke(new Derived2(), null));
        Case("invoke.method.hiding", () => typeof(Derived4).GetMethod("H").DeclaringType.Name + "," + typeof(Derived4).GetMethods().Count(m => m.Name == "H"));
        Case("invoke.method.ambiguous", () => typeof(Derived4).GetMethod("H", BindingFlags.Public | BindingFlags.Instance));
        Case("invoke.method.ambiguous.ov", () => typeof(Ov).GetMethod("M"));
        Case("invoke.method.ov.null", () => typeof(Ov).GetMethod("M", new Type[] { null }));
        Case("invoke.method.ov.types", () => typeof(Ov).GetMethod("M", new[] { typeof(long) }).GetParameters()[0].ParameterType);
        Case("invoke.method.ov.derived", () => typeof(Ov).GetMethod("M", new[] { typeof(short) }));
        Case("invoke.method.ov.byref", () => typeof(Ov).GetMethod("M", new[] { typeof(int).MakeByRefType() }).Name);
        Case("invoke.method.ov.mods", () => typeof(Ov).GetMethod("M", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(string) }, new[] { new ParameterModifier(1) }));
        Case("invoke.method.ov.callconv", () => typeof(Ov).GetMethod("M", BindingFlags.Public | BindingFlags.Instance, null, CallingConventions.VarArgs, new[] { typeof(int) }, null));
        Case("invoke.method.name.case", () => typeof(Ov).GetMethod("m") + "," + typeof(Ov).GetMethod("m", BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(long) }, null));
        Case("invoke.method.name.null", () => typeof(Ov).GetMethod(null));
        Case("invoke.method.types.null", () => typeof(Ov).GetMethod("M", (Type[])null));
        Case("invoke.method.types.nullelem", () => typeof(Ov).GetMethod("M", new Type[] { typeof(int), null }));
        Case("invoke.methods.order", () => string.Join(",", typeof(Ov).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance).Select(m => m.ToString()).ToArray()));
        Case("invoke.members.order", () => string.Join(",", typeof(Ov).GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance).Select(m => m.MemberType + ":" + m.Name).ToArray()));
        Case("invoke.members.flat", () => typeof(Derived4).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy).Length + "," + typeof(Derived4).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).Length + "," + typeof(Derived4).GetMethods(BindingFlags.Public | BindingFlags.Static).Length);
        Case("invoke.members.statics.inherited", () => string.Join(",", typeof(Derived4).GetMethods(BindingFlags.Public | BindingFlags.Static).Select(m => m.Name).OrderBy(x => x).ToArray()) + "|" + string.Join(",", typeof(Derived4).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).Select(m => m.Name).OrderBy(x => x).ToArray()));
        Case("invoke.members.private.inherited", () => typeof(Derived4).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).Count(m => m.DeclaringType == typeof(Base4)) + "," + typeof(Derived4).GetFields(BindingFlags.NonPublic | BindingFlags.Instance).Length + "," + typeof(Derived4).GetField("priv", BindingFlags.NonPublic | BindingFlags.Instance));
        Case("invoke.members.nested", () => string.Join(",", typeof(Derived4).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Select(t => t.Name).OrderBy(x => x).ToArray()) + "," + typeof(Derived4).GetNestedType("N") + "," + typeof(Base4).GetNestedType("N").DeclaringType.Name);
        Case("invoke.members.interface", () => string.Join(",", typeof(IList<int>).GetMethods().Select(m => m.Name).OrderBy(x => x).ToArray()) + "|" + string.Join(",", typeof(IList<int>).GetProperties().Select(m => m.Name).OrderBy(x => x).ToArray()));
        Case("invoke.members.interface.inherited", () => typeof(IList<int>).GetMethods(BindingFlags.Public | BindingFlags.Instance).Length + "," + typeof(IList<int>).GetMember("Add").Length + "," + typeof(IList<int>).GetMember("GetEnumerator").Length);
        Case("invoke.interface.map", () => { var m = typeof(List<int>).GetInterfaceMap(typeof(IList<int>)); return m.TargetMethods.Length + "," + m.TargetType.Name + "," + m.InterfaceType.Name + "," + m.InterfaceMethods.Length + "," + string.Join(",", m.TargetMethods.Select(t => t.Name).Take(8).ToArray()); });
        Case("invoke.interface.map.notimpl", () => typeof(List<int>).GetInterfaceMap(typeof(IDisposable)));
        Case("invoke.interface.map.nonint", () => typeof(List<int>).GetInterfaceMap(typeof(object)));
        Case("invoke.interface.map.explicit", () => { var m = typeof(ExplicitImpl).GetInterfaceMap(typeof(IDisposable)); return m.TargetMethods[0].Name + "," + m.TargetMethods[0].IsPrivate + "," + m.TargetMethods[0].IsFinal + "," + m.TargetMethods[0].IsVirtual; });
        Case("invoke.interface.map.array", () => typeof(int[]).GetInterfaceMap(typeof(IList<int>)).TargetMethods.Length);
        Case("invoke.interface.explicit.names", () => string.Join(",", typeof(ExplicitImpl).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).ToArray()));

        // CompilerServices
        Case("rt.runhelpers.hash", () => RuntimeHelpers.GetHashCode(null) + "," + (RuntimeHelpers.GetHashCode("a") == RuntimeHelpers.GetHashCode("a")) + "," + (RuntimeHelpers.GetHashCode(new object()) != 0));
        Case("rt.runhelpers.equals", () => RuntimeHelpers.Equals(1, 1) + "," + RuntimeHelpers.Equals("a", "a") + "," + RuntimeHelpers.Equals(null, null) + "," + RuntimeHelpers.Equals(new object(), new object()));
        Case("rt.runhelpers.initarray", () => { var a = new int[3]; RuntimeHelpers.InitializeArray(a, typeof(P).GetField("dummy", BindingFlags.Static | BindingFlags.NonPublic).FieldHandle); return 0; });
        Case("rt.runhelpers.initarray.null", () => { RuntimeHelpers.InitializeArray(null, typeof(P).GetField("dummy", BindingFlags.Static | BindingFlags.NonPublic).FieldHandle); return 0; });
        Case("rt.runhelpers.runcctor", () => { RuntimeHelpers.RunClassConstructor(typeof(StaticOnly).TypeHandle); return StaticOnly.Ran; });
        Case("rt.runhelpers.runcctor.generic", () => { RuntimeHelpers.RunClassConstructor(typeof(List<>).TypeHandle); return 0; });
        Case("rt.runhelpers.runcctor.default", () => { RuntimeHelpers.RunClassConstructor(default(RuntimeTypeHandle)); return 0; });
        Case("rt.runhelpers.cctor.throws", () => { try { var x = Bad.V; } catch (Exception e) { return e.GetType().Name + "," + e.InnerException.Message; } return "none"; });
        Case("rt.runhelpers.cctor.throws.twice", () => { try { var x = Bad2.V; } catch (Exception) { } try { var x = Bad2.V; } catch (Exception e) { return e.GetType().Name + "," + (e.InnerException == null ? "null" : e.InnerException.GetType().Name) + "," + e.Message; } return "none"; });
        Case("rt.runhelpers.cctor.throws.typename", () => { try { var x = Bad3.V; } catch (TypeInitializationException e) { return e.TypeName + "," + e.Message; } return "none"; });
        Case("rt.runhelpers.cctor.beforefieldinit", () => { var x = BFI.A; return BFI.Log; });
        Case("rt.runhelpers.cctor.precise", () => { var x = Precise.A; return Precise.Log; });
        Case("rt.runhelpers.cctor.order", () => { Ord.Log = ""; var x = Ord2.V; return Ord.Log; });
        Case("rt.runhelpers.cctor.recursion", () => Rec1.V + "," + Rec2.V);
        Case("rt.runhelpers.cctor.thread", () => { int r = 0; var t = new Thread(() => r = ThrStatic.V); t.Start(); t.Join(); return r + "," + ThrStatic.Tid.Equals(Thread.CurrentThread.ManagedThreadId); });
        Case("rt.runhelpers.cctor.enum", () => { var x = EnumHolder.V; return EnumHolder.Log; });
        Case("rt.runhelpers.cctor.generic", () => { GenStatic<int>.V = 1; GenStatic<string>.V = "2"; return GenStatic<int>.V + "," + GenStatic<string>.V + "," + GenStatic<int>.Ctor + "," + GenStatic<string>.Ctor; });
        Case("rt.runhelpers.cctor.generic.shared", () => { var a = GenStatic<object>.V; var b = GenStatic<List<int>>.V; return GenStatic<object>.Ctor + "," + GenStatic<List<int>>.Ctor; });
        Case("rt.runhelpers.cctor.valuetype", () => { var x = VtStatic.A; return VtStatic.Ran; });
        Case("rt.runhelpers.cctor.valuetype.new", () => { VtStatic2.Ran = 0; var v = new VtStatic2(); return VtStatic2.Ran; });
        Case("rt.runhelpers.cctor.valuetype.default", () => { VtStatic3.Ran = 0; var v = default(VtStatic3); var x = v.F; return VtStatic3.Ran; });
        Case("rt.runhelpers.cctor.valuetype.method", () => { VtStatic4.Ran = 0; var v = default(VtStatic4); v.M(); return VtStatic4.Ran; });
        Case("rt.runhelpers.cctor.const", () => { var x = ConstHolder.K; return ConstHolder.Ran; });
        Case("rt.runhelpers.cctor.readonly", () => { var x = RoHolder.R; return RoHolder.Ran; });
        Case("rt.runhelpers.cctor.static.method", () => { SmHolder.Ran = 0; SmHolder.M(); return SmHolder.Ran; });
        Case("rt.runhelpers.cctor.typeof", () => { var t = typeof(TypeofHolder); return TypeofHolder.Ran; });
        Case("rt.runhelpers.cctor.gettype", () => { var t = typeof(TypeofHolder2).GetFields(); return TypeofHolder2.Ran; });
        Case("rt.runhelpers.cctor.getfield", () => { var t = typeof(TypeofHolder3).GetField("A").GetValue(null); return TypeofHolder3.Ran; });
        Case("rt.runhelpers.cctor.delegate", () => { Action a = DelHolder.M; return DelHolder.Ran; });
        Case("rt.runhelpers.cctor.delegate.invoke", () => { Action a = DelHolder2.M; a(); return DelHolder2.Ran; });
        Case("rt.runhelpers.cctor.activator", () => { Activator.CreateInstance(typeof(ActHolder)); return ActHolder.Ran; });
        Case("rt.runhelpers.cctor.inherit", () => { var d = new InhDerived(); return InhBase.Ran + "," + InhDerived.Ran; });
        Case("rt.runhelpers.cctor.inherit.static", () => { var x = InhDerived2.A; return InhBase2.Ran + "," + InhDerived2.Ran; });
        Case("rt.conditionalweaktable", () => { var t = new ConditionalWeakTable<object, string>(); var k = new object(); t.Add(k, "v"); string v; var a = t.TryGetValue(k, out v); t.Remove(k); string v2; return a + "," + v + "," + t.TryGetValue(k, out v2); });
        Case("rt.conditionalweaktable.dup", () => { var t = new ConditionalWeakTable<object, string>(); var k = new object(); t.Add(k, "v"); t.Add(k, "w"); return 0; });
        Case("rt.conditionalweaktable.null", () => { var t = new ConditionalWeakTable<object, string>(); t.Add(null, "w"); return 0; });
        Case("rt.conditionalweaktable.getvalue", () => { var t = new ConditionalWeakTable<object, string>(); var k = new object(); return t.GetValue(k, o => "created") + "," + t.GetValue(k, o => "again") + "," + t.GetOrCreateValue(new object()); });
        Case("rt.conditionalweaktable.getorcreate.noctor", () => { var t = new ConditionalWeakTable<object, NoCtor>(); return t.GetOrCreateValue(new object()); });
        Case("rt.conditionalweaktable.remove.missing", () => new ConditionalWeakTable<object, string>().Remove(new object()));
        Case("rt.conditionalweaktable.valuetypekey", () => { var t = new ConditionalWeakTable<object, string>(); var k = (object)5; t.Add(k, "x"); string v; return t.TryGetValue(k, out v) + "," + t.TryGetValue((object)5, out v); });
        Case("rt.conditionalweaktable.string.key", () => { var t = new ConditionalWeakTable<string, string>(); t.Add("abc", "x"); string v; return t.TryGetValue("abc", out v) + "," + t.TryGetValue(new string('a', 1) + "bc", out v); });
        Case("rt.strongbox", () => { var b = new StrongBox<int>(5); ((IStrongBox)b).Value = 6; return b.Value + "," + b + "," + new StrongBox<string>().ToString() + "," + ((IStrongBox)b).Value.GetType(); });
        Case("rt.strongbox.wrongtype", () => { var b = new StrongBox<int>(5); ((IStrongBox)b).Value = "x"; return b.Value; });
        Case("rt.strongbox.null.valuetype", () => { var b = new StrongBox<int>(5); ((IStrongBox)b).Value = null; return b.Value; });
        Case("rt.closure", () => new System.Runtime.CompilerServices.Closure(new object[0], null).Constants.Length);
        Case("rt.callsite.names", () => string.Join(",", typeof(CallSite).Assembly.GetType("System.Runtime.CompilerServices.CallSite").GetMethods(BindingFlags.Public | BindingFlags.Static).Select(m => m.Name).ToArray()));
        Case("rt.runtimehelpers.ensuresufficient.deep", () => { return Deep(0); });
        Case("rt.runtimehelpers.prepare", () => { RuntimeHelpers.PrepareMethod(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle); RuntimeHelpers.PrepareDelegate(new Action(() => { })); RuntimeHelpers.PrepareConstrainedRegions(); return 0; });
        Case("rt.runtimehelpers.prepare.generic", () => { RuntimeHelpers.PrepareMethod(typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle); return 0; });
        Case("rt.runtimehelpers.prepare.generic.inst", () => { RuntimeHelpers.PrepareMethod(typeof(P).GetMethod("Gen", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int)).MethodHandle, new[] { typeof(int).TypeHandle }); return 0; });
        Case("rt.runtimehelpers.prepare.null", () => { RuntimeHelpers.PrepareDelegate(null); return 0; });
        Case("rt.runtimehelpers.prepare.default", () => { RuntimeHelpers.PrepareMethod(default(RuntimeMethodHandle)); return 0; });
        Case("rt.runtimehelpers.getobjectvalue", () => RuntimeHelpers.GetObjectValue(5) + "," + (RuntimeHelpers.GetObjectValue(null) == null));
        Case("rt.runtimehelpers.executecode", () => { var r = 0; RuntimeHelpers.ExecuteCodeWithGuaranteedCleanup(o => r = 1, (o, b) => r += 10, null); return r; });
        Case("rt.runtimehelpers.trycode", () => { var r = 0; RuntimeHelpers.TryCode t = o => r = 1; RuntimeHelpers.CleanupCode c = (o, b) => r += 10; RuntimeHelpers.ExecuteCodeWithGuaranteedCleanup(t, c, null); return r; });
        Case("rt.runtimehelpers.trycode.throws", () => { var r = 0; try { RuntimeHelpers.ExecuteCodeWithGuaranteedCleanup(o => { throw new InvalidOperationException("t"); }, (o, b) => r += 10, null); } catch (Exception e) { return r + "," + e.GetType().Name; } return r; });
        Case("rt.runtimehelpers.trycode.null", () => { RuntimeHelpers.ExecuteCodeWithGuaranteedCleanup(null, null, null); return 0; });
        Case("rt.runtimehelpers.rtfield", () => typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).FieldHandle.Value != IntPtr.Zero);
        Case("rt.handles", () => typeof(int).TypeHandle.Value != IntPtr.Zero && typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle.Value != IntPtr.Zero);
        Case("rt.handles.frommethod", () => MethodBase.GetMethodFromHandle(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle).Name);
        Case("rt.handles.frommethod.generic", () => MethodBase.GetMethodFromHandle(typeof(List<int>).GetMethod("Add").MethodHandle, typeof(List<int>).TypeHandle).ToString());
        Case("rt.handles.frommethod.wrongtype", () => MethodBase.GetMethodFromHandle(typeof(List<int>).GetMethod("Add").MethodHandle, typeof(string).TypeHandle).ToString());
        Case("rt.handles.frommethod.default", () => MethodBase.GetMethodFromHandle(default(RuntimeMethodHandle)));
        Case("rt.handles.fromfield", () => FieldInfo.GetFieldFromHandle(typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).FieldHandle).Name);
        Case("rt.handles.fromfield.default", () => FieldInfo.GetFieldFromHandle(default(RuntimeFieldHandle)));
        Case("rt.handles.fromfield.generic", () => FieldInfo.GetFieldFromHandle(typeof(GenHolder<int>).GetField("F").FieldHandle, typeof(GenHolder<int>).TypeHandle).ToString());
        Case("rt.handles.getfunctionpointer", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle.GetFunctionPointer() != IntPtr.Zero);
        Case("rt.handles.getfunctionpointer.abstract", () => typeof(Abs).GetMethod("Am").MethodHandle.GetFunctionPointer() != IntPtr.Zero);
        Case("rt.handles.equals", () => typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle.Equals(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle) + "," + (typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle == typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MethodHandle));
        Case("rt.handles.module", () => typeof(int).Module.ModuleHandle.GetRuntimeTypeHandleFromMetadataToken(typeof(int).MetadataToken).Equals(typeof(int).TypeHandle) + "," + typeof(int).Module.ModuleHandle.ResolveTypeHandle(typeof(int).MetadataToken).Equals(typeof(int).TypeHandle));
        Case("rt.handles.module.resolve", () => typeof(int).Module.ResolveType(typeof(int).MetadataToken) + "," + typeof(int).Module.ResolveMethod(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MetadataToken));
        Case("rt.handles.module.resolve.wrongmodule", () => typeof(int).Module.ResolveType(typeof(Uri).MetadataToken));
        Case("rt.handles.module.resolve.bad", () => typeof(int).Module.ResolveType(5));
        Case("rt.handles.module.resolve.zero", () => typeof(int).Module.ResolveType(0));
        Case("rt.handles.module.resolve.string", () => typeof(P).Module.ResolveString(0x70000001));
        Case("rt.handles.module.resolve.string.bad", () => typeof(P).Module.ResolveString(5));
        Case("rt.handles.module.resolve.member", () => typeof(P).Module.ResolveMember(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MetadataToken).Name + "," + typeof(P).Module.ResolveField(typeof(P).GetField("sf", BindingFlags.Static | BindingFlags.NonPublic).MetadataToken).Name);
        Case("rt.handles.module.resolve.signature", () => typeof(P).Module.ResolveSignature(typeof(P).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic).MetadataToken).Length);
        Case("rt.handles.module.gettypes", () => typeof(int).Module.GetTypes().Length > 100);
        Case("rt.handles.module.gettype", () => typeof(P).Module.GetType("P").Name + "," + typeof(P).Module.GetType("p") + "," + typeof(P).Module.GetType("p", false, true) + "," + typeof(P).Module.GetType("P+F"));
        Case("rt.handles.module.getfields", () => typeof(P).Module.GetFields().Length + "," + typeof(P).Module.GetMethods().Length + "," + typeof(int).Module.GetFields().Length);
        Case("rt.handles.module.pekind", () => { PortableExecutableKinds k; ImageFileMachine m; typeof(P).Module.GetPEKind(out k, out m); return k + "," + m; });
        Case("rt.handles.module.pekind.mscorlib", () => { PortableExecutableKinds k; ImageFileMachine m; typeof(int).Module.GetPEKind(out k, out m); return k + "," + m; });
        Case("rt.handles.module.isresource", () => typeof(int).Module.IsResource());
        Case("rt.handles.module.customattrs", () => typeof(P).Module.GetCustomAttributes(false).Length + "," + typeof(P).Module.IsDefined(typeof(CLSCompliantAttribute), false));
        Case("rt.handles.module.equals", () => typeof(int).Module.Equals(typeof(string).Module) + "," + typeof(int).Module.GetHashCode().Equals(typeof(string).Module.GetHashCode()) + "," + (typeof(int).Module == typeof(string).Module));
        Case("rt.handles.module.tostring", () => typeof(int).Module.ToString() + "," + typeof(Uri).Module.ToString());
        Case("rt.handles.module.nameeq", () => typeof(P).Module.Name == Path.GetFileName(typeof(P).Module.FullyQualifiedName));
        Case("rt.handles.module.filterenum", () => typeof(P).Module.FindTypes(Module.FilterTypeName, "P*").Length + "," + typeof(P).Module.FindTypes(Module.FilterTypeNameIgnoreCase, "p").Length);

        // Weak events / event helpers
        Case("event.handler.null", () => { EventHandler h = null; h?.Invoke(null, null); return 0; });
        Case("event.args.empty", () => EventArgs.Empty == EventArgs.Empty);
        Case("event.args.type", () => EventArgs.Empty.GetType().FullName + "," + typeof(EventArgs).IsSerializable + "," + typeof(CancelEventArgs).BaseType.Name);
        Case("event.cancel", () => { var e = new CancelEventArgs(); var a = e.Cancel; e.Cancel = true; return a + "," + e.Cancel + "," + new CancelEventArgs(true).Cancel; });
        Case("event.propertychanged", () => { var e = new PropertyChangedEventArgs("x"); var e2 = new PropertyChangingEventArgs(null); return e.PropertyName + "," + (e2.PropertyName == null); });
        Case("event.collectionchanged", () => { var l = new System.Collections.ObjectModel.ObservableCollection<int>(); var log = new List<string>(); l.CollectionChanged += (s, a) => log.Add(a.Action + ":" + a.NewStartingIndex + ":" + a.OldStartingIndex + ":" + (a.NewItems == null ? "n" : a.NewItems.Count.ToString()) + ":" + (a.OldItems == null ? "n" : a.OldItems.Count.ToString())); ((INotifyPropertyChanged)l).PropertyChanged += (s, a) => log.Add("P:" + a.PropertyName); l.Add(1); l.Add(2); l.Insert(0, 3); l.Remove(2); l.Move(0, 1); l[0] = 9; l.Clear(); return string.Join("|", log.ToArray()); });
        Case("event.collectionchanged.reentrancy", () => { var l = new System.Collections.ObjectModel.ObservableCollection<int>(); l.CollectionChanged += (s, a) => { if (l.Count < 3) l.Add(5); }; l.Add(1); return l.Count; });
        Case("event.collectionchanged.reentrancy2", () => { var l = new System.Collections.ObjectModel.ObservableCollection<int>(); l.CollectionChanged += (s, a) => { }; l.CollectionChanged += (s, a) => { l.Add(5); }; l.Add(1); return l.Count; });
        Case("event.collectionchanged.args.bad", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset, new[] { 1 }));
        Case("event.collectionchanged.args.add", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Add, (object)5, 3).NewStartingIndex);
        Case("event.collectionchanged.args.add.neg", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Add, (object)5, -2));
        Case("event.collectionchanged.args.remove.neg", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Remove, (object)5, -2));
        Case("event.collectionchanged.args.replace", () => { var e = new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Replace, new object[] { 1, 2 }, new object[] { 3 }, 1); return e.NewItems.Count + "," + e.OldItems.Count + "," + e.NewStartingIndex + "," + e.OldStartingIndex; });
        Case("event.collectionchanged.args.move", () => { var e = new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Move, new object[] { 1, 2 }, 5, 1); return e.NewItems.Count + "," + e.OldItems.Count + "," + e.NewStartingIndex + "," + e.OldStartingIndex; });
        Case("event.collectionchanged.args.move.neg", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Move, new object[] { 1 }, -1, 1));
        Case("event.collectionchanged.args.move.empty", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Move, new object[0], 1, 1));
        Case("event.collectionchanged.args.add.list.null", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Add, (IList)null));
        Case("event.collectionchanged.args.reset.items", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset, new object[] { 1 }, 0));
        Case("event.collectionchanged.args.remove.item", () => { var e = new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Remove, (object)7); return e.OldItems[0] + "," + e.OldStartingIndex + "," + (e.NewItems == null); });
        Case("event.collectionchanged.args.ctor.action.badenum", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs((System.Collections.Specialized.NotifyCollectionChangedAction)9));
        Case("event.collectionchanged.args.reset.ok", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset).Action);
        Case("event.collectionchanged.args.reset.badaction", () => new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Add));
        Case("event.bindinglist", () => { var l = new BindingList<int>(); var log = new List<string>(); l.ListChanged += (s, a) => log.Add(a.ListChangedType + ":" + a.NewIndex + ":" + a.OldIndex); l.Add(1); l.Add(2); l.RemoveAt(0); l[0] = 5; l.Clear(); l.AddNew(); return string.Join("|", log.ToArray()); });
        Case("event.bindinglist.addnew.cancel", () => { var l = new BindingList<Cl>(); var o = l.AddNew(); l.CancelNew(0); return l.Count + "," + (o != null); });
        Case("event.bindinglist.addnew.end", () => { var l = new BindingList<Cl>(); var o = l.AddNew(); l.EndNew(0); return l.Count; });
        Case("event.bindinglist.addnew.noctor", () => { var l = new BindingList<NoCtor>(); l.AddNew(); return 0; });
        Case("event.bindinglist.allow", () => { var l = new BindingList<Cl>(); return l.AllowEdit + "," + l.AllowNew + "," + l.AllowRemove + "," + l.RaiseListChangedEvents + "," + ((IBindingList)l).SupportsSearching + "," + ((IBindingList)l).SupportsSorting + "," + ((IBindingList)l).SupportsChangeNotification; });
        Case("event.bindinglist.allow.nonew", () => { var l = new BindingList<NoCtor>(); return l.AllowNew + "," + ((IBindingList)l).AllowNew; });
        Case("event.bindinglist.allownew.set", () => { var l = new BindingList<NoCtor>(); l.AllowNew = true; return l.AllowNew; });
        Case("event.bindinglist.allownew.set.noctor", () => { var l = new BindingList<NoCtor>(); l.AllowNew = true; l.AddNew(); return 0; });
        Case("event.bindinglist.allownew.false", () => { var l = new BindingList<Cl>(); l.AllowNew = false; l.AddNew(); return 0; });
        Case("event.bindinglist.allowremove.false", () => { var l = new BindingList<int>(new List<int> { 1 }); l.AllowRemove = false; l.RemoveAt(0); return 0; });
        Case("event.bindinglist.allowremove.false.clear", () => { var l = new BindingList<int>(new List<int> { 1 }); l.AllowRemove = false; l.Clear(); return l.Count; });
        Case("event.bindinglist.sort", () => { var l = new BindingList<int>(); ((IBindingList)l).ApplySort(null, ListSortDirection.Ascending); return 0; });
        Case("event.bindinglist.find", () => ((IBindingList)new BindingList<int>()).Find(null, 1));
        Case("event.bindinglist.itemchanged", () => { var l = new BindingList<Notif>(); var log = new List<string>(); l.ListChanged += (s, a) => log.Add(a.ListChangedType + ":" + a.NewIndex + ":" + (a.PropertyDescriptor == null ? "n" : a.PropertyDescriptor.Name)); var n = new Notif(); l.Add(n); n.V = 5; l.Remove(n); n.V = 6; return string.Join("|", log.ToArray()); });
        Case("event.bindinglist.reset", () => { var l = new BindingList<int>(); var log = new List<string>(); l.ListChanged += (s, a) => log.Add(a.ListChangedType.ToString()); l.RaiseListChangedEvents = false; l.Add(1); l.RaiseListChangedEvents = true; l.ResetBindings(); l.ResetItem(0); return string.Join("|", log.ToArray()); });
        Case("event.bindinglist.reset.badindex", () => { var l = new BindingList<int>(); l.ResetItem(0); return 0; });
        Case("event.listchangedargs", () => { var a = new ListChangedEventArgs(ListChangedType.ItemMoved, 5, 2); return a.NewIndex + "," + a.OldIndex + "," + a.ListChangedType + "," + (a.PropertyDescriptor == null); });
        Case("event.listchangedargs.prop", () => { var a = new ListChangedEventArgs(ListChangedType.ItemChanged, 1, TypeDescriptor.GetProperties(typeof(Cl))[0]); return a.NewIndex + "," + a.OldIndex + "," + a.PropertyDescriptor.Name; });
        Case("event.listchangedargs.prop.type", () => { var a = new ListChangedEventArgs(ListChangedType.PropertyDescriptorAdded, TypeDescriptor.GetProperties(typeof(Cl))[0]); return a.NewIndex + "," + a.OldIndex; });
        Case("event.listchangedargs.neg", () => { var a = new ListChangedEventArgs(ListChangedType.ItemAdded, -5); return a.NewIndex; });
        Case("event.listchangedargs.bad.prop", () => { var a = new ListChangedEventArgs((ListChangedType)99, 1); return a.ListChangedType; });
    }

    static int Deep(int n) { try { RuntimeHelpers.EnsureSufficientExecutionStack(); } catch (InsufficientExecutionStackException) { return n > 100 ? 1 : 0; } return Deep(n + 1); }
    static string Codes(string s) { return string.Join(".", s.Select(c => ((int)c).ToString()).ToArray()); }
    static WeakReference MakeWeak() { return new WeakReference(new object()); }
    static void MakeFin() { new Fin(); }
    static void MakeFinSuppressed() { var f = new Fin(); GC.SuppressFinalize(f); }
    static void MakeFinRes() { new Fin { Resurrect = true }; }

    static int sf = 3;
    static readonly int ro = 4;
    const int K = 42;
    static volatile int vol;
    static int[] dummy = new int[3];
    static int Prop { get { return 7; } }
    int this[int i] { get { return i * 2; } }
    static event EventHandler Ev;
    static E TakesE(E e) { return e; }
    static int TakesInt(int i) { return i; }
    static string Opt(string a = "dflt") { return a; }
    static void Inc(ref int i) { i++; }
    static void SetStr(ref string s) { s = "set"; }
    static int Params(params int[] a) { return a.Length; }
    static void Boom() { throw new InvalidOperationException("boom"); }
    static void Void() { }
    static T Gen<T>(T t) { return t; }
    static T GenC<T>(T t) where T : struct { return t; }
    static string Str() { return "s"; }
    static int IntRet() { return 5; }

    class SafeBufferStub : System.Runtime.InteropServices.SafeBuffer { public SafeBufferStub() : base(false) { } protected override bool ReleaseHandle() { return true; } }
    class TS { [ThreadStatic] public static int V; [ThreadStatic] public static int Init = 5; public static int Plain; }
    class NonSer { public int Get() { return 1; } }
    class Cl : ICloneable { public int A; public List<int> L; public Cl Clone() { return (Cl)MemberwiseClone(); } object ICloneable.Clone() { return MemberwiseClone(); } public int B { get; set; } }
    struct KV { public int A; public string B; public KV(int a) { A = a; B = null; } }
    struct FS { public float F; }
    struct FD { public double D; }
    struct Outer { public KV I; }
    struct RS { public List<int> L; }
    struct Padded { public byte A; public int B; }
    class Packedc { public int A; }
    enum SByteE : sbyte { M = -128, N = -1, P = 127 }
    enum ULongE : ulong { Max = ulong.MaxValue, Max1 = ulong.MaxValue - 1, One = 1 }
    [Flags] enum ULongF : ulong { A = 1, B = 2, Hi = 1UL << 63, Mid = 1UL << 62 }
    enum Dup { A = 1, B = 1, C = 2 }
    [Flags] enum NegF { None = 0, All = -1, A = 1, B = 2 }
    [Flags] enum ZF { Z = 0, A = 1, B = 2 }
    class RandomSub : Random { public RandomSub(int s) : base(s) { } public string S() { return Sample().ToString() + "," + Next(); } }
    class NoCtor { NoCtor(int x) { } }
    class PrivCtor { PrivCtor() { } }
    abstract class Abs { protected Abs() { } public abstract void Am(); }
    class Thrower { public Thrower() { throw new InvalidOperationException("ctor"); } }
    class Args { public int V; public Args() { V = -1; } public Args(int v) { V = v; } public Args(string s) { V = s.Length; } }
    static class StaticOnly { public static int Ran; static StaticOnly() { Ran++; } }
    class MBR : MarshalByRefObject { }
    class CBO : ContextBoundObject { }
    class Evs { public event EventHandler E; }
    class Base2 { public virtual int V() { return 1; } }
    class Derived2 : Base2 { public override int V() { return 2; } }
    class Derived3 : Derived2 { }
    class Base4 { public void H() { } public static void S() { } private int priv; private void PM() { } public class N { } }
    class Derived4 : Base4 { public new void H() { } public static void S2() { } private int priv2; }
    class Ov { public void M(int a) { } public void M(long a) { } public void M(string a) { } public void M(ref int a) { } public void M(int a, int b) { } public void M(object o) { } public int Prop { get; set; } public event EventHandler Ev; public int F; public Ov() { } static Ov() { } }
    class ExplicitImpl : IDisposable { void IDisposable.Dispose() { } }
    class FixedBuf { public byte b; }
    class GenHolder<T> { public static T F; }
    class Notif : INotifyPropertyChanged { int v; public event PropertyChangedEventHandler PropertyChanged; public int V { get { return v; } set { v = value; var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs("V")); } } }
    class DefaultUsage : Attribute { }
    class Fin { public static int Count; public static bool Resurrected0; public static object Resurrected; public static string ThreadName; public static bool IsBackground, IsThreadPool; public bool Resurrect; ~Fin() { Count++; ThreadName = Thread.CurrentThread.Name; IsBackground = Thread.CurrentThread.IsBackground; IsThreadPool = Thread.CurrentThread.IsThreadPoolThread; if (Resurrect) { Resurrect = false; Resurrected = this; } } }
    class Bad { public static int V = Throw(); static int Throw() { throw new InvalidOperationException("cctor boom"); } }
    class Bad2 { public static int V = Throw(); static int Throw() { throw new InvalidOperationException("cctor boom2"); } }
    class Bad3 { public static int V = Throw(); static int Throw() { throw new InvalidOperationException("cctor boom3"); } }
    class BFI { public static string Log = ""; public static int A = Mk(); static int Mk() { Log += "A"; return 1; } }
    class Precise { public static string Log = ""; public static int A; static Precise() { Log += "A"; A = 1; } }
    class Ord { public static string Log = ""; }
    class Ord1 { public static int V = Ord.Log.Length; static Ord1() { Ord.Log += "1"; } }
    class Ord2 { public static int V = Ord1.V; static Ord2() { Ord.Log += "2"; } }
    class Rec1 { public static int V = Rec2.V + 1; }
    class Rec2 { public static int V = Rec1.V + 1; }
    class ThrStatic { public static int V = 7; public static int Tid = Thread.CurrentThread.ManagedThreadId; }
    class EnumHolder { public static string Log = "log"; public static E V = E.Z; }
    class GenStatic<T> { public static T V; public static int Ctor; static GenStatic() { Ctor++; } }
    struct VtStatic { public static int Ran; public static int A = 1; static VtStatic() { Ran++; } }
    struct VtStatic2 { public static int Ran; static VtStatic2() { Ran++; } }
    struct VtStatic3 { public static int Ran; public int F; static VtStatic3() { Ran++; } }
    struct VtStatic4 { public static int Ran; public void M() { } static VtStatic4() { Ran++; } }
    class ConstHolder { public const int K = 5; public static int Ran; static ConstHolder() { Ran++; } }
    class RoHolder { public static readonly int R = 5; public static int Ran; static RoHolder() { Ran++; } }
    class SmHolder { public static int Ran; static SmHolder() { Ran++; } public static void M() { } }
    class TypeofHolder { public static int Ran; static TypeofHolder() { Ran++; } }
    class TypeofHolder2 { public static int Ran; static TypeofHolder2() { Ran++; } }
    class TypeofHolder3 { public static int A = 1; public static int Ran; static TypeofHolder3() { Ran++; } }
    class DelHolder { public static int Ran; static DelHolder() { Ran++; } public static void M() { } }
    class DelHolder2 { public static int Ran; static DelHolder2() { Ran++; } public static void M() { } }
    class ActHolder { public static int Ran; static ActHolder() { Ran++; } }
    class InhBase { public static int Ran; static InhBase() { Ran++; } }
    class InhDerived : InhBase { public static int Ran; static InhDerived() { Ran++; } }
    class InhBase2 { public static int Ran; public static int A = 1; static InhBase2() { Ran++; } }
    class InhDerived2 : InhBase2 { public static int Ran; static InhDerived2() { Ran++; } }
}
