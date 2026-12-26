# Installs Breakwater for this user only. No administrator rights, nothing outside your profile. Run it from the unzipped folder.
$ErrorActionPreference='Stop'
$from=$PSScriptRoot; $to=Join-Path $env:LOCALAPPDATA 'Programs\Breakwater'
if(-not (Test-Path "$from\Breakwater.exe")){ throw 'Run this from the unzipped Breakwater folder.' }
if(Test-Path "$to\Breakwater.exe"){ & "$to\Breakwater.exe" --exit | Out-Null; Start-Sleep 2 }
if($from -ne $to){ New-Item -ItemType Directory -Force $to | Out-Null; Copy-Item "$from\*" $to -Recurse -Force }
$s=(New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'Breakwater.lnk')); $s.TargetPath="$to\Breakwater.exe"; $s.WorkingDirectory=$to; $s.Save()
"Installed in $to. Open Breakwater from the Start menu."
