#!/usr/bin/env python3
"""Copies culture data measured on native .NET Framework (the cultures.cs dump of a difftest run) into mono/mono/culture/culture-info-tables.h.

usage: patch-cultures.py <ref cultures stdout> <mono cultures stdout> [header]

Only cultures present in both runs are touched. Number/date format entries, culture names, region names and text info are replaced
by the Windows values; strings are appended to the heaps of the header when missing. Date formats are only patched for cultures whose
default calendar is the same on both sides (the table models a single calendar per culture).
"""
import re, sys, collections

HEX = re.compile(r"\\u([0-9a-f]{4})")


def unesc(s):
    return HEX.sub(lambda m: chr(int(m.group(1), 16)), s).encode("utf-16", "surrogatepass").decode("utf-16", "replace")


def load_dump(path):
    d = {}
    for line in open(path, encoding="utf8", errors="replace"):
        k, _, v = line.rstrip("\n").partition("\t")
        d[k] = v
    return d


def props(v):
    out = {}
    for item in v.split(";"):
        if "=" in item:
            k, _, x = item.partition("=")
            out[k] = x
    return out


def val_str(x):
    assert x.startswith('"') and x.endswith('"'), x
    return unesc(x[1:-1])


def val_arr(x):
    assert x.startswith("[") and x.endswith("]"), x
    inner = x[1:-1]
    if inner == "":
        return []
    return [val_str(i) if i.startswith('"') else i for i in inner.split(",")]


def arrays(v):
    return [val_arr("[" + m + "]") for m in re.findall(r"\[(.*?)\]", v)]


class Heap:
    def __init__(self, text, name):
        i = text.index("static const char %s [] = {" % name)
        j = text.index("\n};", i)
        self.start, self.end, self.name = i, j + 3, name
        raw = bytearray()
        for lit in re.findall(r'"((?:[^"\\]|\\.)*)"', text[i:j]):
            raw += self.decode(lit)
        self.buf = raw
        self.idx = {}
        pos = 0
        for part in bytes(raw).split(b"\0")[:-1]:
            self.idx.setdefault(part.decode("utf8"), pos)
            pos += len(part) + 1

    @staticmethod
    def decode(lit):
        out = bytearray()
        k = 0
        while k < len(lit):
            c = lit[k]
            if c != "\\":
                out += c.encode("utf8")
                k += 1
                continue
            n = lit[k + 1]
            if n == "x":
                out.append(int(lit[k + 2:k + 4], 16))
                k += 4
            elif n in "01234567":
                m = re.match(r"[0-7]{1,3}", lit[k + 1:])
                out.append(int(m.group(0), 8))
                k += 1 + len(m.group(0))
            else:
                out += {"n": b"\n", "t": b"\t", "\\": b"\\", '"': b'"', "'": b"'", "r": b"\r"}[n]
                k += 2
        return out

    def get(self, s):
        if s in self.idx:
            return self.idx[s]
        off = len(self.buf)
        if off > 65535:
            raise SystemExit("heap %s overflows 16-bit indexes" % self.name)
        self.buf += s.encode("utf8") + b"\0"
        self.idx[s] = off
        return off

    def text(self):
        lines = []
        pos = 0
        for part in bytes(self.buf).split(b"\0")[:-1]:
            out = []
            prev_hex = False
            for b in part:
                ch = chr(b)
                if b >= 0x80 or b < 0x20 or ch in '"\\?':
                    out.append("\\x%02x" % b)
                    prev_hex = True
                else:
                    if prev_hex and ch in "0123456789abcdefABCDEF":
                        out.append('" "')
                    out.append(ch)
                    prev_hex = False
            lines.append('\t"' + "".join(out) + '\\0"')
        return "static const char %s [] = {\n%s\n};" % (self.name, "\n".join(lines))


TOK = re.compile(r"\{|\}|,|'(?:\\.|[^'])'|-?0x[0-9a-fA-F]+|-?\d+")


def parse_table(text, marker):
    i = text.index(marker)
    j = text.index("\n};", i)
    body = re.sub(r"/\*.*?\*/", "", text[text.index("{", i) + 1:j + 1], flags=re.S)
    stack, cur = [], []
    for t in TOK.findall(body):
        if t == "{":
            stack.append(cur)
            cur = []
        elif t == "}":
            done, cur = cur, stack.pop()
            cur.append(done)
        elif t != ",":
            cur.append(t)
    assert not stack
    return i, j + 3, cur


def fmt(x):
    return "{" + ", ".join(fmt(e) if isinstance(e, list) else e for e in x) + "}"


