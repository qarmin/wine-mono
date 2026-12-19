#!/bin/bash
# usage: getnuget.sh <outdir> id[@version]...  downloads nupkgs into <outdir>/pk and extracts the best net4x lib dll's into <outdir>
out=$1; shift; mkdir -p $out/pk
for spec in "$@"; do
  id=${spec%@*}; ver=""; [[ $spec == *@* ]] && ver=${spec#*@}
  lid=$(echo $id | tr A-Z a-z)
  [ -z "$ver" ] && ver=$(curl -s https://api.nuget.org/v3-flatcontainer/$lid/index.json | python3 -I -c "import json,sys; v=[x for x in json.load(sys.stdin)['versions'] if '-' not in x]; print(v[-1])")
  curl -sL -o $out/pk/$id.$ver.nupkg https://api.nuget.org/v3-flatcontainer/$lid/$ver/$lid.$ver.nupkg
  d=$out/pk/x-$id; rm -rf $d; mkdir -p $d; unzip -qo $out/pk/$id.$ver.nupkg 'lib/*' -d $d 2>/dev/null
  for tf in net48 net472 net471 net47 net462 net461 net46 net45 net452 net451 net40 netstandard2.0 netstandard1.3; do
    if [ -d $d/lib/$tf ]; then cp $d/lib/$tf/*.dll $out/ 2>/dev/null; echo "$id $ver -> $tf"; break; fi
  done
done
