using System.Collections.Generic;
using System.Threading;

namespace System.Transactions
{
	sealed class EnlistmentRecord
	{
		public enum RecordState { Active, Prepared, ReadOnly, Finished }

		public readonly IEnlistmentNotification Notification;
		public readonly ISinglePhaseNotification SinglePhase;
		public readonly bool Durable;
		public RecordState State;

		public EnlistmentRecord (IEnlistmentNotification notification, bool durable)
		{
			Notification = notification;
			SinglePhase = notification as ISinglePhaseNotification;
			Durable = durable;
		}
	}

	sealed class InternalTransaction
	{
		enum Phase { Active, Phase0, Phase1, Committing, Done }

		static readonly Guid ProcessId = Guid.NewGuid ();
		static readonly Dictionary<Guid, WeakReference> promoted = new Dictionary<Guid, WeakReference> ();
		static long counter;

		readonly object sync = new object ();
		readonly List<EnlistmentRecord> phase0 = new List<EnlistmentRecord> ();
		readonly List<EnlistmentRecord> phase1 = new List<EnlistmentRecord> ();
		readonly List<EnlistmentRecord> durables = new List<EnlistmentRecord> ();
		readonly ManualResetEvent abortedSignal = new ManualResetEvent (false);
		readonly long id;

		public readonly IsolationLevel Level;
		public readonly DateTime CreationTime = new DateTime (DateTime.UtcNow.Ticks, DateTimeKind.Unspecified);
		public readonly TransactionInformation Information;
		public readonly int Hash;

		TransactionStatus status = TransactionStatus.Active;
		Phase phase = Phase.Active;
		Exception abortReason;
		Guid distributedId = Guid.Empty;
		int blockingDependents;
		int rollbackDependents;
		IPromotableSinglePhaseNotification promotable;
		Guid promoterType = Guid.Empty;
		bool promoting;
		byte [] promotedToken;
		Timer timer;
		TransactionCompletedEventHandler completed;
		bool completedRaised;

		public InternalTransaction (IsolationLevel level, TimeSpan timeout)
		{
			Level = level;
			id = Interlocked.Increment (ref counter);
			Hash = (int) id;
			Information = new TransactionInformation (this);
			if (timeout > TimeSpan.Zero)
				timer = new Timer (OnTimeout, null, timeout, System.Threading.Timeout.InfiniteTimeSpan);
		}

		public static Guid ProcessIdentifier { get { return ProcessId; } }

		public string LocalIdentifier { get { return ProcessId.ToString () + ":" + id; } }

		public TransactionStatus Status { get { lock (sync) return status; } }

		public bool CommitStarted { get { lock (sync) return phase != Phase.Active; } }

		public Guid DistributedIdentifier { get { lock (sync) return distributedId; } }

		public Guid PromoterType {
			get {
				lock (sync) {
					if (promotable != null)
						return promoterType;
					return distributedId != Guid.Empty ? TransactionInterop.PromoterTypeDtc : Guid.Empty;
				}
			}
		}

		void OnTimeout (object state)
		{
			try {
				Abort (new TimeoutException (SR.TraceTransactionTimeout), null);
			} catch (TransactionException) {
			}
		}

		public event TransactionCompletedEventHandler Completed {
			add {
				bool raiseNow;
				lock (sync) {
					raiseNow = completedRaised;
					if (!raiseNow)
						completed += value;
				}
				if (raiseNow)
					value (this, new TransactionEventArgs (new Transaction (this)));
			}
			remove {
				lock (sync)
					completed -= value;
			}
		}

		void RaiseCompleted ()
		{
			TransactionCompletedEventHandler handlers;
			lock (sync) {
				if (completedRaised)
					return;
				completedRaised = true;
				handlers = completed;
				completed = null;
				if (timer != null)
					timer.Dispose ();
			}
			if (handlers != null)
				handlers (this, new TransactionEventArgs (new Transaction (this)));
		}

		Exception InactiveException ()
		{
			if (status == TransactionStatus.Aborted)
				return TransactionException.CreateTransactionStateException (abortReason);
			return new InvalidOperationException (SR.TransactionAlreadyCompleted);
		}

		bool CanEnlist {
			get { return status == TransactionStatus.Active && (phase == Phase.Active || phase == Phase.Phase0); }
		}

		public void EnlistVolatile (IEnlistmentNotification notification, EnlistmentOptions options)
		{
			var record = new EnlistmentRecord (notification, false);
			lock (sync) {
				if (!CanEnlist)
					throw InactiveException ();
				if (options == EnlistmentOptions.EnlistDuringPrepareRequired)
					phase0.Add (record);
				else
					phase1.Add (record);
			}
		}

