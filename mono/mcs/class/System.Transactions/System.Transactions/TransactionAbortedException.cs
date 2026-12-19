//
// TransactionAbortedException.cs
//
// Author:
//	Atsushi Enomoto  <atsushi@ximian.com>
//
// (C)2005 Novell Inc,
//

using System.Runtime.Serialization;

namespace System.Transactions
{
	[Serializable]
	public class TransactionAbortedException : TransactionException
	{
		public TransactionAbortedException ()
			: base (SR.TransactionAborted)
		{
		}

		internal TransactionAbortedException (Exception innerException)
			: base (SR.TransactionAborted, innerException)
		{
		}

		public TransactionAbortedException (string message)
			: base (message)
		{
		}

		public TransactionAbortedException (string message, Exception innerException)
			: base (message, innerException)
		{
		}

		protected TransactionAbortedException (SerializationInfo info,
			StreamingContext context)
			: base (info, context)
		{
		}
	}
}

