# Independent reader/writer of the default output volume, to check the app in both directions. -Set 0..1, or nothing to read.
param([double]$Set=-1)
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class En {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEn { int a(); int GetDefaultAudioEndpoint(int f,int r,out IDev d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { int Activate(ref Guid i,int c,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVol { int a(); int b(); int c(); int d(); int SetScalar(float v, ref Guid g); int e(); int GetScalar(out float v); }
public static class Vol { static IVol V(){ IDev d; ((IEn)new En()).GetDefaultAudioEndpoint(0,1,out d); var g=typeof(IVol).GUID; object o; d.Activate(ref g,23,IntPtr.Zero,out o); return (IVol)o; }
 public static float Get(){ float f; V().GetScalar(out f); return f; } public static void Set(float f){ var g=Guid.Empty; V().SetScalar(f, ref g); } }
'@
if($Set -ge 0){[Vol]::Set([float]$Set)}; [Vol]::Get()
