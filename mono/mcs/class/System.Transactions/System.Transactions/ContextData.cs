using System.Runtime.Remoting.Messaging;

namespace System.Transactions
{
	// Ambient state lives in a thread static slot, or in the logical call context once a TransactionScope enabled async flow.
	sealed class ContextData
	{
		const string LogicalKey = "System.Transactions.ContextData";

		[ThreadStatic]
		static ContextData threadData;

		public Transaction CurrentTransaction;
		public TransactionScope CurrentScope;

		public static ContextData Current {
			get {
				var flowed = CallContext.LogicalGetData (LogicalKey) as ContextData;
				if (flowed != null)
					return flowed;
				if (threadData == null)
					threadData = new ContextData ();
				return threadData;
			}
		}

		public static ContextData EnableFlow ()
		{
			var source = Current;
			var data = new ContextData { CurrentTransaction = source.CurrentTransaction, CurrentScope = source.CurrentScope };
			CallContext.LogicalSetData (LogicalKey, data);
			return data;
		}

		public static void DisableFlow ()
		{
			CallContext.FreeNamedDataSlot (LogicalKey);
		}
	}
}
