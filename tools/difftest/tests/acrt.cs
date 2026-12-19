using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
// Which CRT generates the Framework's 17 digit double strings: _ecvt_s from the CRT loaded by the CLR vs msvcrt.dll, plus a hex dump of that CRT for disassembly on the host (objdump -D -b binary -mi386).
class P {
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr LoadLibrary(string p);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int EcvtS(IntPtr buf, IntPtr size, double v, int count, out int dec, out int sign);
    static string Ecvt(EcvtS f, double v, int count) { IntPtr b = Marshal.AllocHGlobal(64); int dec, sign; f(b, (IntPtr)64, v, count, out dec, out sign); string r = Marshal.PtrToStringAnsi(b) + "e" + dec; Marshal.FreeHGlobal(b); return r; }
    static void Main() {
        string v = (1.0).ToString();
        string crt = null;
        foreach (ProcessModule m in Process.GetCurrentProcess().Modules) { string n = m.ModuleName.ToLowerInvariant(); if (n.StartsWith("ucrtbase_clr") && crt == null) crt = m.FileName; }
        Console.WriteLine("crt\t" + crt);
        string clrdll = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\Framework\v4.0.30319\clr.dll");
        var cb = File.ReadAllText(clrdll, System.Text.Encoding.GetEncoding(28591));
        foreach (var name in new[] { "_ecvt_s", "_fcvt_s", "_gcvt", "_ecvt", "_fcvt", "_gcvt_s", "wcstod", "strtod", "_atodbl", "sprintf_s", "_snprintf", "_cvt", "frexp", "ldexp", "fyl2x" }) { int c = 0, at = 0; for (int i = cb.IndexOf(name, StringComparison.Ordinal); i >= 0; i = cb.IndexOf(name, i + 1, StringComparison.Ordinal)) { c++; if (c == 1) at = i; } Console.WriteLine("clrstr\t" + name + "\t" + c + "\t" + at); }
        if (crt == null) return;
        IntPtr h1 = LoadLibrary(crt), h2 = LoadLibrary("msvcrt.dll");
        var f1 = (EcvtS)Marshal.GetDelegateForFunctionPointer(GetProcAddress(h1, "_ecvt_s"), typeof(EcvtS));
        var f2 = (EcvtS)Marshal.GetDelegateForFunctionPointer(GetProcAddress(h2, "_ecvt_s"), typeof(EcvtS));
        foreach (var x in new[] { Math.Sqrt(2), Math.PI * 4, 1.0 / 9, 0.1, 1.5, 123456.789 })
            Console.WriteLine("ecvt\t" + BitConverter.DoubleToInt64Bits(x).ToString("x") + "\t" + Ecvt(f1, x, 17) + "\t" + Ecvt(f2, x, 17) + "\t" + x.ToString("G17", System.Globalization.CultureInfo.InvariantCulture));
        if (Environment.GetEnvironmentVariable("DODUMP") != null) {
            var bytes = File.ReadAllBytes(clrdll);
            Console.WriteLine("dump\t" + bytes.Length);
            for (int i = 0; i < bytes.Length; i += 64) Console.WriteLine("d" + (i / 64) + "\t" + BitConverter.ToString(bytes, i, Math.Min(64, bytes.Length - i)).Replace("-", ""));
        }
    }
}
