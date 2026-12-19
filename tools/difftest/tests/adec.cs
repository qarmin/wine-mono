using System;
using System.Globalization;
using System.Text;
// System.Decimal arithmetic/rounding/conversion over seeded random operands (wine bug 57888: x2 * x1 differed from x1 * x2 on Mono).
class P {
    static Random r = new Random(4711);
    static decimal Rnd() {
        int words = r.Next(0, 4);
        int lo = words >= 1 ? r.Next() * 2 + r.Next(2) : r.Next(0, 100), mid = words >= 2 ? r.Next() * 2 + r.Next(2) : 0, hi = words >= 3 ? r.Next() * 2 + r.Next(2) : 0;
        if (r.Next(4) == 0) { lo = r.Next(1, 1000); mid = 0; hi = 0; }
        return new decimal(lo, mid, hi, r.Next(2) == 0, (byte)r.Next(0, 29));
    }
    static string S(object o) { return o is decimal ? ((decimal)o).ToString(CultureInfo.InvariantCulture) : Convert.ToString(o, CultureInfo.InvariantCulture); }
    static void T(string id, Func<object> f) {
        string s;
        try { s = S(f()); } catch (Exception e) { s = "EXC " + e.GetType().Name; }
        Console.WriteLine(id + "\t" + s);
    }
    static void Main() {
        var ops = new System.Collections.Generic.Dictionary<string, Func<decimal, decimal, object>> {
            {"add", (a, b) => a + b}, {"sub", (a, b) => a - b}, {"mul", (a, b) => a * b}, {"div", (a, b) => a / b}, {"rem", (a, b) => a % b},
            {"cmp", (a, b) => decimal.Compare(a, b)}, {"max", (a, b) => Math.Max(a, b)}, {"floor", (a, b) => decimal.Floor(a)}, {"trunc", (a, b) => decimal.Truncate(a)},
            {"round0", (a, b) => decimal.Round(a)}, {"round2", (a, b) => decimal.Round(a, 2)}, {"roundaw", (a, b) => decimal.Round(a, 3, MidpointRounding.AwayFromZero)},
            {"neg", (a, b) => -a}, {"toint", (a, b) => (int)a}, {"tolong", (a, b) => (long)a}, {"todouble", (a, b) => ((double)a).ToString("R", CultureInfo.InvariantCulture)},
            {"tofloat", (a, b) => ((float)a).ToString("R", CultureInfo.InvariantCulture)}, {"hash", (a, b) => a.GetHashCode()}, {"bits", (a, b) => string.Join(",", decimal.GetBits(a))},
            {"ceil", (a, b) => decimal.Ceiling(a)}, {"fmtN", (a, b) => a.ToString("N3", CultureInfo.InvariantCulture)}, {"fmtE", (a, b) => a.ToString("E5", CultureInfo.InvariantCulture)},
            {"parse", (a, b) => decimal.Parse(a.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)}, {"mulself", (a, b) => a * a}, {"muladd", (a, b) => a * b + a},
            {"divmul", (a, b) => a / b * b}, {"inc", (a, b) => a + 1}, {"half", (a, b) => a * 0.5m}, {"x1.5", (a, b) => a * 1.5m}, {"sqrtish", (a, b) => (decimal)Math.Sqrt((double)Math.Abs(a))},
        };
        for (int i = 0; i < 1500; i++) {
            decimal a = Rnd(), b = Rnd();
            foreach (var kv in ops) { var op = kv.Value; T(kv.Key + "." + i + " " + a + " " + b, () => op(a, b)); }
        }
        T("bug57888.a", () => { decimal x1 = 100m / 3m, x2 = 1.5m; return x1 * x2 + " " + x2 * x1; });
        T("tostr.double", () => (decimal)0.1 + " " + (decimal)1e-5 + " " + (decimal)123456789.123456789 + " " + (decimal)1e28 + " " + (decimal)double.Epsilon);
        T("ctor.double.big", () => new decimal(7.9228162514264337593543950335e28));
        T("ctor.double.over", () => new decimal(8e28));
    }
}
