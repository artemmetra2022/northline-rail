#!/usr/bin/env bash
# Linux, .NET 8.0 SDK, curl, tar, xz, sha256sum. The download stays OUTSIDE the Unity project.
set -euo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
: "${1:?Usage: bash run.sh /absolute/path/to/dotnet-sdk NEW-work-directory}"
: "${2:?Give a new work directory outside the project (artifacts retained there).}"
export SDK=$(cd "$1" && pwd)
export SOURCE=$(cd "$HERE/../../../Assets" && pwd)
project=$(cd "$SOURCE/.." && pwd)
qa=$(realpath -m "$2")
case "$qa/" in "$project/"*) echo 'Use a new directory outside the checkout.' >&2; exit 2;; esac
mkdir "$qa";cp "$HERE"/{inside.sh,compile-engine.sh,UrpCompileAdapter.cs,EditorRuntimeAdapter.cs,UguiHelpUrlAdapter.cs} "$qa/"
cd "$qa";bash inside.sh
