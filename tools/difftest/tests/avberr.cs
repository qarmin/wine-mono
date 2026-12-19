using System;
using System.IO;
using System.Text;
using Microsoft.VisualBasic;

// Probe: Conversion.ErrorToString text of every VB error number (input of tools/difftest/gen-vb-errors.py).
class P {
    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        for (int n = 1; n < 65535; n++) {
            string text;
            try { text = Conversion.ErrorToString(n); } catch (Exception e) { text = "THROW " + e.GetType().Name; }
            Console.WriteLine(n + "\t" + text.Replace("\r", "").Replace("\n", "\\n"));
        }
    }
}
