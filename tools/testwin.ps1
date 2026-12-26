# A throwaway window for checking dock actions. Writes its state to $Out twice a second and closes itself after $Life seconds.
param([string]$Out,[int]$Life=40)
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
$f=New-Object Windows.Forms.Form; $f.Text='Breakwater test window'; $f.StartPosition='Manual'; $f.Location=New-Object Drawing.Point 900,120; $f.Size=New-Object Drawing.Size 560,420; $f.BackColor='DarkOrange'
$l=New-Object Windows.Forms.Label; $l.Text='TEST'; $l.Font=New-Object Drawing.Font 'Segoe UI',60; $l.Dock='Fill'; $l.TextAlign='MiddleCenter'; $f.Controls.Add($l)
$t0=Get-Date; $t=New-Object Windows.Forms.Timer; $t.Interval=100; $last=''
$t.Add_Tick({ $s="$($f.WindowState) active=$([Windows.Forms.Form]::ActiveForm -eq $f)"; if($s -ne $script:last){ $script:last=$s; Add-Content $Out ('{0:0.0}s {1}' -f ((Get-Date)-$t0).TotalSeconds,$s) }; if(((Get-Date)-$t0).TotalSeconds -gt $Life){$f.Close()} }); $t.Start()
[void]$f.ShowDialog()