		public void EnlistDurable (Guid resourceManager, IEnlistmentNotification notification, EnlistmentOptions options)
		{
			var record = new EnlistmentRecord (notification, true);
			bool promote;
			lock (sync) {
				if (!CanEnlist)
					throw InactiveException ();
				promote = notification as ISinglePhaseNotification == null || durables.Count > 0 || promotable != null;
				durables.Add (record);
			}
			if (promote)
				Promote ();
		}

		public bool EnlistPromotable (IPromotableSinglePhaseNotification notification, Guid type)
		{
			lock (sync) {
				if (!CanEnlist)
					throw InactiveException ();
				if (promotable != null || durables.Count > 0)
					return false;
				promotable = notification;
				promoterType = type;
			}
			notification.Initialize ();
			return true;
		}

		public void SetDistributedIdentifier (IPromotableSinglePhaseNotification notification, Guid identifier)
		{
			lock (sync) {
				if (!promoting)
					throw TransactionException.CreateTransactionStateException (null);
				if (!ReferenceEquals (notification, promotable))
					throw new ArgumentException (SR.InvalidIPromotableSinglePhaseNotificationSpecified, "promotableNotification");
				distributedId = identifier;
			}
		}

		public void Promote ()
		{
			IPromotableSinglePhaseNotification pending;
			lock (sync) {
				if (distributedId != Guid.Empty)
					return;
				if (Level == IsolationLevel.Snapshot)
					throw new InvalidOperationException (SR.CannotPromoteSnapshot);
				pending = promotable;
				if (pending != null) {
					if (promoterType != TransactionInterop.PromoterTypeDtc)
						throw new TransactionPromotionException (string.Format (SR.PromoterTypeUnrecognized, ProcessId));
					promoting = true;
				}
			}
			byte [] token = null;
			try {
				if (pending != null)
					token = pending.Promote ();
			} finally {
				lock (sync)
					promoting = false;
			}
			lock (sync) {
				if (distributedId == Guid.Empty)
					distributedId = Guid.NewGuid ();
				promotedToken = token;
				lock (promoted)
					promoted [distributedId] = new WeakReference (this);
			}
			TransactionInterop.RaiseDistributedTransactionStarted (new Transaction (this));
		}

		public byte [] PromotedToken {
			get {
				lock (sync) {
					if (promotedToken == null && promotable == null)
						throw new NullReferenceException ();
				}
				Promote ();
				lock (sync)
					return promotedToken;
			}
		}

		public static InternalTransaction FindPromoted (Guid identifier)
		{
			lock (promoted) {
				WeakReference reference;
				if (promoted.TryGetValue (identifier, out reference))
					return reference.Target as InternalTransaction;
			}
			return null;
		}

		public void AddDependent (DependentCloneOption option)
		{
			lock (sync) {
				if (status == TransactionStatus.Aborted)
					throw new TransactionAbortedException (abortReason);
				if (status != TransactionStatus.Active || phase != Phase.Active)
					throw new InvalidOperationException (SR.TransactionAlreadyCompleted);
				if (option == DependentCloneOption.BlockCommitUntilComplete)
					blockingDependents++;
				else
					rollbackDependents++;
			}
		}

		public void DependentCompleted (DependentCloneOption option)
		{
			lock (sync) {
				if (option == DependentCloneOption.BlockCommitUntilComplete)
					blockingDependents--;
				else
					rollbackDependents--;
				Monitor.PulseAll (sync);
			}
		}

		public void Rollback (Exception reason)
		{
			lock (sync) {
				if (status == TransactionStatus.Aborted)
					return;
				if (status != TransactionStatus.Active || phase >= Phase.Committing)
					throw TransactionException.CreateTransactionStateException (null);
			}
			Abort (reason, null);
		}

		bool Abort (Exception reason, object aborter)
		{
			var toRollback = new List<EnlistmentRecord> ();
			IPromotableSinglePhaseNotification pending;
			lock (sync) {
				if (status != TransactionStatus.Active || phase >= Phase.Committing)
					return false;
				status = TransactionStatus.Aborted;
				abortReason = reason;
				foreach (var list in new [] { phase0, phase1, durables })
					foreach (var record in list)
						if (!ReferenceEquals (record, aborter) && record.State != EnlistmentRecord.RecordState.Finished && record.State != EnlistmentRecord.RecordState.ReadOnly)
							toRollback.Add (record);
				pending = ReferenceEquals (promotable, aborter) ? null : promotable;
				abortedSignal.Set ();
				Monitor.PulseAll (sync);
			}
			foreach (var record in toRollback) {
				record.State = EnlistmentRecord.RecordState.Finished;
				record.Notification.Rollback (new Enlistment ());
			}
			if (pending != null)
				pending.Rollback (new SinglePhaseEnlistment ());
			RaiseCompleted ();
			return true;
		}

