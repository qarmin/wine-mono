Wine Mono is a package containing Framework Mono and other projects, intended as a replacement for the .NET Framework (4.8.1 and earlier) in Wine. It works in conjunction with Wine's builtin mscoree.dll, and it is not intended to be useful for any other purpose.

---

### THIS FORK: differences from the .NET Framework 4.8

This fork looks for behavioural differences between Mono (as shipped in Wine Mono) and the real .NET Framework 4.8 and fixes them. Everything is tested on a Windows VM, never under Wine: the same programs run on the native CLR and on the Mono runtime built from this tree, and the results are compared automatically. See [tools/difftest/README.md](tools/difftest/README.md) for the harness (`setup.sh`, `run.sh`, `apps.sh` for third-party applications, generated tests and fuzzers) and [CLAUDE.md](CLAUDE.md) for the testing policy. Known open problems are in [docs/TODO.md](docs/TODO.md). Because of the fixes, the vendored directories under `mono/`, `winforms/` etc. are no longer unmodified upstream snapshots; the changes are in the commits after the vendoring commit.

---

### SOURCE CODE

To obtain the source code, clone it from gitlab:

```bash
git clone https://gitlab.winehq.org/mono/wine-mono.git
```

To get to the source code for a specific release, check out the appropriate tag. All components are vendored in this repository (see [VENDORED SOURCES](#vendored-sources)), so no submodule update is needed.

Source tarballs and binary packages are available at [Wine Mono Downloads](https://dl.winehq.org/wine/wine-mono/)

---

### VENDORED SOURCES

The former git submodules are now ordinary directories committed into this repository (no `git submodule` commands needed). Each one is an unmodified snapshot of the upstream commit below, taken from the commit the submodule was pinned to at the time of vendoring. The nested submodules of `FNA` and `mono` were flattened the same way. To update one, fetch the new upstream commit, replace the directory and update this table.

| directory | upstream | commit |
|---|---|---|
| `FNA` | https://github.com/wine-mono/FNA | `8df26c11a8ab7eca422dacf4e140dbbd25413830` |
| `FNA.NetStub` | https://github.com/wine-mono/FNA.NetStub | `68c0af20c386bf70c298a8df9154bd22c5f0ff88` |
| `mono` | https://github.com/wine-mono/mono | `b1c0caa710ed4e9251dd163debff34db212df73b` |
| `monoDX` | https://github.com/wine-mono/monoDX | `7bf8e8f5ecdc6d920a89916b89db8a39d4de7279` |
| `monolite` | https://github.com/wine-mono/monolite-binaries | `e209a8c4d1c81da2d5c63bf4fa14bef69a03023b` |
| `vstests` | https://github.com/wine-mono/wine-mono-vstests | `286ae46e74cc77109d1bd363156140efd91fd4e1` |
| `winforms` | https://github.com/wine-mono/winforms | `d53511fb4bfd0b9a4e5cbfcf3f77eddcd4a8ecff` |
| `winforms-datavisualization` | https://github.com/wine-mono/winforms-datavisualization | `4e1ff0ff0529382d365e1f1632681febe04efb63` |
| `wpf` | https://github.com/wine-mono/wpf | `10c67c9d5216472eb6f2d5ba039989b8a65ba9e9` |

Nested (flattened) components:

| directory | upstream | commit |
|---|---|---|
| `FNA/lib/FAudio` | https://github.com/FNA-XNA/FAudio | `fc207d37223bc93d8e00e0db6f679b289d08e8e3` |
| `FNA/lib/FNA3D` | https://github.com/FNA-XNA/FNA3D | `bdef55ae4255dfdadcb876dccf5534d4386d2d06` |
| `FNA/lib/FNA3D/MojoShader` | https://github.com/icculus/mojoshader | `ad5dff84830c2863c841f4b1f4e3df78c705b383` |
| `FNA/lib/SDL2-CS` | https://github.com/flibitijibibo/SDL2-CS | `1eb20e5c690aee9a5188ba9cf06207295c51d935` |
| `FNA/lib/SDL3-CS` | https://github.com/flibitijibibo/SDL3-CS | `9bdcf5de2af86bf764a9ca3c42821c1a099ef150` |
| `FNA/lib/Theorafile` | https://github.com/FNA-XNA/Theorafile | `3497e1a3cda1fa1ce79256f20e210fd08aec546f` |
| `FNA/lib/dav1dfile` | https://github.com/MoonsideGames/dav1dfile | `a1377b49d6b69097357618bde87b0294e32dc313` |
| `mono/external/Newtonsoft.Json` | https://github.com/mono/Newtonsoft.Json | `471c3e0803a9f40a0acc8aeceb31de6ff93a52c4` |
| `mono/external/api-doc-tools` | https://gitlab.winehq.org/mono/api-doc-tools | `65e455a9436c6290489e8218c10fd15c09c4c777` |
| `mono/external/api-doc-tools/external/Lucene.Net.Light` | https://github.com/mono/Lucene.Net.Light | `85978b7eb94738f516824341213d5e94060f5284` |
| `mono/external/api-doc-tools/external/SharpZipLib` | https://github.com/icsharpcode/SharpZipLib | `9ad7f5845222c99ff009a1daddedc051d25a06b9` |
| `mono/external/api-snapshot` | https://github.com/mono/api-snapshot | `dbe583ec8e5cbc384e41f2e6fd631b01658b783d` |
| `mono/external/aspnetwebstack` | https://github.com/mono/aspnetwebstack | `e77b12e6cc5ed260a98447f609e887337e44e299` |
| `mono/external/bdwgc` | https://gitlab.winehq.org/mono/bdwgc | `17a5cfb1e779798cd597701c5e1571fbe9571162` |
| `mono/external/bdwgc/libatomic_ops` | https://github.com/Unity-Technologies/libatomic_ops | `7e44a3b8dcf457207d6394e4e52e327189155e4f` |
| `mono/external/binary-reference-assemblies` | https://github.com/wine-mono/reference-assemblies | `eb33e216f039c0edc4f1406266af3ced6f44be1f` |
| `mono/external/bockbuild` | https://github.com/mono/bockbuild | `1c3bc7a1d43557e47fbc91f38da250ab7506815e` |
| `mono/external/boringssl` | https://gitlab.winehq.org/mono/boringssl | `3e6fe145e23d0fc5e9529702fc28f70851b09af4` |
| `mono/external/cecil` | https://github.com/mono/cecil | `8021f3fbe75715a1762e725594d8c00cce3679d8` |
| `mono/external/cecil-legacy` | https://github.com/mono/cecil | `33d50b874fd527118bc361d83de3d494e8bb55e1` |
| `mono/external/corefx` | https://gitlab.winehq.org/mono/corefx | `0db899acd534bbd0a13d6554c8f9ac66d2dadd9d` |
| `mono/external/corert` | https://github.com/mono/corert | `11136ad55767485063226be08cfbd32ed574ca43` |
| `mono/external/ikdasm` | https://github.com/mono/ikdasm | `f0fd66ea063929ef5d51aafdb10832164835bb0f` |
| `mono/external/ikvm` | https://github.com/mono/ikvm-fork | `08266ac8c0b620cc929ffaeb1f23ac37629ce825` |
| `mono/external/illinker-test-assets` | https://github.com/mono/illinker-test-assets | `ec9eb51af2eb07dbe50a2724db826bf3bfb930a6` |
| `mono/external/linker` | https://github.com/mono/linker | `ed4a9413489aa29a70e41f94c3dac5621099f734` |
| `mono/external/linker/external/cecil` | https://github.com/mono/cecil | `8021f3fbe75715a1762e725594d8c00cce3679d8` |
| `mono/external/nuget-buildtasks` | https://github.com/mono/NuGet.BuildTasks | `99558479578b1d6af0f443bb411bc3520fcbae5c` |
| `mono/external/nunit-lite` | https://gitlab.winehq.org/mono/NUnitLite | `b78250c687e8fb34327cb1ce4a44a718677a48ec` |
| `mono/external/roslyn-binaries` | https://github.com/mono/roslyn-binaries | `1c6482470cd219dcc7503259a20f26a1723f20ec` |
| `mono/external/rx` | https://github.com/mono/rx | `b29a4b0fda609e0af33ff54ed13652b6ccf0e05e` |
| `mono/external/xunit-binaries` | https://github.com/mono/xunit-binaries | `8f6e62e1c016dfb15420852e220e07091923734a` |

`SDL3` was already vendored before this change and is tracked by the `SDL3: Update to ...` commits.

---

### DEPENDENCIES

To build Wine Mono, you will need the following:

- All of the dependencies of Mono for your native (presumably Linux) operating system, such as `autotools`, `CMake` and a C++ compiler.
- **Wine**, for the `winemsibuilder` and `cabarc` commands. A 32-bit Wine is not necessary, despite the warnings when running 64-bit Wine.
- **Python**, to support the build system.
- **libgdiplus**, to support Mono's resource compiler.
- Optional: The zip or 7z command, for the tests-zip target only.

When using the Podman build container, only Podman is required on the host machine.

---

### NIGHTLY BINARIES

The fork's CI (`.github/workflows/c-cpp.yml`) builds the msi, the x86 binary tarball and the tests zip every night (and on `workflow_dispatch`) and publishes them to the rolling `Nightly` pre-release on GitHub (when the repository has the `PAT_REPOSITORY` secret and `HAVE_PAT_REPOSITORY_TOKEN=1`; otherwise they are workflow artifacts). `just package` builds the same msi and tarball locally.

### BUILD

To build Wine Mono, use the msi or bin target:

```bash
make msi
```

To use a Podman container, prepend podman- to the build target:

```bash
make podman-msi
```

#### Building for development

If you are building for development, you may find it more convenient to use the dev target:

```bash
make dev
```

This builds a runtime in image/ and configures a wine prefix to use it. You can then rebuild individual `.dll` files using their filename with no path. Refer to `make help` for details.

---

### INSTALL

To install Wine Mono, run the generated msi file with msiexec:

```bash
wine msiexec /i wine-mono-9.0.0-x86.msi
```

Please note that if a Wine Mono version greater than or equal to this file is already installed, the command will do nothing. You may have to remove the existing version (using `wine uninstaller`) first.

If the install succeeds, it won't output anything. You can use `wine uninstaller` to verify that wine-mono (and the version you expect) has been installed.

Packagers should extract the tarball from the `make bin` target to `/usr/share/wine/mono` or the corresponding directory for the prefix used to configure Wine. This should create a directory named something like `/usr/share/wine/mono/wine-mono-9.0.0`. This conserves space compared to the msi because it doesn't need to be copied into every prefix.

---

### COMPOSITION

An installed Wine Mono contains the following:

- **Registry keys and files** in `C:\windows\Microsoft.NET`, intended to make it look as if .NET Framework is installed. This prevents applications from complaining that it’s missing and ensures that .NET Framework installers do not break Wine Mono by installing their own files. It exists as part of an `msi` package named "Wine Mono Windows Support". Please note that while Wine Mono should always be removed before installing .NET Framework 4.8.1 and earlier, it can coexist with .NET Core and .NET 5 or later.
- **A modified version of the Framework Mono runtime and class libraries**, in the "Wine Mono Runtime" msi or a shared location outside the prefix.
- **Other supporting libraries** that are not part of Framework Mono, in some cases replacing Framework Mono's version, also stored in the "Wine Mono Runtime" msi or a shared location.

---

### BUGS

Bugs should be filed in the [Wine bugzilla](http://bugs.winehq.org/) with product set to "Wine" and component set to "mscoree".

---

### PATCHES

Patches to the top-level project should be sent as a merge request to the [Wine Mono GitLab repository](https://gitlab.winehq.org/mono/wine-mono). Forking projects and sending MRs on the WineHQ GitLab requires creating a [User Verification Issue](https://gitlab.winehq.org/winehq/winehq/-/wikis/home). There is also an [official mirror](https://github.com/wine-mono/wine-mono) on GitHub where Pull Requests can be sent. GitHub PRs create more work for the maintainer, so they're not ideal, but a little bit of extra work for the maintainer is preferable to losing contributions.

Patches to Mono should be sent as a merge request to the [Framework Mono GitLab repository](https://gitlab.winehq.org/mono/mono). Ideally, most MRs should be for the main branch. If the change is specific to Wine Mono, then the MR should be for the wine-mono branch.

Changes to upstream projects that make sense only within the context of wine-mono and not for the project's general use case should be sent as a merge request to the appropriate fork in the [Mono Gitlab organization](https://gitlab.winehq.org/mono), on the wine-mono branch.

FNA and related projects have been very responsive to pull requests, and it's worth sending changes upstream to [them](https://github.com/FNA-XNA/FNA).

The [winforms](https://github.com/dotnet/winforms) and [wpf](https://github.com/dotnet/wpf) projects are not being updated from upstream and have diverged significantly. Since upstream is supporting modern .NET, which adds new features and is not binary-compatible with .NET Framework, their use case is very different from ours. Any changes should be sent directly to the appropriate fork, but feel free to also send them upstream if it makes sense.
