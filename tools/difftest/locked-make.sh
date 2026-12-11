#!/usr/bin/env bash
# Serialises make invocations between concurrent agents sharing this tree: usage: locked-make.sh <make args...>
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
export PATH="$ROOT/tmp/autotools/bin:$PATH"
exec 8>"$ROOT/tmp/build.lock"; flock -w 3600 8 || { echo "build lock timeout"; exit 2; }
cd "$ROOT" && make "$@"
