#!/usr/bin/env python3
"""Compares the Framework string resources (resdump test, ref side) with the compiled-in SR/Res constants of mono/mcs/class.
usage: sr-diff.py <ref__resdump__resdump.txt> [assembly...]   (prints key, Framework text, Mono text for every mismatch)"""
import re, sys, pathlib, collections
ROOT = pathlib.Path(__file__).resolve().parents[2] / "mono/mcs/class"
DIRS = {"System": ["System"], "System.Core": ["System.Core"], "System.Xml": ["System.XML"], "System.Data": ["System.Data"], "System.Runtime.Serialization": ["System.Runtime.Serialization"],
        "System.Web": ["System.Web"], "System.Configuration": ["System.Configuration"], "System.Drawing": ["System.Drawing"], "System.Windows.Forms": ["System.Windows.Forms"],
        "System.Xml.Linq": ["System.Xml.Linq"], "System.Numerics": ["System.Numerics"], "System.Net.Http": ["System.Net.Http"], "System.IO.Compression": ["System.IO.Compression"],
        "System.ServiceModel": ["System.ServiceModel"], "System.Transactions": ["System.Transactions"], "System.Data.SqlXml": ["System.Data.SqlXml", "System.XML"], "System.Security": ["System.Security"],
        "System.Runtime.Remoting": ["System.Runtime.Remoting"], "System.Web.Services": ["System.Web.Services"], "mscorlib": ["corlib"], "System.Management": ["System.Management"], "System.Data.Linq": ["System.Data.Linq"]}
CONST = re.compile(r'(?:public|internal)?\s*(?:static\s+)?(?:const|readonly)\s+string\s+(\w+)\s*=\s*((?:@"(?:[^"]|"")*"|"(?:[^"\\]|\\.)*")(?:\s*\+\s*(?:@"(?:[^"]|"")*"|"(?:[^"\\]|\\.)*"))*)\s*;')
PART = re.compile(r'@"((?:[^"]|"")*)"|"((?:[^"\\]|\\.)*)"')
def unesc(m):
    if m.group(1) is not None: return m.group(1).replace('""', '"')
    return re.sub(r'\\(u[0-9a-fA-F]{4}|x[0-9a-fA-F]+|.)', lambda e: {'n': '\n', 'r': '\r', 't': '\t', '\\': '\\', '"': '"', "'": "'", '0': '\0'}.get(e.group(1)) or (chr(int(e.group(1)[1:], 16)) if e.group(1)[0] in 'ux' else e.group(1)), m.group(2))
LOC = {}
def mono_consts(dirs):
    d = {}
    for dn in dirs:
        for p in (ROOT / dn).rglob("*.cs"):
            if "Test" in p.parts: continue
            try: t = p.read_text(errors="replace")
            except Exception: continue
            for m in CONST.finditer(t):
                if m.group(1) not in d: LOC[m.group(1)] = (p, m.start(2), m.end(2))
                d.setdefault(m.group(1), "".join(unesc(x) for x in PART.finditer(m.group(2))))
    return d
def ref_unesc(s): return re.sub(r'\\u([0-9a-f]{4})', lambda m: chr(int(m.group(1), 16)), s)
ref = collections.defaultdict(dict)
for l in open(sys.argv[1], encoding="utf8"):
    if l.startswith("#"): continue
    k, _, v = l.rstrip("\n").partition("\t"); a, res, key = k.split("|", 2)
    ref[a][key] = ref_unesc(v)
def lit(v):
    o = []
    for c in v:
        o.append({'\\': '\\\\', '"': '\\"', '\n': '\\n', '\r': '\\r', '\t': '\\t', '\0': '\\0'}.get(c) or (c if 32 <= ord(c) < 127 else '\\u%04x' % ord(c)))
    return '"' + ''.join(o) + '"'
def holes(v): return sorted(re.findall(r'\{(\d+)[^}]*\}', v))
patch = "--patch" in sys.argv
args = [a for a in sys.argv[2:] if a != "--patch"]
want = args or sorted(ref)
edits = collections.defaultdict(list)
for a in want:
    mc = mono_consts(DIRS.get(a, [a])); n = miss = diff = 0
    for key, v in ref[a].items():
        n += 1
        if key not in mc: miss += 1; continue
        if mc[key] != v:
            diff += 1
            if patch and (holes(v) == holes(mc[key]) or mc[key] == key) and key in LOC: edits[LOC[key][0]].append((LOC[key][1], LOC[key][2], lit(v))); continue
            print(f"{a}|{key}\n  R {v!r}\n  M {mc[key]!r}")
    print(f"## {a}: {n} Framework strings, {miss} keys not found in Mono sources, {diff} differ", file=sys.stderr)

for p, es in edits.items():
    t = p.read_text(errors="replace")
    for st, en, new in sorted(es, reverse=True): t = t[:st] + new + t[en:]
    p.write_text(t); print("patched", len(es), p, file=sys.stderr)
