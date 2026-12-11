#!/usr/bin/env bash
# One-time setup of the difftest harness: checks the host tools and unpacks the released wine-mono (PE runtime, managed libraries, 4.8 reference assemblies) into tmp/wm.
# The Windows VM itself comes from the vmlab project (win10ltsc with .NET Framework 4.8), see tools/difftest/README.md.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VER=${WINE_MONO_VERSION:-11.3.0}
missing=()
for t in mcs i686-w64-mingw32-gcc python3 curl tar 7z; do command -v "$t" >/dev/null || missing+=("$t"); done
python3 -c 'import PIL' 2>/dev/null || missing+=("python3-pil")
[ ${#missing[@]} -eq 0 ] || { echo "missing tools: ${missing[*]}"; exit 1; }
mkdir -p "$ROOT/tmp/wm"
if [ ! -d "$ROOT/tmp/wm/wine-mono-$VER" ]; then
    curl -fL -o "$ROOT/tmp/wm/wine-mono-$VER-x86.tar.xz" "https://dl.winehq.org/wine/wine-mono/$VER/wine-mono-$VER-x86.tar.xz"
    tar -C "$ROOT/tmp/wm" -xf "$ROOT/tmp/wm/wine-mono-$VER-x86.tar.xz"
fi
echo "ready: first run on a fresh VM is tools/difftest/run.sh --with-runtime"
