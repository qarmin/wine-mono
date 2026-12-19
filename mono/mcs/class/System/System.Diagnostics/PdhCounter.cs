using System.Runtime.InteropServices;

namespace System.Diagnostics {

	// Windows performance counters read through PDH; the native Mono implementation only knows its own categories
	sealed class PdhCounter : IDisposable
	{
		const uint ErrorSuccess = 0;
		const uint StatusNoObject = 0xC0000BB8;
		const uint StatusNoCounter = 0xC0000BB9;
		const uint StatusNoInstance = 0x800007D1;
		const uint FormatDouble = 0x200;
		const uint FormatNoCap100 = 0x8000;
		const int CounterTypeOffset = 4;
		const long FileTimeTicksPerSecond = 10000000;

		public enum OpenStatus { Ok, NoCategory, NoCounter, NoInstance, Unavailable }

		// Explicit offsets: the native structs align 64-bit members to 8 bytes even on x86, which Sequential layout would not
		[StructLayout (LayoutKind.Explicit, Size = 16)]
		struct FormattedDouble
		{
			[FieldOffset (0)] public uint Status;
			[FieldOffset (8)] public double Value;
		}

		[StructLayout (LayoutKind.Explicit, Size = 40)]
		struct RawCounter
		{
			[FieldOffset (0)] public uint Status;
			[FieldOffset (4)] public uint TimeLow;
			[FieldOffset (8)] public uint TimeHigh;
			[FieldOffset (16)] public long FirstValue;
			[FieldOffset (24)] public long SecondValue;
			[FieldOffset (32)] public uint MultiCount;
		}

		[DllImport ("pdh.dll", CharSet = CharSet.Unicode)]
		static extern uint PdhOpenQueryW (IntPtr dataSource, IntPtr userData, out IntPtr query);
		[DllImport ("pdh.dll", CharSet = CharSet.Unicode)]
		static extern uint PdhAddEnglishCounterW (IntPtr query, string path, IntPtr userData, out IntPtr counter);
		[DllImport ("pdh.dll")]
		static extern uint PdhCollectQueryData (IntPtr query);
		[DllImport ("pdh.dll")]
		static extern uint PdhGetFormattedCounterValue (IntPtr counter, uint format, out uint type, out FormattedDouble value);
		[DllImport ("pdh.dll")]
		static extern uint PdhGetRawCounterValue (IntPtr counter, out uint type, out RawCounter value);
		[DllImport ("pdh.dll", CharSet = CharSet.Unicode)]
		static extern uint PdhGetCounterInfoW (IntPtr counter, bool explainText, ref uint size, IntPtr buffer);
		[DllImport ("pdh.dll")]
		static extern uint PdhCloseQuery (IntPtr query);

		const uint StatusMoreData = 0x800007D2;
		const uint DetailWizard = 400;

		[DllImport ("pdh.dll", CharSet = CharSet.Unicode)]
		static extern uint PdhEnumObjectsW (string dataSource, string machine, IntPtr buffer, ref uint size, uint detailLevel, bool refresh);
		[DllImport ("pdh.dll", CharSet = CharSet.Unicode)]
		static extern uint PdhEnumObjectItemsW (string dataSource, string machine, string objectName, IntPtr counters, ref uint counterSize, IntPtr instances, ref uint instanceSize, uint detailLevel, uint flags);

		IntPtr query;
		IntPtr counter;

		static string[] SplitMultiString (IntPtr buffer, uint length)
		{
			var names = new System.Collections.Generic.List<string> ();
			int offset = 0;
			while (offset < length) {
				string name = Marshal.PtrToStringUni (buffer + offset * 2);
				if (string.IsNullOrEmpty (name))
					break;
				names.Add (name);
				offset += name.Length + 1;
			}
			return names.ToArray ();
		}

		// null when PDH is not available
		public static string[] EnumerateCategories ()
		{
			if (!Environment.IsRunningOnWindows)
				return null;
			try {
				uint size = 0;
				if (PdhEnumObjectsW (null, null, IntPtr.Zero, ref size, DetailWizard, false) != StatusMoreData)
					return null;
				IntPtr buffer = Marshal.AllocHGlobal ((int) size * 2);
				try {
					return PdhEnumObjectsW (null, null, buffer, ref size, DetailWizard, false) == ErrorSuccess ? SplitMultiString (buffer, size) : null;
				} finally {
					Marshal.FreeHGlobal (buffer);
				}
			} catch (DllNotFoundException) {
				return null;
			}
		}

