using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Microsoft.CSharp;

// Dynamic languages runtime (dynamic/Microsoft.CSharp binder, ExpandoObject, DynamicObject), expression trees, Reflection.Emit, CodeDom compilation, Thread.Abort, finalizers, AppDomain events: the building blocks of scripting, ORM and mocking libraries.
public class Pt { public int X; public int Y { get; set; } public override string ToString() { return "Pt(" + X + "," + Y + ")"; } public static Pt operator +(Pt a, Pt b) { return new Pt { X = a.X + b.X, Y = a.Y + b.Y }; } public static implicit operator int(Pt p) { return p.X; } public string Hello(string n, int k = 2) { return n + k; } public int this[int i] { get { return i * 10; } set { X = value; } } public event EventHandler Ev; public void Fire() { if (Ev != null) Ev(this, EventArgs.Empty); } public static int Sm(int a) { return a + 1; } private int hidden = 5; }
public class Bag : DynamicObject {
    Dictionary<string, object> d = new Dictionary<string, object>();
    public override bool TryGetMember(GetMemberBinder b, out object r) { return d.TryGetValue(b.Name, out r); }
    public override bool TrySetMember(SetMemberBinder b, object v) { d[b.Name] = v; return true; }
    public override bool TryInvokeMember(InvokeMemberBinder b, object[] a, out object r) { r = b.Name + "(" + string.Join(",", a.Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray()) + ")" + b.CallInfo.ArgumentCount + ":" + string.Join("|", b.CallInfo.ArgumentNames.ToArray()); return true; }
    public override bool TryBinaryOperation(BinaryOperationBinder b, object a, out object r) { r = b.Operation + ":" + a; return true; }
    public override bool TryUnaryOperation(UnaryOperationBinder b, out object r) { r = "U" + b.Operation; return true; }
    public override bool TryConvert(ConvertBinder b, out object r) { r = b.Type == typeof(int) ? (object)42 : null; return b.Type == typeof(int); }
    public override bool TryGetIndex(GetIndexBinder b, object[] i, out object r) { r = "idx" + i.Length + ":" + i[0]; return true; }
    public override bool TryInvoke(InvokeBinder b, object[] a, out object r) { r = "invoke" + a.Length; return true; }
    public override IEnumerable<string> GetDynamicMemberNames() { return d.Keys; }
}
public interface IFoo { int Foo(int x); string Name { get; set; } }
public class Fin { public static List<string> Log = new List<string>(); public string N; ~Fin() { lock (Log) Log.Add("fin " + N); } }
class P {
    static StringBuilder Out = new StringBuilder();
    static string Fmt(object o) {
        if (o == null) return "null";
        if (o is string) return "\"" + o + "\"";
        if (o is double) return ((double)o).ToString("R", CultureInfo.InvariantCulture);
        if (o is float) return ((float)o).ToString("R", CultureInfo.InvariantCulture);
        if (o is IFormattable && !(o is Enum)) return o.GetType().Name + ":" + ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
        if (o is Type) return "type " + ((Type)o).FullName;
        if (o is Array || (o is IEnumerable && !(o is ExpandoObject) && !(o is DynamicObject))) { var l = new List<string>(); foreach (var x in (IEnumerable)o) l.Add(Fmt(x)); return "[" + string.Join(",", l.ToArray()) + "]"; }
        return o.GetType().Name + ":" + o;
    }
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { r = Fmt(body()); } catch (Exception e) { var x = e; r = "THROW " + e.GetType().FullName + " | " + Clean(e.Message); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static string Clean(string s) { return s == null ? "" : s.Replace("\r\n", "\\n"); }
    static void Main() {
        Dyn(); Expr(); Emit(); CodeDomCases(); Misc();
    }
    static void Dyn() {
        Case("dyn.int.add", () => { dynamic a = 5, b = 7; return a + b; });
        Case("dyn.int.long", () => { dynamic a = 5, b = 7L; return a + b; });
        Case("dyn.int.double", () => { dynamic a = 5, b = 0.5; return a * b; });
        Case("dyn.str.concat", () => { dynamic a = "x", b = 7; return a + b; });
        Case("dyn.str.null", () => { dynamic a = "x", b = null; return a + b; });
        Case("dyn.decimal.div", () => { dynamic a = 1m, b = 3; return a / b; });
        Case("dyn.int.div0", () => { dynamic a = 1, b = 0; return a / b; });
        Case("dyn.overflow.checked", () => { dynamic a = int.MaxValue, b = 1; return unchecked(a + b); });
        Case("dyn.overflow.checked2", () => { dynamic a = int.MaxValue, b = 1; return checked(a + b); });
        Case("dyn.byte.add", () => { dynamic a = (byte)200, b = (byte)100; return a + b; });
        Case("dyn.char.add", () => { dynamic a = 'a', b = 1; return a + b; });
        Case("dyn.enum.or", () => { dynamic a = FileAccess.Read, b = FileAccess.Write; return a | b; });
        Case("dyn.datetime.sub", () => { dynamic a = new DateTime(2020, 5, 1), b = new DateTime(2020, 4, 1); return a - b; });
        Case("dyn.nullable", () => { dynamic a = (int?)5, b = (int?)null; return a + b; });
        Case("dyn.bool.and", () => { dynamic a = true, b = false; return a && b; });
        Case("dyn.cmp", () => { dynamic a = 5, b = 5.0; return new object[] { a == b, a < b, a != b }; });
        Case("dyn.shift", () => { dynamic a = 1, b = 33; return a << b; });
        Case("dyn.unary", () => { dynamic a = 5; return new object[] { -a, ~a, !(a == 5), +a }; });
        Case("dyn.incr", () => { dynamic a = 5; a++; a += 2; return a; });
        Case("dyn.string.method", () => { dynamic s = "Hello"; return s.ToUpper() + s.Length + s.Substring(1, 2); });
        Case("dyn.string.method.missing", () => { dynamic s = "Hello"; return s.NoSuch(); });
        Case("dyn.string.prop.missing", () => { dynamic s = "Hello"; return s.NoSuch; });
        Case("dyn.null.deref", () => { dynamic s = null; return s.Length; });
        Case("dyn.null.method", () => { dynamic s = null; return s.ToString(); });
        Case("dyn.badarg", () => { dynamic s = "Hello"; return s.Substring("a"); });
        Case("dyn.badarg.count", () => { dynamic s = "Hello"; return s.Substring(1, 2, 3); });
        Case("dyn.pt.field", () => { dynamic p = new Pt { X = 3 }; p.X = 9; return p.X + p.Y; });
        Case("dyn.pt.op", () => { dynamic p = new Pt { X = 3 }, q = new Pt { X = 4, Y = 1 }; return p + q; });
        Case("dyn.pt.implicit", () => { dynamic p = new Pt { X = 3 }; int i = p; return i; });
        Case("dyn.pt.convert.fail", () => { dynamic p = new Pt { X = 3 }; string s = p; return s; });
        Case("dyn.pt.indexer", () => { dynamic p = new Pt(); p[1] = 7; return new object[] { p[4], p.X }; });
        Case("dyn.pt.method.default", () => { dynamic p = new Pt(); return p.Hello("a"); });
        Case("dyn.pt.method.named", () => { dynamic p = new Pt(); return p.Hello(k: 5, n: "z"); });
        Case("dyn.pt.static", () => { dynamic t = typeof(Pt); return Pt.Sm((dynamic)4); });
        Case("dyn.pt.event", () => { dynamic p = new Pt(); int n = 0; p.Ev += (EventHandler)((s, e) => n++); p.Fire(); return n; });
        Case("dyn.pt.private", () => { dynamic p = new Pt(); return p.hidden; });
        Case("dyn.anon", () => { dynamic a = new { A = 1, B = "x" }; return a.A + a.B; });
        Case("dyn.anon.internal", () => { var o = new { A = 1 }; dynamic a = o; return a.A; });
        Case("dyn.list.foreach", () => { dynamic l = new List<int> { 1, 2, 3 }; int s = 0; foreach (var x in l) s += x; return s; });
        Case("dyn.list.add", () => { dynamic l = new List<int>(); l.Add(4); l.Add(5); return l.Count; });
        Case("dyn.array.index", () => { dynamic a = new[] { 1, 2, 3 }; return a[1] + a.Length; });
        Case("dyn.dict", () => { dynamic d = new Dictionary<string, int> { { "a", 1 } }; return d["a"] + d.Count; });
        Case("dyn.generic.method", () => { dynamic a = new[] { 3, 1, 2 }; return Enumerable.Max(a); });
        Case("dyn.linq", () => { dynamic a = new List<int> { 3, 1, 2 }; return ((IEnumerable<int>)a).OrderBy(x => x).ToList(); });
        Case("dyn.delegate.invoke", () => { dynamic f = (Func<int, int>)(x => x * 2); return f(21); });
        Case("dyn.lambda.arg", () => { dynamic l = new List<int> { 1, 2, 3 }; return l.FindAll((Predicate<int>)(x => x > 1)).Count; });
        Case("dyn.expando.basic", () => { dynamic e = new ExpandoObject(); e.A = 1; e.B = "x"; e.F = (Func<int, int>)(x => x + 1); return new object[] { e.A, e.B, e.F(4), ((IDictionary<string, object>)e).Count }; });
        Case("dyn.expando.missing", () => { dynamic e = new ExpandoObject(); return e.Nope; });
        Case("dyn.expando.dict", () => { dynamic e = new ExpandoObject(); var d = (IDictionary<string, object>)e; d["Q"] = 3; d["Z"] = 4; d.Remove("Q"); return new object[] { string.Join(",", d.Keys.ToArray()), e.Z }; });
        Case("dyn.expando.events", () => { dynamic e = new ExpandoObject(); int n = 0; ((INotifyPropertyChanged_)new NPC(e)).Hook(() => n++); e.A = 1; e.A = 2; return n; });
        Case("dyn.expando.json", () => { dynamic e = new ExpandoObject(); e.A = 1; e.B = new ExpandoObject(); e.B.C = "x"; return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(e); });
        Case("dyn.dynobj.get", () => { dynamic b = new Bag(); b.A = 5; return b.A; });
        Case("dyn.dynobj.getmissing", () => { dynamic b = new Bag(); return b.Zed; });
        Case("dyn.dynobj.invoke", () => { dynamic b = new Bag(); return b.Run(1, "x", n: 3); });
        Case("dyn.dynobj.binop", () => { dynamic b = new Bag(); return new object[] { b + 1, b * 2, b - "s" }; });
        Case("dyn.dynobj.unary", () => { dynamic b = new Bag(); return new object[] { -b, !b, ~b }; });
        Case("dyn.dynobj.convert", () => { dynamic b = new Bag(); int i = b; return i; });
        Case("dyn.dynobj.convert.fail", () => { dynamic b = new Bag(); string i = b; return i; });
        Case("dyn.dynobj.index", () => { dynamic b = new Bag(); return b[7, 8]; });
        Case("dyn.dynobj.call", () => { dynamic b = new Bag(); return b(1, 2, 3); });
        Case("dyn.dynobj.names", () => { var b = new Bag(); dynamic d = b; d.A = 1; d.B = 2; return b.GetDynamicMemberNames(); });
        Case("dyn.dynobj.setindex.unsupported", () => { dynamic b = new Bag(); b[1] = 2; return 0; });
        Case("dyn.cast.generic", () => { dynamic o = 5; return (long)o + (double)o; });
        Case("dyn.cast.unbox.fail", () => { dynamic o = 5; return (long)(object)o == 5; });
        Case("dyn.cast.string.int", () => { dynamic o = "5"; return (int)o; });
        Case("dyn.is", () => { dynamic o = "x"; return new object[] { o is string, o is int, o as string }; });
        Case("dyn.typeof", () => { dynamic o = 5.5; return ((object)o).GetType().Name; });
        Case("dyn.tostring.format", () => { dynamic o = 1234.5; return o.ToString("N2", CultureInfo.InvariantCulture); });
        Case("dyn.static.type.error", () => { dynamic o = typeof(string); return o.FullName; });
        Case("dyn.interface", () => { dynamic o = new List<int> { 1 }; IList l = o; return l.Count; });
        Case("dyn.ambiguous", () => { dynamic a = null; return Amb(a); });
        Case("dyn.overload", () => { dynamic a = 5, b = "s", c = 1.5; return Ov(a) + Ov(b) + Ov(c); });
        Case("dyn.params", () => { dynamic a = 5; return Pm(a, 1, 2, 3); });
        Case("dyn.ref.fail", () => { dynamic a = 5; int x = 0; return Rf(ref x, a); });
        Case("dyn.callsite.cache", () => { int s = 0; for (int i = 0; i < 100; i++) { dynamic v = i % 2 == 0 ? (object)i : (object)(i + 0.5); s += (int)(v * 2); } return s; });
        Case("dyn.binder.msg.op", () => { dynamic a = new object(), b = 1; return a + b; });
        Case("dyn.binder.msg.op2", () => { dynamic a = "s", b = 1; return a - b; });
        Case("dyn.binder.msg.arg", () => { dynamic a = new Pt(); return a.Hello(1); });
        Case("dyn.binder.msg.conv", () => { dynamic a = new object(); int i = a; return i; });
        Case("dyn.binder.msg.index", () => { dynamic a = new object(); return a[0]; });
        Case("dyn.binder.msg.invoke", () => { dynamic a = 5; return a(); });
        Case("dyn.binder.msg.set", () => { dynamic a = "s"; a.Length = 5; return 0; });
        Case("dyn.binder.msg.ctor", () => { dynamic t = typeof(Pt); return Activator.CreateInstance(t, (dynamic)1); });
        Case("dyn.binder.msg.nullop", () => { dynamic a = null; return a + 1; });
        Case("dyn.binder.msg.nullidx", () => { dynamic a = null; return a[1]; });
        Case("dyn.binder.msg.nullconv", () => { dynamic a = null; int i = a; return i; });
        Case("dyn.binder.msg.void", () => { dynamic l = new List<int>(); var x = l.Clear(); return x; });
        Case("dyn.binder.msg.accessibility", () => { dynamic l = new Hid(); return l.Prot; });
        Case("dyn.com.string", () => { dynamic o = new StringBuilder("ab"); o.Append("c"); return o.ToString(); });
    }
    class Hid { protected int Prot = 3; }
    static string Amb(string s) { return "s"; } static string Amb(object s) { return "o"; } static string Amb(int[] s) { return "a"; }
    static string Ov(int x) { return "i"; } static string Ov(string x) { return "s"; } static string Ov(object x) { return "o"; }
    static string Pm(int a, params int[] r) { return a + ":" + r.Length; }
    static string Rf(ref int a, int b) { return "r"; }
    class NPC { dynamic e; public NPC(dynamic e) { this.e = e; } public void Hook(Action a) { ((System.ComponentModel.INotifyPropertyChanged)e).PropertyChanged += (s, ev) => a(); } }
    interface INotifyPropertyChanged_ { void Hook(Action a); }
    static void Expr() {
        var px = Expression.Parameter(typeof(int), "x"); var py = Expression.Parameter(typeof(int), "y");
        Case("expr.add", () => Expression.Lambda<Func<int, int, int>>(Expression.Add(px, py), px, py).Compile()(3, 4));
        Case("expr.tostring", () => Expression.Lambda<Func<int, int, int>>(Expression.Multiply(Expression.Add(px, py), Expression.Constant(2)), px, py).ToString());
        Case("expr.addchecked", () => Expression.Lambda<Func<int, int, int>>(Expression.AddChecked(px, py), px, py).Compile()(int.MaxValue, 1));
        Case("expr.convert.nullable", () => { var p = Expression.Parameter(typeof(int?), "n"); return Expression.Lambda<Func<int?, int>>(Expression.Coalesce(p, Expression.Constant(9)), p).Compile()(null); });
        Case("expr.convert.double", () => { var p = Expression.Parameter(typeof(double), "d"); return Expression.Lambda<Func<double, int>>(Expression.Convert(p, typeof(int)), p).Compile()(3.99); });
        Case("expr.convertchecked.fail", () => { var p = Expression.Parameter(typeof(double), "d"); return Expression.Lambda<Func<double, int>>(Expression.ConvertChecked(p, typeof(int)), p).Compile()(3e10); });
        Case("expr.divide.zero", () => Expression.Lambda<Func<int, int, int>>(Expression.Divide(px, py), px, py).Compile()(1, 0));
        Case("expr.divide.double.zero", () => { var a = Expression.Parameter(typeof(double)); var b = Expression.Parameter(typeof(double)); return Expression.Lambda<Func<double, double, double>>(Expression.Divide(a, b), a, b).Compile()(1, 0); });
        Case("expr.power", () => { var a = Expression.Parameter(typeof(double)); return Expression.Lambda<Func<double, double>>(Expression.Power(a, Expression.Constant(2.5)), a).Compile()(3); });
        Case("expr.modulo.neg", () => Expression.Lambda<Func<int, int, int>>(Expression.Modulo(px, py), px, py).Compile()(-7, 3));
        Case("expr.leftshift", () => Expression.Lambda<Func<int, int, int>>(Expression.LeftShift(px, py), px, py).Compile()(1, 35));
        Case("expr.unsigned.cmp", () => { var a = Expression.Parameter(typeof(uint)); var b = Expression.Parameter(typeof(uint)); return Expression.Lambda<Func<uint, uint, bool>>(Expression.LessThan(a, b), a, b).Compile()(1, uint.MaxValue); });
        Case("expr.string.concat", () => { var a = Expression.Parameter(typeof(string)); return Expression.Lambda<Func<string, string>>(Expression.Add(a, Expression.Constant("!"), typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) })), a).Compile()("hi"); });
        Case("expr.condition", () => Expression.Lambda<Func<int, string>>(Expression.Condition(Expression.GreaterThan(px, Expression.Constant(0)), Expression.Constant("pos"), Expression.Constant("nonpos")), px).Compile()(-1));
        Case("expr.call.instance", () => { var s = Expression.Parameter(typeof(string)); return Expression.Lambda<Func<string, string>>(Expression.Call(s, typeof(string).GetMethod("ToUpper", Type.EmptyTypes)), s).Compile()("abc"); });
        Case("expr.call.static.params", () => Expression.Lambda<Func<string>>(Expression.Call(typeof(string).GetMethod("Format", new[] { typeof(string), typeof(object[]) }), Expression.Constant("{0}-{1}"), Expression.NewArrayInit(typeof(object), Expression.Constant(1, typeof(object)), Expression.Constant("b", typeof(object))))).Compile()());
        Case("expr.new.memberinit", () => Expression.Lambda<Func<Pt>>(Expression.MemberInit(Expression.New(typeof(Pt)), Expression.Bind(typeof(Pt).GetField("X"), Expression.Constant(7)), Expression.Bind(typeof(Pt).GetProperty("Y"), Expression.Constant(8)))).Compile()());
        Case("expr.listinit", () => Expression.Lambda<Func<List<int>>>(Expression.ListInit(Expression.New(typeof(List<int>)), Expression.ElementInit(typeof(List<int>).GetMethod("Add"), Expression.Constant(1)), Expression.ElementInit(typeof(List<int>).GetMethod("Add"), Expression.Constant(2)))).Compile()().Count);
        Case("expr.newarraybounds", () => Expression.Lambda<Func<int[]>>(Expression.NewArrayBounds(typeof(int), Expression.Constant(4))).Compile()().Length);
        Case("expr.arrayindex", () => { var a = Expression.Parameter(typeof(int[])); return Expression.Lambda<Func<int[], int>>(Expression.ArrayIndex(a, Expression.Constant(5)), a).Compile()(new int[2]); });
        Case("expr.arraylength", () => { var a = Expression.Parameter(typeof(int[])); return Expression.Lambda<Func<int[], int>>(Expression.ArrayLength(a), a).Compile()(new int[3]); });
        Case("expr.nullref", () => { var s = Expression.Parameter(typeof(string)); return Expression.Lambda<Func<string, int>>(Expression.Property(s, "Length"), s).Compile()(null); });
        Case("expr.block.assign", () => { var v = Expression.Variable(typeof(int), "v"); return Expression.Lambda<Func<int>>(Expression.Block(new[] { v }, Expression.Assign(v, Expression.Constant(5)), Expression.AddAssign(v, Expression.Constant(3)), v)).Compile()(); });
        Case("expr.loop", () => { var v = Expression.Variable(typeof(int)); var s = Expression.Variable(typeof(int)); var brk = Expression.Label(typeof(int)); return Expression.Lambda<Func<int>>(Expression.Block(new[] { v, s }, Expression.Loop(Expression.IfThenElse(Expression.LessThan(v, Expression.Constant(10)), Expression.Block(Expression.AddAssign(s, v), Expression.PreIncrementAssign(v)), Expression.Break(brk, s)), brk))).Compile()(); });
        Case("expr.switch", () => { var a = Expression.Parameter(typeof(int)); return Expression.Lambda<Func<int, string>>(Expression.Switch(a, Expression.Constant("d"), Expression.SwitchCase(Expression.Constant("one"), Expression.Constant(1)), Expression.SwitchCase(Expression.Constant("few"), Expression.Constant(2), Expression.Constant(3))), a).Compile()(3); });
        Case("expr.switch.string", () => { var a = Expression.Parameter(typeof(string)); return Expression.Lambda<Func<string, int>>(Expression.Switch(a, Expression.Constant(0), Expression.SwitchCase(Expression.Constant(1), Expression.Constant("a")), Expression.SwitchCase(Expression.Constant(2), Expression.Constant("b"))), a).Compile()("b"); });
        Case("expr.trycatch", () => { var e = Expression.Parameter(typeof(Exception)); return Expression.Lambda<Func<string>>(Expression.TryCatch(Expression.Block(Expression.Throw(Expression.New(typeof(InvalidOperationException).GetConstructor(new[] { typeof(string) }), Expression.Constant("boom"))), Expression.Constant("no")), Expression.Catch(e, Expression.Property(e, "Message")))).Compile()(); });
        Case("expr.tryfinally", () => { var list = new List<string>(); var f = Expression.Lambda<Action>(Expression.TryFinally(Expression.Call(Expression.Constant(list), typeof(List<string>).GetMethod("Add"), Expression.Constant("body")), Expression.Call(Expression.Constant(list), typeof(List<string>).GetMethod("Add"), Expression.Constant("fin")))).Compile(); f(); return list; });
        Case("expr.tryfault", () => { var list = new List<string>(); var f = Expression.Lambda<Action>(Expression.TryFault(Expression.Throw(Expression.New(typeof(Exception))), Expression.Call(Expression.Constant(list), typeof(List<string>).GetMethod("Add"), Expression.Constant("fault")))).Compile(); try { f(); } catch (Exception) { list.Add("caught"); } return list; });
        Case("expr.invoke", () => { var f = Expression.Parameter(typeof(Func<int, int>)); return Expression.Lambda<Func<Func<int, int>, int>>(Expression.Invoke(f, Expression.Constant(20)), f).Compile()(x => x + 1); });
        Case("expr.closure", () => { int k = 10; Expression<Func<int, int>> e = x => x + k; k = 20; return e.Compile()(1); });
        Case("expr.closure.tostring", () => { int k = 10; Expression<Func<int, int>> e = x => x + k; return e.ToString(); });
        Case("expr.quote", () => { Expression<Func<int, Expression<Func<int>>>> e = x => () => x; return e.Compile()(5).Compile()(); });
        Case("expr.lambda.nested", () => { Expression<Func<int, Func<int, int>>> e = a => b => a * b; return e.Compile()(6)(7); });
        Case("expr.typeis", () => { var o = Expression.Parameter(typeof(object)); return Expression.Lambda<Func<object, bool>>(Expression.TypeIs(o, typeof(string)), o).Compile()("x"); });
        Case("expr.typeas", () => { var o = Expression.Parameter(typeof(object)); return Expression.Lambda<Func<object, string>>(Expression.TypeAs(o, typeof(string)), o).Compile()(3); });
        Case("expr.unbox.fail", () => { var o = Expression.Parameter(typeof(object)); return Expression.Lambda<Func<object, int>>(Expression.Unbox(o, typeof(int)), o).Compile()("x"); });
        Case("expr.convert.fail", () => { var o = Expression.Parameter(typeof(object)); return Expression.Lambda<Func<object, string>>(Expression.Convert(o, typeof(string)), o).Compile()(5); });
        Case("expr.equal.nullable", () => { var a = Expression.Parameter(typeof(int?)); var b = Expression.Parameter(typeof(int?)); return Expression.Lambda<Func<int?, int?, bool>>(Expression.Equal(a, b), a, b).Compile()(null, null); });
        Case("expr.add.nullable.lifted", () => { var a = Expression.Parameter(typeof(int?)); var b = Expression.Parameter(typeof(int?)); return Expression.Lambda<Func<int?, int?, int?>>(Expression.Add(a, b), a, b).Compile()(1, null); });
        Case("expr.equal.decimal", () => { var a = Expression.Parameter(typeof(decimal)); return Expression.Lambda<Func<decimal, bool>>(Expression.Equal(a, Expression.Constant(1.0m)), a).Compile()(1m); });
        Case("expr.tostring.complex", () => { Expression<Func<Pt, int, string>> e = (p, n) => p.X > n ? p.Hello("a", n) : (p.Y + n).ToString(); return e.ToString(); });
        Case("expr.debugview", () => { Expression<Func<int, int>> e = x => x * 2 + 1; return (string)typeof(Expression).GetProperty("DebugView", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(e, null); });
        Case("expr.visitor", () => { Expression<Func<int, int>> e = x => x + 1; return new V().Visit(e).ToString(); });
        Case("expr.dynamic.compile", () => { var a = Expression.Parameter(typeof(object)); var bnd = Microsoft.CSharp.RuntimeBinder.Binder.BinaryOperation(Microsoft.CSharp.RuntimeBinder.CSharpBinderFlags.None, ExpressionType.Add, typeof(P), new[] { Microsoft.CSharp.RuntimeBinder.CSharpArgumentInfo.Create(Microsoft.CSharp.RuntimeBinder.CSharpArgumentInfoFlags.None, null), Microsoft.CSharp.RuntimeBinder.CSharpArgumentInfo.Create(Microsoft.CSharp.RuntimeBinder.CSharpArgumentInfoFlags.None, null) }); return Expression.Lambda<Func<object, object>>(Expression.Dynamic(bnd, typeof(object), a, Expression.Constant(2, typeof(object))), a).Compile()(40); });
        Case("expr.linq.where", () => { var q = new[] { 1, 2, 3, 4 }.AsQueryable().Where(x => x % 2 == 0).Select(x => x * 10); return new object[] { q.ToList(), q.Expression.ToString() }; });
        Case("expr.linq.groupby", () => new[] { "a", "bb", "cc", "d" }.AsQueryable().GroupBy(s => s.Length).Select(g => g.Key + ":" + g.Count()).ToList());
        Case("expr.sizes", () => { var l = new List<int>(); for (int i = 0; i < 300; i++) l.Add(i); Expression body = Expression.Constant(0); foreach (var i in l) body = Expression.Add(body, Expression.Constant(i)); return Expression.Lambda<Func<int>>(body).Compile()(); });
        Case("expr.emitted.ilsize", () => { Expression<Func<int, int>> e = x => x * 2; var d = e.Compile(); return d.Method.GetType().Name + "|" + d.Target.GetType().Name; });
        Case("expr.compile.preferInterpretation", () => { Expression<Func<int, int>> e = x => x * 2; return e.Compile(false)(21); });
    }
    class V : ExpressionVisitor { protected override Expression VisitBinary(BinaryExpression b) { return Expression.Subtract(b.Left, b.Right); } }
    static void Emit() {
        Func<Action<TypeBuilder>, Func<Type, object>, object> run = (def, use) => {
            var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("dyn" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run);
            var mb = ab.DefineDynamicModule("m");
            var tb = mb.DefineType("T.Dyn", TypeAttributes.Public | TypeAttributes.Class);
            def(tb);
            return use(tb.CreateType());
        };
        Case("emit.method", () => run(tb => { var m = tb.DefineMethod("Add", MethodAttributes.Public | MethodAttributes.Static, typeof(int), new[] { typeof(int), typeof(int) }); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ret); }, t => t.GetMethod("Add").Invoke(null, new object[] { 2, 3 })));
        Case("emit.type.info", () => run(tb => { tb.DefineDefaultConstructor(MethodAttributes.Public); tb.DefineField("f", typeof(string), FieldAttributes.Public); }, t => new object[] { t.FullName, t.Name, t.Namespace, t.IsClass, t.IsPublic, t.Attributes, t.BaseType, t.GetFields().Length, t.GetConstructors().Length, t.Assembly.GetName().Name.StartsWith("dyn"), t.Module.Name, t.Assembly.IsDynamic, t.ToString(), t.AssemblyQualifiedName.Substring(0, 6) }));
        Case("emit.property", () => run(tb => {
            tb.DefineDefaultConstructor(MethodAttributes.Public);
            var f = tb.DefineField("_v", typeof(int), FieldAttributes.Private);
            var p = tb.DefineProperty("V", PropertyAttributes.None, typeof(int), null);
            var g = tb.DefineMethod("get_V", MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, typeof(int), Type.EmptyTypes); var il = g.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, f); il.Emit(OpCodes.Ret);
            var s = tb.DefineMethod("set_V", MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, null, new[] { typeof(int) }); il = s.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, f); il.Emit(OpCodes.Ret);
            p.SetGetMethod(g); p.SetSetMethod(s); },
            t => { var o = Activator.CreateInstance(t); t.GetProperty("V").SetValue(o, 77, null); return new object[] { t.GetProperty("V").GetValue(o, null), TypeDescriptorNames(o) }; }));
        Case("emit.interface", () => run(tb => {
            tb.AddInterfaceImplementation(typeof(IFoo)); tb.DefineDefaultConstructor(MethodAttributes.Public);
            var m = tb.DefineMethod("Foo", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot, typeof(int), new[] { typeof(int) }); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldc_I4, 100); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ret);
            var f = tb.DefineField("n", typeof(string), FieldAttributes.Private);
            var g = tb.DefineMethod("get_Name", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.SpecialName | MethodAttributes.HideBySig | MethodAttributes.NewSlot, typeof(string), Type.EmptyTypes); il = g.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, f); il.Emit(OpCodes.Ret);
            var s = tb.DefineMethod("set_Name", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.SpecialName | MethodAttributes.HideBySig | MethodAttributes.NewSlot, null, new[] { typeof(string) }); il = s.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, f); il.Emit(OpCodes.Ret); },
            t => { var o = (IFoo)Activator.CreateInstance(t); o.Name = "nm"; return new object[] { o.Foo(5), o.Name, o is IFoo, t.GetInterfaces().Length }; }));
        Case("emit.interface.missing", () => run(tb => { tb.AddInterfaceImplementation(typeof(IFoo)); tb.DefineDefaultConstructor(MethodAttributes.Public); }, t => t.Name));
        Case("emit.abstract.missing", () => run(tb => { tb.SetParent(typeof(Stream)); tb.DefineDefaultConstructor(MethodAttributes.Public); }, t => Activator.CreateInstance(t)));
        Case("emit.ctor.base", () => run(tb => { tb.SetParent(typeof(Pt)); tb.DefineDefaultConstructor(MethodAttributes.Public); }, t => ((Pt)Activator.CreateInstance(t)).ToString()));
        Case("emit.override.tostring", () => run(tb => { tb.DefineDefaultConstructor(MethodAttributes.Public); var m = tb.DefineMethod("ToString", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(string), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldstr, "emitted"); il.Emit(OpCodes.Ret); }, t => Activator.CreateInstance(t).ToString()));
        Case("emit.generic.method", () => run(tb => { var m = tb.DefineMethod("Id", MethodAttributes.Public | MethodAttributes.Static); var gp = m.DefineGenericParameters("T"); m.SetParameters(gp[0]); m.SetReturnType(gp[0]); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ret); }, t => t.GetMethod("Id").MakeGenericMethod(typeof(string)).Invoke(null, new object[] { "gen" })));
        Case("emit.generic.type", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("g" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run); var mb = ab.DefineDynamicModule("m"); var tb = mb.DefineType("Box", TypeAttributes.Public); var gp = tb.DefineGenericParameters("T"); var f = tb.DefineField("v", gp[0], FieldAttributes.Public); tb.DefineDefaultConstructor(MethodAttributes.Public); var t = tb.CreateType(); var c = t.MakeGenericType(typeof(int)); var o = Activator.CreateInstance(c); c.GetField("v").SetValue(o, 5); return new object[] { c.Name, c.FullName, c.GetField("v").GetValue(o), t.IsGenericTypeDefinition, t.GetGenericArguments().Length, c.IsGenericType }; });
        Case("emit.enum", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("e" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run); var mb = ab.DefineDynamicModule("m"); var eb = mb.DefineEnum("E", TypeAttributes.Public, typeof(int)); eb.DefineLiteral("A", 1); eb.DefineLiteral("B", 2); var t = eb.CreateType(); return new object[] { Enum.GetNames(t), Enum.Parse(t, "B"), t.IsEnum, Enum.ToObject(t, 1) }; });
        Case("emit.attribute", () => run(tb => { tb.SetCustomAttribute(new CustomAttributeBuilder(typeof(ObsoleteAttribute).GetConstructor(new[] { typeof(string) }), new object[] { "old" })); }, t => ((ObsoleteAttribute)t.GetCustomAttributes(false)[0]).Message));
        Case("emit.static.ctor", () => run(tb => { var f = tb.DefineField("S", typeof(int), FieldAttributes.Public | FieldAttributes.Static); var c = tb.DefineTypeInitializer(); var il = c.GetILGenerator(); il.Emit(OpCodes.Ldc_I4, 123); il.Emit(OpCodes.Stsfld, f); il.Emit(OpCodes.Ret); }, t => t.GetField("S").GetValue(null)));
        Case("emit.exception.blocks", () => run(tb => { var m = tb.DefineMethod("M", MethodAttributes.Public | MethodAttributes.Static, typeof(string), Type.EmptyTypes); var il = m.GetILGenerator(); il.BeginExceptionBlock(); il.Emit(OpCodes.Ldstr, "x"); il.Emit(OpCodes.Newobj, typeof(InvalidOperationException).GetConstructor(new[] { typeof(string) })); il.Emit(OpCodes.Throw); il.BeginCatchBlock(typeof(InvalidOperationException)); il.Emit(OpCodes.Callvirt, typeof(Exception).GetProperty("Message").GetGetMethod()); il.Emit(OpCodes.Pop); il.BeginFinallyBlock(); il.Emit(OpCodes.Nop); il.EndExceptionBlock(); il.Emit(OpCodes.Ldstr, "done"); il.Emit(OpCodes.Ret); }, t => t.GetMethod("M").Invoke(null, null)));
        Case("emit.invalid.il", () => run(tb => { var m = tb.DefineMethod("M", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ret); }, t => t.GetMethod("M").Invoke(null, null)));
        Case("emit.no.ret", () => run(tb => { var m = tb.DefineMethod("M", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldc_I4_1); }, t => t.GetMethod("M").Invoke(null, null)));
        Case("emit.createtype.twice", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("t" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run); var tb = ab.DefineDynamicModule("m").DefineType("X"); var a = tb.CreateType(); var b = tb.CreateType(); return ReferenceEquals(a, b); });
        Case("emit.dup.type", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("d" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run); var mb = ab.DefineDynamicModule("m"); mb.DefineType("X"); mb.DefineType("X"); return "ok"; });
        Case("emit.dynamicmethod", () => { var dm = new DynamicMethod("sq", typeof(long), new[] { typeof(long) }, true); var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Dup); il.Emit(OpCodes.Mul); il.Emit(OpCodes.Ret); return new object[] { dm.Invoke(null, new object[] { 12L }), dm.Name, dm.ReturnType, dm.GetParameters().Length, dm.DeclaringType, dm.IsStatic, dm.Attributes, dm.CallingConvention, dm.ToString() }; });
        Case("emit.dynamicmethod.owner", () => { var dm = new DynamicMethod("peek", typeof(int), new[] { typeof(Pt) }, typeof(Pt), true); var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, typeof(Pt).GetField("hidden", BindingFlags.NonPublic | BindingFlags.Instance)); il.Emit(OpCodes.Ret); return ((Func<Pt, int>)dm.CreateDelegate(typeof(Func<Pt, int>)))(new Pt()); });
        Case("emit.dynamicmethod.visibility.fail", () => { var dm = new DynamicMethod("peek", typeof(int), new[] { typeof(Pt) }, false); var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, typeof(Pt).GetField("hidden", BindingFlags.NonPublic | BindingFlags.Instance)); il.Emit(OpCodes.Ret); return ((Func<Pt, int>)dm.CreateDelegate(typeof(Func<Pt, int>)))(new Pt()); });
        Case("emit.dynamicmethod.closed", () => { var dm = new DynamicMethod("c", typeof(string), new[] { typeof(string), typeof(int) }, typeof(P).Module); var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Box, typeof(int)); il.Emit(OpCodes.Call, typeof(string).GetMethod("Concat", new[] { typeof(object), typeof(object) })); il.Emit(OpCodes.Ret); var d = (Func<int, string>)dm.CreateDelegate(typeof(Func<int, string>), "pre"); return new object[] { d(5), d.Target, d.Method.Name }; });
        Case("emit.dynamicmethod.calli", () => { var dm = new DynamicMethod("ci", typeof(int), Type.EmptyTypes, typeof(P).Module); var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldc_I4, 3); il.Emit(OpCodes.Ldftn, typeof(Pt).GetMethod("Sm")); il.EmitCalli(OpCodes.Calli, CallingConventions.Standard, typeof(int), new[] { typeof(int) }, null); il.Emit(OpCodes.Ret); return dm.Invoke(null, null); });
        Case("emit.dynamicmethod.localbuilder", () => { var dm = new DynamicMethod("lb", typeof(int), Type.EmptyTypes, typeof(P).Module); var il = dm.GetILGenerator(); var l = il.DeclareLocal(typeof(int)); il.Emit(OpCodes.Ldc_I4, 9); il.Emit(OpCodes.Stloc, l); il.Emit(OpCodes.Ldloc, l); il.Emit(OpCodes.Ret); return new object[] { dm.Invoke(null, null), l.LocalIndex, l.LocalType, il.ILOffset }; });
        Case("emit.dynamicmethod.tailcall", () => { var dm = new DynamicMethod("tc", typeof(int), new[] { typeof(int) }, typeof(P).Module); var il = dm.GetILGenerator(); var done = il.DefineLabel(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Brfalse, done); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Sub); il.Emit(OpCodes.Tailcall); il.Emit(OpCodes.Call, dm); il.Emit(OpCodes.Ret); il.MarkLabel(done); il.Emit(OpCodes.Ldc_I4, 7); il.Emit(OpCodes.Ret); return dm.Invoke(null, new object[] { 100000 }); });
        Case("emit.typebuilder.getmethod", () => run(tb => { tb.DefineDefaultConstructor(MethodAttributes.Public); var m = tb.DefineMethod("A", MethodAttributes.Public, typeof(void), Type.EmptyTypes); m.GetILGenerator().Emit(OpCodes.Ret); }, t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).ToArray()));
        Case("emit.assembly.getname", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Nm") { Version = new Version(1, 2, 3, 4) }, AssemblyBuilderAccess.Run); return new object[] { ab.GetName().ToString(), ab.FullName, ab.GetName().Version, ab.IsDynamic, ab.CodeBase == null }; });
        Case("emit.assembly.location", () => { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Nm2"), AssemblyBuilderAccess.Run); try { return ab.Location; } catch (Exception e) { return e.GetType().Name; } });
        Case("emit.runandsave", () => { var dir = Path.Combine(Path.GetTempPath(), "emit" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Sv"), AssemblyBuilderAccess.RunAndSave, dir); var mb = ab.DefineDynamicModule("Sv", "Sv.dll"); var tb = mb.DefineType("S.T", TypeAttributes.Public); var m = tb.DefineMethod("K", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldc_I4, 321); il.Emit(OpCodes.Ret); tb.CreateType(); ab.Save("Sv.dll"); var asm = Assembly.LoadFrom(Path.Combine(dir, "Sv.dll")); return new object[] { File.Exists(Path.Combine(dir, "Sv.dll")), asm.GetType("S.T").GetMethod("K").Invoke(null, null), asm.GetName().Name, asm.ImageRuntimeVersion }; } finally { try { Directory.Delete(dir, true); } catch (Exception) { } } });
        Case("emit.save.exe", () => { var dir = Path.Combine(Path.GetTempPath(), "emit" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { var ab = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Ex"), AssemblyBuilderAccess.Save, dir); var mb = ab.DefineDynamicModule("Ex", "Ex.exe"); var tb = mb.DefineType("Prog", TypeAttributes.Public); var m = tb.DefineMethod("Main", MethodAttributes.Public | MethodAttributes.Static, typeof(void), Type.EmptyTypes); var il = m.GetILGenerator(); il.Emit(OpCodes.Ldstr, "hello from saved"); il.Emit(OpCodes.Call, typeof(Console).GetMethod("WriteLine", new[] { typeof(string) })); il.Emit(OpCodes.Ret); tb.CreateType(); ab.SetEntryPoint(m); ab.Save("Ex.exe"); var b = File.ReadAllBytes(Path.Combine(dir, "Ex.exe")); return new object[] { b.Length > 1000, b[0], b[1], BitConverter.ToUInt16(b, BitConverter.ToInt32(b, 0x3c) + 4) }; } finally { try { Directory.Delete(dir, true); } catch (Exception) { } } });
        Case("emit.methodbody", () => { var m = typeof(Pt).GetMethod("Sm"); var b = m.GetMethodBody(); return new object[] { b.GetILAsByteArray().Length, b.MaxStackSize, b.LocalVariables.Count, b.InitLocals }; });
        Case("emit.methodbody.ilbytes", () => BitConverter.ToString(typeof(Pt).GetMethod("Sm").GetMethodBody().GetILAsByteArray()));
        Case("emit.resolve.token", () => { var m = typeof(Pt).GetMethod("Sm"); return new object[] { m.MetadataToken != 0, typeof(Pt).Module.ResolveMethod(m.MetadataToken).Name, typeof(Pt).Module.ResolveType(typeof(Pt).MetadataToken).FullName }; });
        Case("emit.delegate.invoke", () => { var m = typeof(Pt).GetMethod("Sm"); var d = (Func<int, int>)Delegate.CreateDelegate(typeof(Func<int, int>), m); return new object[] { d(1), d.Method.Name, d.Target == null, d.GetInvocationList().Length }; });
        Case("emit.delegate.closed.null", () => { var m = typeof(Pt).GetMethod("Hello"); var d = (Func<string, int, string>)Delegate.CreateDelegate(typeof(Func<string, int, string>), new Pt(), m); return d("a", 1); });
        Case("emit.delegate.open.instance", () => { var m = typeof(Pt).GetMethod("Hello"); var d = (Func<Pt, string, int, string>)Delegate.CreateDelegate(typeof(Func<Pt, string, int, string>), m); return d(new Pt(), "q", 3); });
        Case("emit.delegate.bad.sig", () => Delegate.CreateDelegate(typeof(Func<string, int>), typeof(Pt).GetMethod("Sm")).ToString());
        Case("emit.delegate.covariance", () => { Func<string> f = () => "s"; Func<object> o = (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), f.Target, f.Method); return o(); });
        Case("emit.activator", () => new object[] { Activator.CreateInstance(typeof(Pt)), Activator.CreateInstance(typeof(List<int>), 5), Activator.CreateInstance("mscorlib", "System.Text.StringBuilder").Unwrap().GetType().Name });
        Case("emit.activator.private", () => Activator.CreateInstance(typeof(Priv), true));
        Case("emit.activator.private.fail", () => Activator.CreateInstance(typeof(Priv)));
        Case("emit.fieldinfo.setvalue.readonly", () => { var o = new RO(); typeof(RO).GetField("v").SetValue(o, 9); return o.v; });
        Case("emit.fieldinfo.setvalue.const", () => typeof(RO).GetField("C").GetValue(null));
        Case("emit.methodinfo.invoke.exc", () => typeof(P).GetMethod("Thrower", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null));
        Case("emit.methodinfo.invoke.exc.inner", () => { try { typeof(P).GetMethod("Thrower", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null); return "none"; } catch (TargetInvocationException e) { return e.InnerException.Message + "|" + e.Message; } });
        Case("emit.methodinfo.invoke.argcount", () => typeof(Pt).GetMethod("Sm").Invoke(null, new object[0]));
        Case("emit.methodinfo.invoke.argtype", () => typeof(Pt).GetMethod("Sm").Invoke(null, new object[] { "s" }));
        Case("emit.methodinfo.invoke.nullthis", () => typeof(Pt).GetMethod("Hello").Invoke(null, new object[] { "a", 1 }));
        Case("emit.methodinfo.invoke.byref", () => { var a = new object[] { 1 }; typeof(P).GetMethod("Inc", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, a); return a[0]; });
        Case("emit.methodinfo.invoke.optional", () => typeof(Pt).GetMethod("Hello").Invoke(new Pt(), new object[] { "a", Type.Missing }));
        Case("emit.methodinfo.invoke.binder.convert", () => typeof(Pt).GetMethod("Sm").Invoke(null, BindingFlags.Default, Type.DefaultBinder, new object[] { (short)5 }, null));
        Case("emit.getmethod.ambiguous", () => typeof(P).GetMethod("Ovl", BindingFlags.NonPublic | BindingFlags.Static));
        Case("emit.getmethod.byargs", () => typeof(P).GetMethod("Ovl", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int) }, null).ReturnType.Name);
        Case("emit.type.gettype", () => new object[] { Type.GetType("System.Collections.Generic.List`1[[System.Int32, mscorlib]]"), Type.GetType("System.Int32&"), Type.GetType("System.Int32[,]"), Type.GetType("Nope", false), Type.GetType("system.string", false, true) });
        Case("emit.type.gettype.throw", () => Type.GetType("Nope", true));
        Case("emit.type.makegeneric.bad", () => typeof(List<>).MakeGenericType(typeof(int), typeof(int)));
        Case("emit.type.makegeneric.constraint", () => typeof(CC<>).MakeGenericType(typeof(string)));
        Case("emit.type.names", () => new object[] { typeof(Dictionary<string, List<int>>).ToString(), typeof(Dictionary<string, List<int>>).FullName.Length, typeof(int[][]).Name, typeof(P.Inner).FullName, typeof(P.Inner).Name, typeof(Nullable<int>).Name, typeof(int?).FullName.Substring(0, 24), typeof(Action<>).Name, typeof(void).FullName, typeof(Pt).MakeByRefType().Name, typeof(Pt).MakePointerType().Name, typeof(P).GetNestedTypes(BindingFlags.NonPublic).Length > 0 });
        Case("emit.type.interfaces.map", () => { var m = typeof(List<int>).GetInterfaceMap(typeof(IList)); return m.TargetMethods.Length + ":" + m.TargetMethods[0].Name; });
        Case("emit.type.isassignable", () => new object[] { typeof(IList).IsAssignableFrom(typeof(List<int>)), typeof(object).IsAssignableFrom(typeof(int)), typeof(IEnumerable<object>).IsAssignableFrom(typeof(List<string>)), typeof(int?).IsAssignableFrom(typeof(int)), typeof(long).IsAssignableFrom(typeof(int)) });
        Case("emit.attrs.inherit", () => typeof(Der).GetCustomAttributes(typeof(AttrA), true).Length + ":" + typeof(Der).GetCustomAttributes(typeof(AttrA), false).Length + ":" + typeof(Der).GetMethod("M").GetCustomAttributes(typeof(AttrA), true).Length);
        Case("emit.attrs.data", () => CustomAttributeData.GetCustomAttributes(typeof(Der)).Select(a => a.ToString()).ToArray());
        Case("emit.attrs.multiple", () => typeof(Der).GetCustomAttributes(typeof(AttrM), false).Length);
        Case("emit.members.order", () => typeof(Ord).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).ToArray());
        Case("emit.members.order.fields", () => typeof(Ord).GetFields().Select(m => m.Name).ToArray());
        Case("emit.members.order.methods", () => typeof(Ord).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).ToArray());
        Case("emit.members.hidebysig", () => typeof(Der2).GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.Name == "M").Count());
        Case("emit.property.indexer", () => typeof(Pt).GetProperty("Item").GetIndexParameters().Length + ":" + typeof(Pt).GetDefaultMembers()[0].Name);
        Case("emit.event.info", () => { var e = typeof(Pt).GetEvent("Ev"); return new object[] { e.Name, e.EventHandlerType, e.GetAddMethod().Name, e.GetRaiseMethod() == null, e.IsMulticast }; });
        Case("emit.params.info", () => typeof(Pt).GetMethod("Hello").GetParameters().Select(p => p.Name + ":" + p.ParameterType.Name + ":" + p.IsOptional + ":" + p.DefaultValue + ":" + p.HasDefaultValue + ":" + p.Position).ToArray());
        Case("emit.method.attrs", () => new object[] { typeof(Pt).GetMethod("Sm").Attributes, typeof(Pt).GetMethod("ToString").Attributes, typeof(Pt).GetConstructor(Type.EmptyTypes).Attributes, typeof(Pt).GetProperty("Y").GetGetMethod().Attributes, typeof(Pt).GetMethod("Sm").MethodImplementationFlags, typeof(Pt).GetMethod("Sm").CallingConvention });
        Case("emit.method.generic.info", () => { var m = typeof(Enumerable).GetMethods().First(x => x.Name == "Select"); return new object[] { m.IsGenericMethodDefinition, m.GetGenericArguments().Length, m.ToString(), m.ReturnType.ToString() }; });
        Case("emit.method.generic.constraints", () => typeof(CC<>).GetGenericArguments()[0].GetGenericParameterConstraints().Select(x => x.Name).ToArray());
        Case("emit.method.getbasedefinition", () => typeof(Der).GetMethod("M").GetBaseDefinition().DeclaringType.Name);
        Case("emit.method.handle", () => { var m = typeof(Pt).GetMethod("Sm"); var h = m.MethodHandle; return MethodBase.GetMethodFromHandle(h).Name; });
        Case("emit.module.info", () => new object[] { typeof(P).Module.Name, typeof(P).Module.ScopeName, typeof(P).Module.FullyQualifiedName.Length > 0, typeof(int).Module.Name, typeof(P).Module.Assembly == typeof(P).Assembly, typeof(P).Module.MDStreamVersion > 0 });
    }
    static string TypeDescriptorNames(object o) { return string.Join(",", System.ComponentModel.TypeDescriptor.GetProperties(o).Cast<System.ComponentModel.PropertyDescriptor>().Select(p => p.Name).ToArray()); }
    public class Priv { Priv() { } } public class RO { public readonly int v = 1; public const int C = 3; }
    static void Thrower() { throw new InvalidOperationException("inner msg"); }
    static void Inc(ref int x) { x++; }
    static int Ovl(int x) { return 1; } static long Ovl(long x) { return 2; } static string Ovl(string x) { return "s"; }
    public class Inner { }
    public class CC<T> where T : IFormattable { }
    [AttributeUsage(AttributeTargets.All, Inherited = true)] public class AttrA : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class AttrM : Attribute { public int V; public AttrM(int v) { V = v; } }
    [AttrA, AttrM(1), AttrM(2)] public class Bse { [AttrA] public virtual void M() { } }
    public class Der : Bse { public override void M() { } }
    public class Ord { public int Z; public string A; public void Y() { } public void B() { } public int P2 { get; set; } public int P1 { get; set; } public Ord() { } public event EventHandler E1; }
    public class Der1 { public void M() { } } public class Der2 : Der1 { public void M(int x) { } public new void M() { } }
    static void CodeDomCases() {
        Func<string, string, object> comp = (src, opts) => {
            var cp = new CSharpCodeProvider();
            var pm = new CompilerParameters { GenerateInMemory = true, CompilerOptions = opts };
            pm.ReferencedAssemblies.Add("System.dll"); pm.ReferencedAssemblies.Add("System.Core.dll");
            var r = cp.CompileAssemblyFromSource(pm, src);
            if (r.Errors.HasErrors) return "ERRORS " + r.Errors.Count + ": " + string.Join(";", r.Errors.Cast<CompilerError>().Select(e => e.ErrorNumber + "@" + e.Line + ":" + e.Column).ToArray());
            var t = r.CompiledAssembly.GetType("G.K");
            return t.GetMethod("M").Invoke(null, null);
        };
        Case("codedom.simple", () => comp("namespace G { public class K { public static int M() { return 6 * 7; } } }", ""));
        Case("codedom.linq", () => comp("using System.Linq; namespace G { public class K { public static int M() { return new[] {1,2,3}.Select(x => x * x).Sum(); } } }", ""));
        Case("codedom.csharp5", () => comp("using System.Threading.Tasks; namespace G { public class K { public static string M() { return Run().Result; } static async Task<string> Run() { await Task.Delay(1); return \"async\"; } } }", ""));
        Case("codedom.csharp6", () => comp("namespace G { public class K { public static string M() { var s = \"x\"; return $\"{s}y\"; } } }", ""));
        Case("codedom.csharp7", () => comp("namespace G { public class K { public static string M() { var (a, b) = (1, 2); return (a + b).ToString(); } } }", ""));
        Case("codedom.error", () => comp("namespace G { public class K { public static int M() { return \"s\"; } } }", ""));
        Case("codedom.error.syntax", () => comp("namespace G { public class K { public static int M() { return 1 } } }", ""));
        Case("codedom.warning.count", () => { var cp = new CSharpCodeProvider(); var r = cp.CompileAssemblyFromSource(new CompilerParameters { GenerateInMemory = true }, "namespace G { public class K { public static int M() { int unused = 1; return 1; } } }"); return new object[] { r.Errors.HasErrors, r.Errors.HasWarnings, r.Errors.Count, r.NativeCompilerReturnValue }; });
        Case("codedom.unsafe", () => comp("namespace G { public class K { public static unsafe int M() { int x = 5; int* p = &x; return *p; } } }", "/unsafe"));
        Case("codedom.optimize", () => comp("namespace G { public class K { public static int M() { return 1; } } }", "/optimize+ /debug-"));
        Case("codedom.define", () => comp("namespace G { public class K { public static string M() { #if FOO\n return \"foo\";\n #else\n return \"nofoo\";\n #endif\n } } }", "/define:FOO"));
        Case("codedom.generated.info", () => { var cp = new CSharpCodeProvider(); var r = cp.CompileAssemblyFromSource(new CompilerParameters { GenerateInMemory = true }, "namespace G { public class K { } public class L { } }"); var a = r.CompiledAssembly; return new object[] { a.GetTypes().Length, a.GetName().Name.Length > 0, a.IsDynamic, a.Location.Length == 0 || File.Exists(a.Location), a.GetReferencedAssemblies().Select(x => x.Name).OrderBy(x => x).ToArray() }; });
        Case("codedom.tofile", () => { var dir = Path.Combine(Path.GetTempPath(), "cd" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { var cp = new CSharpCodeProvider(); var pm = new CompilerParameters { GenerateExecutable = true, OutputAssembly = Path.Combine(dir, "o.exe"), TempFiles = new TempFileCollection(dir, false) }; var r = cp.CompileAssemblyFromSource(pm, "class Q { static int Main() { System.Console.WriteLine(\"ran\"); return 3; } }"); return new object[] { r.Errors.HasErrors, File.Exists(pm.OutputAssembly), r.PathToAssembly == pm.OutputAssembly }; } finally { try { Directory.Delete(dir, true); } catch (Exception) { } } });
        Case("codedom.language", () => { var cp = new CSharpCodeProvider(); return new object[] { cp.FileExtension, CodeDomProvider.GetLanguageFromExtension(".cs"), CodeDomProvider.IsDefinedExtension(".vb"), CodeDomProvider.IsDefinedLanguage("c#") }; });
        Case("codedom.generate.source", () => { var u = new System.CodeDom.CodeCompileUnit(); var ns = new System.CodeDom.CodeNamespace("N"); var t = new System.CodeDom.CodeTypeDeclaration("C"); t.Members.Add(new System.CodeDom.CodeMemberField(typeof(int), "f")); var m = new System.CodeDom.CodeMemberMethod { Name = "Go", Attributes = System.CodeDom.MemberAttributes.Public }; m.Statements.Add(new System.CodeDom.CodeMethodReturnStatement()); t.Members.Add(m); ns.Types.Add(t); u.Namespaces.Add(ns); var sw = new StringWriter(); new CSharpCodeProvider().GenerateCodeFromCompileUnit(u, sw, new CodeGeneratorOptions { BracingStyle = "C" }); return sw.ToString().Split('\n').Where(l => !l.TrimStart().StartsWith("//")).Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToArray(); });
        Case("codedom.generate.expr", () => { var sw = new StringWriter(); new CSharpCodeProvider().GenerateCodeFromExpression(new System.CodeDom.CodeBinaryOperatorExpression(new System.CodeDom.CodePrimitiveExpression(1), System.CodeDom.CodeBinaryOperatorType.Add, new System.CodeDom.CodePrimitiveExpression("a\"b")), sw, null); return sw.ToString(); });
        Case("codedom.identifiers", () => { var cp = new CSharpCodeProvider(); return new object[] { cp.IsValidIdentifier("class"), cp.IsValidIdentifier("a1"), cp.CreateValidIdentifier("class"), cp.CreateEscapedIdentifier("int"), cp.GetTypeOutput(new System.CodeDom.CodeTypeReference(typeof(List<int>))), cp.GetTypeOutput(new System.CodeDom.CodeTypeReference(typeof(int[,]))) }; });
        Case("codedom.compile.csc.version", () => { var cp = new CSharpCodeProvider(new Dictionary<string, string> { { "CompilerVersion", "v3.5" } }); var r = cp.CompileAssemblyFromSource(new CompilerParameters { GenerateInMemory = true }, "namespace G { public class K { public static int M() { var x = 1; return x; } } }"); return r.Errors.HasErrors; });
    }
    static void Misc() {
        Case("abort.basic", () => { var ev = new ManualResetEvent(false); string r = "?"; var t = new Thread(() => { try { ev.Set(); Thread.Sleep(5000); r = "slept"; } catch (ThreadAbortException e) { r = "aborted:" + (e.ExceptionState); } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort("state"); t.Join(); return new object[] { r, t.ThreadState }; });
        Case("abort.resetabort", () => { var ev = new ManualResetEvent(false); string r = ""; var t = new Thread(() => { try { ev.Set(); Thread.Sleep(5000); } catch (ThreadAbortException) { Thread.ResetAbort(); r += "reset;"; } r += "after;"; }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); t.Join(); return new object[] { r, t.ThreadState }; });
        Case("abort.finally", () => { var ev = new ManualResetEvent(false); string r = ""; var t = new Thread(() => { try { try { ev.Set(); Thread.Sleep(5000); } finally { r += "fin;"; } } catch (ThreadAbortException) { r += "catch;"; } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); t.Join(); return r; });
        Case("abort.rethrown", () => { var ev = new ManualResetEvent(false); string r = ""; var t = new Thread(() => { try { try { ev.Set(); Thread.Sleep(5000); } catch (ThreadAbortException) { r += "inner;"; } r += "unreachable;"; } catch (ThreadAbortException) { r += "outer;"; } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); t.Join(); return r; });
        Case("abort.state.before", () => { var t = new Thread(() => Thread.Sleep(100)); try { t.Abort(); return t.ThreadState.ToString(); } catch (Exception e) { return e.GetType().Name; } });
        Case("abort.loop", () => { var ev = new ManualResetEvent(false); long n = 0; var t = new Thread(() => { try { ev.Set(); while (true) n++; } catch (ThreadAbortException) { } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); bool j = t.Join(5000); return new object[] { j, n > 0 }; });
        Case("abort.waitone", () => { var ev = new ManualResetEvent(false); var never = new ManualResetEvent(false); string r = ""; var t = new Thread(() => { try { ev.Set(); never.WaitOne(); } catch (ThreadAbortException) { r = "abort-in-wait"; } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); t.Join(); return r; });
        Case("abort.lock", () => { var ev = new ManualResetEvent(false); var o = new object(); string r = ""; var t = new Thread(() => { try { lock (o) { ev.Set(); Thread.Sleep(5000); } } catch (ThreadAbortException) { r = "lock-released:" + Monitor.IsEntered(o); } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Abort(); t.Join(); return r + ":" + Monitor.TryEnter(o); });
        Case("abort.current", () => { try { Thread.CurrentThread.Abort(); return "no"; } catch (ThreadAbortException e) { Thread.ResetAbort(); return "self-abort:" + (e.ExceptionState == null); } });
        Case("interrupt.sleep", () => { var ev = new ManualResetEvent(false); string r = ""; var t = new Thread(() => { try { ev.Set(); Thread.Sleep(5000); } catch (ThreadInterruptedException) { r = "interrupted"; } }); t.Start(); ev.WaitOne(); Thread.Sleep(50); t.Interrupt(); t.Join(); return r; });
        Case("interrupt.pending", () => { var t = Thread.CurrentThread; t.Interrupt(); try { Thread.Sleep(10); return "no"; } catch (ThreadInterruptedException) { return "pending-delivered"; } });
        Case("fin.order", () => { Fin.Log.Clear(); Action a = () => { new Fin { N = "a" }; new Fin { N = "b" }; }; a(); GC.Collect(); GC.WaitForPendingFinalizers(); lock (Fin.Log) return Fin.Log.OrderBy(x => x).ToList(); });
        Case("fin.suppress", () => { Fin.Log.Clear(); Action a = () => { var f = new Fin { N = "s" }; GC.SuppressFinalize(f); }; a(); GC.Collect(); GC.WaitForPendingFinalizers(); lock (Fin.Log) return Fin.Log.Count; });
        Case("fin.resurrect", () => { Fin.Log.Clear(); Action a = () => { new Fin { N = "r" }; }; a(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); GC.WaitForPendingFinalizers(); lock (Fin.Log) return Fin.Log.Count; });
        Case("weakref", () => { WeakReference w = null; Action a = () => { w = new WeakReference(new object()); }; a(); GC.Collect(); GC.WaitForPendingFinalizers(); return w.IsAlive; });
        Case("weakref.track", () => { WeakReference w = null; Action a = () => { w = new WeakReference(new Fin { N = "t" }, true); }; a(); GC.Collect(); GC.WaitForPendingFinalizers(); return w.IsAlive; });
        Case("gc.info", () => new object[] { GC.MaxGeneration, GC.GetGeneration(new object()), GC.GetTotalMemory(false) > 0, GC.CollectionCount(0) >= 0 });
        Case("gc.generation.promote", () => { var o = new object(); int g0 = GC.GetGeneration(o); GC.Collect(); int g1 = GC.GetGeneration(o); return g0 + ">" + g1 + ">" + GC.GetGeneration(o); });
        Case("gchandle", () => { var o = new object(); var h = GCHandle_(o); return h; });
        Case("appdomain.unhandled", () => { var ad = AppDomain.CreateDomain("u"); try { return ad.FriendlyName + ":" + ad.IsDefaultAppDomain() + ":" + AppDomain.CurrentDomain.IsDefaultAppDomain() + ":" + (ad.BaseDirectory == AppDomain.CurrentDomain.BaseDirectory); } finally { AppDomain.Unload(ad); } });
        Case("appdomain.firstchance", () => { var l = new List<string>(); EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> h = (s, e) => l.Add(e.Exception.GetType().Name + ":" + e.Exception.Message); AppDomain.CurrentDomain.FirstChanceException += h; try { try { throw new InvalidOperationException("fc"); } catch (Exception) { } try { int.Parse("x"); } catch (Exception) { } } finally { AppDomain.CurrentDomain.FirstChanceException -= h; } return l; });
        Case("appdomain.assemblyresolve", () => { var l = new List<string>(); ResolveEventHandler h = (s, e) => { l.Add(e.Name); return null; }; AppDomain.CurrentDomain.AssemblyResolve += h; try { try { Assembly.Load("Does.Not.Exist, Version=1.0.0.0"); } catch (Exception e) { l.Add(e.GetType().Name); } } finally { AppDomain.CurrentDomain.AssemblyResolve -= h; } return l; });
        Case("appdomain.typeresolve", () => { var l = new List<string>(); ResolveEventHandler h = (s, e) => { l.Add(e.Name); return null; }; AppDomain.CurrentDomain.TypeResolve += h; try { try { Type.GetType("No.Such.Type", true); } catch (Exception e) { l.Add(e.GetType().Name); } } finally { AppDomain.CurrentDomain.TypeResolve -= h; } return l; });
        Case("appdomain.assemblyload", () => { var l = new List<string>(); AssemblyLoadEventHandler h = (s, e) => l.Add(e.LoadedAssembly.GetName().Name); AppDomain.CurrentDomain.AssemblyLoad += h; try { var a = Assembly.Load("System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"); } finally { AppDomain.CurrentDomain.AssemblyLoad -= h; } return l.Count >= 0; });
        Case("appdomain.data", () => { AppDomain.CurrentDomain.SetData("k", 5); return new object[] { AppDomain.CurrentDomain.GetData("k"), AppDomain.CurrentDomain.GetData("APP_CONTEXT_BASE_DIRECTORY") != null, AppDomain.CurrentDomain.GetData("nope") == null }; });
        Case("appdomain.setup", () => { var ad = AppDomain.CreateDomain("s", null, new AppDomainSetup { ApplicationName = "nm", ConfigurationFile = "x.config" }); try { return new object[] { ad.SetupInformation.ApplicationName, Path.GetFileName(ad.SetupInformation.ConfigurationFile) }; } finally { AppDomain.Unload(ad); } });
        Case("appdomain.exec", () => { var ad = AppDomain.CreateDomain("e"); try { ad.SetData("v", 11); ad.DoCallBack(new CrossAppDomainDelegate(Cb)); return ad.GetData("r"); } finally { AppDomain.Unload(ad); } });
        Case("appdomain.createinstance", () => { var ad = AppDomain.CreateDomain("ci"); try { var o = (Mbr)ad.CreateInstanceAndUnwrap(typeof(Mbr).Assembly.FullName, typeof(Mbr).FullName); return new object[] { o.Name(), o.Echo("x"), System.Runtime.Remoting.RemotingServices.IsTransparentProxy(o) }; } finally { AppDomain.Unload(ad); } });
        Case("appdomain.unload.threadabort", () => { var ad = AppDomain.CreateDomain("ua"); var o = (Mbr)ad.CreateInstanceAndUnwrap(typeof(Mbr).Assembly.FullName, typeof(Mbr).FullName); string r = "?"; var t = new Thread(() => { try { o.Spin(); } catch (Exception e) { r = e.GetType().Name; } }); t.Start(); Thread.Sleep(200); AppDomain.Unload(ad); t.Join(); return r; });
        Case("appdomain.unloaded.access", () => { var ad = AppDomain.CreateDomain("ub"); var o = (Mbr)ad.CreateInstanceAndUnwrap(typeof(Mbr).Assembly.FullName, typeof(Mbr).FullName); AppDomain.Unload(ad); return o.Name(); });
        Case("appdomain.serialize.exc", () => { var ad = AppDomain.CreateDomain("se"); try { var o = (Mbr)ad.CreateInstanceAndUnwrap(typeof(Mbr).Assembly.FullName, typeof(Mbr).FullName); o.Throw(); return "no"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } finally { AppDomain.Unload(ad); } });
        Case("context.callcontext", () => { System.Runtime.Remoting.Messaging.CallContext.LogicalSetData("k", "v"); string r = null; var t = new Thread(() => r = (string)System.Runtime.Remoting.Messaging.CallContext.LogicalGetData("k")); t.Start(); t.Join(); return r; });
        Case("context.executioncontext.suppress", () => { System.Runtime.Remoting.Messaging.CallContext.LogicalSetData("k2", "v"); string r = "?"; using (ExecutionContext.SuppressFlow()) { var t = new Thread(() => r = (string)System.Runtime.Remoting.Messaging.CallContext.LogicalGetData("k2")); t.Start(); t.Join(); } return r ?? "null"; });
        Case("context.threadstatic", () => { TS.V = 5; int o = -1; var t = new Thread(() => o = TS.V); t.Start(); t.Join(); return TS.V + ":" + o; });
        Case("context.localdatastoreslot", () => { var s = Thread.GetNamedDataSlot("nds"); Thread.SetData(s, 3); return Thread.GetData(s); });
        Case("tasks.exc", () => { var t = System.Threading.Tasks.Task.Run(() => { throw new InvalidOperationException("tx"); }); try { t.Wait(); return "no"; } catch (AggregateException e) { return e.InnerExceptions.Count + ":" + e.InnerException.Message + ":" + e.Message + ":" + t.Status; } });
        Case("tasks.exc.await", () => { var t = System.Threading.Tasks.Task.Run(() => { throw new InvalidOperationException("tx2"); }); try { t.GetAwaiter().GetResult(); return "no"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("tasks.canceled", () => { var cts = new CancellationTokenSource(); cts.Cancel(); var t = System.Threading.Tasks.Task.Run(() => 1, cts.Token); try { t.Wait(); return "no"; } catch (AggregateException e) { return e.InnerException.GetType().Name + ":" + t.Status + ":" + e.Message; } });
        Case("tasks.continue", () => System.Threading.Tasks.Task.Run(() => 2).ContinueWith(x => x.Result * 3).Result);
        Case("tasks.whenall.exc", () => { var a = System.Threading.Tasks.Task.Run(() => { throw new Exception("a"); }); var b = System.Threading.Tasks.Task.Run(() => { throw new Exception("b"); }); try { System.Threading.Tasks.Task.WhenAll(a, b).Wait(); return "no"; } catch (AggregateException e) { return e.InnerExceptions.Count; } });
        Case("tasks.unobserved", () => { int n = 0; EventHandler<System.Threading.Tasks.UnobservedTaskExceptionEventArgs> h = (s, e) => { n++; e.SetObserved(); }; System.Threading.Tasks.TaskScheduler.UnobservedTaskException += h; try { Action a = () => { System.Threading.Tasks.Task.Run(() => { throw new Exception("u"); }); }; a(); Thread.Sleep(100); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); GC.WaitForPendingFinalizers(); } finally { System.Threading.Tasks.TaskScheduler.UnobservedTaskException -= h; } return n; });
        Case("tasks.async.void", () => { var l = new List<string>(); var ev = new ManualResetEvent(false); AsyncV(l, ev); ev.WaitOne(2000); return l; });
        Case("tasks.async.syncctx", () => { var l = new List<string>(); var sc = new CountingCtx(); var ev = new ManualResetEvent(false); var old = SynchronizationContext.Current; SynchronizationContext.SetSynchronizationContext(sc); try { AsyncCtx(l, ev); ev.WaitOne(3000); } finally { SynchronizationContext.SetSynchronizationContext(old); } return new object[] { l, sc.Posts > 0 }; });
        Case("tasks.timer", () => { int n = 0; using (var t = new System.Threading.Timer(_ => Interlocked.Increment(ref n), null, 0, 20)) { Thread.Sleep(250); } return n > 3; });
        Case("tasks.parallel.for", () => { long s = 0; System.Threading.Tasks.Parallel.For(0, 1000, i => Interlocked.Add(ref s, i)); return s; });
        Case("tasks.parallel.exc", () => { try { System.Threading.Tasks.Parallel.For(0, 10, i => { if (i == 5) throw new InvalidOperationException("p"); }); return "no"; } catch (AggregateException e) { return e.InnerExceptions.Count > 0 && e.InnerException is InvalidOperationException; } });
        Case("tasks.plinq", () => Enumerable.Range(0, 100).AsParallel().Select(x => x * 2).OrderBy(x => x).Take(3).ToArray());
        Case("tasks.lazy", () => { int n = 0; var l = new Lazy<int>(() => ++n); return new object[] { l.IsValueCreated, l.Value, l.Value, n }; });
        Case("tasks.lazy.exc", () => { var l = new Lazy<int>(() => { throw new InvalidOperationException("lz"); }); try { var x = l.Value; return "no"; } catch (Exception e) { try { var y = l.Value; } catch (Exception e2) { return e.GetType().Name + ":" + ReferenceEquals(e, e2); } return "second ok"; } });
        Case("tasks.concurrent.dict", () => { var d = new System.Collections.Concurrent.ConcurrentDictionary<int, int>(); System.Threading.Tasks.Parallel.For(0, 1000, i => d.AddOrUpdate(i % 10, 1, (k, v) => v + 1)); return d.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToArray(); });
        Case("tasks.blockingcollection", () => { var b = new System.Collections.Concurrent.BlockingCollection<int>(); var t = System.Threading.Tasks.Task.Run(() => { for (int i = 0; i < 5; i++) b.Add(i); b.CompleteAdding(); }); var l = new List<int>(); foreach (var x in b.GetConsumingEnumerable()) l.Add(x); return l; });
        Case("tasks.semaphore", () => { var s = new SemaphoreSlim(2); var r = new List<bool> { s.Wait(0), s.Wait(0), s.Wait(0) }; s.Release(); r.Add(s.Wait(0)); return r; });
        Case("tasks.waithandle.all", () => { var a = new ManualResetEvent(true); var b = new ManualResetEvent(false); return new object[] { WaitHandle.WaitAll(new WaitHandle[] { a, b }, 10), WaitHandle.WaitAny(new WaitHandle[] { b, a }, 10), WaitHandle.WaitAny(new WaitHandle[] { b }, 10) }; });
        Case("tasks.mutex.abandoned", () => { var m = new Mutex(); var t = new Thread(() => m.WaitOne()); t.Start(); t.Join(); try { m.WaitOne(); return "acquired"; } catch (AbandonedMutexException e) { return "abandoned:" + e.MutexIndex; } });
        Case("tasks.monitor.exit.notowner", () => { try { Monitor.Exit(new object()); return "no"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("tasks.thread.props", () => { var t = new Thread(() => { }); return new object[] { t.IsBackground, t.IsAlive, t.ThreadState, t.Priority, t.Name == null, t.IsThreadPoolThread, t.CurrentCulture.Name == CultureInfo.CurrentCulture.Name, t.ManagedThreadId > 0 }; });
        Case("tasks.threadpool.limits", () => { int w, c; ThreadPool.GetMinThreads(out w, out c); return w > 0 && c > 0; });
    }
    static object GCHandle_(object o) { var h = System.Runtime.InteropServices.GCHandle.Alloc(o, System.Runtime.InteropServices.GCHandleType.Weak); var a = h.IsAllocated; var t = h.Target == o; h.Free(); return a + ":" + t + ":" + h.IsAllocated; }
    static async void AsyncV(List<string> l, ManualResetEvent ev) { l.Add("a"); await System.Threading.Tasks.Task.Delay(20); l.Add("b"); ev.Set(); }
    static async void AsyncCtx(List<string> l, ManualResetEvent ev) { l.Add("1:" + (SynchronizationContext.Current is CountingCtx)); await System.Threading.Tasks.Task.Delay(20); l.Add("2:" + (SynchronizationContext.Current is CountingCtx)); await System.Threading.Tasks.Task.Yield(); l.Add("3"); ev.Set(); }
    class CountingCtx : SynchronizationContext { public int Posts; public override void Post(SendOrPostCallback d, object s) { Interlocked.Increment(ref Posts); base.Post(d, s); } }
    static void Cb() { AppDomain.CurrentDomain.SetData("r", "domain:" + AppDomain.CurrentDomain.FriendlyName + ":" + AppDomain.CurrentDomain.GetData("v")); }
    static class TS { [ThreadStatic] public static int V; }
}
public class Mbr : MarshalByRefObject { public string Name() { return AppDomain.CurrentDomain.FriendlyName; } public string Echo(string s) { return s + "!"; } public void Spin() { while (true) Thread.Sleep(10); } public void Throw() { throw new InvalidOperationException("cross"); } }
