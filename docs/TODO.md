# TODO

Findings from checking third-party applications on the Windows VM (native .NET Framework 4.8 vs the Mono runtime from this repo, no Wine). Tool: `tools/difftest/apps.sh <name> <dir>` (JIT pass through `apps/jitall.cs`, `LAUNCH=App.exe` starts the app on both sides, `SKIP_JIT=1`, `PREREQ_MSI=...vcredist.msi`); results land in `tmp/apps/<name>/`. Testing under Wine is suspended, see CLAUDE.md.

## Mono crashes the whole process

1. eSowa (`ICSklep.exe`, obfuscated, files in `~/Projekty/sowa/app`, repro: `LAUNCH=ICSklep.exe SKIP_JIT=1 tools/difftest/apps.sh esowa ~/Projekty/sowa/app`). Reproduces on Linux with the repo's own build (`MONO_PATH=<lib dir with new mscorlib> build/mono-unix/mono/mini/mono-sgen ICSklep.exe`), so it is not Windows specific. Three separate causes, all fixed in runtime C code:
   - `prepare_run_main` asserted `is_ok (error)` when the static constructor of the Main class failed; now the failure is remembered in the vtable and reported as a normal unhandled `TypeInitializationException` when Main is invoked (`mono/mono/metadata/object.c`).
   - `InvalidProgramException ... IL_005b: call 0x0600ff32`: the obfuscator emits blocks that are reached with a non-empty stack only by a later (backward) branch, and opaque predicates. Mono compiled CIL linearly (stack of a block comes from branches already seen) while the Framework JIT imports in flow order. Fix (`mono/mono/mini/method-to-ir.c`, `mini.c`): when a method fails with a generic invalid IL error, `mini_method_compile` restarts with `cfg->flow_order_il`, which compiles bblocks in control flow order (`flow_order_pick_bblock`, `BB_IL_ENTERED`), emits explicit branches for fallthrough into an already compiled bblock and does not import the dead side of `ldc; brtrue/brfalse` constant branches. Only methods that failed before are affected. Regression test `tools/difftest/tests/aflowil.cs` (DynamicMethod IL; identical on the native CLR and Mono on the VM).
   - `AssemblyRef` row 15 is a decoy (`mscorlib` 65535.65535.65535.65535) with an out-of-range blob index; `mono_assembly_get_assemblyref` hit `g_assert (index < heap_blob.size)` and aborted the process. Out-of-range hash/public key blob indexes are now treated as absent (`assembly.c`, both the checked and unchecked variants).
   After these the exe runs on Linux until its anti-tamper code P/Invokes `VirtualProtect` (expected there).
   VM result of the full launch (2026-12-11, `LAUNCH=ICSklep.exe SKIP_JIT=1 tools/difftest/apps.sh esowa ~/Projekty/sowa/app`): native .NET Framework 4.8 stays alive for the 25 s, Mono ends with a normal unhandled `TypeInitializationException` of `<PrivateImplementationDetails>{B071721A-...}..cctor` (exit code 1, no crash any more) caused by `ArgumentNullException: ptr` in `Marshal.GetDelegateForFunctionPointer`. Cause (inferred from the IL and P/Invoke imports; Wine Bugzilla 48499 shows the same `Unknown heap type: #Blop`/`#GUlD` protector): the cctor `btFy13pd5uf4WC4h18.kgbOBx7BanbFa22Hp9::CcHZl53jD` is a .NET Reactor style native-JIT-hook anti-tamper (control flow flattened). It checks that `clrjit.dll` is loaded in `Process.GetCurrentProcess().Modules` with version >= 4.0.30319.17020, loads `clrjit.dll` (`LoadLibrary`) and takes `getJit` (`GetProcAddress`), then patches the `ICorJitCompiler` vtable (`VirtualProtect`, `WriteProcessMemory`, `FindResource` for the encrypted IL), and reads `ModuleHandle.m_ptr` / `RuntimeModule.m_pData` to parse the PE header of the module from memory. Hundreds of its method bodies are invalid IL in the file and are only decrypted inside the hooked `compileMethod`. Mono has no clrjit.dll, no `compileMethod` call and no in-memory PE layout, so the pointer is NULL. Making this work would need an emulated `getJit`/`ICorJitCompiler`/`ICorJitInfo` in the runtime that hands each method's `CORINFO_METHOD_INFO` (IL pointer, size, module handle) to the hooked function before Mono compiles it: not attempted. Other apps with the same protector: Wine Bugzilla 48499, 45308 (GDUnlock), 59382 (HSMAdvisor), 54474 (Vision4D) all show `Invalid IL code` in obfuscator-named methods; some of those are plain obfuscated flow (fixed by the `flow_order_il` retry), others are this hook.
