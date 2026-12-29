# Build the per-user update utility from the portable ZIP. No installation is performed.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$version=([xml](Get-Content (Join-Path $root 'src\Breakwater\Breakwater.csproj') -Raw)).Project.PropertyGroup.Version
if ($version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(-[a-z0-9.]+)?$') {throw 'Invalid project version'}
$zip=Join-Path $root "dist\Breakwater-Eclipse-$version-portable.zip"
$destination=Join-Path $root "dist\Eclipse-$version"
$build=Join-Path $root 'dist\build-updater'
New-Item -ItemType Directory -Path $build,$destination -Force | Out-Null
$out=Join-Path $destination 'Update Breakwater.exe'
$release=Join-Path $build 'Release.cs'
[IO.File]::WriteAllText($release,('internal static class Release { public const string Version = "' + $version + '"; }'))
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon=Join-Path $root 'src\Breakwater\assets\boat.ico'
$manifest=Join-Path $root 'src\Breakwater\app.manifest'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "/win32icon:$icon" "/win32manifest:$manifest" "/resource:$zip,portable.zip" "/out:$out" $release (Join-Path $PSScriptRoot 'Update.cs')
if ($LASTEXITCODE -ne 0) {throw 'Updater compilation failed'}
& $out --verify 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) {throw 'Updater integration check failed'}
"Verified $out"
