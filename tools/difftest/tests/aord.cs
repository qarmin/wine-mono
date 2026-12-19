using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Security.Cryptography;
// Orderings applications depend on: unstable sorts, hash container enumeration order, seeded Random, reflection member order.
class P {
    static string Hash(string s) { using (var m = MD5.Create()) return BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").Substring(0, 12); }
    static void T(string id, Func<object> f) {
        string s;
        try { var o = f(); s = o is IEnumerable && !(o is string) ? string.Join(",", ((IEnumerable)o).Cast<object>()) : Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture); } catch (Exception e) { s = "EXC " + e.GetType().Name; }
        Console.WriteLine(id + "\t" + s);
    }
    class Item { public int K; public int Id; public override string ToString() { return K + ":" + Id; } }
    class Cmp : IComparer<Item> { public int Compare(Item a, Item b) { return a.K.CompareTo(b.K); } }
    static IEnumerable<Item> Items(int n, int mod, int seed) { var r = new Random(seed); for (int i = 0; i < n; i++) yield return new Item { K = r.Next(mod), Id = i }; }
    static string Members(Type t) {
        var f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var sb = new StringBuilder();
        foreach (var m in t.GetMembers(f)) sb.Append(m.MemberType).Append(' ').Append(m.Name).Append(';');
        return sb.ToString();
    }
    static string MembersAll(Type t) {
        var sb = new StringBuilder();
        foreach (var m in t.GetMethods()) sb.Append(m.DeclaringType.Name).Append('.').Append(m.Name).Append(m.GetParameters().Length).Append(';');
        foreach (var m in t.GetProperties()) sb.Append(m.Name).Append(';');
        foreach (var m in t.GetFields()) sb.Append(m.Name).Append(';');
        foreach (var m in t.GetEvents()) sb.Append(m.Name).Append(';');
        foreach (var m in t.GetConstructors()) sb.Append(".ctor").Append(m.GetParameters().Length).Append(';');
        foreach (var m in t.GetInterfaces()) sb.Append(m.Name).Append(';');
        return sb.ToString();
    }
    static void Main() {
        foreach (int n in new[] { 5, 16, 17, 40, 100, 1000 })
            foreach (int mod in new[] { 2, 5, 1000 }) {
                int nn = n, mm = mod;
                T("sort.array." + n + "." + mod, () => { var a = Items(nn, mm, 1).ToArray(); Array.Sort(a, new Cmp()); return Hash(string.Join(",", a.Select(x => x.ToString()))); });
                T("sort.list." + n + "." + mod, () => { var a = Items(nn, mm, 2).ToList(); a.Sort(new Cmp()); return Hash(string.Join(",", a.Select(x => x.ToString()))); });
                T("sort.comparison." + n + "." + mod, () => { var a = Items(nn, mm, 3).ToList(); a.Sort((x, y) => x.K - y.K); return Hash(string.Join(",", a.Select(x => x.ToString()))); });
                T("sort.keys." + n + "." + mod, () => { var a = Items(nn, mm, 4).ToArray(); var ks = a.Select(x => x.K).ToArray(); Array.Sort(ks, a); return Hash(string.Join(",", a.Select(x => x.ToString()))); });
                T("sort.linq." + n + "." + mod, () => Hash(string.Join(",", Items(nn, mm, 5).OrderBy(x => x.K).Select(x => x.ToString()))));
                T("sort.linq.desc." + n + "." + mod, () => Hash(string.Join(",", Items(nn, mm, 6).OrderByDescending(x => x.K).ThenBy(x => x.Id % 3).Select(x => x.ToString()))));
                T("sort.range." + n + "." + mod, () => { var a = Items(nn, mm, 7).ToArray(); Array.Sort(a, 1, a.Length - 2, new Cmp()); return Hash(string.Join(",", a.Select(x => x.ToString()))); });
                T("sort.sortedlist." + n + "." + mod, () => { var d = new SortedDictionary<int, int>(); foreach (var x in Items(nn, mm, 8)) d[x.K] = x.Id; return Hash(string.Join(",", d)); });
            }
        T("sort.strings.ordinal", () => { var a = Enumerable.Range(0, 200).Select(i => ((i * 7919) % 211).ToString("x") + (i % 3 == 0 ? "A" : "a")).ToArray(); Array.Sort(a, StringComparer.Ordinal); return Hash(string.Join(",", a)); });
        T("sort.arraylist", () => { var a = new ArrayList(Items(60, 4, 9).ToList()); a.Sort(new Comparer2()); return Hash(string.Join(",", a.Cast<object>())); });
        T("sort.comparer.throws", () => { var a = Items(50, 3, 10).ToArray(); try { Array.Sort(a, Comparer<Item>.Create((x, y) => 1)); return "ok " + Hash(string.Join(",", a.Select(x => x.ToString()))); } catch (Exception e) { return e.GetType().Name + " " + e.InnerException?.GetType().Name; } });
        T("sort.reverse", () => { var a = Items(40, 5, 11).ToArray(); Array.Reverse(a); Array.Sort(a, new Cmp()); return Hash(string.Join(",", a.Select(x => x.ToString()))); });

        var r = new Random(123);
        T("rand.next", () => Enumerable.Range(0, 20).Select(i => r.Next()).ToArray());
        T("rand.max", () => Enumerable.Range(0, 20).Select(i => r.Next(1000)).ToArray());
        T("rand.range", () => Enumerable.Range(0, 20).Select(i => r.Next(-50, 50)).ToArray());
        T("rand.double", () => Enumerable.Range(0, 5).Select(i => r.NextDouble().ToString("R")).ToArray());
        T("rand.bytes", () => { var b = new byte[16]; r.NextBytes(b); return BitConverter.ToString(b); });
        T("rand.negseed", () => new Random(-5).Next());
        T("rand.minseed", () => new Random(int.MinValue).Next());
        T("rand.big", () => new Random(7).Next(int.MaxValue - 1, int.MaxValue));
        T("rand.hugerange", () => new Random(7).Next(int.MinValue, int.MaxValue));

        T("dict.order.add", () => { var d = new Dictionary<int, int>(); for (int i = 0; i < 40; i++) d[(i * 7919) % 101] = i; return d.Keys; });
        T("dict.order.remove", () => { var d = new Dictionary<int, int>(); for (int i = 0; i < 40; i++) d[i] = i; for (int i = 0; i < 40; i += 3) d.Remove(i); for (int i = 100; i < 105; i++) d[i] = i; return d.Keys; });
        T("dict.order.string", () => { var d = new Dictionary<string, int>(); foreach (var w in "the quick brown fox jumps over the lazy dog and runs away from zoo".Split(' ')) d[w] = w.Length; return d.Keys; });
        T("dict.order.string.ic", () => { var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (var w in "The Quick brown FOX jumps over the lazy dog".Split(' ')) d[w] = w.Length; return d.Keys; });
        T("dict.order.guid", () => { var d = new Dictionary<Guid, int>(); for (int i = 0; i < 20; i++) d[new Guid(i, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)] = i; return d.Values; });
        T("dict.order.double", () => { var d = new Dictionary<double, int>(); for (int i = 0; i < 20; i++) d[i * 0.37] = i; return d.Values; });
        T("dict.order.long", () => { var d = new Dictionary<long, int>(); for (int i = 0; i < 20; i++) d[i * 4294967311L] = i; return d.Values; });
        T("dict.order.datetime", () => { var d = new Dictionary<DateTime, int>(); for (int i = 0; i < 20; i++) d[new DateTime(2020, 1, 1).AddHours(i * 37)] = i; return d.Values; });
        T("dict.order.tuple", () => { var d = new Dictionary<Tuple<int, string>, int>(); for (int i = 0; i < 20; i++) d[Tuple.Create(i, "x" + i)] = i; return d.Values; });
        T("dict.order.valuetuple", () => { var d = new Dictionary<ValueTuple<int, int>, int>(); for (int i = 0; i < 20; i++) d[(i, i * 3)] = i; return d.Values; });
        T("dict.order.enum", () => { var d = new Dictionary<DayOfWeek, int>(); foreach (DayOfWeek x in new[] { DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Sunday }) d[x] = (int)x; return d.Keys; });
        T("dict.order.char", () => { var d = new Dictionary<char, int>(); foreach (char c in "hello world, this is a test") d[c] = 1; return d.Keys; });
        T("dict.order.bool", () => { var d = new Dictionary<object, int>(); d[true] = 1; d[3] = 2; d["a"] = 3; d[2.5] = 4; d['x'] = 5; return d.Keys; });
        T("hashset.order", () => { var h = new HashSet<int>(); for (int i = 0; i < 40; i++) h.Add((i * 7919) % 101); return h; });
        T("hashset.string", () => new HashSet<string>("alpha beta gamma delta epsilon zeta eta theta iota kappa".Split(' ')));
        T("hashset.ops", () => { var a = new HashSet<int>(Enumerable.Range(0, 30)); a.ExceptWith(Enumerable.Range(5, 10)); a.UnionWith(new[] { 100, 200, 5 }); return a; });
        T("hashtable.order", () => { var h = new Hashtable(); for (int i = 0; i < 30; i++) h[(i * 7919) % 101] = i; return h.Keys; });
        T("hashtable.string", () => { var h = new Hashtable(); foreach (var w in "the quick brown fox jumps over the lazy dog".Split(' ')) h[w] = 1; return h.Keys; });
        T("hashtable.remove", () => { var h = new Hashtable(); for (int i = 0; i < 30; i++) h["k" + i] = i; for (int i = 0; i < 30; i += 4) h.Remove("k" + i); h["new"] = 1; return h.Keys; });
        T("orderedict", () => { var d = new OrderedDictionary(); d["b"] = 1; d["a"] = 2; d.Insert(0, "z", 3); d.RemoveAt(1); return d.Keys; });
        T("namevalue", () => { var n = new NameValueCollection(); n.Add("b", "1"); n.Add("a", "2"); n.Add("b", "3"); return n.AllKeys; });
        T("hybriddict", () => { var h = new HybridDictionary(); for (int i = 0; i < 20; i++) h["k" + i] = i; return h.Keys; });
        T("listdict", () => { var h = new ListDictionary(); for (int i = 0; i < 5; i++) h["k" + i] = i; return h.Keys; });
        T("stringdict", () => { var h = new StringDictionary(); for (int i = 0; i < 12; i++) h["K" + i] = "v"; return h.Keys; });
        T("concurrentdict", () => { var d = new ConcurrentDictionary<int, int>(); for (int i = 0; i < 40; i++) d[(i * 7919) % 101] = i; return d.Keys; });
        T("concurrentdict.string", () => { var d = new ConcurrentDictionary<string, int>(); foreach (var w in "the quick brown fox jumps over the lazy dog".Split(' ')) d[w] = 1; return d.Keys; });
        T("concurrentbag", () => { var b = new ConcurrentBag<int>(); for (int i = 0; i < 10; i++) b.Add(i); return b; });
        T("concurrentqueue", () => { var b = new ConcurrentQueue<int>(); for (int i = 0; i < 5; i++) b.Enqueue(i); return b; });
        T("concurrentstack", () => { var b = new ConcurrentStack<int>(); for (int i = 0; i < 5; i++) b.Push(i); return b; });
        T("linq.distinct", () => "b a c a b d e c".Split(' ').Distinct());
        T("linq.groupby", () => "b a c a b d e c".Split(' ').GroupBy(x => x).Select(g => g.Key + g.Count()));
        T("linq.toset", () => "b a c a b d e c".Split(' ').ToLookup(x => x).Select(g => g.Key));
        T("linq.union", () => new[] { 3, 1, 2 }.Union(new[] { 2, 5, 3, 4 }));
        T("linq.except", () => new[] { 3, 1, 2, 3 }.Except(new[] { 2 }));
        T("linq.intersect", () => new[] { 3, 1, 2, 3 }.Intersect(new[] { 2, 3, 3 }));
        T("linq.join", () => new[] { 1, 2, 3, 2 }.Join(new[] { 2, 3, 2 }, a => a, b => b, (a, b) => a * 10 + b));
        T("linq.zip", () => new[] { 1, 2, 3 }.Zip(new[] { "a", "b" }, (a, b) => a + b));
        T("linq.tolookup.order", () => { var l = Enumerable.Range(0, 30).ToLookup(i => (i * 7) % 11); return l.Select(g => g.Key + ":" + string.Join("", g)); });
        T("linq.groupby.order", () => Enumerable.Range(0, 30).GroupBy(i => (i * 7).ToString() + "x").Select(g => g.Key));
        T("sortedset", () => new SortedSet<string>("b a c a B A".Split(' ')));
        T("sortedlist.str", () => new SortedList<string, int>(StringComparer.CurrentCulture) { { "b", 1 }, { "A", 2 }, { "a", 3 }, { "B", 4 }, { "_", 5 }, { "1", 6 } }.Keys);
        T("typedescriptor.props", () => TypeDescriptor.GetProperties(typeof(System.Windows.Forms.Button)).Cast<PropertyDescriptor>().Select(p => p.Name).ToArray());
        T("typedescriptor.props.string", () => TypeDescriptor.GetProperties(typeof(string)).Cast<PropertyDescriptor>().Select(p => p.Name));
        T("typedescriptor.events", () => TypeDescriptor.GetEvents(typeof(System.Windows.Forms.Button)).Cast<EventDescriptor>().Select(p => p.Name).Take(200).ToArray());
        foreach (var t in new[] { typeof(Base), typeof(Derived), typeof(Derived2), typeof(IFoo), typeof(IBar), typeof(Gen<int>), typeof(Gen<>), typeof(Outer), typeof(Outer.Inner), typeof(Flags1), typeof(Pt), typeof(Dlg), typeof(Impl), typeof(Impl2) }) {
            var tt = t;
            T("refl.declared." + t.FullName, () => Members(tt));
            T("refl.public." + t.FullName, () => MembersAll(tt));
            T("refl.all." + t.FullName, () => string.Join(";", tt.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy).Select(m => m.DeclaringType.Name + "." + m.Name)));
            T("refl.attrs." + t.FullName, () => string.Join(",", tt.GetCustomAttributes(true).Select(x => x.GetType().Name)));
            T("refl.nested." + t.FullName, () => string.Join(",", tt.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Select(x => x.Name)));
            T("refl.methods.attrs." + t.FullName, () => string.Join(";", tt.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(m => m.Name + ":" + string.Join(",", m.GetCustomAttributes(false).Select(x => x.GetType().Name)))));
        }
        T("refl.fields.sequence", () => string.Join(",", typeof(Pt).GetFields().Select(f => f.Name)));
        T("refl.enum.fields", () => string.Join(",", typeof(Flags1).GetFields().Select(f => f.Name)));
        T("refl.enum.names", () => Enum.GetNames(typeof(Flags1)));
        T("refl.enum.values", () => Enum.GetValues(typeof(Flags1)).Cast<object>());
        T("refl.enum.tostring.neg", () => ((Flags1)(-1)).ToString() + " " + ((Flags1)0).ToString() + " " + ((Flags1)3).ToString() + " " + ((Flags1)64).ToString());
        foreach (bool inh in new[] { false, true }) {
            bool ih = inh; string sfx = inh ? ".inherit" : "";
            T("refl.attrs.method.pseudo" + sfx, () => string.Join(";", typeof(Attrs).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name + ":" + string.Join(",", m.GetCustomAttributes(ih).Select(x => x.GetType().Name)))));
            T("refl.attrs.field.pseudo" + sfx, () => string.Join(";", typeof(Attrs).GetFields().Select(m => m.Name + ":" + string.Join(",", m.GetCustomAttributes(ih).Select(x => x.GetType().Name)))));
            T("refl.attrs.param.pseudo" + sfx, () => string.Join(";", typeof(Attrs).GetMethod("P").GetParameters().Select(m => m.Name + ":" + string.Join(",", m.GetCustomAttributes(ih).Select(x => x.GetType().Name)))));
            T("refl.attrs.type.pseudo" + sfx, () => string.Join(";", new[] { typeof(Attrs.S), typeof(Attrs.C), typeof(Base) }.Select(m => m.Name + ":" + string.Join(",", m.GetCustomAttributes(ih).Select(x => x.GetType().Name)))));
            T("refl.attrs.type.isdefined" + sfx, () => string.Join(";", new[] { typeof(Attrs.S), typeof(Attrs.C), typeof(Base) }.Select(m => m.Name + ":" + m.IsDefined(typeof(SerializableAttribute), ih) + m.IsDefined(typeof(Attribute), ih))));
            T("refl.attrs.type.filtered" + sfx, () => string.Join(";", new[] { typeof(Attrs.S), typeof(Attrs.C), typeof(Base) }.Select(m => m.Name + ":" + m.GetCustomAttributes(typeof(Attribute), ih).Length + "," + m.GetCustomAttributes(typeof(SerializableAttribute), ih).Length)));
        }
        T("refl.attrs.method.data", () => string.Join(";", typeof(Attrs).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name + ":" + string.Join(",", CustomAttributeData.GetCustomAttributes(m).Select(x => x.Constructor.DeclaringType.Name)))));
        T("refl.attrs.type.data", () => string.Join(";", new[] { typeof(Attrs.S), typeof(Attrs.C), typeof(Base) }.Select(m => m.Name + ":" + string.Join(",", CustomAttributeData.GetCustomAttributes(m).Select(x => x.Constructor.DeclaringType.Name)))));
        T("refl.order.userclass", () => Members(typeof(Item)));
        T("refl.order.userenum", () => Members(typeof(Color)));
    }
    class Attrs {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining), Obsolete("x"), Description("d")] public void M1() { }
        [Description("d"), System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] public void M2() { }
        [System.Runtime.InteropServices.DllImport("kernel32.dll"), Description("d")] public static extern int GetTickCount();
        [NonSerialized, Description("d")] public int F1;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.I4), Description("d")] public int F2;
        public void P([System.Runtime.InteropServices.In, Description("d"), System.Runtime.InteropServices.Out] int[] a, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPStr), Description("e")] string s) { }
        [Description("d"), Serializable, System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] public struct S { public int A; }
        [Description("d"), System.Runtime.InteropServices.ComVisible(false), Serializable] public class C { }
    }
    interface IFoo { void A(); int P { get; } event EventHandler E; }
    interface IBar : IFoo { void B(); }
    [Serializable, Description("x"), DefaultValue(3)] class Base : IFoo { public int F1; protected int F2; private int F3; public static int S1; public virtual void A() { } public int P { get { return 1; } } public event EventHandler E; public void Z() { } public void C() { } public void B2() { } [Obsolete] public virtual void V(int x) { } public virtual void V(string x) { } public int this[int i] { get { return 0; } } }
    class Derived : Base, IBar { public int F4; public override void A() { } public new void Z() { } public void B() { } public override void V(int x) { } public void Y() { } public int Q { get; set; } public string R { get; set; } public int P2 { get; set; } private void Hidden() { } }
    class Derived2 : Derived, IComparable, IDisposable { public int CompareTo(object o) { return 0; } public void Dispose() { } public void Y(int a) { } public override string ToString() { return ""; } }
    class Gen<T> { public T F; public T M(T x) { return x; } public void N<U>(U u) { } public class In { } }
    class Outer { public class Inner { public int X; } class Priv { } public enum E1 { A } public struct S1 { } public delegate void D1(); }
    [Flags] enum Flags1 { None = 0, A = 1, B = 2, AB = 3, C = 4, Z = 64, Neg = -128 }
    struct Pt { public int Y; public int X; public int Z; }
    delegate int Dlg(string a, out int b);
    class Impl : IEnumerable<int>, IDisposable, ICloneable, IComparable<Impl> { public IEnumerator<int> GetEnumerator() { yield break; } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); } public void Dispose() { } public object Clone() { return null; } public int CompareTo(Impl o) { return 0; } }
    class Impl2 : Impl, IList<string> { public string this[int i] { get { return null; } set { } } public int Count { get { return 0; } } public bool IsReadOnly { get { return false; } } public void Add(string s) { } public void Clear() { } public bool Contains(string s) { return false; } public void CopyTo(string[] a, int i) { } IEnumerator<string> IEnumerable<string>.GetEnumerator() { yield break; } public int IndexOf(string s) { return 0; } public void Insert(int i, string s) { } public bool Remove(string s) { return false; } public void RemoveAt(int i) { } }
    enum Color { Red = 1, Green = 2, Blue = 4, Alias = 1 }
    class Comparer2 : IComparer { public int Compare(object a, object b) { return ((Item)a).K.CompareTo(((Item)b).K); } }
}
