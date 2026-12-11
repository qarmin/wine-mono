#!/usr/bin/env bash
# Rebuild the managed classes you touched, push them to the VM and print only what is left: unexplained differences summary + triage.
# usage: regress.sh [make target ...] [-- run.sh args]     e.g. regress.sh System.Drawing.dll mscorlib.dll -- --slow
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
export PATH="$ROOT/tmp/autotools/bin:$PATH"
targets=(); while [ $# -gt 0 ] && [ "$1" != "--" ]; do targets+=("$1"); shift; done; [ "${1:-}" = "--" ] && shift
cd "$ROOT"
[ ${#targets[@]} -gt 0 ] && make "${targets[@]}" 2>&1 | grep -E "error|Error" || true
"$HERE/make-overlay.sh" >/dev/null
rc=0; "$HERE/run.sh" --overlay "$ROOT/tmp/difftest/overlay" "$@" >"$ROOT/tmp/regress.log" 2>&1 || rc=$?
last="$ROOT/tmp/difftest/last/report"
[ -f "$last/report.md" ] || { tail -20 "$ROOT/tmp/regress.log"; exit 2; }
sed -n '/## Pixels/,/identical/p' "$last/report.md"
grep -E "^## |differ \(|unexplained" "$last/report.md" "$ROOT/tmp/regress.log" | head -20 || true
python3 -I "$HERE/triage.py" "$last" || true
exit $rc
