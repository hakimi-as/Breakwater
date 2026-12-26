# Removes Breakwater for this user and puts the taskbar back. Settings stay unless you add -RemoveSettings.
param([switch]$RemoveSettings)
$ErrorActionPreference='Stop'; $to=Join-Path $env:LOCALAPPDATA 'Programs\Breakwater'
if(Test-Path "$to\Breakwater.exe"){ Start-Process "$to\Breakwater.exe" --restore -Wait; Start-Sleep 1 }
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' Breakwater -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Breakwater.lnk') -ErrorAction SilentlyContinue
Set-Location $env:TEMP; if(Test-Path "$to\Breakwater.exe"){ Remove-Item $to -Recurse -Force }
if($RemoveSettings){ Remove-Item (Join-Path $env:LOCALAPPDATA 'Breakwater') -Recurse -Force -ErrorAction SilentlyContinue }
'Breakwater has been removed.'
