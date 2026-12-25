#!/usr/bin/env bash
# Builds the plugin against compile-only game API stubs (used by GitHub Actions
# where the real game interop assemblies cannot be committed).
set -euo pipefail
cd "$(dirname "$0")/.."

if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi

STUB_REFS="$PWD/ci/stub-refs"
rm -rf "$STUB_REFS"
mkdir -p "$STUB_REFS"

for project in Il2Cppmscorlib UnityEngine.CoreModule Unity.InputSystem RebirthCommon.Package RebirthClient.Scenes RebirthClient.Common; do
    dotnet build "ci/stubs/$project/$project.csproj" -c Release -v minimal
    cp "ci/stubs/$project/bin/Release/net6.0/$project.dll" "$STUB_REFS/"
done

dotnet build src/StageTourAutoKick.csproj -c Release -p:RefsDir="$STUB_REFS"
mkdir -p dist
cp src/bin/Release/net6.0/StageTourAutoKick.dll dist/StageTourAutoKick.dll
echo "Built $(pwd)/dist/StageTourAutoKick.dll against compile-only stubs"
