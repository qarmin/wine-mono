using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;
class MBR : MarshalByRefObject { public string Name() { return "mbr"; } }
class P {
    static void L(string s) { Console.WriteLine(s); Console.Out.Flush(); }
    static void Main() {
        var d = AppDomain.CreateDomain("dd"); var o = (MBR)d.CreateInstanceAndUnwrap(typeof(P).Assembly.FullName, "MBR"); L(o.Name()); AppDomain.Unload(d); L("unloaded");
        foreach (var s in new[] { "1.2.3.999", "abc", "a.b", "localhost", "x" }) { L("parse " + s); try { IPAddress.Parse(s); } catch (Exception e) { L("caught " + e.GetType().Name); } }
        L("done");
    }
}
