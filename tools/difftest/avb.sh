#!/usr/bin/env bash
# Quick loop for the Microsoft.VisualBasic runtime test: rebuild the dll, push the overlay and run avb; usage: avb.sh [AVB_ONLY prefixes, comma separated]
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
"$HERE/locked-make.sh" Microsoft.VisualBasic.dll >"$ROOT/tmp/logs/vbbuild.log" 2>&1 || { grep -E "error" "$ROOT/tmp/logs/vbbuild.log" | head -20; exit 1; }
"$HERE/make-overlay.sh" >/dev/null
AVB_ONLY="${1:-}" TESTS_ONLY=avb "$HERE/run.sh" --overlay "$ROOT/tmp/difftest/overlay" 2>&1 | grep -E "^## avb|unexplained"
