using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using kcs_rccd_app;
using kcs_rccd_core;
using kcs_rcb_core;
using D=kcs_drawingvisual.clsSYS_TYPE;
class VerifyTitle {
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static int checks;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message); checks++; Console.WriteLine("PASS "+message);}
 static object Field(object host,string name){return host.GetType().GetField(name,F).GetValue(host);}
 static void Set(object host,string name,object value){host.GetType().GetField(name,F).SetValue(host,value);}
 static object Call(object host,string name,params object[] args){var method=host.GetType().GetMethod(name,F);var inputs=method.GetParameters().Select((p,i)=>i<args.Length?args[i]:Type.Missing).ToArray();return method.Invoke(host,inputs);}
 static T Wait<T>(Task<T> task){
  var frame=new DispatcherFrame();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
  var limit=DateTime.UtcNow.AddSeconds(60);
  timer.Tick+=(s,e)=>{if(task.IsCompleted||DateTime.UtcNow>limit)frame.Continue=false;};
  timer.Start(); if(!task.IsCompleted)Dispatcher.PushFrame(frame);timer.Stop();
  if(!task.IsCompleted)throw new Exception("Timeout");
  return task.GetAwaiter().GetResult();
 }
 static void Until(Func<bool> condition){
  var done=new TaskCompletionSource<bool>();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
  timer.Tick+=(s,e)=>{if(condition()){timer.Stop();done.TrySetResult(true);}};
  timer.Start();Wait(done.Task);
 }
 static TextBox Box(FrameworkElement host,string name){return (TextBox)host.FindName(name);}
 static List<cRccdTitleSheet> Sheets(MainWindow ui){return (List<cRccdTitleSheet>)Field(ui,"drawing_output").GetType().GetField("Sheets").GetValue(Field(ui,"drawing_output"));}
 static cSTR_RCB_TitleBlockData Title(MainWindow ui){return (cSTR_RCB_TitleBlockData)Field(ui,"project_title");}
 [STAThread]static int Main(string[] args){
  try{Run(args[0]);Console.WriteLine("CHECKS "+checks);return 0;}
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{kcs_common_oda.ctrODA_Object.ShutdownOda();}
 }
 static void Run(string root){
  var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new MainWindow();
  var panel=(ucRccdDrawingTitleEditor)ui.FindName("drawingTitleEditor");
  Check(panel.Visibility==Visibility.Collapsed,"No template hides title panel");
  Check((bool)Call(ui,"Open_Project_Ex_Load",Path.Combine(root,"Columns.rccd26")),"Open project fixture");
  Check(panel.Visibility==Visibility.Collapsed,"Preview mode hides title panel");
  Set(ui,"is_drawing_mode",true);Call(ui,"Change_Drawing_Mode_Ex_Update_View");
  Check(panel.Visibility==Visibility.Visible,"Dossier with title template shows panel");
  Check(Box(panel,"txtDrawingName").Text==Title(ui).DrawingName,"Load project fills title fields");
  Box(panel,"txtDrawingName").Text="CHI TIẾT VÁCH";
  Box(panel,"txtDrawingNumberPrefix").Text="VC-";
  Box(panel,"txtDrawingStartNumber").Text="15";
  Check(((TextBlock)panel.FindName("lblNumberSequence")).Text=="VC-15, VC-16, VC-17…","Number sequence while typing");
  Check(Wait(panel.Commit_Changes()),"Commit title from dossier");
  Check(Title(ui).DrawingName=="CHI TIẾT VÁCH" && Title(ui).DrawingNumberPrefix=="VC-" && Title(ui).DrawingStartNumber==15,"Shared title model updated");
  var sheets=Sheets(ui);
  Check(sheets.Count>1 && sheets[0].Fields.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="VC-15") && sheets[1].Fields.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="VC-16"),"Dossier pages use continuous numbering");
  Check(sheets[0].Fields.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="CHI TIẾT VÁCH"),"Dossier uses edited drawing name");
  var accepted=Title(ui);var cache=Field(ui,"drawing_output");
  Box(panel,"txtDrawingStartNumber").Text="0";
  Check(!Wait(panel.Commit_Changes()) && ReferenceEquals(accepted,Title(ui)) && ReferenceEquals(cache,Field(ui,"drawing_output")),"Invalid number preserves title and dossier");
  using(var source=new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("RCCd field keys"){WindowStyle=unchecked((int)0x80000000),Width=1,Height=1})){
   var escape=new KeyEventArgs(Keyboard.PrimaryDevice,source,0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent};
   Box(panel,"txtDrawingStartNumber").RaiseEvent(escape);
  }
  Check(Box(panel,"txtDrawingStartNumber").Text=="15","Escape restores accepted fields");
  Call(ui,"Edit_Title_Block",null,null);
  var editor=(ucRccdTitleBlockEditor)((ContentControl)ui.FindName("titleEditorHost")).Content;
  Check(editor!=null && Box(editor,"txtDrawingName").Text=="CHI TIẾT VÁCH" && Box(editor,"txtDrawingStartNumber").Text=="15","Settings opens with dossier changes");
  Box(editor,"txtDrawingName").Text="CHI TIẾT CỘT";
  Box(editor,"txtDrawingNumberPrefix").Text="CT-";
  Box(editor,"txtDrawingStartNumber").Text="33";
  var applied=new TaskCompletionSource<bool>();
  editor.Applied+=(s,e)=>applied.TrySetResult(true);
  ((Button)editor.FindName("btnApply")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(Wait(applied.Task),"Apply changed settings");
  Check(Box(panel,"txtDrawingName").Text=="CHI TIẾT CỘT" && Box(panel,"txtDrawingNumberPrefix").Text=="CT-" && Box(panel,"txtDrawingStartNumber").Text=="33","Settings changes synchronize back to dossier panel");
  Check(Sheets(ui)[0].Fields.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="CT-33"),"Settings numbering updates dossier");
  Box(panel,"txtDrawingStartNumber").Text="2147483647";
  accepted=Title(ui);cache=Field(ui,"drawing_output");
  Check(!Wait(panel.Commit_Changes()) && ReferenceEquals(accepted,Title(ui)) && ReferenceEquals(cache,Field(ui,"drawing_output")),"Number overflow preserves accepted dossier");
  panel.Set_Title(Title(ui));
  var saved=Path.Combine(root,"TitleFields-"+Guid.NewGuid().ToString("N")+".rccd26");
  Set(ui,"project_file_path",saved);
  Box(panel,"txtDrawingName").Text="HỒ SƠ CỘT";
  var saveEvent=(ExecutedRoutedEventArgs)Activator.CreateInstance(typeof(ExecutedRoutedEventArgs), BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{ApplicationCommands.Save,null},null);
  saveEvent.RoutedEvent=CommandManager.ExecutedEvent;
  Call(ui,"Save_Project",null,saveEvent);
  Until(()=>File.Exists(saved) && !(bool)Field(ui,"is_saving_project"));
  var files=new clsRccdProjectFile();cRccdProjectData loaded=null;
  Check(files.Load_Project(saved,ref loaded) && loaded.title_block.DrawingName=="HỒ SƠ CỘT" && loaded.title_block.DrawingStartNumber==33,"Save commits latest field edit and persists title");
  Check((bool)Call(ui,"Open_Project_Ex_Load",saved) && Box(panel,"txtDrawingName").Text=="HỒ SƠ CỘT","Reopening restores panel");
  var output=Path.Combine(root,"TitleFields.dwg");var errors=new List<string>();
  var adapter=new kcs_rccd_oda_2026.clsRccdTitleDwg();
  Check(adapter.Export_Dwg(output,Title(ui),Sheets(ui),false,false,errors),"DWG export "+string.Join(" / ",errors));
  using(var db=new kcs_common_oda.ctrODA_Object()){
   Check(Wait(db.OpenFileAsync(output,false)),"Reopen exported DWG");
   var text=db.ExtractDrawingEntities().Select(t=>t.Text).ToList();
   Check(text.Contains("HỒ SƠ CỘT") && text.Contains("CT-33"),"Export uses synchronized title and number");
  }
  panel.Measure(new Size(240,600));panel.Arrange(new Rect(0,0,240,panel.DesiredSize.Height));panel.UpdateLayout();
  var bitmap=new RenderTargetBitmap(240,(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);
  bitmap.Render(panel);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
  using(var stream=File.Create(Path.Combine(root,"TitleFields.png")))png.Save(stream);
  Set(ui,"project_title",null);Call(ui,"Refresh_Title_Fields");
  Check(panel.Visibility==Visibility.Collapsed,"Removing template hides and clears fields");
 }
}
