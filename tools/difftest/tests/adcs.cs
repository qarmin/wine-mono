using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

// DataContractSerializer, DataContractJsonSerializer, XsdDataContractExporter/Importer, XmlSerializer: output text, round trips, contract validation exception texts.
public enum Color { Red, [EnumMember(Value = "grn")] Green, Blue }
[DataContract] public enum DcColor { [EnumMember] Red, [EnumMember(Value = "grn")] Green, Blue }
[Flags] public enum Fl { A = 1, B = 2, C = 4 }
[DataContract(Name = "Pt", Namespace = "urn:pt")] public class Pt { [DataMember(Order = 1)] public int X; [DataMember(Order = 0)] public int Y; [DataMember(Name = "Lbl", EmitDefaultValue = false)] public string Label; [DataMember(IsRequired = true)] public double Req; }
[DataContract] public class Base { [DataMember] public string B = "b"; }
[DataContract] public class Derived : Base { [DataMember] public string D = "d"; }
[DataContract] [KnownType(typeof(Derived))] public class Holder { [DataMember] public Base Item; [DataMember] public object Any; }
[DataContract] public class Plain { [DataMember] public int I; [DataMember] public string S; [DataMember] public DateTime Dt; [DataMember] public Guid G; [DataMember] public TimeSpan Ts; [DataMember] public decimal M; [DataMember] public byte[] Bytes; [DataMember] public int? N; [DataMember] public char C; [DataMember] public Uri U; [DataMember] public XmlQualifiedName Q; [DataMember] public DateTimeOffset Dto; [DataMember] public float F; [DataMember] public double D; [DataMember] public Color E; [DataMember] public long L; [DataMember] public ulong UL; [DataMember] public bool B; }
public class NoAttr { public int A; public string B { get; set; } private int hidden = 5; public int Hidden { get { return hidden; } } public int ReadOnly { get { return 1; } } }
public class Poco { public int A; public string B; public List<int> L; public int[] Arr; public Dictionary<string, int> D; }
[Serializable] public class Ser { public int A = 1; [NonSerialized] public int B = 2; private string c = "c"; public string C { get { return c; } } }
[Serializable] public class SerCb : IDeserializationCallback { public int A = 1; [NonSerialized] public int Done; public void OnDeserialization(object s) { Done = 7; } [OnSerializing] void Os(StreamingContext c) { A++; } [OnDeserialized] void Od(StreamingContext c) { Done += 100; } }
[DataContract] public class Cb { [DataMember] public int A = 1; public string Log = ""; [OnSerializing] void a(StreamingContext c) { Log += "ing;"; } [OnSerialized] void b(StreamingContext c) { Log += "ed;"; } [OnDeserializing] void c(StreamingContext c) { Log += "deing;"; } [OnDeserialized] void d(StreamingContext c) { Log += "deed;"; } }
[DataContract] public class Ext : IExtensibleDataObject { [DataMember] public int A; public ExtensionDataObject ExtensionData { get; set; } }
[DataContract(IsReference = true)] public class Node { [DataMember] public string Name; [DataMember] public Node Next; [DataMember] public Node Self; }
[DataContract] public class Coll { [DataMember] public List<int> L = new List<int> { 1, 2 }; [DataMember] public int[] A = { 3 }; [DataMember] public Dictionary<string, int> D = new Dictionary<string, int> { { "k", 1 } }; [DataMember] public HashSet<string> H = new HashSet<string> { "h" }; [DataMember] public Collection<string> Co = new Collection<string> { "c" }; [DataMember] public int[][] J = { new[] { 1 }, new[] { 2, 3 } }; [DataMember] public Queue<int> Q = new Queue<int>(new[] { 1 }); [DataMember] public ArrayList Al = new ArrayList { 1, "x" }; [DataMember] public Hashtable Ht = new Hashtable { { "a", 1 } }; [DataMember] public Stack<int> St = new Stack<int>(new[] { 1, 2 }); [DataMember] public SortedList<int, string> Sl = new SortedList<int, string> { { 2, "b" }, { 1, "a" } }; [DataMember] public LinkedList<int> Ll = new LinkedList<int>(new[] { 5 }); }
[CollectionDataContract(Name = "Items", ItemName = "It", Namespace = "urn:c")] public class MyList : List<int> { }
[CollectionDataContract(Name = "Map", ItemName = "E", KeyName = "K", ValueName = "V")] public class MyDict : Dictionary<string, int> { }
public class PropsDc { [DataMember] public int A { get; set; } [DataMember] public int B { get; private set; } [DataMember] public int C { get { return 1; } } }
[DataContract] public class DupNames { [DataMember(Name = "x")] public int A; [DataMember(Name = "x")] public int B; }
[DataContract] public class StaticM { [DataMember] public static int S; }
[DataContract] public class IndexerM { [DataMember] public int this[int i] { get { return 0; } set { } } }
[DataContract] public class Opened<T> { [DataMember] public T V; }
[DataContract(Name = "G{0}Of{1}", Namespace = "urn:g")] public class Gen2<T, U> { [DataMember] public T A; [DataMember] public U B; }
public interface IFoo { }
[DataContract] public class WithIface { [DataMember] public IFoo F; }
[DataContract] public class Rd : ISerializable { public int A = 5; public Rd() { } protected Rd(SerializationInfo i, StreamingContext c) { A = i.GetInt32("a"); } public void GetObjectData(SerializationInfo i, StreamingContext c) { i.AddValue("a", A * 2); } }
public class XRoot { [XmlAttribute("at")] public string At; [XmlElement("el", Order = 1)] public int El; [XmlArray("arr")] [XmlArrayItem("i")] public List<string> Arr; [XmlText] public string Text; [XmlIgnore] public int Ign; [XmlElement(IsNullable = true)] public string Nul; [DefaultValue(5)] public int Def = 5; public Color Col; [XmlElement("dt", DataType = "date")] public DateTime D; public Fl Flags; [XmlElement(Namespace = "urn:x")] public string Ns; }
public class XBase { public int B; }
[XmlInclude(typeof(XDer))] public class XHolder { public XBase Item; public object Obj; }
public class XDer : XBase { public int D; }
public class XChoice { [XmlChoiceIdentifier("Kind")] [XmlElement("a", typeof(int))] [XmlElement("b", typeof(string))] public object Value; [XmlIgnore] public XKind Kind; }
public enum XKind { a, b }
[XmlRoot("root", Namespace = "urn:r", IsNullable = false)] public class XRootAttr { public int V; }
[XmlType("TypeName", Namespace = "urn:t")] public class XTyped { public int V; }
public class XEnum { [XmlEnum("one")] public EnumX E; }
public enum EnumX { [XmlEnum("one")] One, [XmlEnum("two")] Two }
public class XNoCtor { public int A; public XNoCtor(int a) { A = a; } }
public abstract class XAbs { public int A; }
public class XIface { public IFoo F; }
public class XDict { public Dictionary<string, int> D; }
public class XCycle { public XCycle Next; public int V; }
public class XReadOnly { public int A { get { return 1; } } public List<int> L = new List<int>(); public List<int> Rl { get { return L; } } }
public class XAnyEl { [XmlAnyElement] public XmlElement[] Any; [XmlAnyAttribute] public XmlAttribute[] AnyA; }
public class XDup { [XmlElement("a")] public int A; [XmlElement("a")] public int B; }
public class XIgnoreOnly { [XmlIgnore] public int A; }
public struct XStruct { public int A; public string B; }
public class XSpec { public int A; [XmlIgnore] public bool ASpecified; public int B; public bool ShouldSerializeB() { return false; } }
public class XNullable { public int? A; public int? B = 3; [XmlElement(IsNullable = true)] public int? C; }
public class XList : List<string> { public int Extra; }
public class XNested { public class Inner { public int A; } public Inner I = new Inner(); }

