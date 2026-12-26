# Drives the real pointer for checks and puts it back. Steps: "m x y [ms]" "w ms" "c" "r" "d" "u" "s n" (wheel) "k {ESC}" "p file x y w h"
param([string[]]$Steps)
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -Name D -Namespace S -MemberDefinition '[DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);[DllImport("user32")] public static extern bool SetCursorPos(int x,int y);[DllImport("user32")] public static extern void mouse_event(uint f,int x,int y,int d,IntPtr e);'
[void][S.D]::SetProcessDpiAwarenessContext([IntPtr](-4))
$o=[Windows.Forms.Cursor]::Position; $cx=$o.X; $cy=$o.Y
foreach($line in ($Steps -join ';').Split(';')){ $a=$line.Trim().Split(' ')
 switch($a[0]){
 'm'{ $x=[int]$a[1];$y=[int]$a[2];$t=if($a.Count -gt 3){[int]$a[3]}else{120};$n=[Math]::Max(1,[int]($t/10)); for($i=1;$i -le $n;$i++){[void][S.D]::SetCursorPos([int]($cx+($x-$cx)*$i/$n),[int]($cy+($y-$cy)*$i/$n)); [S.D]::mouse_event(1,0,0,0,0); Start-Sleep -m 10}; $cx=$x;$cy=$y }
 'w'{ Start-Sleep -m ([int]$a[1]) } 'd'{[S.D]::mouse_event(2,0,0,0,0)} 'u'{[S.D]::mouse_event(4,0,0,0,0)}
 'c'{[S.D]::mouse_event(2,0,0,0,0);Start-Sleep -m 50;[S.D]::mouse_event(4,0,0,0,0)} 'r'{[S.D]::mouse_event(8,0,0,0,0);Start-Sleep -m 50;[S.D]::mouse_event(16,0,0,0,0)}
 's'{[S.D]::mouse_event(0x800,0,0,120*[int]$a[1],0)} 'k'{[Windows.Forms.SendKeys]::SendWait($a[1])}
 'p'{ $b=New-Object Drawing.Bitmap ([int]$a[4]),([int]$a[5]); $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen([int]$a[2],[int]$a[3],0,0,$b.Size); $b.Save($a[1]); $g.Dispose(); $b.Dispose() } } }
[void][S.D]::SetCursorPos($o.X,$o.Y)
