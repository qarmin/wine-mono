#!/usr/bin/env bash
# Builds tmp/difftest/bundle.cmd: a self-extracting batch file (zip appended) that runs every test
# on the native .NET Framework CLR (ref/) and on the Mono runtime in C:\mono-rt (mono/).
# usage: build.sh [--with-runtime] [--slow] [--overlay dir]
#   --slow          also build tests-slow/ (the reflection fuzzer, minutes instead of seconds)
#   --with-runtime  also ship the runtime from tmp/wm (wine-mono release) - needed once per VM
#   --overlay dir   copy dir over C:\mono-rt (e.g. freshly built lib\mono\4.5\*.dll) - the fast loop
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
OUT="${DIFFTEST_OUT:-$ROOT/tmp/difftest}"; STAGE="$OUT/stage"; CACHE="${DIFFTEST_CACHE:-$ROOT/tmp/difftest/refcache}"
rm -f "$OUT/pending.manifest"
rt=0; overlay=""; slow=0
while [ $# -gt 0 ]; do case $1 in --with-runtime) rt=1;; --slow) slow=1;; --overlay) overlay=$2; shift;; *) echo "bad arg $1"; exit 2;; esac; shift; done
API="$ROOT/tmp/wm/wine-mono-11.3.0/lib/mono/4.8-api"
rm -rf "$STAGE"; mkdir -p "$STAGE/tests"
for f in "$HERE"/tests/*.cs; do
    n=$(basename "$f" .cs)
    [ -n "${TESTS_ONLY:-}" ] && [[ " $TESTS_ONLY " != *" $n "* ]] && continue
    refs=(); case $n in render|draw) refs=(-r:System.Drawing -r:System.Windows.Forms);; apidump) refs=();; enums) refs=(-r:System.Core -r:System.Drawing -r:System.Windows.Forms -r:System.Xml -r:System.Data);; sys) refs=(-r:System.Core -r:System.Xml -r:System.Xml.Linq -r:System.Net.Http -r:System.Runtime.Serialization -r:System.Security -r:System.Web -r:System.Runtime.Serialization.Formatters.Soap -r:System.Configuration -r:System.Windows.Forms -r:System.IO.Compression -r:System.IO.Compression.FileSystem);; issues) refs=(-r:System.Core -r:System.Drawing -r:System.Windows.Forms -r:System.Data -r:System.Xml -r:System.Configuration -r:System.Runtime.Remoting -r:System.Management -r:System.Security);; cultures) refs=();; resdump) refs=(-r:System.Xml);; wfevents) refs=(-r:System.Core -r:System.Drawing -r:System.Windows.Forms);; genf) refs=(-r:System.Core -r:System.Web -r:System.Drawing);; gene) refs=(-r:System.Core -r:System.Web -r:System.ComponentModel.DataAnnotations -r:System.Configuration -r:System.Web.Extensions -r:System.Drawing);; gend) refs=(-r:System.Core -r:System.Data -r:System.Xml -r:System.Xml.Linq);; genc) refs=(-r:System.Core -r:System.Web -r:System.IO.Compression -r:System.Drawing -r:System.Windows.Forms);; genb) refs=(-r:System.Core -r:System.Data -r:System.Xml -r:System.Runtime.Serialization);; gen) refs=(-r:System.Core -r:System.Numerics -r:System.Xml -r:System.Web);; aser) refs=(-r:System.Core -r:System.Xml -r:System.Xml.Linq -r:System.Data -r:System.Runtime.Serialization -r:System.Runtime.Serialization.Formatters.Soap);; adyn) refs=(-r:System.Core -r:Microsoft.CSharp -r:System.Web.Extensions -r:System.Xml);; acomp) refs=(-r:System.Core -r:System.Security -r:System.IO.Compression -r:System.IO.Compression.FileSystem);;  acoll) refs=(-r:System.Core -r:System.Numerics);; athr) refs=(-r:System.Core);; aipc) refs=(-r:System.Core);; axlinq) refs=(-r:System.Core -r:System.Xml -r:System.Xml.Linq);; acal|amisc|asym|arx) refs=(-r:System.Core);; atask) refs=(-r:System.Core);; axsd) refs=(-r:System.Core -r:System.Xml);; ahttp) refs=(-r:System.Core -r:System.Net.Http);; aexpr) refs=(-nowarn:618,169,414,649,67,219 -r:System.Core -r:Microsoft.CSharp -r:System.Runtime.Serialization);; adcs) refs=(-nowarn:618,169,414,649 -r:System.Core -r:System.Xml -r:System.Xml.Linq -r:System.Runtime.Serialization -r:System.Data -r:System.Drawing -r:System.Numerics -r:Microsoft.VisualBasic);; alang) refs=(-unsafe -nowarn:618,612,169,414,649,67 -r:System.Core -r:System.Runtime.Remoting -r:System.Security -r:System.Configuration);; alinq) refs=(-unsafe -r:System.Core -r:System.Xml.Linq -r:Microsoft.CSharp);; avberr) refs=(-r:Microsoft.VisualBasic);; avbprobe) refs=(-r:Microsoft.VisualBasic);; avb) refs=(-r:System.Core -r:Microsoft.VisualBasic);; areg) refs=(-r:System.Core);; awf|awf2|adrawerr|awfprobe) refs=(-r:System.Core -r:System.Data -r:System.Drawing -r:System.Windows.Forms);; awmi) refs=(-r:System.Core -r:System.Management);; aconf) refs=(-r:System.Core -r:System.Configuration -r:System.Drawing -r:System.Xml -r:System.Web);; adata) refs=(-r:System.Core -r:System.Data);; anet) refs=(-r:System.Core -r:System.Web -r:System.Net.Http);; awcf) refs=(-r:System.Core -r:System.ServiceModel -r:System.Runtime.Serialization -r:System.Xml -r:System.Web.Services -r:System.IdentityModel);; adiag) refs=(-unsafe -nowarn:618 -r:System.Core -r:System.Data -r:System.Xml -r:System.Configuration -r:System.Drawing -r:System.Transactions -r:System.Runtime.Remoting -r:System.Runtime.Serialization -r:System.Net.Http);; arefl) refs=(-unsafe -nowarn:618,612 -r:System.Core -r:System.Numerics -r:System.Data -r:System.Xml -r:System.Drawing -r:System.Windows.Forms -r:System.Web -r:System.Configuration -r:System.Runtime.Serialization -r:System.Net.Http -r:System.IO.Compression -r:System.Management -r:System.Security -r:System.Xml.Linq -r:Microsoft.CSharp -r:Microsoft.VisualBasic -r:System.ServiceModel -r:System.Transactions -r:System.Runtime.Remoting);; acert) refs=(-r:System.Core -r:System.Security -r:System.Xml);; afs) refs=(-r:System.Core);; aord) refs=(-r:System.Core -r:System.Data -r:System.Xml -r:System.Drawing -r:System.Windows.Forms);; avec) refs=(-r:System.Core -r:System.Numerics);; bcl) refs=(-r:System.Core -r:System.Xml -r:System.Numerics -r:System.Runtime.Serialization -r:System.Configuration);; atx) refs=(-nowarn:618,612 -r:System.Core -r:System.Transactions -r:System.Runtime.Caching -r:WindowsBase -r:System.IO.Compression -r:System.IdentityModel -r:System.Xml);; esac
    mcs -nologo -nostdlib -lib:"$API" -r:mscorlib.dll -r:System.dll -platform:x86 -debug- "${refs[@]}" -out:"$STAGE/tests/$n.exe" "$f" "$HERE/targetfw.inc.cs"
done
if [ $slow = 1 ]; then
    mkdir -p "$STAGE/tests-slow"
    for f in "$HERE"/tests-slow/*.cs; do
        [ -n "${SLOW_ONLY:-}" ] && [[ " $SLOW_ONLY " != *" $(basename "$f" .cs) "* ]] && continue
        mcs -nologo -nostdlib -lib:"$API" -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Numerics.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -platform:x86 -debug- -out:"$STAGE/tests-slow/$(basename "$f" .cs).exe" "$f" "$HERE/targetfw.inc.cs"
    done
fi
i686-w64-mingw32-gcc -O2 -o "$STAGE/monohost.exe" "$HERE/monohost.c"
cp "$HERE/guest-run.cmd" "$STAGE/run.cmd"
: >"$STAGE/fuzz-env.cmd"
for v in FUZZ_ASSEMBLIES FUZZ_COMBOS FUZZ_BUDGET_S FUZZ_PROPS_FILTER FUZZ_PROPS_PNG FUZZ_PROPS_MAX FUZZ_MESSAGES DIFFTEST_PAR DIFFTEST_TIMEOUT_S AVB_PARTS AVB_ONLY AWMI_ONLY; do [ -n "${!v:-}" ] && echo "set $v=${!v}" >>"$STAGE/fuzz-env.cmd"; done
# The native CLR side does not depend on the Mono build: its results are cached per test exe (+ fuzz env + VM), and only tests without a cache entry run on ref.
: >"$STAGE/skipref.txt"; : >"$OUT/refkeys.txt"; mkdir -p "$CACHE"
envhash=$(sha256sum "$STAGE/fuzz-env.cmd" | cut -c1-16)
for f in "$STAGE"/tests/*.exe "$STAGE"/tests-slow/*.exe; do
    [ -f "$f" ] || continue
    n=$(basename "$f" .exe); [[ $n =~ ^(sys|issues|bcl|wfevents|render)$ ]] && continue
    key=$(printf '%s %s %s' "$(sha256sum "$f" | cut -c1-24)" "$envhash" "${DIFFTEST_VM:-win10ltsc}" | sed s/-b$// | sha256sum | cut -c1-24)
    printf '%s\t%s\n' "$n" "$key" >>"$OUT/refkeys.txt"
    [ -z "${DIFFTEST_NOCACHE:-}" ] && [ -f "$CACHE/$key/.complete" ] && printf "%s\r\n" "$n" >>"$STAGE/skipref.txt"
done
echo "ref cache: $(wc -l <"$STAGE/skipref.txt") of $(wc -l <"$OUT/refkeys.txt") cacheable tests skipped on the native CLR" >&2
if [ $rt = 1 ]; then
    RT="$ROOT/tmp/wm/wine-mono-11.3.0"; [ -d "$RT" ] || { echo "missing $RT (see tools/difftest/README.md)"; exit 1; }
    mkdir -p "$STAGE/rt/bin" "$STAGE/rt/lib/mono"
    cp "$RT/bin/libmono-2.0-x86.dll" "$STAGE/rt/bin/"; cp -r "$RT/etc" "$STAGE/rt/etc"
    cp -rL "$RT/lib/mono/4.5" "$RT/lib/mono/gac" "$STAGE/rt/lib/mono/"; cp -r "$RT/lib/x86" "$STAGE/rt/lib/x86"
    python3 -I - "$STAGE" <<'PY'
import sys, zipfile, os
s = sys.argv[1]
with zipfile.ZipFile(s + "/rt.zip", "w", zipfile.ZIP_DEFLATED, 1) as z:
    for d, _, fs in os.walk(s + "/rt"):
        for f in fs:
            p = os.path.join(d, f); z.write(p, os.path.relpath(p, s + "/rt"))
PY
    rm -rf "$STAGE/rt"
fi
if [ -n "$overlay" ]; then
    # only files whose hash differs from what was last pushed to the VM go into the upload
    PUSHED="$OUT/pushed.manifest"; [ $rt = 1 ] && : >"$PUSHED"; touch "$PUSHED"
    python3 -I - "$overlay" "$STAGE/rt-overlay" "$PUSHED" "$OUT/pending.manifest" <<'PY'
import sys, os, hashlib, shutil
src, dst, pushed, pending = sys.argv[1:]
old = dict(l.rstrip("\n").split("\t", 1)[::-1] for l in open(pushed) if "\t" in l)
new, n = {}, 0
for d, _, fs in os.walk(src):
    for f in fs:
        p = os.path.join(d, f); rel = os.path.relpath(p, src)
        h = hashlib.sha256(open(p, "rb").read()).hexdigest(); new[rel] = h
        if old.get(rel) != h:
            os.makedirs(os.path.dirname(os.path.join(dst, rel)) or dst, exist_ok=True); shutil.copy(p, os.path.join(dst, rel)); n += 1
open(pending, "w").write("".join(f"{h}\t{r}\n" for r, h in new.items()))
print(f"overlay: {n} of {len(new)} files changed since last push", file=sys.stderr)
PY
fi
python3 -I - "$STAGE" "$OUT/bundle.cmd" <<'PY'
import sys, zipfile, os
stage, out = sys.argv[1:]
zp = stage + ".zip"
with zipfile.ZipFile(zp, "w", zipfile.ZIP_DEFLATED, 1) as z:
    for d, _, fs in os.walk(stage):
        for f in fs:
            p = os.path.join(d, f); z.write(p, os.path.relpath(p, stage))
head = r'''@echo off
powershell -NoProfile -Command "$b=[IO.File]::ReadAllBytes('%~f0'); $m=[Text.Encoding]::ASCII.GetBytes('#ZIP'+'START#'); for($i=0;$i -lt $b.Length-$m.Length;$i++){ $k=0; while($k -lt $m.Length -and $b[$i+$k] -eq $m[$k]){$k++}; if($k -eq $m.Length){break} }; $o=$i+$m.Length; [IO.File]::WriteAllBytes('b.zip',$b[$o..($b.Length-1)]); Expand-Archive -Force b.zip ."
call run.cmd
exit /b %errorlevel%
#ZIPSTART#'''
with open(out, "wb") as f:
    f.write(head.replace("\n", "\r\n").encode() + zipfile.ZipFile(zp).fp.read() if False else head.replace("\n", "\r\n").encode() + open(zp, "rb").read())
PY
ls -la "$OUT/bundle.cmd"
