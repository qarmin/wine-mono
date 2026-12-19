using System.Threading;

namespace System.Transactions
{
	public class SinglePhaseEnlistment : Enlistment
	{
		internal enum OutcomeKind { None, Committed, Aborted, InDoubt }

		readonly ManualResetEvent decided = new ManualResetEvent (false);
		OutcomeKind outcome;
		Exception reason;

		internal SinglePhaseEnlistment ()
		{
		}

		internal OutcomeKind Outcome {
			get { lock (this) return outcome; }
		}

		internal Exception Reason {
			get { lock (this) return reason; }
		}

		internal WaitHandle DecidedHandle {
			get { return decided; }
		}

		void SetOutcome (OutcomeKind kind, Exception e)
		{
			lock (this) {
				if (outcome != OutcomeKind.None)
					throw new InvalidOperationException (SR.EnlistmentStateException);
				outcome = kind;
				reason = e;
			}
			decided.Set ();
		}

		public void Aborted ()
		{
			Aborted (null);
		}

		public void Aborted (Exception e)
		{
			SetOutcome (OutcomeKind.Aborted, e);
		}

		public void Committed ()
		{
			SetOutcome (OutcomeKind.Committed, null);
		}

		public void InDoubt ()
		{
			InDoubt (null);
		}

		public void InDoubt (Exception e)
		{
			SetOutcome (OutcomeKind.InDoubt, e);
		}
	}
}
