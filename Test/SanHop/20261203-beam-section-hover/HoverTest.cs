using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using kcs_common;
using kcs_rcb_core;
using kcs_sanhop_core;
using kcs_sanhop_app;
using kcs_drawingvisual;
using clsSYS_TYPE = kcs_common.clsSYS_TYPE;
using D = kcs_drawingvisual.clsSYS_TYPE;
class HoverTest {
 static string root; static int checks; static BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static void Check(bool value,string message) { if(!value) throw new Exception(message); checks++; }
 static object Get(object value,string field) { return value.GetType().GetField(field,flags).GetValue(value); }
 static object Call(object value,string method,params object[] args) { return value.GetType().GetMethod(method,flags).Invoke(value,args); }
 static void Pump() { var frame=new DispatcherFrame(); var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(30) }; timer.Tick+=delegate { timer.Stop(); frame.Continue=false; }; timer.Start(); Dispatcher.PushFrame(frame); }
 static void Wait(ucBeamDrawingEditor editor) { var timer=System.Diagnostics.Stopwatch.StartNew(); while(((TextBlock)editor.FindName("lblPreviewStatus")).Text=="Đang dựng hồ sơ dầm…" && timer.Elapsed.TotalSeconds<20) Pump(); }
 static byte[] Image(FrameworkElement element,string name) {
  var bitmap=new RenderTargetBitmap(1600,950,96,96,PixelFormats.Pbgra32); bitmap.Render(element); var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using(var file=File.Create(Path.Combine(root,name))) encoder.Save(file);
  var pixels=new byte[1600*950*4]; bitmap.CopyPixels(pixels,1600*4,0); return pixels;
 }
 static Point Center(ctrDrawingVisual preview,cSTR_SanHopBeamDrawingGroup section) { var b=section.Bounds; return preview.SYS_Viewport.WorldToScreen(new Point(b.X+b.Width/2,b.Y+b.Height/2)); }
 [STAThread] static int Main(string[] args) { root=args[0]; try {
  Directory.SetCurrentDirectory(Path.Combine(root,"bin")); var app=new System.Windows.Application { ShutdownMode=ShutdownMode.OnExplicitShutdown }; SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  clsKCS_Config.File_Load_KCS_Config(); clsRCB_BarCapacity.RefreshSharedConfiguration(); typeof(clsRBS_NoteSettingsStore).GetField("Active_Editor_File",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Path.Combine(root,"notes.json"));
  var beams=new List<clsSYS_TYPE.cSTR_Model_Beam>(); var names=new Dictionary<int,string>();
  for(int i=1;i<=3;i++) { var b=new clsSYS_TYPE.cSTR_Model_Beam(); b.id=i; b.section.b=220; b.section.h=i==3?400:260; b.spoint.Y=i*1000; b.epoint.Y=i*1000; b.epoint.X=4000+i*500; beams.Add(b); names.Add(i,"D2-"+i); }
  var editor=new ucBeamDrawingEditor(); editor.Show_Beams(beams,names,25,"3.9"); Wait(editor);
  editor.Measure(new Size(1600,950)); editor.Arrange(new Rect(0,0,1600,950)); editor.UpdateLayout(); Pump();
  Check(((Border)editor.FindName("borPreviewStatus")).Visibility==Visibility.Collapsed,"Preview failed");
  var dossier=(cSTR_SanHopBeamDossier)Get(editor,"dossier"); var preview=(ctrDrawingVisual)editor.FindName("drawingPreview");
  Check(dossier.Sections.Count==2,"Wrong section count"); var beforeJson=JsonConvert.SerializeObject(dossier.Drawing); var modelJson=JsonConvert.SerializeObject(beams); var before=Image(editor,"before.png");
  var point=Center(preview,dossier.Sections[0]); Check(object.ReferenceEquals(Call(editor,"Pick_Beam_Section",point),dossier.Sections[0]),"Click/hover section mismatch");
  Call(editor,"Draw_Beam_Hover",point); Check(object.ReferenceEquals(Get(editor,"hoveredSection"),dossier.Sections[0]),"First section not hovered");
  var hovered=(List<D.cSTR_DrawingObject>)Get(editor,"hoverDrawing"); Check(hovered.Count==dossier.Sections[0].Drawing.Count,"Incomplete section highlight");
  Check(hovered.All(o=>o.stroke_color==clsSYS_TYPE.ENUM_Color.Magenta),"Highlight color missing");
  Check(hovered.Any(o=>o.type==clsSYS_TYPE.ENUM_DrawingObjectType.Stirrup_Round),"Round stirrup absent from highlight");
  Check(hovered.Any(o=>o is D.cSTR_DrawingText),"Labels absent from highlight");
  Check(!hovered.Any(o=>o.layer==clsSYS_TYPE.ENUM_DrawingObjectLayer.TEXT_TCK),"Beam titles highlighted");
  Check(hovered.All(o=>!dossier.Drawing.Contains(o)),"Hover aliases source geometry");
  var highlighted=Image(editor,"hover-first.png"); Check(!highlighted.SequenceEqual(before),"Hover produced no visible change");
  Check(beforeJson==JsonConvert.SerializeObject(dossier.Drawing) && modelJson==JsonConvert.SerializeObject(beams),"Hover modified model/export drawing");
  Call(editor,"Draw_Beam_Hover",point); Check(object.ReferenceEquals(hovered,Get(editor,"hoverDrawing")),"Repeated move recopied unchanged section");
  Call(editor,"Draw_Beam_Hover",Center(preview,dossier.Sections[1])); Check(object.ReferenceEquals(Get(editor,"hoveredSection"),dossier.Sections[1]),"Second section not hovered");
  Check(!object.ReferenceEquals(hovered,Get(editor,"hoverDrawing")),"Second section reused first geometry"); Image(editor,"hover-second.png");
  var title=dossier.Drawing.OfType<D.cSTR_DrawingText>().First(o=>o.layer==clsSYS_TYPE.ENUM_DrawingObjectLayer.TEXT_TCK); var titlePoint=preview.SYS_Viewport.WorldToScreen(new Point((double)title.insertPoint.X,(double)title.insertPoint.Y));
  Call(editor,"Draw_Beam_Hover",titlePoint); Check(Get(editor,"hoveredSection")==null,"Title area kept hover");
  Call(editor,"Draw_Beam_Hover",point); Call(editor,"drawingPreview_MouseLeave",null,null); Check(Get(editor,"hoveredSection")==null,"Mouse leave kept hover");
  var after=Image(editor,"after-leave.png"); int count=0,minX=1600,minY=950,maxX=0,maxY=0,maxDelta=0; for(int i=0;i<before.Length;i++) { if(before[i]==after[i])continue; count++; int x=(i/4)%1600,y=(i/4)/1600; minX=Math.Min(minX,x); minY=Math.Min(minY,y); maxX=Math.Max(maxX,x); maxY=Math.Max(maxY,y); maxDelta=Math.Max(maxDelta,Math.Abs(before[i]-after[i])); } Console.WriteLine("Restore diff: bytes="+count+", bounds="+minX+","+minY+"-"+maxX+","+maxY+", delta="+maxDelta); Check(after.SequenceEqual(before),"Mouse leave did not restore original pixels");
  Call(editor,"Draw_Beam_Hover",point); preview.SYS_Viewport.ZoomIn(point); preview.Draw(false); Call(editor,"Draw_Beam_Hover",Center(preview,dossier.Sections[0]));
  Check((Matrix)Get(editor,"hoverMatrix")==preview.SYS_Viewport.GetTransform().Value,"Hover transform stale after zoom");
  preview.SYS_Viewport.Pan(40,25); preview.Draw(false); Call(editor,"Draw_Beam_Hover",Center(preview,dossier.Sections[0]));
  Check((Matrix)Get(editor,"hoverMatrix")==preview.SYS_Viewport.GetTransform().Value,"Hover transform stale after pan");
  Call(editor,"Draw_Beam_Hover_Ex_Queue",Center(preview,dossier.Sections[0])); Call(editor,"drawingPreview_Unloaded",null,null); Pump(); Check(Get(editor,"hoveredSection")==null && Get(editor,"hoverPending")==null,"Unloaded left queued hover");
  editor.GetType().GetField("designerOpen",flags).SetValue(editor,true); Call(editor,"Draw_Beam_Hover",Center(preview,dossier.Sections[0])); Check(Get(editor,"hoveredSection")==null,"Designer kept hover"); editor.GetType().GetField("designerOpen",flags).SetValue(editor,false);
  Call(editor,"Draw_Beam_Hover",Center(preview,dossier.Sections[0])); editor.Show_Beams(new List<clsSYS_TYPE.cSTR_Model_Beam>(),new Dictionary<int,string>()); Check(Get(editor,"hoveredSection")==null,"Floor change kept hover"); Wait(editor); Check(preview.SYS_DrawingObjectData.Count==0,"Empty floor kept drawing");
  File.WriteAllText(Path.Combine(root,"result.txt"),"PASS: "+checks+" checks. Hover rendered for both groups including rounded stirrups and labels; titles excluded, unchanged source, exact pixel restoration, zoom/pan, unload, Designer and empty floor."); Console.WriteLine(File.ReadAllText(Path.Combine(root,"result.txt"))); return 0;
 } catch(Exception ex) { Console.WriteLine(ex); File.WriteAllText(Path.Combine(root,"error.txt"),ex.ToString()); return 1; } }
}