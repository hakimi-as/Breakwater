# Convert an existing, opaque Apple setup capture or manufacturer clip locally.
# Crop is width:height:left:top in displayed pixels. Use an SDR source.
[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$Source,
 [Parameter(Mandatory=$true)][string]$Output,
 [ValidateRange(0,86400)][double]$StartSeconds=0,
 [ValidateRange(0,180)][double]$DurationSeconds=0,
 [ValidatePattern('^[1-9][0-9]{0,4}:[1-9][0-9]{0,4}:[0-9]{1,5}:[0-9]{1,5}$')][string]$Crop,
 [string]$Model='Unassigned',
 [string]$FFmpegFolder
)
$ErrorActionPreference='Stop'
$inputFile = Get-Item -LiteralPath $Source
if ($inputFile.PSIsContainer -or $inputFile.Extension -notin '.mov','.mp4','.m4v','.webm') { throw 'Select a MOV, MP4, M4V or WebM file.' }
$dest=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ([IO.Path]::GetExtension($dest) -ine '.mp4') {throw 'Choose a new .mp4 file.'}
if ((Test-Path -LiteralPath $dest) -or (Test-Path -LiteralPath "$dest.json")) {throw 'Choose a new filename. Existing files are kept.'}
if ($FFmpegFolder) {
 $ff=(Get-Item -LiteralPath (Join-Path $FFmpegFolder ffmpeg.exe)).FullName
 $probe=(Get-Item -LiteralPath (Join-Path $FFmpegFolder ffprobe.exe)).FullName
} else {
$ff=(Get-Command ffmpeg.exe -CommandType Application | Select-Object -First 1).Source
$probe=(Get-Command ffprobe.exe -CommandType Application | Select-Object -First 1).Source
}
function Get-ClipStreams([string]$FilePath) {
 $result=& $probe -v error -protocol_whitelist file -show_entries stream=codec_type,pix_fmt,color_transfer,codec_name,width,height,duration -of json $FilePath
 if ($LASTEXITCODE -ne 0) {throw 'Cannot read the local video.'}
 return ($result | Out-String | ConvertFrom-Json).streams
}
$stream=@(Get-ClipStreams $inputFile.FullName | Where-Object {$_.codec_type -eq 'video'})
if ($stream.Count -ne 1 -or $stream[0].pix_fmt -match '^(yuva|gbrap|rgba|bgra|argb|abgr)' -or $stream[0].color_transfer -in 'smpte2084','arib-std-b67') {throw 'Use a single opaque SDR capture. Preserve multi-layer or HDR masters separately.'}
$invariant=[Globalization.CultureInfo]::InvariantCulture
$opts=@('-v','error','-nostdin','-n','-protocol_whitelist','file','-i',$inputFile.FullName,'-ss',$StartSeconds.ToString($invariant))
if ($DurationSeconds -gt 0) {$opts+=@('-t',$DurationSeconds.ToString($invariant))}
$filters=@()
if ($Crop) {$filters+="crop=$Crop"}
$filters+='pad=ceil(iw/2)*2:ceil(ih/2)*2'
$tempFile=Join-Path (Split-Path -Parent $dest) ("tide-"+[guid]::NewGuid().ToString('N')+'.mp4')
try {
 & $ff @opts -map 0:v:0 -an -sn -dn -map_chapters -1 -map_metadata -1 -map_metadata:s:v -1 -vf ($filters -join ',') -c:v libx264 -crf 16 -pix_fmt yuv420p -fps_mode vfr -movflags +faststart $tempFile
 if ($LASTEXITCODE -ne 0) {throw 'Conversion failed. Check trim and crop values.'}
 $check=@(Get-ClipStreams $tempFile)
 if ($check.Count -ne 1 -or $check[0].codec_name -ne 'h264' -or !$check[0].width) {throw 'Expected one playable H.264 video stream. Check the trim range.'}
 [IO.File]::Move($tempFile,$dest)
 $meta=[ordered]@{model=$Model;video=[IO.Path]::GetFileName($dest);origin='local import, verify before binding';verified=$false;startSeconds=$StartSeconds;durationLimitSeconds=$DurationSeconds;crop=$Crop;stream=$check[0]}
 $meta | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$dest.json" -Encoding UTF8
 $meta
} finally {
 if (Test-Path -LiteralPath $tempFile) {Remove-Item -LiteralPath $tempFile}
}

