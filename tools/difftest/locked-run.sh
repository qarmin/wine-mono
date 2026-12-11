#!/usr/bin/env bash
# Serialises VM runs between concurrent agents sharing this tree: usage: locked-run.sh <agent> [run.sh args...]
# Picks the first free VM of DIFFTEST_VMS (default: every VM whose daemon is up among win10ltsc, win10ltsc-b), holds its lock for overlay + run,
# then keeps a private copy of the results in tmp/difftest/last-<agent>. An explicit --vm in the args pins the VM.
set -uo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
VMLAB="${VMLAB:-$HOME/Projekty/vmlab}"
agent=$1; shift
mkdir -p "$ROOT/tmp"
lockfile() { [ "$1" = win10ltsc ] && echo "$ROOT/tmp/vm.lock" || echo "$ROOT/tmp/vm-${1#win10ltsc-}.lock"; }
vm=""; prev=""; for a in "$@"; do [ "$prev" = --vm ] && vm=$a; prev=$a; done
if [ -n "$vm" ]; then candidates=("$vm"); else
  candidates=(); for v in ${DIFFTEST_VMS:-win10ltsc win10ltsc-b}; do [ "$v" = win10ltsc ] || [ -S "$VMLAB/run/$v.control" ] && candidates+=("$v"); done
  [ ${#candidates[@]} -gt 0 ] || candidates=(win10ltsc)
fi
echo "[$agent] waiting for a VM among: ${candidates[*]}"
deadline=$(( $(date +%s) + 5400 )); vm=""
while [ -z "$vm" ]; do
  for v in "${candidates[@]}"; do
    exec 9>"$(lockfile "$v")"
    if flock -n 9; then vm=$v; break; fi
  done
  [ -n "$vm" ] && break
  [ "$(date +%s)" -gt "$deadline" ] && { echo "VM lock timeout"; exit 2; }
  sleep 5
done
echo "[$agent] VM $vm lock acquired $(date +%T)"
[ -n "$(printf '%s\n' "$@" | grep -x -- --vm)" ] || set -- "$@" --vm "$vm"
OUT="$ROOT/tmp/difftest"; [ "$vm" = win10ltsc ] || OUT="$ROOT/tmp/difftest-${vm#win10ltsc-}"
if [ "$vm" != win10ltsc ] && [ ! -f "$OUT/pushed.manifest" ] && ! printf '%s\n' "$@" | grep -qx -- --with-runtime; then set -- "$@" --with-runtime; fi
if [ -z "${NO_OVERLAY:-}" ] && ! printf '%s\n' "$@" | grep -qx -- --overlay; then
  ( exec 8>"$ROOT/tmp/build.lock"; flock -w 3600 8 && DIFFTEST_OUT="$OUT" "$HERE/make-overlay.sh" >/dev/null ) && set -- "$@" --overlay "$OUT/overlay"
fi
"$HERE/run.sh" "$@"; rc=$?
rm -rf "$ROOT/tmp/difftest/last-$agent"; cp -a "$OUT/last" "$ROOT/tmp/difftest/last-$agent" 2>/dev/null
echo "[$agent] results copied to tmp/difftest/last-$agent (report: tmp/difftest/last-$agent/report/report.md)"
exit $rc
