using System;
using System.IO;
using System.Runtime.InteropServices;

// Probe (not compared): copies the machine.config and web.config of the running CLR next to the output so the Framework's files can be diffed against Mono's.
class P {
    static void Main() {
        string dir = RuntimeEnvironment.GetRuntimeDirectory();
        string cfg = Path.Combine(dir, "Config");
        Console.WriteLine("dir\t" + dir);
        foreach (var name in new[] { "machine.config", "web.config", "web_hightrust.config", "web_lowtrust.config" }) {
            var p = Path.Combine(cfg, name);
            if (File.Exists(p)) { File.Copy(p, "cfg_" + name, true); Console.WriteLine(name + "\t" + new FileInfo(p).Length); }
            else Console.WriteLine(name + "\tmissing");
        }
        Console.WriteLine("machineconfig\t" + System.Runtime.InteropServices.RuntimeEnvironment.SystemConfigurationFile);
    }
}
