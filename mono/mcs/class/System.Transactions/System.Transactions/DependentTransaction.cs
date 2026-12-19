using System.Runtime.Serialization;

namespace System.Transactions
{
	[Serializable]
	public sealed class DependentTransaction : Transaction
	{
		readonly DependentCloneOption option;
		bool completed;

		internal DependentTransaction (InternalTransaction transaction, DependentCloneOption option)
			: base (transaction)
		{
			this.option = option;
		}

		public void Complete ()
		{
			lock (this) {
				if (Disposed)
					throw new ObjectDisposedException (typeof (Transaction).Name);
				if (completed)
					throw new InvalidOperationException (SR.TransactionAlreadyCompleted);
				completed = true;
			}
			Internal.DependentCompleted (option);
		}
	}
}
