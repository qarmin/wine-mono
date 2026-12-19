using System.Threading;

using DTCOption = System.Transactions.EnterpriseServicesInteropOption;

namespace System.Transactions
{
	public sealed class TransactionScope : IDisposable
	{
		readonly Thread scopeThread = Thread.CurrentThread;
		readonly bool asyncFlow;
		ContextData data;
		Transaction savedTransaction;
		TransactionScope savedScope;
		Transaction expectedCurrent;
		CommittableTransaction committable;
		DependentTransaction dependent;
		Timer scopeTimer;
		bool complete;
		bool disposed;

		public TransactionScope ()
			: this (TransactionScopeOption.Required)
		{
		}

		public TransactionScope (TransactionScopeAsyncFlowOption asyncFlowOption)
			: this (TransactionScopeOption.Required, TransactionManager.DefaultTimeout, asyncFlowOption)
		{
		}

		public TransactionScope (Transaction transactionToUse)
			: this (transactionToUse, TransactionManager.DefaultTimeout)
		{
		}

		public TransactionScope (Transaction transactionToUse, TimeSpan scopeTimeout)
			: this (transactionToUse, scopeTimeout, DTCOption.None)
		{
		}

		public TransactionScope (Transaction transactionToUse, TimeSpan scopeTimeout, DTCOption interopOption)
		{
			RequireTransaction (transactionToUse);
			Setup (TransactionScopeOption.Required, transactionToUse, new TransactionOptions { IsolationLevel = IsolationLevel.Unspecified }, scopeTimeout, TransactionScopeAsyncFlowOption.Suppress, out asyncFlow);
		}

		public TransactionScope (Transaction transactionToUse, TransactionScopeAsyncFlowOption asyncFlowOption)
			: this (transactionToUse, TransactionManager.DefaultTimeout, asyncFlowOption)
		{
		}

		public TransactionScope (Transaction transactionToUse, TimeSpan scopeTimeout, TransactionScopeAsyncFlowOption asyncFlowOption)
		{
			RequireTransaction (transactionToUse);
			Setup (TransactionScopeOption.Required, transactionToUse, new TransactionOptions { IsolationLevel = IsolationLevel.Unspecified }, scopeTimeout, asyncFlowOption, out asyncFlow);
		}

		public TransactionScope (TransactionScopeOption scopeOption)
			: this (scopeOption, TransactionManager.DefaultTimeout)
		{
		}

		public TransactionScope (TransactionScopeOption scopeOption, TimeSpan scopeTimeout)
			: this (scopeOption, scopeTimeout, TransactionScopeAsyncFlowOption.Suppress)
		{
		}

		public TransactionScope (TransactionScopeOption scopeOption, TransactionScopeAsyncFlowOption asyncFlow)
			: this (scopeOption, TransactionManager.DefaultTimeout, asyncFlow)
		{
		}

		public TransactionScope (TransactionScopeOption scopeOption, TimeSpan scopeTimeout, TransactionScopeAsyncFlowOption asyncFlow)
		{
			Setup (scopeOption, null, new TransactionOptions { IsolationLevel = IsolationLevel.Unspecified }, scopeTimeout, asyncFlow, out this.asyncFlow);
		}

		public TransactionScope (TransactionScopeOption scopeOption, TransactionOptions transactionOptions)
			: this (scopeOption, transactionOptions, DTCOption.None)
		{
		}

		public TransactionScope (TransactionScopeOption scopeOption, TransactionOptions transactionOptions, DTCOption interopOption)
		{
			Setup (scopeOption, null, transactionOptions, transactionOptions.Timeout, TransactionScopeAsyncFlowOption.Suppress, out asyncFlow);
		}

		public TransactionScope (TransactionScopeOption scopeOption, TransactionOptions transactionOptions, TransactionScopeAsyncFlowOption asyncFlowOption)
		{
			Setup (scopeOption, null, transactionOptions, transactionOptions.Timeout, asyncFlowOption, out asyncFlow);
		}

		static void RequireTransaction (Transaction transactionToUse)
		{
			if (transactionToUse == null)
				throw new ArgumentNullException ("transactionToUse");
		}

