using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

// Every readable simple property of CultureInfo/NumberFormatInfo/DateTimeFormatInfo/TextInfo/CompareInfo/RegionInfo for every specific and neutral culture, one line per culture and object.
static class Cultures
{
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 && "\"\\;=,[]".IndexOf(c) < 0 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static string V(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + Esc((string)o) + "\"";
        if (o is Array) return "[" + string.Join(",", ((Array)o).Cast<object>().Select(V).ToArray()) + "]";
        if (o is CultureInfo) return "culture:" + ((CultureInfo)o).Name;
        if (o is GregorianCalendar) return "cal:GregorianCalendar" + (int)((GregorianCalendar)o).CalendarType;
        if (o is Calendar) return "cal:" + o.GetType().Name;
        if (o is Enum || o is ValueType) return Esc(Convert.ToString(o, CultureInfo.InvariantCulture));
        return o.GetType().Name;
    }
    static string Dump(object o)
    {
        var sb = new StringBuilder();
        foreach (var p in o.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            if (p.GetIndexParameters().Length > 0 || !p.CanRead) continue;
            string v;
            try { v = V(p.GetValue(o, null)); } catch (TargetInvocationException e) { v = "THROW " + e.InnerException.GetType().Name; }
            if (p.Name == "UserDefaultUICulture" || p.Name == "Parent" || p.Name == "CompareInfo" || p.Name == "NumberFormat" || p.Name == "DateTimeFormat" || p.Name == "TextInfo" || p.Name == "Calendar" || p.Name == "OptionalCalendars") continue;
            sb.Append(p.Name + "=" + v + ";");
        }
        return sb.ToString();
    }
    static void Main()
    {
        var all = CultureInfo.GetCultures(CultureTypes.AllCultures).OrderBy(c => c.Name, StringComparer.Ordinal).ToArray();
        Console.Out.Write("count\t" + all.Length + "\n");
        foreach (var c in all)
        {
            string n = c.Name == "" ? "invariant" : c.Name;
            Console.Out.Write("ci." + n + "\t" + Dump(c) + "types=" + c.CultureTypes + "\n");
            Console.Out.Write("nfi." + n + "\t" + Dump(c.NumberFormat) + "\n");
            Console.Out.Write("dtfi." + n + "\t" + Dump(c.DateTimeFormat) + "\n");
            Console.Out.Write("dtfi2." + n + "\t" + string.Join(",", new[] { c.DateTimeFormat.GetAllDateTimePatterns('d'), c.DateTimeFormat.GetAllDateTimePatterns('D'), c.DateTimeFormat.GetAllDateTimePatterns('t'), c.DateTimeFormat.GetAllDateTimePatterns('T'), c.DateTimeFormat.GetAllDateTimePatterns('f'), c.DateTimeFormat.GetAllDateTimePatterns('g'), c.DateTimeFormat.GetAllDateTimePatterns('m'), c.DateTimeFormat.GetAllDateTimePatterns('y') }.Select(a => V(a))) + "\n");
            Console.Out.Write("dtfi3." + n + "\t" + V(c.DateTimeFormat.DayNames) + V(c.DateTimeFormat.AbbreviatedDayNames) + V(c.DateTimeFormat.ShortestDayNames) + V(c.DateTimeFormat.MonthNames) + V(c.DateTimeFormat.AbbreviatedMonthNames) + V(c.DateTimeFormat.MonthGenitiveNames) + V(c.DateTimeFormat.AbbreviatedMonthGenitiveNames) + "\n");
            try { var d = c.DateTimeFormat; var eras = d.Calendar.Eras; Console.Out.Write("era." + n + "\t" + V(eras.Select(e => d.GetEraName(e)).ToArray()) + V(eras.Select(e => d.GetAbbreviatedEraName(e)).ToArray()) + d.Calendar.GetType().Name + "\n"); } catch (Exception e) { Console.Out.Write("era." + n + "\tTHROW " + e.GetType().Name + "\n"); }
            Console.Out.Write("cal." + n + "\t" + V(c.OptionalCalendars) + c.Calendar.GetType().Name + "\n");
            Console.Out.Write("ti." + n + "\t" + Dump(c.TextInfo) + "\n");
            try { var r = new RegionInfo(c.Name); Console.Out.Write("ri." + n + "\t" + Dump(r) + "\n"); } catch (Exception e) { Console.Out.Write("ri." + n + "\tTHROW " + e.GetType().Name + "\n"); }
        }
        foreach (var rn in all.Select(c => { try { return new RegionInfo(c.Name).TwoLetterISORegionName; } catch (Exception) { return null; } }).Where(x => x != null).Distinct().OrderBy(x => x, StringComparer.Ordinal))
        {
            try { Console.Out.Write("rn." + rn + "\t" + Dump(new RegionInfo(rn)) + "\n"); } catch (Exception e) { Console.Out.Write("rn." + rn + "\tTHROW " + e.GetType().Name + "\n"); }
        }
        Console.Out.Flush();
    }
}
