#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
SDK=${SDK:-../../Northline-qa21/tooling/sdk}
SOURCE=${SOURCE:-../verified-candidate/Assets}
mode=${1:-ANDROID}
refs=()
for file in "$SDK"/packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll managed/*.dll; do refs+=("-r:$file"); done
mapfile -t sources < <(find "$SOURCE" -name '*.cs' ! -path '*/Editor/*' | sort)
case "$mode" in
  ANDROID|STANDALONE_WIN) ;;
  EDITOR) set -- "$@" EditorRuntimeAdapter.cs ;;
  *) echo 'Expect ANDROID/EDITOR/STANDALONE_WIN' >&2; exit 2 ;;
esac
symbols="UNITY_$mode,UNITY_6000_3_OR_NEWER"
csc="$(find "$SDK/sdk" -path "*/8.*/Roslyn/bincore/csc.dll" | sort -V | tail -1)"
test -f "$csc"
"$SDK/dotnet" "$csc" -nologo -nostdlib -deterministic+ -optimize+ -warn:4 -warnaserror+ -target:library -langversion:9 -define:"$symbols" -out:Northline-$mode.dll "${refs[@]}" "${sources[@]}" "${@:2}"

