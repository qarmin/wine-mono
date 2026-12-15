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
