# Presses controls by accessible name and checks Windows itself, not the app, for the result. Everything it changes is put back. Run while Breakwater runs with throwaway settings: -Data is that folder.
param([string]$Data)
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class En {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEn { int a(); int GetDefaultAudioEndpoint(int f,int r,out IDev d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { int Activate(ref Guid i,int c,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVol { int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h(); int i(); int j(); int k(); int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
public static class Mu { static IVol V(int flow){ IDev d; ((IEn)new En()).GetDefaultAudioEndpoint(flow,1,out d); var g=typeof(IVol).GUID; object o; d.Activate(ref g,23,IntPtr.Zero,out o); return (IVol)o; }
 public static bool Get(int f){ bool m; V(f).GetMute(out m); return m; } public static void Set(int f,bool m){ var g=Guid.Empty; V(f).SetMute(m,ref g); } }
'@
$A=[Windows.Automation.AutomationElement]; $T=[Windows.Automation.TreeScope]; $app=(Get-Process Breakwater)[0].Id; $bad=0
function Find($name){ $c=New-Object Windows.Automation.AndCondition (New-Object Windows.Automation.PropertyCondition $A::ProcessIdProperty,$app),(New-Object Windows.Automation.PropertyCondition $A::NameProperty,$name); foreach($w in $A::RootElement.FindAll($T::Children,(New-Object Windows.Automation.PropertyCondition $A::ProcessIdProperty,$app))){ $x=$w.FindFirst($T::Descendants,$c); if($x){return $x} } }
function Named($like){ foreach($w in $A::RootElement.FindAll($T::Children,(New-Object Windows.Automation.PropertyCondition $A::ProcessIdProperty,$app))){ foreach($x in $w.FindAll($T::Descendants,[Windows.Automation.Condition]::TrueCondition)){ $q=$null; if($x.Current.Name -like $like -and ($x.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$q) -or $x.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$q) -or $x.TryGetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern,[ref]$q))){return $x} } } }
function Press($x){ if(-not $x){'  (control not found)';return}; $p=$null; if($x.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$p)){$p.Invoke()}elseif($x.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$p)){$p.Toggle()}else{'  (cannot be pressed)'}; Start-Sleep -m 700 }
function Is($ok,$what){ if($ok){"PASS $what"}else{"FAIL $what";$script:bad++} }
function Saved { $f=Join-Path $Data 'settings.json'; if(Test-Path $f){Get-Content $f -Raw|ConvertFrom-Json} }
$out=[Mu]::Get(0); $mic=[Mu]::Get(1)
try {
 Press (Find 'Control Center')
 Press (Find 'Mute'); Is ([Mu]::Get(0) -ne $out) 'Mute changes the real output'
 [Mu]::Set(0,$out); Start-Sleep -m 700; Is ([bool](Named 'Sound volume')) 'sound slider has a name'
 Press (Named 'Microphone*:*'); Is ([Mu]::Get(1) -ne $mic) 'Microphone changes the real input'
 $want=if($mic){'Microphone muted*'}else{'Microphone on*'}; [Mu]::Set(1,$mic); Start-Sleep -m 900; Is ([bool](Named $want)) 'an outside microphone change shows in the app'
} finally { [Mu]::Set(0,$out); [Mu]::Set(1,$mic) }
Is ([Mu]::Get(0) -eq $out -and [Mu]::Get(1) -eq $mic) 'sound and microphone are as they were'
$was=(Saved | ConvertTo-Json -Compress)
Press (Find 'Breakwater settings'); Press (Find 'Motion'); $r=Named '*educe motion*'; Press $r
Is ((Find 'Cancel').Current.IsEnabled) 'a changed setting is a preview'; Is ((Saved | ConvertTo-Json -Compress) -eq $was) 'a preview is not saved'
Press (Find 'Cancel'); Is (-not (Find 'Cancel').Current.IsEnabled) 'Cancel drops the preview'
Press (Named '*educe motion*'); Press (Find 'Apply'); Is ((Saved).ReduceMotion -eq $true) 'Apply saves it'
Press (Find 'Undo the last change'); Is ((Saved).ReduceMotion -eq $false) 'Undo puts the saved setting back'
"$bad failed"; exit $bad
