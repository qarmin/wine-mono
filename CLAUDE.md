# Project instructions

## Testing policy: Windows only, no Wine (for now)
Testing under Wine is completely suspended. All verification happens on the Windows VM (`win10ltsc`, see `tools/difftest/README.md`): the same program is run on the official .NET Framework 4.8 and on the Mono runtime from this repo (`monohost.exe`, `C:\mono-rt`), and the results are compared (differences, crashes, hangs).

Reason: with two incomplete implementations (Wine and Mono) it is very hard to tell whether a problem comes from Wine, from Mono or from something else. Windows with the native CLR as the reference removes Wine from the equation.

Do not install or run Wine/winetricks to check games or applications. Third-party programs (installers, games) are examined by unpacking them (`7z`, `innoextract`) and running their managed parts on the Windows VM.
