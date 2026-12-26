# A plain picture behind Breakwater, so README pictures show nothing private. Closes itself after $Life seconds.
param([string]$Picture,[int]$Life=60)
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
Add-Type -Name D -Namespace S -MemberDefinition '[DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);'; [void][S.D]::SetProcessDpiAwarenessContext([IntPtr](-4))
$a=[Windows.Forms.Screen]::PrimaryScreen.WorkingArea; $f=New-Object Windows.Forms.Form; $f.Text='Backdrop'; $f.FormBorderStyle='None'; $f.ShowInTaskbar=$false; $f.StartPosition='Manual'; $f.Bounds=$a
$f.BackgroundImage=[Drawing.Image]::FromFile($Picture); $f.BackgroundImageLayout='Stretch'; $t=New-Object Windows.Forms.Timer; $t.Interval=$Life*1000; $t.Add_Tick({$f.Close()}); $t.Start(); [void]$f.ShowDialog()
