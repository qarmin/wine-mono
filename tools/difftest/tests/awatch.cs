using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
// FileSystemWatcher event delivery (waits up to 3 s per step).
class P {
    static void Main() {
        string root = Path.Combine(Directory.GetCurrentDirectory(), "aw_" + Guid.NewGuid().ToString("N").Substring(0, 6));
        Directory.CreateDirectory(root);
        var ev = new List<string>();
        var w = new FileSystemWatcher(root);
        w.IncludeSubdirectories = true;
        w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size;
        w.Created += (s, e) => { lock (ev) ev.Add("C:" + e.Name + ":" + e.ChangeType); };
        w.Changed += (s, e) => { lock (ev) ev.Add("M:" + e.Name); };
        w.Deleted += (s, e) => { lock (ev) ev.Add("D:" + e.Name); };
        w.Renamed += (s, e) => { lock (ev) ev.Add("R:" + e.OldName + ">" + e.Name); };
        w.Error += (s, e) => { lock (ev) ev.Add("E:" + e.GetException().GetType().Name); };
        w.EnableRaisingEvents = true;
        Action<string, Action> step = (name, act) => {
            lock (ev) ev.Clear();
            act();
            for (int i = 0; i < 30; i++) { Thread.Sleep(100); lock (ev) if (ev.Count > 0) break; }
            Thread.Sleep(400);
            string r; lock (ev) r = string.Join("|", ev.Distinct().OrderBy(x => x, StringComparer.Ordinal));
            Console.WriteLine(name + "\t" + r);
        };
        string a = Path.Combine(root, "a.txt");
        step("create", () => File.WriteAllText(a, "x"));
        step("append", () => File.AppendAllText(a, "yy"));
        step("rename", () => File.Move(a, a + "2"));
        step("delete", () => File.Delete(a + "2"));
        step("mkdir", () => Directory.CreateDirectory(Path.Combine(root, "sub")));
        step("subfile", () => File.WriteAllText(Path.Combine(root, "sub", "b.txt"), "x"));
        step("rmdir", () => Directory.Delete(Path.Combine(root, "sub"), true));
        step("attrib", () => { File.WriteAllText(a, "x"); Thread.Sleep(1500); lock (ev) ev.Clear(); File.SetAttributes(a, FileAttributes.Hidden); File.SetAttributes(a, FileAttributes.Normal); });
        w.EnableRaisingEvents = false;
        step("disabled", () => File.WriteAllText(Path.Combine(root, "c.txt"), "x"));
        w.Filter = "*.log"; w.EnableRaisingEvents = true;
        step("filter.no", () => File.WriteAllText(Path.Combine(root, "d.txt"), "x"));
        step("filter.yes", () => File.WriteAllText(Path.Combine(root, "d.log"), "x"));
        w.Dispose();
        try { Directory.Delete(root, true); } catch { }
    }
}
