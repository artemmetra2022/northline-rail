#!/usr/bin/env bash
# Compile-only verification, NOT a build/import/run with Unity Editor.
# Usage: SDK=/path/to/dotnet-sdk SOURCE=/path/to/Assets ./verify-unity-api.sh
# Run in a disposable QA directory with compile-engine.sh, UrpCompileAdapter.cs, UguiHelpUrlAdapter.cs.
set -euo pipefail
cd "$(dirname "$0")"
SDK=${SDK:-../../Northline-qa21/tooling/sdk}
SOURCE=${SOURCE:-../verified-candidate/Assets}
export SDK SOURCE
server_url=https://download.unity3d.com/download_unity/c1aa84e375f6/LinuxEditorTargetInstaller/UnitySetup-Linux-Server-Support-for-Editor-6000.3.15f1.tar.xz
ui_url=https://codeload.github.com/Unity-Technologies/uGUI/tar.gz/3e092c11f60dd602a7e59e2c7b5a0bc94a654c77
test -f server.tar.xz || curl -fLsS --max-filesize 180000000 --max-time 180 "$server_url" -o server.tar.xz
test -f ugui-source.tar.gz || curl -fLsS --max-filesize 52428800 --max-time 120 "$ui_url" -o ugui-source.tar.gz
echo 'fef5a1b59adbccdb70270fa1059c7e97dcd010e35a7b7556d80672023ebfd6cc  server.tar.xz' | sha256sum -c
echo '331408d9463e758f3f78029fe4f31b60f4e585615a2994a77d97dbbf074016b9  ugui-source.tar.gz' | sha256sum -c
mkdir -p managed ugui-source
tar -tJf server.tar.xz > server-tar-list.txt
grep -E '^./Editor/.*/linux64_server_development_mono/Data/Managed/[^/]+\.dll$' server-tar-list.txt > managed-tar-list.txt
tar -xJf server.tar.xz --strip-components=9 --directory managed -T managed-tar-list.txt
tar -xzf ugui-source.tar.gz --wildcards --strip-components=3 -C ugui-source '*/com.unity.ugui/Runtime/*'
refs=()
for file in "$SDK"/packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll managed/*.dll; do refs+=("-r:$file"); done
mapfile -t uisources < <(find ugui-source/UGUI -name '*.cs' | sort)
# The player/server reference lacks editor HelpURL metadata and a UI Toolkit internal.
# Northline uses legacy UGUI, not the excluded Toolkit integration.
csc="$(find "$SDK/sdk" -path "*/8.*/Roslyn/bincore/csc.dll" | sort -V | tail -1)"
test -f "$csc"
"$SDK/dotnet" "$csc" -nologo -nostdlib -target:library -langversion:9 -define:UNITY_ANDROID,UNITY_6000_3_OR_NEWER,PACKAGE_PHYSICS,PACKAGE_PHYSICS2D,PACKAGE_ANIMATION -out:UnityEngine.UI.dll "${refs[@]}" "${uisources[@]}" UguiHelpUrlAdapter.cs | tee ugui-compile-subset.log
for platform in ANDROID EDITOR STANDALONE_WIN; do
  bash ./compile-engine.sh "$platform" UrpCompileAdapter.cs -r:UnityEngine.UI.dll 2>&1 | tee "actual-ugui-${platform,,}.log"
done
find "$SOURCE" -name '*.cs' ! -path '*/Editor/*' -print0 | sort -z | xargs -0 sha256sum > production-csharp.sha256
sha256sum managed/*.dll > managed.sha256
sha256sum UnityEngine.UI.dll Northline-ANDROID.dll Northline-EDITOR.dll Northline-STANDALONE_WIN.dll > compile-output.sha256
echo "Compile-only verification complete; no runtime/build/device assertion."

