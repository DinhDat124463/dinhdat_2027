using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rccd_app;
using kcs_rccd_core;
using Application=System.Windows.Application;
using Config=rccd_common.clsSYS_VAR.STR_DRAW_CONFIG;
public static class LapIntervalCheck {
 static BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static int checks;
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,Flags).GetValue(o);}
 static void Set(object o,string n,object v){o.GetType().GetField(n,Flags).SetValue(o,v);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,Flags).Invoke(o,args);}
 static T C<T>(Window w,string n) where T:class{return w.FindName(n) as T;}
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static string Json(object o){return JsonConvert.SerializeObject(o);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static Rect Bounds(FrameworkElement c,Visual root){return c.TransformToAncestor(root).TransformBounds(new Rect(c.RenderSize));}
 static void Render(Window w,string path){w.UpdateLayout();var root=(FrameworkElement)w.Content;var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var stream=File.Create(path))png.Save(stream);}
 static void Modal(Action open,Action<vDrawSettings> edit){
  Exception error=null;bool seen=false;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
  timer.Tick+=delegate{var d=Application.Current.Windows.OfType<vDrawSettings>().FirstOrDefault();if(d==null)return;timer.Stop();seen=true;try{d.UpdateLayout();edit(d);}catch(Exception ex){error=ex;if(d.IsVisible)d.Close();}};
  timer.Start();try{open();}finally{timer.Stop();}if(error!=null)throw error;Check(seen,"Settings dialog did not open");
 }
 public static void Run(string output){
  var cfg=clsRccdDrawSettings.Create_Default_Config();var settings=new clsRccdDrawSettings();
  foreach(int v in new[]{1,2,3})Check(settings.Check_Settings(cfg,v),"Allowed cycle rejected");
  foreach(int v in new[]{-1,0,4,Int32.MaxValue})Check(!settings.Check_Settings(cfg,v)&&settings.msg_error.Count>0,"Invalid cycle accepted");
  Check(settings.Check_Settings(cfg)&&settings.msg_error.Count==0,"Default or error clearing broken");
  Application.ResourceAssembly=typeof(MainWindow).Assembly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var main=new MainWindow{Width=1700,Height=950,WindowState=WindowState.Normal,WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};
  try{main.Show();Pump();
   var draft=new vDrawSettings(cfg){Owner=main,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
   Modal(delegate{draft.ShowDialog();},delegate(vDrawSettings d){
    var cycle=C<ComboBox>(d,"cboLapStoryInterval");var lap=C<ComboBox>(d,"cboLapType");var radio=C<RadioButton>(d,"radLapMiddle");
    Check(cycle.Items.Cast<int>().SequenceEqual(new[]{1,2,3})&&!cycle.IsEditable,"Wrong interval choices/editability");Check((int)cycle.SelectedItem==1,"Default not 1");
    var rb=Bounds(radio,d);var lb=Bounds(lap,d);var cb=Bounds(cycle,d);Check(Math.Abs((rb.Top+rb.Bottom)/2-(lb.Top+lb.Bottom)/2)<1,"Radio/combo not on same row");Check(cb.Top>=lb.Bottom,"Cycle not on third row");Check(rb.Right<=lb.Left,"Radio overlaps combo");
    C<RadioButton>(d,"radLapBottom").IsChecked=true;Check(lap.IsEnabled&&cycle.IsEnabled,"Combos disabled for bottom lap");radio.IsChecked=true;Check(lap.IsEnabled&&cycle.IsEnabled,"Combos disabled for middle lap");C<RadioButton>(d,"radLapBottom").IsChecked=true;
    Render(d,Path.Combine(output,"draw-settings-three-rows.png"));
    lap.SelectedIndex=2;d.UpdateLayout();Check(C<DockPanel>(d,"pnlLapBarCount").Visibility==Visibility.Visible,"Conditional bar count hidden");Check(Bounds(C<DockPanel>(d,"pnlLapBarCount"),d).Top>=Bounds(cycle,d).Bottom,"Conditional count overlaps cycle");
    lap.SelectedIndex=1;cycle.SelectedItem=2;Call(d,"Accept_Settings",null,null);
   });Check(draft.Result_Lap_Story_Interval==2,"Dialog did not return cycle 2");
   Modal(delegate{Call(main,"Edit_Draw_Settings",null,null);},delegate(vDrawSettings d){C<ComboBox>(d,"cboLapStoryInterval").SelectedItem=3;Call(d,"Accept_Settings",null,null);});Check(Get<int>(main,"project_lap_story_interval")==3,"App did not accept setting");
   string configBefore=Json(Get<Config>(main,"project_draw_config"));Modal(delegate{Call(main,"Edit_Draw_Settings",null,null);},delegate(vDrawSettings d){Check((int)C<ComboBox>(d,"cboLapStoryInterval").SelectedItem==3,"Reopen lost setting");C<ComboBox>(d,"cboLapStoryInterval").SelectedItem=1;Call(d,"Close_Click",null,null);});Check(Get<int>(main,"project_lap_story_interval")==3&&Json(Get<Config>(main,"project_draw_config"))==configBefore,"Cancel committed changes");
   var project=JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(main,"Refresh_Drawing_Output_Ex_Snapshot"));Check(project.lap_story_interval==3,"Snapshot lost setting");
   string path=Path.Combine(output,"interval.rccd26");Set(main,"project_file_path",path);System.Windows.Input.ApplicationCommands.Save.Execute(null,main);
   Check(File.Exists(path),"App save did not create file");var files=new clsRccdProjectFile();cRccdProjectData read=null;Check(files.Load_Project(path,ref read)&&read.lap_story_interval==3,"File lost interval");
   Set(main,"project_lap_story_interval",1);Check((bool)Call(main,"Open_Project_Ex_Load",path)&&Get<int>(main,"project_lap_story_interval")==3,"App load lost interval");
   foreach(int value in new[]{1,2,3}){project.lap_story_interval=value;Check(files.Save_Project(path,project),"Valid save rejected");Check(files.Load_Project(path,ref read)&&read.lap_story_interval==value,"Roundtrip differs");}
   var document=JObject.Parse(File.ReadAllText(path));document.Property("lap_story_interval").Remove();string legacy=Path.Combine(output,"legacy.rccd26");File.WriteAllText(legacy,document.ToString());Check(files.Load_Project(legacy,ref read)&&read.lap_story_interval==1,"Old file default failed");Check((bool)Call(main,"Open_Project_Ex_Load",legacy)&&Get<int>(main,"project_lap_story_interval")==1,"Old file did not reset app interval");
   foreach(var token in new JToken[]{new JValue(0),new JValue(4),new JValue(2.5),new JValue("2"),JValue.CreateNull()}){document["lap_story_interval"]=token;string bad=Path.Combine(output,"bad.rccd26");File.WriteAllText(bad,document.ToString());var previous=read;Check(!files.Load_Project(bad,ref read)&&Object.ReferenceEquals(previous,read)&&files.msg_error.Count>0,"Invalid file accepted or partially loaded");}
   var oldContents=File.ReadAllText(path);project.lap_story_interval=0;Check(!files.Save_Project(path,project)&&File.ReadAllText(path)==oldContents,"Invalid save replaced existing file");
   Console.WriteLine("PASS: "+checks+" checks. Three-row layout, independent controls, choices 1/2/3, save/reopen, cancel, legacy default, invalid file rejection.");
  }finally{main.Close();app.Shutdown();}
 }
}

