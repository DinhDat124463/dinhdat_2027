using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using kcs_rccd_core;
using kcs_rccd_app;
using Application=System.Windows.Application;
public static class HostToolsCheck {
 static int checks;
 static T Field<T>(object o,string n){return (T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);}
 static T UI<T>(FrameworkElement o,string n) where T:class{return o.FindName(n) as T;}
 static void Check(bool result,string message){checks++;if(!result)throw new Exception(message);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static void Wait(Func<bool> done,string message){var timer=Stopwatch.StartNew();do{Pump();if(done())return;Thread.Sleep(10);}while(timer.ElapsedMilliseconds<20000);throw new Exception(message);}
 static void Click(Button b){Check(b.IsVisible&&b.IsEnabled,"Button unavailable: "+b.Name);b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,b));Pump();}
 static void Save(Window window,string path){window.UpdateLayout();Pump();var root=(FrameworkElement)window.Content;var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(path))png.Save(stream);}
 static void Hit(Window w,Button b){var center=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),w);var target=w.InputHitTest(center) as DependencyObject;Check(target==b||b.IsAncestorOf(target),"Button blocked by overlay: "+b.Name);}
 public static void Run(string output){
  Application.ResourceAssembly=typeof(MainWindow).Assembly;
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var w=new MainWindow{WindowState=WindowState.Normal,WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,Width=1440,Height=900,ShowActivated=false,ShowInTaskbar=false};
  try{
   w.Show();w.UpdateLayout();Pump();
   var editor=UI<ucRccdColumnEditor>(w,"columnEditor");var mode=UI<Button>(w,"btnDrawingMode");var title=UI<Button>(w,"btnTitleBlock");
   Check(Object.ReferenceEquals(editor.ColumnTools,UI<StackPanel>(w,"pnlColumnTools")),"Column tools not attached");
   Check(Object.ReferenceEquals(editor.ViewportOverlay,UI<Grid>(w,"gridDrawingOverlay")),"Dossier overlay not attached");
   Check(UI<Grid>(w,"gridHostParts").Children.Count==0,"Host parts remain in collapsed parent");
   Hit(w,mode);Hit(w,title);
   var down=UI<Button>(editor,"btnMoveDown");var downPoint=down.TranslatePoint(new Point(),w);var modePoint=mode.TranslatePoint(new Point(),w);var titlePoint=title.TranslatePoint(new Point(),w);
   Check(Math.Abs(downPoint.X-modePoint.X)<1&&modePoint.Y>=downPoint.Y+down.ActualHeight,"Dossier button not below down arrow");
   Check(Math.Abs(modePoint.X-titlePoint.X)<1&&titlePoint.Y>=modePoint.Y+mode.ActualHeight,"Title button misplaced");
   var columns=UI<ListView>(editor,"listColumns");columns.SelectedIndex=1;Pump();
   var selected=columns.SelectedItem;var selectedStory=Field<int>(editor,"preview_selected_story_id");
   var viewport=Field<kcs_drawingvisual.KCS_Viewport2D>(editor,"preview_viewport");viewport.Scale*=1.2;viewport.CenterX+=80;viewport.CenterY+=50;editor.Redraw_Preview();
   double scale=viewport.Scale,cx=viewport.CenterX,cy=viewport.CenterY;
   Save(w,Path.Combine(output,"preview-buttons.png"));
   for(int pass=0;pass<2;pass++){
    Click(mode);Wait(()=>!editor.IsBusy&&editor.IsPreviewSuspended,"Dossier did not open");
    var drawing=UI<kcs_drawingvisual.ctrDrawingVisual>(w,"drawingOutput");var drawingArea=UI<Grid>(w,"drawingViewport");
    Check(drawing.IsVisible&&drawingArea.ActualWidth>300&&drawingArea.ActualHeight>200,"Dossier not visible/sized");
    Check(drawing.SYS_DrawingObjectData.Count>0,"Dossier contains no objects");
    Check(editor.ModeText=="HỒ SƠ","Mode badge stale");Hit(w,mode);Hit(w,title);
    if(pass==0)Save(w,Path.Combine(output,"dossier.png"));
    // Title editor opens from the same button while viewing a dossier.
    Click(title);var host=UI<ContentControl>(w,"titleEditorHost");Wait(()=>host.Content!=null&&host.IsVisible,"Title editor did not open");
    var titleEditor=host.Content as ucRccdTitleBlockEditor;Check(titleEditor!=null,"Wrong title editor");
    Check(UI<Button>(titleEditor,"btnReadDwg").IsVisible&&UI<Button>(titleEditor,"btnReadDwg").IsEnabled,"Read DWG unavailable");
    Check(UI<Button>(titleEditor,"btnPickKsd").IsVisible,"Pick KSD missing");
    Check(Field<object>(titleEditor,"readDwgSource")!=null&&Field<object>(titleEditor,"pickKsdSource")!=null,"Read callbacks disconnected");
    if(pass==0)Save(w,Path.Combine(output,"title-editor.png"));
    Click(UI<Button>(titleEditor,"btnCancel"));Wait(()=>host.Content==null&&!host.IsVisible,"Title cancel did not return");
    Check(drawing.IsVisible&&editor.IsPreviewSuspended,"Cancelling title lost dossier mode");
    Click(mode);Wait(()=>!editor.IsBusy&&!editor.IsPreviewSuspended,"Preview did not return");
    Check(editor.ModeText=="XEM TRƯỚC"&&!drawing.IsVisible,"Preview state incorrect");
    Check(Object.ReferenceEquals(selected,columns.SelectedItem)&&Field<int>(editor,"preview_selected_story_id")==selectedStory,"Mode switch lost selection");
    Check(viewport.Scale==scale&&viewport.CenterX==cx&&viewport.CenterY==cy,"Mode switch changed preview zoom/pan");
    var preview=UI<Grid>(editor,"previewViewport");var point=preview.TranslatePoint(new Point(preview.ActualWidth/2,preview.ActualHeight/2),w);
    var hit=w.InputHitTest(point) as DependencyObject;Check(hit!=null&&(hit==preview||preview.IsAncestorOf(hit)),"Empty dossier overlay blocks preview");
   }
   Click(title);var titleHost=UI<ContentControl>(w,"titleEditorHost");Wait(()=>titleHost.Content!=null,"Title did not open from preview");Click(UI<Button>((FrameworkElement)titleHost.Content,"btnCancel"));
   Check(!editor.IsPreviewSuspended&&UI<Button>(w,"btnDrawingMode").IsVisible,"Title cancel lost preview/tools");
   w.Width=1050;w.Height=650;w.UpdateLayout();Pump();Hit(w,mode);Hit(w,title);Check(title.TranslatePoint(new Point(),w).Y+title.ActualHeight<w.ActualHeight,"Buttons clipped at small window size");
   var report="PASS "+checks+" checks: visible and clickable tools, correct placement, dossier build and return, repeated switching, title editor open/cancel in both modes, DWG/KSD callbacks, preserved zoom/selection, unobstructed preview and smaller window.";
   File.WriteAllText(Path.Combine(output,"result.txt"),report);Console.WriteLine(report);
  }finally{foreach(Window window in app.Windows.Cast<Window>().ToArray())window.Close();app.Shutdown();}
 }
}
