using System.Threading;

namespace System.Transactions
{
	public class PreparingEnlistment : Enlistment
	{
		internal enum VoteKind { None, Prepared, ForceRollback, ReadOnly }

		readonly bool durable;
		readonly ManualResetEvent voted = new ManualResetEvent (false);
		VoteKind vote;
		Exception rollbackReason;

		internal PreparingEnlistment (bool durable)
		{
			this.durable = durable;
		}

		internal VoteKind Vote {
			get { lock (this) return vote; }
		}

		internal Exception RollbackReason {
			get { lock (this) return rollbackReason; }
		}

		internal WaitHandle VotedHandle {
			get { return voted; }
		}

		void SetVote (VoteKind kind, Exception reason)
		{
			lock (this) {
				if (vote != VoteKind.None)
					throw new InvalidOperationException (SR.EnlistmentStateException);
				vote = kind;
				rollbackReason = reason;
			}
			voted.Set ();
		}

		public void ForceRollback ()
		{
			ForceRollback (null);
		}

		public void ForceRollback (Exception e)
		{
			SetVote (VoteKind.ForceRollback, e);
		}

		public void Prepared ()
		{
			SetVote (VoteKind.Prepared, null);
		}

		internal override void InternalOnDone ()
		{
			SetVote (VoteKind.ReadOnly, null);
		}

		public byte [] RecoveryInformation ()
		{
			if (!durable)
				throw new NotSupportedException (SR.VolEnlistNoRecoveryInfo);
			return TransactionInterop.CreateRecoveryInformation ();
		}
	}
}
