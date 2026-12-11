#!/usr/bin/env bash
# Serialises VM runs between concurrent agents sharing this tree: usage: locked-run.sh <agent> [run.sh args...]
# Holds the VM lock for overlay + run, then keeps a private copy of the results in tmp/difftest/last-<agent>.
set -uo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
agent=$1; shift
mkdir -p "$ROOT/tmp"
exec 9>"$ROOT/tmp/vm.lock"
echo "[$agent] waiting for the VM lock"; flock -w 5400 9 || { echo "VM lock timeout"; exit 2; }
echo "[$agent] VM lock acquired $(date +%T)"
if [ -z "${NO_OVERLAY:-}" ] && ! printf '%s\n' "$@" | grep -qx -- --overlay; then
  ( exec 8>"$ROOT/tmp/build.lock"; flock -w 3600 8 && "$HERE/make-overlay.sh" >/dev/null ) && set -- "$@" --overlay "$ROOT/tmp/difftest/overlay"
fi
"$HERE/run.sh" "$@"; rc=$?
rm -rf "$ROOT/tmp/difftest/last-$agent"; cp -a "$ROOT/tmp/difftest/last" "$ROOT/tmp/difftest/last-$agent" 2>/dev/null
echo "[$agent] results copied to tmp/difftest/last-$agent (report: tmp/difftest/last-$agent/report/report.md)"
exit $rc
