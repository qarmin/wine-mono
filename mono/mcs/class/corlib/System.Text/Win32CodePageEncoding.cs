// Single byte, double byte and GB18030 code page encodings backed by the Win32 code page conversion functions, so that
// best fit mapping, unmappable characters and invalid byte handling are the ones of Windows.
// Used instead of the managed I18N tables when running on Windows (or Wine) and the system supports the code page.

using System.Runtime.InteropServices;
using System.Runtime.Serialization;

namespace System.Text
{
	internal static unsafe class Win32CodePages
	{
		const string Kernel32 = "kernel32.dll";
		const uint WC_NO_BEST_FIT_CHARS = 0x400;
		const uint MB_ERR_INVALID_CHARS = 8;
		const int GB18030 = 54936;

		[DllImport (Kernel32, SetLastError = true)]
		static extern int WideCharToMultiByte (uint codePage, uint flags, char* wideChars, int wideCount, byte* bytes, int byteCount, byte* defaultChar, int* usedDefault);

		[DllImport (Kernel32, SetLastError = true)]
		static extern int MultiByteToWideChar (uint codePage, uint flags, byte* bytes, int byteCount, char* wideChars, int wideCount);

		[DllImport (Kernel32, SetLastError = true)]
		static extern int GetCPInfo (uint codePage, byte* info);

		internal static Encoding TryCreate (int codePage)
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				return null;
			if (codePage >= 50000 && codePage != 51936 && codePage != 51949 && codePage != GB18030)
				return null;
			if (codePage == 42 || codePage == 51932)
				return null;
			try {
				byte* info = stackalloc byte [20];
				if (GetCPInfo ((uint) codePage, info) == 0)
					return null;
				uint max = *(uint*) info;
				if (max != 1 && max != 2 && !(max == 4 && codePage == GB18030))
					return null;
				// probe that the conversion functions really work for this code page (Wine may only know the CPINFO)
				byte probe = 0x41;
				char c;
				if (MultiByteToWideChar ((uint) codePage, 0, &probe, 1, &c, 1) != 1)
					return null;
				var lead = new bool [256];
				for (int i = 0; i < 12 && max > 1; i += 2) {
					for (int b = info [6 + i]; b != 0 && b <= info [7 + i]; b++)
						lead [b] = true;
				}
				if (max == 1)
					return new SBCSCodePageEncoding (codePage);
				if (max == 4) {
					for (int b = 0x81; b <= 0xfe; b++)
						lead [b] = true;
					return new GB18030CodePageEncoding (codePage, lead);
				}
				return new DBCSCodePageEncoding (codePage, lead);
			} catch (Exception) {
				return null;
			}
		}

		internal static bool FlagsAllowed (int codePage)
		{
			return codePage != 42 && codePage != GB18030 && codePage != 65000 && !(codePage >= 50220 && codePage <= 50229) && !(codePage >= 57002 && codePage <= 57011);
		}

		internal static int ToBytes (int codePage, char* chars, int count, byte* bytes, int capacity, bool noBestFit, out bool usedDefault)
		{
			int used = 0;
			int len;
			if (noBestFit && FlagsAllowed (codePage) && codePage != GB18030)
				len = WideCharToMultiByte ((uint) codePage, WC_NO_BEST_FIT_CHARS, chars, count, bytes, capacity, null, &used);
			else
				len = WideCharToMultiByte ((uint) codePage, 0, chars, count, bytes, capacity, null, null);
			usedDefault = used != 0;
			return len;
		}

