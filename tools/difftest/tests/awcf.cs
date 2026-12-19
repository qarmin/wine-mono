using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using System.ServiceModel.Security;
using System.Text;
using System.Threading;
using System.Xml;

// WCF (System.ServiceModel): self-hosted services over NetTcp, NamedPipe and BasicHttp bindings, faults, message contracts, bindings/endpoint objects, MessageEncoders, Message class.
[DataContract(Namespace = "urn:t")] public class Person { [DataMember] public string Name; [DataMember(Order = 1)] public int Age; [DataMember(IsRequired = false)] public DateTime? Born; }
[DataContract] public class Detail { [DataMember] public string Why; }
[ServiceContract(Namespace = "urn:t")] public interface ISvc {
    [OperationContract] int Add(int a, int b);
    [OperationContract] string Echo(string s);
    [OperationContract] Person Make(string n, int age);
    [OperationContract] [FaultContract(typeof(Detail))] void Fail(string why);
    [OperationContract] void Boom();
    [OperationContract(IsOneWay = true)] void Fire(string s);
    [OperationContract] List<int> Range(int n);
    [OperationContract] byte[] Bytes(int n);
    [OperationContract] string Ctx();
    [OperationContract] DateTime Now();
    [OperationContract] string Sleep(int ms);
}
[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, IncludeExceptionDetailInFaults = false)]
public class Svc : ISvc {
    public static string LastFire;
    public int Add(int a, int b) { return a + b; }
    public string Echo(string s) { return s; }
    public Person Make(string n, int age) { return new Person { Name = n, Age = age, Born = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc) }; }
    public void Fail(string why) { throw new FaultException<Detail>(new Detail { Why = why }, new FaultReason("because " + why)); }
    public void Boom() { throw new InvalidOperationException("kaboom"); }
    public void Fire(string s) { LastFire = s; }
    public List<int> Range(int n) { return Enumerable.Range(0, n).ToList(); }
    public byte[] Bytes(int n) { return new byte[n].Select((b, i) => (byte)i).ToArray(); }
    public string Ctx() { return OperationContext.Current.IncomingMessageHeaders.Action + "|" + OperationContext.Current.EndpointDispatcher.ContractName + "|" + OperationContext.Current.Channel.State; }
    public DateTime Now() { return new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc); }
    public string Sleep(int ms) { Thread.Sleep(ms); return "slept"; }
}
[ServiceContract(SessionMode = SessionMode.Required)] public interface ISess { [OperationContract] int Inc(); [OperationContract(IsInitiating = false, IsTerminating = true)] int End(); }
[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerSession)]
public class Sess : ISess { int n; public int Inc() { return ++n; } public int End() { return n; } }
[ServiceContract(CallbackContract = typeof(ICb))] public interface IDuplex { [OperationContract] string Go(string s); }
public interface ICb { [OperationContract] string Cb(string s); }
[ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
public class Duplex : IDuplex { public string Go(string s) { return OperationContext.Current.GetCallbackChannel<ICb>().Cb(s + "!"); } }
public class CbImpl : ICb { public string Cb(string s) { return "cb:" + s; } }
[MessageContract] public class MReq { [MessageHeader] public string H; [MessageBodyMember] public string B; }
[MessageContract] public class MResp { [MessageHeader] public string H; [MessageBodyMember(Order = 1)] public string B; [MessageBodyMember(Order = 0)] public int N; }
[ServiceContract] public interface IMsg { [OperationContract] MResp Do(MReq r); [OperationContract(Action = "*", ReplyAction = "*")] Message Any(Message m); }
public class Msg : IMsg {
    public MResp Do(MReq r) { return new MResp { H = r.H + "h", B = r.B + "b", N = 7 }; }
    public Message Any(Message m) { var body = m.GetReaderAtBodyContents().ReadOuterXml(); return Message.CreateMessage(m.Version, "urn:reply", body.Length.ToString()); }
}

class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(12000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static string Hex(byte[] b) { return BitConverter.ToString(b); }
    static int port = 0;
    static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); int p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }
    static string Pipe() { return "difftest_" + Guid.NewGuid().ToString("N").Substring(0, 8); }

    static ServiceHost Host<TS, TC>(Binding b, string addr, Action<ServiceHost> cfg = null) {
        var h = new ServiceHost(typeof(TS), new Uri(addr));
        h.AddServiceEndpoint(typeof(TC), b, "");
        if (cfg != null) cfg(h);
        h.Open();
        return h;
    }
    static T With<TS, TC, T>(Binding b, string addr, Func<TC, T> f, Action<ServiceHost> cfg = null) {
        var h = Host<TS, TC>(b, addr, cfg);
        try {
            var cf = new ChannelFactory<TC>(b, new EndpointAddress(addr));
            var ch = cf.CreateChannel();
            try { return f(ch); } finally { try { ((IClientChannel)ch).Abort(); } catch { } try { cf.Abort(); } catch { } }
        } finally { try { h.Abort(); } catch { } }
    }
    static string Tcp() { return "net.tcp://localhost:" + FreePort() + "/svc"; }
    static string PipeA() { return "net.pipe://localhost/" + Pipe(); }
    static string Http() { return "http://localhost:" + FreePort() + "/svc"; }
    static Binding BasicNoSec() { return new BasicHttpBinding(); }
    static string Ex(Func<object> f) { try { return Convert.ToString(f()); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }
    static string ExT(Func<object> f) { try { return Convert.ToString(f()); } catch (Exception e) { return e.GetType().Name; } }

    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        Func<string, Binding>[] all = null;
        var bindings = new Dictionary<string, Func<Binding>> {
            { "tcp", () => new NetTcpBinding(SecurityMode.None) },
            { "tcp.transport", () => new NetTcpBinding(SecurityMode.Transport) },
            { "pipe", () => new NetNamedPipeBinding() },
            { "basic", () => new BasicHttpBinding() },
            { "wshttp.none", () => new WSHttpBinding(SecurityMode.None) },
            { "custom.tcp.binary", () => new CustomBinding(new BinaryMessageEncodingBindingElement(), new TcpTransportBindingElement()) },
            { "custom.http.text", () => new CustomBinding(new TextMessageEncodingBindingElement(MessageVersion.Soap12, Encoding.UTF8), new HttpTransportBindingElement()) },
        };
        foreach (var kv in bindings) {
            string k = kv.Key; Func<Binding> mk = kv.Value;
            Func<string> addr = () => k.StartsWith("pipe") ? PipeA() : (k.Contains("tcp") ? Tcp() : Http());
            Case("rt.add." + k, () => With<Svc, ISvc, int>(mk(), addr(), c => c.Add(2, 3)));
            Case("rt.echo.unicode." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => c.Echo("héllo 世界 \U0001F600 <&>")));
            Case("rt.person." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { var p = c.Make("Ann", 30); return p.Name + ":" + p.Age + ":" + p.Born.Value.ToString("o") + ":" + p.Born.Value.Kind; }));
            Case("rt.fault.typed." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { try { c.Fail("why"); return "none"; } catch (FaultException<Detail> e) { return e.GetType().Name + ":" + e.Detail.Why + ":" + e.Message + ":" + e.Reason + ":" + e.Code.Name + ":" + e.Action; } }));
            Case("rt.fault.untyped." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { try { c.Boom(); return "none"; } catch (Exception e) { return e.GetType().FullName + ":" + e.Message.Substring(0, Math.Min(e.Message.Length, 140)); } }));
            Case("rt.list." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => string.Join(",", c.Range(5).Select(x => x.ToString()).ToArray())));
            Case("rt.bytes." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => Hex(c.Bytes(20))));
            Case("rt.bigbytes." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { try { return c.Bytes(200000).Length.ToString(); } catch (Exception e) { return e.GetType().Name; } }));
            Case("rt.ctx." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => c.Ctx()));
            Case("rt.now." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => c.Now().ToString("o")));
            Case("rt.oneway." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { Svc.LastFire = null; c.Fire("x"); for (int i = 0; i < 100 && Svc.LastFire == null; i++) Thread.Sleep(50); return Svc.LastFire; }));
            Case("rt.timeout." + k, () => { var b = mk(); b.ReceiveTimeout = TimeSpan.FromSeconds(30); b.SendTimeout = TimeSpan.FromMilliseconds(700); var a = addr(); return With<Svc, ISvc, string>(b, a, c => { try { return c.Sleep(3000); } catch (Exception e) { return e.GetType().Name; } }); });
            Case("rt.closed." + k, () => { var a = addr(); var b = mk(); var h = Host<Svc, ISvc>(b, a); var cf = new ChannelFactory<ISvc>(b, new EndpointAddress(a)); var ch = cf.CreateChannel(); ((IClientChannel)ch).Open(); ((IClientChannel)ch).Close(); var st = ((IClientChannel)ch).State; try { ch.Add(1, 2); } catch (Exception e) { h.Abort(); return st + ":" + e.GetType().Name + ":" + e.Message; } h.Abort(); return "none"; });
            Case("rt.nohost." + k, () => { var a = addr(); var b = mk(); b.OpenTimeout = TimeSpan.FromSeconds(5); b.SendTimeout = TimeSpan.FromSeconds(5); var cf = new ChannelFactory<ISvc>(b, new EndpointAddress(a)); var ch = cf.CreateChannel(); try { ch.Add(1, 2); return "none"; } catch (Exception e) { return e.GetType().Name + (e.InnerException != null ? "/" + e.InnerException.GetType().Name : ""); } finally { cf.Abort(); } });
            Case("rt.concurrent." + k, () => With<Svc, ISvc, string>(mk(), addr(), c => { var res = new int[8]; var errs = new string[8]; var ts = Enumerable.Range(0, 8).Select(i => { var t = new Thread(() => { try { res[i] = c.Add(i, i); } catch (Exception e) { res[i] = -1; errs[i] = e.GetType().Name + ":" + e.Message; } }); t.Start(); return t; }).ToList(); ts.ForEach(t => t.Join()); return string.Join(",", res.Select(x => x.ToString()).ToArray()) + string.Join("|", errs.Where(x => x != null).Distinct().ToArray()); }));
        }
        Case("session.tcp", () => With<Sess, ISess, string>(new NetTcpBinding(SecurityMode.None), Tcp(), c => { c.Inc(); c.Inc(); var a = c.Inc(); return a + ":" + c.End(); }));
        Case("session.pipe", () => With<Sess, ISess, string>(new NetNamedPipeBinding(), PipeA(), c => { c.Inc(); var a = c.Inc(); return a + ":" + c.End(); }));
        Case("session.basic.invalid", () => Ex(() => With<Sess, ISess, string>(new BasicHttpBinding(), Http(), c => "x")));
        Case("duplex.tcp", () => { var a = Tcp(); var b = new NetTcpBinding(SecurityMode.None); var h = Host<Duplex, IDuplex>(b, a); try { var f = new DuplexChannelFactory<IDuplex>(new InstanceContext(new CbImpl()), b, new EndpointAddress(a)); var ch = f.CreateChannel(); try { return ch.Go("hi"); } finally { f.Abort(); } } finally { h.Abort(); } });
        Case("msgcontract.tcp", () => With<Msg, IMsg, string>(new NetTcpBinding(SecurityMode.None), Tcp(), c => { var r = c.Do(new MReq { H = "a", B = "b" }); return r.H + ":" + r.B + ":" + r.N; }));
        Case("msgcontract.basic", () => With<Msg, IMsg, string>(new BasicHttpBinding(), Http(), c => { var r = c.Do(new MReq { H = "a", B = "b" }); return r.H + ":" + r.B + ":" + r.N; }));
        Case("untyped.message", () => With<Msg, IMsg, string>(new NetTcpBinding(SecurityMode.None), Tcp(), c => { var m = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "urn:x", "hello"); var r = c.Any(m); return r.Headers.Action + ":" + r.GetBody<string>() + ":" + r.IsFault + ":" + r.Version; }));

        // Message class
        Case("message.create.empty", () => { var m = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "urn:a"); return m.Version + ":" + m.IsEmpty + ":" + m.IsFault + ":" + m.State + ":" + m.Headers.Action + ":" + m.Headers.Count; });
        Case("message.create.body", () => { var m = Message.CreateMessage(MessageVersion.Soap11, "urn:a", new Person { Name = "x", Age = 3 }); var s = m.ToString(); return s.Replace("\n", "").Replace("  ", ""); });
        Case("message.tostring.soap12", () => { var m = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "urn:a", "str"); m.Headers.To = new Uri("http://x/y"); m.Headers.MessageId = new System.Xml.UniqueId("urn:uuid:1"); return m.ToString().Replace("\r", "").Replace("\n", "").Replace("  ", ""); });
        Case("message.state", () => { var m = Message.CreateMessage(MessageVersion.Soap11, "a", 5); var s0 = m.State; var b = m.GetBody<int>(); var s1 = m.State; try { m.GetBody<int>(); } catch (Exception e) { return s0 + ":" + s1 + ":" + e.GetType().Name + ":" + e.Message; } return "none"; });
        Case("message.buffered", () => { var m = Message.CreateMessage(MessageVersion.Soap11, "a", 5); var bc = m.CreateBufferedCopy(1000); var c1 = bc.CreateMessage(); var c2 = bc.CreateMessage(); return c1.GetBody<int>() + ":" + c2.GetBody<int>() + ":" + bc.BufferSize; });
        Case("message.fault", () => { var f = MessageFault.CreateFault(new FaultCode("Sender", "urn:x"), new FaultReason("oops"), new Detail { Why = "w" }); var m = Message.CreateMessage(MessageVersion.Soap12, "urn:f", f); return m.IsFault + ":" + f.Code.Name + ":" + f.Code.Namespace + ":" + f.Reason.GetMatchingTranslation().Text + ":" + f.HasDetail + ":" + f.GetDetail<Detail>().Why; });
        Case("message.fault.soap11", () => { var f = MessageFault.CreateFault(FaultCode.CreateSenderFaultCode("sub", "urn:s"), "reason"); var m = Message.CreateMessage(MessageVersion.Soap11, "urn:f", f); return m.ToString().Replace("\r", "").Replace("\n", "").Replace("  ", ""); });
        Case("message.headers", () => { var m = Message.CreateMessage(MessageVersion.Soap12, "a", 1); m.Headers.Add(MessageHeader.CreateHeader("h", "urn:ns", "val", true)); m.Headers.Add(MessageHeader.CreateHeader("h2", "urn:ns", 5)); return m.Headers.Count + ":" + m.Headers.FindHeader("h", "urn:ns") + ":" + m.Headers.GetHeader<string>("h", "urn:ns") + ":" + m.Headers.GetHeader<int>(1); });
        Case("message.headers.bad", () => { var m = Message.CreateMessage(MessageVersion.Soap12, "a", 1); return m.Headers.GetHeader<string>("nope", "urn:ns"); });
        Case("message.versions", () => MessageVersion.Soap11 + "|" + MessageVersion.Soap12 + "|" + MessageVersion.Soap11WSAddressing10 + "|" + MessageVersion.Soap12WSAddressing10 + "|" + MessageVersion.None + "|" + MessageVersion.Default + "|" + MessageVersion.Soap12WSAddressingAugust2004.Addressing + "|" + MessageVersion.Soap11.Envelope);
        Case("message.reader", () => { var m = Message.CreateMessage(MessageVersion.Soap12, "a", XmlReader.Create(new StringReader("<x a='1'><y>t</y></x>"))); return m.GetReaderAtBodyContents().ReadOuterXml(); });
        Case("message.writebody", () => { var m = Message.CreateMessage(MessageVersion.Soap12, "a", new Person { Name = "n", Age = 1 }); var sw = new StringWriter(); using (var w = XmlDictionaryWriter.CreateDictionaryWriter(XmlWriter.Create(sw))) { m.WriteBodyContents(w); } return sw.ToString(); });
        Case("message.writemessage", () => { var m = Message.CreateMessage(MessageVersion.Soap12, "urn:a", 42); var ms = new MemoryStream(); using (var w = XmlWriter.Create(ms)) m.WriteMessage(w); return Encoding.UTF8.GetString(ms.ToArray()).TrimStart('﻿'); });

        // Encoders
        Case("encoder.text.roundtrip", () => { var be = new TextMessageEncodingBindingElement(MessageVersion.Soap12WSAddressing10, Encoding.UTF8); var f = be.CreateMessageEncoderFactory(); var e = f.Encoder; var m = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "urn:a", "xé"); var ms = new MemoryStream(); e.WriteMessage(m, ms); var s = Encoding.UTF8.GetString(ms.ToArray()); ms.Position = 0; var m2 = e.ReadMessage(ms, 10000); return s.Replace("\r", "").Replace("\n", "") + "|" + e.ContentType + "|" + e.MediaType + "|" + e.MessageVersion + "|" + m2.GetBody<string>(); });
        Case("encoder.binary.roundtrip", () => { var be = new BinaryMessageEncodingBindingElement(); var e = be.CreateMessageEncoderFactory().Encoder; var m = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "urn:a", "xé"); var ms = new MemoryStream(); e.WriteMessage(m, ms); ms.Position = 0; var m2 = e.ReadMessage(ms, 10000); return Hex(ms.ToArray().Skip(0).Take(12).ToArray()) + "|" + e.ContentType + "|" + m2.GetBody<string>() + "|" + ms.Length; });
        Case("encoder.mtom", () => { var be = new MtomMessageEncodingBindingElement(MessageVersion.Soap12WSAddressing10, Encoding.UTF8); var e = be.CreateMessageEncoderFactory().Encoder; return e.ContentType.Substring(0, 30) + ":" + e.MediaType; });
        Case("encoder.text.charset", () => { var e = new TextMessageEncodingBindingElement(MessageVersion.Soap11, Encoding.Unicode).CreateMessageEncoderFactory().Encoder; return e.ContentType + ":" + e.MessageVersion; });
        Case("encoder.text.badencoding", () => new TextMessageEncodingBindingElement(MessageVersion.Soap11, Encoding.GetEncoding(1252)));
        Case("encoder.reader.quotas", () => { var be = new TextMessageEncodingBindingElement(); return be.ReaderQuotas.MaxDepth + ":" + be.ReaderQuotas.MaxStringContentLength + ":" + be.ReaderQuotas.MaxArrayLength + ":" + be.ReaderQuotas.MaxBytesPerRead + ":" + be.ReaderQuotas.MaxNameTableCharCount + ":" + be.MaxReadPoolSize + ":" + be.MaxWritePoolSize; });
        Case("encoder.text.bad.input", () => { var e = new TextMessageEncodingBindingElement().CreateMessageEncoderFactory().Encoder; var m = e.ReadMessage(new MemoryStream(Encoding.UTF8.GetBytes("not xml")), 100); return m.IsFault; });

        // Bindings and endpoints
        Case("binding.basic.props", () => { var b = new BasicHttpBinding(); return b.Name + ":" + b.Namespace + ":" + b.Scheme + ":" + b.MessageVersion + ":" + b.OpenTimeout + ":" + b.CloseTimeout + ":" + b.SendTimeout + ":" + b.ReceiveTimeout + ":" + b.MaxReceivedMessageSize + ":" + b.MaxBufferSize + ":" + b.TextEncoding.WebName + ":" + b.MessageEncoding + ":" + b.Security.Mode + ":" + b.TransferMode + ":" + b.AllowCookies + ":" + b.BypassProxyOnLocal + ":" + b.UseDefaultWebProxy; });
        Case("binding.tcp.props", () => { var b = new NetTcpBinding(); return b.Name + ":" + b.Scheme + ":" + b.MessageVersion + ":" + b.Security.Mode + ":" + b.Security.Transport.ClientCredentialType + ":" + b.Security.Transport.ProtectionLevel + ":" + b.MaxReceivedMessageSize + ":" + b.MaxConnections + ":" + b.ListenBacklog + ":" + b.PortSharingEnabled + ":" + b.TransferMode + ":" + b.ReliableSession.Enabled + ":" + b.TransactionFlow + ":" + b.TransactionProtocol + ":" + b.HostNameComparisonMode; });
        Case("binding.pipe.props", () => { var b = new NetNamedPipeBinding(); return b.Name + ":" + b.Scheme + ":" + b.MessageVersion + ":" + b.Security.Mode + ":" + b.MaxReceivedMessageSize + ":" + b.MaxConnections + ":" + b.TransferMode + ":" + b.HostNameComparisonMode; });
        Case("binding.wshttp.props", () => { var b = new WSHttpBinding(); return b.Name + ":" + b.Scheme + ":" + b.MessageVersion + ":" + b.Security.Mode + ":" + b.Security.Message.ClientCredentialType + ":" + b.ReliableSession.Enabled + ":" + b.MaxReceivedMessageSize + ":" + b.AllowCookies; });
        Case("binding.elements", () => string.Join(",", new BasicHttpBinding().CreateBindingElements().Select(e => e.GetType().Name).ToArray()) + "|" + string.Join(",", new NetTcpBinding().CreateBindingElements().Select(e => e.GetType().Name).ToArray()) + "|" + string.Join(",", new NetNamedPipeBinding().CreateBindingElements().Select(e => e.GetType().Name).ToArray()) + "|" + string.Join(",", new WSHttpBinding().CreateBindingElements().Select(e => e.GetType().Name).ToArray()) + "|" + string.Join(",", new BasicHttpBinding(BasicHttpSecurityMode.Transport).CreateBindingElements().Select(e => e.GetType().Name).ToArray()) + "|" + string.Join(",", new NetTcpBinding(SecurityMode.None).CreateBindingElements().Select(e => e.GetType().Name).ToArray()));
        Case("binding.basic.https", () => { var b = new BasicHttpBinding(BasicHttpSecurityMode.Transport); return b.Scheme + ":" + b.Security.Mode + ":" + b.Security.Transport.ClientCredentialType; });
        Case("binding.custom.scheme", () => new CustomBinding(new TextMessageEncodingBindingElement(), new HttpTransportBindingElement()).Scheme + "|" + new CustomBinding(new TextMessageEncodingBindingElement(), new HttpsTransportBindingElement()).Scheme + "|" + new CustomBinding(new BinaryMessageEncodingBindingElement(), new TcpTransportBindingElement()).Scheme);
        Case("binding.custom.noTransport", () => new CustomBinding(new TextMessageEncodingBindingElement()).Scheme);
        Case("binding.custom.build", () => { var b = new CustomBinding(new TextMessageEncodingBindingElement(), new HttpTransportBindingElement()); var f = b.BuildChannelFactory<IRequestChannel>(new BindingParameterCollection()); return f.GetType().Name + ":" + f.State; });
        Case("binding.custom.listener", () => { var b = new CustomBinding(new TextMessageEncodingBindingElement(), new HttpTransportBindingElement()); var l = b.BuildChannelListener<IReplyChannel>(new Uri("http://localhost:" + FreePort() + "/x"), new BindingParameterCollection()); return l.GetType().Name + ":" + l.State + ":" + l.Uri.Scheme; });
        Case("binding.timeouts.set", () => { var b = new BasicHttpBinding(); b.OpenTimeout = TimeSpan.Zero; return b.OpenTimeout; });
        Case("binding.timeouts.neg", () => { var b = new BasicHttpBinding(); b.OpenTimeout = TimeSpan.FromSeconds(-1); return b.OpenTimeout; });
        Case("binding.maxrecv.zero", () => { var b = new BasicHttpBinding(); b.MaxReceivedMessageSize = 0; return b.MaxReceivedMessageSize; });
        Case("binding.name.empty", () => { var b = new BasicHttpBinding(); b.Name = ""; return b.Name; });
        Case("binding.context", () => { var b = new BasicHttpBinding(); var ctx = new BindingContext(new CustomBinding(b), new BindingParameterCollection()); return ctx.Binding.Name; });
        Case("endpoint.address", () => { var a = new EndpointAddress("http://localhost/svc"); return a.Uri + ":" + a.IsAnonymous + ":" + a.IsNone + ":" + a.Headers.Count + ":" + a.Identity; });
        Case("endpoint.address.bad", () => new EndpointAddress("not a uri"));
        Case("endpoint.address.relative", () => new EndpointAddress("/relative"));
        Case("endpoint.address.anon", () => EndpointAddress.AnonymousUri + "|" + EndpointAddress.NoneUri);
        Case("endpoint.address.equals", () => new EndpointAddress("http://a/b").Equals(new EndpointAddress("http://A/b")) + ":" + new EndpointAddress("http://a/b").GetHashCode().GetType().Name);
        Case("endpoint.address.identity", () => { var a = new EndpointAddress(new Uri("http://x/y"), EndpointIdentity.CreateDnsIdentity("host")); return a.Identity.IdentityClaim.ClaimType + ":" + a.Identity.IdentityClaim.Resource; });
        Case("endpoint.address.headers", () => { var a = new EndpointAddress(new Uri("http://x/y"), AddressHeader.CreateAddressHeader("n", "urn:ns", 5)); return a.Headers.Count + ":" + a.Headers[0].Name + ":" + a.Headers[0].GetValue<int>(); });
        Case("endpoint.address.tostring", () => new EndpointAddress("http://x/y").ToString() + "|" + new EndpointAddress("net.tcp://h:1/p").ToString());
        Case("endpoint.address.builder", () => { var b = new EndpointAddressBuilder(new EndpointAddress("http://x/y")); b.Uri = new Uri("http://z/w"); return b.ToEndpointAddress().Uri.ToString(); });
        Case("endpoint.service", () => { var e = new ServiceEndpoint(ContractDescription.GetContract(typeof(ISvc)), new BasicHttpBinding(), new EndpointAddress("http://x/y")); return e.Name + ":" + e.Contract.Name + ":" + e.Contract.Namespace + ":" + e.Binding.Name + ":" + e.ListenUriMode + ":" + e.Address; });
        Case("contract.description", () => { var c = ContractDescription.GetContract(typeof(ISvc)); return c.Name + ":" + c.Namespace + ":" + c.ConfigurationName + ":" + c.SessionMode + ":" + c.ContractType.Name + ":" + string.Join(",", c.Operations.Select(o => o.Name + "/" + o.IsOneWay + "/" + o.Messages.Count + "/" + o.Messages[0].Action + "/" + (o.Messages.Count > 1 ? o.Messages[1].Action : "-")).ToArray()); });
        Case("contract.description.fault", () => { var c = ContractDescription.GetContract(typeof(ISvc)); var o = c.Operations.Find("Fail"); return o.Faults.Count + ":" + o.Faults[0].Name + ":" + o.Faults[0].Action + ":" + o.Faults[0].DetailType.Name; });
        Case("contract.description.session", () => { var c = ContractDescription.GetContract(typeof(ISess)); return c.SessionMode + ":" + string.Join(",", c.Operations.Select(o => o.Name + "/" + o.IsInitiating + "/" + o.IsTerminating).ToArray()); });
        Case("contract.description.duplex", () => { var c = ContractDescription.GetContract(typeof(IDuplex)); return c.CallbackContractType.Name + ":" + c.Operations.Count; });
        Case("contract.description.bad", () => ContractDescription.GetContract(typeof(Svc)));
        Case("contract.description.notcontract", () => ContractDescription.GetContract(typeof(IDisposable)));
        Case("contract.messagecontract", () => { var c = ContractDescription.GetContract(typeof(IMsg)); var o = c.Operations.Find("Do"); return o.Messages[0].Body.WrapperName + ":" + o.Messages[0].Headers.Count + ":" + o.Messages[0].MessageType + ":" + o.Messages[1].Body.Parts.Count + ":" + string.Join(",", o.Messages[1].Body.Parts.Select(p => p.Name).ToArray()); });

        // ServiceHost
        Case("host.state", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); var s0 = h.State; h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); h.Open(); var s1 = h.State; var eps = string.Join(",", h.Description.Endpoints.Select(e => e.Address.Uri.Scheme + "/" + e.Binding.Name + "/" + e.Contract.Name).ToArray()); h.Close(); return s0 + ":" + s1 + ":" + h.State + ":" + eps + ":" + h.BaseAddresses.Count + ":" + h.ChannelDispatchers.Count; });
        Case("host.noendpoints", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); try { h.Open(); return h.State + ":" + h.Description.Endpoints.Count; } finally { h.Abort(); } });
        Case("host.default.endpoints", () => { var h = new ServiceHost(typeof(Svc), new Uri("http://localhost:" + FreePort() + "/x")); h.AddDefaultEndpoints(); try { return string.Join(",", h.Description.Endpoints.Select(e => e.Binding.GetType().Name + "/" + e.Contract.Name).ToArray()); } finally { h.Abort(); } });
        Case("host.noservice", () => new ServiceHost(typeof(object), new Uri(Tcp())).Description.Endpoints.Count);
        Case("host.open.twice", () => { var h = Host<Svc, ISvc>(new NetTcpBinding(SecurityMode.None), Tcp()); try { h.Open(); return "none"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } finally { h.Abort(); } });
        Case("host.port.conflict", () => { var a = Tcp(); var h = Host<Svc, ISvc>(new NetTcpBinding(SecurityMode.None), a); try { var h2 = new ServiceHost(typeof(Svc), new Uri(a)); h2.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); h2.Open(); return "none"; } catch (Exception e) { return e.GetType().Name + ":" + (e.InnerException != null ? e.InnerException.GetType().Name : ""); } finally { h.Abort(); } });
        Case("host.pipe.conflict", () => { var a = PipeA(); var h = Host<Svc, ISvc>(new NetNamedPipeBinding(), a); try { var h2 = new ServiceHost(typeof(Svc), new Uri(a)); h2.AddServiceEndpoint(typeof(ISvc), new NetNamedPipeBinding(), ""); h2.Open(); return "none"; } catch (Exception e) { return e.GetType().Name; } finally { h.Abort(); } });
        Case("host.events", () => { var ev = new List<string>(); var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); h.Opening += (s, e) => ev.Add("opening"); h.Opened += (s, e) => ev.Add("opened"); h.Closing += (s, e) => ev.Add("closing"); h.Closed += (s, e) => ev.Add("closed"); h.Open(); h.Close(); return string.Join(",", ev.ToArray()); });
        Case("host.behaviors", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); return string.Join(",", h.Description.Behaviors.Select(b => b.GetType().Name).OrderBy(x => x).ToArray()); });
        Case("host.metadata", () => { var h = new ServiceHost(typeof(Svc), new Uri(Http())); h.AddServiceEndpoint(typeof(ISvc), new BasicHttpBinding(), ""); var smb = new ServiceMetadataBehavior { HttpGetEnabled = true }; h.Description.Behaviors.Add(smb); h.Open(); try { var u = h.BaseAddresses[0]; var s = new WebClient().DownloadString(u + "?wsdl"); return s.Contains("definitions") + ":" + s.Contains("Add") + ":" + s.Length.ToString().Length; } finally { h.Abort(); } });
        Case("host.metadata.mex", () => { var a = Tcp(); var h = new ServiceHost(typeof(Svc), new Uri(a)); h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); h.Description.Behaviors.Add(new ServiceMetadataBehavior()); h.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName, MetadataExchangeBindings.CreateMexTcpBinding(), "mex"); h.Open(); try { var mex = new System.ServiceModel.Description.MetadataExchangeClient(new EndpointAddress(a + "/mex")); var ms = mex.GetMetadata(); return ms.MetadataSections.Count + ":" + ms.MetadataSections[0].Dialect; } finally { h.Abort(); } });
        Case("host.debug.faults", () => { var a = Tcp(); return With<Svc, ISvc, string>(new NetTcpBinding(SecurityMode.None), a, c => { try { c.Boom(); return "none"; } catch (FaultException e) { return e.Message; } }, h => h.Description.Behaviors.Find<ServiceDebugBehavior>().IncludeExceptionDetailInFaults = true); });
        Case("host.throttling", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); var t = new ServiceThrottlingBehavior { MaxConcurrentCalls = 3 }; h.Description.Behaviors.Add(t); h.Open(); try { return h.ChannelDispatchers.OfType<ChannelDispatcher>().First().Endpoints[0].DispatchRuntime.InstanceContextProvider != null; } finally { h.Abort(); } });
        Case("host.singleton", () => { var inst = new Svc(); var a = Tcp(); var b = new NetTcpBinding(SecurityMode.None); var h = new ServiceHost(inst, new Uri(a)); h.AddServiceEndpoint(typeof(ISvc), b, ""); h.Open(); try { return ((Svc)h.SingletonInstance) == inst; } finally { h.Abort(); } });
        Case("host.error.service.exception", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), ""); h.Open(); h.Abort(); return h.State; });
        Case("host.contract.mismatch", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); h.AddServiceEndpoint(typeof(IMsg), new NetTcpBinding(SecurityMode.None), ""); try { h.Open(); return "none"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } finally { h.Abort(); } });
        Case("host.address.relative", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); var ep = h.AddServiceEndpoint(typeof(ISvc), new NetTcpBinding(SecurityMode.None), "sub/path"); var r = ep.Address.Uri.AbsolutePath; h.Abort(); return r; });
        Case("host.address.scheme.mismatch", () => { var h = new ServiceHost(typeof(Svc), new Uri(Tcp())); h.AddServiceEndpoint(typeof(ISvc), new BasicHttpBinding(), "x"); return "none"; });
        Case("host.baseaddress.multiple.same.scheme", () => new ServiceHost(typeof(Svc), new Uri("http://a/b"), new Uri("http://c/d")));
        Case("host.baseaddress.relative", () => new ServiceHost(typeof(Svc), new Uri("/rel", UriKind.Relative)));
        Case("host.abstract.type", () => new ServiceHost(typeof(Stream)).Description.ServiceType.Name);
        Case("host.null.type", () => new ServiceHost((Type)null));

        // ChannelFactory / client
        Case("factory.endpoint", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); return f.Endpoint.Address.Uri + ":" + f.Endpoint.Contract.Name + ":" + f.State + ":" + f.Endpoint.Binding.Name; });
        Case("factory.createchannel.state", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = f.CreateChannel(); var ic = (IClientChannel)c; return ic.State + ":" + f.State + ":" + ic.RemoteAddress.Uri + ":" + (ic.Via != null) + ":" + ic.SessionId; });
        Case("factory.createchannel.noendpoint", () => new ChannelFactory<ISvc>("nope"));
        Case("factory.createchannel.badtype", () => new ChannelFactory<Svc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")));
        Case("factory.createchannel.config", () => new ChannelFactory<ISvc>(new BasicHttpBinding()).CreateChannel());
        Case("factory.open.twice", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); f.Open(); f.Open(); var s = f.State; f.Close(); return s; });
        Case("factory.close.state", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); f.Close(); try { f.Open(); } catch (Exception e) { return f.State + ":" + e.GetType().Name; } return "none"; });
        Case("factory.credentials", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); f.Credentials.UserName.UserName = "u"; f.Credentials.UserName.Password = "p"; return f.Credentials.UserName.UserName + ":" + (f.Credentials.ClientCertificate != null) + ":" + f.Credentials.ServiceCertificate.Authentication.CertificateValidationMode; });
        Case("factory.behaviors", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); return string.Join(",", f.Endpoint.Behaviors.Select(b => b.GetType().Name).ToArray()) + "|" + string.Join(",", f.Endpoint.Contract.Behaviors.Select(b => b.GetType().Name).ToArray()) + "|" + string.Join(",", f.Endpoint.Contract.Operations.Select(o => string.Join("+", o.Behaviors.Select(b => b.GetType().Name).ToArray())).ToArray()); });
        Case("factory.proxy.type", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = f.CreateChannel(); return System.Runtime.Remoting.RemotingServices.IsTransparentProxy(c) + ":" + (c is IClientChannel) + ":" + (c is IContextChannel) + ":" + (c is ICommunicationObject) + ":" + (c is IDisposable); });
        Case("channel.abort.state", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = (IClientChannel)f.CreateChannel(); c.Abort(); return c.State; });
        Case("channel.close.unopened", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = (IClientChannel)f.CreateChannel(); c.Close(); return c.State; });
        Case("channel.events", () => { var ev = new List<string>(); var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = (IClientChannel)f.CreateChannel(); c.Opening += (s, e) => ev.Add("opening"); c.Opened += (s, e) => ev.Add("opened"); c.Closing += (s, e) => ev.Add("closing"); c.Closed += (s, e) => ev.Add("closed"); c.Open(); c.Close(); return string.Join(",", ev.ToArray()); });
        Case("channel.operationtimeout", () => { var f = new ChannelFactory<ISvc>(new BasicHttpBinding(), new EndpointAddress("http://localhost/x")); var c = (IClientChannel)f.CreateChannel(); return c.OperationTimeout; });
        Case("operationcontextscope", () => { var a = Tcp(); return With<Svc, ISvc, string>(new NetTcpBinding(SecurityMode.None), a, c => { using (new OperationContextScope((IContextChannel)c)) { OperationContext.Current.OutgoingMessageHeaders.Add(MessageHeader.CreateHeader("h", "urn:x", "v")); return OperationContext.Current != null ? c.Ctx() : "n"; } }); });
        Case("operationcontext.current.null", () => OperationContext.Current == null);

        // Faults / exceptions
        Case("fault.exception.ctor", () => { var e = new FaultException("m"); return e.Message + ":" + e.Reason + ":" + e.Code.Name + ":" + e.Code.IsSenderFault + ":" + e.Action + ":" + e.HResult.ToString("x"); });
        Case("fault.exception.code", () => { var e = new FaultException("m", new FaultCode("c", "urn:ns", new FaultCode("sub"))); return e.Code.Name + ":" + e.Code.Namespace + ":" + e.Code.SubCode.Name + ":" + e.Code.SubCode.Namespace; });
        Case("fault.exception.reason", () => { var r = new FaultReason(new[] { new FaultReasonText("en", "en-US"), new FaultReasonText("pl", "pl-PL") }); return r.Translations.Count + ":" + r.GetMatchingTranslation(new CultureInfo("pl-PL")).Text + ":" + r.GetMatchingTranslation(new CultureInfo("de")).Text + ":" + r.ToString(); });
        Case("fault.exception.reason.empty", () => new FaultReason(new FaultReasonText[0]));
        Case("fault.exception.generic", () => { var e = new FaultException<Detail>(new Detail { Why = "w" }); return e.Message + ":" + e.Reason + ":" + e.Detail.Why + ":" + e.Code.Name; });
        Case("fault.exception.generic.null", () => new FaultException<Detail>(null));
        Case("fault.exception.createmessagefault", () => { var e = new FaultException<Detail>(new Detail { Why = "w" }, "r", new FaultCode("c")); var f = e.CreateMessageFault(); return f.Code.Name + ":" + f.HasDetail + ":" + f.GetDetail<Detail>().Why; });
        Case("exception.communication", () => new CommunicationException("m").Message + ":" + new CommunicationException().Message + ":" + new CommunicationObjectFaultedException().Message + ":" + new CommunicationObjectAbortedException().Message + ":" + new EndpointNotFoundException().Message + ":" + new ProtocolException().Message + ":" + new ServerTooBusyException().Message + ":" + new ActionNotSupportedException().Message + ":" + new AddressAlreadyInUseException().Message + ":" + new AddressAccessDeniedException().Message + ":" + new ChannelTerminatedException().Message + ":" + new QuotaExceededException().Message + ":" + new InvalidMessageContractException().Message + ":" + new MessageHeaderException("x").Message + ":" + new PoisonMessageException().Message + ":" + new FaultException().Message + ":" + new SecurityNegotiationException().Message);
        Case("exception.communication.hresult", () => new CommunicationException().HResult.ToString("x") + ":" + new EndpointNotFoundException().HResult.ToString("x") + ":" + new TimeoutException().HResult.ToString("x") + ":" + new CommunicationObjectFaultedException().HResult.ToString("x") + ":" + new FaultException().HResult.ToString("x") + ":" + new ProtocolException().HResult.ToString("x"));
        Case("exception.hierarchy", () => typeof(EndpointNotFoundException).BaseType.Name + ":" + typeof(CommunicationObjectFaultedException).BaseType.Name + ":" + typeof(FaultException<>).BaseType.Name + ":" + typeof(FaultException).BaseType.Name + ":" + typeof(ProtocolException).BaseType.Name + ":" + typeof(ServerTooBusyException).BaseType.Name + ":" + typeof(AddressAlreadyInUseException).BaseType.Name + ":" + typeof(QuotaExceededException).BaseType.Name);
        Case("exception.serialization", () => { var e = new FaultException<Detail>(new Detail { Why = "ser" }, "reason"); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); try { bf.Serialize(ms, e); } catch (Exception x) { return x.GetType().Name; } ms.Position = 0; var e2 = (FaultException<Detail>)bf.Deserialize(ms); return e2.Detail.Why + ":" + e2.Message; });

        // Misc types
        Case("uniqueid", () => { var u = new UniqueId("urn:uuid:x"); var g = new UniqueId(new Guid("11111111-2222-3333-4444-555555555555")); return u + "|" + g + "|" + u.IsGuid + "|" + g.IsGuid + "|" + u.Equals(new UniqueId("urn:uuid:x")) + "|" + g.CharArrayLength + "|" + new UniqueId().IsGuid; });
        Case("uniqueid.bad", () => new UniqueId((string)null));
        Case("uniqueid.empty", () => new UniqueId(""));
        Case("faultcode", () => { var c = FaultCode.CreateSenderFaultCode(new FaultCode("x")); var d = FaultCode.CreateReceiverFaultCode("y", "urn:ns"); return c.Name + ":" + c.IsSenderFault + ":" + c.IsReceiverFault + ":" + c.IsPredefinedFault + ":" + c.SubCode.Name + ":" + d.Name + ":" + d.SubCode.Namespace; });
        Case("faultcode.bad", () => new FaultCode(""));
        Case("faultcode.null", () => new FaultCode(null));
        Case("action.names", () => { var c = ContractDescription.GetContract(typeof(ISvc)); return c.Operations.Find("Add").Messages[0].Action + "|" + c.Operations.Find("Add").Messages[1].Action; });
        Case("xmlqname", () => new XmlQualifiedName("a", "urn:b").ToString() + "|" + new System.Xml.XmlQualifiedName().IsEmpty);
        Case("datacontract.person", () => { var s = new DataContractSerializer(typeof(Person)); var ms = new MemoryStream(); s.WriteObject(ms, new Person { Name = "n", Age = 2, Born = null }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("bindingelement.clone", () => { var e = new TextMessageEncodingBindingElement(MessageVersion.Soap11, Encoding.UTF8); var c = (TextMessageEncodingBindingElement)e.Clone(); return c.MessageVersion + ":" + c.WriteEncoding.WebName + ":" + (c != e); });
        Case("bindingelement.http.props", () => { var e = new HttpTransportBindingElement(); return e.Scheme + ":" + e.MaxReceivedMessageSize + ":" + e.MaxBufferSize + ":" + e.AllowCookies + ":" + e.AuthenticationScheme + ":" + e.TransferMode + ":" + e.KeepAliveEnabled + ":" + e.ManualAddressing + ":" + e.BypassProxyOnLocal + ":" + e.UseDefaultWebProxy + ":" + e.HostNameComparisonMode + ":" + e.MaxBufferPoolSize + ":" + e.UnsafeConnectionNtlmAuthentication; });
        Case("bindingelement.tcp.props", () => { var e = new TcpTransportBindingElement(); return e.Scheme + ":" + e.MaxReceivedMessageSize + ":" + e.MaxBufferSize + ":" + e.ConnectionBufferSize + ":" + e.ListenBacklog + ":" + e.MaxPendingConnections + ":" + e.MaxPendingAccepts + ":" + e.PortSharingEnabled + ":" + e.TeredoEnabled + ":" + e.ConnectionPoolSettings.IdleTimeout + ":" + e.ConnectionPoolSettings.MaxOutboundConnectionsPerEndpoint + ":" + e.ConnectionPoolSettings.LeaseTimeout + ":" + e.TransferMode; });
        Case("bindingelement.pipe.props", () => { var e = new NamedPipeTransportBindingElement(); return e.Scheme + ":" + e.MaxReceivedMessageSize + ":" + e.MaxBufferSize + ":" + e.ConnectionBufferSize + ":" + e.MaxPendingConnections + ":" + e.HostNameComparisonMode + ":" + e.ConnectionPoolSettings.IdleTimeout; });
        Case("bindingelement.binary.props", () => { var e = new BinaryMessageEncodingBindingElement(); return e.MessageVersion + ":" + e.MaxSessionSize + ":" + e.MaxReadPoolSize + ":" + e.MaxWritePoolSize + ":" + e.CompressionFormat + ":" + e.ReaderQuotas.MaxDepth; });
        Case("bindingelement.security.transport", () => { var e = SecurityBindingElement.CreateUserNameOverTransportBindingElement(); return e.MessageSecurityVersion + ":" + e.DefaultAlgorithmSuite + ":" + e.IncludeTimestamp + ":" + e.SecurityHeaderLayout + ":" + e.GetType().Name; });
        Case("bindingelement.security.ssl", () => { var e = new SslStreamSecurityBindingElement(); return e.RequireClientCertificate + ":" + e.GetType().Name; });
        Case("bindingelement.windowsstream", () => { var e = new WindowsStreamSecurityBindingElement(); return e.ProtectionLevel + ":" + e.GetType().Name; });
        Case("bindingelement.reliable", () => { var e = new ReliableSessionBindingElement(); return e.Ordered + ":" + e.InactivityTimeout + ":" + e.MaxPendingChannels + ":" + e.MaxRetryCount + ":" + e.MaxTransferWindowSize + ":" + e.ReliableMessagingVersion + ":" + e.AcknowledgementInterval + ":" + e.FlowControlEnabled; });
        Case("bindingelement.transaction", () => { var e = new TransactionFlowBindingElement(); return e.TransactionProtocol; });
        Case("bindingelement.oneway", () => { var e = new OneWayBindingElement(); return e.MaxAcceptedChannels + ":" + e.PacketRoutable + ":" + e.ChannelPoolSettings.MaxOutboundChannelsPerEndpoint; });
        Case("bindingelement.compositeduplex", () => new CompositeDuplexBindingElement().ClientBaseAddress == null);
        Case("bindingelement.privacy", () => new PrivacyNoticeBindingElement().Url == null);
        Case("securitybinding.version", () => MessageSecurityVersion.Default + "|" + MessageSecurityVersion.WSSecurity10WSTrustFebruary2005WSSecureConversationFebruary2005WSSecurityPolicy11BasicSecurityProfile10 + "|" + MessageSecurityVersion.WSSecurity11WSTrust13WSSecureConversation13WSSecurityPolicy12BasicSecurityProfile10);
        Case("algorithmsuite", () => SecurityAlgorithmSuite.Default.DefaultSymmetricKeyLength + ":" + SecurityAlgorithmSuite.Basic256.DefaultSymmetricKeyLength + ":" + SecurityAlgorithmSuite.Basic128.DefaultDigestAlgorithm + ":" + SecurityAlgorithmSuite.TripleDes.DefaultSignatureKeyDerivationLength);
        Case("endpointidentity", () => { var d = EndpointIdentity.CreateDnsIdentity("h"); var s = EndpointIdentity.CreateSpnIdentity("spn/x"); var u = EndpointIdentity.CreateUpnIdentity("a@b"); return d.IdentityClaim.ClaimType + "|" + s.IdentityClaim.ClaimType + "|" + u.IdentityClaim.ClaimType + "|" + d.Equals(EndpointIdentity.CreateDnsIdentity("h")) + "|" + d.GetHashCode().GetType().Name; });
        Case("wsdl.exporter", () => { var c = ContractDescription.GetContract(typeof(ISvc)); var ex = new WsdlExporter(); ex.ExportContract(c); return ex.GetGeneratedMetadata().MetadataSections.Count + ":" + ex.Errors.Count; });
        Case("wsdl.exporter.endpoint", () => { var ex = new WsdlExporter(); ex.ExportEndpoint(new ServiceEndpoint(ContractDescription.GetContract(typeof(ISvc)), new BasicHttpBinding(), new EndpointAddress("http://x/y"))); var ms = ex.GetGeneratedMetadata(); var sw = new StringWriter(); foreach (var sec in ms.MetadataSections) { var wsdl = sec.Metadata as System.Web.Services.Description.ServiceDescription; if (wsdl != null) { wsdl.Write(sw); } } var s = sw.ToString(); return ms.MetadataSections.Count + ":" + s.Length.ToString().Length + ":" + s.Contains("BasicHttpBinding_ISvc") + ":" + s.Contains("soap:address"); });
        Case("wsdl.exporter.names", () => { var ex = new WsdlExporter(); ex.ExportEndpoint(new ServiceEndpoint(ContractDescription.GetContract(typeof(ISvc)), new BasicHttpBinding(), new EndpointAddress("http://x/y"))); var sw = new StringWriter(); foreach (var sec in ex.GetGeneratedMetadata().MetadataSections) { var wsdl = sec.Metadata as System.Web.Services.Description.ServiceDescription; if (wsdl != null) { sw.Write(wsdl.TargetNamespace + ":" + wsdl.Name + ":" + string.Join(",", wsdl.Messages.Cast<System.Web.Services.Description.Message>().Select(m => m.Name).OrderBy(x => x).ToArray()) + ":" + string.Join(",", wsdl.PortTypes.Cast<System.Web.Services.Description.PortType>().Select(m => m.Name).ToArray()) + ";"); } } return sw.ToString(); });
        Case("httpuri.helpers", () => { var u = new Uri("http://localhost/svc"); return UriSchemeKey.Equals(null, null).ToString(); });
        Console.Out.Flush(); Environment.Exit(0);
    }
}
class UriSchemeKey { public static bool Equals(object a, object b) { return true; } }
