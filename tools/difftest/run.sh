#!/usr/bin/env bash
# One iteration: build -> run on the Windows VM (native CLR vs Mono runtime) -> compare -> report.
# usage: run.sh [--slow] [--with-runtime] [--overlay dir] [--vm win10ltsc]   (first run on a VM needs --with-runtime)
# Exit status: 0 no unexplained differences, 1 differences, 2 infrastructure failure.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
VMLAB="${VMLAB:-$HOME/Projekty/vmlab}"; VM=win10ltsc; build_args=()
while [ $# -gt 0 ]; do case $1 in --vm) VM=$2; shift;; *) build_args+=("$1");; esac; shift; done
# every VM gets its own work dir, so two runs on two VMs never touch each other
if [ "$VM" = win10ltsc ]; then OUT="$ROOT/tmp/difftest"; else OUT="$ROOT/tmp/difftest-${VM#win10ltsc-}"; fi
mkdir -p "$OUT"; export DIFFTEST_OUT="$OUT"; CACHE="$ROOT/tmp/difftest/refcache"; export DIFFTEST_CACHE="$CACHE"
timeout=900; for a in "${build_args[@]}"; do [ "$a" = --slow ] && timeout=3000; done
DIFFTEST_VM="$VM" "$HERE/build.sh" "${build_args[@]}" >/dev/null || { echo "build failed"; exit 2; }
cd "$VMLAB"
just up "$VM" >/dev/null
mkdir -p tmp && cp "$OUT/bundle.cmd" "tmp/difftest-bundle-$VM.cmd"
log="$(VMLAB_TIMEOUT_S="${VMLAB_TIMEOUT_S:-$timeout}" just run "$VM" "tmp/difftest-bundle-$VM.cmd" 2>&1)" || { echo "$log" | tail -20; exit 2; }
art="$(sed -n 's/.*artefakty=\(.*\/\)$/\1/p' <<<"$log" | tail -1)"
[ -n "$art" ] || { echo "$log"; exit 2; }
last="$OUT/last"; rm -rf "$last"; mkdir -p "$last"; cp "$art"/mono__* "$last"/; cp "$art"/ref__* "$last"/ 2>/dev/null || true
cp "$art/times.txt" "$last/" 2>/dev/null || true
cache="$CACHE"
while IFS=$'\t' read -r n key; do
    if [ -f "$last/ref__${n}__rc.txt" ]; then
        [ "$(tr -d ' \r\n' <"$last/ref__${n}__rc.txt")" = 258 ] || { rm -rf "$cache/$key"; mkdir -p "$cache/$key"; cp "$last"/ref__"${n}"__* "$cache/$key"/ && touch "$cache/$key/.complete"; }
    elif [ -f "$cache/$key/.complete" ]; then cp "$cache/$key"/ref__* "$last"/
    fi
done <"$OUT/refkeys.txt"
[ -f "$last/times.txt" ] && cat "$last/times.txt" | tail -40 | sed "s/^/time: /" | head -0 || true
[ -f "$OUT/pending.manifest" ] && mv "$OUT/pending.manifest" "$OUT/pushed.manifest"
cd "$HERE"; set +e
python3 -I compare.py "$last" --known known.txt; rc=$?
echo "artifacts: $art   report: $last/report/report.md"
exit $rc
