using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
// File system semantics: enumeration order and wildcard quirks, encodings with BOMs, sharing/mode exceptions (type, HResult, message), path edge cases.
class P {
    static string Root;
    static string Clean(string s) { return s == null ? "null" : s.Replace(Root, "<D>").Replace(Path.GetFileName(Root), "<R>").Replace("\r", "\\r").Replace("\n", "\\n"); }
    static void T(string id, Func<object> f) {
        string s;
        try { var o = f(); s = o is System.Collections.IEnumerable && !(o is string) ? string.Join("|", ((System.Collections.IEnumerable)o).Cast<object>().Select(x => Clean(Convert.ToString(x)))) : Clean(Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture)); }
        catch (Exception e) { s = "EXC " + e.GetType().Name + " hr=" + e.HResult.ToString("x") + " " + Clean(e.Message); }
        Console.WriteLine(id + "\t" + s);
        Console.Out.Flush();
    }
    static void T(string id, Action f) { T(id, () => { f(); return "ok"; }); }
    static string Dir(string n, params string[] files) {
        string d = Path.Combine(Root, n); Directory.CreateDirectory(d);
        foreach (var f in files) { string p = Path.Combine(d, f); if (f.EndsWith("/")) Directory.CreateDirectory(p); else { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, f); } }
        return d;
    }
    static IEnumerable<string> Names(IEnumerable<string> e, string d) { return e.Select(x => x.Substring(d.Length)); }
    static void Main() {
        Root = Path.Combine(Directory.GetCurrentDirectory(), "afs_" + Guid.NewGuid().ToString("N").Substring(0, 6));
        Directory.CreateDirectory(Root);
        var mixed = new[] { "b", "B", "a", "A", "\u00e4", "\u00e9", "_x", "1", "10", "2", "a b", "a.b", ".hidden", "x.txt", "x.TXT", "x.txt.bak", "Z", "z1", "\u4e2d", "~tmp", "a-b", "a_b", "a,b", "a;b", "a=b", "a+b", "[x]", "(y)", "#h", "@at", "&and", "%pc", "$d", "!ex", "\u00df", "ss", "\u0131", "i", "I", "\u0130" };
        string dm = Dir("mixed", mixed);
        T("enum.files", () => Names(Directory.GetFiles(dm), dm));
        T("enum.dirs.files", () => Names(Directory.GetFileSystemEntries(dm), dm));
        T("enum.enumerate", () => Names(Directory.EnumerateFiles(dm), dm));
        T("enum.info", () => new DirectoryInfo(dm).GetFileSystemInfos().Select(x => x.Name));
        T("enum.sorted.ordinal", () => Directory.GetFiles(dm).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal));
        string dp = Dir("pat", "a.htm", "a.html", "a.htmx", "b.txt", "b.txt~", "abc", "abcd", "ab", "a.b.c", "noext", "ends.", "x.y", "long filename here.text", "LONGFI~1.TXT", "UPPER.TXT", "lower.txt");
        foreach (var pat in new[] { "*", "*.*", "*.", "a*", "a?", "a??", "?", "*.htm", "*.ht", "*.html", "*.h*", "*.t?t", "*.tx", "*.txt", "*.TXT", "a.*", "?.*", "*c", "*bc*", "ab?", "a?c", "*~1*", "*.?", "*.??", "*.???", "*.????", "long*", "*here*", "UPPER.*", "lower.TXT", "a.b.*", "*.b.c", "*.c", "**", "*.*.*", "a*.*", "ends.*", "noext.", "noext.*", "*..", "<", "a>", "\"a\"", "?*", "*?" }) {
            string pp = pat;
            T("pat." + pat, () => Names(Directory.GetFiles(dp, pp), dp));
            T("pat.dir." + pat, () => Names(Directory.GetFileSystemEntries(dp, pp), dp));
        }
        T("pat.recursive", () => { string d = Dir("rec", "a.txt", "s1/b.txt", "s1/s2/c.txt", "s1/s2/d.TXT", "s3/e.txt", "s3/"); return Names(Directory.GetFiles(d, "*.txt", SearchOption.AllDirectories), d); });
        T("pat.recursive.dirs", () => { string d = Path.Combine(Root, "rec"); return Names(Directory.GetDirectories(d, "*", SearchOption.AllDirectories), d); });
        T("pat.dotdot", () => Directory.GetFiles(dp, "..\\*"));
        T("pat.pathinpattern", () => Directory.GetFiles(dp, "x\\*.txt"));
        T("pat.nulpattern", () => Directory.GetFiles(dp, (string)null));
        T("pat.empty", () => Names(Directory.GetFiles(dp, ""), dp));
        T("pat.nodir", () => Directory.GetFiles(Path.Combine(Root, "nonexistent")));
        T("pat.onfile", () => Directory.GetFiles(Path.Combine(dp, "abc")));
        T("pat.nulpath", () => Directory.GetFiles(null));
        T("pat.emptypath", () => Directory.GetFiles(""));
        T("pat.badchars", () => Directory.GetFiles(dp + "\\a|b"));

        string de = Dir("enc");
        var encs = new Dictionary<string, Encoding> { { "utf8", new UTF8Encoding(true) }, { "utf8nobom", new UTF8Encoding(false) }, { "utf16le", Encoding.Unicode }, { "utf16be", Encoding.BigEndianUnicode }, { "utf32", Encoding.UTF32 }, { "utf32be", new UTF32Encoding(true, true) }, { "ascii", Encoding.ASCII }, { "latin1", Encoding.GetEncoding(28591) }, { "cp1252", Encoding.GetEncoding(1252) }, { "cp852", Encoding.GetEncoding(852) } };
        string text = "Zażółć gęślą jaźń \u00e9\u00e0 \u4e2d\u6587 \U0001F600 x";
        foreach (var kv in encs) {
            var en = kv.Value; string nm = kv.Key; string p = Path.Combine(de, nm + ".txt");
            File.WriteAllText(p, text, en);
            T("enc.write." + nm, () => BitConverter.ToString(File.ReadAllBytes(p)));
            T("enc.read.default." + nm, () => File.ReadAllText(p));
            T("enc.read.utf8." + nm, () => File.ReadAllText(p, Encoding.UTF8));
            T("enc.read.explicit." + nm, () => File.ReadAllText(p, en));
            T("enc.sr.detect." + nm, () => { using (var sr = new StreamReader(p, Encoding.Default, true)) { var s = sr.ReadToEnd(); return sr.CurrentEncoding.WebName + " " + s; } });
            T("enc.sr.nodetect." + nm, () => { using (var sr = new StreamReader(p, Encoding.ASCII, false)) return sr.ReadToEnd(); });
            T("enc.readlines." + nm, () => File.ReadAllLines(p, en).Length);
        }
        T("enc.bom.only", () => { string p = Path.Combine(de, "bomonly"); File.WriteAllBytes(p, new byte[] { 0xEF, 0xBB, 0xBF }); return File.ReadAllText(p).Length + " " + new StreamReader(p).CurrentEncoding.WebName; });
        T("enc.partial.bom", () => { string p = Path.Combine(de, "pbom"); File.WriteAllBytes(p, new byte[] { 0xEF, 0xBB }); return File.ReadAllText(p).Length; });
        T("enc.invalid.utf8", () => { string p = Path.Combine(de, "inv"); File.WriteAllBytes(p, new byte[] { 0x61, 0xFF, 0xC3, 0x28, 0xE2, 0x82, 0x62 }); return string.Join(",", File.ReadAllText(p).Select(c => ((int)c).ToString("x"))); });
        T("enc.fe.bom", () => { string p = Path.Combine(de, "febom"); File.WriteAllBytes(p, new byte[] { 0xFF, 0xFE, 0x61, 0x00 }); return File.ReadAllText(p) + new StreamReader(p).CurrentEncoding.WebName; });
        T("enc.ff.fe.00.00", () => { string p = Path.Combine(de, "u32"); File.WriteAllBytes(p, new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x61, 0x00, 0x00, 0x00 }); return File.ReadAllText(p) + " " + new StreamReader(p).CurrentEncoding.WebName; });
        T("enc.utf7", () => { string p = Path.Combine(de, "u7"); File.WriteAllText(p, "a+b \u00e9", Encoding.UTF7); return BitConverter.ToString(File.ReadAllBytes(p)); });
        T("enc.append.bom", () => { string p = Path.Combine(de, "app"); File.WriteAllText(p, "a", Encoding.UTF8); File.AppendAllText(p, "b", Encoding.UTF8); return BitConverter.ToString(File.ReadAllBytes(p)); });
        T("enc.streamwriter.append", () => { string p = Path.Combine(de, "app2"); using (var w = new StreamWriter(p, false, Encoding.UTF8)) w.Write("a"); using (var w = new StreamWriter(p, true, Encoding.UTF8)) w.Write("b"); return BitConverter.ToString(File.ReadAllBytes(p)); });
        T("enc.streamwriter.append.empty", () => { string p = Path.Combine(de, "app3"); using (var w = new StreamWriter(p, true, Encoding.UTF8)) { } return new FileInfo(p).Length; });
        T("enc.streamwriter.noflush", () => { string p = Path.Combine(de, "app4"); var w = new StreamWriter(p); w.Write("abc"); long l = new FileInfo(p).Length; w.Dispose(); return l; });
        T("enc.writealllines", () => { string p = Path.Combine(de, "wl"); File.WriteAllLines(p, new[] { "a", "b", "" }); return BitConverter.ToString(File.ReadAllBytes(p)); });
        T("enc.readalllines.endings", () => { string p = Path.Combine(de, "rl"); File.WriteAllText(p, "a\rb\nc\r\nd\n\re\r\n\r\nf"); return string.Join("|", File.ReadAllLines(p)); });
        T("enc.readline.trailing", () => { string p = Path.Combine(de, "rt"); File.WriteAllText(p, "a\n"); return File.ReadAllLines(p).Length + " " + File.ReadLines(p).Count(); });
        T("enc.readlines.lazy", () => { string p = Path.Combine(de, "lazy"); File.WriteAllText(p, "a\nb"); var e = File.ReadLines(p); File.WriteAllText(p, "x\ny\nz"); return string.Join(",", e); });
        T("enc.newline", () => Environment.NewLine.Length);
        T("enc.default.cp", () => Encoding.Default.WebName + " " + Encoding.Default.CodePage);

        string dx = Dir("modes");
        string fx = Path.Combine(dx, "f.bin");
        T("mode.create", () => { using (var f = new FileStream(fx, FileMode.Create)) f.WriteByte(1); return new FileInfo(fx).Length; });
        T("mode.createnew.exists", () => new FileStream(fx, FileMode.CreateNew));
        T("mode.open.missing", () => new FileStream(Path.Combine(dx, "none"), FileMode.Open));
        T("mode.opennew", () => { using (var f = new FileStream(Path.Combine(dx, "on"), FileMode.OpenOrCreate)) return f.Length; });
        T("mode.truncate.missing", () => new FileStream(Path.Combine(dx, "tr"), FileMode.Truncate));
        T("mode.append.read", () => new FileStream(fx, FileMode.Append, FileAccess.Read));
        T("mode.append.rw", () => new FileStream(fx, FileMode.Append, FileAccess.ReadWrite));
        T("mode.append.seek", () => { using (var f = new FileStream(fx, FileMode.Append)) { f.Seek(0, SeekOrigin.Begin); return 1; } });
        T("mode.append.pos", () => { using (var f = new FileStream(fx, FileMode.Append)) return f.Position; });
        T("mode.readonly.write", () => { using (var f = new FileStream(fx, FileMode.Open, FileAccess.Read)) { f.WriteByte(1); return 1; } });
        T("mode.writeonly.read", () => { using (var f = new FileStream(fx, FileMode.Open, FileAccess.Write)) return f.ReadByte(); });
        T("mode.share.none", () => { using (var a = new FileStream(fx, FileMode.Open, FileAccess.Read, FileShare.None)) { using (var b = new FileStream(fx, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return 1; } });
        T("mode.share.read.write", () => { using (var a = new FileStream(fx, FileMode.Open, FileAccess.Read, FileShare.Read)) { using (var b = new FileStream(fx, FileMode.Open, FileAccess.Write, FileShare.Read)) return 1; } });
        T("mode.share.readwrite.ok", () => { using (var a = new FileStream(fx, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite)) { using (var b = new FileStream(fx, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return 1; } });
        T("mode.delete.open", () => { using (var a = new FileStream(fx, FileMode.Open, FileAccess.Read, FileShare.Read)) { File.Delete(fx); return 1; } });
        T("mode.delete.share", () => { string p = Path.Combine(dx, "ds"); File.WriteAllText(p, "x"); using (var a = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Delete | FileShare.ReadWrite)) { File.Delete(p); return File.Exists(p) + " " + a.ReadByte(); } });
        T("mode.readalltext.locked", () => { string p = Path.Combine(dx, "lk"); File.WriteAllText(p, "x"); using (var a = new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return File.ReadAllText(p); });
        T("mode.copy.locked", () => { string p = Path.Combine(dx, "lk"); using (var a = new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { File.Copy(p, p + "2", true); return 1; } });
        T("mode.move.locked", () => { string p = Path.Combine(dx, "lk"); using (var a = new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.Read)) { File.Move(p, p + "3"); return 1; } });
        T("mode.fileinfo.locked", () => { string p = Path.Combine(dx, "lk"); using (var a = new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return new FileInfo(p).Length + " " + new FileInfo(p).Exists; });
        T("mode.directory.asfile", () => new FileStream(dx, FileMode.Open));
        T("mode.file.asdir", () => Directory.CreateDirectory(Path.Combine(dp, "abc")));
        T("mode.createdir.exists", () => Directory.CreateDirectory(dx).Name);
        T("mode.createdir.nested", () => Directory.CreateDirectory(Path.Combine(dx, "n1", "n2", "n3")).FullName);
        T("mode.createdir.empty", () => Directory.CreateDirectory(""));
        T("mode.createdir.null", () => Directory.CreateDirectory(null));
        T("mode.createdir.trailing", () => Directory.CreateDirectory(Path.Combine(dx, "tr1") + "\\").Name);
        T("mode.createdir.dots", () => Directory.CreateDirectory(Path.Combine(dx, "dots...")).Name);
        T("mode.createdir.space", () => Directory.CreateDirectory(Path.Combine(dx, "sp ")).Name);
        T("mode.createdir.reserved", () => Directory.CreateDirectory(Path.Combine(dx, "con")).Name);
        T("mode.file.reserved", () => File.WriteAllText(Path.Combine(dx, "nul"), "x"));
        T("mode.file.reserved.exists", () => File.Exists(Path.Combine(dx, "nul")) + " " + File.Exists(Path.Combine(dx, "con.txt")) + " " + File.Exists("NUL") + " " + Directory.Exists("NUL"));
        T("mode.file.colon", () => File.WriteAllText(Path.Combine(dx, "a:b"), "x"));
        T("mode.file.ads", () => { string p = Path.Combine(dx, "ads.txt"); File.WriteAllText(p, "main"); File.WriteAllText(p + ":s1", "stream"); return File.ReadAllText(p) + " " + File.ReadAllText(p + ":s1") + " " + new FileInfo(p).Length; });
        T("mode.file.question", () => File.WriteAllText(Path.Combine(dx, "a?b"), "x"));
        T("mode.file.wildcardexists", () => File.Exists(Path.Combine(dx, "*")));
        T("mode.file.pipe", () => File.ReadAllText(Path.Combine(dx, "a|b")));
        T("mode.file.trailingslash", () => File.Exists(fx + "\\") + " " + File.Exists(dp + "\\abc\\") + " " + Directory.Exists(dp + "\\"));
        T("mode.file.trailingdot", () => { string p = Path.Combine(dx, "td"); File.WriteAllText(p, "x"); return File.Exists(p + ".") + " " + File.Exists(p + " ") + " " + File.ReadAllText(p + "."); });
        T("mode.file.long", () => { var d = Path.Combine(dx, new string('d', 100), new string('e', 100), new string('f', 100)); Directory.CreateDirectory(d); return d.Length; });
        T("mode.file.long.write", () => { var d = Path.Combine(dx, new string('d', 100), new string('e', 100), new string('f', 100)); File.WriteAllText(Path.Combine(d, new string('g', 50) + ".txt"), "x"); return File.Exists(Path.Combine(d, new string('g', 50) + ".txt")); });
        T("mode.file.longname", () => File.WriteAllText(Path.Combine(dx, new string('n', 300)), "x"));
        T("mode.file.prefix", () => { string p = @"\\?\" + Path.Combine(dx, "prefixed.txt"); File.WriteAllText(p, "x"); return File.Exists(p) + " " + File.ReadAllText(p) + " " + Path.GetFileName(p); });
        T("mode.file.prefix.relative", () => File.Exists(@"\\?\nodrive"));
        T("mode.delete.missing", () => { File.Delete(Path.Combine(dx, "absent")); return 1; });
        T("mode.delete.missingdir", () => { File.Delete(Path.Combine(dx, "absentdir", "f")); return 1; });
        T("mode.deletedir.nonempty", () => Directory.Delete(dx));
        T("mode.deletedir.missing", () => Directory.Delete(Path.Combine(dx, "gone")));
        T("mode.deletedir.file", () => Directory.Delete(Path.Combine(dp, "abc")));
        T("mode.delete.readonly", () => { string p = Path.Combine(dx, "ro"); File.WriteAllText(p, "x"); File.SetAttributes(p, FileAttributes.ReadOnly); try { File.Delete(p); return 1; } finally { File.SetAttributes(p, FileAttributes.Normal); } });
        T("mode.write.readonly", () => { string p = Path.Combine(dx, "ro2"); File.WriteAllText(p, "x"); File.SetAttributes(p, FileAttributes.ReadOnly); try { File.WriteAllText(p, "y"); return 1; } finally { File.SetAttributes(p, FileAttributes.Normal); } });
        T("mode.copy.exists", () => File.Copy(Path.Combine(dp, "abc"), Path.Combine(dp, "abcd")));
        T("mode.copy.overwrite.readonly", () => { string p = Path.Combine(dx, "ro3"); File.WriteAllText(p, "x"); File.SetAttributes(p, FileAttributes.ReadOnly); try { File.Copy(Path.Combine(dp, "abc"), p, true); return 1; } finally { File.SetAttributes(p, FileAttributes.Normal); } });
        T("mode.copy.src.missing", () => File.Copy(Path.Combine(dx, "zzz"), Path.Combine(dx, "yyy")));
        T("mode.copy.attr", () => { string p = Path.Combine(dx, "cpa"); File.WriteAllText(p, "x"); File.SetAttributes(p, FileAttributes.ReadOnly | FileAttributes.Hidden); File.Copy(p, p + "c"); var a = File.GetAttributes(p + "c"); File.SetAttributes(p, FileAttributes.Normal); File.SetAttributes(p + "c", FileAttributes.Normal); return a; });
        T("mode.copy.time", () => { string p = Path.Combine(dx, "cpt"); File.WriteAllText(p, "x"); File.SetLastWriteTimeUtc(p, new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc)); File.Copy(p, p + "c"); return File.GetLastWriteTimeUtc(p + "c").ToString("o"); });
        T("mode.move.exists", () => File.Move(Path.Combine(dp, "abc"), Path.Combine(dp, "abcd")));
        T("mode.move.missing", () => File.Move(Path.Combine(dx, "zzz"), Path.Combine(dx, "yyy")));
        T("mode.move.samefile", () => { string p = Path.Combine(dx, "mv"); File.WriteAllText(p, "x"); File.Move(p, p); return File.Exists(p); });
        T("mode.move.case", () => { string p = Path.Combine(dx, "mvcase"); File.WriteAllText(p, "x"); File.Move(p, Path.Combine(dx, "MVCASE")); return Directory.GetFiles(dx, "mvcase").Select(Path.GetFileName).Single(); });
        T("mode.movedir.into", () => { string a = Dir("md1", "f"); Directory.Move(a, Path.Combine(a, "sub")); return 1; });
        T("mode.movedir.exists", () => { string a = Dir("md2", "f"), b = Dir("md3"); Directory.Move(a, b); return 1; });
        T("mode.movedir.volume", () => Directory.Move(Path.Combine(Root, "md2"), Path.Combine(Root, "md4")));
        T("mode.replace", () => { string a = Path.Combine(dx, "ra"), b = Path.Combine(dx, "rb"); File.WriteAllText(a, "A"); File.WriteAllText(b, "B"); File.Replace(a, b, Path.Combine(dx, "rbak")); return File.ReadAllText(b) + File.ReadAllText(Path.Combine(dx, "rbak")) + File.Exists(a); });
        T("mode.filestream.seek.neg", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { f.Seek(-1, SeekOrigin.Begin); return 1; } });
        T("mode.filestream.seek.beyond", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { f.Seek(10, SeekOrigin.Begin); f.WriteByte(1); return f.Length; } });
        T("mode.filestream.setlength", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { f.SetLength(100); f.Position = 200; return f.Length + " " + f.ReadByte() + " " + f.Position; } });
        T("mode.filestream.setlength.neg", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { f.SetLength(-1); return 1; } });
        T("mode.filestream.position.neg", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { f.Position = -1; return 1; } });
        T("mode.filestream.read.neg", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) return f.Read(new byte[4], 0, -1); });
        T("mode.filestream.read.over", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) return f.Read(new byte[4], 2, 4); });
        T("mode.filestream.disposed", () => { var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create); f.Dispose(); return f.Length; });
        T("mode.filestream.disposed.canread", () => { var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create); f.Dispose(); return f.CanRead + " " + f.CanWrite + " " + f.CanSeek; });
        T("mode.filestream.name", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) return f.Name + " " + f.IsAsync + " " + f.CanTimeout + " " + f.SafeFileHandle.IsInvalid; });
        T("mode.filestream.relative", () => { using (var f = new FileStream("rel.tmp", FileMode.Create)) { var n = f.Name; f.Dispose(); File.Delete("rel.tmp"); return n.Replace(Directory.GetCurrentDirectory(), "<CWD>"); } });
        T("mode.filestream.buffer0", () => new FileStream(Path.Combine(dx, "sk"), FileMode.Create, FileAccess.Write, FileShare.None, 0));
        T("mode.filestream.buffer1", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create, FileAccess.Write, FileShare.None, 1)) { f.WriteByte(1); return new FileInfo(Path.Combine(dx, "sk")).Length; } });
        T("mode.filestream.buffered", () => { using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite, 4096)) { f.WriteByte(1); long a = new FileInfo(Path.Combine(dx, "sk")).Length; f.Flush(); return a + " " + new FileInfo(Path.Combine(dx, "sk")).Length; } });
        T("mode.filestream.invalidmode", () => new FileStream(fx, (FileMode)99));
        T("mode.filestream.createnew.readonly", () => new FileStream(Path.Combine(dx, "cn"), FileMode.CreateNew, FileAccess.Read));
        T("mode.filestream.truncate.read", () => new FileStream(fx, FileMode.Truncate, FileAccess.Read));
        T("mode.filestream.handle", () => { using (var a = new FileStream(Path.Combine(dx, "sk"), FileMode.Create)) { a.WriteByte(7); a.Flush(); using (var b = new FileStream(a.SafeFileHandle, FileAccess.Read)) { b.Position = 0; return b.ReadByte() + " " + b.Length; } } });
        T("mode.filestream.empty.path", () => new FileStream("", FileMode.Create));
        T("mode.filestream.null.path", () => new FileStream((string)null, FileMode.Create));
        T("mode.stream.copyto", () => { var ms = new MemoryStream(); using (var f = new FileStream(Path.Combine(dx, "sk"), FileMode.Open)) f.CopyTo(ms); return ms.Length; });
        T("mode.attr.dir", () => File.GetAttributes(dx));
        T("mode.attr.file", () => File.GetAttributes(fx));
        T("mode.attr.missing", () => File.GetAttributes(Path.Combine(dx, "absent")));
        T("mode.attr.set.hidden", () => { string p = Path.Combine(dx, "hid"); File.WriteAllText(p, "x"); File.SetAttributes(p, FileAttributes.Hidden); var a = File.GetAttributes(p); File.SetAttributes(p, FileAttributes.Normal); return a + " " + File.GetAttributes(p); });
        T("mode.attr.set.dir", () => { string p = Path.Combine(dx, "n1"); File.SetAttributes(p, FileAttributes.Hidden | FileAttributes.Directory); var a = File.GetAttributes(p); File.SetAttributes(p, FileAttributes.Directory); return a; });
        T("mode.attr.normal.after", () => { string p = Path.Combine(dx, "nrm"); File.WriteAllText(p, "x"); return File.GetAttributes(p); });
        T("mode.attr.fileinfo.readonly", () => { string p = Path.Combine(dx, "fiRO"); File.WriteAllText(p, "x"); var fi = new FileInfo(p); fi.IsReadOnly = true; var a = fi.Attributes; fi.IsReadOnly = false; return a + " " + fi.Attributes; });
        T("mode.time.resolution", () => { string p = Path.Combine(dx, "tm"); File.WriteAllText(p, "x"); var t = new DateTime(2020, 1, 2, 3, 4, 5, 678, DateTimeKind.Utc).AddTicks(1234); File.SetLastWriteTimeUtc(p, t); return File.GetLastWriteTimeUtc(p).Ticks - t.Ticks; });
        T("mode.time.kind", () => { string p = Path.Combine(dx, "tm"); return File.GetLastWriteTime(p).Kind + " " + File.GetLastWriteTimeUtc(p).Kind; });
        T("mode.time.missing", () => File.GetLastWriteTimeUtc(Path.Combine(dx, "absent")).ToString("o") + " " + File.GetCreationTimeUtc(Path.Combine(dx, "absent")).Year + " " + new FileInfo(Path.Combine(dx, "absent")).LastWriteTime.Year);
        T("mode.time.dir.missing", () => Directory.GetLastWriteTimeUtc(Path.Combine(dx, "absent")).ToString("o"));
        T("mode.time.set.min", () => { string p = Path.Combine(dx, "tm"); File.SetLastWriteTimeUtc(p, new DateTime(1600, 12, 31)); return 1; });
        T("mode.time.set.1601", () => { string p = Path.Combine(dx, "tm"); File.SetLastWriteTimeUtc(p, new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc)); return File.GetLastWriteTimeUtc(p).ToString("o"); });
        T("mode.time.set.local", () => { string p = Path.Combine(dx, "tm"); var l = new DateTime(2020, 7, 1, 12, 0, 0, DateTimeKind.Local); File.SetLastWriteTime(p, l); return File.GetLastWriteTime(p) == l; });
        T("mode.time.creation.overwrite", () => { string p = Path.Combine(dx, "ct"); File.WriteAllText(p, "x"); File.SetCreationTimeUtc(p, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)); File.WriteAllText(p, "y"); return File.GetCreationTimeUtc(p).Year; });
        T("mode.time.creation.delete", () => { string p = Path.Combine(dx, "ct2"); File.WriteAllText(p, "x"); File.SetCreationTimeUtc(p, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)); File.Delete(p); File.WriteAllText(p, "y"); return File.GetCreationTimeUtc(p).Year; });
        T("mode.fileinfo.props", () => { var fi = new FileInfo(fx); return fi.Name + "|" + fi.Extension + "|" + fi.DirectoryName.Replace(Root, "<D>") + "|" + fi.Directory.Name + "|" + fi.FullName.Replace(Root, "<D>") + "|" + fi.Exists + "|" + fi.ToString().Replace(Root, "<D>"); });
        T("mode.fileinfo.relative", () => { var fi = new FileInfo("some\\..\\x.txt"); return fi.FullName.Replace(Directory.GetCurrentDirectory(), "<CWD>") + "|" + fi.ToString(); });
        T("mode.fileinfo.length.dir", () => new FileInfo(dx).Length);
        T("mode.fileinfo.length.missing", () => new FileInfo(Path.Combine(dx, "absent")).Length);
        T("mode.fileinfo.copyto", () => new FileInfo(fx).CopyTo(fx));
        T("mode.fileinfo.moveto", () => { string p = Path.Combine(dx, "fim"); File.WriteAllText(p, "x"); var fi = new FileInfo(p); fi.MoveTo(p + "2"); return fi.Name + " " + fi.Exists + " " + File.Exists(p + "2"); });
        T("mode.fileinfo.refresh", () => { string p = Path.Combine(dx, "fir"); var fi = new FileInfo(p); bool a = fi.Exists; File.WriteAllText(p, "x"); bool b = fi.Exists; fi.Refresh(); return a + " " + b + " " + fi.Exists + " " + fi.Length; });
        T("mode.fileinfo.length.cached", () => { string p = Path.Combine(dx, "fil"); File.WriteAllText(p, "x"); var fi = new FileInfo(p); long a = fi.Length; File.WriteAllText(p, "xyz"); return a + " " + fi.Length; });
        T("mode.fileinfo.delete.cached", () => { string p = Path.Combine(dx, "fid"); File.WriteAllText(p, "x"); var fi = new FileInfo(p); fi.Delete(); return fi.Exists; });
        T("mode.diinfo.props", () => { var di = new DirectoryInfo(dp + "\\"); return di.Name + "|" + di.FullName.Replace(Root, "<D>") + "|" + (di.Parent == null ? "null" : di.Parent.Name) + "|" + di.Root.FullName.Length; });
        T("mode.diinfo.root", () => { var di = new DirectoryInfo(Path.GetPathRoot(Root)); return di.Name + "|" + di.FullName + "|" + (di.Parent == null) + "|" + di.Root.FullName; });
        T("mode.diinfo.trailing", () => new DirectoryInfo(dp + "\\\\").FullName.Replace(Root, "<D>"));
        T("mode.diinfo.create", () => { var di = new DirectoryInfo(Path.Combine(dx, "dic")); bool a = di.Exists; di.Create(); return a + " " + di.Exists; });
        T("mode.diinfo.delete.recursive", () => { string d = Dir("dir_rec", "a/b/c.txt", "d.txt"); Directory.Delete(d, true); return Directory.Exists(d); });
        T("mode.diinfo.delete.recursive.readonly", () => { string d = Dir("dir_rec2", "a.txt"); File.SetAttributes(Path.Combine(d, "a.txt"), FileAttributes.ReadOnly); try { Directory.Delete(d, true); return 1; } finally { File.SetAttributes(Path.Combine(d, "a.txt"), FileAttributes.Normal); } });
        T("mode.diinfo.createsubdirectory", () => new DirectoryInfo(dx).CreateSubdirectory("csd\\inner").FullName.Replace(Root, "<D>"));
        T("mode.diinfo.createsubdirectory.rooted", () => new DirectoryInfo(dx).CreateSubdirectory(Path.Combine(Root, "other")));
        T("mode.diinfo.createsubdirectory.dotdot", () => new DirectoryInfo(dx).CreateSubdirectory("..\\escape"));
        T("mode.diinfo.moveto", () => { string d = Dir("dmv1", "f"); var di = new DirectoryInfo(d); di.MoveTo(Path.Combine(Root, "dmv2")); return di.FullName.Replace(Root, "<D>") + " " + di.Exists; });
        T("mode.diinfo.enumerate.after.delete", () => { string d = Dir("dedel", "a", "b", "c"); var e = Directory.EnumerateFiles(d).GetEnumerator(); e.MoveNext(); File.Delete(Path.Combine(d, "b")); var r = new List<string>(); while (e.MoveNext()) r.Add(Path.GetFileName(e.Current)); return string.Join(",", r); });
        T("mode.enum.options", () => { string d = Dir("eopt", "a.txt", "s/b.txt"); return new DirectoryInfo(d).GetFiles("*", SearchOption.AllDirectories).Select(f => f.FullName.Substring(d.Length)); });
        T("mode.enum.opt.invalid", () => Directory.GetFiles(dp, "*", (SearchOption)5));
        T("mode.enum.hidden", () => { string d = Dir("ehid", "v.txt", "h.txt"); File.SetAttributes(Path.Combine(d, "h.txt"), FileAttributes.Hidden); var r = Directory.GetFiles(d).Select(Path.GetFileName).ToArray(); File.SetAttributes(Path.Combine(d, "h.txt"), FileAttributes.Normal); return r; });
        T("mode.enum.system.dirs", () => Directory.GetDirectories(Path.GetPathRoot(Root)).Any(x => x.EndsWith("System Volume Information", StringComparison.OrdinalIgnoreCase)));
        T("mode.tmp.random", () => { var s = Path.GetRandomFileName(); return s.Length + " " + s[8] + " " + s.All(c => char.IsLower(c) || char.IsDigit(c) || c == '.'); });
        T("mode.tmp.file", () => { string p = Path.GetTempFileName(); try { return Path.GetExtension(p) + " " + new FileInfo(p).Length + " " + Path.GetFileName(p).Length + " " + Path.GetFileName(p).StartsWith("tmp"); } finally { File.Delete(p); } });
        T("mode.tmp.path", () => Path.GetTempPath().EndsWith("\\"));
        T("mode.cwd.set", () => { string old = Directory.GetCurrentDirectory(); Directory.SetCurrentDirectory(dx); try { return Directory.GetCurrentDirectory().Replace(Root, "<D>") + " " + Path.GetFullPath("x").Replace(Root, "<D>") + " " + File.Exists("f.bin") + " " + new DirectoryInfo(".").FullName.Replace(Root, "<D>"); } finally { Directory.SetCurrentDirectory(old); } });
        T("mode.cwd.set.missing", () => Directory.SetCurrentDirectory(Path.Combine(dx, "absent")));
        T("mode.cwd.set.file", () => Directory.SetCurrentDirectory(fx));
        T("mode.cwd.set.empty", () => Directory.SetCurrentDirectory(""));
        T("mode.cwd.relative.drive", () => Path.GetFullPath("C:rel").Length > 0);
        T("mode.watcher", () => { var w = new FileSystemWatcher(dx); w.Filter = "*.watch"; var ev = new List<string>(); w.Created += (s, e) => { lock (ev) ev.Add("C:" + e.Name); }; w.Changed += (s, e) => { lock (ev) ev.Add("M:" + e.Name); }; w.Deleted += (s, e) => { lock (ev) ev.Add("D:" + e.Name); }; w.Renamed += (s, e) => { lock (ev) ev.Add("R:" + e.OldName + ">" + e.Name); }; w.EnableRaisingEvents = true; string p = Path.Combine(dx, "a.watch"); File.WriteAllText(p, "x"); System.Threading.Thread.Sleep(600); File.Move(p, p + "2"); System.Threading.Thread.Sleep(300); File.Move(p + "2", p); System.Threading.Thread.Sleep(300); File.Delete(p); System.Threading.Thread.Sleep(600); w.Dispose(); lock (ev) return ev.Distinct(); });
        T("mode.watcher.bad", () => new FileSystemWatcher(Path.Combine(dx, "absent")));
        T("mode.watcher.empty", () => new FileSystemWatcher(""));
        try { Directory.Delete(Root, true); } catch { }
    }
}
