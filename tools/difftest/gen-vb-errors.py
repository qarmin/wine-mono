#!/usr/bin/env python3
"""Rewrites the ERRn entries of mono/mcs/class/Microsoft.VisualBasic/strings.txt from the Framework texts dumped by tests/avberr.cs.
usage: gen-vb-errors.py <ref avberr stdout>"""
import re
import sys
from pathlib import Path

STRINGS = Path(__file__).resolve().parents[2] / "mono/mcs/class/Microsoft.VisualBasic/strings.txt"
GENERIC_KEY = 95

texts = {}
for line in Path(sys.argv[1]).read_text(encoding="utf-8").splitlines():
    number, _, text = line.partition("\t")
    texts[int(number)] = text
generic = texts[GENERIC_KEY]
entries = {n: t for n, t in texts.items() if t != generic and not t.startswith("THROW")}
entries[GENERIC_KEY] = generic
others = [l for l in STRINGS.read_text(encoding="utf-8").splitlines() if not re.match(r"ERR\d+=", l)]
lines = [f"ERR{n}={t}" for n, t in sorted(entries.items())] + others
STRINGS.write_text("\n".join(lines) + "\n", encoding="utf-8")
print(f"{len(entries)} error texts written")