2. Ceville demo (`CevilleDemoSetup_English.exe`, unpacked in `tmp/C-ceville`, repro: `PREREQ_MSI=tmp/C-ceville/redist/vcredist_x86/vcredist.msi tools/difftest/apps.sh ceville tmp/C-ceville`). `Mogre.dll` and `irrKlang.NET2.0.dll` are C++/CLI mixed-mode assemblies (native code inside, built for CLR 2.0). Mono cannot load them as managed code (`FileNotFoundException`, `Could not load signature ... due to ...`); the access violation was the same NULL signature dereference as item 3 (`mono_method_signature_internal` returning NULL in reflection icalls), now fixed. VM re-check 2026-12-11 (`PREREQ_MSI=... apps.sh ceville tmp/C-ceville`, jit pass only): no crash on Mono; native lists 25 results, Mono 203 `FileNotFoundException: Mogre` lines, i.e. the mixed mode assemblies simply cannot be loaded (the native CLR could not JIT them either on this VM: no CLR 2.0). Mixed-mode support itself is not implemented. The game also needs the Managed DirectX redist and CLR 2.0 (see "Harness caveats").
3. Missing dependency crash (fixed): `ves_icall_RuntimeMethodInfo_get_IsGenericMethod` dereferenced a NULL signature when a signature type came from a missing assembly (`DevExpress.CodeParser.v15.2` for `DevExpress.DataAccess.v15.2.dll`), killing `jitall.exe` with SIGSEGV. `IsGenericMethod`, `GetGenericArguments`, `InternalInvoke`, `CreateDelegate`, retval marshal info and parameter custom modifiers now use `mono_method_signature_checked` and throw `FileNotFoundException` like the Framework; `IsGenericMethod`, `GetGenericArguments` and `DeclaringType` (new icall `get_declaring_type`) do not need the signature at all, as on the Framework. Verified: jitall over the eSowa DevExpress assemblies on the Linux build now finishes (exit 1 = failures reported per method, was SIGSEGV), `tools/difftest/tests/amissref.cs` (Reflection.Emit assemblies, the referenced assembly is deleted) is identical native vs Mono on the VM except `Ret.prepare` (native `PrepareMethod` throws for a missing return type, Mono compiles; left out of the test).
   Known remaining difference: native `Type.GetMethods()` returns the methods and only `GetParameters()` throws; Mono's `GetMethods()` on a type with such a signature throws `TypeLoadException` (found with a Linux test, not yet looked at).

## Open differences (not fixed)

