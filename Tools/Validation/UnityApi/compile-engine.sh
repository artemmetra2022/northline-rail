#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
SDK=${SDK:-../../Northline-qa21/tooling/sdk}
SOURCE=${SOURCE:-../verified-candidate/Assets/Rail}
mode=${1:-ANDROID}
refs=()
for file in "$SDK"/packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll managed/*.dll; do refs+=("-r:$file"); done
mapfile -t sources < <(find "$SOURCE" -name '*.cs' ! -path '*/Editor/*' | sort)
if [[ "$mode" == ANDROID ]]; then symbols=UNITY_ANDROID,UNITY_6000_3_OR_NEWER; else symbols=UNITY_EDITOR,UNITY_6000_3_OR_NEWER; fi
"$SDK"/dotnet "$SDK/sdk/8.0.428/Roslyn/bincore/csc.dll" -nologo -nostdlib -deterministic+ -optimize+ -warn:4 -warnaserror+ -target:library -langversion:9 -define:"$symbols" -out:Northline-$mode.dll "${refs[@]}" "${sources[@]}" "${@:2}"

