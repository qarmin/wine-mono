using System.Runtime.Serialization;
using System.Threading;

namespace System.Transactions
{
	[Serializable]
	public sealed class CommittableTransaction : Transaction, IDisposable, IAsyncResult
	{
		delegate void CommitHandler ();

		AsyncCallback callback;
		object asyncState;
		CommitHandler commitHandler;
		IAsyncResult asyncResult;
		bool endCommitCalled;

		public CommittableTransaction ()
			: base (new InternalTransaction (IsolationLevel.Serializable, TransactionManager.ValidateTimeout (TransactionManager.DefaultTimeout)))
		{
		}

		public CommittableTransaction (TimeSpan timeout)
			: base (new InternalTransaction (IsolationLevel.Serializable, TransactionManager.ValidateTimeout (timeout)))
		{
		}

		public CommittableTransaction (TransactionOptions options)
			: base (new InternalTransaction (TransactionManager.ValidateIsolationLevel (options.IsolationLevel), TransactionManager.ValidateTimeout (options.Timeout < TimeSpan.Zero ? TimeSpan.Zero : options.Timeout)))
		{
		}

		public IAsyncResult BeginCommit (AsyncCallback asyncCallback, object asyncState)
		{
			CheckDisposed ();
			lock (this) {
				callback = asyncCallback;
				this.asyncState = asyncState;
				commitHandler = Internal.Commit;
				asyncResult = commitHandler.BeginInvoke (OnCommitDone, null);
			}
			return this;
		}

		void OnCommitDone (IAsyncResult ar)
		{
			if (callback != null)
				callback (this);
		}

		public void EndCommit (IAsyncResult asyncResult)
		{
			if (!ReferenceEquals (asyncResult, this) || commitHandler == null)
				throw new ArgumentException (SR.BadAsyncResult, "asyncResult");
			lock (this) {
				if (endCommitCalled)
					return;
				endCommitCalled = true;
			}
			commitHandler.EndInvoke (this.asyncResult);
		}

		public void Commit ()
		{
			CheckDisposed ();
			Internal.Commit ();
		}

		public new void Dispose ()
		{
			if (Internal.Status == TransactionStatus.Active && !Internal.CommitStarted)
				Internal.Rollback (null);
			base.Dispose ();
		}

		object IAsyncResult.AsyncState {
			get { return asyncState; }
		}

		WaitHandle IAsyncResult.AsyncWaitHandle {
			get { return asyncResult.AsyncWaitHandle; }
		}

		bool IAsyncResult.CompletedSynchronously {
			get { return false; }
		}

		bool IAsyncResult.IsCompleted {
			get { return asyncResult != null && asyncResult.IsCompleted; }
		}
	}
}
