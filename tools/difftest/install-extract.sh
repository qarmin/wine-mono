#!/usr/bin/env bash
# Installs an untrusted installer (Inno Setup/NSIS style silent switches) inside the throw-away Windows VM and brings the installed files back as a zip, for apps that cannot be unpacked on Linux (no innoextract).
# usage: install-extract.sh <name> <installer.exe> [silent switches, default: /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /DIR=C:\appinst]
# Result: tmp/apps/<name>-inst/appinst.zip (extract it into its own new directory).
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
name=$1; inst=$(readlink -f "$2"); shift 2
sw=${*:-/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /DIR=C:\\appinst}
OUT="$ROOT/tmp/apps/$name-inst"; STAGE="$OUT/stage"; VMLAB="${VMLAB:-$HOME/Projekty/vmlab}"; VM=win10ltsc
rm -rf "$OUT"; mkdir -p "$STAGE"; cp "$inst" "$STAGE/setup.exe"
cat >"$STAGE/run.cmd" <<CMD
@echo off
start /wait "" "%CD%\setup.exe" $sw
powershell -NoProfile -Command "Compress-Archive -Force -Path C:\appinst\* -DestinationPath '%CD%\ref__install__appinst.zip'"
dir C:\appinst /s > "%CD%\ref__install__list.txt"
echo done
CMD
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
open(out, "wb").write(head.replace("\n", "\r\n").encode() + open(zp, "rb").read())
PY
exec 9>"$ROOT/tmp/vm.lock"; echo "[install] waiting for the VM lock"; flock -w 5400 9
cd "$VMLAB"; just up "$VM" >/dev/null; mkdir -p tmp; cp "$OUT/bundle.cmd" "tmp/inst-$name.cmd"
log="$(VMLAB_TIMEOUT_S="${VMLAB_TIMEOUT_S:-1200}" just run "$VM" "tmp/inst-$name.cmd" 2>&1)" || :
art="$(sed -n 's/.*artefakty=\(.*\/\)$/\1/p' <<<"$log" | tail -1)"; [ -n "$art" ] || { echo "$log" | tail -20; exit 2; }
cp "$art"/ref__install__* "$OUT/" 2>/dev/null || true
ls -la "$OUT"