class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
    }
    static string Dc(object o, params Type[] known) { var s = new DataContractSerializer(o.GetType(), known); var ms = new MemoryStream(); s.WriteObject(ms, o); return Encoding.UTF8.GetString(ms.ToArray()); }
    static string DcIdent(object o, params Type[] known) { var s = new DataContractSerializer(o.GetType(), known); var ms = new MemoryStream(); var w = XmlWriter.Create(ms, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true }); s.WriteObject(w, o); w.Flush(); return Encoding.UTF8.GetString(ms.ToArray()); }
    static object DcRt(object o, params Type[] known) { var s = new DataContractSerializer(o.GetType(), known); var ms = new MemoryStream(); s.WriteObject(ms, o); ms.Position = 0; return s.ReadObject(ms); }
    static T DcRead<T>(string xml) { var s = new DataContractSerializer(typeof(T)); return (T)s.ReadObject(XmlReader.Create(new StringReader(xml))); }
    static string Js(object o, params Type[] known) { var s = new DataContractJsonSerializer(o.GetType(), known); var ms = new MemoryStream(); s.WriteObject(ms, o); return Encoding.UTF8.GetString(ms.ToArray()); }
    static T JsRead<T>(string json) { var s = new DataContractJsonSerializer(typeof(T)); return (T)s.ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(json))); }
    static string Xs(object o, params Type[] extra) { var s = new XmlSerializer(o.GetType(), extra); var sw = new StringWriter(); s.Serialize(sw, o); return sw.ToString(); }
    static string Xs(object o, XmlSerializerNamespaces ns) { var s = new XmlSerializer(o.GetType()); var sw = new StringWriter(); s.Serialize(sw, o, ns); return sw.ToString(); }
    static T XRead<T>(string xml) { return (T)new XmlSerializer(typeof(T)).Deserialize(new StringReader(xml)); }

    static void Main() {
        var plain = new Plain { I = 5, S = "a<b&c", Dt = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), G = new Guid("11111111-2222-3333-4444-555555555555"), Ts = TimeSpan.FromSeconds(90.5), M = 1.50m, Bytes = new byte[] { 1, 2, 3 }, N = null, C = 'x', U = new Uri("http://a/b?c=d"), Q = new XmlQualifiedName("n", "urn:q"), Dto = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)), F = 1.1f, D = 0.1 + 0.2, E = Color.Green, L = long.MinValue, UL = ulong.MaxValue, B = true };
        Case("dcs.plain", () => Dc(plain));
        Case("dcs.plain.rt", () => { var p = (Plain)DcRt(plain); return p.S + "|" + p.Dt.Kind + p.Dt.Ticks + "|" + p.Dto + "|" + p.Q + "|" + p.E + "|" + p.D.ToString("R") + "|" + p.U; });
        Case("dcs.plain.indent", () => DcIdent(plain));
        Case("dcs.plain.dtkinds", () => Dc(new Plain { Dt = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Local) }).Contains("Dt") + "|" + Dc(new Plain { Dt = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Unspecified) }).Substring(0, 120));
        Case("dcs.plain.nulls", () => Dc(new Plain()));
        Case("dcs.pt", () => Dc(new Pt { X = 1, Y = 2, Label = "l", Req = 1.5 }));
        Case("dcs.pt.emitdefault", () => Dc(new Pt { Req = 1 }));
        Case("dcs.pt.req.missing", () => DcRead<Pt>("<Pt xmlns='urn:pt'><Y>1</Y></Pt>").Y);
        Case("dcs.pt.order.wrong", () => { var p = DcRead<Pt>("<Pt xmlns='urn:pt'><X>1</X><Y>2</Y><Req>3</Req></Pt>"); return p.X + "," + p.Y + "," + p.Req; });
        Case("dcs.pt.unknown", () => { var p = DcRead<Pt>("<Pt xmlns='urn:pt'><Y>2</Y><X>1</X><Zzz>9</Zzz><Req>3</Req></Pt>"); return p.X + "," + p.Y + "," + p.Req; });
        Case("dcs.pt.wrongns", () => DcRead<Pt>("<Pt xmlns='urn:other'><Y>1</Y></Pt>").Y);
        Case("dcs.pt.wrongname", () => DcRead<Pt>("<Qt xmlns='urn:pt'><Y>1</Y></Qt>").Y);
        Case("dcs.pt.badvalue", () => DcRead<Pt>("<Pt xmlns='urn:pt'><Y>abc</Y><X>1</X><Req>1</Req></Pt>").Y);
        Case("dcs.pt.overflow", () => DcRead<Pt>("<Pt xmlns='urn:pt'><Y>99999999999</Y><X>1</X><Req>1</Req></Pt>").Y);
        Case("dcs.pt.empty.value", () => DcRead<Pt>("<Pt xmlns='urn:pt'><Y></Y><X>1</X><Req>1</Req></Pt>").Y);
        Case("dcs.pt.nil", () => DcRead<Pt>("<Pt xmlns='urn:pt' xmlns:i='http://www.w3.org/2001/XMLSchema-instance'><Y i:nil='true'/><X>1</X><Req>1</Req></Pt>").Y);
        Case("dcs.pt.nil.root", () => DcRead<Pt>("<Pt xmlns='urn:pt' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:nil='true'/>"));
        Case("dcs.pt.empty.doc", () => DcRead<Pt>(""));
        Case("dcs.pt.malformed", () => DcRead<Pt>("<Pt xmlns='urn:pt'><Y>1</Pt>"));
        Case("dcs.null.obj", () => { var s = new DataContractSerializer(typeof(Pt)); var ms = new MemoryStream(); s.WriteObject(ms, null); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.wrongtype", () => { var s = new DataContractSerializer(typeof(Pt)); s.WriteObject(new MemoryStream(), new Base()); return 0; });
        Case("dcs.derived.unknown", () => Dc(new Holder { Item = new Derived() }));
        Case("dcs.derived.known", () => Dc(new Holder { Item = new Derived { B = "x", D = "y" } }));
        Case("dcs.derived.rt", () => ((Holder)DcRt(new Holder { Item = new Derived { B = "x", D = "y" } })).Item.GetType().Name);
        Case("dcs.any.known", () => Dc(new Holder { Any = new Derived() }));
        Case("dcs.any.primitive", () => Dc(new Holder { Any = 5 }) + "|" + Dc(new Holder { Any = "s" }) + "|" + Dc(new Holder { Any = new[] { 1, 2 } }) + "|" + Dc(new Holder { Any = DateTime.MinValue }));
        Case("dcs.any.unknown", () => Dc(new Holder { Any = new Pt() }));
        Case("dcs.any.enum", () => Dc(new Holder { Any = Color.Red }, typeof(Color)));
        Case("dcs.known.extra", () => Dc(new Holder { Any = new Pt() }, typeof(Pt)));
        Case("dcs.known.dup", () => Dc(new Holder { Any = new Pt() }, typeof(Pt), typeof(Pt)));
        Case("dcs.known.conflict", () => Dc(new Holder { Any = new Pt() }, typeof(Pt), typeof(Gen2<int, int>), typeof(Opened<Pt>)));
        Case("dcs.noattr", () => Dc(new NoAttr()));
        Case("dcs.noattr.rt", () => ((NoAttr)DcRt(new NoAttr { A = 1, B = "x" })).B);
        Case("dcs.poco", () => Dc(new Poco { A = 1, B = "b", L = new List<int> { 1, 2 }, Arr = new[] { 3 }, D = new Dictionary<string, int> { { "k", 1 } } }));
        Case("dcs.ser", () => Dc(new Ser()));
        Case("dcs.ser.rt", () => { var s = (Ser)DcRt(new Ser { A = 9 }); return s.A + "," + s.B + "," + s.C; });
        Case("dcs.sercb", () => Dc(new SerCb()) + "|" + ((SerCb)DcRt(new SerCb())).Done);
        Case("dcs.cb", () => { var c = new Cb(); var s = new DataContractSerializer(typeof(Cb)); var ms = new MemoryStream(); s.WriteObject(ms, c); ms.Position = 0; var d = (Cb)s.ReadObject(ms); return c.Log + "|" + d.Log; });
        Case("dcs.ext", () => { var x = DcRead<Ext>("<Ext xmlns='http://schemas.datacontract.org/2004/07/'><A>1</A><Zz>2</Zz><Q><R>3</R></Q></Ext>"); var s = new DataContractSerializer(typeof(Ext)); var ms = new MemoryStream(); s.WriteObject(ms, x); return x.ExtensionData != null ? Encoding.UTF8.GetString(ms.ToArray()) : "none"; });
        Case("dcs.ref", () => { var n = new Node { Name = "a" }; n.Next = new Node { Name = "b", Next = n }; n.Self = n; return Dc(n); });
        Case("dcs.ref.rt", () => { var n = new Node { Name = "a" }; n.Self = n; n.Next = new Node { Name = "b", Next = n }; var r = (Node)DcRt(n); return (r.Self == r) + "," + (r.Next.Next == r); });
        Case("dcs.ref.preserve", () => { var s = new DataContractSerializer(typeof(Pt), null, int.MaxValue, false, true, null); var p = new Pt(); var ms = new MemoryStream(); s.WriteObject(ms, new[] { p, p }.Length == 2 ? p : null); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.ref.preserve.arr", () => { var s = new DataContractSerializer(typeof(Pt[]), null, int.MaxValue, false, true, null); var p = new Pt(); var ms = new MemoryStream(); s.WriteObject(ms, new[] { p, p }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.cycle.noref", () => { var b = new Base(); var s = new DataContractSerializer(typeof(Holder), new[] { typeof(Base) }); var h = new Holder(); h.Any = h; s.WriteObject(new MemoryStream(), h); return 0; });
        Case("dcs.maxitems", () => { var s = new DataContractSerializer(typeof(int[]), null, 2, false, false, null); s.WriteObject(new MemoryStream(), new[] { 1, 2, 3, 4, 5, 6 }); return 0; });
        Case("dcs.maxitems.read", () => { var s = new DataContractSerializer(typeof(int[]), null, 2, false, false, null); var ms = new MemoryStream(); new DataContractSerializer(typeof(int[])).WriteObject(ms, new[] { 1, 2, 3, 4, 5, 6 }); ms.Position = 0; return s.ReadObject(ms); });
        Case("dcs.ignoreext", () => { var s = new DataContractSerializer(typeof(Ext), null, int.MaxValue, true, false, null); var o = (Ext)s.ReadObject(XmlReader.Create(new StringReader("<Ext xmlns='http://schemas.datacontract.org/2004/07/'><A>1</A><Zz>2</Zz></Ext>"))); return o.ExtensionData == null; });
        Case("dcs.coll", () => Dc(new Coll()));
        Case("dcs.coll.rt", () => { var c = (Coll)DcRt(new Coll()); return string.Join(",", c.L.Select(x => x.ToString()).ToArray()) + "|" + c.D["k"] + "|" + string.Join(",", c.St.Select(x => x.ToString()).ToArray()) + "|" + c.Sl[2] + "|" + c.Ll.First.Value + "|" + c.Al.Count + "|" + c.Ht["a"] + "|" + c.J[1].Length; });
        Case("dcs.mylist", () => Dc(new MyList { 1, 2 }));
        Case("dcs.mydict", () => Dc(new MyDict { { "a", 1 } }));
        Case("dcs.mylist.rt", () => ((MyList)DcRt(new MyList { 1, 2 })).Count);
        Case("dcs.dict.top", () => Dc(new Dictionary<string, int> { { "a", 1 }, { "b", 2 } }));
        Case("dcs.dict.keyed", () => Dc(new Dictionary<int, Pt> { { 1, new Pt() } }));
        Case("dcs.list.top", () => Dc(new List<string> { "a", null, "c" }));
        Case("dcs.list.nullable", () => Dc(new List<int?> { 1, null }));
        Case("dcs.array.top", () => Dc(new[] { 1, 2 }) + "|" + Dc(new string[0]) + "|" + Dc(new[] { new[] { 1 } }));
        Case("dcs.bytes.top", () => Dc(new byte[] { 1, 2, 3 }) + "|" + Dc(new byte[0]));
        Case("dcs.prims.top", () => string.Join("|", new object[] { 1, "s", 1.5, true, 'c', (byte)1, (sbyte)-1, (short)2, (ushort)3, 4u, 5L, 6UL, 1.5f, 2.5m, Guid.Empty, TimeSpan.Zero, DateTime.MinValue, new Uri("http://x/"), new XmlQualifiedName("a", "b"), DBNull.Value == null ? null : "n" }.Where(o => o != null).Select(o => { try { return Dc(o); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.enum.plain", () => Dc(new Holder { Any = Color.Green }, typeof(Color)));
        Case("dcs.enum.dc", () => Dc(new Holder { Any = DcColor.Green }, typeof(DcColor)));
        Case("dcs.enum.dc.top", () => Dc(DcColor.Green) + "|" + Dc(DcColor.Blue));
        Case("dcs.enum.dc.read.bad", () => new DataContractSerializer(typeof(DcColor)).ReadObject(XmlReader.Create(new StringReader("<DcColor xmlns='http://schemas.datacontract.org/2004/07/'>Nope</DcColor>"))));
        Case("dcs.enum.dc.read.multi", () => new DataContractSerializer(typeof(DcColor)).ReadObject(XmlReader.Create(new StringReader("<DcColor xmlns='http://schemas.datacontract.org/2004/07/'>Red grn</DcColor>"))));
        Case("dcs.enum.flags", () => Dc(Fl.A | Fl.C) + "|" + Dc((Fl)0) + "|" + Dc((Fl)64));
        Case("dcs.enum.flags.read", () => new DataContractSerializer(typeof(Fl)).ReadObject(XmlReader.Create(new StringReader("<Fl xmlns='http://schemas.datacontract.org/2004/07/'>A B</Fl>"))));
        Case("dcs.enum.undef", () => Dc((DcColor)9));
        Case("dcs.enum.plain.undef", () => Dc(new Holder { Any = (Color)9 }, typeof(Color)));
        Case("dcs.props", () => Dc(new PropsDc { A = 1 }));
        Case("dcs.dup.names", () => Dc(new DupNames()));
        Case("dcs.static.member", () => Dc(new StaticM()));
        Case("dcs.indexer.member", () => Dc(new IndexerM()));
        Case("dcs.open.generic", () => Dc(new Opened<int>()) + "|" + Dc(new Opened<Pt>()) + "|" + Dc(new Opened<List<string>>()));
        Case("dcs.gen2", () => Dc(new Gen2<int, string>()));
        Case("dcs.gen2.nested", () => Dc(new Gen2<Gen2<int, int>, Pt>()));
        Case("dcs.iface.member", () => Dc(new WithIface()));
        Case("dcs.iface.member.value", () => Dc(new WithIface { F = new FooImpl() }, typeof(FooImpl)));
        Case("dcs.iserializable", () => Dc(new Rd()) + "|" + ((Rd)DcRt(new Rd())).A);
        Case("dcs.abstract.ctor", () => new DataContractSerializer(typeof(XAbs)).ReadObject(XmlReader.Create(new StringReader("<XAbs xmlns='http://schemas.datacontract.org/2004/07/'/>"))));
        Case("uninit.abstract", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(XAbs)));
        Case("uninit.interface", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(IFoo)));
        Case("uninit.string", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(string)));
        Case("uninit.array", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(int[])));
        Case("uninit.generic.open", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(List<>)));
        Case("uninit.null", () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(null));
        Case("uninit.noctor", () => ((XNoCtor)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(XNoCtor))).A);
        Case("uninit.activator.abstract", () => Activator.CreateInstance(typeof(XAbs)));
        Case("uninit.activator.interface", () => Activator.CreateInstance(typeof(IFoo)));
        Case("uninit.createinstance.string", () => Activator.CreateInstance(typeof(string)));
        Case("dcs.noctor", () => ((XNoCtor)DcRt(new XNoCtor(5))).A);
        Case("dcs.ctor.null", () => new DataContractSerializer(null));
        Case("dcs.ctor.interface", () => Dc(new List<int>(), typeof(IList<int>)));
        Case("dcs.type.object", () => { var s = new DataContractSerializer(typeof(object)); var ms = new MemoryStream(); s.WriteObject(ms, 5); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.type.object.new", () => { var s = new DataContractSerializer(typeof(object)); var ms = new MemoryStream(); s.WriteObject(ms, new object()); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.type.interface", () => { var s = new DataContractSerializer(typeof(IFoo)); var ms = new MemoryStream(); s.WriteObject(ms, new FooImpl()); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.type.nullable", () => { var s = new DataContractSerializer(typeof(int?)); var ms = new MemoryStream(); s.WriteObject(ms, 5); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.type.delegate", () => Dc(new Action(() => { })));
        Case("dcs.type.type", () => Dc(typeof(int)));
        Case("dcs.type.thread", () => Dc(new Thread(() => { })));
        Case("dcs.type.stream", () => Dc(new MemoryStream()));
        Case("dcs.type.exception", () => Dc(new InvalidOperationException("x")).Length > 0);
        Case("dcs.type.exception.rt", () => ((Exception)DcRt(new ArgumentException("x", "p"))).Message);
        Case("dcs.type.version", () => Dc(new Version(1, 2, 3, 4)));
        Case("dcs.type.dbnull", () => Dc(DBNull.Value));
        Case("dcs.type.datatable", () => Dc(new System.Data.DataTable("t")).Length > 0);
        Case("dcs.type.xelement", () => Dc(new System.Xml.Linq.XElement("e", "v")));
        Case("dcs.type.xmlnode", () => Dc(new XmlDocument().CreateElement("e")));
        Case("dcs.type.bigint", () => Dc(System.Numerics.BigInteger.Parse("123456789012345678901234567890")));
        Case("dcs.type.tuple", () => Dc(Tuple.Create(1, "a")));
        Case("dcs.type.keyvalue", () => Dc(new KeyValuePair<int, string>(1, "a")));
        Case("dcs.type.nullable.struct", () => Dc(new DateTime?(DateTime.MinValue)));
        Case("dcs.type.timezone", () => Dc(TimeZoneInfo.Utc).Length > 0);
        Case("dcs.type.cultureinfo", () => Dc(CultureInfo.InvariantCulture));
        Case("dcs.type.encoding", () => Dc(Encoding.UTF8));
        Case("dcs.type.point", () => Dc(new System.Drawing.Point(1, 2)));
        Case("dcs.type.color", () => Dc(System.Drawing.Color.Red).Length > 0);
        Case("dcs.read.type.mismatch", () => new DataContractSerializer(typeof(Pt)).ReadObject(XmlReader.Create(new StringReader("<Pt xmlns='urn:pt' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:type='Zzz'><Y>1</Y></Pt>"))));
        Case("dcs.isstartobject", () => { var s = new DataContractSerializer(typeof(Pt)); return s.IsStartObject(XmlReader.Create(new StringReader("<Pt xmlns='urn:pt'/>"))) + "," + s.IsStartObject(XmlReader.Create(new StringReader("<Pt xmlns='urn:x'/>"))) + "," + s.IsStartObject(XmlReader.Create(new StringReader("<X/>"))); });
        Case("dcs.rootname", () => { var s = new DataContractSerializer(typeof(Pt), "Root", "urn:root"); var ms = new MemoryStream(); s.WriteObject(ms, new Pt { Req = 1 }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.rootname.null", () => new DataContractSerializer(typeof(Pt), (string)null, "x"));
        Case("dcs.rootname.badname", () => { var s = new DataContractSerializer(typeof(Pt), "a b", "urn:root"); var ms = new MemoryStream(); s.WriteObject(ms, new Pt()); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("dcs.settings", () => { var s = new DataContractSerializer(typeof(Pt)); return s.IgnoreExtensionDataObject + "," + s.MaxItemsInObjectGraph + "," + s.PreserveObjectReferences + "," + s.KnownTypes.Count + "," + (s.DataContractSurrogate == null); });
        Case("dcs.writeobject.parts", () => { var s = new DataContractSerializer(typeof(Pt)); var sw = new StringWriter(); var w = XmlWriter.Create(sw, new XmlWriterSettings { OmitXmlDeclaration = true }); s.WriteStartObject(w, new Pt()); s.WriteObjectContent(w, new Pt { Req = 4 }); s.WriteEndObject(w); w.Flush(); return sw.ToString(); });
        Case("dcs.writeobject.nullwriter", () => { new DataContractSerializer(typeof(Pt)).WriteObject((XmlWriter)null, new Pt()); return 0; });
        Case("dcs.writeobject.nullstream", () => { new DataContractSerializer(typeof(Pt)).WriteObject((Stream)null, new Pt()); return 0; });
        Case("dcs.readobject.nullreader", () => new DataContractSerializer(typeof(Pt)).ReadObject((XmlReader)null));
        Case("dcs.readobject.verify", () => new DataContractSerializer(typeof(Pt)).ReadObject(XmlReader.Create(new StringReader("<Qt xmlns='urn:pt'/>")), false));
        Case("dcs.binaryxml", () => { var s = new DataContractSerializer(typeof(Pt)); var ms = new MemoryStream(); var w = XmlDictionaryWriter.CreateBinaryWriter(ms); s.WriteObject(w, new Pt { X = 1, Req = 2 }); w.Flush(); return BitConverter.ToString(ms.ToArray()); });
        Case("dcs.binaryxml.rt", () => { var s = new DataContractSerializer(typeof(Pt)); var ms = new MemoryStream(); var w = XmlDictionaryWriter.CreateBinaryWriter(ms); s.WriteObject(w, new Pt { X = 1, Req = 2 }); w.Flush(); ms.Position = 0; var p = (Pt)s.ReadObject(XmlDictionaryReader.CreateBinaryReader(ms, XmlDictionaryReaderQuotas.Max)); return p.X + "," + p.Req; });
        Case("dcs.quotas.depth", () => { var s = new DataContractSerializer(typeof(Node)); var n = new Node(); var cur = n; for (int i = 0; i < 100; i++) { cur.Next = new Node(); cur = cur.Next; } var ms = new MemoryStream(); s.WriteObject(ms, n); ms.Position = 0; var q = new XmlDictionaryReaderQuotas { MaxDepth = 10 }; return s.ReadObject(XmlDictionaryReader.CreateTextReader(ms, q)); });
        Case("dcs.quotas.stringlen", () => { var s = new DataContractSerializer(typeof(Base)); var ms = new MemoryStream(); s.WriteObject(ms, new Base { B = new string('x', 5000) }); ms.Position = 0; var q = new XmlDictionaryReaderQuotas { MaxStringContentLength = 100 }; return s.ReadObject(XmlDictionaryReader.CreateTextReader(ms, q)); });
        Case("dcs.mtom.rt", () => { var s = new DataContractSerializer(typeof(Pt)); var ms = new MemoryStream(); return "n/a"; });
        Case("dcs.date.formats", () => string.Join("|", new[] { "2020-01-02T03:04:05", "2020-01-02T03:04:05Z", "2020-01-02T03:04:05+02:00", "2020-01-02T03:04:05.1234567", "2020-01-02", "bad", "2020-13-02T00:00:00" }.Select(d => { try { var p = DcRead<Plain>("<Plain xmlns='http://schemas.datacontract.org/2004/07/'><B>false</B><C>0</C><D>0</D><Dt>" + d + "</Dt><Dto>2020-01-02T00:00:00Z</Dto><E>Red</E><F>0</F><G>00000000-0000-0000-0000-000000000000</G><I>0</I><L>0</L><M>0</M><N i:nil='true' xmlns:i='http://www.w3.org/2001/XMLSchema-instance'/><Q xmlns:a='urn:q'>a:n</Q><S/><Ts>PT0S</Ts><U>http://x/</U><UL>0</UL></Plain>"); return p.Dt.Kind + ":" + p.Dt.ToString("o"); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.timespan.formats", () => string.Join("|", new[] { "PT0S", "P1D", "PT1H30M", "P1Y", "-PT5S", "PT0.5S", "1:00:00", "bad", "P10675199DT2H48M5.4775807S" }.Select(d => { try { var p = DcRead<Plain>("<Plain xmlns='http://schemas.datacontract.org/2004/07/'><B>false</B><C>0</C><D>0</D><Dt>2020-01-02T00:00:00</Dt><Dto>2020-01-02T00:00:00Z</Dto><E>Red</E><F>0</F><G>00000000-0000-0000-0000-000000000000</G><I>0</I><L>0</L><M>0</M><Q xmlns:a='urn:q'>a:n</Q><S/><Ts>" + d + "</Ts><U>http://x/</U><UL>0</UL></Plain>"); return p.Ts.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.int.formats", () => string.Join("|", new[] { "1", "+1", " 1 ", "01", "1.0", "0x10", "1e2", "", "-0", "2147483648" }.Select(d => { try { return DcRead<Pt>("<Pt xmlns='urn:pt'><Y>" + d + "</Y><X>0</X><Req>0</Req></Pt>").Y.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.double.formats", () => string.Join("|", new[] { "1.5", "INF", "-INF", "NaN", "1E3", "1,5", "inf", " 2 ", "", "0x1" }.Select(d => { try { return DcRead<Pt>("<Pt xmlns='urn:pt'><Y>0</Y><X>0</X><Req>" + d + "</Req></Pt>").Req.ToString("R", CultureInfo.InvariantCulture); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.bool.formats", () => string.Join("|", new[] { "true", "false", "1", "0", "TRUE", "True", "yes", "" }.Select(d => { try { return DcRead<Plain>("<Plain xmlns='http://schemas.datacontract.org/2004/07/'><B>" + d + "</B><C>0</C><D>0</D><Dt>2020-01-02T00:00:00</Dt><Dto>2020-01-02T00:00:00Z</Dto><E>Red</E><F>0</F><G>00000000-0000-0000-0000-000000000000</G><I>0</I><L>0</L><M>0</M><Q xmlns:a='urn:q'>a:n</Q><S/><Ts>PT0S</Ts><U>http://x/</U><UL>0</UL></Plain>").B.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("dcs.string.special", () => Dc(new Base { B = "a\u0000b" }));
        Case("dcs.string.control", () => Dc(new Base { B = "a\u0001b\r\nc\td" }));
        Case("dcs.string.surrogate", () => Dc(new Base { B = "\ud800" }));
        Case("dcs.string.pair", () => Dc(new Base { B = "\ud83d\ude00" }));
        Case("dcs.string.entities", () => ((Base)DcRt(new Base { B = "<&>\"'" })).B);
        Case("dcs.string.cr", () => ((Base)DcRt(new Base { B = "a\r\nb\rc" })).B.Replace("\r", "R").Replace("\n", "N"));
        Case("dcs.string.leading.ws", () => ((Base)DcRt(new Base { B = "  a  " })).B + "|");
        Case("dcs.string.empty", () => Dc(new Base { B = "" }) + "|" + ((Base)DcRt(new Base { B = "" })).B.Length);
        Case("dcs.string.null.rt", () => ((Base)DcRt(new Base { B = null })).B == null);

        // JSON
        Case("json.plain", () => Js(plain));
        Case("json.plain.rt", () => { var p = (Plain)new DataContractJsonSerializer(typeof(Plain)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(Js(plain)))); return p.S + "|" + p.Dt.Kind + "|" + p.Dt.Ticks + "|" + p.Dto + "|" + p.E + "|" + p.D.ToString("R"); });
        Case("json.pt", () => Js(new Pt { X = 1, Y = 2, Label = "l", Req = 1.5 }));
        Case("json.pt.nolabel", () => Js(new Pt { Req = 1 }));
        Case("json.derived", () => Js(new Holder { Item = new Derived() }, typeof(Derived)));
        Case("json.derived.unknown", () => Js(new Holder { Item = new Derived() }));
        Case("json.any", () => Js(new Holder { Any = 5 }) + "|" + Js(new Holder { Any = "s" }) + "|" + Js(new Holder { Any = new[] { 1 } }) + "|" + Js(new Holder { Any = new Pt() }, typeof(Pt)));
        Case("json.enum", () => Js(new Holder { Any = Color.Green }, typeof(Color)) + "|" + Js(new Holder { Any = DcColor.Green }, typeof(DcColor)) + "|" + Js(Fl.A | Fl.B));
        Case("json.coll", () => Js(new Coll()));
        Case("json.dict.top", () => Js(new Dictionary<string, int> { { "a", 1 } }) + "|" + Js(new Dictionary<int, string> { { 1, "a" } }));
        Case("json.dict.simple", () => { var s = new DataContractJsonSerializer(typeof(Dictionary<string, int>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }); var ms = new MemoryStream(); s.WriteObject(ms, new Dictionary<string, int> { { "a", 1 }, { "b", 2 } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.dict.simple.int", () => { var s = new DataContractJsonSerializer(typeof(Dictionary<int, int>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }); var ms = new MemoryStream(); s.WriteObject(ms, new Dictionary<int, int> { { 1, 2 } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.dict.simple.enum", () => { var s = new DataContractJsonSerializer(typeof(Dictionary<Color, int>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }); var ms = new MemoryStream(); s.WriteObject(ms, new Dictionary<Color, int> { { Color.Green, 2 } }); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.dict.simple.read", () => { var s = new DataContractJsonSerializer(typeof(Dictionary<string, int>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }); var d = (Dictionary<string, int>)s.ReadObject(new MemoryStream(Encoding.UTF8.GetBytes("{\"a\":1,\"b\":2}"))); return d.Count + "," + d["b"]; });
        Case("json.list", () => Js(new List<string> { "a", null }) + "|" + Js(new int[0]) + "|" + Js(new List<List<int>> { new List<int> { 1 } }));
        Case("json.nullobj", () => { var s = new DataContractJsonSerializer(typeof(Pt)); var ms = new MemoryStream(); s.WriteObject(ms, null); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.prims", () => string.Join("|", new object[] { 1, "s\"\\/\n\t\u0001\u2028", 1.5, true, 'c', (byte)1, 1.5f, 2.5m, Guid.Empty, TimeSpan.FromSeconds(1), new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Local).Year, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), DateTime.MinValue, DateTime.MaxValue, new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)), new Uri("http://x/"), double.NaN, double.PositiveInfinity, float.NegativeInfinity, long.MaxValue, ulong.MaxValue, decimal.MaxValue, new byte[] { 1, 2 } }.Select(o => { try { return Js(o); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("json.date.formats", () => string.Join("|", new[] { "\"\\/Date(0)\\/\"", "\"\\/Date(1577934245000)\\/\"", "\"\\/Date(1577934245000+0200)\\/\"", "\"\\/Date(-1)\\/\"", "\"2020-01-02T03:04:05Z\"", "\"bad\"", "123", "\"/Date(0)/\"", "\"\\/Date(1577934245000-0000)\\/\"", "\"\\/Date(99999999999999999)\\/\"" }.Select(d => { try { var dt = (DateTime)new DataContractJsonSerializer(typeof(DateTime)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(d))); return dt.Kind + ":" + dt.ToUniversalTime().ToString("o"); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("json.date.settings", () => { var s = new DataContractJsonSerializer(typeof(DateTime), new DataContractJsonSerializerSettings { DateTimeFormat = new System.Runtime.Serialization.DateTimeFormat("yyyy-MM-dd") }); var ms = new MemoryStream(); s.WriteObject(ms, new DateTime(2020, 1, 2)); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.read.pt", () => { var p = JsRead<Pt>("{\"Y\":1,\"X\":2,\"Req\":3.5,\"Lbl\":\"q\"}"); return p.X + "," + p.Y + "," + p.Req + "," + p.Label; });
        Case("json.read.pt.reordered", () => { var p = JsRead<Pt>("{\"Req\":3.5,\"Lbl\":\"q\",\"X\":2,\"Y\":1}"); return p.X + "," + p.Y; });
        Case("json.read.pt.unknown", () => JsRead<Pt>("{\"Zzz\":[1,2,{\"a\":null}],\"Y\":1}").Y);
        Case("json.read.pt.missing.req", () => JsRead<Pt>("{\"Y\":1}").Y);
        Case("json.read.pt.badtype", () => JsRead<Pt>("{\"Y\":\"abc\"}").Y);
        Case("json.read.pt.string.num", () => JsRead<Pt>("{\"Y\":\"5\"}").Y);
        Case("json.read.pt.null", () => JsRead<Pt>("null"));
        Case("json.read.pt.empty", () => JsRead<Pt>(""));
        Case("json.read.pt.array", () => JsRead<Pt>("[1]"));
        Case("json.read.pt.trailing", () => JsRead<Pt>("{\"Y\":1}garbage").Y);
        Case("json.read.pt.malformed", () => JsRead<Pt>("{\"Y\":1"));
        Case("json.read.pt.dupkey", () => JsRead<Pt>("{\"Y\":1,\"Y\":2}").Y);
        Case("json.read.pt.singlequote", () => JsRead<Pt>("{'Y':1}").Y);
        Case("json.read.pt.escape", () => JsRead<Base>("{\"B\":\"\\u0041\\n\\/\\\"\"}").B);
        Case("json.read.pt.badescape", () => JsRead<Base>("{\"B\":\"\\x\"}").B);
        Case("json.read.pt.bignum", () => JsRead<Pt>("{\"Y\":1e3,\"X\":0,\"Req\":0}").Y);
        Case("json.read.pt.fractional", () => JsRead<Pt>("{\"Y\":1.5,\"X\":0,\"Req\":0}").Y);
        Case("json.read.pt.neg", () => JsRead<Pt>("{\"Y\":-0,\"X\":0,\"Req\":0}").Y);
        Case("json.read.pt.hex", () => JsRead<Pt>("{\"Y\":0x10}").Y);
        Case("json.read.pt.leadingzero", () => JsRead<Pt>("{\"Y\":01}").Y);
        Case("json.read.pt.bom", () => (JsRead<Pt>("\ufeff{\"Y\":1}")).Y);
        Case("json.read.derived", () => ((Holder)new DataContractJsonSerializer(typeof(Holder)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes("{\"Item\":{\"__type\":\"Derived:#\",\"B\":\"x\",\"D\":\"y\"}}")))).Item.GetType().Name);
        Case("json.read.derived.unknown", () => ((Holder)new DataContractJsonSerializer(typeof(Holder)).ReadObject(new MemoryStream(Encoding.UTF8.GetBytes("{\"Item\":{\"__type\":\"Nope:#\",\"B\":\"x\"}}")))).Item);
        Case("json.read.coll", () => { var c = JsRead<Coll>("{\"L\":[9],\"A\":[8,7],\"D\":[{\"Key\":\"z\",\"Value\":2}]}"); return c.L.Count + "," + c.A.Length + "," + c.D["z"]; });
        Case("json.read.enum.bad", () => JsRead<Holder>("{\"Any\":{\"__type\":\"Color:#\",\"x\":1}}"));
        Case("json.read.enum", () => JsRead<DcColor>("\"grn\"") + "|" + JsRead<DcColor>("1"));
        Case("json.read.enum.bad2", () => JsRead<DcColor>("\"Nope\""));
        Case("json.read.enum.plain", () => JsRead<Color>("1") + "|" + JsRead<Color>("\"Green\""));
        Case("json.read.bytes", () => Convert.ToBase64String(JsRead<byte[]>("[1,2,3]")));
        Case("json.read.int.array", () => string.Join(",", JsRead<int[]>("[1, 2 ,3]").Select(i => i.ToString()).ToArray()));
        Case("json.read.int.array.null", () => JsRead<int[]>("[1,null]").Length);
        Case("json.read.nullable", () => JsRead<int?>("null") + "|" + JsRead<int?>("4"));
        Case("json.read.guid", () => JsRead<Guid>("\"11111111-2222-3333-4444-555555555555\"") + "|" + JsRead<Guid>("\"{11111111-2222-3333-4444-555555555555}\""));
        Case("json.read.timespan", () => JsRead<TimeSpan>("\"PT1S\"") + "|" + JsRead<TimeSpan>("1"));
        Case("json.read.uri", () => JsRead<Uri>("\"http://a/b\""));
        Case("json.read.string.nonstring", () => JsRead<Base>("{\"B\":5}").B);
        Case("json.read.bool", () => JsRead<Plain>("{\"B\":true}").B + "|" + JsRead<Plain>("{\"B\":1}").B);
        Case("json.read.char", () => (int)JsRead<Plain>("{\"C\":65}").C);
        Case("json.read.ulong", () => JsRead<Plain>("{\"UL\":18446744073709551615}").UL);
        Case("json.read.long.string", () => JsRead<Plain>("{\"L\":\"123\"}").L);
        Case("json.read.double.special", () => JsRead<Plain>("{\"D\":\"NaN\"}").D + "|" + JsRead<Plain>("{\"D\":\"Infinity\"}").D + "|" + JsRead<Plain>("{\"D\":\"-INF\"}").D);
        Case("json.read.decimal", () => JsRead<Plain>("{\"M\":1.50}").M);
        Case("json.read.depth", () => { var s = new DataContractJsonSerializer(typeof(Node)); var sb = new StringBuilder(); for (int i = 0; i < 200; i++) sb.Append("{\"Next\":"); sb.Append("null"); for (int i = 0; i < 200; i++) sb.Append("}"); return s.ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()))); });
        Case("json.maxitems", () => { var s = new DataContractJsonSerializer(typeof(int[]), null, 2, false, null, false); var ms = new MemoryStream(); s.WriteObject(ms, new[] { 1, 2, 3 }); return 0; });
        Case("json.rootname", () => { var s = new DataContractJsonSerializer(typeof(Pt), "r"); var ms = new MemoryStream(); s.WriteObject(ms, new Pt()); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.xml.view", () => { var s = new DataContractJsonSerializer(typeof(Pt)); var ms = new MemoryStream(); s.WriteObject(ms, new Pt { X = 1, Req = 2 }); ms.Position = 0; var r = JsonReaderWriterFactory.CreateJsonReader(ms, XmlDictionaryReaderQuotas.Max); var sb = new StringBuilder(); while (r.Read()) sb.Append(r.NodeType + ":" + r.Name + ":" + r.Value + ":" + (r.NodeType == XmlNodeType.Element && r.HasAttributes ? r.GetAttribute("type") : "") + ";"); return sb.ToString(); });
        Case("json.xml.writer", () => { var ms = new MemoryStream(); var w = JsonReaderWriterFactory.CreateJsonWriter(ms); w.WriteStartElement("root"); w.WriteAttributeString("type", "object"); w.WriteStartElement("a"); w.WriteAttributeString("type", "number"); w.WriteString("5"); w.WriteEndElement(); w.WriteStartElement("b"); w.WriteAttributeString("type", "array"); w.WriteStartElement("item"); w.WriteAttributeString("type", "string"); w.WriteString("x"); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement(); w.Flush(); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.xml.writer.bad", () => { var ms = new MemoryStream(); var w = JsonReaderWriterFactory.CreateJsonWriter(ms); w.WriteStartElement("root"); w.WriteAttributeString("type", "number"); w.WriteString("abc"); w.WriteEndElement(); w.Flush(); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.xml.writer.noroottype", () => { var ms = new MemoryStream(); var w = JsonReaderWriterFactory.CreateJsonWriter(ms); w.WriteStartElement("root"); w.WriteString("abc"); w.WriteEndElement(); w.Flush(); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.xml.writer.indent", () => { var ms = new MemoryStream(); var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, true, true); w.WriteStartElement("root"); w.WriteAttributeString("type", "object"); w.WriteStartElement("a"); w.WriteAttributeString("type", "number"); w.WriteString("5"); w.WriteEndElement(); w.WriteStartElement("b"); w.WriteAttributeString("type", "array"); w.WriteEndElement(); w.WriteEndElement(); w.Flush(); return Encoding.UTF8.GetString(ms.ToArray()); });
        Case("json.xml.writer.encoding", () => { var ms = new MemoryStream(); var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.Unicode); w.WriteStartElement("root"); w.WriteString("\u00e9"); w.WriteEndElement(); w.Flush(); return BitConverter.ToString(ms.ToArray()); });
        Case("json.reader.encodings", () => { var b = Encoding.Unicode.GetBytes("{\"B\":\"\u00e9\"}"); return JsRead<Base>(Encoding.Unicode.GetString(b)).B.Length; });
        Case("json.reader.utf16.bytes", () => { var b = new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes("{\"B\":\"x\"}")).ToArray(); return ((Base)new DataContractJsonSerializer(typeof(Base)).ReadObject(new MemoryStream(b))).B; });
        Case("json.reader.utf32.bytes", () => { var b = Encoding.UTF32.GetBytes("{\"B\":\"x\"}"); return ((Base)new DataContractJsonSerializer(typeof(Base)).ReadObject(new MemoryStream(b))).B; });
        Case("json.unicode.out", () => Js(new Base { B = "\u00e9\u20ac\ud83d\ude00\u2028\u007f" }));
        Case("json.control.out", () => Js(new Base { B = string.Join("", Enumerable.Range(0, 32).Select(i => ((char)i).ToString()).ToArray()) }));
        Case("json.surrogate.lone", () => Js(new Base { B = "\ud800" }));

        // XsdDataContractExporter / Importer
        Case("xsdexp.pt", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); return Schemas(e.Schemas); });
        Case("xsdexp.plain", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Plain)); return Schemas(e.Schemas); });
        Case("xsdexp.holder", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Holder)); return Schemas(e.Schemas); });
        Case("xsdexp.coll", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Coll)); return Schemas(e.Schemas); });
        Case("xsdexp.mylist", () => { var e = new XsdDataContractExporter(); e.Export(typeof(MyList)); e.Export(typeof(MyDict)); return Schemas(e.Schemas); });
        Case("xsdexp.enum", () => { var e = new XsdDataContractExporter(); e.Export(typeof(DcColor)); e.Export(typeof(Fl)); e.Export(typeof(Color)); return Schemas(e.Schemas); });
        Case("xsdexp.gen", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Gen2<int, string>)); e.Export(typeof(Opened<Pt>)); return Schemas(e.Schemas); });
        Case("xsdexp.node", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Node)); return Schemas(e.Schemas); });
        Case("xsdexp.ext", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Ext)); return Schemas(e.Schemas); });
        Case("xsdexp.ser", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Ser)); e.Export(typeof(Rd)); return Schemas(e.Schemas); });
        Case("xsdexp.noattr", () => { var e = new XsdDataContractExporter(); e.Export(typeof(NoAttr)); return Schemas(e.Schemas); });
        Case("xsdexp.dup", () => { var e = new XsdDataContractExporter(); e.Export(typeof(DupNames)); return Schemas(e.Schemas); });
        Case("xsdexp.cancan", () => { var e = new XsdDataContractExporter(); return e.CanExport(typeof(Pt)) + "," + e.CanExport(typeof(DupNames)) + "," + e.CanExport(typeof(IFoo)) + "," + e.CanExport(typeof(object)) + "," + e.CanExport(typeof(Thread)) + "," + e.CanExport(new[] { typeof(Pt), typeof(Base) }); });
        Case("xsdexp.name", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); return e.GetSchemaTypeName(typeof(Pt)) + "|" + e.GetSchemaTypeName(typeof(int)) + "|" + e.GetSchemaTypeName(typeof(List<int>)) + "|" + e.GetSchemaTypeName(typeof(Gen2<int, string>)) + "|" + e.GetSchemaTypeName(typeof(DateTime)) + "|" + e.GetSchemaTypeName(typeof(object)) + "|" + e.GetSchemaTypeName(typeof(Dictionary<string, int>)) + "|" + e.GetSchemaTypeName(typeof(byte[])) + "|" + e.GetSchemaTypeName(typeof(Pt[])); });
        Case("xsdexp.name.noexport", () => new XsdDataContractExporter().GetSchemaTypeName(typeof(Pt)).ToString());
        Case("xsdexp.element", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); var x = e.GetRootElementName(typeof(Pt)); var t = e.GetSchemaType(typeof(Pt)); return x + "|" + (t == null ? "null" : t.GetType().Name + ":" + ((XmlSchemaComplexType)t).Name); });
        Case("xsdexp.element.prim", () => { var e = new XsdDataContractExporter(); return e.GetRootElementName(typeof(int)) + "|" + e.GetSchemaType(typeof(int)); });
        Case("xsdexp.export.null", () => new XsdDataContractExporter().CanExport((Type)null));
        Case("xsdexp.export.bad", () => { new XsdDataContractExporter().Export(typeof(IndexerM)); return 0; });
        Case("xsdexp.export.static", () => { var e = new XsdDataContractExporter(); e.Export(typeof(StaticM)); return Schemas(e.Schemas); });
        Case("xsdexp.options", () => { var e = new XsdDataContractExporter(); return (e.Options == null) + "|" + e.Schemas.Count; });
        Case("xsdexp.twice", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); e.Export(typeof(Pt)); return e.Schemas.Count; });
        Case("xsdexp.many", () => { var e = new XsdDataContractExporter(); e.Export(new List<Type> { typeof(Pt), typeof(Base), typeof(Derived), typeof(Holder) }); return Schemas(e.Schemas); });
        Case("xsdimp.pt", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t' xmlns:tns='urn:t' elementFormDefault='qualified'><xs:complexType name='T'><xs:sequence><xs:element name='a' type='xs:int'/><xs:element name='b' type='xs:string' minOccurs='0'/></xs:sequence></xs:complexType></xs:schema>"));
        Case("xsdimp.enum", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t' elementFormDefault='qualified'><xs:simpleType name='E'><xs:restriction base='xs:string'><xs:enumeration value='a'/><xs:enumeration value='b-c'/></xs:restriction></xs:simpleType></xs:schema>"));
        Case("xsdimp.list", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' xmlns:tns='urn:t' targetNamespace='urn:t' elementFormDefault='qualified'><xs:complexType name='L'><xs:sequence><xs:element name='i' type='xs:int' minOccurs='0' maxOccurs='unbounded'/></xs:sequence></xs:complexType></xs:schema>"));
        Case("xsdimp.attr", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t' elementFormDefault='qualified'><xs:complexType name='T'><xs:sequence/><xs:attribute name='a' type='xs:int'/></xs:complexType></xs:schema>"));
        Case("xsdimp.choice", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t' elementFormDefault='qualified'><xs:complexType name='T'><xs:choice><xs:element name='a' type='xs:int'/><xs:element name='b' type='xs:int'/></xs:choice></xs:complexType></xs:schema>"));
        Case("xsdimp.ext", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' xmlns:tns='urn:t' targetNamespace='urn:t' elementFormDefault='qualified'><xs:complexType name='B'><xs:sequence><xs:element name='x' type='xs:int'/></xs:sequence></xs:complexType><xs:complexType name='D'><xs:complexContent><xs:extension base='tns:B'><xs:sequence><xs:element name='y' type='xs:int'/></xs:sequence></xs:extension></xs:complexContent></xs:complexType></xs:schema>"));
        Case("xsdimp.nillable", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t' elementFormDefault='qualified'><xs:complexType name='T'><xs:sequence><xs:element name='a' type='xs:int' nillable='true'/><xs:element name='d' type='xs:dateTime'/><xs:element name='g' type='xs:anyType'/><xs:element name='u' type='xs:unsignedByte'/></xs:sequence></xs:complexType></xs:schema>"));
        Case("xsdimp.bad", () => Import("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:t'><xs:complexType name='T'><xs:sequence><xs:any/></xs:sequence></xs:complexType></xs:schema>"));
        Case("xsdimp.fromdc", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); e.Export(typeof(Holder)); var i = new XsdDataContractImporter(); i.Import(e.Schemas); return Code(i); });
        Case("xsdimp.canimport", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); var i = new XsdDataContractImporter(); return i.CanImport(e.Schemas) + "|" + i.CanImport(e.Schemas, new XmlQualifiedName("Pt", "urn:pt")) + "|" + i.CanImport(e.Schemas, new XmlQualifiedName("Nope", "urn:pt")); });
        Case("xsdimp.options", () => { var i = new XsdDataContractImporter(); return (i.Options == null) + "|" + (i.CodeCompileUnit != null); });
        Case("xsdimp.null", () => { new XsdDataContractImporter().Import(null); return 0; });
        Case("xsdimp.type.missing", () => { var e = new XsdDataContractExporter(); e.Export(typeof(Pt)); new XsdDataContractImporter().Import(e.Schemas, new XmlQualifiedName("Nope", "urn:pt")); return 0; });

        // XmlSerializer
        var xr = new XRoot { At = "a&b", El = 5, Arr = new List<string> { "x", "y" }, Text = "txt", Nul = null, Col = Color.Blue, D = new DateTime(2020, 1, 2, 3, 4, 5), Flags = Fl.A | Fl.C, Ns = "n" };
        Case("xs.root", () => Xs(xr));
        Case("xs.root.rt", () => { var r = XRead<XRoot>(Xs(xr)); return r.At + "|" + r.El + "|" + r.Arr.Count + "|" + r.Text + "|" + r.Col + "|" + r.D + "|" + r.Flags + "|" + r.Ns + "|" + r.Def; });
        Case("xs.root.ns", () => { var ns = new XmlSerializerNamespaces(); ns.Add("p", "urn:p"); ns.Add("", ""); return Xs(xr, ns); });
        Case("xs.root.ns.default", () => { var ns = new XmlSerializerNamespaces(); ns.Add("", "urn:default"); return Xs(xr, ns); });
        Case("xs.root.ns.empty", () => Xs(xr, new XmlSerializerNamespaces(new[] { new XmlQualifiedName("", "") })));
        Case("xs.default.value", () => Xs(new XRoot { Def = 5 }) + "|" + Xs(new XRoot { Def = 6 }));
        Case("xs.nullable.el", () => Xs(new XRoot { Nul = null }).Contains("Nul") + "|" + Xs(new XNullable()));
        Case("xs.nullable.rt", () => { var n = XRead<XNullable>(Xs(new XNullable { A = 1, B = null, C = null })); return n.A + "," + n.B + "," + n.C; });
        Case("xs.holder.known", () => Xs(new XHolder { Item = new XDer { B = 1, D = 2 } }));
        Case("xs.holder.rt", () => XRead<XHolder>(Xs(new XHolder { Item = new XDer { B = 1, D = 2 } })).Item.GetType().Name);
        Case("xs.holder.unknown", () => Xs(new XHolder { Obj = new Pt() }));
        Case("xs.holder.obj.prim", () => Xs(new XHolder { Obj = 5 }) + "|" + Xs(new XHolder { Obj = "s" }) + "|" + Xs(new XHolder { Obj = DateTime.MinValue }) + "|" + Xs(new XHolder { Obj = new[] { 1, 2 } }));
        Case("xs.holder.obj.extra", () => Xs(new XHolder { Obj = new Pt() }, typeof(Pt)));
        Case("xs.choice", () => Xs(new XChoice { Value = 5, Kind = XKind.a }) + "|" + Xs(new XChoice { Value = "s", Kind = XKind.b }));
        Case("xs.choice.mismatch", () => Xs(new XChoice { Value = 5, Kind = XKind.b }));
        Case("xs.choice.rt", () => { var c = XRead<XChoice>("<XChoice><b>s</b></XChoice>"); return c.Value + "," + c.Kind; });
        Case("xs.rootattr", () => Xs(new XRootAttr { V = 1 }));
        Case("xs.typeattr", () => Xs(new XTyped { V = 1 }));
        Case("xs.typeattr.holder", () => Xs(new XHolder { Obj = new XTyped { V = 1 } }, typeof(XTyped)));
        Case("xs.enum", () => Xs(new XEnum { E = EnumX.Two }) + "|" + XRead<XEnum>("<XEnum><E>one</E></XEnum>").E);
        Case("xs.enum.bad", () => XRead<XEnum>("<XEnum><E>three</E></XEnum>").E);
        Case("xs.enum.bad.top", () => { var s = new XmlSerializer(typeof(Color)); var sw = new StringWriter(); s.Serialize(sw, (Color)9); return sw.ToString(); });
        Case("xs.enum.flags", () => Xs(new XRoot { Flags = (Fl)0 }) + "|" + Xs(new XRoot { Flags = (Fl)64 }));
        Case("xs.enum.flags.read", () => XRead<XRoot>("<XRoot><Flags>A B</Flags></XRoot>").Flags + "|" + XRead<XRoot>("<XRoot><Flags>  A   C </Flags></XRoot>").Flags);
        Case("xs.enum.flags.read.bad", () => XRead<XRoot>("<XRoot><Flags>A Z</Flags></XRoot>").Flags);
        Case("xs.noctor", () => new XmlSerializer(typeof(XNoCtor)));
        Case("xs.abstract", () => new XmlSerializer(typeof(XAbs)));
        Case("xs.iface", () => new XmlSerializer(typeof(XIface)));
        Case("xs.iface.top", () => new XmlSerializer(typeof(IFoo)));
        Case("xs.dict", () => new XmlSerializer(typeof(XDict)));
        Case("xs.dict.top", () => new XmlSerializer(typeof(Dictionary<string, int>)));
        Case("xs.cycle", () => Xs(new XCycle { V = 1 }) + "|" + XRead<XCycle>("<XCycle><Next><V>2</V></Next><V>1</V></XCycle>").Next.V);
        Case("xs.cycle.real", () => { var c = new XCycle(); c.Next = c; return Xs(c); });
        Case("xs.readonly", () => Xs(new XReadOnly()) + "|" + XRead<XReadOnly>("<XReadOnly><L><int>1</int></L><Rl><int>2</int></Rl></XReadOnly>").Rl.Count);
        Case("xs.any", () => { var o = XRead<XAnyEl>("<XAnyEl x='1' y='2'><a>1</a><b/></XAnyEl>"); return o.Any.Length + "," + o.AnyA.Length + "|" + Xs(o); });
        Case("xs.dup", () => new XmlSerializer(typeof(XDup)));
        Case("xs.ignoreonly", () => Xs(new XIgnoreOnly()));
        Case("xs.struct", () => Xs(new XStruct { A = 1, B = "b" }) + "|" + XRead<XStruct>("<XStruct><A>3</A><B>q</B></XStruct>").A);
        Case("xs.specified", () => Xs(new XSpec { A = 1, ASpecified = false, B = 2 }) + "|" + Xs(new XSpec { A = 1, ASpecified = true }));
        Case("xs.list.subclass", () => Xs(new XList { "a" }));
        Case("xs.list.subclass.rt", () => XRead<XList>("<ArrayOfString><string>q</string></ArrayOfString>").Count);
        Case("xs.nested", () => Xs(new XNested()));
        Case("xs.poco", () => Xs(new Poco { A = 1, B = "b", L = new List<int> { 1 }, Arr = new[] { 2 } }));
        Case("xs.poco.dict", () => Xs(new Poco { D = new Dictionary<string, int>() }));
        Case("xs.top.int", () => Xs(5) + "|" + Xs("s") + "|" + Xs(true) + "|" + Xs(1.5) + "|" + Xs(DateTime.MinValue) + "|" + Xs(Guid.Empty) + "|" + Xs('c') + "|" + Xs(new[] { 1, 2 }) + "|" + Xs(new byte[] { 1, 2 }) + "|" + Xs(TimeSpan.FromSeconds(1)) + "|" + Xs(5m));
        Case("xs.top.list", () => Xs(new List<string> { "a", null }) + "|" + Xs(new List<Pt>()));
        Case("xs.top.null", () => { var s = new XmlSerializer(typeof(Pt)); var sw = new StringWriter(); s.Serialize(sw, null); return sw.ToString(); });
        Case("xs.top.xmlnode", () => Xs(new XmlDocument().CreateElement("e")));
        Case("xs.top.xelement", () => Xs(new System.Xml.Linq.XElement("e", "v")));
        Case("xs.top.datatable", () => Xs(new System.Data.DataTable("t")).Length > 0);
        Case("xs.top.object", () => Xs(new object()));
        Case("xs.top.uri", () => Xs(new Uri("http://a/b")));
        Case("xs.top.version", () => Xs(new Version(1, 2)));
        Case("xs.top.type", () => Xs(typeof(int)));
        Case("xs.top.exception", () => Xs(new InvalidOperationException("x")));
        Case("xs.top.cultureinfo", () => Xs(CultureInfo.InvariantCulture));
        Case("xs.top.point", () => Xs(new System.Drawing.Point(1, 2)) + "|" + Xs(new System.Drawing.Size(1, 2)) + "|" + Xs(new System.Drawing.Rectangle(1, 2, 3, 4)) + "|" + Xs(System.Drawing.Color.Red));
        Case("xs.top.tuple", () => Xs(Tuple.Create(1, 2)));
        Case("xs.top.kvp", () => Xs(new KeyValuePair<int, int>(1, 2)));
        Case("xs.top.nullable", () => { var s = new XmlSerializer(typeof(int?)); var sw = new StringWriter(); s.Serialize(sw, 5); return sw.ToString(); });
        Case("xs.top.wrongtype", () => { var s = new XmlSerializer(typeof(Pt)); s.Serialize(new StringWriter(), new Base()); return 0; });
        Case("xs.top.wrongtype.derived", () => { var s = new XmlSerializer(typeof(XBase)); var sw = new StringWriter(); s.Serialize(sw, new XDer()); return sw.ToString(); });
        Case("xs.top.wrongtype.derived.inc", () => { var s = new XmlSerializer(typeof(XBase), new[] { typeof(XDer) }); var sw = new StringWriter(); s.Serialize(sw, new XDer()); return sw.ToString(); });
        Case("xs.rootoverride", () => { var s = new XmlSerializer(typeof(XBase), new XmlRootAttribute("over") { Namespace = "urn:o" }); var sw = new StringWriter(); s.Serialize(sw, new XBase()); return sw.ToString(); });
        Case("xs.default.ns", () => { var s = new XmlSerializer(typeof(XBase), "urn:default"); var sw = new StringWriter(); s.Serialize(sw, new XBase()); return sw.ToString(); });
        Case("xs.overrides", () => { var o = new XmlAttributeOverrides(); o.Add(typeof(XBase), "B", new XmlAttributes { XmlAttribute = new XmlAttributeAttribute("bb") }); var s = new XmlSerializer(typeof(XBase), o); var sw = new StringWriter(); s.Serialize(sw, new XBase { B = 3 }); return sw.ToString(); });
        Case("xs.overrides.ignore", () => { var o = new XmlAttributeOverrides(); o.Add(typeof(XBase), "B", new XmlAttributes { XmlIgnore = true }); var s = new XmlSerializer(typeof(XBase), o); var sw = new StringWriter(); s.Serialize(sw, new XBase { B = 3 }); return sw.ToString(); });
        Case("xs.overrides.badmember", () => { var o = new XmlAttributeOverrides(); o.Add(typeof(XBase), "Nope", new XmlAttributes { XmlIgnore = true }); var s = new XmlSerializer(typeof(XBase), o); return 0; });
        Case("xs.read.empty", () => XRead<XBase>(""));
        Case("xs.read.wrongroot", () => XRead<XBase>("<Other/>"));
        Case("xs.read.wrongroot.ns", () => XRead<XRootAttr>("<root xmlns='urn:x'/>"));
        Case("xs.read.malformed", () => XRead<XBase>("<XBase><B>1</XBase>"));
        Case("xs.read.badint", () => XRead<XBase>("<XBase><B>abc</B></XBase>"));
        Case("xs.read.overflow", () => XRead<XBase>("<XBase><B>99999999999</B></XBase>"));
        Case("xs.read.badint.attr", () => XRead<XRoot>("<XRoot El='x'/>"));
        Case("xs.read.unknown.el", () => { var s = new XmlSerializer(typeof(XBase)); var log = new StringBuilder(); s.UnknownElement += (o, e) => log.Append("el:" + e.Element.Name + "@" + e.LineNumber + "," + e.LinePosition + ";"); s.UnknownAttribute += (o, e) => log.Append("at:" + e.Attr.Name + "@" + e.LineNumber + "," + e.LinePosition + ";"); s.UnknownNode += (o, e) => log.Append("nd:" + e.NodeType + ":" + e.Name + ";"); s.Deserialize(new StringReader("<XBase z='1'><Q>1</Q><B>2</B></XBase>")); return log.ToString(); });
        Case("xs.read.unreferenced", () => { var s = new XmlSerializer(typeof(XBase)); var log = new StringBuilder(); s.UnreferencedObject += (o, e) => log.Append("u"); s.Deserialize(new StringReader("<XBase><B>2</B></XBase>")); return log.ToString(); });
        Case("xs.read.xsitype", () => XRead<XHolder>("<XHolder xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance'><Item xsi:type='XDer'><B>1</B><D>2</D></Item></XHolder>").Item.GetType().Name);
        Case("xs.read.xsitype.bad", () => XRead<XHolder>("<XHolder xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance'><Item xsi:type='Nope'><B>1</B></Item></XHolder>"));
        Case("xs.read.xsinil", () => XRead<XNullable>("<XNullable xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance'><A xsi:nil='true'/><B xsi:nil='true'/><C xsi:nil='true'/></XNullable>").B);
        Case("xs.read.whitespace", () => XRead<XRoot>("<XRoot>  <El> 5 </El>  </XRoot>").El);
        Case("xs.read.text.mixed", () => XRead<XRoot>("<XRoot>a<El>1</El>b</XRoot>").Text);
        Case("xs.read.cdata", () => XRead<XRoot>("<XRoot><![CDATA[x<y]]></XRoot>").Text);
        Case("xs.read.entity", () => XRead<XRoot>("<XRoot>&lt;&amp;&#65;</XRoot>").Text);
        Case("xs.read.dtd", () => XRead<XRoot>("<!DOCTYPE XRoot [<!ENTITY e 'ent'>]><XRoot>&e;</XRoot>").Text);
        Case("xs.read.dtd.prohibit", () => { var s = new XmlSerializer(typeof(XRoot)); var r = XmlReader.Create(new StringReader("<!DOCTYPE XRoot [<!ENTITY e 'ent'>]><XRoot>&e;</XRoot>"), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }); return ((XRoot)s.Deserialize(r)).Text; });
        Case("xs.read.candeserialize", () => { var s = new XmlSerializer(typeof(XRootAttr)); return s.CanDeserialize(XmlReader.Create(new StringReader("<root xmlns='urn:r'/>"))) + "," + s.CanDeserialize(XmlReader.Create(new StringReader("<root/>"))); });
        Case("xs.read.double", () => string.Join("|", new[] { "1.5", "1e3", "INF", "-INF", "NaN", "1,5", " 2 ", "", "inf" }.Select(d => { try { return XRead<DoubleHolder>("<DoubleHolder><V>" + d + "</V></DoubleHolder>").V.ToString("R", CultureInfo.InvariantCulture); } catch (Exception e) { return e.GetType().Name + ":" + e.Message + (e.InnerException != null ? ":" + e.InnerException.Message : ""); } }).ToArray()));
        Case("xs.read.bool", () => string.Join("|", new[] { "true", "false", "1", "0", "TRUE", "yes", "" }.Select(d => { try { return XRead<BoolHolder>("<BoolHolder><V>" + d + "</V></BoolHolder>").V.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message + (e.InnerException != null ? ":" + e.InnerException.Message : ""); } }).ToArray()));
        Case("xs.read.datetime", () => string.Join("|", new[] { "2020-01-02T03:04:05", "2020-01-02T03:04:05Z", "2020-01-02T03:04:05+02:00", "2020-01-02", "bad", "", "2020-01-02T03:04:05.1234567" }.Select(d => { try { var v = XRead<DtHolder>("<DtHolder><V>" + d + "</V></DtHolder>").V; return v.Kind + ":" + v.ToString("o"); } catch (Exception e) { return e.GetType().Name + ":" + e.Message + (e.InnerException != null ? ":" + e.InnerException.Message : ""); } }).ToArray()));
        Case("xs.write.datetime", () => string.Join("|", new[] { DateTimeKind.Utc, DateTimeKind.Local, DateTimeKind.Unspecified }.Select(k => Xs(new DtHolder { V = new DateTime(2020, 1, 2, 3, 4, 5, 6, k) }).Replace("\r\n", "")).ToArray()));
        Case("xs.write.double", () => string.Join("|", new[] { 1.0, 0.1 + 0.2, 1e20, 1e-7, double.NaN, double.PositiveInfinity, double.NegativeInfinity, -0.0, double.Epsilon, double.MaxValue }.Select(d => Xs(new DoubleHolder { V = d }).Replace("\r\n", "")).ToArray()));
        Case("xs.write.string.special", () => string.Join("|", new[] { "a\u0000b", "a\u0001b", "a\tb\r\nc", "\ud800", "\ud83d\ude00", "<&>", "  a  ", "" }.Select(d => { try { return Xs(new StrHolder { V = d }).Replace("\r\n", "|"); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("xs.write.char", () => string.Join("|", new[] { 'a', '\u0000', '\u00e9', '\ud800', '\n' }.Select(c => { try { return Xs(c).Replace("\r\n", "|"); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("xs.writer.settings", () => { var s = new XmlSerializer(typeof(XBase)); var sw = new StringWriter(); var w = XmlWriter.Create(sw, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true, NewLineChars = "\n" }); s.Serialize(w, new XBase { B = 1 }); return sw.ToString(); });
        Case("xs.writer.encoding", () => { var s = new XmlSerializer(typeof(XBase)); var ms = new MemoryStream(); s.Serialize(ms, new XBase { B = 1 }); return BitConverter.ToString(ms.ToArray(), 0, 6) + "|" + Encoding.UTF8.GetString(ms.ToArray()).Substring(0, 40); });
        Case("xs.writer.encodingstyle", () => { var s = new XmlSerializer(typeof(XBase)); var sw = new StringWriter(); s.Serialize(new XmlTextWriter(sw), new XBase(), null, "enc"); return sw.ToString(); });
        Case("xs.ctor.null", () => new XmlSerializer((Type)null));
        Case("xs.ctor.void", () => new XmlSerializer(typeof(void)));
        Case("xs.ctor.generic.open", () => new XmlSerializer(typeof(List<>)));
        Case("xs.ctor.private", () => new XmlSerializer(typeof(PrivateT)));
        Case("xs.ctor.nested.private", () => new XmlSerializer(Type.GetType("Outer+PrivNested")));
        Case("xs.ctor.noattr.dup.type", () => new XmlSerializer(typeof(DupType1[])));
        Case("xs.ctor.generic", () => new XmlSerializer(typeof(Opened<int>)).GetType().Name + "|" + Xs(new Opened<int>()));
        Case("xs.ctor.generic.nested", () => Xs(new Opened<Pt>()) + "|" + Xs(new Opened<List<string>>()));
        Case("xs.ctor.array.of.array", () => Xs(new[] { new[] { 1 }, new[] { 2, 3 } }));
        Case("xs.ctor.multi.array", () => Xs(new int[1, 1]));
        Case("xs.mapping", () => { var m = new SoapReflectionImporter().ImportTypeMapping(typeof(XBase)); return m.ElementName + "|" + m.Namespace + "|" + m.TypeName + "|" + m.XsdElementName; });
        Case("xs.mapping.xml", () => { var m = new XmlReflectionImporter().ImportTypeMapping(typeof(XRootAttr)); return m.ElementName + "|" + m.Namespace + "|" + m.TypeName + "|" + m.XsdElementName + "|" + m.TypeFullName; });
        Case("xs.mapping.members", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportMembersMapping("r", "urn:r", new[] { new XmlReflectionMember { MemberName = "a", MemberType = typeof(int) }, new XmlReflectionMember { MemberName = "b", MemberType = typeof(string) } }, true); return m.Count + "|" + m.ElementName + "|" + m[0].MemberName + "|" + m[1].ElementName + "|" + m.TypeName; });
        Case("xs.schemas", () => { var imp = new XmlReflectionImporter(); var ex = new XmlSchemaExporter(new XmlSchemas()); var m = imp.ImportTypeMapping(typeof(XRoot)); var schemas = new XmlSchemas(); var e = new XmlSchemaExporter(schemas); e.ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.holder", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XHolder)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.choice", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XChoice)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.enum", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XEnum)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.poco", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(Poco)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.nullable", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XNullable)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemas.any", () => { var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XAnyEl)); var schemas = new XmlSchemas(); new XmlSchemaExporter(schemas).ExportTypeMapping(m); return Schemas2(schemas); });
        Case("xs.schemaimport", () => { var xsd = XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema'><xs:element name='e'><xs:complexType><xs:sequence><xs:element name='a' type='xs:int'/><xs:element name='b' type='xs:string' minOccurs='0' maxOccurs='unbounded'/></xs:sequence><xs:attribute name='x' type='xs:string'/></xs:complexType></xs:element></xs:schema>"), null); var schemas = new XmlSchemas(); schemas.Add(xsd); var imp = new XmlSchemaImporter(schemas); var m = imp.ImportTypeMapping(new XmlQualifiedName("e", "")); return m.ElementName + "|" + m.TypeName + "|" + m.TypeFullName; });
        Case("xs.schemaimport.missing", () => { var imp = new XmlSchemaImporter(new XmlSchemas()); return imp.ImportTypeMapping(new XmlQualifiedName("nope", "")).ElementName; });
        Case("xs.schemas.collection", () => { var s = new XmlSchemas(); var a = XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema' targetNamespace='urn:a'><xs:element name='e'/></xs:schema>"), null); s.Add(a); s.Add(a); return s.Count + "|" + s.Contains("urn:a") + "|" + s[0].TargetNamespace + "|" + s.IsCompiled + "|" + s.Find(new XmlQualifiedName("e", "urn:a"), typeof(XmlSchemaElement)).GetType().Name + "|" + s.GetSchemas("urn:a").Count; });
        Case("xs.codeexport", () => { var cu = new System.CodeDom.CodeCompileUnit(); var ns = new System.CodeDom.CodeNamespace("N"); cu.Namespaces.Add(ns); var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XBase)); var ce = new XmlCodeExporter(ns, cu); ce.ExportTypeMapping(m); var sw = new StringWriter(); new Microsoft.CSharp.CSharpCodeProvider().GenerateCodeFromCompileUnit(cu, sw, null); return sw.ToString().Replace("\r\n", "|"); });
        Case("xs.codeexport.poco", () => { var cu = new System.CodeDom.CodeCompileUnit(); var ns = new System.CodeDom.CodeNamespace("N"); cu.Namespaces.Add(ns); var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XRoot)); var ce = new XmlCodeExporter(ns, cu); ce.ExportTypeMapping(m); var sw = new StringWriter(); new Microsoft.CSharp.CSharpCodeProvider().GenerateCodeFromCompileUnit(cu, sw, null); return sw.ToString().Replace("\r\n", "|"); });
        Case("xs.codeexport.vb", () => { var cu = new System.CodeDom.CodeCompileUnit(); var ns = new System.CodeDom.CodeNamespace("N"); cu.Namespaces.Add(ns); var imp = new XmlReflectionImporter(); var m = imp.ImportTypeMapping(typeof(XEnum)); var ce = new XmlCodeExporter(ns, cu); ce.ExportTypeMapping(m); var sw = new StringWriter(); new Microsoft.VisualBasic.VBCodeProvider().GenerateCodeFromCompileUnit(cu, sw, null); return sw.ToString().Replace("\r\n", "|"); });
        Case("xs.xmlattributes", () => { var a = new XmlAttributes(typeof(XRoot).GetField("At")); return (a.XmlAttribute != null) + "|" + a.XmlAttribute.AttributeName + "|" + a.XmlIgnore + "|" + (a.XmlElements.Count) + "|" + (a.XmlDefaultValue == null); });
        Case("xs.xmlattributes.def", () => { var a = new XmlAttributes(typeof(XRoot).GetField("Def")); return a.XmlDefaultValue + "|" + a.XmlDefaultValue.GetType().Name; });
        Case("xs.fromtypes", () => XmlSerializer.FromTypes(new[] { typeof(Pt), typeof(XBase) }).Length);
        Case("xs.fromtypes.null", () => XmlSerializer.FromTypes(null));
        Case("xs.fromtypes.bad", () => XmlSerializer.FromTypes(new[] { typeof(XNoCtor) }));
        Case("xs.fromtypes.mappings", () => XmlSerializer.FromMappings(new XmlMapping[] { new XmlReflectionImporter().ImportTypeMapping(typeof(XBase)) }).Length);
        Case("xs.getxmlserializerassemblyname", () => XmlSerializer.GetXmlSerializerAssemblyName(typeof(XBase)));
        Case("xs.hashcode", () => new XmlSerializer(typeof(XBase)).Equals(new XmlSerializer(typeof(XBase))) + "|" + (XmlSerializer.FromTypes(new[] { typeof(XBase) })[0] != null));
        Case("xs.ns.collection", () => { var ns = new XmlSerializerNamespaces(); ns.Add("a", "urn:a"); ns.Add("b", "urn:b"); ns.Add("a", "urn:c"); return ns.Count + "|" + string.Join(",", ns.ToArray().Select(q => q.Name + "=" + q.Namespace).ToArray()); });
        Case("xs.ns.collection.bad", () => { var ns = new XmlSerializerNamespaces(); ns.Add("a b", "urn:a"); return ns.Count; });
        Case("xs.ns.collection.null", () => { var ns = new XmlSerializerNamespaces(); ns.Add(null, "urn:a"); return ns.Count + "|" + ns.ToArray()[0].Name; });
        Case("xs.ns.collection.nullns", () => { var ns = new XmlSerializerNamespaces(); ns.Add("a", null); return ns.Count + "|" + ns.ToArray()[0].Namespace.Length; });
        Case("xs.ns.collection.xml", () => { var ns = new XmlSerializerNamespaces(); ns.Add("xml", "urn:a"); return ns.Count; });
        Case("xs.ns.collection.xmlns", () => { var ns = new XmlSerializerNamespaces(); ns.Add("xmlns", "urn:a"); return ns.Count; });

        // exception messages of invalid types
        Case("xs.err.private.field", () => Xs(new PrivT2()));
        Case("xs.err.nested.interface", () => new XmlSerializer(typeof(XNested)).ToString().Length);
        Case("xs.err.cant.serialize.delegate", () => new XmlSerializer(typeof(DelHolder)));
        Case("xs.err.icollection.noadd", () => new XmlSerializer(typeof(NoAddColl)));
        Case("xs.err.ienumerable.noadd", () => new XmlSerializer(typeof(NoAddEnum)));
        Case("xs.err.attribute.complex", () => new XmlSerializer(typeof(AttrComplex)));
        Case("xs.err.text.complex", () => new XmlSerializer(typeof(TextComplex)));
        Case("xs.err.arrayitem.bad", () => new XmlSerializer(typeof(ArrayItemBad)));
        Case("xs.err.two.text", () => new XmlSerializer(typeof(TwoText)));
        Case("xs.err.choice.missing", () => new XmlSerializer(typeof(ChoiceMissing)));
        Case("xs.err.enum.dup", () => new XmlSerializer(typeof(EnumDupHolder)));
        Case("xs.err.name.invalid", () => new XmlSerializer(typeof(BadName)));
        Case("xs.err.readonly.ctor", () => new XmlSerializer(typeof(ReadOnlyCtor)));
        Case("xs.err.inherit.dup", () => new XmlSerializer(typeof(DerivedDup)));
        Case("xs.err.dup.typename", () => new XmlSerializer(typeof(DupHolder)));
        Case("xs.err.ns.root.mismatch", () => new XmlSerializer(typeof(XBase), new XmlRootAttribute(" ")));
    }
    class FooImplDummy { }
    static string Schemas(XmlSchemaSet set) {
        var sb = new StringBuilder();
        foreach (XmlSchema s in set.Schemas().Cast<XmlSchema>().OrderBy(x => x.TargetNamespace)) { var sw = new StringWriter(); s.Write(sw); sb.Append(sw.ToString().Replace("\r\n", "|")).Append("##"); }
        return sb.ToString();
    }
    static string Schemas2(XmlSchemas set) {
        var sb = new StringBuilder();
        foreach (XmlSchema s in set.Cast<XmlSchema>().OrderBy(x => x.TargetNamespace)) { var sw = new StringWriter(); s.Write(sw); sb.Append(sw.ToString().Replace("\r\n", "|")).Append("##"); }
        return sb.ToString();
    }
    static string Import(string xsd) {
        var set = new XmlSchemaSet(); set.Add(null, XmlReader.Create(new StringReader(xsd)));
        var i = new XsdDataContractImporter();
        i.Import(set);
        return Code(i);
    }
    static string Code(XsdDataContractImporter i) {
        var sw = new StringWriter(); new Microsoft.CSharp.CSharpCodeProvider().GenerateCodeFromCompileUnit(i.CodeCompileUnit, sw, new System.CodeDom.Compiler.CodeGeneratorOptions { BlankLinesBetweenMembers = false });
        return string.Join("|", sw.ToString().Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("// ") && !l.StartsWith("//-") && !l.StartsWith("Runtime Version")).ToArray());
    }
}
public class FooImpl : IFoo { }
public class DoubleHolder { public double V; }
public class BoolHolder { public bool V; }
public class DtHolder { public DateTime V; }
public class StrHolder { public string V; }
class PrivateT { public int A; }
public class Outer { class PrivNested { public int A; } public class Pub { } }
public class DupType1 { }
public class PrivT2 { int p = 1; public int A { get { return p; } } }
public class DelHolder { public Action A; }
public class NoAddColl : ICollection { public int Count { get { return 0; } } public bool IsSynchronized { get { return false; } } public object SyncRoot { get { return this; } } public void CopyTo(Array a, int i) { } public IEnumerator GetEnumerator() { return new object[0].GetEnumerator(); } }
public class NoAddEnum : IEnumerable { public IEnumerator GetEnumerator() { return new object[0].GetEnumerator(); } }
public class AttrComplex { [XmlAttribute] public Pt P; }
public class TextComplex { [XmlText] public Pt P; }
public class ArrayItemBad { [XmlArrayItem(typeof(int))] public string[] A; }
public class TwoText { [XmlText] public string A; [XmlText] public string B; }
public class ChoiceMissing { [XmlChoiceIdentifier("Nope")] [XmlElement("a", typeof(int))] [XmlElement("b", typeof(string))] public object V; }
public class EnumDupHolder { public EnumDup E; }
public enum EnumDup { [XmlEnum("x")] A, [XmlEnum("x")] B }
public class BadName { [XmlElement("a b")] public int A; }
public class ReadOnlyCtor { public ReadOnlyCtor(int x) { } }
public class DerivedDup : XBase { public new int B; }
public class DupHolder { public Ns1.Same A; public Ns2.Same B; }
namespace Ns1 { public class Same { public int A; } }
namespace Ns2 { public class Same { public int B; } }
