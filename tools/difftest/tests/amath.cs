using System;
using System.Collections.Generic;
using System.Text;
// Math.* results over many arguments, bit exact (x86 Framework calls the CRT or emits x87 instructions: last-digit differences show up in rendering code, e.g. pixel values of charts).
class P {
    static long Bits(double d) { return BitConverter.DoubleToInt64Bits(d); }
    static void Main() {
        var r = new Random(12345);
        var xs = new List<double> { 0, 0.5, 1, 1.5, 2, 2.5, 3, 10, 100, 1e-5, 1e5, 0.1, 0.2, 0.3, 0.7, 2.718281828459045, 3.141592653589793, 1e10, 1e-10, 123.456, 1e15, -0.5, -1, -2, -2.5, -10 };
        for (int i = 0; i < 600; i++) xs.Add((r.NextDouble() - 0.3) * Math.Pow(10, r.Next(-6, 8)));
        for (int i = 0; i < 100; i++) xs.Add(r.Next(1, 64) / 8.0);
        var f1 = new Dictionary<string, Func<double, double>> {
            {"Sin", Math.Sin}, {"Cos", Math.Cos}, {"Tan", Math.Tan}, {"Asin", Math.Asin}, {"Acos", Math.Acos}, {"Atan", Math.Atan}, {"Sinh", Math.Sinh}, {"Cosh", Math.Cosh}, {"Tanh", Math.Tanh},
            {"Exp", Math.Exp}, {"Log", Math.Log}, {"Log10", Math.Log10}, {"Sqrt", Math.Sqrt}, {"Floor", Math.Floor}, {"Ceiling", Math.Ceiling}, {"Round", d => Math.Round(d)}, {"Truncate", d => Math.Truncate(d)}, {"Cbrt", d => Math.Pow(d, 1.0 / 3)},
        };
        foreach (var kv in f1) { var sb = new StringBuilder(); foreach (var x in xs) sb.Append(Bits(kv.Value(x)).ToString("x")).Append(' '); Console.WriteLine(kv.Key + "\t" + Hash(sb.ToString())); Chunks(kv.Key, xs, kv.Value); }
        var ys = new[] { 0.5, 1.5, 2, 3, -1, -2, 0.1, 10, 1.0 / 3, 2.5, 0.25, 7 };
        var sbp = new StringBuilder();
        foreach (var x in xs) foreach (var y in ys) sbp.Append(Bits(Math.Pow(Math.Abs(x), y)).ToString("x")).Append(' ');
        Console.WriteLine("Pow\t" + Hash(sbp.ToString()));
        foreach (var y in ys) { var sb = new StringBuilder(); foreach (var x in xs) sb.Append(Bits(Math.Pow(Math.Abs(x), y)).ToString("x")).Append(' '); Console.WriteLine("Pow.y=" + y + "\t" + Hash(sb.ToString())); }
        var sba = new StringBuilder(); foreach (var x in xs) foreach (var y in ys) sba.Append(Bits(Math.Atan2(x, y)).ToString("x")).Append(' ');
        Console.WriteLine("Atan2\t" + Hash(sba.ToString()));
        var sbl = new StringBuilder(); foreach (var x in xs) foreach (var y in new[] { 2.0, 10.0, 3.0, 1.5 }) sbl.Append(Bits(Math.Log(Math.Abs(x), y)).ToString("x")).Append(' ');
        Console.WriteLine("LogBase\t" + Hash(sbl.ToString()));
        var sbf = new StringBuilder(); foreach (var x in xs) foreach (var y in ys) sbf.Append(Bits(Math.IEEERemainder(x, y)).ToString("x")).Append(' ').Append(Bits(x % y).ToString("x")).Append(' ');
        Console.WriteLine("Rem\t" + Hash(sbf.ToString()));
        var fs = new Dictionary<string, Func<float, float>> { {"fSin", x => (float)Math.Sin(x)}, {"fExp", x => (float)Math.Exp(x)}, {"fPow", x => (float)Math.Pow(Math.Abs(x), 1.7f)}, {"fSqrt", x => (float)Math.Sqrt(Math.Abs(x))}, {"fMul", x => x * 1.1f + x / 3f} };
        foreach (var kv in fs) { var sb = new StringBuilder(); foreach (var x in xs) sb.Append(BitConverter.ToInt32(BitConverter.GetBytes(kv.Value((float)x)), 0).ToString("x")).Append(' '); Console.WriteLine(kv.Key + "\t" + Hash(sb.ToString())); }
        var sbc = new StringBuilder();
        for (int i = 0; i < 400; i++) {
            float a = (float)xs[i % xs.Count], b = (float)xs[(i * 7 + 3) % xs.Count], c = (float)xs[(i * 13 + 5) % xs.Count], d = (float)xs[(i * 31 + 1) % xs.Count];
            float r1 = a * b + c * d, r2 = (a + b) * (c - d) / 3.1f, r3 = a / 3f * b / 7f + c, r4 = (float)((double)a * b * c) + d;
            float acc = 0; for (int j = 0; j < 10; j++) acc += a * 0.1f + b * j;
            byte by = (byte)(int)Math.Min(255, Math.Abs(a * 255f / 7.3f + 0.5f));
            sbc.Append(BitConverter.ToInt32(BitConverter.GetBytes(r1), 0).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes(r2), 0).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes(r3), 0).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes(r4), 0).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes(acc), 0).ToString("x")).Append(' ').Append(by).Append('\n');
            if (i % 50 == 49) { Console.WriteLine("floatchain." + (i / 50) + "\t" + Hash(sbc.ToString())); sbc.Length = 0; }
        }
        var sbu = new StringBuilder(); var rr = new Random(5);
        for (int i = 0; i < 2000; i++) { ulong u = ((ulong)(uint)rr.Next() << 32) | (uint)rr.Next(); if (i % 3 == 0) u |= 0x8000000000000000UL; if (i % 5 == 0) u = (u >> rr.Next(0, 40)) | 1; long sg = (long)u; uint u32 = (uint)u;
            sbu.Append(Bits((double)u).ToString("x")).Append(' ').Append(Bits((double)sg).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes((float)u), 0).ToString("x")).Append(' ').Append(BitConverter.ToInt32(BitConverter.GetBytes((float)sg), 0).ToString("x")).Append(' ').Append(Bits((double)u32).ToString("x")).Append(' ').Append(Bits(Math.Log((double)u)).ToString("x")).Append(' ').Append(Bits(Math.Log((double)u, 2) + (double)(i % 64) / Math.Log(2.0, 2.0)).ToString("x")).Append('\n');
            if (i % 250 == 249) { Console.WriteLine("ulong2dbl." + (i / 250) + "\t" + Hash(sbu.ToString())); sbu.Length = 0; } }
        var sbd = new StringBuilder(); foreach (var x in xs) sbd.Append(((decimal)Math.Round(x, 3)).ToString()).Append(' ').Append(Math.Round(x, 2).ToString("R")).Append(' ').Append(((float)x).ToString("R")).Append(' ');
        Console.WriteLine("RoundFmt\t" + Hash(sbd.ToString()));
    }
    static void Chunks(string n, List<double> xs, Func<double, double> f) {
        for (int c = 0; c * 50 < xs.Count; c++) { var sb = new StringBuilder(); for (int i = c * 50; i < Math.Min(xs.Count, c * 50 + 50); i++) sb.Append(Bits(f(xs[i])).ToString("x")).Append(' '); Console.WriteLine(" " + n + "." + c + "\t" + Hash(sb.ToString())); }
    }
    static string Hash(string s) { using (var m = System.Security.Cryptography.MD5.Create()) return BitConverter.ToString(m.ComputeHash(Encoding.ASCII.GetBytes(s))).Replace("-", "").Substring(0, 12); }
}
