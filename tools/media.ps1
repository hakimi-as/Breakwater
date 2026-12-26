# A silent media session with a title, to check Now Playing. Logs what the app asks it to do.
param([string]$Out,[int]$Life=30)
Add-Type -AssemblyName System.Runtime.WindowsRuntime; [void][Windows.Media.Playback.MediaPlayer,Windows.Media,ContentType=WindowsRuntime]; [void][Windows.Media.Core.MediaSource,Windows.Media,ContentType=WindowsRuntime]
$w=Join-Path $env:TEMP 'bw-silence.wav'; $n=8000*120; $f=[IO.File]::Create($w); $b=New-Object IO.BinaryWriter $f
$b.Write([Text.Encoding]::ASCII.GetBytes('RIFF'));$b.Write([int]($n+36));$b.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt '));$b.Write(16);$b.Write([int16]1);$b.Write([int16]1);$b.Write(8000);$b.Write(8000);$b.Write([int16]1);$b.Write([int16]8);$b.Write([Text.Encoding]::ASCII.GetBytes('data'));$b.Write($n);$z=New-Object byte[] $n; for($i=0;$i -lt 1;$i++){}; [byte[]]$z=[Linq.Enumerable]::ToArray([Linq.Enumerable]::Repeat([byte]128,$n)); $b.Write($z);$b.Close()
$p=New-Object Windows.Media.Playback.MediaPlayer; $i=New-Object Windows.Media.Playback.MediaPlaybackItem ([Windows.Media.Core.MediaSource]::CreateFromUri([Uri]$w))
$d=$i.GetDisplayProperties(); $d.Type=1; $d.MusicProperties.Title='Test tone'; $d.MusicProperties.Artist='Silence'; $i.ApplyDisplayProperties($d); $p.Source=$i; $p.Play()
$t=Get-Date; $last=''; while(((Get-Date)-$t).TotalSeconds -lt $Life){ $s="$($p.PlaybackSession.PlaybackState) at=$([int]($p.PlaybackSession.Position.TotalSeconds/10)*10)"; if($s -ne $last){$last=$s; Add-Content $Out ('{0:0.0}s {1}' -f ((Get-Date)-$t).TotalSeconds,$s)}; Start-Sleep -m 100 }
$p.Dispose(); Start-Sleep -m 300; Remove-Item $w -ErrorAction SilentlyContinue
