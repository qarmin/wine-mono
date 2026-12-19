namespace System.Transactions
{
	public class Enlistment
	{
		bool done;

		internal Enlistment ()
		{
		}

		public void Done ()
		{
			lock (this) {
				if (done)
					throw new InvalidOperationException (SR.EnlistmentStateException);
				done = true;
			}
			InternalOnDone ();
		}

		internal virtual void InternalOnDone ()
		{
		}
	}
}