def ser_table(decl, rows):
    return decl + " = {\n" + "".join("\t" + fmt(r) + ",\n" for r in rows)[:-2] + "\n};"


def flat(entry):
    out = []
    for e in entry:
        out += flat(e) if isinstance(e, list) else [e]
    return out


def emit_eras(ref, mono, path):
    groups = collections.defaultdict(list)
    for k, v in sorted(ref.items()):
        if not k.startswith("era.") or v.startswith("THROW") or k not in mono:
            continue
        w, m = v, mono[k]
        if w.rpartition("]")[2] != m.rpartition("]")[2] or w.rpartition("]")[2] != "GregorianCalendar":
            continue
        arrs = [val_arr("[" + x + "]") for x in re.findall(r"\[(.*?)\]", w)]
        if len(arrs[0]) != 1 or len(arrs[1]) != 1:
            continue
        groups[(arrs[0][0], arrs[1][0])].append(k[4:].lower())
    lit = lambda x: '"' + "".join(c if 32 <= ord(c) < 127 and c not in '"\\' else "\\u%04x" % ord(c) for c in x) + '"'
    out = ["// Generated by tools/difftest/patch-cultures.py from the era names of the native .NET Framework; do not edit.", "namespace System.Globalization", "{", "\tstatic class CultureEras", "\t{", "\t\tpublic static bool TryGet (string name, out string era, out string abbreviated)", "\t\t{", "\t\t\tswitch (name) {"]
    for (era, ab), names in sorted(groups.items()):
        out += ["\t\t\tcase " + lit(n) + ":" for n in names]
        out += ["\t\t\t\tera = " + lit(era) + ";", "\t\t\t\tabbreviated = " + lit(ab) + ";", "\t\t\t\treturn true;"]
    out += ["\t\t\t}", "\t\t\tera = abbreviated = null;", "\t\t\treturn false;", "\t\t}", "\t}", "}", ""]
    open(path, "w", encoding="utf8", newline="\n").write("\n".join(out))
    print("eras: %d cultures in %d groups" % (sum(len(v) for v in groups.values()), len(groups)))


def emit_calendars(ref, path):
    ids = {"GregorianCalendar1": 1, "GregorianCalendar2": 2, "GregorianCalendar9": 9, "GregorianCalendar10": 10, "GregorianCalendar11": 11, "GregorianCalendar12": 12,
           "JapaneseCalendar": 3, "TaiwanCalendar": 4, "KoreanCalendar": 5, "HijriCalendar": 6, "ThaiBuddhistCalendar": 7, "HebrewCalendar": 8, "UmAlQuraCalendar": 23, "PersianCalendar": 22}
    groups = collections.defaultdict(list)
    for k, v in sorted(ref.items()):
        if not k.startswith("cal.") or v.startswith("THROW"):
            continue
        lst = re.match(r"\[(.*?)\]", v).group(1).split(",")
        groups[",".join(str(ids[x[4:]]) for x in lst)].append(k[4:].lower())
    out = ["// Generated by tools/difftest/patch-cultures.py from CultureInfo.OptionalCalendars of the native .NET Framework; do not edit.", "namespace System.Globalization", "{", "\tstatic class CultureCalendars", "\t{", "\t\tpublic static int[] Get (string name)", "\t\t{", "\t\t\tswitch (name) {"]
    for lst, names in sorted(groups.items()):
        if "," not in lst:
            continue
        out += ['\t\t\tcase "%s":' % n for n in names]
        out += ["\t\t\t\treturn new int [] { %s };" % lst]
    out += ["\t\t\t}", "\t\t\treturn null;", "\t\t}", "\t}", "}", ""]
    open(path, "w", encoding="utf8", newline="\n").write("\n".join(out))


