@echo off
setlocal enabledelayedexpansion
set JOB=%CD%
if exist rt.zip (
  echo installing runtime to C:\mono-rt
  rmdir /s /q C:\mono-rt 2>nul
  powershell -NoProfile -Command "Expand-Archive -Force rt.zip C:\mono-rt"
  del rt.zip
)
if exist rt-overlay (
  echo applying runtime overlay
  xcopy /e /y /q rt-overlay C:\mono-rt\ >nul
)
if exist fuzz-env.cmd call fuzz-env.cmd
rem the agent returns only top-level files of the job directory, so results are flattened to <side>__<test>__<file>
set LIST=tests\*.exe
if exist tests-slow set LIST=tests\*.exe tests-slow\*.exe
for %%t in (%LIST%) do (
  for %%s in (ref mono) do (
    set SKIP=
    if "%%s"=="ref" if exist skipref.txt findstr /x /c:"%%~nt" skipref.txt >nul && set SKIP=1
    if not defined SKIP call :runone %%s "%%t" %%~nt
  )
)
echo done
exit /b 0

:runone
set SIDE=%1
set EXE=%~2
set N=%3
rmdir /s /q work 2>nul
mkdir work
pushd work
set TRIES=0
set T0=%TIME%
:again
if %SIDE%==ref (
  "%JOB%\%EXE%" >> stdout.txt 2>> stderr.txt
) else (
  set MONO_RT=C:\mono-rt
  "%JOB%\monohost.exe" "%JOB%\%EXE%" >> stdout.txt 2>> stderr.txt
)
set RC=%errorlevel%
rem the fuzzer resumes from its own output after a crash or hang, so retry until it exits cleanly
if not "%N:~0,4%"=="fuzz" goto finish
if "%RC%"=="0" goto finish
set /a TRIES+=1
if %TRIES% LSS 600 goto again
:finish
echo %SIDE% %N% %T0% %TIME% rc=%RC% >> "%JOB%\times.txt"
echo %RC% > rc.txt
echo %TRIES% > tries.txt
if "%N:~0,4%"=="fuzz" for %%f in (*) do (echo %%f| findstr /b "fuzz_ rc stdout stderr tries" >nul || echo %%f| findstr /e ".png" >nul || del /q "%%f")
for %%f in (*) do move /y "%%f" "%JOB%\%SIDE%__%N%__%%f" >nul
popd
exit /b 0
