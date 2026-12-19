#!/usr/bin/env python3
"""Compares the ref__* (native .NET Framework) and mono__* (Mono runtime) results of one run.

usage: compare.py <run-artifact-dir> [-o report-dir] [--known known.txt]
Writes report.md (+ diff PNGs) and exits 1 when there are differences not listed in the known file.
Known-file lines: `<kind>:<name>` (kinds: case, api, file, pixels); `#` starts a comment.
"""
import argparse, collections, pathlib, re, sys
from PIL import Image, ImageChops


JOBDIR = re.compile(r"C:[/\\\\]+vmlab[/\\\\]+out[/\\\\]+[0-9a-f-]+[/\\\\]+work(?:[/\\\\]+work-(?:ref|mono)-[A-Za-z0-9_]+)?", re.I)


def read_cases(path):
    out = {}
    if path.exists():
        for line in path.read_text(errors="replace").splitlines():
            k, _, v = line.partition("\t")
            out[k] = JOBDIR.sub("<JOB>", v)
    return out


def compare_cases(run, test, known, rep, fname="stdout.txt"):
    ref, mono = read_cases(run / f"ref__{test}__{fname}"), read_cases(run / f"mono__{test}__{fname}")
    bad = [(k, ref.get(k, "<absent>"), mono.get(k, "<absent>")) for k in sorted(set(ref) | set(mono)) if ref.get(k) != mono.get(k)]
    new = [b for b in bad if f"case:{test}.{b[0]}" not in known]
    rep.append(f"## {test}: {len(ref)} cases, {len(bad)} differ ({len(bad) - len(new)} known)\n")
    for k, r, m in new:
        rep.append(f"- `{k}`\n  - ref : `{r[:300]}`\n  - mono: `{m[:300]}`")
    rep.append("")
    return len(new)


def compare_api(run, known, rep, kind="api"):
    names = sorted({p.name.split("__", 2)[2] for p in run.glob(f"ref__apidump__{kind}-*.txt")})
    total = 0
    rep.append("## API surface (public + protected members, via reflection)\n" if kind == "api" else "## API metadata (flags, attributes, interfaces, constants, enum values, parameters)\n")
    rep.append("| assembly | ref lines | missing in mono | extra in mono |\n|---|---|---|---|")
    detail = []
    for n in names:
        ref = set((run / f"ref__apidump__{n}").read_text().splitlines())
        mp = run / f"mono__apidump__{n}"
        mono = set(mp.read_text().splitlines()) if mp.exists() else set()
        missing, extra = sorted(ref - mono), sorted(mono - ref)
        total += 0 if f"{kind}:{n}" in known else len(missing)
        rep.append(f"| {n.split("-", 1)[1][:-4]} | {len(ref)} | {len(missing)} | {len(extra)} |")
        if missing:
            detail.append((n, missing))
    for n, missing in detail:
        types = collections.Counter(l.split(" ", 2)[1].split("::")[0] for l in missing if l.split(" ", 1)[0] in ("M", "METH", "FIELD", "TYPE", "ENUM", "GEN"))
        rep.append(f"\n### {n.split("-", 1)[1][:-4]}: top types by missing members\n")
        for t, c in types.most_common(15):
            rep.append(f"- `{t}`: {c}")
        (run / "report" / f"missing-{n}").write_text("\n".join(missing) + "\n")
    rep.append("\nFull lists: `missing-*.txt` next to this report.\n")
    return total


def meta_key(l):
    k = l.split(" ")
    if k[0] == "METH":
        return "METH " + l.split(" params=")[0].rsplit(" ", 1)[0]
    if k[0] == "FIELD":
        return "FIELD " + " ".join(k[1:3])
    if k[0] == "TYPE":
        return "TYPE " + k[1]
    return l


def compare_meta(run, known, rep):
    """Members present on both sides whose flags/attributes/interfaces/constants differ (missing/extra members are apidump's job)."""
    rep.append("## API metadata: members on both sides with different flags, attributes, interfaces, constants, enum values, parameters\n")
    rep.append("| assembly | changed | ref-only | mono-only |\n|---|---|---|---|")
    total, detail = 0, []
    for rp in sorted(run.glob("ref__apidump__meta-*.txt")):
        n = rp.name.split("__", 2)[2]
        mp = run / rp.name.replace("ref__", "mono__", 1)
        r = set(rp.read_text().splitlines())
        m = set(mp.read_text().splitlines()) if mp.exists() else set()
        rk, mk = {meta_key(l): l for l in r - m}, {meta_key(l): l for l in m - r}
        changed = sorted(k for k in rk if k in mk)
        total += 0 if f"meta:{n}" in known else len(changed)
        rep.append(f"| {n.split('-', 1)[1][:-4]} | {len(changed)} | {len(rk) - len(changed)} | {len(mk) - len(changed)} |")
        if changed:
            detail.append((n, [f"{rk[k]}\n    -> mono: {mk[k]}" for k in changed]))
    for n, lines in detail:
        (run / "report" / f"changed-{n}").write_text("\n".join(lines) + "\n")
    rep.append("\nPairs: `changed-meta-*.txt` next to this report (ref line, then the mono line).\n")
    return total