		internal static int ToChars (int codePage, byte* bytes, int count, char* chars, int capacity, bool strict)
		{
			return MultiByteToWideChar ((uint) codePage, strict && FlagsAllowed (codePage) ? MB_ERR_INVALID_CHARS : 0, bytes, count, chars, capacity);
		}
	}

	[Serializable]
	internal abstract unsafe class Win32CodePageEncoding : EncodingNLS
	{
		readonly bool [] leadBytes;
		char [] singleByteMap;
		bool [] singleByteInvalid;

		protected Win32CodePageEncoding (int codePage, bool [] leadBytes) : base (codePage)
		{
			this.leadBytes = leadBytes;
		}

		internal virtual bool Gb18030Rules {
			get { return false; }
		}

		internal virtual int UnitLength (byte* p, int available)
		{
			return IsLead (*p) ? 2 : 1;
		}

		protected bool IsLead (byte b)
		{
			return leadBytes != null && leadBytes [b];
		}

		void EnsureSingleByteTables ()
		{
			if (singleByteInvalid != null)
				return;
			char [] map = new char [256];
			bool [] invalid = new bool [256];
			char* c = stackalloc char [2];
			byte* b = stackalloc byte [1];
			for (int i = 0; i < 256; i++) {
				*b = (byte) i;
				bool ok = Win32CodePages.ToChars (CodePage, b, 1, c, 2, false) == 1;
				map [i] = ok ? *c : '?';
				// undefined bytes come back as U+001A (EBCDIC) or U+0000 where the Framework tables have no mapping; 0x3F is the EBCDIC SUB
				invalid [i] = !ok || (i != 0 && *c == '\0') || (i != 0x1a && i != 0x3f && *c == '\u001a');
			}
			singleByteMap = map;
			singleByteInvalid = invalid;
		}

		bool NativeBestFit (EncoderNLS encoder)
		{
			return (encoder != null ? encoder.Fallback : EncoderFallback) is InternalEncoderBestFitFallback;
		}

		internal override unsafe int GetByteCount (char* chars, int charCount, EncoderNLS encoder)
		{
			return Encode (chars, charCount, null, 0, encoder);
		}

		internal override unsafe int GetBytes (char* chars, int charCount, byte* bytes, int byteCount, EncoderNLS encoder)
		{
			return Encode (chars, charCount, bytes, byteCount, encoder);
		}

		internal override unsafe int GetCharCount (byte* bytes, int count, DecoderNLS decoder)
		{
			return Decode (bytes, count, null, 0, decoder);
		}

		internal override unsafe int GetChars (byte* bytes, int byteCount, char* chars, int charCount, DecoderNLS decoder)
		{
			return Decode (bytes, byteCount, chars, charCount, decoder);
		}

		public override Decoder GetDecoder ()
		{
			return new Win32Decoder (this);
		}

		sealed class Win32Decoder : DecoderNLS
		{
			internal byte [] Leftover;

			internal Win32Decoder (Encoding encoding) : base (encoding)
			{
			}

			public override void Reset ()
			{
				Leftover = null;
				base.Reset ();
			}

			internal override bool HasState {
				get { return Leftover != null; }
			}
		}

		unsafe int Encode (char* chars, int charCount, byte* bytes, int byteCount, EncoderNLS encoder)
		{
			bool counting = bytes == null;
			bool nativeBestFit = NativeBestFit (encoder);
			char leftover = encoder != null ? encoder._charLeftOver : '\0';
			string excluded = nativeBestFit ? Win32BestFitExceptions.Get (CodePage) : null;
			char* cStart = chars;
			char* cEnd = chars + charCount;

			if (leftover == '\0' && (encoder == null || !encoder.InternalHasFallbackBuffer || encoder.FallbackBuffer.Remaining == 0)) {
				int n = charCount;
				char carry = '\0';
				if (encoder != null && !encoder.MustFlush && n > 0 && char.IsHighSurrogate (chars [n - 1])) {
					n--;
					carry = chars [n];
				}
				if (n == 0) {
					if (encoder != null) {
						encoder._charsUsed = charCount;
						encoder._charLeftOver = carry;
					}
					return 0;
				}
				bool usedDefault = false;
				bool hasExcluded = false;
				if (Gb18030Rules) {
					for (int i = 0; i < n && !hasExcluded; i++)
						hasExcluded = char.IsSurrogate (chars [i]);
				}
				if (excluded != null) {
					for (int i = 0; i < n && !hasExcluded; i++)
						hasExcluded = chars [i] >= 0x2000 && excluded.IndexOf (chars [i]) >= 0;
				}
				int len = hasExcluded ? 0 : Win32CodePages.ToBytes (CodePage, chars, n, bytes, counting ? 0 : byteCount, !nativeBestFit, out usedDefault);
				if (len > 0 && !usedDefault) {
					if (encoder != null) {
						encoder._charsUsed = charCount;
						encoder._charLeftOver = carry;
					}
					return len;
				}
			}

			byte* b = bytes;
			byte* bEnd = bytes + byteCount;
			int total = 0;
			EncoderFallbackBuffer fallbackBuffer = null;
			byte* unit = stackalloc byte [8];
			char* pair = stackalloc char [2];
			char* fcp = stackalloc char [1];

			while (chars < cEnd || leftover != '\0') {
				char* unitStart = chars;
				char c1, c2 = '\0';
				int units = 1;
				if (leftover != '\0') {
					c1 = leftover;
					leftover = '\0';
				} else {
					c1 = *chars++;
				}
				if (char.IsHighSurrogate (c1)) {
					if (chars < cEnd && char.IsLowSurrogate (*chars)) {
						c2 = *chars++;
						units = 2;
					} else if (chars >= cEnd && encoder != null && !encoder.MustFlush) {
						leftover = c1;
						break;
					}
				}

				pair [0] = c1;
				pair [1] = c2;
				bool usedDefault;
				int len = Win32CodePages.ToBytes (CodePage, pair, units, unit, 8, !nativeBestFit, out usedDefault);
				if (Gb18030Rules && units == 1 && char.IsSurrogate (c1))
					usedDefault = true;
				if (len > 0 && !usedDefault && excluded != null && units == 1 && excluded.IndexOf (c1) >= 0) {
					bool strictDefault;
					int strictLen = Win32CodePages.ToBytes (CodePage, pair, 1, unit, 8, true, out strictDefault);
					if (strictLen <= 0 || strictDefault) {
						unit [0] = 0x3f;
						len = 1;
					}
				}
				if (len > 0 && !usedDefault) {
					if (!counting) {
						if (b + len > bEnd) {
							chars = unitStart;
							ThrowBytesOverflow (encoder, b == bytes);
							break;
						}
						for (int i = 0; i < len; i++)
							*b++ = unit [i];
					}
					total += len;
					continue;
				}

				if (fallbackBuffer == null)
					fallbackBuffer = encoder != null ? encoder.FallbackBuffer : EncoderFallback.CreateFallbackBuffer ();
				int index = (int) (unitStart - cStart);
				if (units == 2)
					fallbackBuffer.Fallback (c1, c2, index);
				else
					fallbackBuffer.Fallback (c1, index);
				int fbLen = 0;
				var fbBytes = new byte [fallbackBuffer.Remaining * 4 + 8];
				char fc;
				while ((fc = fallbackBuffer.GetNextChar ()) != '\0') {
					*fcp = fc;
					bool fbDefault;
					int fl;
					fixed (byte* fbp = fbBytes) {
						fl = Win32CodePages.ToBytes (CodePage, fcp, 1, fbp + fbLen, fbBytes.Length - fbLen, true, out fbDefault);
					}
					if (fl <= 0 || fbDefault)
						throw new ArgumentException (String.Format ("Recursive fallback not allowed for character \\u{0:X4}.", (int) fc), "chars");
					fbLen += fl;
					if (fbLen + 8 > fbBytes.Length)
						Array.Resize (ref fbBytes, fbBytes.Length * 2);
				}
				if (!counting) {
					if (b + fbLen > bEnd) {
						chars = unitStart;
						fallbackBuffer.Reset ();
						ThrowBytesOverflow (encoder, b == bytes);
						break;
					}
					for (int i = 0; i < fbLen; i++)
						*b++ = fbBytes [i];
				}
				total += fbLen;
			}

			if (encoder != null) {
				encoder._charsUsed = (int) (chars - cStart) + (leftover != '\0' ? 1 : 0);
				encoder._charLeftOver = leftover;
			}
			return total;
		}

		unsafe int Decode (byte* bytes, int byteCount, char* chars, int charCount, DecoderNLS decoder)
		{
			bool counting = chars == null;
			Win32Decoder state = decoder as Win32Decoder;
			if (state != null && state.Leftover != null) {
				byte [] pending = state.Leftover;
				byte [] merged = new byte [byteCount + pending.Length];
				pending.CopyTo (merged, 0);
				for (int i = 0; i < byteCount; i++)
					merged [i + pending.Length] = bytes [i];
				state.Leftover = null;
				fixed (byte* mp = merged) {
					int r = Decode (mp, merged.Length, chars, charCount, decoder);
					decoder._bytesUsed = Math.Max (0, decoder._bytesUsed - pending.Length);
					return r;
				}
			}

			byte* bStart = bytes;
			int n = byteCount;
			byte [] carry = null;
			if (leadBytes != null && decoder != null && !decoder.MustFlush) {
				int i = 0;
				while (i < n) {
					int unitLen = UnitLength (bytes + i, n - i);
					if (i + unitLen > n) {
						carry = new byte [n - i];
						for (int j = 0; j < carry.Length; j++)
							carry [j] = bytes [i + j];
						n = i;
						break;
					}
					i += unitLen;
				}
			}

			if (n == 0) {
				if (decoder != null) {
					decoder._bytesUsed = byteCount;
					if (state != null)
						state.Leftover = carry;
				}
				return 0;
			}

			if (leadBytes == null) {
				EnsureSingleByteTables ();
				bool clean = true;
				for (int i = 0; i < n && clean; i++)
					clean = !singleByteInvalid [bytes [i]];
				if (clean && (counting || charCount >= n)) {
					if (!counting) {
						char [] map = singleByteMap;
						for (int i = 0; i < n; i++)
							chars [i] = map [bytes [i]];
					}
					if (decoder != null)
						decoder._bytesUsed = byteCount;
					return n;
				}
			} else if (!Gb18030Rules) {
				char [] temp = counting ? new char [n * 2] : null;
				int len;
				fixed (char* tp = temp) {
					len = Win32CodePages.ToChars (CodePage, bytes, n, counting ? tp : chars, counting ? n * 2 : charCount, true);
				}
				if (len > 0) {
					int inSpecial = 0, outSpecial = 0;
					for (int i = 0; i < n; i++)
						if (bytes [i] == 0 || bytes [i] == 0x1a)
							inSpecial++;
					for (int i = 0; i < len; i++) {
						char ch = counting ? temp [i] : chars [i];
						if (ch == '\0' || ch == '\u001a')
							outSpecial++;
					}
					if (inSpecial == outSpecial) {
						if (decoder != null) {
							decoder._bytesUsed = byteCount;
							if (state != null)
								state.Leftover = carry;
						}
						return len;
					}
				}
			}

			char* c = chars;
			char* cEnd = chars + charCount;
			int total = 0;
			DecoderFallbackBuffer fallbackBuffer = null;
			char* unit = stackalloc char [4];
			byte* pb = bytes;
			byte* pbEnd = bytes + n;
			bool bestFit = (decoder != null ? decoder.Fallback : DecoderFallback) is InternalDecoderBestFitFallback;

			while (pb < pbEnd) {
				byte b0 = *pb;
				int take = 1;
				int len2 = 0;
				if (IsLead (b0)) {
					take = UnitLength (pb, (int) (pbEnd - pb));
					if (pb + take <= pbEnd) {
						len2 = Win32CodePages.ToChars (CodePage, pb, take, unit, 4, true);
						if (len2 <= 0 && bestFit)
							len2 = Win32CodePages.ToChars (CodePage, pb, take, unit, 4, false) > 0 ? 1 : 0;
					} else {
						take = (int) (pbEnd - pb);
						if (bestFit)
							len2 = Win32CodePages.ToChars (CodePage, pb, 1, unit, 4, false);
					}
				} else {
					len2 = Win32CodePages.ToChars (CodePage, pb, 1, unit, 4, false);
					if (Gb18030Rules && b0 >= 0x80)
						len2 = 0;
				}
				if (Gb18030Rules && len2 > 0 && unit [0] == '?' && b0 != '?')
					len2 = 0;

				if (len2 == 1 && leadBytes == null) {
					EnsureSingleByteTables ();
					if (singleByteInvalid [b0])
						len2 = 0;
				} else if (len2 == 1 && b0 != 0 && unit [0] == '\0') {
					len2 = 0;
				}

				if (len2 > 0) {
					if (!counting) {
						if (c + len2 > cEnd) {
							ThrowCharsOverflow (decoder, c == chars);
							break;
						}
						for (int i = 0; i < len2; i++)
							*c++ = unit [i];
					}
					total += len2;
					pb += take;
					continue;
				}

				if (fallbackBuffer == null)
					fallbackBuffer = decoder != null ? decoder.FallbackBuffer : DecoderFallback.CreateFallbackBuffer ();
				byte [] unknown = new byte [take];
				for (int i = 0; i < take; i++)
					unknown [i] = pb [i];
				int fbLen = 0;
				if (fallbackBuffer.Fallback (unknown, (int) (pb - bStart))) {
					var list = new char [fallbackBuffer.Remaining + 1];
					char fc;
					while ((fc = fallbackBuffer.GetNextChar ()) != '\0') {
						if (fbLen == list.Length)
							Array.Resize (ref list, list.Length * 2);
						list [fbLen++] = fc;
					}
					if (!counting) {
						if (c + fbLen > cEnd) {
							fallbackBuffer.Reset ();
							ThrowCharsOverflow (decoder, c == chars);
							break;
						}
						for (int i = 0; i < fbLen; i++)
							*c++ = list [i];
					}
				}
				total += fbLen;
				pb += take;
			}

			if (decoder != null) {
				bool done = pb == pbEnd;
				decoder._bytesUsed = (int) (pb - bStart) + (done && carry != null ? carry.Length : 0);
				if (state != null)
					state.Leftover = done ? carry : null;
			}
			return total;
		}
	}

	[Serializable]
	internal sealed class SBCSCodePageEncoding : Win32CodePageEncoding
	{
		internal SBCSCodePageEncoding (int codePage) : base (codePage, null)
		{
		}

		public override bool IsSingleByte {
			get { return true; }
		}

		public override int GetMaxByteCount (int charCount)
		{
			if (charCount < 0)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long byteCount = (long) charCount + 1;
			if (EncoderFallback.MaxCharCount > 1)
				byteCount *= EncoderFallback.MaxCharCount;
			if (byteCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_GetByteCountOverflow"));
			return (int) byteCount;
		}

		public override int GetMaxCharCount (int byteCount)
		{
			if (byteCount < 0)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long charCount = (long) byteCount;
			if (DecoderFallback.MaxCharCount > 1)
				charCount *= DecoderFallback.MaxCharCount;
			if (charCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_GetCharCountOverflow"));
			return (int) charCount;
		}
	}

	[Serializable]
	internal sealed class DBCSCodePageEncoding : Win32CodePageEncoding
	{
		internal DBCSCodePageEncoding (int codePage, bool [] leadBytes) : base (codePage, leadBytes)
		{
		}

		public override int GetMaxByteCount (int charCount)
		{
			if (charCount < 0)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long byteCount = (long) charCount + 1;
			if (EncoderFallback.MaxCharCount > 1)
				byteCount *= EncoderFallback.MaxCharCount;
			byteCount *= 2;
			if (byteCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_GetByteCountOverflow"));
			return (int) byteCount;
		}

		public override int GetMaxCharCount (int byteCount)
		{
			if (byteCount < 0)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long charCount = (long) byteCount + 1;
			if (DecoderFallback.MaxCharCount > 1)
				charCount *= DecoderFallback.MaxCharCount;
			if (charCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_GetCharCountOverflow"));
			return (int) charCount;
		}
	}

	[Serializable]
	internal sealed class GB18030CodePageEncoding : Win32CodePageEncoding
	{
		internal GB18030CodePageEncoding (int codePage, bool [] leadBytes) : base (codePage, leadBytes)
		{
			encoderFallback = new EncoderReplacementFallback ();
			decoderFallback = new DecoderReplacementFallback ();
		}

		internal override bool Gb18030Rules {
			get { return true; }
		}

		internal override unsafe int UnitLength (byte* p, int available)
		{
			if (!IsLead (*p))
				return 1;
			if (available < 2)
				return 2;
			byte trail = p [1];
			if (trail >= 0x30 && trail <= 0x39)
				return 4;
			return trail >= 0x40 && trail != 0x7f && trail != 0xff ? 2 : 1;
		}

		public override int GetMaxByteCount (int charCount)
		{
			if (charCount < 0)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long byteCount = (long) charCount + 1;
			if (EncoderFallback.MaxCharCount > 1)
				byteCount *= EncoderFallback.MaxCharCount;
			byteCount *= 4;
			if (byteCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("charCount", Environment.GetResourceString ("ArgumentOutOfRange_GetByteCountOverflow"));
			return (int) byteCount;
		}

		public override int GetMaxCharCount (int byteCount)
		{
			if (byteCount < 0)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_NeedNonNegNum"));
			long charCount = (long) byteCount + 3;
			if (DecoderFallback.MaxCharCount > 1)
				charCount *= DecoderFallback.MaxCharCount;
			if (charCount > 0x7fffffff)
				throw new ArgumentOutOfRangeException ("byteCount", Environment.GetResourceString ("ArgumentOutOfRange_GetCharCountOverflow"));
			return (int) charCount;
		}
	}
}