- (fixed 2026-12-11) double/float digit generation: the Framework x86 `clr.dll` (`FormatDouble` FCall, `DoubleToNumber` at 0x10113686 of the 4.8 clr.dll) computes 18 digits with x87 extended precision (CW 0x137F, value * 10^n from two 80-bit constant tables, `fbstp`), so its 17th digit is sometimes one unit above the exact one. `mono_double_to_digits18` in `sysmath.c` reproduces it and `RuntimeImports._ecvt_s` (Number.Windows.cs) uses it on Windows x86; afmtdouble 25 of 1160 -> 0 differences. Not done for the x86_64 runtime (the x64 Framework algorithm was not checked).
- ImageSharp (libs3 app test): `dither.ordered`, `resize.lanczos3`, `rotate33` hashes differ although the float chains in `tests/amath.cs` (floatchain) are identical; making `Vector.IsHardwareAccelerated` False like the x86 Framework did not change the hashes (reverted), so the cause is elsewhere (Vector4 operations, Math.Round/Truncate or float to byte conversion).
  Cause found (2026-12-11, `tools/difftest/tests/avec.cs`, `apps-src/avec.cs`): the Framework x86 JIT (JIT32) evaluates float expressions on the x87 stack with 64-bit mantissa intermediates (control word 0x137F) and keeps float locals/temporaries unrounded in registers (disassembly of the JIT-ed `Vector2.Normalize` from `RuntimeHelpers.PrepareMethod` + `MethodHandle.GetFunctionPointer`: `ls` is spilled as QWORD, `1/sqrt` stays unrounded and is multiplied in extended precision, only the final store to the field rounds to float). The Mono x86 backend is SSE2 only (53-bit double, `float_conv_to_r4` only at explicit casts), so 1 ulp differences appear in Vector2/3/4 Normalize, Reflect, Transform, Quaternion, Matrix4x4 ops (avec: all 30 hashed groups differ, basic + - * / and dot are identical). Not fixable without an x87 code path in mini-x86.c (rounding or lvreg tweaks in method-to-ir.c were tried: no effect; Mono's System.Numerics MathF vs the package's `(float)Math.Sqrt` also no effect). `Vector.IsHardwareAccelerated` was True on Mono x86 (SSE intrinsics) while False on the Framework x86 JIT; it is now False on x86 (mini.c is_simd_supported).
- wf1 (WinForms control libraries rendered to PNG): ZedGraph line 733 px max delta 1, Material skin 3527 px max delta 5, everything else identical.
- `Assembly.GetType("NS.slash/x")` for a type literally named `slash/x`: Mono reads "/" as nested separator (aresx r27.type, in known.txt).
- `Marshal.StructureToPtr` accepts struct arrays that the Framework rejects (generic types in SizeOf/GetFunctionPointerForDelegate and pinned reference arrays are rejected now) (amarshal cases, in known.txt); blittable struct arrays are pinned in place by Mono, the Framework passes a copy.
- HSMAdvisor (obfuscated): Mono JIT-compiles all 14k methods with 0 failures, the native side reports `BadImageFormatException` for the obfuscated ones; no launch output on either side.

## acert findings (open)

- acert (X509/PFX/CMS/chain/store, 369 cases): 249 -> 123 differing cases (VM-verified on win10ltsc). Fixed: openssl 3 PFX (PBES2/PBKDF2-HMAC-SHA2, SHA-256 MAC, raw PBES2 password, empty-password NULL/empty variants) in BoringSSL, CurrentUser store Add/Remove/Clear via crypt32, PFX/p7b collection import, multi-valued RDN, Windows message texts, CryptFormatObject, CryptFindOIDInfo, last dNSName, CmsSigner/EnvelopedCms defaults, RSA KeySize setter, chain status texts.
- Open: `CertificateRequest`/`X509SignatureGenerator` are missing in System.Core (corefx sources exist in `external/corefx/src/System.Security.Cryptography.X509Certificates/src/.../CertificateRequest.cs`, need DerEncoder/AsnWriter pieces), CNG classes (RSACng, ECDsaCng, ECDiffieHellmanCng) are stubs (referencesource BCryptNative.cs cannot be reused without SafeBCrypt handles and BigInteger), remaining acert diffs listed in `tmp/difftest/last-ac/report/report.md`.

## Verified fine

- Transistor (GOG 1.50473, MonoGame/OpenTK/NLua, files in `~/Projekty/Rust/winiacz/tmp/dev-data/prefixes/transistor/drive_c/GOG Games/Transistor`): Mono JIT-compiles every method of all managed assemblies (Engine 16011 methods, MonoGame, OpenTK, NLua, KeraLua, Newtonsoft.Json) with 0 failures. Native shows 220 failures in `OpenTK.Audio.AudioCapture` only because OpenAL is missing on the VM (and native `PrepareMethod` runs type initializers, Mono does not). Not tested: real start (window, GPU, FMOD).

