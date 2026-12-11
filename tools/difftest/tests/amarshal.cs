using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
// P/Invoke and Marshal behaviour against real Win32 / msvcrt functions (Wine Bugzilla 41999 byref delegate marshalling, struct layouts, string conversions, SafeHandle, custom marshalers, callbacks).
class P {
    static void T(string id, Func<object> a) { string r; try { r = Convert.ToString(a()); } catch (Exception e) { r = e.GetType().Name; } Console.WriteLine(id + "\t" + r); Console.Out.Flush(); }
    static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", ""); }
    static byte[] Dump(object o) { int n = Marshal.SizeOf(o.GetType()); IntPtr p = Marshal.AllocHGlobal(n); try { for (int i = 0; i < n; i++) Marshal.WriteByte(p, i, 0xCC); Marshal.StructureToPtr(o, p, false); var b = new byte[n]; Marshal.Copy(p, b, 0, n); return b; } finally { Marshal.FreeHGlobal(p); } }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]     delegate int CmpRef(ref int a, ref int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]     delegate int CmpPtr(IntPtr a, IntPtr b);
    delegate int CmpOut(out int a, int b);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    delegate int StrCb([MarshalAs(UnmanagedType.LPStr)] string s);
    delegate int WStrCb([MarshalAs(UnmanagedType.LPWStr)] string s);
    delegate int StructCb(ref Pt p);
    delegate double DblCb(double a, float b, long c, byte d);
    delegate void VoidCb();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int CdeclCmp(ref int a, ref int b);

    [StructLayout(LayoutKind.Sequential)] struct Pt { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rc { public int L, T, R, B; }
    [StructLayout(LayoutKind.Explicit)] struct SysInfoU { [FieldOffset(0)] public uint OemId; [FieldOffset(0)] public ushort Arch; [FieldOffset(2)] public ushort Res; }
    [StructLayout(LayoutKind.Sequential)] struct SysInfo { public SysInfoU U; public uint PageSize; public IntPtr MinApp, MaxApp, ActiveMask; public uint NumCpu, ProcType, AllocGran; public ushort Level, Rev; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OsVer { public int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Csd; public ushort SpMajor, SpMinor, SuiteMask; public byte ProductType, Reserved; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct ShFi { public IntPtr hIcon; public int iIcon; public uint dwAttributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct LogFont { public int Height, Width, Esc, Orient, Weight; public byte Italic, Underline, Strike, Charset, OutPrec, ClipPrec, Quality, Pitch; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Face; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Ncm { public int Size, BorderWidth, ScrollWidth, ScrollHeight, CaptionWidth, CaptionHeight; public LogFont CaptionFont; public int SmCaptionWidth, SmCaptionHeight; public LogFont SmCaptionFont; public int MenuWidth, MenuHeight; public LogFont MenuFont, StatusFont, MessageFont; public int PaddedBorderWidth; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Pack1 { public byte A; public int B; public short C; public long D; }
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct Pack2 { public byte A; public int B; public short C; public long D; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Pack4 { public byte A; public int B; public short C; public long D; }
    [StructLayout(LayoutKind.Sequential, Pack = 8)] struct Pack8 { public byte A; public int B; public short C; public long D; }
    [StructLayout(LayoutKind.Sequential)] struct Default { public byte A; public int B; public short C; public long D; public bool E; public char F; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)] struct AnsiChar { public char A; public byte B; public char C; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct UniChar { public char A; public byte B; public char C; }
    [StructLayout(LayoutKind.Sequential)] struct Bools { [MarshalAs(UnmanagedType.Bool)] public bool A; [MarshalAs(UnmanagedType.U1)] public bool B; [MarshalAs(UnmanagedType.VariantBool)] public bool C; public bool D; }
    [StructLayout(LayoutKind.Sequential)] struct Arr { [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)] public int[] A; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public Pt[] B; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public byte[] C; }
    [StructLayout(LayoutKind.Sequential)] struct Strs { [MarshalAs(UnmanagedType.LPStr)] public string A; [MarshalAs(UnmanagedType.LPWStr)] public string B; [MarshalAs(UnmanagedType.BStr)] public string C; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)] public string D; }
    [StructLayout(LayoutKind.Sequential)] struct Enums { public DayOfWeek A; public AttributesE B; public IntPtr C; public UIntPtr D; public decimal E; public Guid F; }
    [Flags] enum AttributesE : byte { X = 1, Y = 2 }
    [StructLayout(LayoutKind.Sequential, Size = 24)] struct Sized { public int A; }
    [StructLayout(LayoutKind.Explicit, Size = 16)] struct Expl { [FieldOffset(8)] public int A; [FieldOffset(0)] public long B; [FieldOffset(4)] public int C; }
    [StructLayout(LayoutKind.Sequential)] struct Nested { public byte A; public Pt P; public Rc R; public byte Z; }

    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern void qsort(int[] b, IntPtr n, IntPtr size, CmpRef c);
    [DllImport("msvcrt.dll", EntryPoint = "qsort", CallingConvention = CallingConvention.Cdecl)] static extern void qsortp(int[] b, IntPtr n, IntPtr size, CmpPtr c);
    [DllImport("msvcrt.dll", EntryPoint = "qsort", CallingConvention = CallingConvention.Cdecl)] static extern void qsort_s(Pt[] b, IntPtr n, IntPtr size, CmpPtr c);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr bsearch(ref int key, int[] b, IntPtr n, IntPtr size, CmpRef c);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int abs(int x);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern double pow(double a, double b);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern uint _controlfp(uint n, uint m);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern double sin(double a);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] static extern int sprintf(StringBuilder sb, string fmt, int a, double b, string c);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] static extern int strlen(string s);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern int wcslen(string s);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr memcpy(byte[] d, byte[] s, IntPtr n);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr memset(IntPtr d, int c, IntPtr n);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern IntPtr wcschr(string s, char c);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] static extern int atoi(string s);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] static extern double strtod(string s, out IntPtr end);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sscanf(string s, string f, out int a, out int b);
    [DllImport("kernel32.dll")] static extern void GetSystemInfo(out SysInfo si);
    [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OsVer v);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path, int attrs, ref ShFi fi, int size, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SystemParametersInfo(int act, int param, ref Ncm ncm, int winini);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt p);
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rc r);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, ref Rc r);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Ansi)] static extern int GetClassNameA(IntPtr h, StringBuilder sb, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetComputerNameW(StringBuilder sb, ref int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int ExpandEnvironmentStringsW(string s, StringBuilder sb, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetEnvironmentVariableW(string n, StringBuilder sb, int sz);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool SetEnvironmentVariableW(string n, string v);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int lstrlenW(string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern int lstrlenA(string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr lstrcpyA(StringBuilder d, string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr lstrcpyW(char[] d, string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern int lstrcmpiA(string a, string b);
    [DllImport("kernel32.dll")] static extern int MultiByteToWideChar(uint cp, uint fl, byte[] s, int n, [Out] char[] d, int dn);
    [DllImport("kernel32.dll")] static extern int WideCharToMultiByte(uint cp, uint fl, string s, int n, [Out] byte[] d, int dn, IntPtr def, IntPtr used);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int FormatMessageW(uint fl, IntPtr src, uint id, uint lang, StringBuilder buf, int n, IntPtr args);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFileW(string n, uint acc, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadFile(SafeFileHandle h, byte[] b, int n, out int read, IntPtr ov);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetFileSizeEx(SafeFileHandle h, out long size);
    [DllImport("kernel32.dll")] static extern uint GetLastError();
    [DllImport("kernel32.dll")] static extern void SetLastError(uint e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string n);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr h);
    [DllImport("kernel32.dll")] static extern long GetTickCount64();
    [DllImport("kernel32.dll")] static extern bool QueryPerformanceFrequency(out long f);
    [DllImport("kernel32.dll")] static extern void GetSystemTime(out SysTime t);
    [DllImport("kernel32.dll")] static extern bool FileTimeToSystemTime(ref long ft, out SysTime t);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetLogicalDriveStringsW(int n, char[] buf);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowsDirectoryW(StringBuilder sb, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetShortPathNameW(string l, StringBuilder s, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern uint GetFileAttributesW(string p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetDiskFreeSpaceExW(string d, out ulong a, out ulong t, out ulong f);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetUserNameW(StringBuilder sb, ref int n);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyExW(IntPtr k, string sub, int opt, int sam, out IntPtr res);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegQueryValueExW(IntPtr k, string name, IntPtr res, out int type, StringBuilder data, ref int size);
    [DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr k);
    [DllImport("version.dll", CharSet = CharSet.Unicode)] static extern int GetFileVersionInfoSizeW(string f, out int h);
    [DllImport("version.dll", CharSet = CharSet.Unicode)] static extern bool GetFileVersionInfoW(string f, int h, int len, byte[] data);
    [DllImport("version.dll", CharSet = CharSet.Unicode)] static extern bool VerQueryValueW(byte[] blk, string sub, out IntPtr buf, out int len);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int i);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenA", CharSet = CharSet.Ansi)] static extern int LstrlenCustom([MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(UpperMarshaler))] string s);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenA")] static extern int LstrlenLPStr([MarshalAs(UnmanagedType.LPStr)] string s);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenA")] static extern int LstrlenArr([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1)] byte[] s);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenW")] static extern int LstrlenBstrLike([MarshalAs(UnmanagedType.LPWStr)] string s);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenA")] static extern int LstrlenIntPtr(IntPtr s);
    [DllImport("oleaut32.dll")] static extern int SysStringLen(IntPtr bstr);
    [DllImport("oleaut32.dll", EntryPoint = "SysStringLen")] static extern int SysStringLenB([MarshalAs(UnmanagedType.BStr)] string s);
    [DllImport("kernel32.dll", EntryPoint = "lstrcmpA")] static extern int LstrcmpRef(ref byte a, ref byte b);
    [DllImport("kernel32.dll", EntryPoint = "lstrcpynA")] static extern IntPtr LstrcpynOutArr([Out] byte[] d, string s, int n);
    [DllImport("kernel32.dll", EntryPoint = "lstrcpynW", CharSet = CharSet.Unicode)] static extern IntPtr LstrcpynW([Out] StringBuilder d, string s, int n);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] static extern void MoveMem(ref Rc d, ref Rc s, IntPtr n);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] static extern void MoveMemArr([Out] Pt[] d, [In] Pt[] s, IntPtr n);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] static extern void MoveMemNested(out Nested d, ref Nested s, IntPtr n);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] static extern void MoveMemStrs(out Strs d, IntPtr s, IntPtr n);
    [DllImport("kernel32.dll", EntryPoint = "RtlZeroMemory")] static extern void ZeroMem(IntPtr p, IntPtr n);
    [DllImport("kernel32.dll", EntryPoint = "RtlFillMemory")] static extern void FillMem(byte[] p, IntPtr n, byte f);
    [DllImport("kernel32.dll", CallingConvention = CallingConvention.StdCall, EntryPoint = "Sleep")] static extern void SleepMs(uint ms);
    [DllImport("kernel32.dll", EntryPoint = "MulDiv")] static extern int MulDiv(int a, int b, int c);
    [DllImport("kernel32.dll", EntryPoint = "lstrlenA")] static extern int LstrlenMissing(string s);
    [DllImport("kernel32.dll", EntryPoint = "NoSuchFunctionXyz")] static extern int NoSuchFunction();
    [DllImport("nosuchlibrary_xyz.dll")] static extern int NoSuchLibrary();
    [DllImport("kernel32.dll", EntryPoint = "#1", ExactSpelling = true)] static extern int ByOrdinal();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "lstrlen")] static extern int LstrlenAutoW(string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, EntryPoint = "lstrlen")] static extern int LstrlenAuto(string s);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = false, EntryPoint = "GetWindowsDirectory")] static extern int GetWinDirAnsiNoSuffix(StringBuilder sb, int n);
    [StructLayout(LayoutKind.Sequential)] struct SysTime { public ushort Y, M, DW, D, H, Mi, S, Ms; }

    class UpperMarshaler : ICustomMarshaler {
        public static ICustomMarshaler GetInstance(string cookie) { return new UpperMarshaler(); }
        public IntPtr MarshalManagedToNative(object o) { return Marshal.StringToHGlobalAnsi(((string)o) + "!!"); }
        public object MarshalNativeToManaged(IntPtr p) { return Marshal.PtrToStringAnsi(p); }
        public void CleanUpNativeData(IntPtr p) { Marshal.FreeHGlobal(p); }
        public void CleanUpManagedData(object o) { }
        public int GetNativeDataSize() { return -1; }
    }

    static void Main() {
        T("qsort.refint", () => { var a = new[] { 5, 3, 9, 1, 7, 2, 8 }; qsort(a, (IntPtr)a.Length, (IntPtr)4, (ref int x, ref int y) => x.CompareTo(y)); return string.Join(",", a); });
        T("qsort.refint.desc", () => { var a = new[] { 5, 3, 9, 1 }; qsort(a, (IntPtr)a.Length, (IntPtr)4, (ref int x, ref int y) => y.CompareTo(x)); return string.Join(",", a); });
        T("qsort.intptr", () => { var a = new[] { 5, 3, 9, 1, 7 }; qsortp(a, (IntPtr)a.Length, (IntPtr)4, (x, y) => Marshal.ReadInt32(x).CompareTo(Marshal.ReadInt32(y))); return string.Join(",", a); });
        T("qsort.struct", () => { var a = new[] { new Pt { X = 3, Y = 1 }, new Pt { X = 1, Y = 2 }, new Pt { X = 2, Y = 3 } }; qsort_s(a, (IntPtr)3, (IntPtr)8, (x, y) => Marshal.ReadInt32(x).CompareTo(Marshal.ReadInt32(y))); return a[0].X + "," + a[0].Y + ";" + a[2].X + "," + a[2].Y; });
        T("qsort.callcount", () => { int n = 0; var a = new[] { 4, 3, 2, 1 }; qsortp(a, (IntPtr)4, (IntPtr)4, (x, y) => { n++; return Marshal.ReadInt32(x).CompareTo(Marshal.ReadInt32(y)); }); return n > 0; });
        T("bsearch.refkey", () => { var a = new[] { 1, 3, 5, 7, 9 }; int k = 7; var r = bsearch(ref k, a, (IntPtr)5, (IntPtr)4, (ref int x, ref int y) => x.CompareTo(y)); return r != IntPtr.Zero; });
        T("fpu.controlword", () => (_controlfp(0, 0) & 0x3FFFF).ToString("X"));
        T("msvcrt.pow.sweep", () => { var sb = new StringBuilder(); double[] ys = { 0.5, 1.5, 2, 0.1, -1, 1.0 / 3 }; for (int i = 1; i < 40; i++) foreach (var y in ys) sb.Append(BitConverter.DoubleToInt64Bits(pow(i * 0.37, y)).ToString("x")).Append(' '); return sb.ToString().GetHashCode() * 0 + sb.Length + " " + sb.ToString().Substring(0, 120); });
        T("math.pow.var", () => { double a = double.Parse("2"), b = double.Parse("0.5"); return Math.Pow(a, b).ToString("R") + " " + pow(a, b).ToString("R") + " " + Math.Pow(2.0, 0.5).ToString("R"); });
        T("math.pow.bits", () => { double a = double.Parse("2"), b = double.Parse("0.5"); double p = Math.Pow(a, b), s = Math.Sqrt(a); return BitConverter.DoubleToInt64Bits(p).ToString("x") + " " + BitConverter.DoubleToInt64Bits(s).ToString("x") + " " + p.ToString("R") + " " + s.ToString("R") + " " + p.ToString("G17") + " " + s.ToString() + " " + (p == s); });
        T("msvcrt.sin", () => sin(1e10).ToString("R") + " " + sin(0.5).ToString("R"));
        T("math.pow", () => Math.Pow(2.0, 0.5).ToString("R") + " " + Math.Sin(1e10).ToString("R") + " " + Math.Exp(1.7).ToString("R"));
        T("ansichar.field.roundtrip", () => { var s = new AnsiChar { A = (char)0x20AC, B = 1, C = (char)0x80 }; IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.StructureToPtr(s, p, false); var b = new byte[3]; Marshal.Copy(p, b, 0, 3); var back = (AnsiChar)Marshal.PtrToStructure(p, typeof(AnsiChar)); return Hex(b) + " " + (int)back.A + " " + (int)back.C; } finally { Marshal.FreeHGlobal(p); } });
        T("msvcrt.abs", () => abs(-42));
        T("msvcrt.pow", () => pow(2.0, 0.5).ToString("R"));
        T("msvcrt.sprintf", () => { var sb = new StringBuilder(64); int n = sprintf(sb, "%d|%.3f|%s", 42, 3.14159, "str"); return n + ":" + sb; });
        T("msvcrt.strlen.ansi", () => strlen("caf\u00e9"));
        T("msvcrt.strlen.cjk", () => strlen("\u4e2d\u6587"));
        T("msvcrt.wcslen", () => wcslen("caf\u00e9\u4e2d"));
        T("msvcrt.memcpy", () => { var d = new byte[4]; memcpy(d, new byte[] { 1, 2, 3, 4 }, (IntPtr)4); return Hex(d); });
        T("msvcrt.memset", () => { IntPtr p = Marshal.AllocHGlobal(4); try { memset(p, 0x5A, (IntPtr)4); return Marshal.ReadInt32(p).ToString("X"); } finally { Marshal.FreeHGlobal(p); } });
        T("msvcrt.atoi", () => atoi("  -123abc"));
        T("msvcrt.strtod", () => { IntPtr e; double d = strtod("3.5e2xyz", out e); return d + " " + e.ToInt64() % 4096 / 1 * 0; });
        T("msvcrt.sscanf", () => { int a, b; int n = sscanf("12 34", "%d %d", out a, out b); return n + ":" + a + "," + b; });
        T("sysinfo", () => { SysInfo s; GetSystemInfo(out s); return s.PageSize + " " + s.U.Arch + " " + (s.NumCpu > 0) + " " + s.AllocGran + " " + Marshal.SizeOf(typeof(SysInfo)); });
        T("rtlgetversion", () => { var v = new OsVer { Size = Marshal.SizeOf(typeof(OsVer)) }; int r = RtlGetVersion(ref v); return r + " " + v.Major + "." + v.Minor + " " + v.Platform + " [" + v.Csd + "] " + v.ProductType + " " + v.Size; });
        T("shgetfileinfo", () => { var fi = new ShFi(); IntPtr r = SHGetFileInfo(@"C:\Windows", 0x10, ref fi, Marshal.SizeOf(typeof(ShFi)), 0x400 | 0x200 | 0x10); return (r != IntPtr.Zero) + " [" + fi.szDisplayName + "] [" + fi.szTypeName + "] " + fi.dwAttributes + " " + Marshal.SizeOf(typeof(ShFi)); });
        T("spi.ncm", () => { var n = new Ncm(); n.Size = Marshal.SizeOf(typeof(Ncm)); bool ok = SystemParametersInfo(0x29, n.Size, ref n, 0); return ok + " " + n.Size + " " + n.BorderWidth + " " + n.ScrollWidth + " " + n.CaptionHeight + " [" + n.MenuFont.Face + "] " + n.MenuFont.Height + " [" + n.MessageFont.Face + "] " + n.CaptionFont.Weight; });
        T("cursorpos", () => { Pt p; return GetCursorPos(out p); });
        T("desktoprect", () => { Rc r; bool ok = GetWindowRect(GetDesktopWindow(), out r); return ok + " " + r.L + "," + r.T + "," + r.R + "," + r.B; });
        T("clientrect.ref", () => { var r = new Rc { L = 99 }; bool ok = GetClientRect(GetDesktopWindow(), ref r); return ok + " " + r.L + "," + r.T; });
        T("enumwindows", () => { int n = 0; EnumWindows((h, l) => { n++; return true; }, IntPtr.Zero); return n > 0; });
        T("enumwindows.stop", () => { int n = 0; EnumWindows((h, l) => { n++; return false; }, IntPtr.Zero); return n; });
        T("enumwindows.lparam", () => { IntPtr seen = IntPtr.Zero; EnumWindows((h, l) => { seen = l; return false; }, (IntPtr)0x1234); return seen.ToInt32().ToString("X"); });
        T("getclassname.w", () => { var sb = new StringBuilder(64); int n = GetClassNameW(GetDesktopWindow(), sb, 64); return n + ":" + sb; });
        T("getclassname.a", () => { var sb = new StringBuilder(64); int n = GetClassNameA(GetDesktopWindow(), sb, 64); return n + ":" + sb; });
        T("getclassname.small", () => { var sb = new StringBuilder(4); int n = GetClassNameW(GetDesktopWindow(), sb, 4); return n + ":" + sb; });
        T("getwindowtext.auto", () => { var sb = new StringBuilder(64); GetWindowText(GetDesktopWindow(), sb, 64); return "[" + sb + "]"; });
        T("sysmetrics", () => GetSystemMetrics(0) + "x" + GetSystemMetrics(1) + " " + GetSystemMetrics(4) + " " + GetSystemMetrics(15) + " " + GetSystemMetrics(2));
        T("computername", () => { var sb = new StringBuilder(32); int n = 32; bool ok = GetComputerNameW(sb, ref n); return ok + " " + (sb.ToString() == Environment.MachineName) + " " + n + " " + (n == sb.Length); });
        T("computername.small", () => { var sb = new StringBuilder(2); int n = 2; bool ok = GetComputerNameW(sb, ref n); return ok + " " + Marshal.GetLastWin32Error() + " " + (n > 2); });
        T("username", () => { var sb = new StringBuilder(64); int n = 64; bool ok = GetUserNameW(sb, ref n); return ok + " " + (sb.ToString() == Environment.UserName) + " " + (n == sb.Length + 1); });
        T("expandenv", () => { var sb = new StringBuilder(260); int n = ExpandEnvironmentStringsW("%SystemRoot%\\x", sb, 260); return n + ":" + sb; });
        T("env.roundtrip", () => { SetEnvironmentVariableW("AMARSHAL_T", "val\u00e9"); var sb = new StringBuilder(64); int n = GetEnvironmentVariableW("AMARSHAL_T", sb, 64); return n + ":" + sb + ":" + Environment.GetEnvironmentVariable("AMARSHAL_T"); });
        T("lstrlen.w.unicode", () => lstrlenW("caf\u00e9\u4e2d\U0001F600"));
        T("lstrlen.a.latin", () => lstrlenA("caf\u00e9"));
        T("lstrlen.a.cjk", () => lstrlenA("\u4e2d\u6587"));
        T("lstrlen.a.emoji", () => lstrlenA("a\U0001F600"));
        T("lstrlen.a.nonrep", () => lstrlenA("\u0e01\u0e02"));
        T("lstrlen.lpstr.attr", () => LstrlenLPStr("caf\u00e9"));
        T("lstrlen.auto", () => LstrlenAuto("caf\u00e9\u4e2d"));
        T("lstrlen.autow", () => LstrlenAutoW("caf\u00e9\u4e2d"));
        T("lstrlen.null", () => lstrlenA(null));
        T("lstrlen.empty", () => lstrlenA(""));
        T("lstrlen.bytes", () => LstrlenArr(new byte[] { 65, 66, 67, 0, 68 }));
        T("lstrlen.custom", () => LstrlenCustom("abc"));
        T("lstrlen.intptr.ansi", () => { IntPtr p = Marshal.StringToHGlobalAnsi("caf\u00e9\u4e2d"); try { return LstrlenIntPtr(p); } finally { Marshal.FreeHGlobal(p); } });
        T("lstrlen.nullchar", () => lstrlenA("ab\0cd"));
        T("lstrcpy.sb", () => { var sb = new StringBuilder(32); lstrcpyA(sb, "caf\u00e9"); return sb.Length + ":" + (int)sb[3]; });
        T("lstrcpy.chararr", () => { var d = new char[8]; lstrcpyW(d, "ab\u00e9"); return new string(d, 0, 3) + (int)d[3]; });
        T("lstrcpyn.w.sb", () => { var sb = new StringBuilder(8); LstrcpynW(sb, "abcdefghij", 5); return sb + ":" + sb.Length; });
        T("lstrcpyn.out.bytes", () => { var d = new byte[8]; LstrcpynOutArr(d, "abcdefghij", 5); return Hex(d); });
        T("lstrcmpi.ansi", () => lstrcmpiA("CAF\u00c9", "caf\u00e9"));
        T("lstrcmp.ref", () => { byte a = 65, b = 66; return Math.Sign(LstrcmpRef(ref a, ref b)); });
        T("mb2wc.cp1252", () => { var d = new char[8]; int n = MultiByteToWideChar(1252, 0, new byte[] { 0x63, 0xE9, 0x80 }, 3, d, 8); return n + ":" + (int)d[1] + "," + (int)d[2]; });
        T("mb2wc.utf8", () => { var d = new char[8]; int n = MultiByteToWideChar(65001, 0, Encoding.UTF8.GetBytes("a\u00e9\u4e2d"), 6, d, 8); return n + ":" + (int)d[2]; });
        T("wc2mb.cp1252", () => { var d = new byte[8]; int n = WideCharToMultiByte(1252, 0, "a\u00e9\u20ac\u4e2d", 4, d, 8, IntPtr.Zero, IntPtr.Zero); return n + ":" + Hex(d); });
        T("wc2mb.cp932", () => { var d = new byte[8]; int n = WideCharToMultiByte(932, 0, "a\u3042", 2, d, 8, IntPtr.Zero, IntPtr.Zero); return n + ":" + Hex(d); });
        T("formatmessage", () => { var sb = new StringBuilder(256); int n = FormatMessageW(0x1000 | 0x200, IntPtr.Zero, 2, 0x0409, sb, 256, IntPtr.Zero); return n + ":" + sb.ToString().TrimEnd(); });
        T("createfile.safehandle", () => { using (var h = CreateFileW(@"C:\Windows\win.ini", 0x80000000, 1 | 2, IntPtr.Zero, 3, 0x80, IntPtr.Zero)) { bool inv = h.IsInvalid; long sz; GetFileSizeEx(h, out sz); var b = new byte[16]; int read; ReadFile(h, b, 16, out read, IntPtr.Zero); return inv + " " + (sz > 0) + " " + read + " " + h.IsClosed; } });
        T("createfile.missing", () => { var h = CreateFileW(@"C:\NoSuchDir\nofile.txt", 0x80000000, 1, IntPtr.Zero, 3, 0x80, IntPtr.Zero); return h.IsInvalid + " " + Marshal.GetLastWin32Error(); });
        T("lasterror.preserved", () => { var h = CreateFileW(@"C:\NoSuchDir\nofile.txt", 0x80000000, 1, IntPtr.Zero, 3, 0x80, IntPtr.Zero); int a = Marshal.GetLastWin32Error(); int b = Marshal.GetLastWin32Error(); return a + " " + b; });
        T("lasterror.native", () => { SetLastError(5); return GetLastError(); });
        T("getprocaddress", () => { var m = GetModuleHandleW("kernel32.dll"); var p = GetProcAddress(m, "GetTickCount64"); var d = (TickDel)Marshal.GetDelegateForFunctionPointer(p, typeof(TickDel)); return d() > 0 && m != IntPtr.Zero; });
        T("getprocaddress.cdecl", () => { var m = LoadLibraryW("msvcrt.dll"); var p = GetProcAddress(m, "abs"); var d = (AbsDel)Marshal.GetDelegateForFunctionPointer(p, typeof(AbsDel)); int r = d(-5); FreeLibrary(m); return r; });
        T("getprocaddress.missing", () => GetProcAddress(GetModuleHandleW("kernel32.dll"), "NoSuchXyz") == IntPtr.Zero);
        T("delegate.funcptr.native", () => { CmpPtr c = (x, y) => Marshal.ReadInt32(x).CompareTo(Marshal.ReadInt32(y)); var p = Marshal.GetFunctionPointerForDelegate(c); var back = (CmpPtr)Marshal.GetDelegateForFunctionPointer(p, typeof(CmpPtr)); IntPtr a = Marshal.AllocHGlobal(8); Marshal.WriteInt32(a, 3); Marshal.WriteInt32(a, 4, 9); try { return back(a, a + 4) + " " + (back.Target == null ? "null" : "target") + " " + (p != IntPtr.Zero); } finally { Marshal.FreeHGlobal(a); } });
        T("delegate.funcptr.same", () => { CmpPtr c = (x, y) => 0; return Marshal.GetFunctionPointerForDelegate(c) == Marshal.GetFunctionPointerForDelegate(c); });
        T("delegate.funcptr.back.same", () => { CmpPtr c = (x, y) => 7; var p = Marshal.GetFunctionPointerForDelegate(c); return ReferenceEquals(Marshal.GetDelegateForFunctionPointer(p, typeof(CmpPtr)), c); });
        T("delegate.funcptr.generic", () => { Func<int> f = () => 1; return Marshal.GetFunctionPointerForDelegate(f) != IntPtr.Zero; });
        T("delegate.nativecall.dbl", () => { DblCb c = (a, b, l, d) => a + b + l + d; var p = Marshal.GetFunctionPointerForDelegate(c); var back = (DblCb)Marshal.GetDelegateForFunctionPointer(p, typeof(DblCb)); return back(1.5, 2.5f, 3, 4); });
        T("delegate.nativecall.str", () => { StrCb c = s => s.Length; var p = Marshal.GetFunctionPointerForDelegate(c); var back = (StrCb)Marshal.GetDelegateForFunctionPointer(p, typeof(StrCb)); return back("caf\u00e9"); });
        T("delegate.nativecall.wstr", () => { WStrCb c = s => s.Length + s[s.Length - 1]; var p = Marshal.GetFunctionPointerForDelegate(c); var back = (WStrCb)Marshal.GetDelegateForFunctionPointer(p, typeof(WStrCb)); return back("caf\u00e9\u4e2d"); });
        T("delegate.nativecall.refstruct", () => { StructCb c = (ref Pt p) => { p.X += 10; return p.X + p.Y; }; var fp = Marshal.GetFunctionPointerForDelegate(c); var back = (StructCb)Marshal.GetDelegateForFunctionPointer(fp, typeof(StructCb)); var pt = new Pt { X = 1, Y = 2 }; int r = back(ref pt); return r + " " + pt.X; });
        T("delegate.nativecall.out", () => { CmpOut c = (out int a, int b) => { a = b * 2; return a; }; var fp = Marshal.GetFunctionPointerForDelegate(c); var back = (CmpOut)Marshal.GetDelegateForFunctionPointer(fp, typeof(CmpOut)); int o; int r = back(out o, 21); return r + " " + o; });
        T("delegate.cdecl.callback", () => { var a = new[] { 3, 1, 2 }; CdeclCmp c = (ref int x, ref int y) => x - y; qsort(a, (IntPtr)3, (IntPtr)4, (CmpRef)Delegate.CreateDelegate(typeof(CmpRef), c.Target, c.Method)); return string.Join(",", a); });
        T("delegate.void", () => { int n = 0; VoidCb c = () => n++; var fp = Marshal.GetFunctionPointerForDelegate(c); ((VoidCb)Marshal.GetDelegateForFunctionPointer(fp, typeof(VoidCb)))(); return n; });
        T("delegate.null.fp", () => Marshal.GetDelegateForFunctionPointer(IntPtr.Zero, typeof(VoidCb)));
        T("pinvoke.missing.entry", () => NoSuchFunction());
        T("pinvoke.missing.lib", () => NoSuchLibrary());
        T("pinvoke.ordinal", () => ByOrdinal());
        T("pinvoke.muldiv", () => MulDiv(1000, 3, 7));
        T("pinvoke.muldiv.neg", () => MulDiv(-1000, 3, 7) + " " + MulDiv(5, 5, 0));
        T("pinvoke.ticks", () => GetTickCount64() > 0);
        T("pinvoke.qpf", () => { long f; return QueryPerformanceFrequency(out f) + " " + (f > 0); });
        T("pinvoke.systemtime", () => { SysTime t; GetSystemTime(out t); return t.Y >= 2024 && t.M >= 1 && t.M <= 12; });
        T("pinvoke.filetime", () => { long ft = 132223104000000000L; SysTime t; FileTimeToSystemTime(ref ft, out t); return t.Y + "-" + t.M + "-" + t.D + " " + t.H + ":" + t.Mi + ":" + t.S + " " + t.DW; });
        T("pinvoke.drives", () => { var b = new char[256]; int n = GetLogicalDriveStringsW(256, b); return n > 0 && b[1] == ':'; });
        T("pinvoke.windir", () => { var sb = new StringBuilder(260); int n = GetWindowsDirectoryW(sb, 260); return n + ":" + sb; });
        T("pinvoke.windir.nosuffix", () => { var sb = new StringBuilder(260); int n = GetWinDirAnsiNoSuffix(sb, 260); return n + ":" + sb; });
        T("pinvoke.shortpath", () => { var sb = new StringBuilder(260); int n = GetShortPathNameW(@"C:\Program Files", sb, 260); return n + ":" + sb; });
        T("pinvoke.fileattr", () => GetFileAttributesW(@"C:\Windows").ToString("X") + " " + GetFileAttributesW(@"C:\nope").ToString("X"));
        T("pinvoke.diskfree", () => { ulong a, t, f; return GetDiskFreeSpaceExW(@"C:\", out a, out t, out f) + " " + (t > 0) + " " + (f <= t); });
        T("pinvoke.registry", () => { IntPtr k; int r = RegOpenKeyExW((IntPtr)unchecked((int)0x80000002), @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", 0, 0x20019, out k); var sb = new StringBuilder(128); int sz = 256, type; int r2 = RegQueryValueExW(k, "ProductName", IntPtr.Zero, out type, sb, ref sz); RegCloseKey(k); return r + " " + r2 + " " + type + " " + sb + " " + sz; });
        T("pinvoke.deviceCaps", () => { var dc = GetDC(IntPtr.Zero); int r = GetDeviceCaps(dc, 88) + GetDeviceCaps(dc, 90) * 1000 + GetDeviceCaps(dc, 12) * 1000000; ReleaseDC(IntPtr.Zero, dc); return r; });
        T("version.info", () => { string f = @"C:\Windows\System32\kernel32.dll"; int h; int n = GetFileVersionInfoSizeW(f, out h); var b = new byte[n]; GetFileVersionInfoW(f, 0, n, b); IntPtr p; int l; bool ok = VerQueryValueW(b, @"\StringFileInfo\040904b0\FileDescription", out p, out l); return n > 0 && ok ? Marshal.PtrToStringUni(p) + " " + l : "fail"; });
        T("bstr.len", () => { IntPtr b = Marshal.StringToBSTR("caf\u00e9\u4e2d"); try { return SysStringLen(b) + " " + Marshal.PtrToStringBSTR(b) + " " + Marshal.ReadInt32(b, -4); } finally { Marshal.FreeBSTR(b); } });
        T("bstr.attr", () => SysStringLenB("caf\u00e9\u4e2d"));
        T("bstr.null", () => SysStringLenB(null));
        T("bstr.embeddednull", () => { IntPtr b = Marshal.StringToBSTR("ab\0cd"); try { return SysStringLen(b) + " " + Marshal.PtrToStringBSTR(b).Length; } finally { Marshal.FreeBSTR(b); } });
        T("marshal.ansi.bytes", () => { IntPtr p = Marshal.StringToHGlobalAnsi("caf\u00e9\u20ac\u4e2d\U0001F600"); try { var b = new byte[12]; Marshal.Copy(p, b, 0, 12); return Hex(b) + " " + Marshal.PtrToStringAnsi(p).Length; } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.ansi.read", () => { IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.Copy(new byte[] { 0x63, 0xE9, 0x80, 0xA4, 0, 0, 0, 0 }, 0, p, 8); var s = Marshal.PtrToStringAnsi(p); return s.Length + ":" + string.Join(",", Array.ConvertAll(s.ToCharArray(), c => ((int)c).ToString("X"))); } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.ansi.len", () => { IntPtr p = Marshal.StringToHGlobalAnsi("hello"); try { return Marshal.PtrToStringAnsi(p, 3) + Marshal.PtrToStringAnsi(IntPtr.Zero); } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.uni", () => { IntPtr p = Marshal.StringToHGlobalUni("a\u4e2d\U0001F600"); try { var b = new byte[10]; Marshal.Copy(p, b, 0, 10); return Hex(b) + " " + Marshal.PtrToStringUni(p, 2).Length; } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.auto", () => { IntPtr p = Marshal.StringToHGlobalAuto("a\u00e9"); try { return Marshal.PtrToStringAuto(p) + Marshal.ReadInt16(p, 2); } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.cotask.ansi", () => { IntPtr p = Marshal.StringToCoTaskMemAnsi("caf\u00e9"); try { return Marshal.ReadByte(p, 3) + " " + Marshal.ReadByte(p, 4); } finally { Marshal.FreeCoTaskMem(p); } });
        T("marshal.cotask.uni", () => { IntPtr p = Marshal.StringToCoTaskMemUni("caf\u00e9"); try { return Marshal.ReadInt16(p, 6) + " " + Marshal.ReadInt16(p, 8); } finally { Marshal.FreeCoTaskMem(p); } });
        T("marshal.securestring", () => { var ss = new System.Security.SecureString(); foreach (char c in "pw\u00e9") ss.AppendChar(c); IntPtr p = Marshal.SecureStringToGlobalAllocUnicode(ss); try { return Marshal.PtrToStringUni(p); } finally { Marshal.ZeroFreeGlobalAllocUnicode(p); } });
        T("marshal.alloc.realloc", () => { IntPtr p = Marshal.AllocHGlobal(4); Marshal.WriteInt32(p, 0x01020304); p = Marshal.ReAllocHGlobal(p, (IntPtr)16); int v = Marshal.ReadInt32(p); Marshal.FreeHGlobal(p); return v.ToString("X"); });
        T("marshal.alloc.zero", () => { IntPtr p = Marshal.AllocHGlobal(0); bool ok = p != IntPtr.Zero; Marshal.FreeHGlobal(p); return ok; });
        T("marshal.copy.types", () => { IntPtr p = Marshal.AllocHGlobal(64); try { Marshal.Copy(new short[] { 1, -2, 3 }, 0, p, 3); Marshal.Copy(new double[] { 1.5, -2.5 }, 0, p + 8, 2); Marshal.Copy(new long[] { 1L << 40 }, 0, p + 24, 1); Marshal.Copy(new char[] { 'a', '\u4e2d' }, 0, p + 32, 2); var b = new byte[36]; Marshal.Copy(p, b, 0, 36); return Hex(b); } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.read.unaligned", () => { IntPtr p = Marshal.AllocHGlobal(16); try { Marshal.WriteInt64(p, 1, 0x1122334455667788); Marshal.WriteInt16(p, 9, -2); return Marshal.ReadInt64(p, 1).ToString("X") + " " + Marshal.ReadInt16(p, 9) + " " + Marshal.ReadInt32(p, 3).ToString("X"); } finally { Marshal.FreeHGlobal(p); } });
        T("marshal.unsafeaddr", () => { var a = new int[] { 1, 2, 3 }; var h = GCHandle.Alloc(a, GCHandleType.Pinned); try { IntPtr p = h.AddrOfPinnedObject(); return Marshal.ReadInt32(Marshal.UnsafeAddrOfPinnedArrayElement(a, 2)) + " " + (Marshal.UnsafeAddrOfPinnedArrayElement(a, 1).ToInt64() - p.ToInt64()); } finally { h.Free(); } });
        T("marshal.gchandle.normal", () => { var o = new object(); var h = GCHandle.Alloc(o); var p = GCHandle.ToIntPtr(h); var back = GCHandle.FromIntPtr(p); bool same = ReferenceEquals(back.Target, o); h.Free(); return same + " " + (p != IntPtr.Zero); });
        T("marshal.gchandle.weak", () => { var h = GCHandle.Alloc(new object(), GCHandleType.Weak); GC.Collect(); GC.WaitForPendingFinalizers(); bool dead = h.Target == null; h.Free(); return dead; });
        T("marshal.gchandle.pinned.nonblittable", () => { var h = GCHandle.Alloc(new string[] { "a" }, GCHandleType.Pinned); h.Free(); return "ok"; });
        T("marshal.gchandle.pinned.string", () => { var h = GCHandle.Alloc("abc", GCHandleType.Pinned); IntPtr p = h.AddrOfPinnedObject(); try { return Marshal.ReadInt16(p, 2); } finally { h.Free(); } });
        T("sizeof.pt", () => Marshal.SizeOf(typeof(Pt)) + " " + Marshal.SizeOf(typeof(Rc)) + " " + Marshal.SizeOf(typeof(Nested)));
        T("sizeof.pack1", () => Marshal.SizeOf(typeof(Pack1)) + " " + Marshal.OffsetOf(typeof(Pack1), "B") + " " + Marshal.OffsetOf(typeof(Pack1), "C") + " " + Marshal.OffsetOf(typeof(Pack1), "D"));
        T("sizeof.pack2", () => Marshal.SizeOf(typeof(Pack2)) + " " + Marshal.OffsetOf(typeof(Pack2), "B") + " " + Marshal.OffsetOf(typeof(Pack2), "C") + " " + Marshal.OffsetOf(typeof(Pack2), "D"));
        T("sizeof.pack4", () => Marshal.SizeOf(typeof(Pack4)) + " " + Marshal.OffsetOf(typeof(Pack4), "B") + " " + Marshal.OffsetOf(typeof(Pack4), "C") + " " + Marshal.OffsetOf(typeof(Pack4), "D"));
        T("sizeof.pack8", () => Marshal.SizeOf(typeof(Pack8)) + " " + Marshal.OffsetOf(typeof(Pack8), "B") + " " + Marshal.OffsetOf(typeof(Pack8), "C") + " " + Marshal.OffsetOf(typeof(Pack8), "D"));
        T("sizeof.default", () => Marshal.SizeOf(typeof(Default)) + " " + Marshal.OffsetOf(typeof(Default), "D") + " " + Marshal.OffsetOf(typeof(Default), "E") + " " + Marshal.OffsetOf(typeof(Default), "F"));
        T("sizeof.ansichar", () => Marshal.SizeOf(typeof(AnsiChar)) + " " + Marshal.SizeOf(typeof(UniChar)));
        T("sizeof.bools", () => Marshal.SizeOf(typeof(Bools)) + " " + Marshal.OffsetOf(typeof(Bools), "B") + " " + Marshal.OffsetOf(typeof(Bools), "C") + " " + Marshal.OffsetOf(typeof(Bools), "D"));
        T("sizeof.arr", () => Marshal.SizeOf(typeof(Arr)) + " " + Marshal.OffsetOf(typeof(Arr), "B") + " " + Marshal.OffsetOf(typeof(Arr), "C"));
        T("sizeof.strs", () => Marshal.SizeOf(typeof(Strs)) + " " + Marshal.OffsetOf(typeof(Strs), "D"));
        T("sizeof.enums", () => Marshal.SizeOf(typeof(Enums)));
        T("sizeof.sized", () => Marshal.SizeOf(typeof(Sized)) + " " + Marshal.SizeOf(typeof(Expl)));
        T("sizeof.object", () => Marshal.SizeOf(typeof(object)));
        T("sizeof.string", () => Marshal.SizeOf(typeof(string)));
        T("sizeof.int.array", () => Marshal.SizeOf(typeof(int[])));
        T("sizeof.bool", () => Marshal.SizeOf(typeof(bool)) + " " + Marshal.SizeOf(typeof(char)) + " " + Marshal.SizeOf(typeof(decimal)) + " " + Marshal.SizeOf(typeof(Guid)) + " " + Marshal.SizeOf(typeof(IntPtr)) + " " + Marshal.SizeOf(typeof(DayOfWeek)));
        T("sizeof.generic", () => Marshal.SizeOf(typeof(KeyValuePair<int, int>)));
        T("sizeof.instance", () => Marshal.SizeOf(new Pt()) + " " + Marshal.SizeOf((object)5L));
        T("offsetof.missing", () => Marshal.OffsetOf(typeof(Pt), "Nope"));
        T("dump.pack1", () => Hex(Dump(new Pack1 { A = 1, B = 0x02020202, C = 0x0303, D = 0x0404040404040404 })));
        T("dump.pack2", () => Hex(Dump(new Pack2 { A = 1, B = 0x02020202, C = 0x0303, D = 0x0404040404040404 })));
        T("dump.pack8", () => Hex(Dump(new Pack8 { A = 1, B = 0x02020202, C = 0x0303, D = 0x0404040404040404 })));
        T("dump.default", () => Hex(Dump(new Default { A = 1, B = 2, C = 3, D = 4, E = true, F = 'x' })));
        T("dump.ansichar", () => Hex(Dump(new AnsiChar { A = '\u00e9', B = 7, C = '\u4e2d' })));
        T("dump.unichar", () => Hex(Dump(new UniChar { A = '\u00e9', B = 7, C = '\u4e2d' })));
        T("dump.bools", () => Hex(Dump(new Bools { A = true, B = true, C = true, D = true })));
        T("dump.arr", () => Hex(Dump(new Arr { A = new[] { 1, 2, 3 }, B = new[] { new Pt { X = 1, Y = 2 } }, C = new byte[] { 9, 8, 7, 6, 5 } })));
        T("dump.strs", () => { var s = new Strs { A = "caf\u00e9", B = "w\u00e9", C = "b\u00e9", D = "0123456789" }; IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Strs))); try { Marshal.StructureToPtr(s, p, false); var back = (Strs)Marshal.PtrToStructure(p, typeof(Strs)); var b = new byte[Marshal.SizeOf(typeof(Strs))]; Marshal.Copy(p, b, 0, b.Length); string r = back.A + "|" + back.B + "|" + back.C + "|" + back.D + "|" + Hex(b).Substring(16 * 0, 0) + b.Length + "|" + Hex(Slice(b, b.Length - 8 * (IntPtr.Size == 8 ? 1 : 1), 8)); Marshal.DestroyStructure(p, typeof(Strs)); return r; } finally { Marshal.FreeHGlobal(p); } });
        T("dump.strs.ptrs", () => { var s = new Strs { A = "abc", B = "def", C = "ghi", D = "jk" }; IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Strs))); try { Marshal.StructureToPtr(s, p, false); return Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(p, 0)) + Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, IntPtr.Size)) + Marshal.PtrToStringBSTR(Marshal.ReadIntPtr(p, 2 * IntPtr.Size)); } finally { Marshal.FreeHGlobal(p); } });
        T("dump.strs.null", () => { var s = new Strs(); IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Strs))); try { Marshal.StructureToPtr(s, p, false); var back = (Strs)Marshal.PtrToStructure(p, typeof(Strs)); return (back.A == null) + " " + (back.B == null) + " " + (back.C == null) + " [" + back.D + "]"; } finally { Marshal.FreeHGlobal(p); } });
        T("dump.enums", () => Hex(Dump(new Enums { A = DayOfWeek.Friday, B = AttributesE.X | AttributesE.Y, C = (IntPtr)5, D = (UIntPtr)6, E = 1.5m, F = new Guid("00112233-4455-6677-8899-aabbccddeeff") })));
        T("dump.expl", () => Hex(Dump(new Expl { A = 1, B = 0x0807060504030201, C = 0x77 })));
        T("dump.nested", () => Hex(Dump(new Nested { A = 1, P = new Pt { X = 2, Y = 3 }, R = new Rc { L = 4, T = 5, R = 6, B = 7 }, Z = 9 })));
        T("dump.sized", () => Hex(Dump(new Sized { A = 0x01020304 })));
        T("dump.shortstr.truncate", () => { var s = new Strs { A = "", B = "", C = "", D = "toolongvalue" }; IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Strs))); try { Marshal.StructureToPtr(s, p, false); var back = (Strs)Marshal.PtrToStructure(p, typeof(Strs)); return "[" + back.D + "]"; } finally { Marshal.FreeHGlobal(p); } });
        T("structure.nonblittable.array", () => { var a = new Arr { A = new[] { 1, 2, 3, 4, 5, 6 }, B = new Pt[0], C = new byte[2] }; IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Arr))); try { Marshal.StructureToPtr(a, p, false); var b = (Arr)Marshal.PtrToStructure(p, typeof(Arr)); return b.A.Length + " " + b.B.Length + " " + b.C.Length + " " + b.A[4] + " " + b.B[0].X; } finally { Marshal.FreeHGlobal(p); } });
        T("structure.ptrtostructure.generic", () => { IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.WriteInt32(p, 0, 7); Marshal.WriteInt32(p, 4, 8); var pt = Marshal.PtrToStructure<Pt>(p); return pt.X + "," + pt.Y; } finally { Marshal.FreeHGlobal(p); } });
        T("structure.ptrtostructure.class", () => { IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.WriteInt32(p, 0, 7); Marshal.WriteInt32(p, 4, 8); var o = new PtClass(); Marshal.PtrToStructure(p, o); return o.X + "," + o.Y; } finally { Marshal.FreeHGlobal(p); } });
        T("structure.ptrtostructure.null", () => Marshal.PtrToStructure(IntPtr.Zero, typeof(Pt)) == null);
        T("structure.ptrtostructure.object.struct", () => { IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.PtrToStructure(p, (object)new Pt()); return "no"; } finally { Marshal.FreeHGlobal(p); } });
        T("structure.nonblittable.arg.class", () => { var o = new PtClass { X = 5, Y = 6 }; IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.StructureToPtr(o, p, false); return Marshal.ReadInt32(p) + "," + Marshal.ReadInt32(p, 4); } finally { Marshal.FreeHGlobal(p); } });
        T("pinvoke.struct.ref.roundtrip", () => { var s = new Rc { L = 1, T = 2, R = 3, B = 4 }; var d = new Rc(); MoveMem(ref d, ref s, (IntPtr)16); return d.L + "," + d.T + "," + d.R + "," + d.B; });
        T("pinvoke.struct.array", () => { var s = new[] { new Pt { X = 1, Y = 2 }, new Pt { X = 3, Y = 4 } }; var d = new Pt[2]; MoveMemArr(d, s, (IntPtr)16); return d[0].X + "," + d[1].Y; });
        T("pinvoke.struct.nested", () => { var s = new Nested { A = 1, P = new Pt { X = 2, Y = 3 }, R = new Rc { L = 4, T = 5, R = 6, B = 7 }, Z = 9 }; Nested d; MoveMemNested(out d, ref s, (IntPtr)Marshal.SizeOf(typeof(Nested))); return d.A + "," + d.P.Y + "," + d.R.B + "," + d.Z; });
        T("pinvoke.fillmem.array", () => { var b = new byte[4]; FillMem(b, (IntPtr)4, 0x7F); return Hex(b); });
        T("pinvoke.sleep", () => { var sw = System.Diagnostics.Stopwatch.StartNew(); SleepMs(30); return sw.ElapsedMilliseconds >= 25; });
        T("pinvoke.zeromem", () => { IntPtr p = Marshal.AllocHGlobal(8); try { Marshal.WriteInt64(p, -1); ZeroMem(p, (IntPtr)4); return Marshal.ReadInt64(p).ToString("X"); } finally { Marshal.FreeHGlobal(p); } });
        T("stringbuilder.capacity", () => { var sb = new StringBuilder(); sb.Append('x', 5); var sb2 = new StringBuilder(3); int n = GetClassNameW(GetDesktopWindow(), sb2, 3); return n + ":" + sb2 + ":" + sb2.Capacity; });
        T("stringbuilder.nullcap0", () => { var sb = new StringBuilder(0); try { return GetClassNameW(GetDesktopWindow(), sb, 0) + ":" + sb.Length; } catch (Exception e) { return e.GetType().Name; } });
        T("pinvoke.out.string", () => { IntPtr e; double d = strtod("1.5", out e); return d; });
        T("pinvoke.unicode.nonbmp", () => wcslen("\U0001F600a"));
        T("pinvoke.wcschr", () => { IntPtr r = wcschr("abcdef", 'd'); return r != IntPtr.Zero; });
    }
    delegate long TickDel();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int AbsDel(int x);
    [StructLayout(LayoutKind.Sequential)] class PtClass { public int X, Y; }
    static byte[] Slice(byte[] b, int o, int n) { var r = new byte[n]; Array.Copy(b, o, r, 0, n); return r; }
}
