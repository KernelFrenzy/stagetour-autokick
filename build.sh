#!/usr/bin/env bash
# Build StageTourAutoKick.dll into ./dist
set -euo pipefail
cd "$(dirname "$0")"

if [ ! -f refs/RebirthClient.Scenes.dll ]; then
    echo "Missing game reference assemblies in ./refs/." >&2
    echo "See the Build section of README.md (copy them from your STAGE TOUR BepInEx folder)." >&2
    exit 1
fi

if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi

dotnet build src/StageTourAutoKick.csproj -c Release "$@"
mkdir -p dist
cp src/bin/Release/net6.0/StageTourAutoKick.dll dist/StageTourAutoKick.dll
echo "Built $(pwd)/dist/StageTourAutoKick.dll"