## Harness caveats and ideas

- Obfuscated code: native `PrepareMethod` also reports `InvalidProgramException` for hundreds of methods of eSowa (the obfuscator patches IL at run time), so the static JIT pass is not a valid check there; use `LAUNCH`.
- Install the Managed DirectX redist and .NET 3.5 (CLR 2.0, the real reference for Ceville) on `win10ltsc`, then rerun Ceville with `LAUNCH=Ceville.exe`. The VM has no GPU/OpenAL, so games cannot be run to the menu; consider a software renderer or only startup/exit smoke tests.
- Compare more applications the same way (`~/Projekty/Kenik VMS Pro Setup_9.1.23.7.exe`, `uCMS_V7.8.23.7-W32.exe` not looked at yet); `innoextract` was added to `~/.claude/skills/NOT_SKILL/Dockerfile` (not yet in the running container).
- Two agents (A: corlib/runtime, B: everything else) work in this tree through `tools/difftest/locked-run.sh` and `locked-make.sh`; their progress is in `tmp/DO_UNTIL_PROGRESS_A.md` and `tmp/DO_UNTIL_PROGRESS_B.md`, coordination in `tmp/COORD.md`.

## adyn / aser findings (open)
- adyn: InvalidCastException message for nested types, MakeGenericType constraint message, TypeBuilder.CreateType does not verify interface completeness, FieldAccessException message, GC.MaxGeneration/GetGeneration, Enum.ToString order for zero-valued flag names (26 known cases).
- aser (XmlSerializer/DataContractSerializer/Json/BinaryFormatter/XmlWriter/XDocument/XSLT/XPath, 243 cases): 5 known differences, see known.txt. Queue<T> data contract layout and Exception binary size differ from the Framework.

- difftest case `acomp` (compression byte output, zip metadata, crypto primitives; 591 cases, 184 differ -> 4 fixed, 180 known): DeflateStream messages fixed. Open: Mono zlib byte output and gzip header differ from the Framework (decodes identically), ECDsa/ECDiffieHellman (CNG) are NotImplemented, Aes CTS/OFB modes and CryptographicException messages, CryptDeriveKey (CspParameters), CryptoConfig OID for RSA/DSA, ZipFile.ExtractToDirectory existing-file message (Mono "Could not create file" text), HashAlgorithm.Hash before compute returns null/throws.
- difftest cases adec/aord/afs/awatch added; FileSystemWatcher now uses ReadDirectoryChangesW. Open: Framework enum alias sort order (tests/aenumorder.cs), FindFirstFile 8.3 pattern semantics (known in afs), non-public Object/Enum/ValueType member order.

## libs4 (SharpCompress, QRCoder, ZXing.Net, Bogus, Sprache, K4os LZ4, MoreLinq, Google.Protobuf, Svg.NET)
- `tools/difftest/apps-src/getnuget.sh <dir> id[@ver]...` downloads NuGet packages (best net4x lib) into a directory, `build-libs.sh` + `LAUNCH=libs4.exe SKIP_JIT=1 apps.sh` runs `apps-src/libs4.cs` on both runtimes (VM-verified 2026-12-11): 24 cases, 23 identical (zip/tar/bzip2/lzma output bytes, QR matrices, ZXing encode/decode, seeded Bogus data, Sprache, LZ4 levels, MoreLinq, protobuf JSON/binary, Svg render).
- Open: `svg.gradient` (rounded rect + rotate(10) + linearGradient fill via Svg.NET/GDI+) differs by 1 colour unit in some pixels; same class as the ImageSharp float differences (x87 on the x86 Framework vs SSE2 in Mono), rect/rotate/gradient alone are identical.
- Fixed on the way: FileNotFoundException message of a missing assembly lacked the Framework suffix " The system cannot find the file specified." (exception.c). A missing System.Numerics.Vectors dependency made the native side fail where Mono silently used its own copy (Mono ignores the requested version of framework facades).

