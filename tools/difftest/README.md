# difftest: native .NET Framework 4.8 vs the Mono runtime, on one Windows VM

No Wine involved. Everything runs on a Windows 10 VM from `~/Projekty/vmlab` (`win10ltsc`, which ships .NET Framework 4.8): each test exe is run once on the native CLR (`ref`) and once through `monohost.exe` on the Mono runtime installed in `C:\mono-rt` (`mono`), and the results are compared automatically.

```sh
tools/difftest/run.sh --with-runtime   # first time on a VM: also installs the runtime (~50 MB upload)
tools/difftest/run.sh                  # normal iteration, ~20 s, exit 1 on unexplained differences
tools/difftest/run.sh --overlay DIR    # copy DIR over C:\mono-rt first (e.g. freshly built lib\mono\4.5\*.dll)
```

Setup: run `tools/difftest/setup.sh` (checks the tools and downloads the release). It fills `tmp/wm/wine-mono-11.3.0`, which must hold the unpacked wine-mono release (`curl -O https://dl.winehq.org/wine/wine-mono/11.3.0/wine-mono-11.3.0-x86.tar.xz`, extract into `tmp/wm/`). It supplies the PE runtime (`libmono-2.0-x86.dll`), the managed libraries and the 4.8 reference assemblies the tests are compiled against. Needs `mcs`, `i686-w64-mingw32-gcc`, python3 with Pillow.

