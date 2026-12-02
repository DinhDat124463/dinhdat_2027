using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using kcs_rccd_app;
using kcs_rccd_core;
using Application=System.Windows.Application;
public static class UiCheck{
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object Call(object o,string name,params object[] args){return o.GetType().GetMethod(name,flags).Invoke(o,args);}
 static T Get<T>(object o,string name){return (T)o.GetType().GetField(name,flags).GetValue(o);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static void Await(Task t){var end=DateTime.UtcNow.AddSeconds(20);while(!t.IsCompleted){Pump();if(DateTime.UtcNow>end)throw new Exception("UI operation timeout");System.Threading.Thread.Sleep(10);}t.GetAwaiter().GetResult();}
 public static void Run(string folder){
  Application.ResourceAssembly=typeof(MainWindow).Assembly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var w=new MainWindow{Width=1300,Height=1080,WindowState=WindowState.Normal,Left=-15000,Top=0,WindowStartupLocation=WindowStartupLocation.Manual,ShowInTaskbar=false,ShowActivated=false};
  try{
   w.Show();Pump();
   var p=JsonConvert.DeserializeObject<cRccdProjectData>(File.ReadAllText(@"D:\dinhdat_2027\Test\RCCd\LapStoryInterval\interval.rccd26"));
   p.columns=p.columns.Take(1).ToList();var cfg=p.drawing_config;cfg.Draw_Method=1;cfg.Is_Auto_Group=false;cfg.Scale_Ele=40;p.drawing_config=cfg;
   var service=new clsRccdProjectFile();string project=Path.Combine(folder,"visual-check.rccd26");
   foreach(int interval in new[]{1,2,3}){
    if(Get<bool>(w,"is_drawing_mode"))Await((Task)Call(w,"Change_Drawing_Mode_Ex_Apply"));
    p.lap_story_interval=interval;if(!service.Save_Project(project,p))throw new Exception(String.Join(";",service.msg_error));
    if(!(bool)Call(w,"Open_Project_Ex_Load",project))throw new Exception("Open failed");Pump();
    Await((Task)Call(w,"Change_Drawing_Mode_Ex_Apply"));Pump();
    if(!Get<bool>(w,"is_drawing_mode")||Get<int>(w,"project_lap_story_interval")!=interval)throw new Exception("Mode/interval wrong");
    var view=(FrameworkElement)w.FindName("drawingViewport");view.UpdateLayout();Pump();
    var bmp=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(view);
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using(var file=File.Create(Path.Combine(folder,"hoso-"+interval+"-tang.png")))encoder.Save(file);
   }
   Console.WriteLine("PASS: Actual app load, Preview -> Ho so, persisted intervals 1/2/3 and three offscreen renders.");
  }finally{foreach(Window child in app.Windows.Cast<Window>().ToArray())child.Close();app.Shutdown();}
 }
}