## Crash after AppDomain.Unload (found with arefl, FIXED 2026-12-11)
- Symptom: after a second AppDomain loaded System.dll and was unloaded, the next exception throw in the root domain (e.g. `throw new FormatException(..., new SocketException(...))` in `IPAddress.Parse`, so `new TcpChannel(0)`/`Dns.Resolve`) killed the Windows process with 0xC0000005. Cause: `raise_first_chance_exception` (mini-exceptions.c, the AppDomain.FirstChanceException support) cached the AppDomain class vtable in a static, which dangles after the domain it was created in is unloaded. The vtable is now looked up per call. Found with `MONOHOST_CRASHLOG=1` (see below) and `llvm-symbolizer` on the dll plus the build pdb (copy `image/bin/libmono-2.0-x86.dll` and `build/mono-x86/mono/mini/libmono-2.0-x86.pdb` into one directory). Repros: `tools/difftest/apps-src/crash-unload-ipparse.cs`, `crash-unload-win32exception.cs` (both exit 0 now).
- Tooling: `monohost.exe` prints `CRASHLOG rva=...` plus candidate return address RVAs for access violations inside libmono when `MONOHOST_CRASHLOG=1` (set it with `LAUNCH_ENV="MONOHOST_CRASHLOG=1" LAUNCH=x.exe SKIP_JIT=1 tools/difftest/apps.sh name dir`), then `llvm-symbolizer-21 --obj=libmono-2.0-x86.dll --relative-address 0x<rva>` in the directory with dll and pdb.
- Still open in arefl (remoting.tcp.* / remoting.channel.register): on the Framework a prior `Activator.GetObject("tcp://...")` registers the delay-loaded tcp client channel from machine.config (`ChannelServices.RegisteredChannels` shows `tcp:TcpClientChannel`) and a later `RegisterChannel(new TcpChannel(0))` with the same name replaces it; Mono's registration then throws "The channel 'tcp' is already registered." (message text fixed) for the later cases; the first case state differs as well. Needs the machine.config `delayLoadAsClientChannel` handling in `ChannelServices`.

