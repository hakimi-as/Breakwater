#!/bin/sh
# Release build with any .NET 10 SDK.
# D:/Caches holds a private SDK on the author's PC; anywhere else, or with DOTNET and NUGET_PACKAGES set, the usual ones are used.
[ -d D:/Caches ] && export NUGET_PACKAGES="${NUGET_PACKAGES:-D:/Caches/nuget}" DOTNET="${DOTNET:-D:/Caches/dotnet/dotnet.exe}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cd "$(dirname "$0")/../src/Breakwater" && "${DOTNET:-dotnet}" build -c Release -v q "$@"
