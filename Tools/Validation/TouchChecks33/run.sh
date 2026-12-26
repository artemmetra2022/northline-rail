#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
sdk="${DOTNET_ROOT:?set DOTNET_ROOT to the absolute path of the .NET 8 SDK}"
dotnet="$sdk/dotnet"
sdk_version="$(ls "$sdk/sdk" | tail -1)"
runtime="$(ls "$sdk/shared/Microsoft.NETCore.App" | tail -1)"
source_dir="${RAIL_SOURCE:-../../../Assets/Rail}"
geometry="${GEOMETRY_SOURCE:-../GeometryChecks}"
out=$(mktemp -d); trap 'rm -rf "$out"' EXIT
(
printf '%s\n' -nologo -target:exe -langversion:9.0 -main:RailSim.TouchProof33 "-out:$out/TouchChecks.dll"
for f in "$sdk/shared/Microsoft.NETCore.App/$runtime"/*.dll; do printf '%s\n' "-r:$f"; done
printf '%s\n' "$source_dir"/NorthLinePanelInput33.cs "$source_dir"/Drive/*.cs "$source_dir"/World/*.cs "$source_dir"/Daylight.cs "$source_dir"/Cab/*.cs "$source_dir"/Stock/*.cs "$source_dir"/Stock/Editor/Collector*.cs "$source_dir"/UI/TouchCanvas.cs "$geometry"/StockFixture.cs "$geometry"/VegProofDoubles.cs *.cs
) > "$out/csc.rsp"
"$dotnet" "$sdk/sdk/$sdk_version/Roslyn/bincore/csc.dll" "@$out/csc.rsp"
printf '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}' "$runtime" > "$out/TouchChecks.runtimeconfig.json"
"$dotnet" "$out/TouchChecks.dll"
