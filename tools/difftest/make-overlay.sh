#!/usr/bin/env bash
# Collects what the Windows VM needs from the locally built image/ into tmp/difftest/overlay (symlinks resolved, no debug symbols).
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"; O="${DIFFTEST_OUT:-$ROOT/tmp/difftest}/overlay"
rm -rf "$O"; mkdir -p "$O/bin" "$O/lib/mono"
cp "$ROOT/image/bin/libmono-2.0-x86.dll" "$O/bin/"
# dangling links (WPF assemblies that are only built on Wine) are skipped; the released ones stay in place
cp -rL "$ROOT/image/lib/mono/4.5" "$ROOT/image/lib/mono/gac" "$O/lib/mono/" 2>/dev/null || true
cp -r "$ROOT/image/etc" "$O/etc"; mkdir -p "$O/lib/x86"; cp "$ROOT/image/lib/x86/MonoPosixHelper.dll" "$ROOT/image/lib/x86/libmono-btls-shared.dll" "$O/lib/x86/"
find "$O" \( -name '*.pdb' -o -name '*.mdb' \) -delete
du -sh "$O"
