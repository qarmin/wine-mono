using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;
class N { [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "FormatMessageW")] public static extern int FormatMessage(int f, IntPtr s, uint id, int lang, [System.Runtime.InteropServices.Out] System.Text.StringBuilder b, int n, IntPtr[] a); }
class MBR : MarshalByRefObject { public string Name() { return "mbr"; } }
class P {
    static void L(string s) { Console.WriteLine(s); Console.Out.Flush(); }
    static void Main() {
        var d = AppDomain.CreateDomain("dd"); var o = (MBR)d.CreateInstanceAndUnwrap(typeof(P).Assembly.FullName, "MBR"); L(o.Name()); AppDomain.Unload(d); L("unloaded");
        var w = new System.ComponentModel.Win32Exception(2); L("made"); L(w.Message); try { throw new InvalidOperationException("q"); } catch (Exception e) { L("caught " + e.GetType().Name); }
        L("done");
    }
}
