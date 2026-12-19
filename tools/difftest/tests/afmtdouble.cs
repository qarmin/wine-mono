using System;
using System.Globalization;
using System.Text;
// 17 digit double/float formatting (R, G17, G16, E16, F20) of many values: the Framework generates digits with its own CRT (x87 based, can be one unit off in the last digit), Mono uses the host _ecvt_s.
class P {
    static void Main() {
        var r = new Random(99);
        var vals = new System.Collections.Generic.List<double>();
        for (int i = 1; i <= 60; i++) { vals.Add(Math.Sqrt(i)); vals.Add(i / 7.0); vals.Add(i * 0.1); vals.Add(Math.PI * i); vals.Add(1.0 / i); vals.Add(Math.Exp(i / 10.0)); }
        for (int i = 0; i < 400; i++) vals.Add(BitConverter.Int64BitsToDouble((long)(r.NextDouble() * long.MaxValue)));
        for (int i = 0; i < 400; i++) vals.Add((r.NextDouble() - 0.5) * Math.Pow(10, r.Next(-12, 14)));
        int n = 0;
        foreach (var v in vals) {
            if (double.IsNaN(v) || double.IsInfinity(v)) continue;
            Console.WriteLine((n++) + "\t" + BitConverter.DoubleToInt64Bits(v).ToString("x") + "\t" + v.ToString("R", CultureInfo.InvariantCulture) + "\t" + v.ToString("G17", CultureInfo.InvariantCulture) + "\t" + v.ToString("G16", CultureInfo.InvariantCulture) + "\t" + v.ToString("E16", CultureInfo.InvariantCulture) + "\t" + v.ToString("F20", CultureInfo.InvariantCulture) + "\t" + ((float)v).ToString("R", CultureInfo.InvariantCulture) + "\t" + ((float)v).ToString("G9", CultureInfo.InvariantCulture));
        }
    }
}
