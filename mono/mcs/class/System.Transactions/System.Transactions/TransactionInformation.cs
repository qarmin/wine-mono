namespace System.Transactions
{
	public class TransactionInformation
	{
		readonly InternalTransaction transaction;

		internal TransactionInformation (InternalTransaction transaction)
		{
			this.transaction = transaction;
		}

		public DateTime CreationTime {
			get { return transaction.CreationTime; }
		}

		public Guid DistributedIdentifier {
			get { return transaction.DistributedIdentifier; }
		}

		public string LocalIdentifier {
			get { return transaction.LocalIdentifier; }
		}

		public TransactionStatus Status {
			get { return transaction.Status; }
		}
	}
}
