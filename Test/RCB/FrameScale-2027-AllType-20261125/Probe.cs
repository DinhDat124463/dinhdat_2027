using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rcb_core;

public static class Probe {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string bin=@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug";
 [STAThread] static int Main(string[] args) {
   AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var n=new AssemblyName(e.Name).Name;foreach(var ext in new[]{".dll",".exe"}) {var path=Path.Combine(bin,n+ext);if(File.Exists(path))return Assembly.LoadFrom(path);}return null;};
   try {Run();return 0;}catch(Exception e){File.WriteAllText(Path.Combine(root,"probe-error.txt"),e.ToString());return 1;}
 }
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var line=Console.ReadLine();
   JObject r;using(var jr=new JsonTextReader(new StringReader(line)){FloatParseHandling=FloatParseHandling.Decimal})r=JObject.Load(jr);
   CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo((string)r["Culture"]);CultureInfo.CurrentUICulture=CultureInfo.CurrentCulture;
   kcs_common.clsKCS_Config.KCS_Config_Set_from_String((string)r["CommonConfig"]);
   var settings=r["Settings"].ToObject<kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings>();kcs_rcb_core.clsSYS_VAR.SYS_Config_Settings=settings;
   kcs_common.clsSYS_VAR.SYS_CAD_TextWF=(decimal)(double)r["TextWidth"];
   kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius=(int)(decimal)r["BendingRadius"];kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset=(int)(decimal)r["BarOffset"];kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght=(int)(decimal)r["SectionSymbolLength"];
   kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan=(int)r["PlanScale"]; kcs_common.clsSYS_TYPE.SYS_DrawScale=(int)r["DrawScale"];
   var f=r["Floor"].ToObject<kcs_rcb_core.clsSYS_VAR.cSTR_Floor>();
   Snapshot("child",new clsRCB_PreviewCache(),settings,f);
   Console.WriteLine("{\"SourceKey\":\"diagnostic\",\"Errors\":[\"diagnostic\"]}");
 }
 public static void Snapshot(string tag,clsRCB_PreviewCache cache,kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings s,kcs_rcb_core.clsSYS_VAR.cSTR_Floor f){
    string note=clsRBS_NoteSettingsStore.GetFilePath();
    var x=new {env=typeof(clsRCB_PreviewCache).GetMethod("Try_Render_Ex_Get_Environment_Key",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(cache,null),source=cache.Get_Source_Key(f,new List<string>()),settings=s,common=clsRCB_PreviewCache.Get_Common_Config_Key(),width=kcs_common.clsSYS_VAR.SYS_CAD_TextWF,bend=kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius,offset=kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset,length=kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght,plan=kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan,draw=kcs_common.clsSYS_TYPE.SYS_DrawScale,culture=CultureInfo.CurrentCulture.Name,note,exists=File.Exists(note),floor=f};
    File.WriteAllText(Path.Combine(root,tag+"-env.json"),JsonConvert.SerializeObject(x,Formatting.Indented));
 }
}