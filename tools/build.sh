#!/bin/sh
# Release build with the private SDK in D:\Caches. Any .NET 10 SDK works the same way.
export NUGET_PACKAGES=D:/Caches/nuget DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cd "$(dirname "$0")/../src/Breakwater" && "${DOTNET:-/d/Caches/dotnet/dotnet.exe}" build -c Release -v q "$@"
