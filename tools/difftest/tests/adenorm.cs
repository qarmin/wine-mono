using System;
using System.Globalization;
class P {
    static void Main() {
        var inv = CultureInfo.InvariantCulture;
        for (long b = 1; b < 3000; b += (b < 40 ? 1 : 37)) {
            double d = BitConverter.Int64BitsToDouble(b);
            string r = d.ToString("R", inv), g15 = d.ToString("G15", inv), e16 = d.ToString("E16", inv);
            double p15 = double.Parse(g15, inv), p17 = double.Parse(e16, inv);
            Console.WriteLine("den." + b + "\t" + r + "," + g15 + "," + BitConverter.DoubleToInt64Bits(p15) + "," + BitConverter.DoubleToInt64Bits(p17) + "," + d.ToString(inv) + "," + ((float)d).ToString("R", inv));
        }
        foreach (long b in new long[] { 0x000FFFFFFFFFFFFFL, 0x0008000000000000L, 0x0000123456789ABCL, 0x0010000000000000L, 0x0010000000000001L }) {
            double d = BitConverter.Int64BitsToDouble(b);
            string g15 = d.ToString("G15", inv);
            Console.WriteLine("den2." + b + "\t" + d.ToString("R", inv) + "," + g15 + "," + BitConverter.DoubleToInt64Bits(double.Parse(g15, inv)));
        }
    }
}
