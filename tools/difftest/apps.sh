#!/usr/bin/env bash
# Runs a third-party application's managed code through jitall.exe on the native .NET Framework CLR and on the Mono runtime (Windows VM, never Wine).
# usage: apps.sh <name> <dir-with-the-application-files> [agent-name]
# PREREQ_MSI=path/to/vcredist.msi (optional, its directory is shipped, the file must be called vcredist.msi) is installed silently on the VM first (needed by C++/CLI assemblies, identical for both sides).
# LAUNCH=App.exe (optional) additionally starts that exe from the application directory on both sides for 25 seconds, recording whether it
# stays alive, its exit code and stderr (launch.txt); SKIP_JIT=1 skips the JIT pass. This is what exposes obfuscated code that only becomes valid at run time.
# LAUNCH_SECS=n changes the 25 second launch time.
# LAUNCH_ENV="NAME=value NAME2=value" sets environment variables for the launched process on both sides (e.g. MONO_LOG_LEVEL=debug MONO_LOG_MASK=all).
# Only top-level *.dll/*.exe/*.config/*.manifest files under 100 MB are shipped. Results: tmp/apps/<name>/{ref,mono}.txt and diff.txt.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
name=$1; src=$(cd "$2" && pwd); agent=${3:-apps}
OUT="$ROOT/tmp/apps/$name"; STAGE="$OUT/stage"; VMLAB="${VMLAB:-$HOME/Projekty/vmlab}"; VM=win10ltsc
API="$ROOT/tmp/wm/wine-mono-11.3.0/lib/mono/4.8-api"
rm -rf "$OUT"; mkdir -p "$STAGE/app"
find "$src" -maxdepth 1 -type f \( -iname '*.dll' -o -iname '*.exe' -o -iname '*.config' -o -iname '*.manifest' \) -size -100M -exec cp {} "$STAGE/app/" \;
[ -n "${PREREQ_MSI:-}" ] && { mkdir -p "$STAGE/prereq"; cp "$(dirname "$PREREQ_MSI")"/* "$STAGE/prereq/"; }
mcs -nologo -nostdlib -lib:"$API" -r:mscorlib.dll -r:System.dll -platform:x86 -debug- -out:"$STAGE/jitall.exe" "$HERE/apps/jitall.cs" "$HERE/targetfw.inc.cs"
printf '<?xml version="1.0"?>\n<configuration><startup useLegacyV2RuntimeActivationPolicy="true"><supportedRuntime version="v4.0"/></startup></configuration>\n' >"$STAGE/jitall.exe.config"
[ -n "${LAUNCH:-}" ] && echo "$LAUNCH" >"$STAGE/launch.txt"
[ -n "${LAUNCH_ENV:-}" ] && printf '%s\n' $LAUNCH_ENV >"$STAGE/launchenv.txt"
[ -n "${SKIP_JIT:-}" ] && : >"$STAGE/skipjit.txt"
i686-w64-mingw32-gcc -O2 -o "$STAGE/monohost.exe" "$HERE/monohost.c" -lpsapi
cat >"$STAGE/launch.ps1" <<'PS'
param($side, $exe, $secs, $job)
$app = "$job\app"
if (Test-Path "$job\launchenv.txt") { Get-Content "$job\launchenv.txt" | ForEach-Object { $kv = $_ -split '=', 2; if ($kv.Count -eq 2) { Set-Item "env:$($kv[0])" $kv[1] } } }
if ($side -eq 'mono') { $env:MONO_RT = 'C:\mono-rt'; $file = "$job\monohost.exe"; $a = "`"$app\$exe`"" } else { $file = "$app\$exe"; $a = '' }
$psi = New-Object Diagnostics.ProcessStartInfo $file, $a
$psi.WorkingDirectory = $app; $psi.UseShellExecute = $false; $psi.RedirectStandardError = $true; $psi.RedirectStandardOutput = $true
$p = [Diagnostics.Process]::Start($psi)
$err = $p.StandardError.ReadToEndAsync(); $out = $p.StandardOutput.ReadToEndAsync()
if ($p.WaitForExit([int]$secs * 1000)) { $r = "exited code=$($p.ExitCode)" } else { $r = 'alive after timeout'; $p.Kill() }
$p.WaitForExit(3000) | Out-Null
"$side`t$r" | Out-File -Encoding ascii "$job\${side}__launch__rc.txt"
($err.Result + "`n" + $out.Result) | Out-File -Encoding utf8 "$job\${side}__launch__out.txt"
PS
cat >"$STAGE/run.cmd" <<'CMD'
@echo off
setlocal enabledelayedexpansion
set JOB=%CD%
if exist prereq msiexec /i "%JOB%\prereq\vcredist.msi" /qn /norestart > "%JOB%\prereq.log" 2>&1
mkdir work 2>nul
pushd work
if exist "%JOB%\skipjit.txt" goto launch
"%JOB%\jitall.exe" "%JOB%\app" > "%JOB%\ref__jitall__stdout.txt" 2> "%JOB%\ref__jitall__stderr.txt"
echo %errorlevel% > "%JOB%\ref__jitall__rc.txt"
set MONO_RT=C:\mono-rt
"%JOB%\monohost.exe" "%JOB%\jitall.exe" "%JOB%\app" > "%JOB%\mono__jitall__stdout.txt" 2> "%JOB%\mono__jitall__stderr.txt"
echo %errorlevel% > "%JOB%\mono__jitall__rc.txt"
:launch
if exist "%JOB%\launch.txt" (
  set /p LX=<"%JOB%\launch.txt"
  set LS=LAUNCHSECS
  for %%s in (ref mono) do powershell -NoProfile -ExecutionPolicy Bypass -File "%JOB%\launch.ps1" %%s "!LX!" !LS! "%JOB%"
)
popd
echo done
CMD
sed -i "s/LAUNCHSECS/${LAUNCH_SECS:-25}/" "$STAGE/run.cmd"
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
exec 9>"$ROOT/tmp/vm.lock"; echo "[$agent] waiting for the VM lock"; flock -w 5400 9
cd "$VMLAB"; just up "$VM" >/dev/null; mkdir -p tmp; cp "$OUT/bundle.cmd" "tmp/apps-$name.cmd"
log="$(VMLAB_TIMEOUT_S="${VMLAB_TIMEOUT_S:-1200}" just run "$VM" "tmp/apps-$name.cmd" 2>&1)" || :
art="$(sed -n 's/.*artefakty=\(.*\/\)$/\1/p' <<<"$log" | tail -1)"; [ -n "$art" ] || { echo "$log" | tail -20; exit 2; }
for s in ref mono; do cp "$art/${s}__launch__rc.txt" "$OUT/$s.launch" 2>/dev/null || :; cp "$art/${s}__launch__out.txt" "$OUT/$s.launch.out" 2>/dev/null || :; cp "$art/${s}__jitall__stdout.txt" "$OUT/$s.txt" 2>/dev/null || :; cp "$art/${s}__jitall__stderr.txt" "$OUT/$s.err" 2>/dev/null || :; done
[ -f "$OUT/ref.txt" ] || { echo "no JIT results (SKIP_JIT); launch results: $OUT/{ref,mono}.launch"; exit 0; }
python3 -I - "$OUT" <<'PY'
import sys, pathlib
o = pathlib.Path(sys.argv[1])
def rd(p):
    d = {}
    for l in (o / p).read_text(errors="replace").splitlines():
        k, _, v = l.partition("\t"); d[k] = v
    return d
r, m = rd("ref.txt"), rd("mono.txt")
out = []
for k in sorted(set(r) | set(m)):
    if r.get(k) != m.get(k):
        out.append(f"{k}\n  ref : {r.get(k, '<absent>')}\n  mono: {m.get(k, '<absent>')}")
(o / "diff.txt").write_text("\n".join(out) + "\n")
print(f"{len(r)} ref lines, {len(m)} mono lines, {len(out)} differ; see {o}/diff.txt")
PY