		void Setup (TransactionScopeOption scopeOption, Transaction transactionToUse, TransactionOptions options, TimeSpan scopeTimeout, TransactionScopeAsyncFlowOption asyncFlowOption, out bool flow)
		{
			flow = false;
			if (scopeOption < TransactionScopeOption.Required || scopeOption > TransactionScopeOption.Suppress)
				throw new ArgumentOutOfRangeException ("scopeOption");
			if (asyncFlowOption < TransactionScopeAsyncFlowOption.Suppress || asyncFlowOption > TransactionScopeAsyncFlowOption.Enabled)
				throw new ArgumentOutOfRangeException ("asyncFlowOption");
			if (scopeTimeout < TimeSpan.Zero)
				throw new ArgumentOutOfRangeException ("scopeTimeout");
			if (options.IsolationLevel < IsolationLevel.Serializable || options.IsolationLevel > IsolationLevel.Unspecified)
				throw new ArgumentOutOfRangeException ("transactionIsolationLevel");
			scopeTimeout = TransactionManager.ValidateTimeout (scopeTimeout);
			flow = asyncFlowOption == TransactionScopeAsyncFlowOption.Enabled;

			var current = ContextData.Current;
			savedTransaction = current.CurrentTransaction;
			savedScope = current.CurrentScope;

			if (transactionToUse == null && savedScope != null && savedScope.complete && scopeOption != TransactionScopeOption.Suppress) {
				if (savedTransaction != null)
					savedTransaction.Rollback ();
				throw new TransactionAbortedException ();
			}

			if (transactionToUse != null) {
				dependent = transactionToUse.DependentClone (DependentCloneOption.RollbackIfNotComplete);
				expectedCurrent = dependent.Clone ();
				if (scopeTimeout != TimeSpan.Zero)
					scopeTimer = new Timer (OnScopeTimeout, null, scopeTimeout, Timeout.InfiniteTimeSpan);
			} else if (scopeOption == TransactionScopeOption.Required && savedTransaction != null) {
				if (options.IsolationLevel != IsolationLevel.Unspecified && options.IsolationLevel != savedTransaction.IsolationLevel)
					throw new ArgumentException (SR.TransactionScopeIsolationLevelDifferentFromTransaction, "transactionOptions.IsolationLevel");
				dependent = savedTransaction.DependentClone (DependentCloneOption.RollbackIfNotComplete);
				expectedCurrent = dependent.Clone ();
			} else if (scopeOption != TransactionScopeOption.Suppress) {
				var level = options.IsolationLevel == IsolationLevel.Unspecified ? IsolationLevel.Serializable : options.IsolationLevel;
				committable = new CommittableTransaction (new TransactionOptions { IsolationLevel = level, Timeout = scopeTimeout });
				expectedCurrent = committable.Clone ();
			}

			data = flow ? ContextData.EnableFlow () : current;
			data.CurrentTransaction = expectedCurrent;
			data.CurrentScope = this;
		}

		void OnScopeTimeout (object state)
		{
			if (complete || expectedCurrent == null)
				return;
			try {
				expectedCurrent.Rollback ();
			} catch (ObjectDisposedException) {
			} catch (TransactionException) {
			}
		}

		internal bool IsComplete {
			get { return complete; }
		}

		public void Complete ()
		{
			if (disposed)
				throw new ObjectDisposedException (typeof (TransactionScope).Name);
			if (complete)
				throw new InvalidOperationException (SR.DisposeScope);
			complete = true;
		}

		void RollbackQuietly (Transaction transaction)
		{
			if (transaction == null)
				return;
			try {
				transaction.Rollback ();
			} catch (ObjectDisposedException) {
			} catch (TransactionException) {
			}
		}

		public void Dispose ()
		{
			if (disposed)
				return;
			if (!asyncFlow && scopeThread != Thread.CurrentThread)
				throw new InvalidOperationException (SR.InvalidScopeThread);
			disposed = true;
			try {
				if (data.CurrentScope != this) {
					RollbackQuietly (expectedCurrent);
					throw new InvalidOperationException (SR.TransactionScopeInvalidNesting);
				}
				if (!ReferenceEquals (data.CurrentTransaction, expectedCurrent)) {
					RollbackQuietly (expectedCurrent);
					RollbackQuietly (data.CurrentTransaction);
					throw new InvalidOperationException (SR.TransactionScopeIncorrectCurrent);
				}
				Finish ();
			} finally {
				if (scopeTimer != null)
					scopeTimer.Dispose ();
				data.CurrentTransaction = savedTransaction;
				data.CurrentScope = savedScope;
				if (asyncFlow && savedScope == null && savedTransaction == null)
					ContextData.DisableFlow ();
				if (expectedCurrent != null)
					expectedCurrent.Dispose ();
			}
		}

		void Finish ()
		{
			if (expectedCurrent == null)
				return;
			if (!complete) {
				RollbackQuietly (expectedCurrent);
				return;
			}
			if (committable != null) {
				try {
					committable.Commit ();
				} finally {
					committable.Dispose ();
				}
			} else {
				dependent.Complete ();
				dependent.Dispose ();
			}
		}
	}
}
