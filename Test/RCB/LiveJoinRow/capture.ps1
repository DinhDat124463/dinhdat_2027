Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class CaptureRCB {
 [StructLayout(LayoutKind.Sequential)] public struct RECT {public int L,T,R,B;}
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
}
"@
$p=Get-Process kcs_rcb_app | Where-Object {$_.MainWindowHandle -ne 0} | Select-Object -First 1
if(-not $p){throw 'RCB window missing'}
$r=New-Object CaptureRCB+RECT
[CaptureRCB]::GetWindowRect($p.MainWindowHandle,[ref]$r) | Out-Null
$b=New-Object Drawing.Bitmap ($r.R-$r.L),($r.B-$r.T)
$g=[Drawing.Graphics]::FromImage($b)
$dc=$g.GetHdc()
[CaptureRCB]::PrintWindow($p.MainWindowHandle,$dc,2) | Out-Null
$g.ReleaseHdc($dc)
$b.Save('D:/dinhdat_2027/Test/RCB/LiveJoinRow/current.png')
$g.Dispose()
$b.Dispose()
$p | Select-Object Id,MainWindowTitle,MainWindowHandle