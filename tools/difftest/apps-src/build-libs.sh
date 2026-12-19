#!/usr/bin/env bash
# usage: build-libs.sh <outdir> <source.cs> <dll-dir>: copies the dlls, compiles the source against all of them (4.8 reference assemblies) and writes the binding redirect config.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
out=$1; src=$2; dlls=$3; name=$(basename "$src" .cs)
API="$ROOT/tmp/wm/wine-mono-11.3.0/lib/mono/4.8-api"
mkdir -p "$out"; cp "$dlls"/*.dll "$out/"
mcs -nologo -nostdlib -lib:"$API","$API/Facades" -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Xml.dll -r:System.Numerics.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:Microsoft.CSharp.dll -r:netstandard.dll -r:System.Runtime.dll -platform:x86 -debug- $(ls "$out"/*.dll | grep -viE "${EXCLUDE_REFS:-SQLite.Interop|e_sqlite3|libgit2|WebView2Loader}" | sed "s/^/-r:/") -out:"$out/$name.exe" "$src" 2>&1 | grep -v warning || true
mcs -nologo -out:"$ROOT/tmp/mkconfig.exe" "$ROOT/tools/difftest/apps-src/mkconfig.cs"
MONO_PATH="$ROOT/tmp/j/lib" "$ROOT/build/mono-unix/mono/mini/mono-sgen" "$ROOT/tmp/mkconfig.exe" "$out" "$name.exe"
