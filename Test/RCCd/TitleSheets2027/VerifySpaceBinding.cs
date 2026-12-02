using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rccd_app;
using kcs_rccd_core;
using kcs_rcb_core;
using Config = rccd_common.clsSYS_VAR.STR_DRAW_CONFIG;
using Point = kcs_common.clsSYS_TYPE.cSTR_Point;
class VerifySpaceBinding {
 static int checks;
 static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
 static void Check(bool ok,string message) { if(!ok) throw new Exception(message); checks++; Console.WriteLine("PASS " + message); }
 static object Get(object host,string field) { return host.GetType().GetField(field,F).GetValue(host); }
 static void Set(object host,string field,object value) { host.GetType().GetField(field,F).SetValue(host,value); }
 static object Call(object host,string method,params object[] args) {
  var info=host.GetType().GetMethod(method,F); var input=info.GetParameters().Select((p,i)=>i<args.Length?args[i]:Type.Missing).ToArray(); return info.Invoke(host,input);
 }
 static T Copy<T>(T value) { return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value)); }
 static TextBox Box(FrameworkElement view,string name) { return (TextBox)view.FindName(name); }
 static T Wait<T>(Task<T> work) {
  var frame=new DispatcherFrame(); var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)}; var deadline=DateTime.UtcNow.AddSeconds(60);
  timer.Tick+=(s,e)=>{if(work.IsCompleted||DateTime.UtcNow>deadline)frame.Continue=false;};
  timer.Start(); if(!work.IsCompleted)Dispatcher.PushFrame(frame); timer.Stop();
  if(!work.IsCompleted)throw new Exception("Timeout"); return work.GetAwaiter().GetResult();
 }
 static void VerifyConfig(Config config,cSTR_RCB_TitleBlockData title,string context) {
  var size=clsRCB_TitleBlockLayout.Get_Drawing_Space(title,null,config.Scale_Ele);
  Check(config.Draw_Size_X==Convert.ToInt32(size.B)&&config.Draw_Size_Y==Convert.ToInt32(size.H),context+" Lx/Ly match title region");
 }
 static void VerifyView(vDrawSettings view,cSTR_RCB_TitleBlockData title,string context) {
  var size=clsRCB_TitleBlockLayout.Get_Drawing_Space(title,null,40);
  Check(Box(view,"txtFrameWidth").Text==Convert.ToInt32(size.B).ToString()&&Box(view,"txtFrameHeight").Text==Convert.ToInt32(size.H).ToString(),context+" shows synchronized Lx/Ly");
  Check(Box(view,"txtFrameWidth").IsReadOnly&&Box(view,"txtFrameHeight").IsReadOnly,context+" locks both fields");
 }
 static bool? Finish(vDrawSettings view,Action change,string button) {
  Exception failure=null; view.Opacity=0; view.ShowInTaskbar=false; view.ShowActivated=false;
  view.Loaded+=(s,e)=>{try{change(); ((Button)view.FindName(button)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}catch(Exception ex){failure=ex;view.Close();}};
  var result=view.ShowDialog(); if(failure!=null)throw failure; return result;
 }
 [STAThread]static int Main(string[] args) {
  try{Run(args[0]);Console.WriteLine("CHECKS "+checks);return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
 static void Run(string root) {
  new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new MainWindow();
  var files=new clsRccdProjectFile(); var service=new clsRccdDrawSettings(); cRccdProjectData project=null;
  var fixture=Path.Combine(root,"Columns.rccd26");
  Check(files.Load_Project(fixture,ref project),"Load older title fixture with stale dimensions");
  VerifyConfig(project.drawing_config,project.title_block,"Core load");
  var raw=JObject.Parse(File.ReadAllText(fixture));
  Check((int)raw["drawing_config"]["Draw_Size_X"]==12500,"Loading leaves original fixture untouched");
  var input=clsRccdDrawSettings.Create_Default_Config(); input.Draw_Size_X=12345;input.Draw_Size_Y=6789;
  var manual=input;
  Check(service.Convert_Title_Space_To_Draw_Config(null,ref manual)&&JsonConvert.SerializeObject(manual)==JsonConvert.SerializeObject(input),"No title preserves manual settings");
  var invalid=Copy(project.title_block);invalid.FrameScale=0;var unchanged=input;
  Check(!service.Convert_Title_Space_To_Draw_Config(invalid,ref unchanged)&&service.msg_error.Count>0&&JsonConvert.SerializeObject(unchanged)==JsonConvert.SerializeObject(input),"Invalid scale rejects without partial config change");
  var huge=Copy(project.title_block);huge.FrameScale=int.MaxValue;
  Check(!service.Convert_Title_Space_To_Draw_Config(huge,ref unchanged)&&unchanged.Draw_Size_X==input.Draw_Size_X&&unchanged.Draw_Size_Y==input.Draw_Size_Y,"Out-of-range size rejects both fields atomically");
  Check(service.Convert_Title_Space_To_Draw_Config(project.title_block,ref unchanged)&&service.msg_error.Count==0,"Next conversion clears old errors");
  Check(unchanged.Scale_Ele==input.Scale_Ele&&unchanged.Draw_Method==input.Draw_Method,"Conversion preserves elevation scale and draw mode");
  var noTitleView=new vDrawSettings(input);
  Check(!Box(noTitleView,"txtFrameWidth").IsReadOnly&&!Box(noTitleView,"txtFrameHeight").IsReadOnly,"No title allows manual editing");
  Check(Finish(noTitleView,()=>{Box(noTitleView,"txtFrameWidth").Text="13500";Box(noTitleView,"txtFrameHeight").Text="7200";},"btnAccept")==true,"Accept manual dimensions");
  Check(noTitleView.Result_Config.Draw_Size_X==13500&&noTitleView.Result_Config.Draw_Size_Y==7200,"Manual dimensions persist in result");
  var locked=new vDrawSettings(input,1,project.title_block); VerifyView(locked,project.title_block,"Settings with title");
  Check(Finish(locked,()=>{Box(locked,"txtFrameWidth").Text="1";Box(locked,"txtFrameHeight").Text="2";Box(locked,"txtBeamHeight").Text="650";},"btnAccept")==true,"Accept other settings with title");
  VerifyConfig(locked.Result_Config,project.title_block,"Accept ignores tampered read-only text");
  Check(locked.Result_Config.Beam_Height==650,"Other drawing settings remain editable");
  var cancel=new vDrawSettings(input,1,project.title_block);
  Check(Finish(cancel,()=>Box(cancel,"txtBeamHeight").Text="750","btnCancel")==false&&input.Draw_Size_X==12345,"Cancel leaves caller config unchanged");
  var stale=Copy(project);stale.drawing_config=input;var saved=Path.Combine(root,"SpaceBinding-Saved.rccd26");
  Check(files.Save_Project(saved,stale),"Save title with stale settings");
  var savedJson=JObject.Parse(File.ReadAllText(saved));var savedConfig=savedJson["drawing_config"].ToObject<Config>();
  VerifyConfig(savedConfig,stale.title_block,"Serialized file");
  Check(stale.drawing_config.Draw_Size_X==12345&&stale.drawing_config.Draw_Size_Y==6789,"Save normalization does not mutate caller model");
  cRccdProjectData loaded=null;Check(files.Load_Project(saved,ref loaded),"Reopen synchronized file");VerifyConfig(loaded.drawing_config,loaded.title_block,"Reopened file");
  Check(loaded.title_block.EmbeddedDwg.SequenceEqual(stale.title_block.EmbeddedDwg)&&loaded.title_block.SourceDrawingJson==stale.title_block.SourceDrawingJson,"Native title source survives save/reopen");
  var bad=Copy(stale);bad.title_block.FrameScale=0;var before=File.ReadAllBytes(saved);
  Check(!files.Save_Project(saved,bad)&&before.SequenceEqual(File.ReadAllBytes(saved)),"Failed save preserves existing file");
  var manualProject=Copy(project);manualProject.title_block=null;manualProject.drawing_config=input;
  var manualFile=Path.Combine(root,"SpaceBinding-Manual.rccd26");
  Check(files.Save_Project(manualFile,manualProject)&&files.Load_Project(manualFile,ref loaded)&&loaded.drawing_config.Draw_Size_X==12345&&loaded.drawing_config.Draw_Size_Y==6789,"No-title save/reopen preserves manual dimensions");
  Check((bool)Call(ui,"Open_Project_Ex_Load",fixture),"MainWindow opens fixture");VerifyConfig((Config)Get(ui,"project_draw_config"),project.title_block,"MainWindow load");
  Exception dialogError=null;
  ui.Dispatcher.BeginInvoke(new Action(()=>{
   var dialog=System.Windows.Application.Current.Windows.OfType<vDrawSettings>().First();dialog.Opacity=0;
   try{VerifyView(dialog,project.title_block,"Actual settings menu");}catch(Exception ex){dialogError=ex;}
   dialog.Close();
  }));
  Call(ui,"Edit_Draw_Settings",null,null);if(dialogError!=null)throw dialogError;
  var changed=Copy(project.title_block);changed.FrameScale=35;changed.Config.scale_for_plan=1.2m;
  Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",changed)),"Apply changed title scale and plan factor");VerifyConfig((Config)Get(ui,"project_draw_config"),changed,"MainWindow after scale change");
  Check((string)Get(ui,"drawing_snapshot")== (string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"),"Render cache snapshot matches synchronized model");
  changed=Copy(changed);var region=changed.Config.drawing_space;region.X2-=20m;region.Y2-=10m;
  changed.DrawingSpaceContour=new System.Collections.Generic.List<Point>{new Point(region.X1,region.Y1),new Point(region.X2,region.Y1),new Point(region.X2,region.Y2),new Point(region.X1,region.Y2)};
  Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",changed)),"Apply changed drawing region");VerifyConfig((Config)Get(ui,"project_draw_config"),changed,"MainWindow after region change");
  var current=Get(ui,"project_title");var cache=Get(ui,"drawing_output");var accepted=(Config)Get(ui,"project_draw_config");
  var rejected=Copy(changed);rejected.FrameScale=0;
  Check(!Wait((Task<bool>)Call(ui,"Apply_Title_Block",rejected))&&ReferenceEquals(current,Get(ui,"project_title"))&&ReferenceEquals(cache,Get(ui,"drawing_output"))&&JsonConvert.SerializeObject(accepted)==JsonConvert.SerializeObject(Get(ui,"project_draw_config")),"Rejected title preserves title, dimensions and render cache");
  Set(ui,"is_drawing_mode",true);Call(ui,"Change_Drawing_Mode_Ex_Update_View");
  Check(Wait((Task<bool>)Call(ui,"Apply_Title_Fields","TEN MOI","KC-",1)),"Quick title edit still works");
  VerifyConfig((Config)Get(ui,"project_draw_config"),(cSTR_RCB_TitleBlockData)Get(ui,"project_title"),"Quick edit keeps synchronized dimensions");
  Check((string)Get(ui,"drawing_snapshot")== (string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"),"Quick edit keeps fast-update cache valid");
  Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",(object)null)),"Remove title");
  var removedView=new vDrawSettings((Config)Get(ui,"project_draw_config"),1,(cSTR_RCB_TitleBlockData)Get(ui,"project_title"));
  Check(!Box(removedView,"txtFrameWidth").IsReadOnly&&!Box(removedView,"txtFrameHeight").IsReadOnly,"Removing title restores manual editing");removedView.Close();ui.Close();
 }
}

