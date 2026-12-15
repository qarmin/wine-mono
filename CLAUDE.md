# wine-mono (difftest fork)

Fork of Wine Mono (Mono plus the other projects shipped with it, a replacement for the .NET Framework 4.8 in Wine) whose goal is to find and fix behavioural differences between this Mono and the real .NET Framework 4.8. Everything is compared on a Windows VM, never under Wine. `README.md` is the upstream readme plus a section about this fork and the list of vendored sources.

## Where things are

- `mono/`, `winforms/`, `wpf/`, `FNA/`, `SDL3/` and the other vendored component directories: no longer unmodified snapshots, the fixes are in the commits after the vendoring commit. `GNUmakefile` and the `*.make` files are the upstream build system.
- `tools/difftest/` the comparison harness (`setup.sh`, `run.sh`, `apps.sh`, generated tests and fuzzers, `compare.py`, `stats.py`); `tools/difftest/README.md` explains it and `tools/difftest/DIFFTESTS.md` is the generated coverage report.
- `docs/TODO.md` open differences and findings from third-party application checks, grouped by area; delete an item when it is fixed.
- `CHANGELOG.md` behaviour changes of this fork against wine-mono 9.4.0, by area.
- `tmp/` is ignored scratch space (unpacked wine-mono release, test output, third-party applications under test).

## Testing policy: Windows only, no Wine (for now)
Testing under Wine is completely suspended. All verification happens on the Windows VM (`win10ltsc`, see `tools/difftest/README.md`): the same program is run on the official .NET Framework 4.8 and on the Mono runtime from this repo (`monohost.exe`, `C:\mono-rt`), and the results are compared (differences, crashes, hangs).

Reason: with two incomplete implementations (Wine and Mono) it is very hard to tell whether a problem comes from Wine, from Mono or from something else. Windows with the native CLR as the reference removes Wine from the equation.

Do not install or run Wine/winetricks to check games or applications. Third-party programs (installers, games) are examined by unpacking them (`7z`, `innoextract`) and running their managed parts on the Windows VM.

## Rules

- Talk to the user in Polish, times in Europe/Warsaw. Everything in the repository (code, comments, docs, commit messages, scripts) is in English.
- Plain hyphen `-` only, never em or en dashes. Comments only for a non-obvious why. No hard-wrapped prose in docs.
- Verify only what a change touches: the quick loop is `tools/difftest/run.sh` (about 20 s); long runs go to the background with their output in `tmp/`.
- Never commit real server addresses, IPs, passwords, tokens or keys.
- Commit locally after each finished unit of work, never push without being asked. `just test` runs the harness.
