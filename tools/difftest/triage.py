#!/usr/bin/env python3
"""Cluster fuzz-diffs-*.txt (kind<TAB>case<TAB>ref<TAB>mono) per method and rank them for manual fixing.

usage: triage.py [report_dir] [-o triage.md] [--known known.txt]
Priority: value-differs > throws-on-mono-only > exception-type-differs > throws-on-ref-only > not-implemented-on-mono (mono throws NotImplementedException: a to-do list, not a bug list).
"""
import argparse, collections, pathlib, re, sys

PRIO = {"value-differs": 0, "throws-on-mono-only": 1, "hang-or-crash": 1, "exception-type-differs": 2, "throws-on-ref-only": 3, "not-implemented-on-mono": 4}
NOISE = re.compile(r"XmlReader::Create|XmlWriter::Create|XmlTextReader::\.ctor|XmlTextWriter::\.ctor|HARNESS|vmlab|C:\\u005c|\\u005cwork|Thread|Process|Environment|GC\.|Stopwatch|Random|Guid|Tick|Now\b|UtcNow|Handle|Pointer|HashCode|IntPtr|AppDomain|Assembly::|Reflection\.Emit")


def method_of(case):
    last = case.split(" . ")[-1]
    return re.sub(r"#[\d.]*$", "", last)


def load(rep):
    clusters = collections.defaultdict(list)
    for f in sorted(rep.glob("fuzz-diffs-*.txt")):
        for line in f.read_text(errors="replace").splitlines():
            p = line.split("\t")
            if len(p) < 4 or p[0] not in PRIO:
                continue
            kind = "not-implemented-on-mono" if p[0] in ("throws-on-mono-only", "exception-type-differs") and p[3] == "THROW System.NotImplementedException" else p[0]
            clusters[(kind, method_of(p[1]))].append((p[1], p[2], p[3]))
    return clusters


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("rep", nargs="?", default="tmp/difftest/last/report", type=pathlib.Path)
    ap.add_argument("-o", "--out", type=pathlib.Path)
    ap.add_argument("--known", type=pathlib.Path)
    ap.add_argument("--limit", type=int, default=400)
    a = ap.parse_args()
    known = set()
    if a.known and a.known.exists():
        known = {l.split("#")[0].strip() for l in a.known.read_text().splitlines() if l.split("#")[0].strip()}
    cl = load(a.rep)
    rows = [(PRIO[k], k, m, v) for (k, m), v in cl.items() if f"fuzz:{m}" not in known]
    rows.sort(key=lambda r: (r[0], bool(NOISE.search(r[2])), r[2]))
    out = [f"# Fuzz triage: {len(rows)} method clusters (of {len(cl)}), cheapest-to-judge first\n"]
    for _, k, m, v in rows[: a.limit]:
        c, r, mo = v[0]
        flag = " (noisy)" if NOISE.search(m) else ""
        out.append(f"- **{k}** `{m}` x{len(v)}{flag}\n  - case `{c[:160]}`\n  - ref : `{r[:160]}`\n  - mono: `{mo[:160]}`")
    text = "\n".join(out) + "\n"
    (a.out or a.rep / "triage.md").write_text(text)
    by = collections.Counter(k for _, k, _, _ in rows)
    print(f"triage: {len(rows)} clusters {dict(by)} -> {a.out or a.rep / 'triage.md'}")


main()