## Remoting delayed client channels (arefl)
Fixed: machine.config delay-loaded client channels (tcp/http/ipc) are registered on the first call through the sink (RegisterOnUseSink in ChannelServices.cs) like the Framework, not when the proxy is created (Activator.GetObject): arefl remoting.channel.register and remoting.tcp.exception 'The channel tcp is already registered' gone. Still open: AppDomain.Unload twice needs 'unloaded appdomain. (Exception from HRESULT: 0x80131014)' while property access on an unloaded domain keeps 'AppDomain.' (same C site, appdomain.c mono_error_set_appdomain_unloaded); 'in assembly' (lowercase) in cross-domain NonSerializable messages vs 'Assembly' for BinaryFormatter; ISO-2022-JP done; 'U' format for non-Gregorian cultures needs per-calendar long date patterns in culture-info-tables (native fill_calendar_data returns the default calendar's patterns for every calendar id; th-TH Gregorian long date has 'dddd' but the Buddhist one does not).

## System.Web (genf, gene)
- genf 1780 of 6728 differ (was 2303): style attributes of web controls now render in the Framework order (CssStyleCollection from referencesource, HybridDictionary order). Open: RadioButtonList/CheckBoxList items (the `name` is the group name, the item value is rendered twice in Mono), ListBox/DropDownList option rendering, `background-image:url()` escaping of U+2028, NullReferenceException stack traces outside an HttpContext (frame lists differ). Swapping whole referencesource control files in System.Web.dll.sources cascades (WebControl, Page.ClientSupportsJavaScript, Util.MergeScript, RepeatInfo.EnableLegacyRendering, ...), so fix the Mono files one by one.

## System.Data
- adata (SqlClient connection strings, 3 known cases) and gend: SqlConnectionStringBuilder.Keys/Values follow the Framework 4.8 list (38 keys) with Authentication, PoolBlockingPeriod, TransparentNetworkIPResolution, Column Encryption Setting, Enclave Attestation Url stored as pass-through values; SqlConnection validates them, Network Library, Context Connection and |DataDirectory| in AttachDbFilename. gend 2121 -> 1150: remaining are OleDb (not implemented: oledbcsb 700, dbprovider 243) and DataTable sort order of culture-specific strings (dtsortstr 207, collation).

## System.Configuration (aconf)

- aconf: 28 cases still differ. Saved XML formatting (the Framework edits the original file text in place keeping its indentation and the `<?xml ... ?>` declaration spacing, Mono rewrites the whole document: mapped.save.*, mapped.appsettings.*, mapped.conn.*, mapped.sectionadd/remove, mapped.setrawxml, mapped.saveas), DPAPI protected configuration provider (not implemented), user settings via `userSettings` sections declared in the exe config (the Framework rejects `<setting>` there: "Unrecognized element 'setting'"), ApplicationSettingsBase event order (SettingsLoaded before first property change, property changed order), NameValueSectionHandler returns ReadOnlyNameValueCollection in the Framework, `system.codedom` is a legacy section handler wrapped in DefaultSection, ConfigurationErrorsException.GetFilename(reader) returns null.
- machine.config still lacks system.web/browserCaps (DefaultSection), deviceFilters and mobileControls sections types, system.xaml.hosting and system.serviceModel/tracking declarations (types do not exist in this tree), and declares the Mono-only strongNames and system.web/monoSettings sections.

## WCF (awcf)

- MaxReceivedMessageSize/bigbytes enforcement, nohost inner exception and TransactionFlow details still differ.

## System.Transactions, Caching, Packaging, Claims (atx)

- System.Transactions is a local transaction manager written against the Framework behaviour (state machine, vote handling, dependent clones, timeouts, async flow through the logical call context, promotion is simulated: a non-single-phase or second durable enlistment only assigns a DistributedIdentifier and the propagation token/export cookie round trip inside the process; there is no MSDTC). Open: the real DTC delivers durable `Commit` callbacks asynchronously after `Commit()` returns (Mono calls them inline), `TransactionInterop.GetExportCookie` accepts only the whereabouts of this process.
- System.IO.Packaging (WindowsBase from the released wine-mono, not built here): `ZipPackage` writes ZIP entries differently (Framework: version 10, no data descriptor, stored uncompressed for small parts and extra field 0x1C; Mono: deflate with data descriptor), stream class names/messages (`ZipIOModeEnforcingStream`), `Package.Open` argument checks for Append/Truncate/write-only access, `FileFormatException` for non-zip files, order of the `[Content_Types].xml` entry, `Flush` behaviour. About 40 atx cases; fix when WindowsBase is built from this tree.


## Microsoft.VisualBasic runtime (avb, 2 of 5025 cases still differ)

- str.replace.ligature (collation: the Windows `oe` ligature replace in Strings.Replace with a culture compare), info.err.erl (known).

## System.Management and PerformanceCounter (awmi, 0 of about 530 cases differ)

- Not covered by awmi: write operations (Put/Delete/CreateInstance of persistent objects, method invocation that changes state), remote servers and explicit credentials (`AuthNotSup` in the managed wminet_utils layer rejects user/password/authority), `ManagementEventWatcher` with real provider events beyond process creation, `ManagementBaseObject` serialization.
- PerformanceCounter on Windows goes through PDH (`PdhCounter.cs`): `CounterHelp` and `PerformanceCounterCategory.CategoryHelp` are still empty (PDH_COUNTER_INFO explain text pointer is not usable as read), `ReadCategory`, custom (Create) counters on Windows, and `CounterSample` frequencies (PDH only gives a FILETIME timestamp) are not done; `GetCategories` also lists the Mono-only categories.

## Open differences found with sys / issues / adiag (Windows only)

- CNG: `AesCng`, `ECDsaCng`, `ECDiffieHellmanCng`, `CngKey.Create` throw NotImplementedException (the reference-source `CngKey.cs` in `mono/mcs/class/referencesource/System.Core` is a stub); the corefx `System.Security.Cryptography.Cng` sources are the candidate (sys crypto.aes.cng, crypto.cng.key.create, crypto.ecdh.p256, crypto.ecdsa.p256).
- Partial assembly names: `Assembly.Load("System.Data")` and `Type.GetType("T, System")` succeed in Mono, the Framework throws FileNotFoundException / returns null (issues assembly.load.partial*, sys task.reflection.type.gettype.partial).
- Console without a console handle: Framework throws IOException for `CursorLeft`, `WindowWidth` and friends (NullConsoleDriver returns 0).
- `HttpWebRequest` Basic credentials are sent pre-emptively, the Framework waits for the 401 challenge (sys http.client.*).
- Layout differences by design: machine config directory (`4.5` vs `v4.0.30319\Config`), `strongNames` section, `PrintControllerWithStatusDialog` default controller, file ACL read-back with Synchronize (issues acl.dir.addrule), `ResourceManager("mscorlib")`, `typeof(string).MetadataToken`, `xsl:script` (msxsl) blocks.
- `fs.longpath.windows` (PathTooLongException vs DirectoryNotFoundException) and `Some threads failed to suspend before timeout reached` on stderr at shutdown.


## WinForms and System.Drawing (awf, awf2, adrawerr)

awf 0 of 201, awf2 11 of 456 and adrawerr 11 of 193 cases differ. Open:
- Control.ProductName/CompanyName/ProductVersion for the SWF assembly report Mono values (4.6.57.0) instead of 4.8.4400.0 "Microsoft Corporation" (misc.control.name).
- Keys enum aliases: Framework prints Return, Capital, KanaMode, HanjaMode where Mono prints Enter, CapsLock, HangulMode, KanjiMode (conv.keys, conv.keys.allnames, misc.form.processcmdkey).
- PropertyGrid (DataBindings) Text item is a DesignBinding on the Framework (needs designer support, misc.propertygrid.*).
- conv.cursor, conv.font, conv.font.tostring, conv.systeminfo: not pinpointed yet.
- Icon(icon, w, h) and Icon.Size for multi-size icons choose a different size (conv.icon, de.icon.size).
- Font.FromHdc(0) and Font.FromHfont(0) behaviour, Font.FromLogFont(null) NRE, LinearGradientBrush.Blend validation, Bitmap.Save to MemoryBmp without encoder, HatchBrush invalid enum text, Image.SelectActiveFrame, thumbnail with bad size, Metafile.Create stream.


## Regex and LINQ (arx, alinq)

arx (16114 cases): 4 known differences. System.Text.RegularExpressions is the corefx implementation: `CompileToAssembly` is not supported (PlatformNotSupportedException after the argument checks), `a{2147483647}` matches nothing instead of OutOfMemoryException, the match, group and capture collections also implement IList<T>/IReadOnlyList<T>, Unicode category tables differ for 2 chars in Ll and Lo.

alinq (about 950 cases): System.Linq is now the Framework reference-source `Enumerable.cs` (iterator types, evaluation order, exception types), the corefx Errors.cs is kept only for Queryable. Expression trees are still corefx `System.Linq.Expressions` with the Framework ExpressionStringBuilder, Framework exception parameter names for most Error helpers and the Framework empty Block/Switch/ListInit checks. Open (all in known.txt):
- `Expression<T>` is a family of internal subclasses (`Expression0<T>`, `Expression1<T>`, ...), `GetType().Name` is `Expression0`1` instead of `Expression`1`.
- Pointer and by-ref types are rejected by Constant/Default/Variable/New (Framework accepts pointer types in Constant/Default/Variable).
- Fault and filter blocks compile on Mono, the Framework throws NotSupportedException when compiling them into a DynamicMethod.
- Generic constraint violation text of `Expression.Call` with an invalid type argument, delegate `Target` of a compiled lambda.

## Tasks and threading (atask)

- `AsyncLocal` value does not flow through a raw `TaskAwaiter.OnCompleted` / `UnsafeOnCompleted` continuation (Framework gives the captured value, Mono 0).
- Async exception stack traces lack the Framework `TaskAwaiter.ThrowForNonSuccess` frames after "End of stack trace from previous location".
- `ThreadPool.SetMinThreads/SetMaxThreads(0, 0)` return False on Mono and True on Framework, `RegisterWaitForSingleObject` bookkeeping and `ThreadPool.BindHandle` are not Framework-like; thread pool thread property cases were removed because the Framework run hangs after the max-thread cases.
- Threading primitive edge cases still differing (known in `known.txt`): invalid `SafeWaitHandle` events, named event/mutex type mismatch and bad names, `SignalAndWait` on a non-signalable handle, STA `WaitAll`, `Monitor.Enter(null)`/`TryEnter`/`Wait` argument messages.

## Runtime and language support (alang)

- Static constructors of `beforefieldinit` classes run when the method using them is JITted, so an exception from such a constructor escapes outside a `try` block that surrounds the first access (Framework runs them lazily at the access).
- `AssemblyName` string parsing: version components above 65535 or negative must be rejected, `Version=1` is accepted and ignored, a missing build/revision reads as 65535, a fifth component is invalid.
- `Type.GetType`/assembly binding ignores the requested version and accepts partial names where the Framework fails.
- Generic constraint violations in `MakeGenericType`/`MakeGenericMethod` throw "Invalid generic arguments" (Framework: text naming the argument, constraint and an inner `VerificationException`); `MakeByRefType().MakeArrayType()` must throw `TypeLoadException`.
- `Module`: scope name of mscorlib (`CommonLanguageRuntimeLibrary`), `ResolveType/ResolveMethod/ResolveSignature` for foreign tokens, PE kind flags of mscorlib (`Required32Bit`).
- `TypedReference.SetTypedReference`, `FieldInfo.GetValueDirect/SetValueDirect` are not implemented.
- `Marshal.PtrToStructure/OffsetOf` for classes without layout throw `MarshalDirectiveException` (Framework: `ArgumentException`), `Marshal.SystemMaxDBCSCharSize` is a constant, reading native memory at address 0 raises `NullReferenceException` instead of `AccessViolationException`, `MemoryMappedFile.GetAccessControl` is not implemented.
- `ValueType.GetHashCode` of structs with float fields hashes values, the Framework hashes the bits.
- Mono keeps stack-referenced objects alive (conservative scanning), so `GC.GetGeneration` after `GC.Collect`, finalizer ordering and `WeakReference` death are not comparable; `GCSettings.LatencyMode` is not settable (the cases were removed from alang).

- Configuration: Mono machine.config declares an extra `strongNames` section (Sections.Count 23 vs 22 on Framework 4.8), and a `connectionStrings file='x'` error text differs (Framework: "Sections must only appear once per config file..."). Seen in gene cfg.* cases.

## Expression trees and DLR (aexpr, 108 of 1387 cases differ, all known)

- `Delegate.DynamicInvoke` of an expression-compiled delegate returns an exception raised by the JIT itself (OverflowException from AddChecked/Divide, int.MinValue / -1) unwrapped instead of in a `TargetInvocationException`; exceptions thrown by `Expression.Throw` and NullReferenceException are wrapped correctly (cases `dyninvoke.compiled.arith`, `binop.*Checked`).
- `Expression.Lambda(..., tailCall: true)` is not honoured: a 100000 deep self tail call crashes the process (access violation) on Mono, the Framework runs it with `.tail` (the test uses depth 1000).
- Framework `Compile()` refuses filters and fault blocks (NotSupportedException from DynamicMethod), Mono compiles them; kept as is.
- The corefx `Expression` factories validate in a different order and with other parameter names/texts than the Framework 4.8 sources (57 `sweep.*` cases); only worth fixing when a program depends on the message.
