using System.Runtime.Serialization;
using System.Security.Permissions;

namespace System.Transactions
{
	[Serializable]
	public class Transaction : IDisposable, ISerializable
	{
		internal readonly InternalTransaction Internal;
		bool disposed;

		internal Transaction (InternalTransaction transaction)
		{
			Internal = transaction;
		}

		internal bool Disposed {
			get { return disposed; }
		}

		internal void CheckDisposed ()
		{
			if (disposed)
				throw new ObjectDisposedException (typeof (Transaction).Name);
		}

		public event TransactionCompletedEventHandler TransactionCompleted {
			add {
				CheckDisposed ();
				Internal.Completed += value;
			}
			remove {
				CheckDisposed ();
				Internal.Completed -= value;
			}
		}

		public static Transaction Current {
			get {
				var callback = TransactionManager.HostCurrentCallbackInternal;
				if (callback != null)
					return callback ();
				var data = ContextData.Current;
				if (data.CurrentScope != null && data.CurrentScope.IsComplete)
					throw new InvalidOperationException (SR.TransactionScopeComplete);
				return data.CurrentTransaction;
			}
			set {
				ContextData.Current.CurrentTransaction = value;
			}
		}

		public IsolationLevel IsolationLevel {
			get {
				CheckDisposed ();
				return Internal.Level;
			}
		}

		public TransactionInformation TransactionInformation {
			get {
				CheckDisposed ();
				return Internal.Information;
			}
		}

		public Guid PromoterType {
			get {
				CheckDisposed ();
				return Internal.PromoterType;
			}
		}

		public Transaction Clone ()
		{
			CheckDisposed ();
			return new Transaction (Internal);
		}

		public void Dispose ()
		{
			disposed = true;
		}

		public DependentTransaction DependentClone (DependentCloneOption cloneOption)
		{
			CheckDisposed ();
			if (cloneOption != DependentCloneOption.BlockCommitUntilComplete && cloneOption != DependentCloneOption.RollbackIfNotComplete)
				throw new ArgumentOutOfRangeException ("cloneOption");
			Internal.AddDependent (cloneOption);
			return new DependentTransaction (Internal, cloneOption);
		}

		[PermissionSetAttribute (SecurityAction.LinkDemand)]
		public Enlistment EnlistDurable (Guid resourceManagerIdentifier, IEnlistmentNotification enlistmentNotification, EnlistmentOptions enlistmentOptions)
		{
			return EnlistDurableInternal (resourceManagerIdentifier, enlistmentNotification, enlistmentOptions);
		}

		[PermissionSetAttribute (SecurityAction.LinkDemand)]
		public Enlistment EnlistDurable (Guid resourceManagerIdentifier, ISinglePhaseNotification singlePhaseNotification, EnlistmentOptions enlistmentOptions)
		{
			return EnlistDurableInternal (resourceManagerIdentifier, singlePhaseNotification, enlistmentOptions);
		}

		Enlistment EnlistDurableInternal (Guid resourceManagerIdentifier, IEnlistmentNotification notification, EnlistmentOptions options)
		{
			CheckDisposed ();
			if (resourceManagerIdentifier == Guid.Empty)
				throw new ArgumentException (SR.BadResourceManagerId, "resourceManagerIdentifier");
			ValidateEnlistment (notification, options);
			Internal.EnlistDurable (resourceManagerIdentifier, notification, options);
			return new Enlistment ();
		}

		public bool EnlistPromotableSinglePhase (IPromotableSinglePhaseNotification promotableSinglePhaseNotification)
		{
			CheckDisposed ();
			if (promotableSinglePhaseNotification == null)
				throw new ArgumentNullException ("promotableSinglePhaseNotification");
			return Internal.EnlistPromotable (promotableSinglePhaseNotification, TransactionInterop.PromoterTypeDtc);
		}

		public bool EnlistPromotableSinglePhase (IPromotableSinglePhaseNotification promotableSinglePhaseNotification, Guid promoterType)
		{
			CheckDisposed ();
			if (promotableSinglePhaseNotification == null)
				throw new ArgumentNullException ("promotableSinglePhaseNotification");
			if (promoterType == Guid.Empty)
				throw new ArgumentException (SR.PromoterTypeInvalid, "promoterType");
			return Internal.EnlistPromotable (promotableSinglePhaseNotification, promoterType);
		}