def compare_fuzz(run, known, rep, out, test="fuzz"):
    rep.append("## Reflection fuzzer (every public method, deterministic argument pool)\n")
    names = sorted({p.name.split("__", 2)[2] for p in run.glob(f"ref__{test}__fuzz_*.txt")})
    unexplained = set()
    for n in names:
        ref, mono = read_cases(run / f"ref__{test}__{n}"), read_cases(run / f"mono__{test}__{n}")
        kinds = collections.Counter()
        per_method = collections.defaultdict(list)
        rows = []
        for k in sorted(set(ref) | set(mono)):
            r, m = ref.get(k), mono.get(k)
            if r == m:
                kinds["agree"] += 1; continue
            if r is None or m is None:
                kind = "only-on-ref" if m is None else "only-on-mono"
            elif r.startswith(("TIMEOUT", "CRASH")) or m.startswith(("TIMEOUT", "CRASH")):
                kind = "hang-or-crash"
            elif r.startswith("THROW") and m.startswith("THROW"):
                kind = "exception-type-differs" if r.split(":")[0] != m.split(":")[0] else "exception-message-differs"
            elif r.startswith("THROW"):
                kind = "throws-on-ref-only"
            elif m.startswith("THROW"):
                kind = "throws-on-mono-only"
            else:
                kind = "value-differs"
            kinds[kind] += 1
            meth = re.sub(r"#[0-9.]*$", "", k).split(" . ")[-1]
            per_method[(kind, meth)].append((k, r, m))
            rows.append(f"{kind}\t{k}\t{r}\t{m}")
        (out / f"fuzz-diffs-{n}").write_text("\n".join(rows) + "\n")
        total = sum(kinds.values())
        rep.append(f"### {n[5:-4]}: {total} cases, {kinds['agree']} agree\n")
        rep.append("| kind | cases | methods |\n|---|---|---|")
        for kd, c in kinds.most_common():
            if kd != "agree":
                rep.append(f"| {kd} | {c} | {sum(1 for (k2, _) in per_method if k2 == kd)} |")
        rep.append("\nTop differing methods (kind, cases, first example):\n")
        for (kd, meth), ex in [x for x in sorted(per_method.items(), key=lambda kv: -len(kv[1])) if not x[0][0].startswith("only-on")][:20]:
            k0, r0, m0 = ex[0]
            rep.append(f"- {kd} x{len(ex)} `{meth}` e.g. `{k0.split(' . ')[-1][-60:]}` ref=`{str(r0)[:80]}` mono=`{str(m0)[:80]}`")
        rep.append("")
        for (kd, meth) in per_method:
            if kd != "only-on-ref" and kd != "only-on-mono" and f"fuzz:{meth}" not in known:
                unexplained.add(meth)
    rep.append(f"Full per-case lists: `fuzz-diffs-*.txt`. Distinct differing methods not in known.txt: {len(unexplained)}\n")
    return len(unexplained)


