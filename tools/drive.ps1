# Drives the real pointer for checks and puts it back. Steps: "m x y [ms]" "w ms" "c" "r" "d" "u" "s n" (wheel) "k {ESC}" "p file x y w h" "v +" or "v -" (volume key) "i Accessible name" (presses a Breakwater control without the pointer)
param([string[]]$Steps)
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type -Name D -Namespace S -MemberDefinition '[DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);[DllImport("user32")] public static extern bool SetCursorPos(int x,int y);[DllImport("user32")] public static extern IntPtr GetForegroundWindow();[DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);[DllImport("user32")] public static extern void keybd_event(byte k,byte s,uint f,IntPtr e);[DllImport("user32")] public static extern void mouse_event(uint f,int x,int y,int d,IntPtr e);'
[void][S.D]::SetProcessDpiAwarenessContext([IntPtr](-4))
$o=[Windows.Forms.Cursor]::Position; $cx=$o.X; $cy=$o.Y
foreach($line in ($Steps -join ';').Split(';')){ $a=$line.Trim().Split(' ')
 switch($a[0]){
 'm'{ $x=[int]$a[1];$y=[int]$a[2];$t=if($a.Count -gt 3){[int]$a[3]}else{120};$n=[Math]::Max(1,[int]($t/10)); for($i=1;$i -le $n;$i++){[void][S.D]::SetCursorPos([int]($cx+($x-$cx)*$i/$n),[int]($cy+($y-$cy)*$i/$n)); [S.D]::mouse_event(1,0,0,0,0); Start-Sleep -m 10}; $cx=$x;$cy=$y }
 'w'{ Start-Sleep -m ([int]$a[1]) } 'd'{[S.D]::mouse_event(2,0,0,0,0)} 'u'{[S.D]::mouse_event(4,0,0,0,0)}
 'c'{[S.D]::mouse_event(2,0,0,0,0);Start-Sleep -m 50;[S.D]::mouse_event(4,0,0,0,0)} 'r'{[S.D]::mouse_event(8,0,0,0,0);Start-Sleep -m 50;[S.D]::mouse_event(16,0,0,0,0)}
 'i'{ $n=$line.Trim().Substring(2); $A=[Windows.Automation.AutomationElement]; $e=$null
   foreach($q in Get-Process Breakwater -ErrorAction SilentlyContinue){ foreach($w in $A::RootElement.FindAll('Children',(New-Object Windows.Automation.PropertyCondition($A::ProcessIdProperty,$q.Id)))){ foreach($x in $w.FindAll('Descendants',(New-Object Windows.Automation.PropertyCondition($A::NameProperty,$n)))){ if($x.Current.IsEnabled -and -not $x.Current.IsOffscreen -and $x.Current.IsKeyboardFocusable){$e=$x} } } }
   if(!$e){"no control named $n"}else{ $p=$null; if($e.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$p)){$p.Invoke()}elseif($e.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$p)){$p.Toggle()}else{"$n cannot be pressed"} } }
 'v'{ $q=[byte](174+[int]($a[1] -eq '+')); [S.D]::keybd_event($q,0,0,0); [S.D]::keybd_event($q,0,2,0) }
 's'{[S.D]::mouse_event(0x800,0,0,120*[int]$a[1],0)} 'k'{ $f=[uint32]0; [void][S.D]::GetWindowThreadProcessId([S.D]::GetForegroundWindow(),[ref]$f); if((Get-Process -Id $f).ProcessName -eq 'Breakwater'){[Windows.Forms.SendKeys]::SendWait($line.Trim().Substring(2))}else{"key $($a[1]) not sent: Breakwater is not in front"} }
 'p'{ $b=New-Object Drawing.Bitmap ([int]$a[4]),([int]$a[5]); $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen([int]$a[2],[int]$a[3],0,0,$b.Size); $b.Save($a[1]); $g.Dispose(); $b.Dispose() } } }
[void][S.D]::SetCursorPos($o.X,$o.Y)
