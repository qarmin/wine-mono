namespace System.Transactions
{
	static class SR
	{
		public const string TransactionAborted = "The transaction has aborted.";
		public const string TransactionIndoubt = "The transaction is in doubt.";
		public const string TransactionAlreadyCompleted = "DependentTransaction.Complete or CommittableTransaction.Commit has already been called for this transaction.";
		public const string TransactionStateException = "The operation is not valid for the state of the transaction.";
		public const string EnlistmentStateException = "The operation is not valid for the current state of the enlistment.";
		public const string TransactionManagerCommunicationException = "Communication with the underlying transaction manager has failed.";
		public const string PromotionFailed = "There was an error promoting the transaction to a distributed transaction.";
		public const string TraceTransactionTimeout = "Transaction Timeout";
		public const string BadResourceManagerId = "Resource Manager Identifiers cannot be Guid.Empty.";
		public const string BadAsyncResult = "The IAsyncResult parameter must be the same parameter returned by BeginCommit.";
		public const string TransactionScopeIncorrectCurrent = "Transaction.Current has changed inside of the TransactionScope.";
		public const string TransactionScopeInvalidNesting = "TransactionScope nested incorrectly.";
		public const string TransactionScopeComplete = "The current TransactionScope is already complete.";
		public const string TransactionScopeIsolationLevelDifferentFromTransaction = "The transaction specified for TransactionScope has a different IsolationLevel than the value requested for the scope.";
		public const string DisposeScope = "The current TransactionScope is already complete. You should dispose the TransactionScope.";
		public const string InvalidScopeThread = "A TransactionScope must be disposed on the same thread that it was created.";
		public const string VolEnlistNoRecoveryInfo = "Volatile enlistments do not generate recovery information.";
		public const string UnrecognizedRecoveryInformation = "The RecoveryInformation provided is not recognized by this version of System.Transactions.";
		public const string InvalidArgument = "The argument is invalid.";
		public const string CurrentDelegateSet = "The delegate for an external current can only be set once.";
		public const string PromoterTypeUnrecognized = "There is a promotable enlistment for the transaction which has a PromoterType value that is not recognized by System.Transactions. {0}";
		public const string InvalidIPromotableSinglePhaseNotificationSpecified = "The specified IPromotableSinglePhaseNotification is not the same as the one provided to EnlistPromotableSinglePhase.";
		public const string UnableToDeserializeTransaction = "Unable to deserialize the transaction.";
		public const string CannotPromoteSnapshot = "Transactions with IsolationLevel Snapshot cannot be promoted.";
		public const string PromoterTypeInvalid = "The specified PromoterType is invalid.";
		public const string UnexpectedFailureOfThreadPool = "There was an unexpected failure of QueueUserWorkItem.";
	}
}
