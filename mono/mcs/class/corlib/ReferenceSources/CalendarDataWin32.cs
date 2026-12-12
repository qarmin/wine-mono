// Calendar data from the Windows locale database, like the Framework (EnumCalendarInfoExEx / GetCalendarInfoEx).
// The tables compiled into the runtime only hold the data of the default calendar of every culture.

using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace System.Globalization
{
	partial class CalendarData
	{
		const uint CAL_SCALNAME = 2, CAL_SSHORTDATE = 5, CAL_SLONGDATE = 6, CAL_SDAYNAME1 = 7, CAL_SABBREVDAYNAME1 = 14, CAL_SMONTHNAME1 = 21,
			CAL_SMONTHNAME13 = 33, CAL_SABBREVMONTHNAME1 = 34, CAL_SABBREVMONTHNAME13 = 46, CAL_SYEARMONTH = 47, CAL_SSHORTESTDAYNAME1 = 49, CAL_SERASTRING = 4, CAL_SABBREVERASTRING = 57,
			CAL_RETURN_GENITIVE_NAMES = 0x10000000, CAL_NOUSEROVERRIDE = 0x80000000;

		[UnmanagedFunctionPointer (CallingConvention.StdCall, CharSet = CharSet.Unicode)]
		delegate int CalInfoEnumProcExEx ([MarshalAs (UnmanagedType.LPWStr)] string info, uint calendar, IntPtr reserved, IntPtr param);

		[DllImport ("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern int GetCalendarInfoEx (string locale, uint calendar, string reserved, uint calType, StringBuilder data, int count, IntPtr value);

		[DllImport ("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern int EnumCalendarInfoExEx (CalInfoEnumProcExEx proc, string locale, uint calendar, string reserved, uint calType, IntPtr param);

		static string WinString (string locale, int calendarId, uint type)
		{
			var sb = new StringBuilder (256);
			if (GetCalendarInfoEx (locale, (uint) calendarId, null, type | CAL_NOUSEROVERRIDE, sb, sb.Capacity, IntPtr.Zero) <= 0)
				return null;
			return sb.ToString ();
		}

		static string [] WinStrings (string locale, int calendarId, uint type)
		{
			var list = new List<string> ();
			CalInfoEnumProcExEx proc = (s, c, r, p) => { list.Add (s); return 1; };
			if (EnumCalendarInfoExEx (proc, locale, (uint) calendarId, null, type | CAL_NOUSEROVERRIDE, IntPtr.Zero) == 0 || list.Count == 0)
				return null;
			GC.KeepAlive (proc);
			return list.ToArray ();
		}

		static string [] WinNames (string locale, int calendarId, uint first, int count, uint flags, bool sundayFirst)
		{
			var result = new string [count];
			for (int i = 0; i < count; i++) {
				string s = WinString (locale, calendarId, (first + (uint) i) | flags);
				if (s == null)
					return null;
				result [sundayFirst ? (i + 1) % 7 : i] = s;
			}
			return result;
		}

		static bool FillFromWindows (CalendarData data, string localeName, int calendarId)
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT || calendarId > 23 || calendarId == 14 || calendarId == 15 || calendarId == 20 || calendarId == 21)
				return false;
			try {
				string s = WinString (localeName, calendarId, CAL_SCALNAME);
				if (s == null)
					return false;
				data.sNativeName = s;
				string [] a;
				if ((a = WinStrings (localeName, calendarId, CAL_SSHORTDATE)) != null) data.saShortDates = a;
				if ((a = WinStrings (localeName, calendarId, CAL_SLONGDATE)) != null) data.saLongDates = a;
				if ((a = WinStrings (localeName, calendarId, CAL_SYEARMONTH)) != null) data.saYearMonths = a;
				if ((a = WinNames (localeName, calendarId, CAL_SDAYNAME1, 7, 0, true)) != null) data.saDayNames = a;
				if ((a = WinNames (localeName, calendarId, CAL_SABBREVDAYNAME1, 7, 0, true)) != null) data.saAbbrevDayNames = a;
				if ((a = WinNames (localeName, calendarId, CAL_SSHORTESTDAYNAME1, 7, 0, true)) != null) data.saSuperShortDayNames = a;
				if ((CalendarId) calendarId == CalendarId.GREGORIAN || (CalendarId) calendarId == CalendarId.PERSIAN) {
					if ((a = WinStrings (localeName, calendarId, CAL_SERASTRING)) != null) data.saEraNames = a;
					if ((a = WinStrings (localeName, calendarId, CAL_SABBREVERASTRING)) != null) data.saAbbrevEraNames = a;
				}
				if ((a = MonthNames (localeName, calendarId, CAL_SMONTHNAME1, CAL_SMONTHNAME13, 0)) != null) data.saMonthNames = a;
				if ((a = MonthNames (localeName, calendarId, CAL_SABBREVMONTHNAME1, CAL_SABBREVMONTHNAME13, 0)) != null) data.saAbbrevMonthNames = a;
				if ((a = MonthNames (localeName, calendarId, CAL_SMONTHNAME1, CAL_SMONTHNAME13, CAL_RETURN_GENITIVE_NAMES)) != null) data.saMonthGenitiveNames = a;
				if ((a = MonthNames (localeName, calendarId, CAL_SABBREVMONTHNAME1, CAL_SABBREVMONTHNAME13, CAL_RETURN_GENITIVE_NAMES)) != null) data.saAbbrevMonthGenitiveNames = a;
				data.saLeapYearMonthNames = (CalendarId) calendarId == CalendarId.HEBREW ? data.saMonthNames : null;
				return true;
			} catch (Exception) {
				return false;
			}
		}

		static string [] MonthNames (string locale, int calendarId, uint first, uint thirteenth, uint flags)
		{
			var result = new string [13];
			for (int i = 0; i < 12; i++) {
				if ((result [i] = WinString (locale, calendarId, (first + (uint) i) | flags)) == null)
					return null;
			}
			result [12] = WinString (locale, calendarId, thirteenth | flags) ?? "";
			return result;
		}
	}
}
