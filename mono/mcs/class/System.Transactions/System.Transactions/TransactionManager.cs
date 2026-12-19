//
// TransactionManager.cs
//
// Author:
//	Atsushi Enomoto  <atsushi@ximian.com>
//	Ankit Jain	 <JAnkit@novell.com>
//
// (C)2005 Novell Inc,
// (C)2006 Novell Inc,
//
using System.Configuration;
#if !MOBILE
using System.Transactions.Configuration;
#endif

namespace System.Transactions
{
	public static class TransactionManager
	{
		static TransactionManager ()
		{
#if !MOBILE
			defaultSettings = ConfigurationManager.GetSection ("system.transactions/defaultSettings") as DefaultSettingsSection;
			machineSettings = ConfigurationManager.GetSection ("system.transactions/machineSettings") as MachineSettingsSection;
#endif
		}

#if !MOBILE
		static DefaultSettingsSection defaultSettings;
		static MachineSettingsSection machineSettings;
#endif

		static TimeSpan defaultTimeout = new TimeSpan (0, 1, 0); /* 60 secs */
		static TimeSpan maxTimeout = new TimeSpan (0, 10, 0); /* 10 mins */

		public static TimeSpan DefaultTimeout {
			get {
				// Obtain timeout from configuration setting..
				//		- http://msdn.microsoft.com/en-us/library/ms973865.aspx
				//		- http://sankarsan.wordpress.com/2009/02/01/transaction-timeout-in-systemtransactions/
				//	1. sys.txs/defaultSettings[@timeout]
				//	2. defaultTimeout
#if !MOBILE
				if (defaultSettings != null)
					return defaultSettings.Timeout;
#endif

				return defaultTimeout; 
			}
		}

		static HostCurrentTransactionCallback hostCurrentCallback;
		static readonly object hostCurrentLock = new object ();

		internal static HostCurrentTransactionCallback HostCurrentCallbackInternal {
			get { return hostCurrentCallback; }
		}

		public static HostCurrentTransactionCallback HostCurrentCallback {
			get { return hostCurrentCallback; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				lock (hostCurrentLock) {
					if (hostCurrentCallback != null)
						throw new InvalidOperationException (SR.CurrentDelegateSet);
					hostCurrentCallback = value;
				}
			}
		}

		public static TimeSpan MaximumTimeout {
			get {
#if !MOBILE
				if (machineSettings != null)
					return machineSettings.MaxTimeout;
#endif

				return maxTimeout; 
			}
		}

		public static void RecoveryComplete (Guid resourceManagerIdentifier)
		{
			if (resourceManagerIdentifier == Guid.Empty)
				throw new ArgumentException (SR.BadResourceManagerId, "resourceManagerIdentifier");
		}

		public static Enlistment Reenlist (Guid resourceManagerIdentifier, byte[] recoveryInformation, IEnlistmentNotification enlistmentNotification)
		{
			if (resourceManagerIdentifier == Guid.Empty)
				throw new ArgumentException (SR.BadResourceManagerId, "resourceManagerIdentifier");
			if (recoveryInformation == null)
				throw new ArgumentNullException ("recoveryInformation");
			if (enlistmentNotification == null)
				throw new ArgumentNullException ("enlistmentNotification");
			try {
				using (var reader = new System.IO.BinaryReader (new System.IO.MemoryStream (recoveryInformation))) {
					if (reader.ReadInt32 () != TransactionInterop.RecoveryInformationVersion)
						throw new ArgumentException (SR.UnrecognizedRecoveryInformation, "recoveryInformation");
				}
			} catch (System.IO.EndOfStreamException e) {
				throw new ArgumentException (SR.UnrecognizedRecoveryInformation, "recoveryInformation", e);
			}
			return new Enlistment ();
		}

		internal static TimeSpan ValidateTimeout (TimeSpan timeout)
		{
			if (timeout < TimeSpan.Zero)
				throw new ArgumentOutOfRangeException ("timeout");
			var max = MaximumTimeout;
			if (max != TimeSpan.Zero && (timeout == TimeSpan.Zero || timeout > max))
				return max;
			return timeout;
		}

		internal static IsolationLevel ValidateIsolationLevel (IsolationLevel level)
		{
			if (level < IsolationLevel.Serializable || level > IsolationLevel.Unspecified)
				throw new ArgumentOutOfRangeException ("transactionIsolationLevel");
			return level == IsolationLevel.Unspecified ? IsolationLevel.Serializable : level;
		}

		internal static void RaiseDistributedTransactionStarted (Transaction transaction)
		{
			var handler = DistributedTransactionStarted;
			if (handler != null)
				handler (typeof (TransactionManager), new TransactionEventArgs (transaction));
		}

		public static event TransactionStartedEventHandler
			DistributedTransactionStarted;
	}
}