What is compared (`compare.py`, report in `tmp/difftest/last/report/report.md`):
- `tests/bcl.cs`: ~80 deterministic BCL cases (formatting, parsing, cultures, encodings, regex, XML, IO, crypto, exceptions, serialization...), one `id<TAB>result` line each, compared per case.
- `tests/apidump.cs`: public/protected API of 16 framework assemblies via reflection; reports members missing in / extra on Mono per assembly, with full lists in `missing-api-*.txt`.
- `tests/render.cs`: System.Drawing and a WinForms form with many controls rendered to PNG and compared pixel by pixel (diff image: ref | mono | differences in red), plus control bounds, font metrics and system metrics as text.
- `tests/apidump.cs` also writes `meta-<assembly>.txt` (type/member flags, parameters, constants, enum values, interfaces, generic constraints, behaviour-relevant attributes); the report lists members present on both sides whose metadata differs (`changed-meta-*.txt`: ref line, then the mono line). Compiler/security/design-time attribute noise is filtered out in the test itself.
- `tests/draw.cs`: ~230 System.Drawing / ControlPaint / visual style renderer cases, one PNG each (`draw_<case>.png`, so a pixel difference points at one primitive: pens, caps, joins, hatch/gradient/texture brushes, curves, paths, regions and clipping, transforms, interpolation modes, ColorMatrix, text hints/fonts/StringFormat, pixel formats, codecs, icons, ControlPaint, ButtonRenderer & co) plus numeric results in `draw.txt` (matrix math, measurements, font metrics, system colors/metrics).
- `tests/enums.cs`: every public enum (names, values, `ToString`/`GetName` per value - catches the name picked for aliased values), one line per type, compared like `bcl`.
- `tests/issues.cs`: cases distilled from wine-mono issues (StringBuilder P/Invoke marshaling, `GetNearestColor`, non-public members that reflection hacks look up, remoting channel security, machine.config, apartment states, COM late binding and VARIANT marshaling, file handles, ACLs, printing, clipboard, WMI, evidence, thread pool, sockets, GAC, certificates). Each case runs on a worker thread with a 20 s watchdog (`HANG`) and its line is flushed immediately, so a hang or crash still leaves partial output.
- `tests/sys.cs`: ~450 OS-facing cases (registry, environment, processes, time zones, file system, pipes, zip, crypto, serialization, HTTP stack, tasks, reflection, exception messages, console).
- `tests/gen.cs`: seeded generated cases (xorshift, deterministic on both sides), ~60k one-line cases: number/DateTime/TimeSpan/BigInteger/Uri/IPAddress/Guid/Version/enum parsing and formatting across 20 cultures with random format strings and NumberStyles, string comparison/casing/normalization per culture and CompareOptions, encodings with fallbacks, Convert.ChangeType and TypeConverters, Regex with random patterns, XmlDocument/XmlReader/XPath with random token soup, string.Format composite formats, Path methods, HttpUtility/WebUtility, XmlConvert, TimeZoneInfo, Math. Exceptions are recorded with type and message. Results are compared per case like `bcl`; `GEN_ONLY2=1` runs only the second group. Each differing line starts with the kind and a running number, followed by the inputs.
- `tests/genb.cs`: like `gen` for the non-corlib assemblies: DataTable.Compute/Select/expression columns/DataView sort and filter with token-soup expressions, XPath (XPathDocument and XmlDocument) and XSLT (compiled and old) with random expressions, DataContract/DataContractJson/XmlSerializer writes, round trips and parses, Regex Replace/Split/Matches, LINQ operators. Exceptions are recorded with the inner exception chain. `D=tmp/difftest/last-B T=genb tools/difftest/gencls.py` clusters the differing cases by normalised message.
- `tests/resdump.cs` + `sr-diff.py`: resdump writes every string resource of the Framework assemblies (`resdump.txt`, ref side only); `sr-diff.py <ref resdump> [--patch] [assembly...]` compares them with the SR/Res constants compiled into mono/mcs/class and with `--patch` rewrites the Mono constants to the Framework text (only when the `{n}` placeholders agree, or the Mono constant is just the key name).
- `tests/cultures.cs`: dumps every readable property of CultureInfo/NumberFormatInfo/DateTimeFormatInfo/TextInfo/RegionInfo for all cultures (not compared by `compare.py`, the Windows side has ~500 more cultures than the Mono tables). `patch-cultures.py <ref cultures stdout> <mono cultures stdout>` copies the Windows values into `mono/mono/culture/culture-info-tables.h` (number formats, date formats, month/day names, patterns, culture and region names, text info; strings are appended to the heaps, rows are deduplicated). Re-run it after a `TESTS_ONLY=cultures tools/difftest/run.sh` run whenever the Windows data should be refreshed. Rebuild with `make libmono-2.0-x86.dll`.
- `tests/encnames.cs` and `tests/normcompat.cs`: dumps for generating tables, not compared by `compare.py` in a meaningful way (they do show differences). `encnames` lists `Encoding.GetEncodings()` with `EncodingName`/`DisplayName` (the table in `mono/mcs/class/corlib/ReferenceSources/Environment.cs` was generated from it); `normcompat` prints NFD/NFKD/NFC/NFKC of every BMP char, and `gen-normalization-overrides.py <ref stdout> <mono stdout>` turns the differences into `Mono.Globalization.Unicode/NormalizationOverrides.cs`. `patch-cultures.py` also writes `CultureCalendars.cs` (OptionalCalendars per culture; the dump `cal.*` lines carry the Gregorian calendar type).
- `tests/aenc.cs`: every code page the Framework knows x every BMP char (default, replacement and exception fallbacks) and every byte pair decoded; rows are MD5-hashed (set `FULL` / `ONLY` at the top of the file to dump rows or restrict code pages while debugging; the output limit of the VM agent is 256 MB). On Windows `Encoding.GetEncoding(codepage)` for single byte, double byte and GB18030 code pages is `Win32CodePageEncoding.cs` (WideCharToMultiByte / MultiByteToWideChar) instead of the I18N tables; `Win32BestFitExceptions.cs` lists characters the Windows best fit tables map but the Framework encodes as '?'. Still on the I18N path (stateful or table-less): ISO-2022-JP/KR, HZ, EUC-JP, ISCII, and the code pages Windows itself lacks (Mac, 20xxx...).
- `tests/asksweep.cs` (SortKey bytes of every BMP char for 7 cultures; Windows 10 weights differ from the Mono 2003-era tables almost everywhere, see the progress file) and `tests/anorm.cs` (IsNormalized of every BMP char; `gen-normalization-qc.py <ref> <mono>` writes `NormalizationFlagOverrides.cs`).
- `tests/avec.cs` (probe, not compared by `compare.py`: Vector2/3/4, Matrix, Quaternion, Plane ops of System.Numerics, one MD5 per 100 cases; all groups differ by 1 ulp because of x87 vs SSE2 float evaluation, see docs/TODO.md) and `apps-src/avec.cs` (same plus `Vector<T>`, built against the NuGet System.Numerics.Vectors with `build-libs.sh`, with raw per-operation lines for the first 8 cases).
- `tests/acmp0.cs`, `tests/acmp1.cs`, `tests/achar.cs` (probes, not compared by `compare.py`): acmp0/acmp1 compare every BMP char with "", " ", "!", "0", "a", "z" (invariant culture) and are the input of `gen-collation-ignorable.py`, `gen-collation-order.py` and `gen-collation-symbols.py` (they write `CollationIgnorableOverrides.cs`, `CollationOrderOverrides.cs`, `CollationSymbolOverrides.cs` in `Mono.Globalization.Unicode`; the mono side must come from a build WITHOUT the table being regenerated, so regenerate in the order ignorable, order, symbols with the previous tables built in); achar dumps category/case/numeric data of every BMP char for `gen-char-unicode.py` (`CharUnicodeInfoOverrides.cs`). `tests/adenorm.cs` (denormal double parse/format) and `tests/asur.cs` (collation of surrogates, probes for the unfinished surrogate ordering).
- `tests/adec.cs`: System.Decimal arithmetic, rounding, conversion, hash code and formatting over 1500 seeded random operand pairs x 30 operations (45004 cases; found the Framework's double-rounded ulong to double conversion in `(double)decimal` and its masked `Decimal.GetHashCode`).
- `TESTS_ONLY="gen cultures"` (like `SLOW_ONLY`) limits `run.sh` to the named files of `tests/`.
- exit codes and stderr of every test.

Slow, auto-generated tests (`run.sh --slow`, `SLOW_ONLY="fuzzprops fuzzgallery"` runs just those, VM timeout 50 min, a few minutes; `FUZZ_ASSEMBLIES`, `FUZZ_COMBOS`, `FUZZ_BUDGET_S` tune them):
- `tests-slow/fuzz.cs`: reflection fuzzer. Enumerates the public API of the framework assemblies, calls every method with deterministic argument combinations and records the value or exception type; crashes/hangs are survived by resuming from the output file. The report classifies differences per method (value, exception type, throws on one side only, hang/crash) and writes `fuzz-diffs-*.txt` (`kind<TAB>case<TAB>ref<TAB>mono`).
- `tests-slow/fuzzgallery.cs`: every public WinForms `Control` is instantiated, shown, rendered to `gal_<Type>.png` (pixel-compared) and its simple properties dumped (`fuzz_galleryprops.txt`). First fixes found this way: ToolStrip-family default font (System.Drawing `SystemFonts`) and `ListView.HideSelection`.

- `tests-slow/fuzzprops.cs`: property mutation fuzzer for WinForms controls. Every settable simple property of every public `Control` is set to a few deterministic values on a fresh control in a shown form; `fuzz_props.txt` records the setter outcome, the read-back value and Bounds/ClientSize/PreferredSize (code side), `fuzz_propshash.txt` the MD5 of the rendered pixels (pixel side). To look at a differing case: `FUZZ_PROPS_FILTER=Button.FlatStyle FUZZ_PROPS_PNG=1 tools/difftest/run.sh --slow` saves `props_<case>.png` for the selected cases and the normal pixel diff takes over. `FUZZ_PROPS_MAX` caps the number of cases.
- `triage.py [report dir]` (run it after a slow run) clusters the fuzz diffs per method and ranks them: value differences first, then exceptions only on Mono, other exception types, exceptions only on the native CLR, and last the `NotImplementedException` stubs (a to-do list rather than a bug list). Output: `triage.md` next to the report.

Adding a test: drop a `.cs` file into `tests/` (print results to stdout as `id<TAB>value`, write any images/files to the current directory; they are returned flat as `<side>__<test>__<file>`). Accepted differences go into `known.txt` (`case:bcl.<id>`, `api:api-<assembly>.txt`, `pixels:<image>.png`, `file:render.<key>`).

## Testing this repository's own build (the fast loop)

One-time setup (no root): autoconf 2.71 / automake 1.16.5 / libtool 2.4.7 built from source into `tmp/autotools` (they are missing in the container), then:

```sh
export PATH=$PWD/tmp/autotools/bin:$PATH
make -j24 mono-image                    # native Mono + managed class libraries, ~7 min cold
make -k -j24 image-x86_64               # + WinForms etc.; ignore the Wine-only failures (support MSI, WPF PresentationNative)
make libmono-2.0-x86.dll                # the PE runtime into image/bin
```

Per change: rebuild just what you touched (`make libmono-2.0-x86.dll`, `make System.dll`, `make mscorlib.dll`, ...), then

```sh
tools/difftest/make-overlay.sh && tools/difftest/run.sh --overlay tmp/difftest/overlay
```

Only files whose hash changed since the previous push are uploaded, so a typical iteration is ~15 s plus the incremental rebuild (a one-line change in `mono/mono/mini/mini-exceptions.c`: 6 s rebuild, 1 file uploaded).

Notes:
- The vmlab agent returns only top-level files of the job directory, hence the flat naming; and the daemon accepts payloads only from inside `~/Projekty/vmlab`, so `run.sh` stages the bundle in `vmlab/tmp/`.
- Tests are compiled for x86 against the 4.8 reference assemblies so that both runtimes run as 32-bit and bind to the same API.
- Not done yet: WPF (its native `PresentationNative` step needs Wine tools, so `WindowsBase`/`Presentation*` still come from the released wine-mono) and WPF tests.

## Speed: ref cache, parallel guest, timing

- The native CLR (`ref`) side does not depend on the Mono build, so `build.sh` keys each test exe (+ fuzz env + VM name) and `run.sh` stores its `ref__*` results in `tmp/difftest/refcache/`; later runs skip those tests on the native side (`skipref.txt` in the bundle) and copy the cached files back. `sys issues bcl wfevents render` are never cached (OS-state dependent). `DIFFTEST_NOCACHE=1` forces a fresh reference run (use it after a VM or Windows update).
- `guest-run.cmd` appends the start/end clock time of every test to `times.txt` and skips `ref` for tests listed in `skipref.txt`. A PowerShell runner with concurrent tests was tried and dropped: on the VM it made each test several times slower, so the total got worse than the sequential batch loop.
- Every VM has its own work dir (`tmp/difftest` for win10ltsc, `tmp/difftest-b` for win10ltsc-b) and `locked-run.sh` takes the first free VM, so two agents can run on two VMs at once (`DIFFTEST_VMS` selects the candidates).