def main():
    ref, mono = load_dump(sys.argv[1]), load_dump(sys.argv[2])
    emit_eras(ref, mono, "mono/mcs/class/corlib/ReferenceSources/CultureEras.cs")
    emit_calendars(ref, "mono/mcs/class/corlib/ReferenceSources/CultureCalendars.cs")
    path = sys.argv[3] if len(sys.argv) > 3 else "mono/mono/culture/culture-info-tables.h"
    text = open(path, encoding="utf8").read()
    ls, pat, dts = Heap(text, "locale_strings"), Heap(text, "patterns"), Heap(text, "datetime_strings")
    ti, tj, dfe = parse_table(text, "static const DateTimeFormatEntry datetime_format_entries []")
    ni, nj, nfe = parse_table(text, "static const NumberFormatEntry number_format_entries []")
    ci, cj, cult = parse_table(text, "static const CultureInfoEntry culture_entries []")
    ri, rj, reg = parse_table(text, "static const RegionInfoEntry region_entries []")
    names = {}
    for m in re.finditer(r"\{(\d+), (\d+)\},\s*/\* (\S+) \*/", text[text.index("culture_name_entries"):text.index("static const RegionInfoEntry")]):
        names[m.group(3)] = int(m.group(2))
    S = str
    new_nfe, nfe_index = [], {}
    new_dfe, dfe_index = [], {}
    stats = collections.Counter()
    regions = {}
    ref_keys = {k[3:].lower(): k[3:] for k in ref if k.startswith("ci.")}
    for name, cidx in sorted(names.items(), key=lambda x: x[1]):
        key = ref_keys.get(name)
        if key is None or "ci." + key not in mono:
            stats["culture not on Windows"] += 1
            continue
        c = cult[cidx]
        n = props(ref["nfi." + key])
        old_nfe = nfe[int(c[13])]
        def g(p, k=n):
            return val_str(k[p])
        sizes = lambda p: [S(int(v)) for v in val_arr(n[p])][:2] + ["-1"] * (2 - len(val_arr(n[p])[:2]))
        row = [S(ls.get(g(p))) for p in ("CurrencyDecimalSeparator", "CurrencyGroupSeparator", "NumberDecimalSeparator", "NumberGroupSeparator", "CurrencySymbol", "PercentSymbol", "NaNSymbol", "PerMilleSymbol", "NegativeInfinitySymbol", "PositiveInfinitySymbol", "NegativeSign", "PositiveSign")]
        row += [n[p] for p in ("CurrencyNegativePattern", "CurrencyPositivePattern", "PercentNegativePattern", "PercentPositivePattern", "NumberNegativePattern", "CurrencyDecimalDigits", "NumberDecimalDigits")]
        row += [sizes("CurrencyGroupSizes"), sizes("NumberGroupSizes")]
        k = fmt(row)
        if k not in nfe_index:
            nfe_index[k] = len(new_nfe)
            new_nfe.append(row)
        if fmt(old_nfe) != k:
            stats["nfi changed"] += 1
        c[-2] = S(nfe_index[k])

        wcal = ref.get("cal." + key, "").rpartition("]")[2]
        mcal = mono.get("cal." + key, "").rpartition("]")[2]
        old_dfe = dfe[int(c[12])]
        persian = wcal == "PersianCalendar" and mcal in ("GregorianCalendar", "HijriCalendar")
        if persian:
            c[2] = S(5 << 8)
        if (wcal == mcal or persian) and "dtfi." + key in ref:
            d = props(ref["dtfi." + key])
            lists = arrays(ref["dtfi3." + key])
            pats = [val_arr("[" + m + "]") for m in re.findall(r"\[(.*?)\]", ref["dtfi2." + key])]
            def names_arr(a, size):
                a = (a + [""] * size)[:size]
                return [S(dts.get(x)) for x in a]
            def pat_arr(a, size):
                a = a[:size]
                return [S(pat.get(x)) for x in a] + ["0"] * (size - len(a))
            row = [S(pat.get(val_str(d["MonthDayPattern"]))), S(ls.get(val_str(d["AMDesignator"]))), S(ls.get(val_str(d["PMDesignator"]))),
                   names_arr(lists[0], 7), names_arr(lists[1], 7), names_arr(lists[2], 7),
                   names_arr(lists[3], 13), names_arr(lists[5], 13), names_arr(lists[4], 13), names_arr(lists[6], 13),
                   S({"FirstDay": 0, "FirstFullWeek": 1, "FirstFourDayWeek": 2}[d["CalendarWeekRule"]]),
                   S({"Sunday": 0, "Monday": 1, "Tuesday": 2, "Wednesday": 3, "Thursday": 4, "Friday": 5, "Saturday": 6}[d["FirstDayOfWeek"]]),
                   S(ls.get(val_str(d["DateSeparator"]))), S(ls.get(val_str(d["TimeSeparator"]))),
                   pat_arr(pats[0], 14), pat_arr(pats[1], 10), pat_arr(pats[2], 12), pat_arr(pats[3], 9), pat_arr(pats[7], 8)]
            k = fmt(row)
            if k not in dfe_index:
                dfe_index[k] = len(new_dfe)
                new_dfe.append(row)
            if fmt(old_dfe) != k:
                stats["dtfi changed"] += 1
            c[12] = S(dfe_index[k])
        else:
            stats["dtfi kept (calendar differs)"] += 1
            k = fmt(old_dfe)
            if k not in dfe_index:
                dfe_index[k] = len(new_dfe)
                new_dfe.append(old_dfe)
            c[12] = S(dfe_index[k])

        cp = props(ref["ci." + key])
        for p, pos in (("EnglishName", 5), ("NativeName", 6), ("ThreeLetterWindowsLanguageName", 7), ("ThreeLetterISOLanguageName", 8)):
            new = S(ls.get(val_str(cp[p])))
            if c[pos] != new:
                stats["culture name changed " + p] += 1
                c[pos] = new
        persian = wcal == "PersianCalendar" and mcal in ("GregorianCalendar", "HijriCalendar")
        if persian:
            c[2] = S(5 << 8)
        if (wcal == mcal or persian) and "dtfi." + key in ref:
            new = S(dts.get(val_str(props(ref["dtfi." + key])["NativeCalendarName"])))
            if c[11][0] != new:
                stats["native calendar name changed"] += 1
                c[11][0] = new
        tp = props(ref["ti." + key])
        t = c[-1]
        t[0], t[1], t[2], t[3] = tp["ANSICodePage"], tp["EBCDICCodePage"], tp["MacCodePage"], tp["OEMCodePage"]
        t[4] = "1" if tp["IsRightToLeft"] == "True" else "0"
        ls_ = val_str(tp["ListSeparator"])
        if len(ls_) == 1 and ls_ != "'" and ord(ls_) < 128:
            t[5] = "'" + ("\\\\" if ls_ == "\\\\" else ls_) + "'"
        rp = ref.get("ri." + key)
        if rp and not rp.startswith("THROW") and int(c[3]) >= 0:
            regions.setdefault(int(c[3]), []).append((key, props(rp), val_str(cp["NativeName"])))
    # the table keeps one native name per region: take it from the culture whose native name ends with it, e.g. "Afrikaans (Suid-Afrika)"
    for ridx, cands in regions.items():
        matching = [x for x in cands if x[2].endswith("(" + val_str(x[1]["NativeName"]) + ")")]
        iso2 = val_str(cands[0][1]["TwoLetterISORegionName"]).lower()
        order = {"cn": ["zh"], "ch": ["de"], "gb": ["en"], "se": ["sv"]}.get(iso2, [])
        lang = lambda x: x[0].split("-")[0].lower()
        best = next((x for l in order for x in matching if lang(x) == l), None) or next((x for x in matching if lang(x) == iso2), None) or (matching[0] if matching else None)
        r, row = (best or cands[0])[1], reg[ridx]
        for p, pos in (("ISOCurrencySymbol", 7), ("CurrencyEnglishName", 8), ("CurrencyNativeName", 9), ("EnglishName", 4), ("NativeName", 5), ("CurrencySymbol", 6)):
            new = S(ls.get(val_str(r[p])))
            if row[pos] != new:
                stats["region changed " + p] += 1
                row[pos] = new
    done = set(names.values())
    for cidx, c in enumerate(cult):
        if cidx in done:
            continue
        stats["culture entries carried over"] += 1
        for pos, old, new, index in ((12, dfe, new_dfe, dfe_index), (13, nfe, new_nfe, nfe_index)):
            row = old[int(c[pos])]
            k = fmt(row)
            if k not in index:
                index[k] = len(new)
                new.append(row)
            c[pos] = S(index[k])
    # blocks are replaced back to front so earlier offsets stay valid
    parts = [
        (ls.start, ls.end, ls.text()), (pat.start, pat.end, pat.text()), (dts.start, dts.end, dts.text()),
        (ti, tj, ser_table("static const DateTimeFormatEntry datetime_format_entries []", new_dfe)),
        (ni, nj, ser_table("static const NumberFormatEntry number_format_entries []", new_nfe)),
        (ci, cj, ser_table("static const CultureInfoEntry culture_entries []", cult)),
        (ri, rj, ser_table("static const RegionInfoEntry region_entries []", reg)),
    ]
    for a, b, s in sorted(parts, reverse=True):
        text = text[:a] + s + text[b:]
    open(path, "w", encoding="utf8").write(text)
    for k, v in sorted(stats.items()):
        print(v, k)
    print("heaps: locale %d patterns %d datetime %d; entries: dfe %d nfe %d" % (len(ls.buf), len(pat.buf), len(dts.buf), len(new_dfe), len(new_nfe)))


if __name__ == "__main__":
    main()
