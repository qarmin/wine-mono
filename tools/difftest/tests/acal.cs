using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

// Calendars (all System.Globalization calendars: ranges, arithmetic, leap years, week rules, eras, exception texts) and DateTimeFormatInfo / DateTime with non-Gregorian calendars.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static string D(DateTime d) { return d.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture); }
    static string Ex(Func<object> f) { try { return Convert.ToString(f(), CultureInfo.InvariantCulture); } catch (Exception e) { return "!" + e.GetType().Name + ":" + e.Message; } }
    static string Join<T>(IEnumerable<T> x) { return string.Join(",", x.Select(o => Convert.ToString(o, CultureInfo.InvariantCulture)).ToArray()); }
    static void Main() {
        Console.SetOut(new System.IO.StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        var cals = new Dictionary<string, Func<Calendar>> {
            { "gregorian", () => new GregorianCalendar() }, { "greg.arabic", () => new GregorianCalendar(GregorianCalendarTypes.Arabic) },
            { "greg.mefr", () => new GregorianCalendar(GregorianCalendarTypes.MiddleEastFrench) }, { "greg.us", () => new GregorianCalendar(GregorianCalendarTypes.USEnglish) },
            { "greg.xlit", () => new GregorianCalendar(GregorianCalendarTypes.TransliteratedFrench) }, { "hijri", () => new HijriCalendar() },
            { "umalqura", () => new UmAlQuraCalendar() }, { "hebrew", () => new HebrewCalendar() }, { "japanese", () => new JapaneseCalendar() },
            { "jlunisolar", () => new JapaneseLunisolarCalendar() }, { "korean", () => new KoreanCalendar() }, { "klunisolar", () => new KoreanLunisolarCalendar() },
            { "taiwan", () => new TaiwanCalendar() }, { "tlunisolar", () => new TaiwanLunisolarCalendar() }, { "thai", () => new ThaiBuddhistCalendar() },
            { "persian", () => new PersianCalendar() }, { "julian", () => new JulianCalendar() }, { "chlunisolar", () => new ChineseLunisolarCalendar() },
        };
        foreach (var kv in cals) {
            string n = kv.Key; Func<Calendar> mk = kv.Value;
            Case("cal." + n + ".props", () => { var c = mk(); return c.GetType().Name + "|" + c.MinSupportedDateTime.Ticks + "|" + c.MaxSupportedDateTime.Ticks + "|" + c.AlgorithmType + "|" + Join(c.Eras) + "|" + c.TwoDigitYearMax + "|" + c.IsReadOnly; });
            var dates = new[] { new DateTime(1, 1, 1), new DateTime(1582, 10, 4), new DateTime(1582, 10, 15), new DateTime(1900, 1, 1), new DateTime(1912, 7, 30), new DateTime(1926, 12, 25), new DateTime(1989, 1, 7), new DateTime(1989, 1, 8), new DateTime(2000, 2, 29), new DateTime(2019, 4, 30), new DateTime(2019, 5, 1), new DateTime(2024, 12, 31), new DateTime(2077, 11, 16), new DateTime(2100, 3, 1), new DateTime(9999, 12, 31) };
            int di = 0;
            foreach (var dt in dates) {
                var d = dt;
                Case("cal." + n + ".fields." + (di++), () => {
                    var c = mk();
                    if (d < c.MinSupportedDateTime || d > c.MaxSupportedDateTime) return Ex(() => c.GetYear(d));
                    int y = c.GetYear(d), m = c.GetMonth(d), e = c.GetEra(d);
                    return string.Join(",", new object[] { e, y, m, c.GetDayOfMonth(d), c.GetDayOfWeek(d), c.GetDayOfYear(d), c.GetMonthsInYear(y, e), c.GetDaysInYear(y, e), c.GetDaysInMonth(y, m, e), c.IsLeapYear(y, e), c.IsLeapMonth(y, m, e), c.GetWeekOfYear(d, CalendarWeekRule.FirstDay, DayOfWeek.Sunday), c.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday), c.GetWeekOfYear(d, CalendarWeekRule.FirstFullWeek, DayOfWeek.Saturday), c.GetLeapMonth(y, e), Ex(() => D(c.AddMonths(d.Date, 1))), Ex(() => D(c.AddYears(d.Date, 1))), Ex(() => D(c.AddDays(d, 400))), c.ToFourDigitYear(y % 100) });
                });
            }
            Case("cal." + n + ".add.neg", () => { var c = mk(); var d = new DateTime(2001, 3, 31, 12, 0, 0); return D(c.AddMonths(d, -13)) + "|" + D(c.AddYears(d, -3)) + "|" + D(c.AddWeeks(d, -5)) + "|" + D(c.AddHours(d, 30)) + "|" + D(c.AddMilliseconds(d, 1.5)); });
            Case("cal." + n + ".add.overflow", () => mk().AddYears(mk().MaxSupportedDateTime, 1));
            Case("cal." + n + ".add.underflow", () => mk().AddMonths(mk().MinSupportedDateTime, -1));
            Case("cal." + n + ".add.months.big", () => mk().AddMonths(new DateTime(2000, 1, 1), 200000));
            Case("cal." + n + ".todatetime", () => { var c = mk(); return D(c.ToDateTime(2, 3, 4, 5, 6, 7, 8, c.Eras[0])); });
            Case("cal." + n + ".todatetime.badmonth", () => mk().ToDateTime(5, 14, 4, 5, 6, 7, 8));
            Case("cal." + n + ".todatetime.badday", () => mk().ToDateTime(5, 2, 40, 5, 6, 7, 8));
            Case("cal." + n + ".todatetime.badhour", () => mk().ToDateTime(5, 2, 4, 25, 6, 7, 8));
            Case("cal." + n + ".todatetime.badms", () => mk().ToDateTime(5, 2, 4, 5, 6, 7, 1000));
            Case("cal." + n + ".todatetime.badera", () => mk().ToDateTime(5, 2, 4, 5, 6, 7, 8, 77));
            Case("cal." + n + ".todatetime.year0", () => mk().ToDateTime(0, 1, 1, 0, 0, 0, 0));
            Case("cal." + n + ".todatetime.year9999", () => mk().ToDateTime(9999, 1, 1, 0, 0, 0, 0));
            Case("cal." + n + ".daysinmonth.bad", () => mk().GetDaysInMonth(5, 13));
            Case("cal." + n + ".daysinyear.bad", () => mk().GetDaysInYear(99999));
            Case("cal." + n + ".monthsinyear.bad", () => mk().GetMonthsInYear(0));
            Case("cal." + n + ".isleapday.bad", () => mk().IsLeapDay(5, 3, 40));
            Case("cal." + n + ".isleapyear.bad", () => mk().IsLeapYear(-5));
            Case("cal." + n + ".leapyears", () => { var c = mk(); var e = c.Eras[0]; return string.Join("", Enumerable.Range(1, 99).Select(y => Ex(() => c.IsLeapYear(y, e) ? "1" : "0").StartsWith("!") ? "x" : (c.IsLeapYear(y, e) ? "1" : "0")).ToArray()); });
            Case("cal." + n + ".monthlengths", () => { var c = mk(); var e = c.Eras[0]; var l = new List<string>(); for (int y = 3; y < 8; y++) { int mi = c.GetMonthsInYear(y, e); for (int m = 1; m <= mi; m++) l.Add(c.GetDaysInMonth(y, m, e).ToString()); l.Add("/"); } return string.Join(",", l.ToArray()); });
            Case("cal." + n + ".twodigit.set", () => { var c = mk(); c.TwoDigitYearMax = 2049; return c.TwoDigitYearMax + "|" + c.ToFourDigitYear(49) + "|" + c.ToFourDigitYear(50); });
            Case("cal." + n + ".twodigit.set99", () => { var c = mk(); c.TwoDigitYearMax = 99; return c.TwoDigitYearMax; });
            Case("cal." + n + ".twodigit.set20000", () => { var c = mk(); c.TwoDigitYearMax = 20000; return c.TwoDigitYearMax; });
            Case("cal." + n + ".fouryear.bad", () => mk().ToFourDigitYear(-1));
            Case("cal." + n + ".fouryear.big", () => mk().ToFourDigitYear(100000));
            Case("cal." + n + ".clone", () => { var c = mk(); var cc = (Calendar)c.Clone(); return cc.GetType().Name + "|" + cc.IsReadOnly + "|" + Calendar.ReadOnly(c).IsReadOnly + "|" + Calendar.ReadOnly(c).Equals(c); });
            Case("cal." + n + ".readonly.set", () => { var c = Calendar.ReadOnly(mk()); c.TwoDigitYearMax = 2040; return "ok"; });
            Case("cal." + n + ".weekofyear.badrule", () => mk().GetWeekOfYear(new DateTime(2000, 1, 1), (CalendarWeekRule)5, DayOfWeek.Sunday));
            Case("cal." + n + ".weekofyear.badday", () => mk().GetWeekOfYear(new DateTime(2000, 1, 1), CalendarWeekRule.FirstDay, (DayOfWeek)9));
            Case("cal." + n + ".weekofyear.sweep", () => { var c = mk(); var l = new List<int>(); var d = new DateTime(2019, 12, 20); for (int i = 0; i < 24; i++) { l.Add(c.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday)); d = d.AddDays(1); } return Join(l); });
            Case("cal." + n + ".sweep.roundtrip", () => { var c = mk(); var sb = new StringBuilder(); var d = c.MinSupportedDateTime.Date; var end = c.MaxSupportedDateTime; int cnt = 0; int step = Math.Max(1, (int)((end - d).Days / 400)); for (var x = d; x <= end && cnt < 400; cnt++) { try { int e = c.GetEra(x), y = c.GetYear(x), m = c.GetMonth(x), dd = c.GetDayOfMonth(x); var back = c.ToDateTime(y, m, dd, 0, 0, 0, 0, e); if (back != x.Date) sb.Append(x.ToString("yyyyMMdd") + ">" + back.ToString("yyyyMMdd") + ";"); } catch (Exception ex) { sb.Append(x.ToString("yyyyMMdd") + "!" + ex.GetType().Name + ";"); } if ((end - x).Days < step) break; x = x.AddDays(step); } return sb.ToString(); });
            Case("cal." + n + ".sweep.fields", () => { var c = mk(); var sb = new StringBuilder(); var d = c.MinSupportedDateTime.Date; var end = c.MaxSupportedDateTime; int cnt = 0; int step = Math.Max(1, (int)((end - d).Days / 300)); for (var x = d; x <= end && cnt < 300; cnt++) { try { sb.Append(c.GetEra(x) + "." + c.GetYear(x) + "." + c.GetMonth(x) + "." + c.GetDayOfMonth(x) + "." + c.GetDayOfYear(x) + ";"); } catch (Exception) { sb.Append("!"); } if ((end - x).Days < step + 7) break; x = x.AddDays(step + (cnt % 7)); } return System.Security.Cryptography.MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(sb.ToString())).Aggregate("", (a, b) => a + b.ToString("x2")); });
        }
        Case("greg.bad.type", () => new GregorianCalendar((GregorianCalendarTypes)99));
        Case("greg.set.type", () => { var c = new GregorianCalendar(); c.CalendarType = GregorianCalendarTypes.Arabic; return c.CalendarType; });
        Case("greg.set.type.bad", () => { var c = new GregorianCalendar(); c.CalendarType = (GregorianCalendarTypes)5; return c.CalendarType; });
        Case("hijri.adjust", () => { var c = new HijriCalendar(); c.HijriAdjustment = 2; return D(c.ToDateTime(1445, 1, 1, 0, 0, 0, 0)) + "|" + c.HijriAdjustment; });
        Case("hijri.adjust.bad", () => { var c = new HijriCalendar(); c.HijriAdjustment = 3; return c.HijriAdjustment; });
        Case("hijri.adjust.neg", () => { var c = new HijriCalendar(); c.HijriAdjustment = -2; return D(c.ToDateTime(1445, 1, 1, 0, 0, 0, 0)); });
        Case("hijri.leap", () => { var c = new HijriCalendar(); return string.Join("", Enumerable.Range(1400, 30).Select(y => c.IsLeapYear(y) ? "1" : "0").ToArray()); });
        Case("hijri.month30", () => { var c = new HijriCalendar(); return string.Join("", Enumerable.Range(1, 12).Select(m => c.GetDaysInMonth(1445, m) == 30 ? "1" : "0").ToArray()); });
        Case("umalqura.range", () => { var c = new UmAlQuraCalendar(); return D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime) + "|" + c.GetYear(c.MinSupportedDateTime) + "|" + c.GetYear(c.MaxSupportedDateTime); });
        Case("umalqura.months", () => { var c = new UmAlQuraCalendar(); var sb = new StringBuilder(); for (int y = 1318; y < 1500; y += 11) for (int m = 1; m <= 12; m++) sb.Append(c.GetDaysInMonth(y, m) - 29); return sb.ToString(); });
        Case("umalqura.todatetime.edge", () => { var c = new UmAlQuraCalendar(); return D(c.ToDateTime(1500, 12, 29, 0, 0, 0, 0)) + "|" + D(c.ToDateTime(1318, 1, 1, 0, 0, 0, 0)); });
        Case("umalqura.todatetime.past", () => new UmAlQuraCalendar().ToDateTime(1317, 1, 1, 0, 0, 0, 0));
        Case("hebrew.months", () => { var c = new HebrewCalendar(); var sb = new StringBuilder(); for (int y = 5770; y < 5790; y++) sb.Append(c.GetMonthsInYear(y) + ":" + c.GetDaysInYear(y) + ":" + (c.IsLeapYear(y) ? 1 : 0) + ";"); return sb.ToString(); });
        Case("hebrew.monthdays", () => { var c = new HebrewCalendar(); var sb = new StringBuilder(); for (int y = 5782; y <= 5784; y++) { for (int m = 1; m <= c.GetMonthsInYear(y); m++) sb.Append(c.GetDaysInMonth(y, m) + ","); sb.Append("/"); } return sb.ToString(); });
        Case("hebrew.leapmonth", () => { var c = new HebrewCalendar(); return c.GetLeapMonth(5784) + "|" + c.GetLeapMonth(5783) + "|" + c.IsLeapMonth(5784, 7) + "|" + c.IsLeapMonth(5784, 6); });
        Case("hebrew.addmonths.leap", () => { var c = new HebrewCalendar(); var d = c.ToDateTime(5784, 5, 30, 0, 0, 0, 0); return D(c.AddMonths(d, 1)) + "|" + D(c.AddMonths(d, 13)) + "|" + D(c.AddYears(d, 1)); });
        Case("hebrew.range", () => { var c = new HebrewCalendar(); return D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime); });
        Case("hebrew.twodigit", () => { var c = new HebrewCalendar(); return c.TwoDigitYearMax + "|" + c.ToFourDigitYear(84) + "|" + c.ToFourDigitYear(5784); });
        Case("hebrew.todatetime.bad", () => new HebrewCalendar().ToDateTime(5784, 6, 30, 0, 0, 0, 0));
        Case("persian.months", () => { var c = new PersianCalendar(); return Join(Enumerable.Range(1, 12).Select(m => c.GetDaysInMonth(1403, m))) + "|" + string.Join("", Enumerable.Range(1370, 40).Select(y => c.IsLeapYear(y) ? "1" : "0").ToArray()); });
        Case("persian.range", () => { var c = new PersianCalendar(); return D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime) + "|" + c.GetYear(c.MaxSupportedDateTime); });
        Case("japanese.eras", () => Join(new JapaneseCalendar().Eras));
        Case("japanese.eranames", () => { var ci = new CultureInfo("ja-JP"); var l = new List<string>(); foreach (var e in new JapaneseCalendar().Eras) l.Add(ci.DateTimeFormat.GetEraName(e) + "/" + ci.DateTimeFormat.GetAbbreviatedEraName(e)); return string.Join(",", l.ToArray()); });
        Case("japanese.era.boundaries", () => { var c = new JapaneseCalendar(); var l = new List<string>(); foreach (var d in new[] { new DateTime(1868, 9, 7), new DateTime(1868, 9, 8), new DateTime(1912, 7, 29), new DateTime(1912, 7, 30), new DateTime(1926, 12, 24), new DateTime(1926, 12, 25), new DateTime(1989, 1, 7), new DateTime(1989, 1, 8), new DateTime(2019, 4, 30), new DateTime(2019, 5, 1) }) l.Add(Ex(() => c.GetEra(d) + ":" + c.GetYear(d))); return string.Join(",", l.ToArray()); });
        Case("japanese.todatetime.era", () => { var c = new JapaneseCalendar(); return D(c.ToDateTime(1, 5, 1, 0, 0, 0, 0, 4)) + "|" + D(c.ToDateTime(31, 4, 30, 0, 0, 0, 0, 4)); });
        Case("japanese.todatetime.era.bad", () => new JapaneseCalendar().ToDateTime(31, 5, 1, 0, 0, 0, 0, 4));
        Case("japanese.todatetime.era.year0", () => new JapaneseCalendar().ToDateTime(0, 5, 1, 0, 0, 0, 0, 4));
        Case("japanese.todatetime.eranum.bad", () => new JapaneseCalendar().ToDateTime(1, 5, 1, 0, 0, 0, 0, 9));
        Case("japanese.daysinyear.era", () => { var c = new JapaneseCalendar(); return c.GetDaysInYear(1, 4) + "|" + c.GetDaysInYear(31, 4) + "|" + c.GetMonthsInYear(1, 4) + "|" + c.GetMonthsInYear(31, 4); });
        Case("japanese.daysinmonth.era", () => { var c = new JapaneseCalendar(); return c.GetDaysInMonth(31, 4, 4) + "|" + c.GetDaysInMonth(1, 5, 4); });
        Case("japanese.fouryear", () => { var c = new JapaneseCalendar(); return c.ToFourDigitYear(5) + "|" + c.ToFourDigitYear(99) + "|" + c.ToFourDigitYear(1) + "|" + c.TwoDigitYearMax; });
        Case("japanese.addyears.era", () => { var c = new JapaneseCalendar(); var d = new DateTime(2019, 4, 30); return D(c.AddYears(d, 1)) + "|" + D(c.AddMonths(d, 1)); });
        Case("japanese.format.ja", () => { var ci = (CultureInfo)new CultureInfo("ja-JP").Clone(); ci.DateTimeFormat.Calendar = new JapaneseCalendar(); var l = new List<string>(); foreach (var d in new[] { new DateTime(1989, 1, 7), new DateTime(1989, 1, 8), new DateTime(2019, 4, 30), new DateTime(2019, 5, 1), new DateTime(2024, 6, 1) }) l.Add(d.ToString("gg yy/MM/dd", ci) + "|" + d.ToString("D", ci) + "|" + d.ToString("ggg y", ci)); return string.Join(";", l.ToArray()); });
        Case("japanese.parse.ja", () => { var ci = (CultureInfo)new CultureInfo("ja-JP").Clone(); ci.DateTimeFormat.Calendar = new JapaneseCalendar(); var l = new List<string>(); foreach (var s in new[] { "平成31年4月30日", "令和1年5月1日", "H31/04/30", "R01/05/01", "昭和64年1月7日", "平成元年1月8日", "令和元年5月1日", "S64/01/07" }) { DateTime r; l.Add(DateTime.TryParse(s, ci, DateTimeStyles.None, out r) ? D(r) : "fail"); } return string.Join(";", l.ToArray()); });
        Case("korean.range", () => { var c = new KoreanCalendar(); return D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime) + "|" + c.GetYear(new DateTime(2000, 1, 1)) + "|" + c.TwoDigitYearMax; });
        Case("taiwan.eras", () => { var c = new TaiwanCalendar(); return c.GetYear(new DateTime(2000, 1, 1)) + "|" + D(c.MinSupportedDateTime) + "|" + c.TwoDigitYearMax + "|" + c.ToFourDigitYear(5); });
        Case("thai.range", () => { var c = new ThaiBuddhistCalendar(); return c.GetYear(new DateTime(2000, 1, 1)) + "|" + c.TwoDigitYearMax + "|" + c.ToFourDigitYear(43); });
        Case("julian.edge", () => { var c = new JulianCalendar(); var d = new DateTime(1582, 10, 14); return c.GetYear(d) + "," + c.GetMonth(d) + "," + c.GetDayOfMonth(d) + "|" + c.IsLeapYear(1900) + "|" + c.IsLeapYear(1500) + "|" + c.GetDaysInMonth(1900, 2); });
        Case("lunisolar.months", () => { var c = new ChineseLunisolarCalendar(); var sb = new StringBuilder(); for (int y = 4710; y < 4725; y++) sb.Append(c.GetMonthsInYear(y, 1) + ":" + c.GetDaysInYear(y, 1) + ":" + c.GetLeapMonth(y, 1) + ";"); return sb.ToString(); });
        Case("lunisolar.range", () => { var c = new ChineseLunisolarCalendar(); return D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime); });
        Case("lunisolar.sexagenary", () => { var c = new ChineseLunisolarCalendar(); var y = c.GetSexagenaryYear(new DateTime(2024, 3, 1)); return c.GetCelestialStem(1) + "," + c.GetCelestialStem(10) + "," + y + "," + c.GetTerrestrialBranch(y) + "," + c.GetCelestialStem(y); });
        Case("lunisolar.sexagenary.bad", () => new ChineseLunisolarCalendar().GetCelestialStem(0));
        Case("lunisolar.sexagenary.bad2", () => new ChineseLunisolarCalendar().GetTerrestrialBranch(61));
        Case("lunisolar.sexagenary.date.range", () => new ChineseLunisolarCalendar().GetSexagenaryYear(new DateTime(1800, 1, 1)));
        Case("lunisolar.todatetime", () => { var c = new ChineseLunisolarCalendar(); var l = new List<string>(); for (int m = 1; m <= 13; m++) l.Add(Ex(() => D(c.ToDateTime(4721, m, 1, 0, 0, 0, 0, 1)).Substring(0, 10))); return string.Join(",", l.ToArray()); });
        Case("lunisolar.japanese.era", () => { var c = new JapaneseLunisolarCalendar(); return Join(c.Eras) + "|" + c.GetYear(new DateTime(2024, 3, 1)) + "|" + D(c.MinSupportedDateTime) + "|" + D(c.MaxSupportedDateTime); });

        foreach (var cn in new[] { "ar-SA", "fa-IR", "th-TH", "he-IL", "ja-JP", "zh-TW", "ko-KR", "ar-EG", "ar-DZ", "hi-IN", "en-US", "de-DE", "bo-CN", "dv-MV", "ps-AF", "ug-CN", "zh-CN", "ar-AE", "ar-IQ", "ar-SY" }) {
            string c0 = cn;
            var d0 = new DateTime(2024, 3, 9, 14, 5, 6);
            Case("culture.cal." + c0 + ".optional", () => { var ci = new CultureInfo(c0); return ci.Calendar.GetType().Name + "|" + string.Join(",", ci.OptionalCalendars.Select(x => x.GetType().Name + (x is GregorianCalendar ? "." + ((GregorianCalendar)x).CalendarType : "")).ToArray()); });
            Case("culture.cal." + c0 + ".format", () => { var ci = new CultureInfo(c0); return d0.ToString("d", ci) + "|" + d0.ToString("D", ci) + "|" + d0.ToString("f", ci) + "|" + d0.ToString("Y", ci) + "|" + d0.ToString("M", ci) + "|" + d0.ToString("G", ci); });
            Case("culture.cal." + c0 + ".each", () => { var ci = new CultureInfo(c0); var l = new List<string>(); foreach (var cal in ci.OptionalCalendars) { var cc = (CultureInfo)ci.Clone(); l.Add(cal.GetType().Name + "=" + Ex(() => { cc.DateTimeFormat.Calendar = cal; var f = cc.DateTimeFormat; return d0.ToString("d", cc) + "\u00a6" + d0.ToString("D", cc) + "\u00a6" + d0.ToString("Y", cc) + "\u00a6" + d0.ToString("dddd MMMM yyyy gg", cc) + "\u00a6" + string.Join(",", f.MonthNames) + "\u00a6" + string.Join(",", f.AbbreviatedMonthGenitiveNames) + "\u00a6" + string.Join(",", f.DayNames) + "\u00a6" + f.ShortDatePattern + "\u00a6" + f.LongDatePattern + "\u00a6" + f.YearMonthPattern + "\u00a6" + f.FullDateTimePattern + "\u00a6" + string.Join(",", f.GetAllDateTimePatterns('d')) + "\u00a6" + f.GetEraName(cal.Eras[0]) + "\u00a6" + f.GetAbbreviatedEraName(cal.Eras[0]); })); } return string.Join("\n", l.ToArray()); });
            Case("culture.cal." + c0 + ".parse.each", () => { var ci = new CultureInfo(c0); var l = new List<string>(); foreach (var cal in ci.OptionalCalendars) { var cc = (CultureInfo)ci.Clone(); l.Add(cal.GetType().Name + "=" + Ex(() => { cc.DateTimeFormat.Calendar = cal; var s = d0.ToString("G", cc); DateTime r; var a = DateTime.TryParse(s, cc, DateTimeStyles.None, out r) ? D(r) : "fail:" + s; var s2 = d0.ToString("D", cc); var b = DateTime.TryParse(s2, cc, DateTimeStyles.None, out r) ? D(r) : "fail:" + s2; return a + "|" + b; })); } return string.Join("\n", l.ToArray()); });
        }
        Case("dtfi.setcal.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.Calendar = new HebrewCalendar(); return f.Calendar.GetType().Name; });
        Case("dtfi.setcal.bad2", () => { var f = (DateTimeFormatInfo)new CultureInfo("de-DE").DateTimeFormat.Clone(); f.Calendar = new JapaneseCalendar(); return f.Calendar.GetType().Name; });
        Case("dtfi.setcal.hijri.de", () => { var ci = (CultureInfo)new CultureInfo("de-DE").Clone(); ci.DateTimeFormat.Calendar = new HijriCalendar(); return ci.DateTimeFormat.Calendar.GetType().Name; });
        Case("dtfi.setcal.null", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.Calendar = null; return 0; });
        Case("dtfi.geteraname", () => { var f = new CultureInfo("ar-SA").DateTimeFormat; return f.GetEraName(1) + "|" + f.GetAbbreviatedEraName(1) + "|" + f.GetEra("هـ") + "|" + f.GetEra("AD"); });
        Case("dtfi.geteraname.bad", () => new CultureInfo("en-US").DateTimeFormat.GetEraName(5));
        Case("dtfi.getera.unknown", () => new CultureInfo("en-US").DateTimeFormat.GetEra("xyz"));
        Case("dtfi.getera.null", () => new CultureInfo("en-US").DateTimeFormat.GetEra(null));
        Case("dtfi.getera.ad", () => { var f = new CultureInfo("en-US").DateTimeFormat; return f.GetEra("A.D.") + "|" + f.GetEra("ad") + "|" + f.GetEra("AD"); });
        Case("dtfi.getalldatetimepatterns", () => { var l = new List<string>(); foreach (char c in "dDfFgGmMoOrRstTuUyY") l.Add(c + ":" + Ex(() => string.Join("|", new CultureInfo("en-US").DateTimeFormat.GetAllDateTimePatterns(c)))); return string.Join(";", l.ToArray()); });
        Case("dtfi.getalldatetimepatterns.bad", () => new CultureInfo("en-US").DateTimeFormat.GetAllDateTimePatterns('x'));
        Case("dtfi.getalldatetimepatterns.all", () => { var sb = new StringBuilder(); foreach (var cn in new[] { "en-US", "de-DE", "ja-JP", "ar-SA", "fr-FR", "ru-RU", "pl-PL", "th-TH", "he-IL", "fa-IR" }) sb.Append(cn + "=" + string.Join("|", new CultureInfo(cn).DateTimeFormat.GetAllDateTimePatterns()) + "\n"); return sb.ToString(); });
        Case("dtfi.getshortestdayname", () => Join(Enumerable.Range(0, 7).Select(i => new CultureInfo("en-US").DateTimeFormat.GetShortestDayName((DayOfWeek)i))) + "|" + Join(Enumerable.Range(0, 7).Select(i => new CultureInfo("pl-PL").DateTimeFormat.GetShortestDayName((DayOfWeek)i))));
        Case("dtfi.getshortestdayname.bad", () => new CultureInfo("en-US").DateTimeFormat.GetShortestDayName((DayOfWeek)7));
        Case("dtfi.getdayname.bad", () => new CultureInfo("en-US").DateTimeFormat.GetDayName((DayOfWeek)7));
        Case("dtfi.getmonthname.bad", () => new CultureInfo("en-US").DateTimeFormat.GetMonthName(0));
        Case("dtfi.getabbrmonthname.bad", () => new CultureInfo("en-US").DateTimeFormat.GetAbbreviatedMonthName(14));
        Case("dtfi.setalldatetimepatterns", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.SetAllDateTimePatterns(new[] { "yyyy.MM.dd", "dd/MM" }, 'd'); return f.ShortDatePattern + "|" + string.Join(",", f.GetAllDateTimePatterns('d')); });
        Case("dtfi.setalldatetimepatterns.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.SetAllDateTimePatterns(new[] { "yyyy" }, 'x'); return 0; });
        Case("dtfi.setalldatetimepatterns.empty", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.SetAllDateTimePatterns(new string[0], 'd'); return 0; });
        Case("dtfi.setalldatetimepatterns.null", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.SetAllDateTimePatterns(null, 'd'); return 0; });
        Case("dtfi.setalldatetimepatterns.nullelem", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.SetAllDateTimePatterns(new string[] { null }, 'd'); return 0; });
        Case("dtfi.setalldatetimepatterns.ro", () => { CultureInfo.InvariantCulture.DateTimeFormat.SetAllDateTimePatterns(new[] { "yyyy" }, 'd'); return 0; });
        Case("dtfi.setmonthnames.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.MonthNames = new string[3]; return 0; });
        Case("dtfi.setmonthnames.null", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.MonthNames = null; return 0; });
        Case("dtfi.setmonthnames.nullelem", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.MonthNames = new string[13]; return 0; });
        Case("dtfi.setdaynames.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.DayNames = new string[3]; return 0; });
        Case("dtfi.setfirstday.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.FirstDayOfWeek = (DayOfWeek)8; return 0; });
        Case("dtfi.setweekrule.bad", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.CalendarWeekRule = (CalendarWeekRule)8; return 0; });
        Case("dtfi.ro.set", () => { CultureInfo.InvariantCulture.DateTimeFormat.ShortDatePattern = "x"; return 0; });
        Case("dtfi.ro.set.names", () => { CultureInfo.InvariantCulture.DateTimeFormat.MonthNames = new string[13]; return 0; });
        Case("dtfi.ro.set.amdesignator", () => { CultureInfo.InvariantCulture.DateTimeFormat.AMDesignator = "x"; return 0; });
        Case("dtfi.ro.set.calendar", () => { CultureInfo.InvariantCulture.DateTimeFormat.Calendar = new GregorianCalendar(); return 0; });
        Case("dtfi.ro.readonly", () => DateTimeFormatInfo.ReadOnly(new CultureInfo("de-DE").DateTimeFormat).IsReadOnly + "|" + CultureInfo.InvariantCulture.DateTimeFormat.IsReadOnly + "|" + CultureInfo.CurrentCulture.DateTimeFormat.IsReadOnly + "|" + new CultureInfo("de-DE").DateTimeFormat.IsReadOnly);
        Case("dtfi.badpattern.set", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.ShortDatePattern = null; return 0; });
        Case("dtfi.longdate.set.parse", () => { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.LongDatePattern = "yyyy|MM|dd"; return D(DateTime.Parse("2020|05|06", f)) + "|" + new DateTime(2020, 5, 6).ToString("D", f); });
        Case("dtfi.getformat", () => { var f = new CultureInfo("de-DE").DateTimeFormat; return (f.GetFormat(typeof(DateTimeFormatInfo)) == f ? "self" : "other") + "|" + (f.GetFormat(typeof(NumberFormatInfo)) == null); });
        Case("dtfi.getinstance", () => DateTimeFormatInfo.GetInstance(new CultureInfo("de-DE")).AMDesignator + "|" + DateTimeFormatInfo.GetInstance(null).AMDesignator + "|" + DateTimeFormatInfo.GetInstance(new CultureInfo("de-DE").DateTimeFormat).DateSeparator);
        Case("dtfi.getinstance.custom", () => DateTimeFormatInfo.GetInstance(new CustomProv()).DateSeparator);
        Case("dtfi.native", () => { var l = new List<string>(); foreach (var cn in new[] { "ar-SA", "ja-JP", "pl-PL", "he-IL", "fa-IR", "th-TH", "zh-CN", "ru-RU", "hi-IN" }) { var f = new CultureInfo(cn).DateTimeFormat; l.Add(f.NativeCalendarName + "/" + f.AMDesignator + "/" + f.PMDesignator + "/" + f.TimeSeparator + "/" + f.DateSeparator + "/" + f.FirstDayOfWeek + "/" + f.CalendarWeekRule); } return string.Join(";", l.ToArray()); });
        Case("dtfi.monthgenitive.sweep", () => { var l = new List<string>(); foreach (var cn in new[] { "pl-PL", "ru-RU", "cs-CZ", "uk-UA", "fi-FI", "el-GR", "lv-LV", "hr-HR", "sk-SK", "sl-SI", "ca-ES", "gl-ES", "hu-HU", "tr-TR", "bg-BG", "eu-ES", "ga-IE", "cy-GB", "vi-VN" }) { var ci = new CultureInfo(cn); var d = new DateTime(2024, 3, 9); l.Add(cn + "=" + d.ToString("d MMMM yyyy", ci) + "/" + d.ToString("MMMM", ci) + "/" + d.ToString("MMMM d", ci) + "/" + d.ToString("dd MMM", ci) + "/" + string.Join(",", ci.DateTimeFormat.MonthGenitiveNames)); } return string.Join("\n", l.ToArray()); });
        Case("dtfi.hebrew.leapmonth.name", () => { var ci = (CultureInfo)new CultureInfo("he-IL").Clone(); var cal = new HebrewCalendar(); ci.DateTimeFormat.Calendar = cal; var d = cal.ToDateTime(5784, 7, 5, 0, 0, 0, 0); return d.ToString("MMMM yyyy", ci) + "|" + cal.ToDateTime(5783, 7, 5, 0, 0, 0, 0).ToString("MMMM yyyy", ci) + "|" + d.ToString("D", ci); });
        Case("dtfi.hebrew.parse", () => { var ci = (CultureInfo)new CultureInfo("he-IL").Clone(); ci.DateTimeFormat.Calendar = new HebrewCalendar(); var d = new DateTime(2024, 3, 9, 1, 2, 3); DateTime r; var s = d.ToString("G", ci); return s + "|" + (DateTime.TryParse(s, ci, DateTimeStyles.None, out r) ? D(r) : "fail"); });
        Case("tostring.nonGreg.hijri", () => { var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone(); ci.DateTimeFormat.Calendar = new HijriCalendar(); var d = new DateTime(2024, 3, 9, 14, 5, 6); return d.ToString("yyyy-MM-dd HH:mm:ss", ci) + "|" + d.ToString("o", ci) + "|" + d.ToString("s", ci) + "|" + d.ToString("r", ci) + "|" + d.ToString("u", ci); });
        Case("parseexact.nonGreg.hijri", () => { var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone(); ci.DateTimeFormat.Calendar = new HijriCalendar(); return D(DateTime.ParseExact("1445/09/01", "yyyy/MM/dd", ci)); });
        Case("parseexact.nonGreg.thai", () => { var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone(); ci.DateTimeFormat.Calendar = new ThaiBuddhistCalendar(); return D(DateTime.ParseExact("2567/03/09", "yyyy/MM/dd", ci)) + "|" + D(DateTime.ParseExact("67/03/09", "yy/MM/dd", ci)); });
        Case("parseexact.nonGreg.japan", () => { var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone(); ci.DateTimeFormat.Calendar = new JapaneseCalendar(); return D(DateTime.ParseExact("6/03/09", "y/MM/dd", ci)); });
        Case("parseexact.nonGreg.persian", () => { var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone(); ci.DateTimeFormat.Calendar = new PersianCalendar(); return D(DateTime.ParseExact("1402/12/19", "yyyy/MM/dd", ci)) + "|" + D(DateTime.Parse("1402/12/19", ci)); });
        Case("datetime.ctor.cal", () => D(new DateTime(1445, 9, 1, new HijriCalendar())) + "|" + D(new DateTime(2567, 3, 9, new ThaiBuddhistCalendar())) + "|" + D(new DateTime(5784, 6, 1, new HebrewCalendar())));
        Case("datetime.ctor.cal.5", () => D(new DateTime(1445, 9, 1, 3, 4, 5, new HijriCalendar())) + "|" + D(new DateTime(1445, 9, 1, 3, 4, 5, 6, new HijriCalendar())) + "|" + D(new DateTime(1445, 9, 1, 3, 4, 5, 6, new HijriCalendar(), DateTimeKind.Utc)));
        Case("datetime.ctor.cal.null", () => D(new DateTime(1445, 9, 1, null)));
        Case("datetime.ctor.cal.bad", () => D(new DateTime(1445, 13, 1, new HijriCalendar())));
        Case("datetime.ctor.cal.range", () => D(new DateTime(1, 1, 1, new HijriCalendar())));
        Case("datetime.ctor.cal.range2", () => D(new DateTime(9666, 1, 1, new HijriCalendar())));
        Case("datetime.ctor.cal.jp", () => D(new DateTime(31, 4, 30, new JapaneseCalendar())) + "|" + D(new DateTime(1, 1, 1, new JapaneseCalendar())));
        Case("datetime.ctor.cal.jp.badera", () => D(new DateTime(100, 1, 1, new JapaneseCalendar())));
        Case("datetime.ctor.cal.umalqura", () => D(new DateTime(1445, 9, 1, new UmAlQuraCalendar())) + "|" + D(new DateTime(1444, 12, 30, new UmAlQuraCalendar())));
        Case("datetime.ctor.cal.umalqura.30", () => D(new DateTime(1445, 12, 30, new UmAlQuraCalendar())));
        Case("datetime.ctor.cal.greg.arabic", () => D(new DateTime(2024, 2, 29, new GregorianCalendar(GregorianCalendarTypes.Arabic))));
        Case("datetime.ctor.cal.julian", () => D(new DateTime(1500, 2, 29, new JulianCalendar())));
    }
    class CustomProv : IFormatProvider { public object GetFormat(Type t) { if (t == typeof(DateTimeFormatInfo)) { var f = (DateTimeFormatInfo)new CultureInfo("en-US").DateTimeFormat.Clone(); f.DateSeparator = "~"; return f; } return null; } }
}
