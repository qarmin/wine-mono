using System.IO;
using System.Text;

namespace System.Transactions
{
	public static class TransactionInterop
	{
		public static readonly Guid PromoterTypeDtc = new Guid ("14229753-FFE1-428D-82B7-DF73045CB8DA");

		internal const int RecoveryInformationVersion = 1;
		const int TokenMagic = 0x58545344;
		const int CookieMagic = 0x58545343;

		sealed class DtcTransaction : IDtcTransaction
		{
			public readonly Transaction Transaction;

			public DtcTransaction (Transaction transaction)
			{
				Transaction = transaction;
			}

			public void Abort (IntPtr reason, int retaining, int async)
			{
				Transaction.Rollback ();
			}

			public void Commit (int retaining, int commitType, int reserved)
			{
				throw new NotSupportedException ();
			}

			public void GetTransactionInfo (IntPtr transactionInformation)
			{
				throw new NotSupportedException ();
			}
		}

		static InternalTransaction Promote (Transaction transaction)
		{
			if (transaction == null)
				throw new ArgumentNullException ("transaction");
			transaction.CheckDisposed ();
			transaction.Internal.Promote ();
			return transaction.Internal;
		}

		static byte [] Encode (int magic, Guid identifier)
		{
			var stream = new MemoryStream ();
			using (var writer = new BinaryWriter (stream)) {
				writer.Write (magic);
				writer.Write (identifier.ToByteArray ());
			}
			return stream.ToArray ();
		}

		static Transaction Decode (int magic, byte [] data, string parameterName)
		{
			try {
				using (var reader = new BinaryReader (new MemoryStream (data))) {
					if (reader.ReadInt32 () == magic) {
						var transaction = InternalTransaction.FindPromoted (new Guid (reader.ReadBytes (16)));
						if (transaction != null)
							return new Transaction (transaction);
					}
				}
			} catch (EndOfStreamException) {
			} catch (ArgumentException) {
			}
			throw new ArgumentException (SR.InvalidArgument, parameterName);
		}

		internal static byte [] CreateRecoveryInformation ()
		{
			var stream = new MemoryStream ();
			using (var writer = new BinaryWriter (stream)) {
				writer.Write (RecoveryInformationVersion);
				writer.Write (Environment.MachineName);
			}
			return stream.ToArray ();
		}

		internal static void RaiseDistributedTransactionStarted (Transaction transaction)
		{
			TransactionManager.RaiseDistributedTransactionStarted (transaction);
		}

		public static IDtcTransaction GetDtcTransaction (Transaction transaction)
		{
			Promote (transaction);
			return new DtcTransaction (transaction);
		}

		public static byte [] GetExportCookie (Transaction transaction, byte [] whereabouts)
		{
			if (transaction == null)
				throw new ArgumentNullException ("transaction");
			if (whereabouts == null)
				throw new ArgumentNullException ("whereabouts");
			var promoted = Promote (transaction);
			var expected = GetWhereabouts ();
			if (whereabouts.Length != expected.Length)
				throw new ArgumentException ();
			for (int i = 0; i < expected.Length; i++)
				if (whereabouts [i] != expected [i])
					throw new ArgumentException ();
			return Encode (CookieMagic, promoted.DistributedIdentifier);
		}

		public static Transaction GetTransactionFromDtcTransaction (IDtcTransaction transactionNative)
		{
			if (transactionNative == null)
				throw new ArgumentNullException ("transactionNative");
			var dtc = transactionNative as DtcTransaction;
			if (dtc == null)
				throw new ArgumentException (SR.InvalidArgument, "transactionNative");
			return dtc.Transaction;
		}

		public static Transaction GetTransactionFromExportCookie (byte [] cookie)
		{
			if (cookie == null)
				throw new ArgumentNullException ("cookie");
			if (cookie.Length < 1)
				throw new ArgumentException (SR.InvalidArgument, "cookie");
			return Decode (CookieMagic, cookie, "cookie");
		}

		public static Transaction GetTransactionFromTransmitterPropagationToken (byte [] propagationToken)
		{
			if (propagationToken == null)
				throw new ArgumentNullException ("propagationToken");
			if (propagationToken.Length < 1)
				throw new ArgumentException (SR.InvalidArgument, "propagationToken");
			return Decode (TokenMagic, propagationToken, "propagationToken");
		}

		public static byte [] GetTransmitterPropagationToken (Transaction transaction)
		{
			return Encode (TokenMagic, Promote (transaction).DistributedIdentifier);
		}

		public static byte [] GetWhereabouts ()
		{
			return Encoding.Unicode.GetBytes (Environment.MachineName);
		}
	}
}