		public static bool EnumerateItems (string category, out string[] counters, out string[] instances)
		{
			counters = instances = null;
			if (!Environment.IsRunningOnWindows)
				return false;
			try {
				uint counterSize = 0, instanceSize = 0;
				if (PdhEnumObjectItemsW (null, null, category, IntPtr.Zero, ref counterSize, IntPtr.Zero, ref instanceSize, DetailWizard, 0) != StatusMoreData)
					return false;
				IntPtr counterBuffer = Marshal.AllocHGlobal (Math.Max (2, (int) counterSize * 2));
				IntPtr instanceBuffer = Marshal.AllocHGlobal (Math.Max (2, (int) instanceSize * 2));
				try {
					if (PdhEnumObjectItemsW (null, null, category, counterBuffer, ref counterSize, instanceBuffer, ref instanceSize, DetailWizard, 0) != ErrorSuccess)
						return false;
					counters = SplitMultiString (counterBuffer, counterSize);
					instances = SplitMultiString (instanceBuffer, instanceSize);
					return true;
				} finally {
					Marshal.FreeHGlobal (counterBuffer);
					Marshal.FreeHGlobal (instanceBuffer);
				}
			} catch (DllNotFoundException) {
				return false;
			}
		}

		public PerformanceCounterType CounterType { get; private set; }

		public static OpenStatus Open (string category, string counterName, string instance, out PdhCounter result)
		{
			result = null;
			if (!Environment.IsRunningOnWindows)
				return OpenStatus.Unavailable;
			string path = string.IsNullOrEmpty (instance)
				? "\\" + category + "\\" + counterName
				: "\\" + category + "(" + instance + ")\\" + counterName;
			if (!string.IsNullOrEmpty (instance)) {
				string[] knownCounters, knownInstances;
				if (EnumerateItems (category, out knownCounters, out knownInstances) && Array.IndexOf (knownInstances, instance) < 0)
					return OpenStatus.NoInstance;
			}
			IntPtr query;
			try {
				if (PdhOpenQueryW (IntPtr.Zero, IntPtr.Zero, out query) != ErrorSuccess)
					return OpenStatus.Unavailable;
			} catch (DllNotFoundException) {
				return OpenStatus.Unavailable;
			}
			IntPtr counter;
			uint status = PdhAddEnglishCounterW (query, path, IntPtr.Zero, out counter);
			if (status != ErrorSuccess) {
				PdhCloseQuery (query);
				switch (status) {
				case StatusNoObject: return OpenStatus.NoCategory;
				case StatusNoCounter: return OpenStatus.NoCounter;
				case StatusNoInstance: return OpenStatus.NoInstance;
				default: return OpenStatus.Unavailable;
				}
			}
			var pdh = new PdhCounter { query = query, counter = counter };
			pdh.ReadInfo ();
			PdhCollectQueryData (query);
			result = pdh;
			return OpenStatus.Ok;
		}

		void ReadInfo ()
		{
			uint size = 0;
			PdhGetCounterInfoW (counter, false, ref size, IntPtr.Zero);
			if (size == 0)
				return;
			IntPtr buffer = Marshal.AllocHGlobal ((int) size);
			try {
				if (PdhGetCounterInfoW (counter, false, ref size, buffer) != ErrorSuccess)
					return;
				CounterType = (PerformanceCounterType) Marshal.ReadInt32 (buffer, CounterTypeOffset);
			} finally {
				Marshal.FreeHGlobal (buffer);
			}
		}

		public float NextValue ()
		{
			PdhCollectQueryData (query);
			uint type;
			FormattedDouble value;
			if (PdhGetFormattedCounterValue (counter, FormatDouble | FormatNoCap100, out type, out value) != ErrorSuccess || value.Status != ErrorSuccess)
				return 0;
			return (float) value.Value;
		}

		public CounterSample Sample ()
		{
			PdhCollectQueryData (query);
			uint type;
			RawCounter raw;
			if (PdhGetRawCounterValue (counter, out type, out raw) != ErrorSuccess)
				return CounterSample.Empty;
			long time = (long) raw.TimeHigh << 32 | raw.TimeLow;
			return new CounterSample (raw.FirstValue, raw.SecondValue, FileTimeTicksPerSecond, FileTimeTicksPerSecond, time, time, CounterType);
		}

		public void Dispose ()
		{
			if (query != IntPtr.Zero) {
				PdhCloseQuery (query);
				query = IntPtr.Zero;
			}
		}
	}
}
