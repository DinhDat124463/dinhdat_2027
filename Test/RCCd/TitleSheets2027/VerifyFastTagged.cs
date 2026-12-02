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
class VerifyFastTagged {
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static int checks;
 static System.Windows.Interop.HwndSource keySource;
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
  if(condition())return;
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
 static byte[] Pixels(kcs_drawingvisual.ctrDrawingVisual view){
  var bitmap=new RenderTargetBitmap(900,600,96,96,PixelFormats.Pbgra32);
  bitmap.Render(view.SYS_DrawingVisual);var pixels=new byte[900*600*4];bitmap.CopyPixels(pixels,900*4,0);return pixels;
 }
 static void Enter(ucRccdDrawingTitleEditor panel,string name){
  Box(panel,name).RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,keySource,0,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
  Until(()=>!panel.IsApplying);
 }
 static void Run(string root){
  var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  keySource=new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("RCCd Enter test"){WindowStyle=unchecked((int)0x80000000),Width=1,Height=1});
  var ui=new MainWindow();
  Check((bool)Call(ui,"Open_Project_Ex_Load",Path.Combine(root,"Columns.rccd26")),"Open fixture");
  var tagged=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(root,"fixtures","Hai-to-tu-dien.rcb26")))["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
  tagged.FrameScale=25;tagged.DrawingName="CHI TIẾT CỘT";tagged.DrawingNumberPrefix="KC-";tagged.DrawingStartNumber=1;
  Set(ui,"project_title",tagged);
  var originalSource=tagged.SourceDrawingJson;var originalDwg=tagged.EmbeddedDwg;
  Set(ui,"is_drawing_mode",true);Call(ui,"Change_Drawing_Mode_Ex_Update_View");
  var view=(kcs_drawingvisual.ctrDrawingVisual)ui.FindName("drawingOutput");
  view.Measure(new Size(900,600));view.Arrange(new Rect(0,0,900,600));view.UpdateLayout();
  var buildWatch=System.Diagnostics.Stopwatch.StartNew();
  Check((bool)Call(ui,"Refresh_Drawing_Output",true),"Build dossier");
  buildWatch.Stop();Console.WriteLine("Full dossier rebuild milliseconds "+buildWatch.ElapsedMilliseconds);
  var sheet=Sheets(ui)[0];view.Zoom_Window(0,0,sheet.Width,sheet.Height,30);
  var panel=(ucRccdDrawingTitleEditor)ui.FindName("drawingTitleEditor");
  var before=Pixels(view);var oldVisual=view.SYS_DrawingVisual.Drawing;
  var transform=view.SYS_Viewport.GetTransform().Value;
  Check(before.Any(value=>value!=0),"Viewport has rendered pixels before edit");
  var oldSheets=Sheets(ui).ToList();
  var oldContents=oldSheets.Select(s=>s.Contents).ToList();
  var oldOutput=Field(ui,"drawing_output");
  var oldObjects=(D.KCS_DrawingObjectData)oldOutput.GetType().GetField("HorizontalObjects").GetValue(oldOutput);
  var unchangedDetail=oldObjects.Last();
  Box(panel,"txtDrawingName").Text="CHI TIẾT";
  var editWatch=System.Diagnostics.Stopwatch.StartNew();
  Enter(panel,"txtDrawingName");editWatch.Stop();
  Console.WriteLine("Title update milliseconds "+editWatch.ElapsedMilliseconds);
  Check(Sheets(ui).Select((s,i)=>ReferenceEquals(s.Contents,oldContents[i])).All(x=>x),"Title edit reuses every native detail group");
  var newOutput=Field(ui,"drawing_output");
  var newObjects=(D.KCS_DrawingObjectData)newOutput.GetType().GetField("HorizontalObjects").GetValue(newOutput);
  Check(ReferenceEquals(unchangedDetail,newObjects.Last()),"Title edit reuses positioned detail primitives");
  Check(Title(ui).DrawingName=="CHI TIẾT","Enter commits new title");
  Check(!ReferenceEquals(oldVisual,view.SYS_DrawingVisual.Drawing),"Enter creates new rendered drawing");
  var named=Pixels(view);
  Check(!before.SequenceEqual(named),"Displayed pixels update after Enter without zoom");
  Check(transform==view.SYS_Viewport.GetTransform().Value,"Title update preserves viewport zoom and pan");
  Box(panel,"txtDrawingStartNumber").Text="3";
  Enter(panel,"txtDrawingStartNumber");
  var numbered=Pixels(view);
  Check(Title(ui).DrawingStartNumber==3 && !named.SequenceEqual(numbered),"Number updates rendered pixels immediately");
  Check(transform==view.SYS_Viewport.GetTransform().Value,"Number update preserves viewport");
  Box(panel,"txtDrawingNumberPrefix").Text="MC-";
  var prefix=Box(panel,"txtDrawingNumberPrefix");var next=Box(panel,"txtDrawingName");
  prefix.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice,0,prefix,next){RoutedEvent=Keyboard.LostKeyboardFocusEvent});
  Until(()=>!panel.IsApplying);
  Check(Title(ui).DrawingNumberPrefix=="MC-" && !numbered.SequenceEqual(Pixels(view)),"Leaving prefix field redraws immediately");
  Check(transform==view.SYS_Viewport.GetTransform().Value,"Focus loss redraw preserves viewport");
  var cache=Field(ui,"drawing_output");
  var cacheType=cache.GetType();
  var pages=(List<D.KCS_DrawingObjectData>)cacheType.GetField("Pages").GetValue(cache);
  var vertical=(D.KCS_DrawingObjectData)ui.GetType().GetMethod("Arrange_Dossier",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{cache,0d,0d,true});
  cacheType.GetField("VerticalObjects").SetValue(cache,vertical);
  var verticalDetail=vertical.Last();
  var nativeDetails=Sheets(ui).Select(s=>s.Contents).ToList();
  Box(panel,"txtDrawingName").Text="CHI TIẾT CỘT VÀ VÁCH CÔNG TRÌNH NHÀ Ở DÂN DỤNG";
  var multiWatch=System.Diagnostics.Stopwatch.StartNew();Enter(panel,"txtDrawingName");multiWatch.Stop();
  Console.WriteLine("Multiline title update milliseconds "+multiWatch.ElapsedMilliseconds);
  Check(Title(ui).DrawingName.StartsWith("CHI TIẾT CỘT VÀ VÁCH"),"Multiline title accepted");
  var updated=Field(ui,"drawing_output");
  var positionedVertical=(D.KCS_DrawingObjectData)cacheType.GetField("VerticalObjects").GetValue(updated);
  Check(ReferenceEquals(verticalDetail,positionedVertical.Last()),"Cached vertical arrangement reuses positioned details");
  Check(Sheets(ui).Select((s,i)=>ReferenceEquals(s.Contents,nativeDetails[i])).All(v=>v),"Multiline edit preserves native details on all sheets");
  var project=Newtonsoft.Json.JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"));
  var service=new clsRccdDrawingService();
  var expectedPages=service.Build_Drawing_Pages(project);
  Check(expectedPages!=null,"Build independent expected layout");
  var expectedHorizontal=cRccdTitleSheet.Arrange_Preview(service.TitleSheets,expectedPages,false);
  var expectedVertical=cRccdTitleSheet.Arrange_Preview(service.TitleSheets,expectedPages,true);
  Func<D.KCS_DrawingObjectData,string[]> captions=data=>data.OfType<D.cSTR_DrawingText>().Select(t=>t.text_string+"@"+t.insertPoint.X.ToString("G29")+","+t.insertPoint.Y.ToString("G29")).ToArray();
  var positionedHorizontal=(D.KCS_DrawingObjectData)cacheType.GetField("HorizontalObjects").GetValue(updated);
  Check(captions(positionedHorizontal).SequenceEqual(captions(expectedHorizontal)),"Updated horizontal captions and positions equal full rebuild");
  var av=captions(positionedVertical);var ev=captions(expectedVertical);
  for(int q=0;q<Math.Min(av.Length,ev.Length);q++)if(av[q]!=ev[q]){Console.WriteLine("Vertical delta actual "+av[q]+" expected "+ev[q]);break;}
  Check(av.SequenceEqual(ev),"Updated vertical captions and positions equal full rebuild");
  var timings=new List<long>();
  for(int i=0;i<8;i++){
   Box(panel,"txtDrawingName").Text="CHI TIẾT "+(i%2==0?"CỘT":"VÁCH");
   Box(panel,"txtDrawingStartNumber").Text=(i+1).ToString();
   var edit=System.Diagnostics.Stopwatch.StartNew();Enter(panel,"txtDrawingName");edit.Stop();timings.Add(edit.ElapsedMilliseconds);
  }
  timings.Sort();Console.WriteLine("Warm ATT edits ms min="+timings.First()+" median="+timings[4]+" max="+timings.Last());
  var typed=(D.KCS_DrawingObjectData)cacheType.GetField("HorizontalObjects").GetValue(Field(ui,"drawing_output"));
  Check(typed.OfType<D.cSTR_DrawingText>().All(t=>t.GetType()!=typeof(D.cSTR_DrawingText)),"Screen text uses immutable measured snapshots");
  Check(Sheets(ui).SelectMany(s=>s.Fields).All(t=>t.GetType()==typeof(D.cSTR_DrawingText)),"Export fields retain native drawing types");
  Check(Title(ui).UseDrawingTags && Title(ui).SourceDrawingJson==originalSource && Title(ui).EmbeddedDwg.SequenceEqual(originalDwg),"ATT edits preserve full source DWG and source geometry");
  var originalLabels=expectedHorizontal.OfType<D.cSTR_DrawingText>().ToList();
  var cachedLabels=positionedHorizontal.OfType<D.cSTR_DrawingText>().ToList();
  Check(originalLabels.Zip(cachedLabels,(a,b)=>a.width_factor==b.width_factor && a.height==b.height && a.rotate==b.rotate && a.hAlign==b.hAlign && a.vAlign==b.vAlign).All(x=>x),"ATT text styles match full renderer");
  for(int q=0;q<originalLabels.Count;q++){
   var x=originalLabels[q].Get_Bounds();var y=cachedLabels[q].Get_Bounds();
   bool same=x.IsEmpty && y.IsEmpty || (!x.IsEmpty && !y.IsEmpty && Math.Abs(x.X-y.X)<.000001 && Math.Abs(x.Y-y.Y)<.000001 && Math.Abs(x.Width-y.Width)<.000001 && Math.Abs(x.Height-y.Height)<.000001);
   if(!same){Console.WriteLine("Bound mismatch "+originalLabels[q].text_string+" at "+originalLabels[q].insertPoint.X+","+originalLabels[q].insertPoint.Y+" source="+x+" cached="+y);Check(false,"Text bounds mismatch");}
  }
  Check(true,"Measured snapshots match original text bounds");
 }
}
