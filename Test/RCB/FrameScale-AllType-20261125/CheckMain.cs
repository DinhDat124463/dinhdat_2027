using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using kcs_rcb_core;
using kcs_drawingvisual;
using vRCB_SplitSettings = RCB_2026.vRCB_SplitSettings;
class CheckMain {
 [STAThread] static int Main(string[] args) {
   var bin=args[0];
   AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var n=new AssemblyName(e.Name).Name;foreach(var ext in new[]{".dll",".exe"}){var p=Path.Combine(bin,n+ext);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
   try {Assembly.LoadFrom(Path.Combine(bin,"kcs_common_wpf.dll")); Assembly.LoadFrom(Path.Combine(bin,"RCB_2026.exe"));Run(args);return 0;}catch(Exception e){Console.WriteLine(e.ToString());return 1;}
 }
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] args) {
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   try {
     var messages=new List<string>();kcs_rcb_core.clsSYS_VAR.cSTR_Project model=null;
     Check(clsRCB_ProjectStore.Try_Load(args[1],ref model,ref messages),"read AllType project");
     var settings=model.RenderSettings;settings.Normalize();settings.SplitDrawing.Scale=30;settings.DrawScale=25;settings.SectionDrawScale=40;
     kcs_common.clsKCS_Config.KCS_Config_Set_from_String(model.CommonDrawingConfig);
     kcs_rcb_core.clsSYS_VAR.SYS_Config_Settings=settings;
     var view=new vRCB_SplitSettings(settings.SplitDrawing,25){ShowInTaskbar=false,ShowActivated=false,Opacity=0,WindowStartupLocation=WindowStartupLocation.Manual,Left=-4000,Top=-4000};
     var field=(TextBox)view.FindName("txtFrameScale");
     Check(field.Text=="30","WPF split-settings window reads stored 1:30");
     view.Loaded+=(s,e)=>view.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{field.Text="25";view.GetType().GetMethod("btnSave_Click",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,new object[]{view,new RoutedEventArgs()});}));
     Check(view.ShowDialog()==true && view.Result.Scale==25 && view.Result.B==settings.SplitDrawing.B && view.Result.H==settings.SplitDrawing.H,"WPF accepts 1:25 and preserves B/H");
     var f=model.Floors.First();var b=f.Beams.First(i=>i.Name=="D1");b.Model.DrawingScaleOverride=null;b.Model.SectionDrawingScaleOverride=null;
     var single=new kcs_rcb_core.clsSYS_VAR.cSTR_Floor{id=f.id,Name=f.Name,Level=f.Level};single.Beams.Add(b);
     var cache=new clsRCB_PreviewCache();kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData drawing=null;
     bool ready=cache.Try_Render(single,ref drawing,ref messages);
     Check(ready,"render with Main's actual preview cache "+String.Join(" ",messages));
     var dims=drawing.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingDIM>().Where(v=>v.layer==kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.DIM).ToList();
     Check(dims.Count>0 && dims.All(v=>v.dim_scale==30),"Main preview contains "+dims.Count+" DIM at inherited 1:30 (project preferences 25 and 40)");
     Check(!b.Model.DrawingScaleOverride.HasValue && !b.Model.SectionDrawingScaleOverride.HasValue,"original AllType view scales still inherited");
   }finally{app.Shutdown();}
 }
}