def compare_images(run, known, rep, outdir):
    names = sorted({p.name.split("__", 2)[2] for p in run.glob("ref__*__*.png")})
    rep.append("## Pixels\n\n| image | size ref/mono | differing px | % | max channel delta |\n|---|---|---|---|---|")
    bad = 0
    same = 0
    for n in names:
        rp = next(run.glob(f"ref__*__{n}"))
        mp = run / rp.name.replace("ref__", "mono__", 1)
        if not mp.exists():
            rep.append(f"| {n} | - | mono image missing | | |"); bad += f"pixels:{n}" not in known; continue
        a, b = Image.open(rp).convert("RGBA"), Image.open(mp).convert("RGBA")
        if a.size != b.size:
            rep.append(f"| {n} | {a.size}/{b.size} | size differs | | |"); bad += f"pixels:{n}" not in known; continue
        diff = ImageChops.difference(a, b)
        mask = diff.convert("RGB").convert("L").point(lambda v: 255 if v else 0)
        px = mask.histogram()[255]
        mx = max((c[1] for c in diff.getextrema()), default=0)
        if px:
            rep.append(f"| {n} | {a.size[0]}x{a.size[1]} | {px} | {100 * px / (a.size[0] * a.size[1]):.2f} | {mx} |")
            same -= 1
        same += 1
        if px:
            side = Image.new("RGBA", (a.width * 3, a.height), "white")
            side.paste(a, (0, 0)); side.paste(b, (a.width, 0))
            red = Image.new("RGBA", a.size, (255, 0, 0, 255)); red.putalpha(mask)
            base = a.copy(); base.alpha_composite(red)
            side.paste(base, (a.width * 2, 0))
            side.save(outdir / f"diff-{n}")
            bad += f"pixels:{n}" not in known
    rep.append(f"\n{same} of {len(names)} images are pixel-identical.")
    rep.append("\nDiff images (ref | mono | ref with differing pixels in red): `diff-*.png`.\n")
    return bad


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("run", type=pathlib.Path)
    ap.add_argument("-o", "--out", type=pathlib.Path)
    ap.add_argument("--known", type=pathlib.Path)
    a = ap.parse_args()
    run = a.run
    out = a.out or run / "report"
    out.mkdir(exist_ok=True)
    (run / "report").mkdir(exist_ok=True)
    known = set()
    if a.known and a.known.exists():
        known = {l.split("#")[0].strip() for l in a.known.read_text().splitlines() if l.split("#")[0].strip()}
    rep, fails = ["# Differential report: native .NET Framework vs Mono runtime\n"], 0
    for t in sorted({p.name.split("__")[1] for p in run.glob("ref__*__rc.txt")}):
        rc = {s: (run / f"{s}__{t}__rc.txt").read_text().strip() if (run / f"{s}__{t}__rc.txt").exists() else "?" for s in ("ref", "mono")}
        rep.append(f"- `{t}`: exit ref={rc['ref']} mono={rc['mono']}")
        for s in ("ref", "mono"):
            err = run / f"{s}__{t}__stderr.txt"
            if err.exists() and err.stat().st_size:
                rep.append(f"  - {s} stderr: `{err.read_text(errors='replace').strip().splitlines()[0][:200]}`")
        if t in ("bcl", "enums", "issues", "sys", "gen", "genb", "genc", "gend", "gene", "genf", "render", "draw", "amissref", "aresx", "aswitch", "amarshal", "amath", "adyn", "aser", "afmtdouble", "adec", "aord", "afs", "awatch", "acomp", "acert", "acoll", "athr", "arefl", "acal", "amisc", "asym", "adiag", "awcf", "anet", "adata", "aconf", "atx", "avb", "areg", "awmi", "awf", "awf2", "adrawerr", "arx", "alinq", "atask", "alang", "axsd", "ahttp", "adcs", "aexpr", "axlinq", "aipc"):
            if t in ("bcl", "enums", "issues", "sys", "gen", "genb", "genc", "gend", "gene", "genf", "amissref", "aresx", "aswitch", "amarshal", "amath", "adyn", "aser", "afmtdouble", "adec", "aord", "afs", "awatch", "acomp", "acert", "acoll", "athr", "arefl", "acal", "amisc", "asym", "adiag", "awcf", "anet", "adata", "aconf", "atx", "avb", "areg", "awmi", "awf", "awf2", "adrawerr", "arx", "alinq", "atask", "alang", "axsd", "ahttp", "adcs", "aexpr", "axlinq", "aipc"):
                fails += compare_cases(run, t, known, rep)
            if t == "draw":
                fails += compare_cases(run, t, known, rep, "draw.txt")
        if rc["ref"] != rc["mono"]:
            fails += 1
    rep.append("")
    if list(run.glob("ref__apidump__api-*.txt")):
        fails += compare_api(run, known, rep)
    if list(run.glob("ref__apidump__meta-*.txt")):
        fails += compare_meta(run, known, rep)
    for tn in ("fuzz", "fuzzgallery", "fuzzprops"):
        if list(run.glob(f"ref__{tn}__fuzz_*.txt")):
            fails += compare_fuzz(run, known, rep, out, tn)
    imgs = compare_images(run, known, rep, out)
    fails += imgs
    for f in ("render",):
        r, m = run / f"ref__{f}__render.txt", run / f"mono__{f}__render.txt"
        if r.exists():
            rl, ml = r.read_text().splitlines(), m.read_text().splitlines() if m.exists() else []
            d = [(x, y) for x, y in zip(rl, ml) if x != y] + ([("<len>", "<len>")] if len(rl) != len(ml) else [])
            rep.append(f"## render.txt (layout/metrics): {len(d)} differ\n")
            for x, y in d:
                rep.append(f"- ref `{x}` / mono `{y}`")
            fails += sum(1 for x, _ in d if f"file:render.{x.split(chr(9))[0]}" not in known)
    (out / "report.md").write_text("\n".join(rep) + "\n")
    for p in (run / "report").glob("missing-*"):
        if out != run / "report":
            p.replace(out / p.name)
    print("\n".join(rep))
    print(f"\n{fails} unexplained difference(s); report in {out}")
    return 1 if fails else 0


sys.exit(main())
