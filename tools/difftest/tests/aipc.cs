using System;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Text;
using System.Threading;

// Inter-process primitives inside one process: anonymous and named pipes, memory mapped files, named Mutex/Semaphore/EventWaitHandle, argument validation and exception messages.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        var th = new Thread(() => {
            try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); }
            catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message; }
        });
        th.IsBackground = true; th.Start();
        if (!th.Join(CaseTimeoutMs)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    const int CaseTimeoutMs = 4000;
    static string Uniq(string s) { return "difftest_aipc_" + Environment.TickCount + "_" + s; }

    static object Pair(PipeDirection d, PipeTransmissionMode m, Func<NamedPipeServerStream, NamedPipeClientStream, object> body) {
        var name = Uniq("np");
        using (var s = new NamedPipeServerStream(name, d, 1, m, PipeOptions.None))
        using (var c = new NamedPipeClientStream(".", name, d == PipeDirection.In ? PipeDirection.Out : d == PipeDirection.Out ? PipeDirection.In : PipeDirection.InOut)) {
            var t = new Thread(() => s.WaitForConnection()); t.Start();
            c.Connect(5000); t.Join();
            return body(s, c);
        }
    }

    static void Main() {
        Run();
        Environment.Exit(0);
    }
    static void Run() {
        Case("anon.props.out", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) return s.CanRead + "," + s.CanWrite + "," + s.CanSeek + "," + s.IsConnected + "," + s.TransmissionMode + "," + s.InBufferSize.ToString().Length; });
        Case("anon.props.in", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.In)) return s.CanRead + "," + s.CanWrite + "," + s.CanSeek + "," + s.IsConnected + "," + s.TransmissionMode; });
        Case("anon.inout", () => { new AnonymousPipeServerStream(PipeDirection.InOut); });
        Case("anon.roundtrip", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.ClientSafePipeHandle)) {
                var b = Encoding.ASCII.GetBytes("hello"); s.Write(b, 0, b.Length);
                var r = new byte[10]; int n = c.Read(r, 0, 10); return n + ":" + Encoding.ASCII.GetString(r, 0, n);
            }
        });
        Case("anon.readfromwriter", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) s.ReadByte(); });
        Case("anon.writetoreader", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.In)) s.WriteByte(1); });
        Case("anon.length", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) return s.Length; });
        Case("anon.position.get", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) return s.Position; });
        Case("anon.position.set", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) s.Position = 1; });
        Case("anon.seek", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) s.Seek(0, SeekOrigin.Begin); });
        Case("anon.setlength", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) s.SetLength(0); });
        Case("anon.readeof", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.GetClientHandleAsString())) { s.DisposeLocalCopyOfClientHandle(); s.Dispose(); return c.Read(new byte[4], 0, 4); }
        });
        Case("anon.writeclosed", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.GetClientHandleAsString())) { s.DisposeLocalCopyOfClientHandle(); c.Dispose(); s.WriteByte(1); s.Flush(); }
        });
        Case("anon.disposed.read", () => { var s = new AnonymousPipeServerStream(PipeDirection.In); s.Dispose(); s.ReadByte(); });
        Case("anon.disposed.canread", () => { var s = new AnonymousPipeServerStream(PipeDirection.In); s.Dispose(); return s.CanRead; });
        Case("anon.disposed.handle", () => { var s = new AnonymousPipeServerStream(PipeDirection.In); s.Dispose(); return s.SafePipeHandle.IsClosed; });
        Case("anon.client.badstring", () => { new AnonymousPipeClientStream(PipeDirection.In, "abc"); });
        Case("anon.client.nullstring", () => { new AnonymousPipeClientStream(PipeDirection.In, (string)null); });
        Case("anon.client.inout", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) new AnonymousPipeClientStream(PipeDirection.InOut, s.ClientSafePipeHandle); });
        Case("anon.client.nullhandle", () => { new AnonymousPipeClientStream(PipeDirection.In, (Microsoft.Win32.SafeHandles.SafePipeHandle)null); });
        Case("anon.server.nullhandle", () => { new AnonymousPipeServerStream(PipeDirection.In, null, null); });
        Case("anon.bufsize.neg", () => { new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None, -1); });
        Case("anon.inherit.bad", () => { new AnonymousPipeServerStream(PipeDirection.In, (HandleInheritability)5); });
        Case("anon.readmode.client", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out)) using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.ClientSafePipeHandle)) { c.ReadMode = PipeTransmissionMode.Message; } });
        Case("anon.readmode.server", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.In)) { s.ReadMode = PipeTransmissionMode.Message; } });
        Case("anon.readmode.get", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.In)) return s.ReadMode; });
        Case("anon.bufsizes", () => { using (var s = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.None, 1024)) return s.OutBufferSize; });
        Case("anon.async.read", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new AnonymousPipeClientStream(PipeDirection.In, s.ClientSafePipeHandle)) {
                s.WriteByte(7); var b = new byte[1]; var t = c.ReadAsync(b, 0, 1); t.Wait(); return t.Result + ":" + b[0];
            }
        });

        Case("np.server.nullname", () => { new NamedPipeServerStream(null); });
        Case("np.server.emptyname", () => { new NamedPipeServerStream(""); });
        Case("np.server.anonname", () => { new NamedPipeServerStream("anonymous"); });
        Case("np.server.maxinst0", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 0); });
        Case("np.server.maxinst255", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 255); });
        Case("np.server.maxinst254", () => { using (new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 254)) return "ok"; });
        Case("np.server.maxinstunlim", () => { using (new NamedPipeServerStream(Uniq("a"), PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances)) return NamedPipeServerStream.MaxAllowedServerInstances; });
        Case("np.server.baddir", () => { new NamedPipeServerStream(Uniq("a"), (PipeDirection)9); });
        Case("np.server.badmode", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 1, (PipeTransmissionMode)3); });
        Case("np.server.msgbyteread", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0).ReadMode = PipeTransmissionMode.Message; });
        Case("np.server.badopts", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 1, PipeTransmissionMode.Byte, (PipeOptions)0x100); });
        Case("np.server.negbuf", () => { new NamedPipeServerStream(Uniq("a"), PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, -1, 0); });
        Case("np.server.duplicate", () => { var n = Uniq("dup"); using (new NamedPipeServerStream(n, PipeDirection.In, 1)) new NamedPipeServerStream(n, PipeDirection.In, 1); });
        Case("np.server.duplicate.dirdiff", () => { var n = Uniq("dup2"); using (new NamedPipeServerStream(n, PipeDirection.In, 2)) new NamedPipeServerStream(n, PipeDirection.Out, 2); });
        Case("np.server.duplicate.2ok", () => { var n = Uniq("dup3"); using (new NamedPipeServerStream(n, PipeDirection.In, 2)) using (new NamedPipeServerStream(n, PipeDirection.In, 2)) return "ok"; });
        Case("np.server.duplicate.3", () => { var n = Uniq("dup4"); using (new NamedPipeServerStream(n, PipeDirection.In, 2)) using (new NamedPipeServerStream(n, PipeDirection.In, 2)) new NamedPipeServerStream(n, PipeDirection.In, 2); });
        Case("np.server.props", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut, 1, PipeTransmissionMode.Message, PipeOptions.Asynchronous, 512, 256)) return s.CanRead + "," + s.CanWrite + "," + s.CanSeek + "," + s.IsConnected + "," + s.IsAsync + "," + s.TransmissionMode + "," + s.ReadMode + "," + s.InBufferSize + "," + s.OutBufferSize; });
        Case("np.server.props.sync", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.In)) return s.IsAsync + "," + s.TransmissionMode + "," + s.IsMessageComplete; });
        Case("np.server.ismsgcomplete.notconn", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.In, 1, PipeTransmissionMode.Message)) return s.IsMessageComplete; });
        Case("np.server.read.notconnected", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut)) s.ReadByte(); });
        Case("np.server.write.notconnected", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut)) s.WriteByte(1); });
        Case("np.server.disconnect.notconnected", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut)) s.Disconnect(); });
        Case("np.server.getusername.notconnected", () => { using (var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut)) return s.GetImpersonationUserName(); });
        Case("np.server.waitconn.disposed", () => { var s = new NamedPipeServerStream(Uniq("p"), PipeDirection.InOut); s.Dispose(); s.WaitForConnection(); });
        Case("np.server.waitconn.twice", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.WaitForConnection(); return "ok"; }));
        Case("np.server.checkconn", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => s.IsConnected + "," + c.IsConnected + "," + c.NumberOfServerInstances));
        Case("np.server.username", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => s.GetImpersonationUserName() == Environment.UserDomainName + "\\" + Environment.UserName ? "same" : s.GetImpersonationUserName()));
        Case("np.server.disconnect", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Disconnect(); return s.IsConnected + "," + c.IsConnected; }));
        Case("np.server.disconnect.twice", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Disconnect(); s.Disconnect(); return "ok"; }));
        Case("np.server.disconnect.client.read", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Disconnect(); return c.Read(new byte[4], 0, 4); }));
        Case("np.server.disconnect.client.write", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Disconnect(); c.WriteByte(1); c.Flush(); return "ok"; }));
        Case("np.server.disconnect.server.read", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Disconnect(); return s.Read(new byte[4], 0, 4); }));
        Case("np.client.dispose.server.read", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Dispose(); return s.Read(new byte[4], 0, 4) + "," + s.IsConnected; }));
        Case("np.client.dispose.server.write", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Dispose(); s.WriteByte(1); s.Flush(); return "ok"; }));
        Case("np.client.dispose.server.write2", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Dispose(); try { s.WriteByte(1); } catch (IOException) { } return s.IsConnected.ToString(); }));
        Case("np.byte.roundtrip", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { var b = new byte[] { 1, 2, 3 }; s.Write(b, 0, 3); var r = new byte[8]; int n = c.Read(r, 0, 8); return n + ":" + r[0] + r[1] + r[2]; }));
        Case("np.byte.partialread", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Write(new byte[] { 1, 2, 3, 4 }, 0, 4); var r = new byte[2]; return c.Read(r, 0, 2) + "," + c.Read(r, 0, 2); }));
        Case("np.byte.zeroread", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Read(new byte[2], 0, 0)));
        Case("np.byte.zerowrite", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Write(new byte[2], 0, 0); return "ok"; }));
        Case("np.byte.readbyte", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.WriteByte(9); return c.ReadByte(); }));
        Case("np.byte.pipeeof", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Dispose(); return c.ReadByte() + "," + c.IsConnected; }));
        Case("np.byte.cantellsend", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.Dispose(); try { c.WriteByte(1); } catch (IOException e) { return "IO"; } return "none"; }));
        Case("np.byte.readmode.msg", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.ReadMode = PipeTransmissionMode.Message; return c.ReadMode.ToString(); }));
        Case("np.byte.transmode", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.TransmissionMode + "," + s.TransmissionMode));
        Case("np.byte.length", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Length));
        Case("np.byte.seek", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Seek(0, SeekOrigin.Begin)));
        Case("np.byte.bufsize", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.InBufferSize + "," + c.OutBufferSize + "," + s.InBufferSize + "," + s.OutBufferSize));
        Case("np.byte.invalid.offset", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Read(new byte[2], 3, 1)));
        Case("np.byte.invalid.count", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Read(new byte[2], 0, 3)));
        Case("np.byte.null.buffer", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => c.Read(null, 0, 1)));
        Case("np.byte.neg.offset", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Write(new byte[2], -1, 1); return "ok"; }));
        Case("np.byte.neg.count", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Write(new byte[2], 0, -1); return "ok"; }));
        Case("np.byte.write.nullbuf", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Write(null, 0, 1); return "ok"; }));
        Case("np.byte.write.overflow", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Write(new byte[2], 1, 2); return "ok"; }));
        Case("np.byte.waitforpipedrain", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.WriteByte(1); c.ReadByte(); s.WaitForPipeDrain(); return "ok"; }));
        Case("np.byte.waitforpipedrain.in", () => Pair(PipeDirection.In, PipeTransmissionMode.Byte, (s, c) => { s.WaitForPipeDrain(); return "ok"; }));
        Case("np.byte.waitforpipedrain.out", () => Pair(PipeDirection.Out, PipeTransmissionMode.Byte, (s, c) => { s.WaitForPipeDrain(); return "ok"; }));
        Case("np.byte.checkthrowsifcantwrite", () => Pair(PipeDirection.In, PipeTransmissionMode.Byte, (s, c) => { s.WriteByte(1); return "ok"; }));
        Case("np.dir.in.props", () => Pair(PipeDirection.In, PipeTransmissionMode.Byte, (s, c) => s.CanRead + "," + s.CanWrite + "," + c.CanRead + "," + c.CanWrite));
        Case("np.dir.out.props", () => Pair(PipeDirection.Out, PipeTransmissionMode.Byte, (s, c) => s.CanRead + "," + s.CanWrite + "," + c.CanRead + "," + c.CanWrite));
        Case("np.dir.out.roundtrip", () => Pair(PipeDirection.Out, PipeTransmissionMode.Byte, (s, c) => { s.WriteByte(5); return c.ReadByte(); }));
        Case("np.dir.in.roundtrip", () => Pair(PipeDirection.In, PipeTransmissionMode.Byte, (s, c) => { c.WriteByte(6); return s.ReadByte(); }));
        Case("np.dir.in.read.writeonly", () => Pair(PipeDirection.In, PipeTransmissionMode.Byte, (s, c) => c.ReadByte()));
        Case("np.dir.out.read.readonly", () => Pair(PipeDirection.Out, PipeTransmissionMode.Byte, (s, c) => s.ReadByte()));
        Case("np.msg.roundtrip", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => { c.ReadMode = PipeTransmissionMode.Message; s.Write(new byte[] { 1, 2, 3, 4, 5 }, 0, 5); var r = new byte[3]; int a = c.Read(r, 0, 3); bool m1 = c.IsMessageComplete; int b = c.Read(r, 0, 3); return a + "," + m1 + "," + b + "," + c.IsMessageComplete; }));
        Case("np.msg.two", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => { c.ReadMode = PipeTransmissionMode.Message; s.Write(new byte[] { 1, 2 }, 0, 2); s.Write(new byte[] { 3 }, 0, 1); var r = new byte[8]; return c.Read(r, 0, 8) + "," + c.Read(r, 0, 8); }));
        Case("np.msg.bytereadmode", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => { s.Write(new byte[] { 1, 2 }, 0, 2); s.Write(new byte[] { 3 }, 0, 1); var r = new byte[8]; return c.Read(r, 0, 8) + "," + c.IsMessageComplete; }));
        Case("np.msg.props", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => c.TransmissionMode + "," + c.ReadMode + "," + s.ReadMode));
        Case("np.msg.ismsgcomplete.write", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => s.IsMessageComplete));
        Case("np.msg.zerowrite", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Message, (s, c) => { c.ReadMode = PipeTransmissionMode.Message; s.Write(new byte[1], 0, 0); s.WriteByte(1); var r = new byte[4]; return c.Read(r, 0, 4) + "," + c.Read(r, 0, 4); }));
        Case("np.async.read", () => {
            var name = Uniq("as");
            using (var s = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous)) {
                var w = s.WaitForConnectionAsync(); c.Connect(5000); w.Wait();
                var b = new byte[3]; var rt = c.ReadAsync(b, 0, 3); s.WriteByte(4); s.WriteByte(5); rt.Wait(5000);
                return rt.Status + ":" + rt.Result + ":" + c.IsAsync + ":" + s.IsAsync;
            }
        });
        Case("np.async.cancel", () => {
            var name = Uniq("ac");
            using (var s = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous)) {
                var w = s.WaitForConnectionAsync(); c.Connect(5000); w.Wait();
                var cts = new CancellationTokenSource(); var rt = c.ReadAsync(new byte[3], 0, 3, cts.Token); cts.Cancel();
                try { rt.Wait(3000); } catch (AggregateException) { }
                return rt.Status.ToString();
            }
        });
        Case("np.async.waitconn.cancel", () => {
            using (var s = new NamedPipeServerStream(Uniq("aw"), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous)) {
                var cts = new CancellationTokenSource(); var t = s.WaitForConnectionAsync(cts.Token); cts.Cancel();
                try { t.Wait(3000); } catch (AggregateException) { }
                return t.Status.ToString();
            }
        });
        Case("np.async.beginread", () => {
            var name = Uniq("br");
            using (var s = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous)) {
                var ar0 = s.BeginWaitForConnection(null, null); c.Connect(5000); s.EndWaitForConnection(ar0);
                s.WriteByte(8); var b = new byte[2]; var ar = c.BeginRead(b, 0, 2, null, null); return c.EndRead(ar) + ":" + b[0];
            }
        });
        Case("np.client.nullserver", () => { new NamedPipeClientStream(null, "x"); });
        Case("np.client.emptyserver", () => { new NamedPipeClientStream("", "x"); });
        Case("np.client.nullpipe", () => { new NamedPipeClientStream(".", null); });
        Case("np.client.emptypipe", () => { new NamedPipeClientStream(".", ""); });
        Case("np.client.anon", () => { new NamedPipeClientStream(".", "anonymous"); });
        Case("np.client.baddir", () => { new NamedPipeClientStream(".", "x", (PipeDirection)7); });
        Case("np.client.badopts", () => { new NamedPipeClientStream(".", "x", PipeDirection.In, (PipeOptions)0x400); });
        Case("np.client.badimp", () => { new NamedPipeClientStream(".", "x", PipeDirection.In, PipeOptions.None, (System.Security.Principal.TokenImpersonationLevel)9); });
        Case("np.client.badinherit", () => { new NamedPipeClientStream(".", "x", PipeDirection.In, PipeOptions.None, System.Security.Principal.TokenImpersonationLevel.None, (HandleInheritability)5); });
        Case("np.client.writethrough", () => { new NamedPipeClientStream(".", "x", PipeDirection.In, PipeOptions.WriteThrough); return "ok"; });
        Case("np.client.noconnect.props", () => { using (var c = new NamedPipeClientStream(".", "x", PipeDirection.InOut)) return c.CanRead + "," + c.CanWrite + "," + c.IsConnected + "," + c.NumberOfServerInstances.ToString(); });
        Case("np.client.noconnect.read", () => { using (var c = new NamedPipeClientStream(".", "x", PipeDirection.InOut)) c.ReadByte(); });
        Case("np.client.noconnect.handle", () => { using (var c = new NamedPipeClientStream(".", "x", PipeDirection.InOut)) return c.SafePipeHandle.IsInvalid; });
        Case("np.client.connect.timeout", () => { using (var c = new NamedPipeClientStream(".", Uniq("none"), PipeDirection.InOut)) c.Connect(50); });
        Case("np.client.connect.negtimeout", () => { using (var c = new NamedPipeClientStream(".", Uniq("none"), PipeDirection.InOut)) c.Connect(-5); });
        Case("np.client.connect.zerotimeout", () => { using (var c = new NamedPipeClientStream(".", Uniq("none"), PipeDirection.InOut)) c.Connect(0); });
        Case("np.client.connect.twice", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { c.Connect(100); return "ok"; }));
        Case("np.client.connect.disposed", () => { var c = new NamedPipeClientStream(".", "x", PipeDirection.InOut); c.Dispose(); c.Connect(10); });
        Case("np.client.connect.badserver", () => { using (var c = new NamedPipeClientStream("nonexistent.invalid", "x", PipeDirection.InOut)) c.Connect(100); });
        Case("np.client.connect.dirmismatch", () => {
            var name = Uniq("dm");
            using (var s = new NamedPipeServerStream(name, PipeDirection.In))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.In)) c.Connect(500);
        });
        Case("np.client.connect.inout.vs.in", () => {
            var name = Uniq("dm2");
            using (var s = new NamedPipeServerStream(name, PipeDirection.In))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut)) c.Connect(500);
        });
        Case("np.client.connect.busy", () => {
            var name = Uniq("bz");
            using (var s = new NamedPipeServerStream(name, PipeDirection.InOut, 1)) {
                var t = new Thread(() => s.WaitForConnection()); t.Start();
                using (var c1 = new NamedPipeClientStream(".", name, PipeDirection.InOut)) {
                    c1.Connect(2000); t.Join();
                    using (var c2 = new NamedPipeClientStream(".", name, PipeDirection.InOut)) c2.Connect(100);
                }
            }
        });
        Case("np.client.connect.twoinst", () => {
            var name = Uniq("t2");
            using (var s1 = new NamedPipeServerStream(name, PipeDirection.InOut, 2))
            using (var s2 = new NamedPipeServerStream(name, PipeDirection.InOut, 2)) {
                var t = new Thread(() => s1.WaitForConnection()); t.Start();
                using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut)) { c.Connect(2000); t.Join(); return c.NumberOfServerInstances; }
            }
        });
        Case("np.client.impersonation", () => {
            var name = Uniq("imp");
            using (var s = new NamedPipeServerStream(name, PipeDirection.InOut))
            using (var c = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.None, System.Security.Principal.TokenImpersonationLevel.Impersonation)) {
                var t = new Thread(() => s.WaitForConnection()); t.Start(); c.Connect(2000); t.Join();
                bool ran = false; s.RunAsClient(() => ran = true); return ran;
            }
        });
        Case("np.runasclient.null", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.RunAsClient(null); return "ok"; }));
        Case("np.runasclient.throws", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { s.RunAsClient(() => { throw new InvalidOperationException("x"); }); return "ok"; }));
        Case("np.runasclient.notconn", () => { using (var s = new NamedPipeServerStream(Uniq("rc"), PipeDirection.InOut)) s.RunAsClient(() => { }); });
        Case("np.security.get", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => s.GetAccessControl().GetType().Name));
        Case("np.security.ctor", () => {
            var ps = new PipeSecurity(); ps.AddAccessRule(new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            using (var s = new NamedPipeServerStream(Uniq("sec"), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, ps)) return s.GetAccessControl().GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier)).Count > 0;
        });
        Case("np.security.sddl", () => {
            var ps = new PipeSecurity(); ps.AddAccessRule(new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            return ps.GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        });
        Case("np.security.rule.badrights", () => { new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), (PipeAccessRights)0, AccessControlType.Allow); });
        Case("np.security.rule.synchronize", () => { var r = new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), PipeAccessRights.Synchronize, AccessControlType.Allow); return r.PipeAccessRights; });
        Case("np.security.rule.badtype", () => { new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), PipeAccessRights.Read, (AccessControlType)5); });
        Case("np.security.rule.nullid", () => { new PipeAccessRule((string)null, PipeAccessRights.Read, AccessControlType.Allow); });
        Case("np.security.rule.badstr", () => { new PipeAccessRule("not a sid at all", PipeAccessRights.Read, AccessControlType.Allow); });
        Case("np.security.auditrule", () => { var r = new PipeAuditRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null), PipeAccessRights.Read, AuditFlags.Success); return r.PipeAccessRights + "," + r.AuditFlags; });
        Case("np.rights.enum", () => string.Join(",", Enum.GetNames(typeof(PipeAccessRights))));
        Case("np.options.enum", () => string.Join(",", Enum.GetNames(typeof(PipeOptions))) + ((int)PipeOptions.WriteThrough) + ((int)PipeOptions.Asynchronous));
        Case("np.name.slash", () => { using (var s = new NamedPipeServerStream(Uniq("a") + "/b")) return "ok"; });
        Case("np.name.backslash", () => { using (var s = new NamedPipeServerStream(Uniq("a") + "\\b")) return "ok"; });
        Case("np.name.unicode", () => { using (var s = new NamedPipeServerStream(Uniq("\u0105\u0107"))) return "ok"; });
        Case("np.name.long", () => { using (var s = new NamedPipeServerStream(Uniq(new string('x', 300)))) return "ok"; });
        Case("np.name.nullchar", () => { using (var s = new NamedPipeServerStream(Uniq("a\0b"))) return "ok"; });
        Case("np.server.fromhandle.null", () => { new NamedPipeServerStream(PipeDirection.In, false, false, null); });
        Case("np.server.fromhandle.invalid", () => { new NamedPipeServerStream(PipeDirection.In, false, false, new Microsoft.Win32.SafeHandles.SafePipeHandle(IntPtr.Zero, false)); });
        Case("np.client.fromhandle.null", () => { new NamedPipeClientStream(PipeDirection.In, false, false, null); });
        Case("np.client.fromhandle.invalid", () => { new NamedPipeClientStream(PipeDirection.In, false, false, new Microsoft.Win32.SafeHandles.SafePipeHandle(new IntPtr(-1), false)); });
        Case("np.client.fromhandle.anonpipe", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new NamedPipeClientStream(PipeDirection.In, false, true, s.ClientSafePipeHandle)) return c.IsConnected + "," + c.CanRead;
        });
        Case("np.client.fromhandle.dirmismatch", () => {
            using (var s = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var c = new NamedPipeClientStream(PipeDirection.Out, false, true, s.ClientSafePipeHandle)) return c.CanWrite;
        });
        Case("np.safehandle.closed", () => { var s = new NamedPipeServerStream(Uniq("sh")); var h = s.SafePipeHandle; s.Dispose(); return h.IsClosed + "," + h.IsInvalid; });
        Case("np.setpipehandle.ctor", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => s.SafePipeHandle.IsInvalid));
        Case("np.tostring", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => s.GetType().FullName + "," + c.GetType().BaseType.FullName + "," + typeof(PipeStream).IsAbstract));
        Case("np.exc.pipeexception", () => { var e = new System.IO.IOException("x"); return e.HResult; });
        Case("np.exc.invalidhandle", () => { var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp); s.Dispose(); return "ok"; });
        Case("np.sequence.manywrite", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { var t = new Thread(() => { for (int i = 0; i < 100; i++) s.WriteByte((byte)i); s.Flush(); }); t.Start(); int sum = 0; for (int i = 0; i < 100; i++) sum += c.ReadByte(); t.Join(); return sum; }));
        Case("np.sequence.bigwrite", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { var t = new Thread(() => { s.Write(new byte[100000], 0, 100000); s.Flush(); }); t.Start(); int total = 0; var b = new byte[4096]; while (total < 100000) { int n = c.Read(b, 0, b.Length); if (n == 0) break; total += n; } t.Join(); return total; }));
        Case("np.copyto", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { var t = new Thread(() => { s.Write(new byte[] { 1, 2, 3 }, 0, 3); s.Flush(); s.WaitForPipeDrain(); s.Dispose(); }); t.Start(); var ms = new MemoryStream(); c.CopyTo(ms); t.Join(); return ms.Length; }));
        Case("np.streamreader", () => Pair(PipeDirection.InOut, PipeTransmissionMode.Byte, (s, c) => { var w = new StreamWriter(s) { AutoFlush = true }; w.WriteLine("line1"); w.WriteLine("line2"); var r = new StreamReader(c); return r.ReadLine() + "," + r.ReadLine(); }));
    }
}
