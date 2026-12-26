# Saves a rectangle of the real screen (physical pixels). Used only for visual checks.
param([int]$X,[int]$Y,[int]$W,[int]$H,[string]$Out)
Add-Type -AssemblyName System.Drawing
Add-Type -Name D -Namespace S -MemberDefinition '[DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);'
[void][S.D]::SetProcessDpiAwarenessContext([IntPtr](-4))
$b=New-Object Drawing.Bitmap $W,$H; $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($X,$Y,0,0,$b.Size); $b.Save($Out); $g.Dispose(); $b.Dispose()
