using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Runtime.Caching;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Transactions;

// System.Transactions, System.Runtime.Caching, System.IO.Packaging, System.Security.Claims: results and exception texts.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }

    class Enl : IEnlistmentNotification {
        public List<string> Log = new List<string>(); public string Vote = "prepared"; public string Name;
        public Enl(string n) { Name = n; }
        public void Prepare(PreparingEnlistment e) { Log.Add(Name + ".prepare"); if (Vote == "prepared") e.Prepared(); else if (Vote == "abort") e.ForceRollback(); else if (Vote == "abortex") e.ForceRollback(new InvalidOperationException("boom")); else e.Done(); }
        public void Commit(Enlistment e) { Log.Add(Name + ".commit"); e.Done(); }
        public void Rollback(Enlistment e) { Log.Add(Name + ".rollback"); e.Done(); }
        public void InDoubt(Enlistment e) { Log.Add(Name + ".indoubt"); e.Done(); }
    }
    class Single : ISinglePhaseNotification {
        public List<string> Log = new List<string>(); public string Mode = "commit";
        public void SinglePhaseCommit(SinglePhaseEnlistment e) { Log.Add("sp"); if (Mode == "commit") e.Committed(); else if (Mode == "abort") e.Aborted(); else if (Mode == "abortex") e.Aborted(new ApplicationException("x")); else e.InDoubt(); }
        public void Prepare(PreparingEnlistment e) { Log.Add("prepare"); e.Prepared(); }
        public void Commit(Enlistment e) { Log.Add("commit"); e.Done(); }
        public void Rollback(Enlistment e) { Log.Add("rollback"); e.Done(); }
        public void InDoubt(Enlistment e) { Log.Add("indoubt"); e.Done(); }
    }
    class StatusEnl : IEnlistmentNotification {
        Transaction t; List<string> l; public StatusEnl(Transaction t, List<string> l) { this.t = t; this.l = l; }
        public void Prepare(PreparingEnlistment e) { l.Add("p:" + t.TransactionInformation.Status); e.Prepared(); }
        public void Commit(Enlistment e) { l.Add("c:" + t.TransactionInformation.Status); e.Done(); }
        public void Rollback(Enlistment e) { l.Add("r:" + t.TransactionInformation.Status); e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }
    class Vol : IEnlistmentNotification {
        public void Prepare(PreparingEnlistment e) { e.Prepared(); }
        public void Commit(Enlistment e) { e.Done(); }
        public void Rollback(Enlistment e) { e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }

    static string J(IEnumerable<string> l) { return string.Join(",", l.ToArray()); }
    static string Hex(byte[] b) { return BitConverter.ToString(b); }

    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });

        Case("tx.current.null", () => Transaction.Current == null);
        Case("tx.scope.basic", () => { using (var s = new TransactionScope()) { var c = Transaction.Current; var r = c.TransactionInformation.Status + "|" + c.IsolationLevel + "|" + c.TransactionInformation.DistributedIdentifier + "|" + (c.TransactionInformation.LocalIdentifier.IndexOf(':') > 0); s.Complete(); return r; } });
        Case("tx.scope.after", () => { using (var s = new TransactionScope()) s.Complete(); return Transaction.Current == null; });
        Case("tx.scope.options.default", () => TransactionManager.DefaultTimeout + "|" + TransactionManager.MaximumTimeout);
        Case("tx.scope.options.iso", () => { using (var s = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable })) { return Transaction.Current.IsolationLevel; } });
        Case("tx.options.default", () => { var o = new TransactionOptions(); return o.IsolationLevel + "|" + o.Timeout; });
        Case("tx.options.equals", () => new TransactionOptions { IsolationLevel = IsolationLevel.Chaos }.Equals(new TransactionOptions { IsolationLevel = IsolationLevel.Chaos }));
        Case("tx.scope.complete.current.get", () => { using (var s = new TransactionScope()) { s.Complete(); var c = Transaction.Current; return c == null; } });
        Case("tx.scope.complete.current.status", () => { using (var s = new TransactionScope()) { var c = Transaction.Current; s.Complete(); return c.TransactionInformation.Status; } });
        Case("tx.scope.complete.current.enlist", () => { using (var s = new TransactionScope()) { var c = Transaction.Current; s.Complete(); c.EnlistVolatile(new Vol(), EnlistmentOptions.None); return "ok"; } });
        Case("tx.scope.complete.current.iso", () => { using (var s = new TransactionScope()) { var c = Transaction.Current; s.Complete(); return c.IsolationLevel; } });
        Case("tx.scope.complete.nested", () => { using (var s = new TransactionScope()) { s.Complete(); using (var s2 = new TransactionScope()) { return "ok"; } } });
        Case("tx.scope.complete.nested.suppress", () => { using (var s = new TransactionScope()) { s.Complete(); using (var s2 = new TransactionScope(TransactionScopeOption.Suppress)) { return Transaction.Current == null; } } });
        Case("tx.scope.complete.set", () => { using (var s = new TransactionScope()) { s.Complete(); Transaction.Current = null; return "ok"; } });
        Case("tx.scope.complete.dispose", () => { var s = new TransactionScope(); s.Complete(); s.Dispose(); s.Complete(); });
        Case("tx.scope.current.type", () => { using (var s = new TransactionScope()) { var r = Transaction.Current.GetType().Name; using (var s2 = new TransactionScope()) r += "|" + Transaction.Current.GetType().Name; using (var s3 = new TransactionScope(TransactionScopeOption.RequiresNew)) r += "|" + Transaction.Current.GetType().Name; return r; } });
        Case("tx.scope.current.sameobject", () => { using (var s = new TransactionScope()) { return ReferenceEquals(Transaction.Current, Transaction.Current); } });
        Case("tx.scope.current.status.during.commit", () => { var t = new CommittableTransaction(); var l = new List<string>(); t.EnlistVolatile(new StatusEnl(t, l), EnlistmentOptions.None); t.Commit(); return J(l); });
        Case("tx.scope.dependent.after.root", () => { Transaction c; using (var s = new TransactionScope()) { c = Transaction.Current; s.Complete(); } return c.TransactionInformation.Status; });
        Case("tx.scope.nested.rollback.inner", () => { using (var s = new TransactionScope()) { using (var s2 = new TransactionScope()) { Transaction.Current.Rollback(); s2.Complete(); } try { s.Complete(); } catch (Exception e) { return e.GetType().Name; } return "ok"; } });
        Case("tx.scope.nested.rollback.complete.status", () => { using (var s = new TransactionScope()) { var c = Transaction.Current; using (var s2 = new TransactionScope()) { } return c.TransactionInformation.Status; } });
        Case("tx.scope.thread.dispose", () => { var s = new TransactionScope(); object r = "none"; var th = new Thread(() => { try { s.Dispose(); } catch (Exception e) { r = e.GetType().Name + "|" + e.Message; } }); th.Start(); th.Join(); Transaction.Current = null; return r; });
        Case("tx.scope.suppress.current", () => { using (var s = new TransactionScope(TransactionScopeOption.Suppress)) { return Transaction.Current == null; } });
        Case("tx.scope.suppress.complete.dispose", () => { using (var s = new TransactionScope(TransactionScopeOption.Suppress)) { s.Complete(); } return "ok"; });
        Case("tx.scope.required.timeout.zero", () => { using (var s = new TransactionScope(TransactionScopeOption.Required, TimeSpan.Zero)) { s.Complete(); return Transaction.Current.TransactionInformation.Status; } });
        Case("tx.scope.hash", () => { var t = new CommittableTransaction(); var c = t.Clone(); return t.GetHashCode() == c.GetHashCode(); });
        Case("tx.scope.hash.diff", () => new CommittableTransaction().GetHashCode() != new CommittableTransaction().GetHashCode());
        Case("tx.scope.ctor.tx.complete", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { s.Complete(); } return t.TransactionInformation.Status; });
        Case("tx.scope.ctor.tx.nocomplete", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { } return t.TransactionInformation.Status; });
        Case("tx.scope.ctor.tx.commit", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { s.Complete(); } t.Commit(); return t.TransactionInformation.Status; });
        Case("tx.scope.ctor.tx.commit.inside", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { s.Complete(); try { t.Commit(); } catch (Exception e) { return e.GetType().Name; } } return "ok"; });
        Case("tx.scope.ctor.tx.aborted", () => { var t = new CommittableTransaction(); t.Rollback(); using (var s = new TransactionScope(t)) { return "ok"; } });
        Case("tx.scope.ctor.tx.committed", () => { var t = new CommittableTransaction(); t.Commit(); using (var s = new TransactionScope(t)) { return "ok"; } });
        Case("tx.scope.nested.aborted", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { t.Rollback(); using (var s2 = new TransactionScope()) { return "ok"; } } });
        Case("tx.scope.enlist.commit.order", () => { var l = new List<string>(); using (var s = new TransactionScope()) { var e = new Enl("e"); e.Log = l; Transaction.Current.EnlistVolatile(e, EnlistmentOptions.None); using (var s2 = new TransactionScope()) { var f = new Enl("f"); f.Log = l; Transaction.Current.EnlistVolatile(f, EnlistmentOptions.None); s2.Complete(); } l.Add("inner.done"); s.Complete(); } return J(l); });
        Case("tx.scope.asyncflow.nested", () => { using (var s = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled)) { var t = System.Threading.Tasks.Task.Run(() => { using (var s2 = new TransactionScope()) { s2.Complete(); return Transaction.Current != null; } }); var r = t.Result; s.Complete(); return r + "|" + (Transaction.Current != null); } });
        Case("tx.scope.asyncflow.suppress", () => { using (var s = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled)) { var t = System.Threading.Tasks.Task.Run(() => { using (var s2 = new TransactionScope(TransactionScopeOption.Suppress)) { return Transaction.Current == null; } }); return t.Result + "|" + (Transaction.Current != null); } });
        Case("tx.scope.asyncflow.dispose.otherthread", () => { var s = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled); s.Complete(); object r = "none"; var th = new Thread(() => { try { s.Dispose(); } catch (Exception e) { r = e.GetType().Name; } }); th.Start(); th.Join(); return r + "|" + (Transaction.Current == null); });
        Case("tx.scope.asyncflow.after", () => { using (var s = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled)) { s.Complete(); } return Transaction.Current == null; });
        Case("tx.scope.suppress", () => { using (var s = new TransactionScope()) using (var s2 = new TransactionScope(TransactionScopeOption.Suppress)) { var r = Transaction.Current == null; s2.Complete(); s.Complete(); return r; } });
        Case("tx.scope.requiresnew", () => { using (var s = new TransactionScope()) { var a = Transaction.Current; using (var s2 = new TransactionScope(TransactionScopeOption.RequiresNew)) { var r = a.Equals(Transaction.Current); s2.Complete(); s.Complete(); return r; } } });
        Case("tx.scope.nested.required", () => { using (var s = new TransactionScope()) { var a = Transaction.Current; using (var s2 = new TransactionScope()) { var r = a.Equals(Transaction.Current); s2.Complete(); s.Complete(); return r; } } });
        Case("tx.scope.nested.noncomplete", () => { using (var s = new TransactionScope()) { using (var s2 = new TransactionScope()) { } s.Complete(); } return "ok"; });
        Case("tx.scope.nested.noncomplete.status", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { using (var s2 = new TransactionScope(s.GetType() == null ? null : t)) { } } return t.TransactionInformation.Status; });
        Case("tx.scope.complete.twice", () => { using (var s = new TransactionScope()) { s.Complete(); s.Complete(); } });
        Case("tx.scope.dispose.twice", () => { var s = new TransactionScope(); s.Complete(); s.Dispose(); s.Dispose(); });
        Case("tx.scope.wrongorder", () => { var s = new TransactionScope(); var s2 = new TransactionScope(TransactionScopeOption.RequiresNew); try { s.Dispose(); } finally { s2.Dispose(); } });
        Case("tx.scope.wrongorder.current", () => { var s = new TransactionScope(); var s2 = new TransactionScope(TransactionScopeOption.RequiresNew); try { s.Dispose(); } catch (Exception e) { var r = e.GetType().Name + "|" + e.Message + "|" + Transaction.Current; Transaction.Current = null; return r; } return "none"; });
        Case("tx.scope.timeout.neg", () => new TransactionScope(TransactionScopeOption.Required, TimeSpan.FromSeconds(-1)));
        Case("tx.scope.option.invalid", () => new TransactionScope((TransactionScopeOption)5));
        Case("tx.scope.async.invalid", () => new TransactionScope(TransactionScopeOption.Required, (TransactionScopeAsyncFlowOption)9));
        Case("tx.scope.iso.invalid", () => new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = (IsolationLevel)99 }));
        Case("tx.scope.iso.mismatch", () => { using (var s = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted })) { using (var s2 = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable })) { } } });
        Case("tx.scope.ctor.tx", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t)) { var r = Transaction.Current.Equals(t); s.Complete(); return r; } });
        Case("tx.scope.ctor.tx.null", () => { using (var s = new TransactionScope((Transaction)null)) return Transaction.Current == null; });
        Case("tx.scope.timeout.tx", () => { var t = new CommittableTransaction(); using (var s = new TransactionScope(t, TimeSpan.FromMilliseconds(100))) { Thread.Sleep(700); return t.TransactionInformation.Status + "|" + Transaction.Current.TransactionInformation.Status; } });
        Case("tx.scope.timeout.complete", () => { try { using (var s = new TransactionScope(TransactionScopeOption.Required, TimeSpan.FromMilliseconds(100))) { Thread.Sleep(700); s.Complete(); } } catch (Exception e) { return e.GetType().Name + "|" + e.Message; } return "none"; });
        Case("tx.scope.timeout.dispose.nocomplete", () => { using (var s = new TransactionScope(TransactionScopeOption.Required, TimeSpan.FromMilliseconds(100))) { Thread.Sleep(500); } return "ok"; });

        Case("tx.commit.basic", () => { var t = new CommittableTransaction(); var e = new Enl("e"); t.EnlistVolatile(e, EnlistmentOptions.None); t.Commit(); return J(e.Log) + "|" + t.TransactionInformation.Status; });
        Case("tx.commit.twice", () => { var t = new CommittableTransaction(); t.Commit(); t.Commit(); });
        Case("tx.rollback.after.commit", () => { var t = new CommittableTransaction(); t.Commit(); t.Rollback(); });
        Case("tx.commit.after.rollback", () => { var t = new CommittableTransaction(); t.Rollback(); t.Commit(); });
        Case("tx.rollback.twice", () => { var t = new CommittableTransaction(); t.Rollback(); t.Rollback(); });
        Case("tx.rollback.enl", () => { var t = new CommittableTransaction(); var e = new Enl("e"); t.EnlistVolatile(e, EnlistmentOptions.None); t.Rollback(); return J(e.Log) + "|" + t.TransactionInformation.Status; });
        Case("tx.rollback.ex", () => { var t = new CommittableTransaction(); var e = new Enl("e"); t.EnlistVolatile(e, EnlistmentOptions.None); t.Rollback(new ApplicationException("why")); return t.TransactionInformation.Status; });
        Case("tx.rollback.ex.commit", () => { var t = new CommittableTransaction(); t.Rollback(new ApplicationException("why")); t.Commit(); });
        Case("tx.vote.abort", () => { var t = new CommittableTransaction(); var e = new Enl("e") { Vote = "abort" }; var e2 = new Enl("f"); t.EnlistVolatile(e, EnlistmentOptions.None); t.EnlistVolatile(e2, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + J(e.Log) + "|" + J(e2.Log) + "|" + t.TransactionInformation.Status; } return "none"; });
        Case("tx.vote.abort.ex", () => { var t = new CommittableTransaction(); var e = new Enl("e") { Vote = "abortex" }; t.EnlistVolatile(e, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + (x.InnerException == null ? "" : x.InnerException.GetType().Name + ":" + x.InnerException.Message); } return "none"; });
        Case("tx.vote.done", () => { var t = new CommittableTransaction(); var e = new Enl("e") { Vote = "done" }; t.EnlistVolatile(e, EnlistmentOptions.None); t.Commit(); return J(e.Log); });
        Case("tx.order", () => { var t = new CommittableTransaction(); var l = new List<string>(); var a = new Enl("a"); var b = new Enl("b"); var c = new Enl("c"); t.EnlistVolatile(a, EnlistmentOptions.None); t.EnlistVolatile(b, EnlistmentOptions.None); t.EnlistVolatile(c, EnlistmentOptions.None); t.Commit(); return J(a.Log) + J(b.Log) + J(c.Log); });
        Case("tx.order.log", () => { var t = new CommittableTransaction(); var shared = new List<string>(); var a = new Enl("a"); a.Log = shared; var b = new Enl("b"); b.Log = shared; t.EnlistVolatile(a, EnlistmentOptions.None); t.EnlistVolatile(b, EnlistmentOptions.None); t.Commit(); return J(shared); });
        Case("tx.spc", () => { var t = new CommittableTransaction(); var s = new Single(); t.EnlistVolatile(s, EnlistmentOptions.None); t.Commit(); return J(s.Log) + "|" + t.TransactionInformation.Status; });
        Case("tx.spc.abort", () => { var t = new CommittableTransaction(); var s = new Single { Mode = "abort" }; t.EnlistVolatile(s, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + J(s.Log); } return "none"; });
        Case("tx.spc.abortex", () => { var t = new CommittableTransaction(); var s = new Single { Mode = "abortex" }; t.EnlistVolatile(s, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + (x.InnerException == null ? "" : x.InnerException.Message); } return "none"; });
        Case("tx.spc.indoubt", () => { var t = new CommittableTransaction(); var s = new Single { Mode = "indoubt" }; t.EnlistVolatile(s, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + J(s.Log); } return "none"; });
        Case("tx.spc.two", () => { var t = new CommittableTransaction(); var s = new Single(); var e = new Enl("e"); t.EnlistVolatile(s, EnlistmentOptions.None); t.EnlistVolatile(e, EnlistmentOptions.None); t.Commit(); return J(s.Log) + "|" + J(e.Log); });
        Case("tx.durable.spc", () => { var t = new CommittableTransaction(); var s = new Single(); t.EnlistDurable(Guid.Empty, s, EnlistmentOptions.None); t.Commit(); return J(s.Log); });
        Case("tx.durable.nonspc", () => { var t = new CommittableTransaction(); var s = new Enl("d"); t.EnlistDurable(Guid.NewGuid(), s, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } Thread.Sleep(700); return J(s.Log); });
        Case("tx.durable.nonspc.vol", () => { var t = new CommittableTransaction(); var s = new Enl("d"); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); t.EnlistDurable(Guid.NewGuid(), s, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } Thread.Sleep(700); return J(s.Log); });
        Case("tx.enlist.null", () => { var t = new CommittableTransaction(); t.EnlistVolatile((IEnlistmentNotification)null, EnlistmentOptions.None); });
        Case("tx.enlist.opt", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Vol(), (EnlistmentOptions)5); });
        Case("tx.enlist.afterfinish", () => { var t = new CommittableTransaction(); t.Commit(); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); });
        Case("tx.enlist.afterrollback", () => { var t = new CommittableTransaction(); t.Rollback(); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); });
        Case("tx.enlist.prepared.then.commit.status", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); var r = t.TransactionInformation.Status; t.Commit(); return r; });
        Case("tx.enlist.enlistmentoptions", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Vol(), EnlistmentOptions.EnlistDuringPrepareRequired); t.Commit(); });
        Case("tx.enlist.during.prepare", () => { var t = new CommittableTransaction(); var inner = new Enl("inner"); var o = new Enl2(t, inner); t.EnlistVolatile(o, EnlistmentOptions.EnlistDuringPrepareRequired); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return J(inner.Log); });
        Case("tx.enlist.during.prepare.noopt", () => { var t = new CommittableTransaction(); var inner = new Enl("inner"); var o = new Enl2(t, inner); t.EnlistVolatile(o, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return J(inner.Log); });
        Case("tx.promote.local", () => { var t = new CommittableTransaction(); return t.TransactionInformation.DistributedIdentifier == Guid.Empty; });
        Case("tx.promote.enlistpromotable", () => { var t = new CommittableTransaction(); var p = new Prom(); var r = t.EnlistPromotableSinglePhase(p); return r + "|" + (p.Calls == null ? "" : string.Join(",", p.Calls.ToArray())); });
        Case("tx.promote.enlistpromotable.commit", () => { var t = new CommittableTransaction(); var p = new Prom(); t.EnlistPromotableSinglePhase(p); t.Commit(); return string.Join(",", p.Calls.ToArray()); });
        Case("tx.promote.enlistpromotable.rollback", () => { var t = new CommittableTransaction(); var p = new Prom(); t.EnlistPromotableSinglePhase(p); t.Rollback(); return string.Join(",", p.Calls.ToArray()); });
        Case("tx.promote.enlistpromotable.twice", () => { var t = new CommittableTransaction(); var p = new Prom(); t.EnlistPromotableSinglePhase(p); return t.EnlistPromotableSinglePhase(new Prom()); });
        Case("tx.promote.enlistpromotable.vol", () => { var t = new CommittableTransaction(); var p = new Prom(); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); t.EnlistPromotableSinglePhase(p); t.Commit(); return string.Join(",", p.Calls.ToArray()); });
        Case("tx.promote.dtc.disabled", () => { var t = new CommittableTransaction(); t.EnlistDurable(Guid.NewGuid(), new Enl("d"), EnlistmentOptions.None); return t.TransactionInformation.DistributedIdentifier == Guid.Empty; });
        Case("tx.promote.two.durable", () => { var t = new CommittableTransaction(); t.EnlistDurable(Guid.NewGuid(), new Single(), EnlistmentOptions.None); t.EnlistDurable(Guid.NewGuid(), new Single(), EnlistmentOptions.None); return t.TransactionInformation.DistributedIdentifier == Guid.Empty; });
        Case("tx.promote.getdtc", () => { var t = new CommittableTransaction(); return TransactionInterop.GetTransmitterPropagationToken(t).Length > 0; });
        Case("tx.promote.getdtc.id", () => { var t = new CommittableTransaction(); var g = TransactionInterop.GetExportCookie(t, new byte[] { 1 }); return g.Length > 0; });
        Case("tx.clone", () => { var t = new CommittableTransaction(); var c = t.Clone(); return t.Equals(c) + "|" + (t == c) + "|" + t.GetHashCode().Equals(c.GetHashCode()) + "|" + c.TransactionInformation.Status; });
        Case("tx.clone.commit.status", () => { var t = new CommittableTransaction(); var c = t.Clone(); t.Commit(); return c.TransactionInformation.Status; });
        Case("tx.depclone", () => { var t = new CommittableTransaction(); var d = t.DependentClone(DependentCloneOption.BlockCommitUntilComplete); d.Complete(); t.Commit(); return t.TransactionInformation.Status; });
        Case("tx.depclone.restart", () => { var t = new CommittableTransaction(); var d = t.DependentClone(DependentCloneOption.RollbackIfNotComplete); t.Commit(); return t.TransactionInformation.Status; });
        Case("tx.depclone.block.incomplete", () => { var t = new CommittableTransaction(); var d = t.DependentClone(DependentCloneOption.BlockCommitUntilComplete); var th = new Thread(() => { Thread.Sleep(300); try { d.Complete(); } catch (Exception) { } }); th.Start(); t.Commit(); th.Join(); return t.TransactionInformation.Status; });
        Case("tx.depclone.twice", () => { var t = new CommittableTransaction(); var d = t.DependentClone(DependentCloneOption.BlockCommitUntilComplete); d.Complete(); d.Complete(); });
        Case("tx.depclone.invalid", () => new CommittableTransaction().DependentClone((DependentCloneOption)7));
        Case("tx.depclone.after.commit", () => { var t = new CommittableTransaction(); t.Commit(); t.DependentClone(DependentCloneOption.BlockCommitUntilComplete); });
        Case("tx.completed.event", () => { var t = new CommittableTransaction(); var l = new List<string>(); t.TransactionCompleted += (s, e) => l.Add(e.Transaction.TransactionInformation.Status + ""); t.Commit(); return J(l); });
        Case("tx.completed.event.rollback", () => { var t = new CommittableTransaction(); var l = new List<string>(); t.TransactionCompleted += (s, e) => l.Add(e.Transaction.TransactionInformation.Status + ""); t.Rollback(); return J(l); });
        Case("tx.completed.event.after", () => { var t = new CommittableTransaction(); t.Commit(); var l = new List<string>(); t.TransactionCompleted += (s, e) => l.Add("called"); return J(l); });
        Case("tx.begincommit", () => { var t = new CommittableTransaction(); var ar = t.BeginCommit(null, null); t.EndCommit(ar); return t.TransactionInformation.Status; });
        Case("tx.begincommit.endtwice", () => { var t = new CommittableTransaction(); var ar = t.BeginCommit(null, null); t.EndCommit(ar); t.EndCommit(ar); });
        Case("tx.begincommit.state", () => { var t = new CommittableTransaction(); var ar = t.BeginCommit(null, "st"); t.EndCommit(ar); return ar.AsyncState + "|" + ar.IsCompleted + "|" + ar.CompletedSynchronously; });
        Case("tx.endcommit.null", () => new CommittableTransaction().EndCommit(null));
        Case("tx.endcommit.wrong", () => new CommittableTransaction().EndCommit(new Wrong()));
        Case("tx.current.set", () => { var t = new CommittableTransaction(); Transaction.Current = t; var r = Transaction.Current.Equals(t); Transaction.Current = null; return r; });
        Case("tx.current.set.committed", () => { var t = new CommittableTransaction(); t.Commit(); Transaction.Current = t; var r = Transaction.Current.TransactionInformation.Status; Transaction.Current = null; return r; });
        Case("tx.current.thread", () => { var t = new CommittableTransaction(); Transaction.Current = t; object r = null; var th = new Thread(() => r = Transaction.Current == null); th.Start(); th.Join(); Transaction.Current = null; return r; });
        Case("tx.current.async.flow", () => { using (var s = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled)) { var th = System.Threading.Tasks.Task.Run(() => Transaction.Current != null); return th.Result; } });
        Case("tx.current.async.noflow", () => { using (var s = new TransactionScope()) { var th = System.Threading.Tasks.Task.Run(() => Transaction.Current != null); return th.Result; } });
        Case("tx.id.format", () => { var t = new CommittableTransaction(); var s = t.TransactionInformation.LocalIdentifier; var p = s.Split(':'); Guid g; return Guid.TryParse(p[0], out g) + "|" + p.Length + "|" + (p[1].Length > 0); });
        Case("tx.id.counter", () => { var a = new CommittableTransaction(); var b = new CommittableTransaction(); var x = int.Parse(a.TransactionInformation.LocalIdentifier.Split(':')[1]); var y = int.Parse(b.TransactionInformation.LocalIdentifier.Split(':')[1]); return y - x; });
        Case("tx.info.creation", () => { var t = new CommittableTransaction(); return (DateTime.UtcNow - t.TransactionInformation.CreationTime).TotalSeconds < 5; });
        Case("tx.info.creation.kind", () => new CommittableTransaction().TransactionInformation.CreationTime.Kind);
        Case("tx.tostring", () => new CommittableTransaction().ToString());
        Case("tx.equals.null", () => new CommittableTransaction().Equals(null));
        Case("tx.op.eq.null", () => ((Transaction)null) == new CommittableTransaction());
        Case("tx.dispose", () => { var t = new CommittableTransaction(); t.Dispose(); return t.TransactionInformation.Status; });
        Case("tx.dispose.active.status", () => { var t = new CommittableTransaction(); var e = new Enl("e"); t.EnlistVolatile(e, EnlistmentOptions.None); t.Dispose(); return J(e.Log) + "|" + t.TransactionInformation.Status; });
        Case("tx.dispose.committed", () => { var t = new CommittableTransaction(); t.Commit(); t.Dispose(); t.Dispose(); return t.TransactionInformation.Status; });
        Case("tx.ctor.timeout", () => { var t = new CommittableTransaction(TimeSpan.FromMilliseconds(100)); Thread.Sleep(700); return t.TransactionInformation.Status; });
        Case("tx.ctor.timeout.commit", () => { var t = new CommittableTransaction(TimeSpan.FromMilliseconds(100)); Thread.Sleep(700); t.Commit(); });
        Case("tx.ctor.timeout.enlist", () => { var t = new CommittableTransaction(TimeSpan.FromMilliseconds(100)); Thread.Sleep(700); t.EnlistVolatile(new Vol(), EnlistmentOptions.None); });
        Case("tx.ctor.opts.neg", () => new CommittableTransaction(new TransactionOptions { Timeout = TimeSpan.FromSeconds(-5) }));
        Case("tx.ctor.opts.iso", () => new CommittableTransaction(new TransactionOptions { IsolationLevel = IsolationLevel.Unspecified }).IsolationLevel);
        Case("tx.ctor.opts.iso.snapshot", () => new CommittableTransaction(new TransactionOptions { IsolationLevel = IsolationLevel.Snapshot }).IsolationLevel);
        Case("tx.serialize", () => { var t = new CommittableTransaction(); var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); f.Serialize(new MemoryStream(), t); });
        Case("tx.rollback.in.prepare", () => { var t = new CommittableTransaction(); var e = new Enl3(t); t.EnlistVolatile(e, EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "none"; });
        Case("tx.exception.in.prepare", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Thrower(), EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message + "|" + (x.InnerException == null ? "" : x.InnerException.GetType().Name + ":" + x.InnerException.Message); } return "none"; });
        Case("tx.exception.in.commit", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Thrower { InCommit = true }, EnlistmentOptions.None); try { t.Commit(); return t.TransactionInformation.Status; } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } });
        Case("tx.enlistment.call.twice", () => { var t = new CommittableTransaction(); t.EnlistVolatile(new Twice(), EnlistmentOptions.None); try { t.Commit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "none"; });
        Case("tx.resourcemanager.reenlist", () => { var g = Guid.NewGuid(); var e = new Enl("r"); TransactionManager.RecoveryComplete(g); return "ok"; });
        Case("tx.reenlist", () => { var e = new Enl("r"); TransactionManager.Reenlist(Guid.NewGuid(), new byte[] { 1, 2 }, e); });
        Case("tx.manager.hostcurrentcallback", () => TransactionManager.HostCurrentCallback == null);
        Case("tx.manager.promotedtoken", () => { var t = new CommittableTransaction(); return t.PromoterType; });
        Case("tx.manager.promotedtoken.bytes", () => { var t = new CommittableTransaction(); return t.GetPromotedToken() == null; });
        Case("tx.promoter.type", () => { var t = new CommittableTransaction(); t.EnlistPromotableSinglePhase(new Prom(), new Guid("11111111-1111-1111-1111-111111111111")); return t.PromoterType; });
        Case("tx.promoter.promote", () => { var t = new CommittableTransaction(); var p = new Prom(); t.EnlistPromotableSinglePhase(p, Guid.NewGuid()); try { t.EnlistDurable(Guid.NewGuid(), new Single(), EnlistmentOptions.None); } catch (Exception x) { return System.Text.RegularExpressions.Regex.Replace(x.GetType().Name + "|" + x.Message, "[0-9a-f]{8}-[0-9a-f-]{27}", "GUID") + "|" + string.Join(",", p.Calls.ToArray()); } return string.Join(",", p.Calls.ToArray()); });
        Case("tx.promoter.setdistid", () => { var t = new CommittableTransaction(); t.SetDistributedTransactionIdentifier(new Prom(), Guid.NewGuid()); });
        Case("tx.status.enum", () => string.Join(",", Enum.GetNames(typeof(TransactionStatus))));
        Case("tx.iso.enum", () => string.Join(",", Enum.GetNames(typeof(IsolationLevel))));
        Case("tx.exceptions.msg", () => { var l = new List<string>(); foreach (var e in new Exception[] { new TransactionAbortedException(), new TransactionInDoubtException(), new TransactionException(), new TransactionManagerCommunicationException(), new TransactionPromotionException(), new TransactionAbortedException("m") }) l.Add(e.GetType().Name + ":" + e.Message); return J(l); });
        Case("tx.exceptions.hresult", () => { var l = new List<string>(); foreach (var e in new Exception[] { new TransactionAbortedException(), new TransactionInDoubtException(), new TransactionException(), new TransactionManagerCommunicationException() }) l.Add(e.GetType().Name + ":" + e.HResult.ToString("X8")); return J(l); });
        Case("tx.exceptions.ctor.inner", () => new TransactionAbortedException("m", new Exception("i")).InnerException.Message);
        Case("tx.exceptions.serialize", () => { var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var m = new MemoryStream(); f.Serialize(m, new TransactionAbortedException("m", new Exception("i"))); m.Position = 0; var e = (Exception)f.Deserialize(m); return e.GetType().Name + e.Message + e.InnerException.Message; });
        Case("tx.interop.token", () => { var t = new CommittableTransaction(); return TransactionInterop.GetTransactionFromTransmitterPropagationToken(TransactionInterop.GetTransmitterPropagationToken(t)).Equals(t); });
        Case("tx.interop.token.bad", () => TransactionInterop.GetTransactionFromTransmitterPropagationToken(new byte[] { 1, 2, 3 }));
        Case("tx.interop.token.null", () => TransactionInterop.GetTransactionFromTransmitterPropagationToken(null));
        Case("tx.interop.dtcid", () => { var t = new CommittableTransaction(); var g = TransactionInterop.GetDtcTransaction(t); return g != null; });
        Case("tx.interop.whereabouts", () => TransactionInterop.GetWhereabouts().Length > 0);
        Case("tx.interop.dtc.guid", () => { var t = new CommittableTransaction(); TransactionInterop.GetExportCookie(t, new byte[] { 1 }); return t.TransactionInformation.DistributedIdentifier != Guid.Empty; });
        Case("tx.dist.id.promote", () => { var t = new CommittableTransaction(); TransactionInterop.GetTransmitterPropagationToken(t); var g = t.TransactionInformation.DistributedIdentifier; t.Commit(); return g != Guid.Empty; });

        Case("cache.add", () => { var c = new MemoryCache("t"); var r = c.Add("a", 1, DateTimeOffset.Now.AddMinutes(1)); var r2 = c.Add("a", 2, DateTimeOffset.Now.AddMinutes(1)); return r + "|" + r2 + "|" + c.Get("a") + "|" + c.GetCount(); });
        Case("cache.set.get", () => { var c = new MemoryCache("t"); c.Set("a", "x", new CacheItemPolicy()); return c["a"] + "|" + c.Contains("a") + "|" + c.Get("zz"); });
        Case("cache.name", () => new MemoryCache("my").Name);
        Case("cache.name.default", () => MemoryCache.Default.Name);
        Case("cache.name.empty", () => new MemoryCache(""));
        Case("cache.name.null", () => new MemoryCache(null));
        Case("cache.name.default.reserved", () => new MemoryCache("default").Name);
        Case("cache.name.default.case", () => new MemoryCache("DEFAULT").Name);
        Case("cache.name.default.config", () => { var c = new MemoryCache("t"); return c.PollingInterval + "|" + c.CacheMemoryLimit.GetType().Name + "|" + c.PhysicalMemoryLimit.GetType().Name; });
        Case("cache.config", () => { var c = new MemoryCache("t"); return c.PollingInterval + "|" + c.DefaultCacheCapabilities; });
        Case("cache.config.values", () => { var c = new MemoryCache("t", new NameValueCollection { { "pollingInterval", "00:00:10" }, { "cacheMemoryLimitMegabytes", "7" }, { "physicalMemoryLimitPercentage", "13" } }); return c.PollingInterval + "|" + c.CacheMemoryLimit + "|" + c.PhysicalMemoryLimit; });
        Case("cache.config.values.bad", () => new MemoryCache("t", new NameValueCollection { { "pollingInterval", "x" } }));
        Case("cache.config.values.neg", () => new MemoryCache("t", new NameValueCollection { { "cacheMemoryLimitMegabytes", "-1" } }));
        Case("cache.config.values.big", () => new MemoryCache("t", new NameValueCollection { { "physicalMemoryLimitPercentage", "101" } }));
        Case("cache.config.values.poll0", () => new MemoryCache("t", new NameValueCollection { { "pollingInterval", "00:00:00" } }));
        Case("cache.config.unknown", () => new MemoryCache("t", new NameValueCollection { { "foo", "bar" } }).Name);
        Case("cache.key.null", () => new MemoryCache("t").Get(null));
        Case("cache.key.empty", () => { var c = new MemoryCache("t"); c.Set("", 1, new CacheItemPolicy()); return c.Get(""); });
        Case("cache.value.null", () => new MemoryCache("t").Set("a", null, new CacheItemPolicy()));
        Case("cache.policy.null", () => new MemoryCache("t").Set("a", 1, (CacheItemPolicy)null));
        Case("cache.region", () => new MemoryCache("t").Get("a", "r"));
        Case("cache.region.set", () => new MemoryCache("t").Set("a", 1, new CacheItemPolicy(), "r"));
        Case("cache.region.add", () => new MemoryCache("t").Add("a", 1, new CacheItemPolicy(), "r"));
        Case("cache.region.getcount", () => new MemoryCache("t").GetCount("r"));
        Case("cache.region.createcacheentrychangemonitor", () => new MemoryCache("t").CreateCacheEntryChangeMonitor(new[] { "a" }, "r"));
        Case("cache.region.remove", () => new MemoryCache("t").Remove("a", "r"));
        Case("cache.region.addorgetexisting", () => new MemoryCache("t").AddOrGetExisting("a", 1, new CacheItemPolicy(), "r"));
        Case("cache.region.getvalues", () => new MemoryCache("t").GetValues(new[] { "a" }, "r"));
        Case("cache.region.getvalues.null", () => new MemoryCache("t").GetValues((IEnumerable<string>)null));
        Case("cache.region.getvalues.nullkey", () => new MemoryCache("t").GetValues(new string[] { null }));
        Case("cache.getvalues", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); c.Set("b", 2, new CacheItemPolicy()); var d = c.GetValues("a", "b", "z"); return d.Count + "|" + d["a"] + "|" + d.GetType().Name; });
        Case("cache.getvalues.dupe", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); return c.GetValues("a", "a").Count; });
        Case("cache.getvalues.comparer", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); var d = c.GetValues("a"); return d.ContainsKey("A"); });
        Case("cache.key.case", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); return c.Contains("A"); });
        Case("cache.key.long", () => { var c = new MemoryCache("t"); c.Set(new string('a', 100000), 1, new CacheItemPolicy()); return c.GetCount(); });
        Case("cache.addorgetexisting", () => { var c = new MemoryCache("t"); var a = c.AddOrGetExisting("a", 1, DateTimeOffset.MaxValue); var b = c.AddOrGetExisting("a", 2, DateTimeOffset.MaxValue); return (a == null) + "|" + b; });
        Case("cache.addorgetexisting.item", () => { var c = new MemoryCache("t"); var a = c.AddOrGetExisting(new CacheItem("a", 1), new CacheItemPolicy()); var b = c.AddOrGetExisting(new CacheItem("a", 2), new CacheItemPolicy()); return a.Key + "|" + a.Value + "|" + b.Value + "|" + b.RegionName; });
        Case("cache.cacheitem.null", () => new CacheItem(null));
        Case("cache.cacheitem.null.value", () => new CacheItem("a", null).Value);
        Case("cache.cacheitem.empty", () => new CacheItem("").Key);
        Case("cache.cacheitem.region", () => new CacheItem("a", 1, "r").RegionName);
        Case("cache.cacheitem.region.empty", () => new CacheItem("a", 1, "").RegionName);
        Case("cache.getcacheitem", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); var i = c.GetCacheItem("a"); return i.Key + "|" + i.Value + "|" + (i.RegionName == null); });
        Case("cache.getcacheitem.missing", () => new MemoryCache("t").GetCacheItem("a") == null);
        Case("cache.set.item", () => { var c = new MemoryCache("t"); c.Set(new CacheItem("a", 5), new CacheItemPolicy()); return c.Get("a"); });
        Case("cache.set.item.null", () => new MemoryCache("t").Set((CacheItem)null, new CacheItemPolicy()));
        Case("cache.remove", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); var r = c.Remove("a"); var r2 = c.Remove("a"); return r + "|" + (r2 == null) + "|" + c.GetCount(); });
        Case("cache.remove.reason", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + ":" + a.CacheItem.Key + ":" + a.Source.Name) }); c.Remove("a"); Thread.Sleep(200); return J(l); });
        Case("cache.remove.reason.overwrite", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + ":" + a.CacheItem.Value) }); c.Set("a", 2, new CacheItemPolicy()); Thread.Sleep(200); return J(l); });
        Case("cache.remove.reason.expired", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddMilliseconds(100), RemovedCallback = a => l.Add(a.RemovedReason + "") }); Thread.Sleep(500); var g = c.Get("a"); Thread.Sleep(300); return g + "|" + J(l); });
        Case("cache.remove.reason.dispose", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + "") }); c.Dispose(); Thread.Sleep(300); return J(l); });
        Case("cache.update.callback", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddMilliseconds(100), UpdateCallback = a => l.Add(a.UpdatedCacheItem == null ? "null" : "x") }); Thread.Sleep(500); c.Get("a"); Thread.Sleep(300); return J(l); });
        Case("cache.policy.both.callbacks", () => new MemoryCache("t").Set("a", 1, new CacheItemPolicy { UpdateCallback = a => { }, RemovedCallback = a => { } }));
        Case("cache.policy.abs.sliding", () => new MemoryCache("t").Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddMinutes(1), SlidingExpiration = TimeSpan.FromMinutes(1) }));
        Case("cache.policy.sliding.neg", () => new CacheItemPolicy { SlidingExpiration = TimeSpan.FromSeconds(-1) });
        Case("cache.policy.sliding.big", () => new MemoryCache("t").Set("a", 1, new CacheItemPolicy { SlidingExpiration = TimeSpan.FromDays(400) }));
        Case("cache.policy.sliding.zero.abs.max", () => { var p = new CacheItemPolicy(); return p.AbsoluteExpiration + "|" + p.SlidingExpiration + "|" + p.Priority; });
        Case("cache.policy.defaults", () => { var p = new CacheItemPolicy(); return (p.ChangeMonitors.Count) + "|" + (p.RemovedCallback == null) + "|" + p.AbsoluteExpiration.Year + "|" + p.AbsoluteExpiration.Offset; });
        Case("cache.policy.past", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddSeconds(-1) }); return c.Get("a") + "|" + c.GetCount(); });
        Case("cache.policy.past.notified", () => { var c = new MemoryCache("t"); var l = new List<string>(); c.Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddSeconds(-1), RemovedCallback = a => l.Add(a.RemovedReason + "") }); Thread.Sleep(300); return J(l); });
        Case("cache.policy.sliding", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy { SlidingExpiration = TimeSpan.FromMilliseconds(600) }); Thread.Sleep(300); var a = c.Get("a"); Thread.Sleep(300); var b = c.Get("a"); Thread.Sleep(900); var d = c.Get("a"); return a + "|" + b + "|" + d; });
        Case("cache.policy.priority", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy { Priority = CacheItemPriority.NotRemovable }); return c.Get("a"); });
        Case("cache.policy.priority.invalid", () => { var p = new CacheItemPolicy { Priority = (CacheItemPriority)9 }; return p.Priority; });
        Case("cache.monitor.file", () => { var f = Path.GetTempFileName(); var c = new MemoryCache("t"); var l = new List<string>(); var p = new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + "") }; p.ChangeMonitors.Add(new HostFileChangeMonitor(new List<string> { f })); c.Set("a", 1, p); File.WriteAllText(f, "x"); Thread.Sleep(1500); File.Delete(f); return c.Get("a") + "|" + J(l); });
        Case("cache.monitor.file.missing", () => { var c = new MemoryCache("t"); var m = new HostFileChangeMonitor(new List<string> { Path.Combine(Path.GetTempPath(), "nonexist_" + Guid.NewGuid()) }); return m.IsDisposed + "|" + m.UniqueId.Length + "|" + m.FilePaths.Count + "|" + m.HasChanged; });
        Case("cache.monitor.file.null", () => new HostFileChangeMonitor(null));
        Case("cache.monitor.file.empty", () => new HostFileChangeMonitor(new List<string>()));
        Case("cache.monitor.file.relative", () => new HostFileChangeMonitor(new List<string> { "rel.txt" }));
        Case("cache.monitor.file.nullentry", () => new HostFileChangeMonitor(new List<string> { null }));
        Case("cache.monitor.file.id", () => { var f = Path.GetTempFileName(); try { var m = new HostFileChangeMonitor(new List<string> { f }); return m.UniqueId.Length > 0 && !m.HasChanged; } finally { File.Delete(f); } });
        Case("cache.monitor.file.id.value", () => { var f = Path.Combine(Path.GetTempPath(), "mon_id_test.txt"); File.WriteAllText(f, "x"); File.SetLastWriteTimeUtc(f, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)); File.SetCreationTimeUtc(f, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)); try { var m = new HostFileChangeMonitor(new List<string> { f }); return m.UniqueId.Replace(Path.GetTempPath(), "T/"); } finally { File.Delete(f); } });
        Case("cache.monitor.cacheentry", () => { var c = new MemoryCache("t"); c.Set("dep", 1, new CacheItemPolicy()); var m = c.CreateCacheEntryChangeMonitor(new[] { "dep" }); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); c.Set("a", 2, p); c.Set("dep", 3, new CacheItemPolicy()); Thread.Sleep(300); return c.Get("a") + "|" + m.HasChanged + "|" + m.UniqueId.Length + "|" + m.CacheKeys.Count + "|" + m.RegionName; });
        Case("cache.monitor.cacheentry.missing", () => { var c = new MemoryCache("t"); var m = c.CreateCacheEntryChangeMonitor(new[] { "dep" }); return m.HasChanged + "|" + m.LastModified; });
        Case("cache.monitor.cacheentry.null", () => new MemoryCache("t").CreateCacheEntryChangeMonitor(null));
        Case("cache.monitor.cacheentry.empty", () => new MemoryCache("t").CreateCacheEntryChangeMonitor(new string[0]));
        Case("cache.monitor.cacheentry.nullkey", () => new MemoryCache("t").CreateCacheEntryChangeMonitor(new string[] { null }));
        Case("cache.monitor.cacheentry.lastmod", () => { var c = new MemoryCache("t"); c.Set("dep", 1, new CacheItemPolicy()); var m = c.CreateCacheEntryChangeMonitor(new[] { "dep" }); return (DateTimeOffset.Now - m.LastModified).TotalSeconds < 5; });
        Case("cache.monitor.dispose", () => { var m = new SignalMon(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); c.Dispose(); return m.IsDisposed; });
        Case("cache.monitor.removed.dispose", () => { var m = new SignalMon(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); c.Remove("a"); return m.IsDisposed; });
        Case("cache.monitor.signal", () => { var m = new SignalMon(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); m.Fire(); Thread.Sleep(300); return c.Get("a") + "|" + m.HasChanged; });
        Case("cache.monitor.signal.beforeset", () => { var m = new SignalMon(); m.Fire(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); return c.Get("a") + "|" + c.GetCount() + "|" + m.IsDisposed; });
        Case("cache.monitor.signal.reason", () => { var m = new SignalMon(); var l = new List<string>(); var p = new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + "") }; p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); m.Fire(); Thread.Sleep(300); return J(l); });
        Case("cache.monitor.add.twice", () => { var m = new SignalMon(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); p.ChangeMonitors.Add(m); });
        Case("cache.monitor.add.null", () => new CacheItemPolicy().ChangeMonitors.Add(null));
        Case("cache.monitor.shared", () => { var m = new SignalMon(); var p = new CacheItemPolicy(); p.ChangeMonitors.Add(m); var c = new MemoryCache("t"); c.Set("a", 1, p); try { c.Set("b", 1, p); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "ok"; });
        Case("cache.monitor.initialized.twice", () => { var m = new SignalMon(); m.CallInit(); m.CallInit(); });
        Case("cache.monitor.onchanged.twice", () => { var m = new SignalMon(); var n = 0; m.NotifyOnChanged(new OnChangedCallback(o => n++)); try { m.NotifyOnChanged(new OnChangedCallback(o => n++)); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "ok"; });
        Case("cache.monitor.onchanged.null", () => new SignalMon().NotifyOnChanged(null));
        Case("cache.monitor.onchanged.after", () => { var m = new SignalMon(); m.Fire(); var n = 0; m.NotifyOnChanged(new OnChangedCallback(o => n++)); return n + "|" + m.HasChanged; });
        Case("cache.monitor.uniqueid", () => new SignalMon().UniqueId);
        Case("cache.monitor.dispose.state", () => { var m = new SignalMon(); m.Dispose(); m.Dispose(); return m.IsDisposed + "|" + m.DisposeCalls; });
        Case("cache.monitor.dispose.haschanged", () => { var m = new SignalMon(); m.Dispose(); return m.HasChanged; });
        Case("cache.monitor.dispose.fire", () => { var m = new SignalMon(); m.Dispose(); m.Fire(); return m.HasChanged; });
        Case("cache.monitor.dispose.initialized", () => { var m = new SignalMon(); m.Dispose(); try { m.CallInit(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "ok"; });
        Case("cache.monitor.dispose.onchanged", () => { var m = new SignalMon(); m.Dispose(); try { m.NotifyOnChanged(new OnChangedCallback(o => { })); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return "ok"; });
        Case("cache.monitor.fire.initialized.not", () => { var m = new SignalMon(); try { m.Fire(); } catch (Exception x) { return x.GetType().Name + "|" + x.Message; } return m.HasChanged.ToString(); });
        Case("cache.enumerate", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); c.Set("b", 2, new CacheItemPolicy()); return string.Join(",", c.Select(k => k.Key + "=" + k.Value).OrderBy(x => x).ToArray()); });
        Case("cache.enumerate.type", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); var e = ((System.Collections.IEnumerable)c).GetEnumerator(); return e.GetType().Name + "|" + c.GetType().GetInterfaces().Length; });
        Case("cache.enumerate.modify", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); c.Set("b", 1, new CacheItemPolicy()); foreach (var kv in c) c.Remove(kv.Key); return c.GetCount(); });
        Case("cache.getcount.long", () => new MemoryCache("t").GetLastSize());
        Case("cache.trim", () => { var c = new MemoryCache("t"); for (int i = 0; i < 10; i++) c.Set("k" + i, i, new CacheItemPolicy()); var n = c.Trim(50); return n + "|" + c.GetCount(); });
        Case("cache.trim.neg", () => new MemoryCache("t").Trim(-1));
        Case("cache.trim.big", () => new MemoryCache("t").Trim(101));
        Case("cache.trim.notremovable", () => { var c = new MemoryCache("t"); for (int i = 0; i < 10; i++) c.Set("k" + i, i, new CacheItemPolicy { Priority = CacheItemPriority.NotRemovable }); return c.Trim(100) + "|" + c.GetCount(); });
        Case("cache.trim.reason", () => { var c = new MemoryCache("t"); var l = new List<string>(); for (int i = 0; i < 4; i++) c.Set("k" + i, i, new CacheItemPolicy { RemovedCallback = a => l.Add(a.RemovedReason + "") }); c.Trim(100); Thread.Sleep(300); return J(l.Distinct()); });
        Case("cache.dispose.use", () => { var c = new MemoryCache("t"); c.Dispose(); return c.Get("a"); });
        Case("cache.dispose.set", () => { var c = new MemoryCache("t"); c.Dispose(); c.Set("a", 1, new CacheItemPolicy()); return c.GetCount(); });
        Case("cache.dispose.count", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); c.Dispose(); return c.GetCount(); });
        Case("cache.dispose.enum", () => { var c = new MemoryCache("t"); c.Dispose(); return c.Count(); });
        Case("cache.dispose.twice", () => { var c = new MemoryCache("t"); c.Dispose(); c.Dispose(); });
        Case("cache.default.same", () => ReferenceEquals(MemoryCache.Default, MemoryCache.Default));
        Case("cache.default.dispose", () => { MemoryCache.Default.Dispose(); return "ok"; });
        Case("cache.default.caps", () => MemoryCache.Default.DefaultCacheCapabilities);
        Case("cache.objectcache.host", () => ObjectCache.Host == null);
        Case("cache.objectcache.noslidingexp", () => ObjectCache.NoSlidingExpiration + "|" + ObjectCache.InfiniteAbsoluteExpiration);
        Case("cache.objectcache.indexer.set", () => { var c = new MemoryCache("t"); c["a"] = 5; return c["a"]; });
        Case("cache.objectcache.indexer.null", () => { var c = new MemoryCache("t"); c["a"] = null; return c["a"]; });
        Case("cache.objectcache.add.item", () => new MemoryCache("t").Add(new CacheItem("a", 1), new CacheItemPolicy()));
        Case("cache.objectcache.add.item.null", () => new MemoryCache("t").Add((CacheItem)null, new CacheItemPolicy()));
        Case("cache.objectcache.add.abs", () => { var c = new MemoryCache("t"); return c.Add("a", 1, DateTimeOffset.Now.AddSeconds(-1)) + "|" + c.GetCount(); });
        Case("cache.objectcache.add.max", () => { var c = new MemoryCache("t"); return c.Add("a", 1, ObjectCache.InfiniteAbsoluteExpiration); });
        Case("cache.expire.sliding.abs.mix", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddMilliseconds(300) }); Thread.Sleep(900); return c.Get("a") + "|" + c.GetCount(); });
        Case("cache.expire.bytes", () => { var c = new MemoryCache("t"); c.Set("a", new byte[1000], new CacheItemPolicy()); return c.GetLastSize(); });
        Case("cache.stats", () => { var c = new MemoryCache("t"); c.Set("a", 1, new CacheItemPolicy()); c.Get("a"); c.Get("z"); var s = c.GetCount(); return s; });

        Case("pkg.create", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a.txt", UriKind.Relative), "text/plain"); using (var s = part.GetStream()) s.Write(new byte[] { 65, 66 }, 0, 2); p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "rid1"); } return Zip(m.ToArray()); });
        Case("pkg.create.compress", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { foreach (var o in new[] { CompressionOption.NotCompressed, CompressionOption.Normal, CompressionOption.Maximum, CompressionOption.Fast, CompressionOption.SuperFast }) { var part = p.CreatePart(new Uri("/" + o + ".txt", UriKind.Relative), "text/plain", o); using (var s = part.GetStream()) s.Write(new byte[2000], 0, 2000); } } return Zip(m.ToArray()); });
        Case("pkg.contenttypes.xml", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a.xml", UriKind.Relative), "application/xml"); p.CreatePart(new Uri("/b.xml", UriKind.Relative), "application/xml"); p.CreatePart(new Uri("/c.bin", UriKind.Relative), "application/octet-stream"); p.CreatePart(new Uri("/d.xml", UriKind.Relative), "text/xml"); p.CreatePart(new Uri("/noext", UriKind.Relative), "text/plain"); } return ZipEntryText(m.ToArray(), "[Content_Types].xml"); });
        Case("pkg.rels.xml", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a.txt", UriKind.Relative), "text/plain"); p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel"); p.CreateRelationship(new Uri("http://example.com/", UriKind.Absolute), TargetMode.External, "http://x/ext", "myid"); } var t = ZipEntryText(m.ToArray(), "_rels/.rels"); return System.Text.RegularExpressions.Regex.Replace(t, "Id=\"R[0-9a-f]+\"", "Id=\"Rxxx\""); });
        Case("pkg.rels.autoid", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var r = p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel"); return r.Id.Length + "|" + r.Id[0]; } });
        Case("pkg.rels.dupid", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "id"); p.CreateRelationship(new Uri("/b.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "id"); } });
        Case("pkg.rels.badid", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "1bad id"); });
        Case("pkg.rels.external.relative", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("a.txt", UriKind.Relative), TargetMode.External, "http://x/rel"); return "ok"; });
        Case("pkg.rels.reltype.relative", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "rel"); });
        Case("pkg.rels.reltype.null", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, null); });
        Case("pkg.rels.target.null", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(null, TargetMode.Internal, "http://x/rel"); });
        Case("pkg.rels.target.absolute.internal", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("http://x/", UriKind.Absolute), TargetMode.Internal, "http://x/rel"); });
        Case("pkg.rels.mode.invalid", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreateRelationship(new Uri("/a", UriKind.Relative), (TargetMode)5, "http://x/rel"); });
        Case("pkg.rels.get", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "a"); p.CreateRelationship(new Uri("/b.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel2", "b"); return string.Join(",", p.GetRelationships().Select(r => r.Id).ToArray()) + "|" + p.GetRelationshipsByType("http://x/rel2").Count() + "|" + p.GetRelationship("b").TargetUri + "|" + p.RelationshipExists("zz"); } });
        Case("pkg.rels.get.missing", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) return p.GetRelationship("zz"); });
        Case("pkg.rels.delete", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "a"); p.DeleteRelationship("a"); p.DeleteRelationship("a"); return p.GetRelationships().Count(); } });
        Case("pkg.rels.source", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var r = p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "a"); return r.SourceUri + "|" + r.Package.GetType().Name + "|" + r.TargetMode + "|" + r.RelationshipType; } });
        Case("pkg.part.uri.bad", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("a.txt", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad2", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a/", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad3", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a//b", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad4", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a/./b", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad5", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a.", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad6", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a%2fb", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad7", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad8", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a.txt?x=1", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.bad9", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a.txt#f", UriKind.Relative), "text/plain"); });
        Case("pkg.part.uri.abs", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("http://x/a", UriKind.Absolute), "text/plain"); });
        Case("pkg.part.uri.null", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(null, "text/plain"); });
        Case("pkg.part.uri.case", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/A.txt", UriKind.Relative), "text/plain"); p.CreatePart(new Uri("/a.TXT", UriKind.Relative), "text/plain"); } });
        Case("pkg.part.uri.prefix", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a", UriKind.Relative), "text/plain"); p.CreatePart(new Uri("/a/b", UriKind.Relative), "text/plain"); } });
        Case("pkg.part.uri.prefix2", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a/b", UriKind.Relative), "text/plain"); p.CreatePart(new Uri("/a", UriKind.Relative), "text/plain"); } });
        Case("pkg.part.uri.unicode", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/\u0105\u017C.txt", UriKind.Relative), "text/plain"); return Zip(m.ToArray()); });
        Case("pkg.part.uri.space", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a b.txt", UriKind.Relative), "text/plain"); return part.Uri.OriginalString + "|" + Zip(m.ToArray()); } });
        Case("pkg.part.uri.escape", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a%20b.txt", UriKind.Relative), "text/plain"); return part.Uri.OriginalString; } });
        Case("pkg.part.uri.normalize", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a%7eb.txt", UriKind.Relative), "text/plain"); return part.Uri.OriginalString; } });
        Case("pkg.part.contenttype.bad", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "text"); });
        Case("pkg.part.contenttype.empty", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a", UriKind.Relative), ""); return "ok"; } });
        Case("pkg.part.contenttype.null", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a", UriKind.Relative), null); return "ok"; } });
        Case("pkg.part.contenttype.params", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "text/plain; charset=utf-8"); return part.ContentType; } });
        Case("pkg.part.contenttype.case", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "TEXT/Plain"); return part.ContentType; } });
        Case("pkg.part.contenttype.space", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "text /plain"); });
        Case("pkg.part.contenttype.wildcard", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "text/*"); });
        Case("pkg.part.get.missing", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) return p.GetPart(new Uri("/a", UriKind.Relative)); });
        Case("pkg.part.exists", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return p.PartExists(new Uri("/A", UriKind.Relative)) + "|" + p.GetParts().Count(); } });
        Case("pkg.part.delete", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); p.DeletePart(new Uri("/a", UriKind.Relative)); p.DeletePart(new Uri("/a", UriKind.Relative)); return p.GetParts().Count(); } });
        Case("pkg.part.delete.used", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); p.DeletePart(new Uri("/a", UriKind.Relative)); return part.GetStream().Length; } });
        Case("pkg.part.stream.mode", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var s = part.GetStream(); return s.CanRead + "|" + s.CanWrite + "|" + s.CanSeek + "|" + s.GetType().Name + "|" + s.Length; } });
        Case("pkg.part.stream.open.read", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var s = part.GetStream(FileMode.Open, FileAccess.Read); return s.CanRead + "|" + s.CanWrite + "|" + s.CanSeek + "|" + s.GetType().Name; } });
        Case("pkg.part.stream.create.exists", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); part.GetStream(); return part.GetStream(FileMode.CreateNew).Length; } });
        Case("pkg.part.stream.append", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return part.GetStream(FileMode.Append, FileAccess.Write).Length; } });
        Case("pkg.part.stream.truncate", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return part.GetStream(FileMode.Truncate, FileAccess.ReadWrite).Length; } });
        Case("pkg.part.stream.writeonly.read", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var s = part.GetStream(FileMode.Open, FileAccess.Write); return s.Read(new byte[1], 0, 1); } });
        Case("pkg.part.stream.seek", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var s = part.GetStream(); s.Write(new byte[10], 0, 10); s.Seek(2, SeekOrigin.Begin); s.SetLength(4); return s.Length + "|" + s.Position; } });
        Case("pkg.part.stream.dispose.use", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var s = part.GetStream(); s.Dispose(); return s.Length; } });
        Case("pkg.part.compression", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return part.CompressionOption + "|" + part.Package.FileOpenAccess + "|" + part.Uri + "|" + part.Uri.IsAbsoluteUri; } });
        Case("pkg.part.compression.bad", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "a/b", (CompressionOption)9); });
        Case("pkg.part.relationships", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/dir/a.xml", UriKind.Relative), "a/b"); part.CreateRelationship(new Uri("b.xml", UriKind.Relative), TargetMode.Internal, "http://x/r", "z"); return part.GetRelationships().Count() + "|" + part.GetRelationship("z").TargetUri; } });
        Case("pkg.part.relationships.rels.entry", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/dir/a.xml", UriKind.Relative), "a/b"); part.CreateRelationship(new Uri("b.xml", UriKind.Relative), TargetMode.Internal, "http://x/r", "z"); } return Zip(m.ToArray()); });
        Case("pkg.part.relationships.rels.part", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/_rels/.rels", UriKind.Relative), "a/b"); } });
        Case("pkg.part.relationships.rels.part2", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/x/_rels/a.xml.rels", UriKind.Relative), "a/b"); } });
        Case("pkg.part.relationships.contenttypes.part", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/[Content_Types].xml", UriKind.Relative), "a/b"); } });
        Case("pkg.part.relationships.reltarget.part", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/dir/a.xml", UriKind.Relative), "a/b"); part.CreateRelationship(new Uri("/dir/a.xml", UriKind.Relative), TargetMode.Internal, "http://x/r", "z"); return part.GetRelationship("z").TargetUri; } });
        Case("pkg.part.relationships.deletepart", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/dir/a.xml", UriKind.Relative), "a/b"); part.CreateRelationship(new Uri("b.xml", UriKind.Relative), TargetMode.Internal, "http://x/r", "z"); p.DeletePart(new Uri("/dir/a.xml", UriKind.Relative)); } return Zip(m.ToArray()); });
        Case("pkg.part.pack.uri", () => { return PackUriHelper.Create(new Uri("application://")).ToString(); });
        Case("pkg.part.pack.uri.part", () => PackUriHelper.Create(new Uri("application://"), new Uri("/a/b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.uri.fragment", () => PackUriHelper.Create(new Uri("application://"), new Uri("/a/b.xml", UriKind.Relative), "#x").ToString());
        Case("pkg.part.pack.uri.http", () => PackUriHelper.Create(new Uri("http://x/")).ToString());
        Case("pkg.part.pack.uri.file", () => PackUriHelper.Create(new Uri("file:///c:/a.docx")).ToString());
        Case("pkg.part.pack.uri.rel", () => PackUriHelper.Create(new Uri("a.docx", UriKind.Relative)));
        Case("pkg.part.pack.uri.null", () => PackUriHelper.Create(null));
        Case("pkg.part.pack.getpackage", () => PackUriHelper.GetPackageUri(new Uri("pack://application:,,,/a/b.xml")).ToString());
        Case("pkg.part.pack.getpackage.bad", () => PackUriHelper.GetPackageUri(new Uri("http://x/a")));
        Case("pkg.part.pack.getpart", () => PackUriHelper.GetPartUri(new Uri("pack://application:,,,/a/b.xml")).ToString());
        Case("pkg.part.pack.getpart.none", () => PackUriHelper.GetPartUri(new Uri("pack://application:,,,/")));
        Case("pkg.part.pack.getpart.frag", () => PackUriHelper.GetPartUri(new Uri("pack://application:,,,/a/b.xml#frag")).ToString());
        Case("pkg.part.pack.getpart.escape", () => PackUriHelper.GetPartUri(new Uri("pack://application:,,,/a%20b.xml")).ToString());
        Case("pkg.part.pack.create.part", () => PackUriHelper.CreatePartUri(new Uri("a/b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.create.part.abs", () => PackUriHelper.CreatePartUri(new Uri("/a/./b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.create.part.empty", () => PackUriHelper.CreatePartUri(new Uri("", UriKind.Relative)).ToString());
        Case("pkg.part.pack.resolve", () => PackUriHelper.ResolvePartUri(new Uri("/dir/a.xml", UriKind.Relative), new Uri("../b/c.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.resolve.up", () => PackUriHelper.ResolvePartUri(new Uri("/a.xml", UriKind.Relative), new Uri("../../c.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.resolve.abs", () => PackUriHelper.ResolvePartUri(new Uri("/a.xml", UriKind.Relative), new Uri("/x/y.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.resolve.bad", () => PackUriHelper.ResolvePartUri(new Uri("a.xml", UriKind.Relative), new Uri("c.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.relative", () => PackUriHelper.GetRelativeUri(new Uri("/a/b.xml", UriKind.Relative), new Uri("/a/c/d.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.relative.up", () => PackUriHelper.GetRelativeUri(new Uri("/a/b/c.xml", UriKind.Relative), new Uri("/d.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.relative.same", () => PackUriHelper.GetRelativeUri(new Uri("/a/b.xml", UriKind.Relative), new Uri("/a/b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.uri", () => PackUriHelper.GetRelationshipPartUri(new Uri("/a/b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.uri.root", () => PackUriHelper.GetRelationshipPartUri(new Uri("/", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.uri.rels", () => PackUriHelper.GetRelationshipPartUri(new Uri("/_rels/a.rels", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.source", () => PackUriHelper.GetSourcePartUriFromRelationshipPartUri(new Uri("/a/_rels/b.xml.rels", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.source.root", () => PackUriHelper.GetSourcePartUriFromRelationshipPartUri(new Uri("/_rels/.rels", UriKind.Relative)).ToString());
        Case("pkg.part.pack.rels.source.bad", () => PackUriHelper.GetSourcePartUriFromRelationshipPartUri(new Uri("/a/b.xml", UriKind.Relative)).ToString());
        Case("pkg.part.pack.isrels", () => PackUriHelper.IsRelationshipPartUri(new Uri("/a/_rels/b.xml.rels", UriKind.Relative)) + "|" + PackUriHelper.IsRelationshipPartUri(new Uri("/a/_rels/b.xml", UriKind.Relative)) + "|" + PackUriHelper.IsRelationshipPartUri(new Uri("/A/_RELS/b.XML.RELS", UriKind.Relative)));
        Case("pkg.part.pack.compare", () => PackUriHelper.ComparePartUri(new Uri("/a", UriKind.Relative), new Uri("/A", UriKind.Relative)) + "|" + PackUriHelper.ComparePartUri(new Uri("/a", UriKind.Relative), new Uri("/b", UriKind.Relative)) + "|" + PackUriHelper.ComparePartUri(new Uri("/b", UriKind.Relative), new Uri("/a", UriKind.Relative)));
        Case("pkg.part.pack.comparepack", () => PackUriHelper.ComparePackUri(new Uri("pack://application:,,,/a"), new Uri("pack://application:,,,/A")));
        Case("pkg.part.pack.comparepack.diff", () => PackUriHelper.ComparePackUri(new Uri("pack://application:,,,/a"), new Uri("pack://siteoforigin:,,,/a")));
        Case("pkg.part.pack.valid", () => { var l = new List<string>(); foreach (var u in new[] { "/a", "/a.b", "a", "/a/", "/a//b", "/", "/a/../b", "/a%2Fb", "/a%2fb", "/a%41", "/a%7Eb", "/a b", "/\u0105", "/a\\b", "/a?b", "/a:b", "/a;b", "/a,b", "/a=b", "/a@b" }) { try { PackUriHelper.CreatePartUri(new Uri(u, UriKind.Relative)); l.Add("ok"); } catch (Exception e) { l.Add(e.GetType().Name); } } return J(l); });
        Case("pkg.open.read.invalid", () => { var m = new MemoryStream(new byte[] { 1, 2, 3 }); Package.Open(m, FileMode.Open, FileAccess.Read); });
        Case("pkg.open.read.empty", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetParts().Count(); });
        Case("pkg.open.read.zip.nocontenttypes", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { z.CreateEntry("a.txt"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetParts().Count(); });
        Case("pkg.open.read.zip.contenttypes", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); return string.Join(",", p.GetParts().Select(x => x.Uri + ":" + x.ContentType + ":" + x.CompressionOption).OrderBy(x => x).ToArray()); });
        Case("pkg.open.read.write", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); p.CreatePart(new Uri("/z", UriKind.Relative), "a/b"); });
        Case("pkg.open.read.delete", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); p.DeletePart(new Uri("/a.txt", UriKind.Relative)); });
        Case("pkg.open.read.stream.write", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); var s = p.GetPart(new Uri("/a.txt", UriKind.Relative)).GetStream(FileMode.Open, FileAccess.ReadWrite); return s.CanWrite; });
        Case("pkg.open.read.stream.content", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); var s = p.GetPart(new Uri("/a.txt", UriKind.Relative)).GetStream(); var b = new byte[10]; var n = s.Read(b, 0, 10); return n + "|" + Hex(b.Take(n).ToArray()); });
        Case("pkg.open.read.rels", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); return string.Join(",", p.GetRelationships().Select(r => r.Id + ":" + r.TargetUri + ":" + r.TargetMode + ":" + r.RelationshipType).ToArray()); });
        Case("pkg.open.read.flush", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); p.Flush(); return "ok"; });
        Case("pkg.open.read.close.use", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); p.Close(); return p.GetParts().Count(); });
        Case("pkg.open.read.close.twice", () => { var p = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); p.Close(); p.Close(); });
        Case("pkg.open.read.dispose.stream", () => { var m = MakePkg(); var p = Package.Open(m, FileMode.Open, FileAccess.Read); p.Close(); return m.CanRead; });
        Case("pkg.open.stream.access.mismatch", () => { var m = new MemoryStream(MakePkg().ToArray(), false); Package.Open(m, FileMode.Open, FileAccess.ReadWrite); });
        Case("pkg.open.mode.create.read", () => { Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Read); });
        Case("pkg.open.mode.append", () => { Package.Open(new MemoryStream(), FileMode.Append, FileAccess.ReadWrite); });
        Case("pkg.open.mode.truncate", () => { Package.Open(new MemoryStream(), FileMode.Truncate, FileAccess.ReadWrite); });
        Case("pkg.open.mode.createnew", () => { var p = Package.Open(new MemoryStream(), FileMode.CreateNew, FileAccess.ReadWrite); return p.GetParts().Count(); });
        Case("pkg.open.mode.openorcreate", () => { var p = Package.Open(new MemoryStream(), FileMode.OpenOrCreate, FileAccess.ReadWrite); return p.GetParts().Count(); });
        Case("pkg.open.writeonly", () => { var p = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Write); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return p.FileOpenAccess; });
        Case("pkg.open.writeonly.getparts", () => { var p = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Write); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return p.GetParts().Count(); });
        Case("pkg.open.writeonly.getpart", () => { var p = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Write); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return p.GetPart(new Uri("/a", UriKind.Relative)).Uri; });
        Case("pkg.open.writeonly.stream.read", () => { var p = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Write); var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return part.GetStream().CanRead; });
        Case("pkg.open.writeonly.exists", () => { var p = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.Write); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return p.PartExists(new Uri("/a", UriKind.Relative)); });
        Case("pkg.open.stream.null", () => Package.Open((Stream)null));
        Case("pkg.open.path.null", () => Package.Open((string)null));
        Case("pkg.open.path.missing", () => Package.Open(Path.Combine(Path.GetTempPath(), "nonexist_" + Guid.NewGuid() + ".zip")));
        Case("pkg.open.path.invalid", () => { var f = Path.GetTempFileName(); try { File.WriteAllText(f, "not a zip"); Package.Open(f, FileMode.Open, FileAccess.Read); } finally { File.Delete(f); } });
        Case("pkg.open.path.roundtrip", () => { var f = Path.GetTempFileName(); try { using (var p = Package.Open(f, FileMode.Create)) { var part = p.CreatePart(new Uri("/a.txt", UriKind.Relative), "text/plain"); using (var w = new StreamWriter(part.GetStream())) w.Write("hello"); } using (var p = Package.Open(f, FileMode.Open, FileAccess.Read)) { var part = p.GetPart(new Uri("/a.txt", UriKind.Relative)); using (var r = new StreamReader(part.GetStream())) return r.ReadToEnd() + "|" + p.FileOpenAccess + "|" + p.GetType().Name; } } finally { File.Delete(f); } });
        Case("pkg.open.path.sharing", () => { var f = Path.GetTempFileName(); try { using (var p = Package.Open(f, FileMode.Create)) { try { Package.Open(f, FileMode.Open, FileAccess.Read, FileShare.None); } catch (Exception e) { return e.GetType().Name; } } return "none"; } finally { File.Delete(f); } });
        Case("pkg.open.path.default.share", () => { var f = Path.GetTempFileName(); try { using (var p = Package.Open(f, FileMode.Create)) { try { Package.Open(f, FileMode.Open, FileAccess.Read); } catch (Exception e) { return e.GetType().Name; } } return "none"; } finally { File.Delete(f); } });
        Case("pkg.properties", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Title = "T"; pr.Creator = "C"; pr.Created = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc); pr.Keywords = "k"; pr.Language = "pl"; pr.Revision = "2"; pr.Category = "cat"; } return Zip(m.ToArray()) + "|" + ZipEntryText(m.ToArray(), "package/services/metadata/core-properties/" + FirstProps(m.ToArray())); });
        Case("pkg.properties.defaults", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; return (pr.Title == null) + "|" + (pr.Created == null) + "|" + (pr.Modified == null) + "|" + (pr.Creator == null) + "|" + p.GetParts().Count(); } });
        Case("pkg.properties.created.local", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Created = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Local); return pr.Created.Value.Kind + "|" + pr.Created.Value.Hour; } });
        Case("pkg.properties.created.unspecified", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Created = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Unspecified); return pr.Created.Value.Kind + "|" + pr.Created.Value.Hour; } });
        Case("pkg.properties.created.ms", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Created = new DateTime(2020, 1, 2, 3, 4, 5, 678, DateTimeKind.Utc); return pr.Created.Value.Millisecond; } });
        Case("pkg.properties.created.ms.file", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Created = new DateTime(2020, 1, 2, 3, 4, 5, 678, DateTimeKind.Utc); } var t = ZipEntryText(m.ToArray(), "package/services/metadata/core-properties/" + FirstProps(m.ToArray())); return t; });
        Case("pkg.properties.null.clear", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.Title = "x"; pr.Title = null; return (pr.Title == null) + "|" + p.GetParts().Count(); } });
        Case("pkg.properties.readonly", () => { var pk = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); pk.PackageProperties.Title = "x"; });
        Case("pkg.properties.read", () => { var pk = Package.Open(MakePkg(), FileMode.Open, FileAccess.Read); return pk.PackageProperties.Title; });
        Case("pkg.properties.contentstatus", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var pr = p.PackageProperties; pr.ContentStatus = "s"; pr.ContentType = "ct"; pr.Description = "d"; pr.Identifier = "i"; pr.LastModifiedBy = "l"; pr.Subject = "su"; pr.Version = "v"; pr.LastPrinted = new DateTime(2021, 5, 6, 7, 8, 9, DateTimeKind.Utc); pr.Modified = new DateTime(2021, 5, 6, 7, 8, 9, DateTimeKind.Utc); } return ZipEntryText(m.ToArray(), "package/services/metadata/core-properties/" + FirstProps(m.ToArray())); });
        Case("pkg.properties.contentxml.parse", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"psmdcp\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"props.psmdcp\"/></Relationships>"); WriteEntry(z, "props.psmdcp", "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><dc:title>Hello</dc:title><dcterms:created xsi:type=\"dcterms:W3CDTF\">2020-02-03T04:05:06Z</dcterms:created></cp:coreProperties>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.PackageProperties.Title + "|" + p.PackageProperties.Created + "|" + p.PackageProperties.Created.Value.Kind; });
        Case("pkg.zip.contenttypes.bad", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<bad"); } m.Position = 0; Package.Open(m, FileMode.Open, FileAccess.Read); });
        Case("pkg.zip.contenttypes.dupe", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"a\" ContentType=\"a/b\"/><Default Extension=\"a\" ContentType=\"a/c\"/></Types>"); } m.Position = 0; Package.Open(m, FileMode.Open, FileAccess.Read); });
        Case("pkg.zip.contenttypes.ns", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://wrong\"><Default Extension=\"a\" ContentType=\"a/b\"/></Types>"); } m.Position = 0; Package.Open(m, FileMode.Open, FileAccess.Read); });
        Case("pkg.zip.contenttypes.nopart", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>"); WriteEntry(z, "a.txt", "x"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetParts().Count(); });
        Case("pkg.zip.contenttypes.noparts.list", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>"); WriteEntry(z, "a.txt", "x"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); try { return p.GetParts().Count(); } catch (Exception e) { return e.GetType().Name; } });
        Case("pkg.zip.badpartname", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"txt\" ContentType=\"a/b\"/></Types>"); WriteEntry(z, "a b/c..txt", "x"); WriteEntry(z, "d/", ""); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); try { return string.Join(",", p.GetParts().Select(x => x.Uri.ToString()).ToArray()); } catch (Exception e) { return e.GetType().Name + "|" + e.Message; } });
        Case("pkg.zip.case.contenttype", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"TXT\" ContentType=\"a/b\"/><Override PartName=\"/X.bin\" ContentType=\"c/d\"/></Types>"); WriteEntry(z, "a.txt", "x"); WriteEntry(z, "x.BIN", "x"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return string.Join(",", p.GetParts().Select(x => x.Uri + ":" + x.ContentType).OrderBy(x => x).ToArray()); });
        Case("pkg.zip.empty.contenttype", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"txt\" ContentType=\"\"/></Types>"); WriteEntry(z, "a.txt", "x"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return string.Join(",", p.GetParts().Select(x => x.Uri + ":" + x.ContentType).ToArray()); });
        Case("pkg.zip.rels.bad", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Target=\"a\"/></Relationships>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetRelationships().Count(); });
        Case("pkg.zip.rels.dupid", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"http://t/a\" Target=\"a\"/><Relationship Id=\"r1\" Type=\"http://t/a\" Target=\"b\"/></Relationships>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetRelationships().Count(); });
        Case("pkg.zip.rels.badmode", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"http://t/a\" Target=\"a\" TargetMode=\"Bogus\"/></Relationships>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetRelationships().Count(); });
        Case("pkg.zip.rels.unknownattr", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"http://t/a\" Target=\"a\" Foo=\"x\"/></Relationships>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return p.GetRelationships().Count(); });
        Case("pkg.zip.rels.target.uri", () => { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) { WriteEntry(z, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/></Types>"); WriteEntry(z, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"http://t/a\" Target=\"a b/c d.txt\"/><Relationship Id=\"r2\" Type=\"http://t/a\" Target=\"http://x/y z\" TargetMode=\"External\"/><Relationship Id=\"r3\" Type=\"http://t/a\" Target=\"a%20b\"/></Relationships>"); } m.Position = 0; var p = Package.Open(m, FileMode.Open, FileAccess.Read); return string.Join(",", p.GetRelationships().Select(r => r.TargetUri.OriginalString + ":" + r.TargetUri.IsAbsoluteUri).ToArray()); });
        Case("pkg.zippackage.parts.order", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { foreach (var n in new[] { "/c", "/a", "/b" }) p.CreatePart(new Uri(n, UriKind.Relative), "a/b"); return string.Join(",", p.GetParts().Select(x => x.Uri.ToString()).ToArray()); } });
        Case("pkg.zippackage.parts.order.reopen", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { foreach (var n in new[] { "/c", "/a", "/b" }) p.CreatePart(new Uri(n, UriKind.Relative), "a/b"); } var b = m.ToArray(); using (var p = Package.Open(new MemoryStream(b), FileMode.Open, FileAccess.Read)) return string.Join(",", p.GetParts().Select(x => x.Uri.ToString()).ToArray()); });
        Case("pkg.zippackage.timestamps", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c", UriKind.Relative), "a/b"); using (var s = part.GetStream()) s.WriteByte(1); } using (var z = new System.IO.Compression.ZipArchive(new MemoryStream(m.ToArray()))) return string.Join(",", z.Entries.Select(e => e.FullName + ":" + e.LastWriteTime.Year.ToString().Length + ":" + e.Length).ToArray()); });
        Case("pkg.zippackage.versionneeded", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c", UriKind.Relative), "a/b"); using (var s = part.GetStream()) s.WriteByte(1); } var b = m.ToArray(); return b[4] + "," + b[5] + "," + b[6] + "," + b[7] + "," + b[8] + "," + b[9]; });
        Case("pkg.zippackage.localheader", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c", UriKind.Relative), "a/b"); using (var s = part.GetStream()) s.WriteByte(1); } var b = m.ToArray(); return Hex(b.Take(30).ToArray()); });
        Case("pkg.zippackage.size", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c.txt", UriKind.Relative), "text/plain"); using (var s = part.GetStream()) s.Write(Encoding.ASCII.GetBytes(new string('a', 5000)), 0, 5000); } return m.Length; });
        Case("pkg.zippackage.size.nocompress", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c.txt", UriKind.Relative), "text/plain", CompressionOption.NotCompressed); using (var s = part.GetStream()) s.Write(Encoding.ASCII.GetBytes(new string('a', 5000)), 0, 5000); } return m.Length; });
        Case("pkg.zippackage.bytes", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/c.txt", UriKind.Relative), "text/plain"); using (var s = part.GetStream()) s.Write(Encoding.ASCII.GetBytes("hello hello hello"), 0, 17); } var b = m.ToArray(); return b.Length + "|" + Hex(b.Take(120).ToArray()); });
        Case("pkg.zippackage.bytes.contenttypes", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/c.txt", UriKind.Relative), "text/plain"); } var b = m.ToArray(); return b.Length + "|" + Hex(b); });
        Case("pkg.zippackage.append", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var m2 = new MemoryStream(); m2.Write(m.ToArray(), 0, (int)m.Length); m2.Position = 0; using (var p = Package.Open(m2, FileMode.Open, FileAccess.ReadWrite)) { p.CreatePart(new Uri("/b", UriKind.Relative), "a/b"); } return Zip(m2.ToArray()); });
        Case("pkg.zippackage.flush", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); var before = m.Length; p.Flush(); var after = m.Length; p.Close(); return before + "|" + after + "|" + m.Length; });
        Case("pkg.zippackage.close.stream", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite); p.Close(); return m.CanWrite; });
        Case("pkg.zippackage.close.use.part", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite); var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); p.Close(); return part.ContentType; });
        Case("pkg.zippackage.close.use.part.stream", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite); var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); p.Close(); return part.GetStream().Length; });
        Case("pkg.zippackage.close.use.create", () => { var m = new MemoryStream(); var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite); p.Close(); p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); });
        Case("pkg.zippackage.partmeta", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return part.GetType().Name + "|" + p.GetType().Name + "|" + part.Package.Equals(p); } });
        Case("pkg.zippackage.empty.part", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); return Zip(m.ToArray()); });
        Case("pkg.zippackage.largefile", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a", UriKind.Relative), "a/b"); using (var s = part.GetStream()) { var buf = new byte[100000]; for (int i = 0; i < 30; i++) s.Write(buf, 0, buf.Length); } } return Zip(m.ToArray()); });
        Case("pkg.zippackage.unicode.content", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var part = p.CreatePart(new Uri("/a.xml", UriKind.Relative), "application/xml"); using (var w = new StreamWriter(part.GetStream(), new UTF8Encoding(false))) w.Write("\u0105"); } return Zip(m.ToArray()); });
        Case("pkg.zippackage.signature", () => { var m = new MemoryStream(); using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) { var ds = new PackageDigitalSignatureManager(p); return ds.IsSigned + "|" + ds.Signatures.Count + "|" + ds.HashAlgorithm + "|" + ds.SignatureOrigin + "|" + ds.TransformMapping.Count; } });
        Case("pkg.zippackage.signature.origin", () => PackageDigitalSignatureManager.DefaultHashAlgorithm + "|" + PackageDigitalSignatureManager.SignatureOriginRelationshipType);

        Case("claims.identity", () => { var i = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "bob"), new Claim(ClaimTypes.Role, "admin") }, "auth"); return i.IsAuthenticated + "|" + i.Name + "|" + i.AuthenticationType + "|" + i.NameClaimType + "|" + i.RoleClaimType + "|" + i.Claims.Count(); });
        Case("claims.identity.anon", () => { var i = new ClaimsIdentity(); return i.IsAuthenticated + "|" + (i.Name == null) + "|" + (i.AuthenticationType == null) + "|" + i.Claims.Count(); });
        Case("claims.identity.authtype.empty", () => { var i = new ClaimsIdentity(new Claim[0], ""); return i.IsAuthenticated + "|" + i.AuthenticationType.Length; });
        Case("claims.claim.defaults", () => { var c = new Claim("t", "v"); return c.Type + "|" + c.Value + "|" + c.ValueType + "|" + c.Issuer + "|" + c.OriginalIssuer + "|" + c.Properties.Count + "|" + (c.Subject == null); });
        Case("claims.claim.tostring", () => new Claim("t", "v").ToString());
        Case("claims.claim.tostring.issuer", () => new Claim("t", "v", ClaimValueTypes.String, "iss").ToString());
        Case("claims.claim.tostring.int", () => new Claim("t", "1", ClaimValueTypes.Integer).ToString());
        Case("claims.claim.null.type", () => new Claim(null, "v"));
        Case("claims.claim.null.value", () => new Claim("t", null));
        Case("claims.claim.empty", () => new Claim("", "").Type.Length);
        Case("claims.claim.clone", () => { var c = new Claim("t", "v", "vt", "i", "o"); var d = c.Clone(); return d.Type + d.Value + d.ValueType + d.Issuer + d.OriginalIssuer + ReferenceEquals(c, d); });
        Case("claims.claim.clone.identity", () => { var i = new ClaimsIdentity(); var c = new Claim("t", "v"); var d = c.Clone(i); return ReferenceEquals(d.Subject, i); });
        Case("claims.claim.props", () => { var c = new Claim("t", "v"); c.Properties["a"] = "b"; return c.Properties.Count + "|" + c.Properties.GetType().Name; });
        Case("claims.claim.serialize", () => { var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var m = new MemoryStream(); f.Serialize(m, new Claim("t", "v")); m.Position = 0; var c = (Claim)f.Deserialize(m); return c.Type + c.Value; });
        Case("claims.claim.writeto", () => { var m = new MemoryStream(); using (var w = new BinaryWriter(m)) new Claim("t", "v").WriteTo(w); return m.Length + "|" + Hex(m.ToArray()); });
        Case("claims.claim.writeto.full", () => { var m = new MemoryStream(); using (var w = new BinaryWriter(m)) new Claim("t", "v", "vt", "i", "o").WriteTo(w); return m.Length + "|" + Hex(m.ToArray()); });
        Case("claims.claim.readfrom", () => { var m = new MemoryStream(); using (var w = new BinaryWriter(m, Encoding.UTF8, true)) new Claim("t", "v").WriteTo(w); m.Position = 0; var c = new Claim(new BinaryReader(m)); return c.Type + c.Value + c.ValueType + c.Issuer; });
        Case("claims.identity.writeto", () => { var m = new MemoryStream(); using (var w = new BinaryWriter(m)) new ClaimsIdentity(new[] { new Claim("t", "v") }, "a").WriteTo(w); return m.Length + "|" + Hex(m.ToArray()); });
        Case("claims.identity.name.multi", () => { var i = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "a"), new Claim(ClaimTypes.Name, "b") }); return i.Name; });
        Case("claims.identity.name.custom", () => { var i = new ClaimsIdentity(new[] { new Claim("n", "a"), new Claim(ClaimTypes.Name, "b") }, "x", "n", "r"); return i.Name + "|" + i.NameClaimType + "|" + i.RoleClaimType; });
        Case("claims.identity.name.null.type", () => new ClaimsIdentity(new Claim[0], "x", null, null).NameClaimType + "|" + new ClaimsIdentity(new Claim[0], "x", null, null).RoleClaimType);
        Case("claims.identity.addclaim", () => { var i = new ClaimsIdentity(); var c = new Claim("t", "v"); i.AddClaim(c); return ReferenceEquals(c.Subject, i) + "|" + i.Claims.Count(); });
        Case("claims.identity.addclaim.other", () => { var i = new ClaimsIdentity(); var j = new ClaimsIdentity(); var c = new Claim("t", "v", "s", "i", "o", j); i.AddClaim(c); return ReferenceEquals(c.Subject, i) + "|" + i.Claims.First().Subject.Equals(j) + "|" + ReferenceEquals(i.Claims.First(), c); });
        Case("claims.identity.addclaim.null", () => new ClaimsIdentity().AddClaim(null));
        Case("claims.identity.removeclaim", () => { var i = new ClaimsIdentity(); var c = new Claim("t", "v"); i.AddClaim(c); i.RemoveClaim(c); return i.Claims.Count(); });
        Case("claims.identity.removeclaim.missing", () => new ClaimsIdentity().RemoveClaim(new Claim("t", "v")));
        Case("claims.identity.tryremove", () => { var i = new ClaimsIdentity(); return i.TryRemoveClaim(new Claim("t", "v")); });
        Case("claims.identity.find", () => { var i = new ClaimsIdentity(new[] { new Claim("a", "1"), new Claim("a", "2"), new Claim("b", "3") }); return i.FindAll("a").Count() + "|" + i.FindFirst("a").Value + "|" + i.HasClaim("a", "2") + "|" + (i.FindFirst("zz") == null) + "|" + i.FindAll(c => c.Value != "1").Count(); });
        Case("claims.identity.find.case", () => { var i = new ClaimsIdentity(new[] { new Claim("a", "1") }); return i.HasClaim("A", "1") + "|" + i.HasClaim("a", "1"); });
        Case("claims.identity.find.null", () => new ClaimsIdentity().FindAll((string)null));
        Case("claims.identity.find.predicate.null", () => new ClaimsIdentity().FindAll((Predicate<Claim>)null));
        Case("claims.identity.clone", () => { var i = new ClaimsIdentity(new[] { new Claim("a", "1") }, "x") { Label = "L" }; i.BootstrapContext = "boot"; var j = i.Clone(); return j.Label + "|" + j.BootstrapContext + "|" + j.AuthenticationType + "|" + j.Claims.Count() + "|" + ReferenceEquals(j.Claims.First(), i.Claims.First()); });
        Case("claims.identity.actor", () => { var i = new ClaimsIdentity(); i.Actor = i; return "ok"; });
        Case("claims.identity.actor.chain", () => { var i = new ClaimsIdentity(); var j = new ClaimsIdentity(); j.Actor = i; i.Actor = j; return "ok"; });
        Case("claims.identity.actor.clone.circular", () => { var i = new ClaimsIdentity(); var j = new ClaimsIdentity { Actor = i }; return j.Clone().Actor != null; });
        Case("claims.identity.tostring", () => new ClaimsIdentity().ToString());
        Case("claims.identity.name.iprincipal", () => { var i = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "a") }, "x"); return ((System.Security.Principal.IIdentity)i).Name; });
        Case("claims.principal", () => { var p = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "bob"), new Claim(ClaimTypes.Role, "admin") }, "x")); return p.IsInRole("admin") + "|" + p.IsInRole("ADMIN") + "|" + p.Identity.Name + "|" + p.Identities.Count() + "|" + p.Claims.Count() + "|" + p.HasClaim(ClaimTypes.Role, "admin"); });
        Case("claims.principal.empty", () => { var p = new ClaimsPrincipal(); return (p.Identity == null) + "|" + p.Identities.Count() + "|" + p.IsInRole("x"); });
        Case("claims.principal.current", () => { var p = ClaimsPrincipal.Current; return p == null ? "null" : p.GetType().Name + "|" + p.Identity.GetType().Name + "|" + p.Identity.IsAuthenticated; });
        Case("claims.principal.current.thread", () => { var p = Thread.CurrentPrincipal; return p == null ? "null" : p.GetType().Name + "|" + p.Identity.GetType().Name; });
        Case("claims.principal.current.thread.set", () => { var o = Thread.CurrentPrincipal; Thread.CurrentPrincipal = new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("g"), new[] { "r" }); var p = ClaimsPrincipal.Current; var r = p.GetType().Name + "|" + p.Identity.Name + "|" + p.IsInRole("r") + "|" + p.Claims.Count(); Thread.CurrentPrincipal = o; return r; });
        Case("claims.principal.generic.claims", () => { var g = new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("g", "t"), new[] { "r1", "r2" }); var c = new ClaimsPrincipal(g); return c.Identity.GetType().Name + "|" + c.Claims.Count() + "|" + string.Join(",", c.Claims.Select(x => x.Type.Substring(x.Type.LastIndexOf('/') + 1) + "=" + x.Value + "@" + x.Issuer).ToArray()); });
        Case("claims.principal.windows.claims", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); var c = new ClaimsPrincipal(w); var t = c.Claims.Select(x => x.Type.Substring(x.Type.LastIndexOf('/') + 1)).Distinct().OrderBy(x => x).ToArray(); return string.Join(",", t) + "|" + c.Identity.IsAuthenticated + "|" + (c.Identity.Name == w.Name); });
        Case("claims.principal.windows.type", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.GetType().Name + "|" + w.AuthenticationType + "|" + w.NameClaimType + "|" + w.RoleClaimType + "|" + w.IsAnonymous + "|" + w.IsGuest + "|" + w.IsSystem + "|" + w.IsAuthenticated + "|" + w.ImpersonationLevel; });
        Case("claims.principal.windows.claims.count", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.Claims.Count() > 3; });
        Case("claims.principal.windows.claims.types", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return string.Join(",", w.UserClaims.Select(x => x.Type).Distinct().OrderBy(x => x).ToArray()) + "|" + string.Join(",", w.DeviceClaims.Select(x => x.Type).Distinct().OrderBy(x => x).ToArray()); });
        Case("claims.principal.windows.claims.valuetype", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return string.Join(",", w.Claims.Select(x => x.ValueType).Distinct().OrderBy(x => x).ToArray()); });
        Case("claims.principal.windows.claims.issuer", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return string.Join(",", w.Claims.Select(x => x.Issuer + "/" + x.OriginalIssuer).Distinct().ToArray()); });
        Case("claims.principal.windows.claims.deny", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.Claims.Count(x => x.Type.EndsWith("denyonlysid")); });
        Case("claims.principal.windows.claims.props", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return string.Join(",", w.Claims.SelectMany(x => x.Properties.Keys).Distinct().OrderBy(x => x).ToArray()); });
        Case("claims.principal.windows.claims.sid", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.Claims.First(x => x.Type == ClaimTypes.PrimarySid).Value == w.User.Value; });
        Case("claims.principal.windows.claims.groupsid", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.Claims.Where(x => x.Type == ClaimTypes.GroupSid).Select(x => x.Value).OrderBy(x => x).Take(3).Aggregate("", (a, b) => a + b + ";"); });
        Case("claims.principal.windows.isinrole", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); var p = new ClaimsPrincipal(w); return p.IsInRole("BUILTIN\\Users") + "|" + p.IsInRole("builtin\\users"); });
        Case("claims.principal.windows.isinrole.wp", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); var p = new System.Security.Principal.WindowsPrincipal(w); return p.IsInRole("BUILTIN\\Users") + "|" + p.IsInRole(System.Security.Principal.WindowsBuiltInRole.User) + "|" + p.IsInRole("Users") + "|" + p.IsInRole(545); });
        Case("claims.principal.windows.isinrole.unknown", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.IsInRole("NOSUCHDOMAIN\\nosuchgroup"); });
        Case("claims.principal.windows.isinrole.bad", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.IsInRole((string)null); });
        Case("claims.principal.windows.isinrole.empty", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.IsInRole(""); });
        Case("claims.principal.windows.token", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); return w.Token != IntPtr.Zero && w.AccessToken != null && w.Groups.Count > 0 && w.Owner != null && w.User != null; });
        Case("claims.principal.windows.anon", () => { var w = System.Security.Principal.WindowsIdentity.GetAnonymous(); return w.Name.Length + "|" + w.IsAnonymous + "|" + w.IsAuthenticated + "|" + w.AuthenticationType.Length + "|" + w.Claims.Count(); });
        Case("claims.principal.windows.anon.name", () => System.Security.Principal.WindowsIdentity.GetAnonymous().Name);
        Case("claims.principal.windows.anon.token", () => { var w = System.Security.Principal.WindowsIdentity.GetAnonymous(); return w.Token != IntPtr.Zero; });
        Case("claims.principal.windows.anon.user", () => System.Security.Principal.WindowsIdentity.GetAnonymous().User);
        Case("claims.principal.windows.anon.groups", () => System.Security.Principal.WindowsIdentity.GetAnonymous().Groups.Count);
        Case("claims.principal.windows.current.impersonate", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); using (var ctx = w.Impersonate()) { return System.Security.Principal.WindowsIdentity.GetCurrent().Name == w.Name; } });
        Case("claims.principal.windows.current.ifimpersonating", () => System.Security.Principal.WindowsIdentity.GetCurrent(true) == null ? "null" : "ok");
        Case("claims.principal.windows.current.tokenaccess", () => System.Security.Principal.WindowsIdentity.GetCurrent(System.Security.Principal.TokenAccessLevels.Query).Name.Length > 0);
        Case("claims.principal.windows.current.tokenaccess.all", () => System.Security.Principal.WindowsIdentity.GetCurrent(System.Security.Principal.TokenAccessLevels.AllAccess).Name.Length > 0);
        Case("claims.principal.windows.dispose", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.Name.Length > 0; });
        Case("claims.principal.windows.dispose.claims", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.Claims.Count() > 0; });
        Case("claims.principal.windows.dispose.token", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.Token != IntPtr.Zero; });
        Case("claims.principal.windows.dispose.user", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.User; });
        Case("claims.principal.windows.dispose.groups", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.Groups; });
        Case("claims.principal.windows.dispose.clone", () => { var w = System.Security.Principal.WindowsIdentity.GetCurrent(); w.Dispose(); return w.Clone(); });
        Case("claims.principal.windows.ctor.token.zero", () => new System.Security.Principal.WindowsIdentity(IntPtr.Zero));
        Case("claims.principal.windows.ctor.upn", () => new System.Security.Principal.WindowsIdentity("nosuchuser@nosuchdomain.invalid"));
        Case("claims.principal.windows.ctor.null", () => new System.Security.Principal.WindowsIdentity((string)null));
        Case("claims.principal.windows.ctor.empty", () => new System.Security.Principal.WindowsIdentity(""));
        Case("claims.principal.windows.ctor.bad", () => new System.Security.Principal.WindowsIdentity("x"));
        Case("claims.principal.windows.runasuser", () => System.Security.Principal.WindowsIdentity.RunImpersonated(System.Security.Principal.WindowsIdentity.GetCurrent().AccessToken, () => 5));
        Case("claims.principal.windows.principal.current", () => { var p = System.Security.Principal.WindowsPrincipal.Current; return p == null ? "null" : p.GetType().Name; });
        Case("claims.principal.windows.principal.claims", () => new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).Claims.Count() > 3);
        Case("claims.principal.windows.principal.identities", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.Identities.Count() + "|" + p.Identity.GetType().Name; });
        Case("claims.principal.windows.principal.hasclaim", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.HasClaim(ClaimTypes.PrimarySid, System.Security.Principal.WindowsIdentity.GetCurrent().User.Value); });
        Case("claims.principal.windows.principal.find", () => { var p = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()); return p.FindFirst(ClaimTypes.Name).Value == System.Security.Principal.WindowsIdentity.GetCurrent().Name; });
        Case("claims.principal.addidentity", () => { var p = new ClaimsPrincipal(); p.AddIdentity(new ClaimsIdentity(new[] { new Claim("a", "b") }, "x")); return p.Identities.Count() + "|" + (p.Identity != null); });
        Case("claims.principal.addidentity.null", () => new ClaimsPrincipal().AddIdentity(null));
        Case("claims.principal.ctor.null", () => new ClaimsPrincipal((System.Security.Principal.IPrincipal)null));
        Case("claims.principal.ctor.identity.null", () => new ClaimsPrincipal((System.Security.Principal.IIdentity)null));
        Case("claims.principal.ctor.ienumerable.null", () => new ClaimsPrincipal((IEnumerable<ClaimsIdentity>)null));
        Case("claims.principal.ctor.identities.nullelem", () => new ClaimsPrincipal(new ClaimsIdentity[] { null }));
        Case("claims.principal.selector", () => { var o = ClaimsPrincipal.ClaimsPrincipalSelector; var r = (o == null); return r; });
        Case("claims.principal.primaryselector", () => ClaimsPrincipal.PrimaryIdentitySelector == null);
        Case("claims.principal.primaryselector.multi", () => { var p = new ClaimsPrincipal(new[] { new ClaimsIdentity("a"), new ClaimsIdentity("b") }); return p.Identity.AuthenticationType; });
        Case("claims.principal.primaryselector.windows", () => { var p = new ClaimsPrincipal(new[] { new ClaimsIdentity("a"), (ClaimsIdentity)System.Security.Principal.WindowsIdentity.GetCurrent() }); return p.Identity.GetType().Name; });
        Case("claims.principal.clone", () => { var p = new ClaimsPrincipal(new ClaimsIdentity("a")); var c = p.Clone(); return c.Identities.Count() + "|" + ReferenceEquals(c.Identity, p.Identity); });
        Case("claims.principal.serialize", () => { var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var m = new MemoryStream(); f.Serialize(m, new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("t", "v") }, "a"))); m.Position = 0; var c = (ClaimsPrincipal)f.Deserialize(m); return c.Claims.Count() + "|" + c.Identity.AuthenticationType; });
        Case("claims.principal.serialize.size", () => { var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var m = new MemoryStream(); f.Serialize(m, new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("t", "v") }, "a"))); return m.Length; });
        Case("claims.principal.serialize.windows", () => { var f = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var m = new MemoryStream(); f.Serialize(m, new ClaimsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())); return m.Length > 0; });
        Case("claims.principal.writeto", () => { var m = new MemoryStream(); using (var w = new BinaryWriter(m)) new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("t", "v") }, "a")).WriteTo(w); return m.Length + "|" + Hex(m.ToArray()); });
        Case("claims.principal.generic", () => { var g = new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("g"), null); return g.IsInRole("x") + "|" + g.Identity.IsAuthenticated + "|" + g.Identity.AuthenticationType.Length; });
        Case("claims.principal.generic.name.null", () => new System.Security.Principal.GenericIdentity(null));
        Case("claims.principal.generic.type.null", () => new System.Security.Principal.GenericIdentity("a", null));
        Case("claims.principal.generic.identity.null", () => new System.Security.Principal.GenericPrincipal(null, null));
        Case("claims.principal.generic.isinrole.null", () => new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("a"), new[] { "x" }).IsInRole(null));
        Case("claims.principal.generic.roles.null.entry", () => new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("a"), new string[] { null }).IsInRole("x"));
        Case("claims.principal.generic.roles.case", () => new System.Security.Principal.GenericPrincipal(new System.Security.Principal.GenericIdentity("a"), new[] { "Abc" }).IsInRole("aBC"));
        Case("claims.principal.generic.identity.claims", () => new System.Security.Principal.GenericIdentity("a", "t").Claims.Select(x => x.Type.Substring(x.Type.LastIndexOf('/') + 1) + "=" + x.Value + "@" + x.Issuer + "@" + x.ValueType).First());
        Case("claims.principal.generic.identity.clone", () => new System.Security.Principal.GenericIdentity("a", "t").Clone().Name);
        Case("claims.principal.generic.identity.empty", () => new System.Security.Principal.GenericIdentity("").IsAuthenticated);
        Case("claims.principal.generic.identity.name.claimtype", () => new System.Security.Principal.GenericIdentity("a").NameClaimType + "|" + new System.Security.Principal.GenericIdentity("a").RoleClaimType);
        Case("claims.principal.generic.identity.name.claimcount", () => new System.Security.Principal.GenericIdentity("").Claims.Count());
        Case("claims.principal.generic.identity.sess", () => new System.Security.Principal.GenericIdentity("a").Label == null);
        Case("claims.types.constants", () => ClaimTypes.Name + "|" + ClaimTypes.Role + "|" + ClaimTypes.Email + "|" + ClaimTypes.Sid + "|" + ClaimTypes.PrimaryGroupSid + "|" + ClaimTypes.WindowsUserClaim + "|" + ClaimTypes.AuthenticationInstant + "|" + ClaimTypes.Upn + "|" + ClaimTypes.NameIdentifier);
        Case("claims.types.valuetypes", () => ClaimValueTypes.String + "|" + ClaimValueTypes.Integer + "|" + ClaimValueTypes.DateTime + "|" + ClaimValueTypes.Sid + "|" + ClaimValueTypes.Rsa + "|" + ClaimValueTypes.UpnName + "|" + ClaimValueTypes.DaytimeDuration + "|" + ClaimValueTypes.X500Name);
        Case("claims.types.count", () => typeof(ClaimTypes).GetFields().Length + "|" + typeof(ClaimValueTypes).GetFields().Length);
        Case("claims.types.issuer", () => ClaimsIdentity.DefaultIssuer + "|" + ClaimsIdentity.DefaultNameClaimType + "|" + ClaimsIdentity.DefaultRoleClaimType);
        Case("claims.manager", () => System.Security.Claims.ClaimsAuthorizationManager.Equals(null, null));
        Case("claims.manager.checkaccess", () => new ClaimsAuthorizationManager().CheckAccess(null));
        Case("claims.manager.checkaccess.ctx", () => new ClaimsAuthorizationManager().CheckAccess(new AuthorizationContext(new ClaimsPrincipal(), "r", "a")));
        Case("claims.manager.loadconfig", () => new ClaimsAuthorizationManager().LoadCustomConfiguration(null));
        Case("claims.authn.loadconfig", () => new ClaimsAuthenticationManager().LoadCustomConfiguration(null));
        Case("claims.authn.authenticate", () => { var p = new ClaimsPrincipal(); return ReferenceEquals(new ClaimsAuthenticationManager().Authenticate("r", p), p); });
        Case("claims.authn.authenticate.null", () => new ClaimsAuthenticationManager().Authenticate("r", null));
        Case("claims.authctx", () => { var c = new AuthorizationContext(new ClaimsPrincipal(), "r", "a"); return c.Resource.Count + "|" + c.Action.Count + "|" + c.Resource[0].Value + "|" + c.Resource[0].Type + "|" + c.Action[0].Type; });
        Case("claims.authctx.null", () => new AuthorizationContext(null, "r", "a"));
        Case("claims.authctx.null.res", () => new AuthorizationContext(new ClaimsPrincipal(), (string)null, "a"));
        Case("claims.authctx.null.act", () => new AuthorizationContext(new ClaimsPrincipal(), "r", (string)null));
        Case("claims.authctx.empty.res", () => new AuthorizationContext(new ClaimsPrincipal(), "", "a").Resource.Count);
        Case("claims.authctx.claimssets", () => new AuthorizationContext(new ClaimsPrincipal(), new System.Collections.ObjectModel.Collection<Claim>(), new System.Collections.ObjectModel.Collection<Claim>()).Action.Count);
        Case("claims.authctx.claimssets.null", () => new AuthorizationContext(new ClaimsPrincipal(), (System.Collections.ObjectModel.Collection<Claim>)null, new System.Collections.ObjectModel.Collection<Claim>()));
    }
    static string Zip(byte[] b) {
        using (var z = new System.IO.Compression.ZipArchive(new MemoryStream(b))) return string.Join(",", z.Entries.Select(e => e.FullName + ":" + e.Length).ToArray());
    }
    static string FirstProps(byte[] b) {
        using (var z = new System.IO.Compression.ZipArchive(new MemoryStream(b))) return z.Entries.First(e => e.FullName.EndsWith(".psmdcp")).Name;
    }
    static string ZipEntryText(byte[] b, string name) {
        using (var z = new System.IO.Compression.ZipArchive(new MemoryStream(b))) { var e = z.GetEntry(name); if (e == null) return "MISSING " + name; using (var r = new StreamReader(e.Open())) return r.ReadToEnd(); }
    }
    static void WriteEntry(System.IO.Compression.ZipArchive z, string name, string text) {
        var e = z.CreateEntry(name); using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(text);
    }
    static MemoryStream MakePkg() {
        var m = new MemoryStream();
        using (var p = Package.Open(m, FileMode.Create, FileAccess.ReadWrite)) {
            var part = p.CreatePart(new Uri("/a.txt", UriKind.Relative), "text/plain");
            using (var s = part.GetStream()) s.Write(new byte[] { 65, 66 }, 0, 2);
            p.CreatePart(new Uri("/dir/b.xml", UriKind.Relative), "application/xml", CompressionOption.NotCompressed);
            p.CreateRelationship(new Uri("/a.txt", UriKind.Relative), TargetMode.Internal, "http://x/rel", "rid1");
            p.PackageProperties.Title = "title";
        }
        return new MemoryStream(m.ToArray());
    }
    class Wrong : IAsyncResult {
        public object AsyncState { get { return null; } }
        public System.Threading.WaitHandle AsyncWaitHandle { get { return null; } }
        public bool CompletedSynchronously { get { return true; } }
        public bool IsCompleted { get { return true; } }
    }
    class Enl2 : IEnlistmentNotification {
        Transaction t; Enl inner;
        public Enl2(Transaction t, Enl inner) { this.t = t; this.inner = inner; }
        public void Prepare(PreparingEnlistment e) { t.EnlistVolatile(inner, EnlistmentOptions.None); e.Prepared(); }
        public void Commit(Enlistment e) { e.Done(); }
        public void Rollback(Enlistment e) { e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }
    class Enl3 : IEnlistmentNotification {
        Transaction t; public Enl3(Transaction t) { this.t = t; }
        public void Prepare(PreparingEnlistment e) { t.Rollback(); e.Prepared(); }
        public void Commit(Enlistment e) { e.Done(); }
        public void Rollback(Enlistment e) { e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }
    class Thrower : IEnlistmentNotification {
        public bool InCommit;
        public void Prepare(PreparingEnlistment e) { if (!InCommit) throw new ApplicationException("prep"); e.Prepared(); }
        public void Commit(Enlistment e) { throw new ApplicationException("comm"); }
        public void Rollback(Enlistment e) { e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }
    class Twice : IEnlistmentNotification {
        public void Prepare(PreparingEnlistment e) { e.Prepared(); e.Prepared(); }
        public void Commit(Enlistment e) { e.Done(); }
        public void Rollback(Enlistment e) { e.Done(); }
        public void InDoubt(Enlistment e) { e.Done(); }
    }
    class Prom : IPromotableSinglePhaseNotification {
        public List<string> Calls = new List<string>();
        public void Initialize() { Calls.Add("init"); }
        public void SinglePhaseCommit(SinglePhaseEnlistment e) { Calls.Add("commit"); e.Committed(); }
        public void Rollback(SinglePhaseEnlistment e) { Calls.Add("rollback"); e.Aborted(); }
        public byte[] Promote() { Calls.Add("promote"); return new byte[] { 1 }; }
    }
    class SignalMon : ChangeMonitor {
        string id = "sig"; public int DisposeCalls;
        public override string UniqueId { get { return id; } }
        public void Fire() { OnChanged(null); }
        public void CallInit() { InitializationComplete(); }
        protected override void Dispose(bool disposing) { DisposeCalls++; }
    }
}
