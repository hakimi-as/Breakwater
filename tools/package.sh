#!/bin/sh
# Builds dist/Breakwater (needs nothing installed), checks it, and zips it. Run from anywhere.
set -e
export NUGET_PACKAGES=D:/Caches/nuget DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cd "$(dirname "$0")/.."; rm -rf dist/Breakwater dist/*.zip; mkdir -p dist
"${DOTNET:-/d/Caches/dotnet/dotnet.exe}" publish src/Breakwater -c Release --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=en -o dist/Breakwater -v q
cp tools/install.ps1 tools/uninstall.ps1 docs/RECOVERY.md docs/CHANGELOG.md docs/CAPABILITIES.md dist/Breakwater/
dist/Breakwater/Breakwater.exe --selftest
powershell -NoProfile -Command "Compress-Archive dist/Breakwater dist/Breakwater-Eclipse-10.0.1-portable.zip -Force"
du -sh dist/Breakwater dist/*.zip
