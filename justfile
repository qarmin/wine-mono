default:
    @just --list

# checks the tools and downloads the wine-mono release the harness needs
[group('setup')]
setup:
    tools/difftest/setup.sh

# normal iteration against the Windows VM, about 20 s, exit 1 on unexplained differences
[group('test')]
test *args:
    tools/difftest/run.sh {{args}}

# first run on a VM: also installs the runtime (about 50 MB upload)
[group('test')]
test-runtime:
    tools/difftest/run.sh --with-runtime

# builds the installable packages (wine-mono msi, bin tar.xz) into the repo root, needs Wine for winemsibuilder (see README BUILD)
[group('build')]
package:
    make -j"$(nproc)" msi bin

# same as package, inside the Podman build container
[group('build')]
package-podman:
    make podman-msi podman-bin
