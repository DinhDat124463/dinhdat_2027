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
using vRCB_SplitSettings = kcs_rcb_app.vRCB_SplitSettings;
class CheckMain {
 [STAThread] static int Main(string[] args) {
   var bin=args[0];
   AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var n=new AssemblyName(e.Name).Name;foreach(var ext in new[]{".dll",".exe"}){var p=Path.Combine(bin,n+ext);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
   try {Assembly.LoadFrom(Path.Combine(bin,"kcs_common_wpf.dll")); Assembly.LoadFrom(Path.Combine(bin,"kcs_rcb_app.exe"));Run(args);return 0;}catch(Exception e){Console.WriteLine(e.ToString());return 1;}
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
     var field=(ComboBox)view.FindName("cbbFrameScale");
     Check((field.Text=="1:30" || field.Text=="30"),"WPF split-settings window reads stored 1:30");
     view.Loaded+=(s,e)=>view.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{field.Text="1:25";view.GetType().GetMethod("btnSave_Click",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,new object[]{view,new RoutedEventArgs()});}));
     Check(view.ShowDialog()==true && view.Result.Scale==25 && view.Result.B==settings.SplitDrawing.B && view.Result.H==settings.SplitDrawing.H,"WPF accepts 1:25 and preserves B/H");
     var f=model.Floors.First();var b=f.Beams.First(i=>i.Name=="D1");b.Model.DrawingScaleOverride=null;b.Model.SectionDrawingScaleOverride=null;
     var single=new kcs_rcb_core.clsSYS_VAR.cSTR_Floor{id=f.id,Name=f.Name,Level=f.Level};single.Beams.Add(b);
     var cache=new clsRCB_PreviewCache();kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData drawing=null;
     bool ready=cache.Try_Render(single,ref drawing,ref messages);
     Check(ready,"render with Main's actual preview cache "+String.Join(" ",messages));
     var dims=drawing.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingDIM>().Where(v=>v.layer==kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.DIM).ToList();
     Check(dims.Count>0 && dims.All(v=>v.dim_scale==30),"Main preview contains "+dims.Count+" DIM at inherited 1:30 (project preferences 25 and 40)");
     Check(!b.Model.DrawingScaleOverride.HasValue && !b.Model.SectionDrawingScaleOverride.HasValue,"original AllType view scales still inherited");

     kcs_rcb_core.clsSYS_VAR.cSTR_Project template=null;
     string templateFile=@"D:\dinhdat_2027\Test\RCB\KSD2027-KhungTen-20261125\Tu-dien-ten-so-034516\Hai-to-tu-dien.rcb26";
     Check(clsRCB_ProjectStore.Try_Load(templateFile,ref template,ref messages),"load embedded DWG title block");
     var title=template.TitleBlock; title.FrameScale=35;
     model.Floors.Clear(); model.Floors.Add(single); model.SelectedFloorId=single.id;model.SelectedBeamId=b.id; model.TitleBlock=title;
     var space=clsRCB_TitleBlockLayout.Get_Drawing_Space(title,settings.SplitDrawing,settings.DrawScale);
     decimal wantedWidth=title.Config.drawing_space.Get_Dx()*35*title.Config.scale_for_plan;
     Check(space.Scale==35 && Math.Abs(space.B-wantedWidth)<0.00001m && settings.SplitDrawing.Scale==30,"template 1:35 takes priority over the 1:30 manual setting");
     var titleView=new vRCB_SplitSettings(settings.SplitDrawing,25,title){ShowInTaskbar=false,ShowActivated=false,Opacity=0,WindowStartupLocation=WindowStartupLocation.Manual,Left=-4000,Top=-4000};
     var titleField=(ComboBox)titleView.FindName("cbbFrameScale");
     Check(titleField.Text=="35" || titleField.Text=="1:35","title pop-up displays project 1:35");
     titleView.Loaded+=(s,e)=>titleView.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{titleField.Text="1:25";titleView.GetType().GetMethod("btnSave_Click",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(titleView,new object[]{titleView,new RoutedEventArgs()});}));
     Check(titleView.ShowDialog()==true && titleView.ResultTitleBlock.FrameScale==25 && title.FrameScale==35,"the pop-up changes its draft to 1:25 without changing the source title");
     var prepare=typeof(kcs_rcb_app.clsRCB_Project).GetMethod("Try_Prepare_Project_Previews",BindingFlags.Static|BindingFlags.NonPublic);
     var titledCache=new clsRCB_PreviewCache();
     var ok=(bool)prepare.Invoke(null,new object[]{model,model.SectionNoteSettings,titledCache,messages,null,true});
     Check(ok,"prepare D1 from AllType with a project title: "+String.Join(" / ",messages));
     kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData titledDrawing=null;
     Check(titledCache.Try_Render(single,ref titledDrawing,ref messages),"compose Main original in the title project");
     var originalDims=titledDrawing.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingDIM>().Where(v=>v.layer==kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.DIM).ToList();
     Check(originalDims.Count>0 && originalDims.All(v=>v.dim_scale==35) && !b.Model.DrawingScaleOverride.HasValue && !b.Model.SectionDrawingScaleOverride.HasValue,"all original DIM inherit the imported title 1:35; both model overrides are unset");
     var key=titledCache.Get_Source_Key(single,messages);

     using(var worker=new kcs_rcb_app.clsRCB_PreviewWorker(Path.Combine(args[0],"kcs_rcb_app.exe"))){
       var fromWorker=worker.Render_Async(single,key,35).GetAwaiter().GetResult();
       Check(fromWorker!=null && fromWorker.msg_error.Count==0 && fromWorker.SourceKey==key,"the real Main background worker accepts the same title scale and cache key: "+(fromWorker==null?"empty":String.Join(" / ",fromWorker.msg_error)));
       var wd=fromWorker.Drawing.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingDIM>().Where(v=>v.layer==kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.DIM).ToList();
       Check(wd.Count==originalDims.Count && wd.All(v=>v.dim_scale==35),"Main worker and local preview agree on 1:35");
     }
     var save=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"AllType-D1-khung-35-"+DateTime.Now.ToString("HHmmssfff")+".rcb26");
     Check(kcs_rcb_app.clsRCB_Project.Try_Save(model,save,ref messages,null,titledCache,true),"save titled test copy: "+String.Join(" / ",messages));
     kcs_rcb_core.clsSYS_VAR.cSTR_Project read=null;
     Check(clsRCB_ProjectStore.Try_Load(save,ref read,ref messages) && read.TitleBlock.FrameScale==35 && read.RenderSettings.SplitDrawing.Scale==35 && !read.Floors[0].Beams[0].Model.DrawingScaleOverride.HasValue,"saved project retains the title denominator and inherited model override");
     var load=Assembly.LoadFrom(Path.Combine(args[0],"kcs_rcb_oda_2026.dll")).GetType("kcs_rcb_oda_2026.Services.clsRCB_Import").GetMethod("Try_Load");
     object[] ca={save,null,null,null,null,null,null,messages};
     Check((bool)load.Invoke(null,ca),"open the same title project in the CAD adapter");
     var cadSettings=(kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings)ca[4];
     Check(cadSettings.SplitDrawing.Scale==35 && Math.Abs(cadSettings.SplitDrawing.B-wantedWidth)<0.00001m && settings.SplitDrawing.Scale==30,"CAD reconstructs template width and 1:35; the application's manual 1:30 setting is unchanged");
   }finally{app.Shutdown();}
 }
}