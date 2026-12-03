using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using kcs_common;
using kcs_rcb_core;
using kcs_sanhop_app;
class BeamUiTest {
 static string root = @"D:\dinhdat_2027\Test\SanHop\20261202-beam-rbs";
 static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
 static void Pump() {
   var frame = new DispatcherFrame();
   var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
   timer.Tick += delegate { timer.Stop(); frame.Continue = false; };
   timer.Start(); Dispatcher.PushFrame(frame);
 }
 static void Wait(ucBeamDrawingEditor editor) {
   var watch = System.Diagnostics.Stopwatch.StartNew();
   var status = (TextBlock)editor.FindName("lblPreviewStatus");
   while (status.Text == "Đang dựng mặt cắt…" && watch.Elapsed.TotalSeconds < 20) Pump();
   Check(((Border)editor.FindName("borPreviewStatus")).Visibility == Visibility.Collapsed, status.Text);
 }
 [STAThread] static int Main() {
  try {
   var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
   SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
   Console.WriteLine("Config"); clsKCS_Config.File_Load_KCS_Config();
   clsRCB_BarCapacity.RefreshSharedConfiguration();
   typeof(clsRBS_NoteSettingsStore).GetField("Active_Editor_File", BindingFlags.Static|BindingFlags.NonPublic).SetValue(null, Path.Combine(root,"notes.json"));
   Console.WriteLine("Create editor"); var editor = new ucBeamDrawingEditor(); Console.WriteLine("Created");
   var beams = new List<clsSYS_TYPE.cSTR_Model_Beam>();
   for (int i=1; i<=2; i++) {
    var beam = new clsSYS_TYPE.cSTR_Model_Beam(); beam.id=i;
    beam.section.b=300; beam.section.h=500; beam.epoint.X=4000+i*100;
    beams.Add(beam);
   }
   var names = new Dictionary<int,string>{{1,"D2-1"},{2,"D2-2"}};
   Console.WriteLine("Layout"); editor.Measure(new Size(1300,800)); editor.Arrange(new Rect(0,0,1300,800)); editor.UpdateLayout(); Pump();
   Console.WriteLine("Show beams"); editor.Show_Beams(beams,names,25,"3.3"); Console.WriteLine("Wait preview"); Wait(editor); Console.WriteLine("Preview ready");
   var grid = (DataGrid)editor.FindName("grdBeams");
   grid.SelectedIndex=1; grid.SelectedIndex=0; grid.SelectedIndex=1; Wait(editor);
   var drawing = (kcs_drawingvisual.ctrDrawingVisual)editor.FindName("drawingPreview");
   Check(drawing.SYS_DrawingObjectData.Count>0,"Missing drawing");
   editor.UpdateLayout(); Pump();
   var image = new RenderTargetBitmap(1300,800,96,96,PixelFormats.Pbgra32); image.Render(editor);
   var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image));
   using (var stream = File.Create(Path.Combine(root,"rbs-control.png"))) encoder.Save(stream);
   grid.SelectedIndex=0;
   editor.Show_Beams(new List<clsSYS_TYPE.cSTR_Model_Beam>(),new Dictionary<int,string>(),25,"");
   for(int i=0;i<20;i++) Pump();
   Check(drawing.SYS_DrawingObjectData.Count==0,"Stale background result after empty floor");
   Check(grid.SelectedItem==null,"Stale selection");
   beams[0].radius=1000;
   editor.Show_Beams(beams,names,25,"");
   for(int i=0;i<20;i++) Pump();
   Check(((TextBlock)editor.FindName("lblPreviewStatus")).Text.Contains("đoạn dầm thẳng"),"Missing curved beam message");
   Check(drawing.SYS_DrawingObjectData.Count==0,"Stale preview after failure");
   beams[0].radius=0;
   editor.Show_Beams(beams,names,25,""); Wait(editor);
   Check(drawing.SYS_DrawingObjectData.Count>0,"Recovery failed");
   File.WriteAllText(Path.Combine(root,"ui-result.txt"),"PASS: background rendering, rapid selection, empty floor invalidates pending result, invalid beam, recovery, WPF render.");
   Console.WriteLine(File.ReadAllText(Path.Combine(root,"ui-result.txt"))); return 0;
  } catch(Exception ex) { File.WriteAllText(Path.Combine(root,"ui-error.txt"),ex.ToString()); Console.WriteLine(ex); return 1; }
 }
}
