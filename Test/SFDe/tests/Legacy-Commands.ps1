$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Debug'
$resolve=[ResolveEventHandler]{param($s,$e) $p=Join-Path $bin (([Reflection.AssemblyName]$e.Name).Name+'.dll');if(Test-Path $p){return [Reflection.Assembly]::LoadFrom($p)};return $null}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolve)
foreach($dep in @('kcs_common','Newtonsoft.Json','kcs_drawingvisual','kcs_common_wpf','kcs_common_wpf_v2','kcs_sfde_core','kcs_sfd_common','kcs_sfde_common_oda')){
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($dep+'.dll')))}
Add-Type -ReferencedAssemblies @((Join-Path $bin 'kcs_drawingvisual.dll'),(Join-Path $bin 'kcs_common.dll'),'WindowsBase','PresentationFramework','PresentationCore','System.Core','System.Xaml','System.Drawing') -TypeDefinition @'
using System;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using kcs_drawingvisual;
using kcs_common;
public class CompatHost : RealProxy {
 public bool Cancel;
 public int Draws, Points, Windows;
 public int Objects;
 public CompatHost() : base(typeof(KCS_Interface_ODAHost)) {}
 public KCS_Interface_ODAHost Host {get {return (KCS_Interface_ODAHost)GetTransparentProxy();}}
 public override IMessage Invoke(IMessage message) {
  var call=(IMethodCallMessage)message;
  object result=null;
  if(call.MethodName=="GetType") { result=typeof(KCS_Interface_ODAHost); }
  else if(call.MethodName=="Get_Point") { Points++; if(!Cancel) result=new kcs_common.clsSYS_TYPE.cSTR_Point(1000,2000); }
  else if(call.MethodName=="Draw") {
   Draws++; var drawing=(kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)call.Args[0];
   Objects=drawing.Count;
   if(Objects==0) return new ReturnMessage(new Exception("Empty drawing"),call);
   foreach(var item in drawing) if(item.is_NotForCAD) return new ReturnMessage(new Exception("Preview item sent"),call);
  }
  else if(call.MethodName=="KCS_Show_Window") {
   Windows++; result=((Delegate)call.Args[0]).DynamicInvoke();
  }
  else return new ReturnMessage(new Exception("Unexpected host call "+call.MethodName),call);
  return new ReturnMessage(result,null,0,call.LogicalCallContext,call);
 }
}
'@
[Windows.Application]::ResourceAssembly=[kcs_sfde_core.clsFunc_SFDe].Assembly
[Windows.Application]::new()|Out-Null
$hostProxy=[CompatHost]::new()
[kcs_drawingvisual.KCS_ODA_Service]::Object=[kcs_drawingvisual.KCS_ODA_Service]::new($hostProxy.Host,$null,$null)
[kcs_sfde_common_oda.clsFunc]::Fake_Draw()
if($hostProxy.Draws -ne 1 -or $hostProxy.Objects -le 0 -or $hostProxy.Points -ne 1){throw 'Sample draw failed'}
Write-Output ('PASS plain draw, '+$hostProxy.Objects+' CAD objects')
[kcs_sfde_common_oda.clsFunc]::Fake_Draw_Split()
if($hostProxy.Draws -ne 2 -or $hostProxy.Points -ne 2){throw 'Split draw failed'}
Write-Output ('PASS split draw, '+$hostProxy.Objects+' CAD objects')
$hostProxy.Cancel=$true
[kcs_sfde_common_oda.clsFunc]::Fake_Draw()
[kcs_sfde_common_oda.clsFunc]::Fake_Draw_Split()
if($hostProxy.Draws -ne 2 -or $hostProxy.Points -ne 4){throw 'Cancel submitted a drawing'}
Write-Output 'PASS cancelled point selection for both sample commands'
[kcs_drawingvisual.KCS_ODA_Service]::Object=$null
foreach($method in @('Show_Form_Design','Fake_Draw','Fake_Draw_Split')){
 $failed=$false
 try {[kcs_sfde_common_oda.clsFunc].GetMethod($method).Invoke($null,$null)} catch {$failed=$true}
 if(-not $failed){throw 'Missing host accepted'}
}
Write-Output 'PASS all three entry points reject missing host'