		public void SetDistributedTransactionIdentifier (IPromotableSinglePhaseNotification promotableNotification, Guid distributedTransactionIdentifier)
		{
			CheckDisposed ();
			if (promotableNotification == null)
				throw new ArgumentNullException ("promotableNotification");
			Internal.SetDistributedIdentifier (promotableNotification, distributedTransactionIdentifier);
		}

		public byte [] GetPromotedToken ()
		{
			CheckDisposed ();
			return Internal.PromotedToken;
		}

		public Enlistment EnlistVolatile (IEnlistmentNotification enlistmentNotification, EnlistmentOptions enlistmentOptions)
		{
			return EnlistVolatileInternal (enlistmentNotification, enlistmentOptions);
		}

		public Enlistment EnlistVolatile (ISinglePhaseNotification singlePhaseNotification, EnlistmentOptions enlistmentOptions)
		{
			return EnlistVolatileInternal (singlePhaseNotification, enlistmentOptions);
		}

		Enlistment EnlistVolatileInternal (IEnlistmentNotification notification, EnlistmentOptions options)
		{
			CheckDisposed ();
			ValidateEnlistment (notification, options);
			Internal.EnlistVolatile (notification, options);
			return new Enlistment ();
		}

		static void ValidateEnlistment (IEnlistmentNotification notification, EnlistmentOptions options)
		{
			if (notification == null)
				throw new ArgumentNullException ("enlistmentNotification");
			if (options != EnlistmentOptions.None && options != EnlistmentOptions.EnlistDuringPrepareRequired)
				throw new ArgumentOutOfRangeException ("enlistmentOptions");
		}

		[PermissionSetAttribute (SecurityAction.LinkDemand)]
		public Enlistment PromoteAndEnlistDurable (Guid manager, IPromotableSinglePhaseNotification promotableNotification, ISinglePhaseNotification notification, EnlistmentOptions options)
		{
			CheckDisposed ();
			if (promotableNotification == null)
				throw new ArgumentNullException ("promotableNotification");
			if (manager == Guid.Empty)
				throw new ArgumentException (SR.BadResourceManagerId, "manager");
			ValidateEnlistment (notification, options);
			Internal.Promote ();
			Internal.EnlistDurable (manager, notification, options);
			return new Enlistment ();
		}

		public override bool Equals (object obj)
		{
			var other = obj as Transaction;
			return !ReferenceEquals (other, null) && ReferenceEquals (other.Internal, Internal);
		}

		public static bool operator == (Transaction x, Transaction y)
		{
			if (ReferenceEquals (x, null))
				return ReferenceEquals (y, null);
			return x.Equals (y);
		}

		public static bool operator != (Transaction x, Transaction y)
		{
			return !(x == y);
		}

		public override int GetHashCode ()
		{
			return Internal.Hash;
		}

		public void Rollback ()
		{
			Rollback (null);
		}

		public void Rollback (Exception e)
		{
			CheckDisposed ();
			Internal.Rollback (e);
		}

		void ISerializable.GetObjectData (SerializationInfo info, StreamingContext context)
		{
			CheckDisposed ();
			info.SetType (typeof (TransactionSerializationHelper));
			info.AddValue ("transactionToken", TransactionInterop.GetTransmitterPropagationToken (this), typeof (byte []));
		}

		[Serializable]
		sealed class TransactionSerializationHelper : IObjectReference, ISerializable
		{
			readonly byte [] token;

			TransactionSerializationHelper (SerializationInfo info, StreamingContext context)
			{
				token = (byte []) info.GetValue ("transactionToken", typeof (byte []));
			}

			object IObjectReference.GetRealObject (StreamingContext context)
			{
				return TransactionInterop.GetTransactionFromTransmitterPropagationToken (token);
			}

			void ISerializable.GetObjectData (SerializationInfo info, StreamingContext context)
			{
				throw new NotSupportedException ();
			}
		}
	}
}