		public void Commit ()
		{
			lock (sync) {
				if (status == TransactionStatus.Aborted)
					throw new TransactionAbortedException (abortReason);
				if (status != TransactionStatus.Active || phase != Phase.Active)
					throw new InvalidOperationException (SR.TransactionAlreadyCompleted);
				phase = Phase.Phase0;
				if (rollbackDependents > 0) {
					Monitor.Exit (sync);
					try {
						Abort (null, null);
					} finally {
						Monitor.Enter (sync);
					}
				}
				while (blockingDependents > 0 && status == TransactionStatus.Active)
					Monitor.Wait (sync);
			}
			ThrowIfAborted ();

			for (int i = 0; ; i++) {
				EnlistmentRecord record;
				lock (sync) {
					if (i >= phase0.Count)
						break;
					record = phase0 [i];
				}
				Prepare (record);
			}

			EnlistmentRecord single = null;
			EnlistmentRecord durableSingle = null;
			IPromotableSinglePhaseNotification pending;
			List<EnlistmentRecord> volatiles;
			List<EnlistmentRecord> twoPhaseDurables;
			lock (sync) {
				phase = Phase.Phase1;
				pending = promotable;
				volatiles = new List<EnlistmentRecord> (phase1);
				twoPhaseDurables = new List<EnlistmentRecord> (durables);
				if (phase0.Count == 0 && phase1.Count == 1 && durables.Count == 0 && pending == null && phase1 [0].SinglePhase != null)
					single = phase1 [0];
				if (durables.Count == 1 && durables [0].SinglePhase != null && distributedId == Guid.Empty) {
					durableSingle = durables [0];
					twoPhaseDurables.Clear ();
				}
			}

			bool inDoubt = false;
			if (single != null) {
				inDoubt = RunSinglePhase (single, single.SinglePhase.SinglePhaseCommit);
			} else {
				foreach (var record in volatiles)
					Prepare (record);
				foreach (var record in twoPhaseDurables)
					Prepare (record);
				if (durableSingle != null)
					inDoubt = RunSinglePhase (durableSingle, durableSingle.SinglePhase.SinglePhaseCommit);
				else if (pending != null)
					inDoubt = RunSinglePhase (pending, pending.SinglePhaseCommit);
			}

			var toCommit = new List<EnlistmentRecord> ();
			lock (sync) {
				phase = Phase.Committing;
				status = inDoubt ? TransactionStatus.InDoubt : TransactionStatus.Committed;
				foreach (var list in new [] { phase0, phase1, durables })
					foreach (var record in list)
						if (record.State == EnlistmentRecord.RecordState.Prepared)
							toCommit.Add (record);
			}
			try {
				foreach (var record in toCommit) {
					record.State = EnlistmentRecord.RecordState.Finished;
					if (inDoubt)
						record.Notification.InDoubt (new Enlistment ());
					else
						record.Notification.Commit (new Enlistment ());
				}
			} finally {
				lock (sync)
					phase = Phase.Done;
				RaiseCompleted ();
			}
			if (inDoubt)
				throw new TransactionInDoubtException ();
		}

		void ThrowIfAborted ()
		{
			lock (sync) {
				if (status == TransactionStatus.Aborted)
					throw new TransactionAbortedException (abortReason);
			}
		}

		void Prepare (EnlistmentRecord record)
		{
			var enlistment = new PreparingEnlistment (record.Durable);
			try {
				record.Notification.Prepare (enlistment);
			} catch {
				Abort (null, record);
				throw;
			}
			if (enlistment.Vote == PreparingEnlistment.VoteKind.None)
				WaitHandle.WaitAny (new [] { enlistment.VotedHandle, abortedSignal });
			switch (enlistment.Vote) {
			case PreparingEnlistment.VoteKind.Prepared:
				record.State = EnlistmentRecord.RecordState.Prepared;
				break;
			case PreparingEnlistment.VoteKind.ReadOnly:
				record.State = EnlistmentRecord.RecordState.ReadOnly;
				break;
			case PreparingEnlistment.VoteKind.ForceRollback:
				Abort (enlistment.RollbackReason, record);
				throw new TransactionAbortedException (enlistment.RollbackReason);
			}
			ThrowIfAborted ();
		}

		bool RunSinglePhase (object aborter, Action<SinglePhaseEnlistment> call)
		{
			var enlistment = new SinglePhaseEnlistment ();
			try {
				call (enlistment);
			} catch {
				Abort (null, aborter);
				throw;
			}
			if (enlistment.Outcome == SinglePhaseEnlistment.OutcomeKind.None)
				WaitHandle.WaitAny (new [] { enlistment.DecidedHandle, abortedSignal });
			switch (enlistment.Outcome) {
			case SinglePhaseEnlistment.OutcomeKind.Aborted:
				Abort (enlistment.Reason, aborter);
				throw new TransactionAbortedException (enlistment.Reason);
			case SinglePhaseEnlistment.OutcomeKind.InDoubt:
				return true;
			}
			ThrowIfAborted ();
			return false;
		}
	}
}
