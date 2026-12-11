#!/usr/bin/env bash
# One iteration: build -> run on the Windows VM (native CLR vs Mono runtime) -> compare -> report.
# usage: run.sh [--slow] [--with-runtime] [--overlay dir] [--vm win10ltsc]   (first run on a VM needs --with-runtime)
# Exit status: 0 no unexplained differences, 1 differences, 2 infrastructure failure.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
VMLAB="${VMLAB:-$HOME/Projekty/vmlab}"; VM=win10ltsc; build_args=()
while [ $# -gt 0 ]; do case $1 in --vm) VM=$2; shift;; *) build_args+=("$1");; esac; shift; done
timeout=900; for a in "${build_args[@]}"; do [ "$a" = --slow ] && timeout=3000; done
"$HERE/build.sh" "${build_args[@]}" >/dev/null || { echo "build failed"; exit 2; }
cd "$VMLAB"
just up "$VM" >/dev/null
mkdir -p tmp && cp "$ROOT/tmp/difftest/bundle.cmd" tmp/difftest-bundle.cmd
log="$(VMLAB_TIMEOUT_S="${VMLAB_TIMEOUT_S:-$timeout}" just run "$VM" tmp/difftest-bundle.cmd 2>&1)" || { echo "$log" | tail -20; exit 2; }
art="$(sed -n 's/.*artefakty=\(.*\/\)$/\1/p' <<<"$log" | tail -1)"
[ -n "$art" ] || { echo "$log"; exit 2; }
last="$ROOT/tmp/difftest/last"; rm -rf "$last"; mkdir -p "$last"; cp "$art"/{ref,mono}__* "$last"/
[ -f "$ROOT/tmp/difftest/pending.manifest" ] && mv "$ROOT/tmp/difftest/pending.manifest" "$ROOT/tmp/difftest/pushed.manifest"
cd "$HERE"; set +e
python3 -I compare.py "$last" --known known.txt; rc=$?
echo "artifacts: $art   report: $last/report/report.md"
exit $rc
