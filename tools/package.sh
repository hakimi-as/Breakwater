#!/bin/sh
# Builds dist/Breakwater (needs nothing installed), checks it, and zips it. Run from anywhere.
set -e
# D:/Caches holds a private SDK on the author's PC; anywhere else, or with DOTNET and NUGET_PACKAGES set, the usual ones are used.
[ -d D:/Caches ] && export NUGET_PACKAGES="${NUGET_PACKAGES:-D:/Caches/nuget}" DOTNET="${DOTNET:-D:/Caches/dotnet/dotnet.exe}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cd "$(dirname "$0")/.."; rm -rf dist/Breakwater; mkdir -p dist
V=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/Breakwater/Breakwater.csproj); ZIP=dist/Breakwater-Eclipse-$V-portable.zip
"${DOTNET:-dotnet}" publish src/Breakwater -c Release --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=en -o dist/Breakwater -v q
cp tools/install.ps1 tools/uninstall.ps1 docs/RECOVERY.md docs/CHANGELOG.md docs/CAPABILITIES.md docs/ECLIPSE_PREVIEW.md dist/Breakwater/
dist/Breakwater/Breakwater.exe --selftest
powershell -NoProfile -Command "Compress-Archive dist/Breakwater $ZIP -Force"
du -sh dist/Breakwater "$ZIP"
