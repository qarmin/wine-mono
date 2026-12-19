using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Scratch probe, not compared by compare.py.
static class P {
    static void Main() {
        var swf = typeof(Button).Assembly;
        foreach (var t in swf.GetTypes().Where(t => t.Namespace == "System.Drawing.Design")) Console.WriteLine("SWF defines " + t.FullName);
        var sd = typeof(Color).Assembly;
        foreach (var t in sd.GetTypes().Where(t => t.Namespace == "System.Drawing.Design")) Console.WriteLine("SD defines " + t.FullName);
        foreach (var r in swf.GetReferencedAssemblies()) Console.WriteLine("SWF refs " + r);
        var pd = swf.GetType("System.Windows.Forms.PropertyGridInternal.GridEntry");
        var p = pd.GetProperty("UITypeEditor", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Console.WriteLine("prop type " + p.PropertyType.AssemblyQualifiedName);
        Console.WriteLine("uite type " + typeof(UITypeEditor).AssemblyQualifiedName);
    }
}
