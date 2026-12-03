using System;
using System.IO;
using System.Linq;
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
using kcs_sanhop_core;
using kcs_sanhop_app;
using D = kcs_drawingvisual.clsSYS_TYPE;
using R = kcs_rcb_core.clsSYS_VAR;
class DossierTest {
 static string root = @"D:\dinhdat_2027\Test\SanHop\20261202-beam-dossier";
 static void Check(bool value,string message) { if(!value) throw new Exception(message); }
 static void Pump() { var frame = new DispatcherFrame(); var timer = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(25) }; timer.Tick += delegate { timer.Stop(); frame.Continue=false; }; timer.Start(); Dispatcher.PushFrame(frame); }
 static void Wait(ucBeamDrawingEditor editor,bool success=true) { var status=(TextBlock)editor.FindName("lblPreviewStatus"); var timer=System.Diagnostics.Stopwatch.StartNew(); while(status.Text=="Đang dựng hồ sơ dầm…" && timer.Elapsed.TotalSeconds<30) Pump(); Check(status.Text!="Đang dựng hồ sơ dầm…","UI timeout"); if(success) Check(((Border)editor.FindName("borPreviewStatus")).Visibility==Visibility.Collapsed,status.Text); }
 static cSTR_SanHopBeamDossier Build(List<clsSYS_TYPE.cSTR_Model_Beam> beams,Dictionary<int,string> names,int scale=25,cSTR_SanHopBeamDossier previous=null) { var errors=new List<string>(); var r=molFunc_BeamDossier.Build_Beam_Dossier(beams,names,scale,"3.9",errors,previous,default(CancellationToken)); Check(r!=null,string.Join("; ",errors)); Check(errors.Count==0,"Unexpected errors"); return r; }
 static string Cell(cSTR_SanHopBeamDossier dossier,int id,string tag) {
  foreach(var text in dossier.Drawing.OfType<D.cSTR_DrawingText>()) { R.cSTR_RCB_DrawingBeamOwner owner=null; string detail=null; if(clsRCB_DrawingXData.Try_Read_Beam_Owner(text.xdata,ref owner,ref detail) && owner.BeamId==id && detail==tag) return text.text_string; } throw new Exception("Missing cell "+id+" "+tag);
 }
 static void SaveImage(FrameworkElement view,string name,int width,int height) { view.Measure(new Size(width,height)); view.Arrange(new Rect(0,0,width,height)); view.UpdateLayout(); Pump(); var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32); image.Render(view); var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image)); using(var stream=File.Create(Path.Combine(root,name))) encoder.Save(stream); }
 [STAThread] static int Main() { try {
  Directory.SetCurrentDirectory(Path.Combine(root,"bin"));
  var app=new System.Windows.Application { ShutdownMode=ShutdownMode.OnExplicitShutdown }; SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  clsKCS_Config.File_Load_KCS_Config(); clsRCB_BarCapacity.RefreshSharedConfiguration();
  typeof(clsRBS_NoteSettingsStore).GetField("Active_Editor_File",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Path.Combine(root,"notes.json"));
  var beams=new List<clsSYS_TYPE.cSTR_Model_Beam>(); var names=new Dictionary<int,string>();
  for(int i=1;i<=6;i++) { var b=new clsSYS_TYPE.cSTR_Model_Beam(); b.id=i; b.section.b=250; b.section.h=450; b.epoint.X=5050; if(i==5)b.epoint.X=3890; if(i==6) { b.section.b=300;b.section.h=500;b.epoint.X=4200; } beams.Add(b); names.Add(i,i<=4?"D2-2 (250x450)":i==5?"D2-3":"D2-4"); }
  var before=Newtonsoft.Json.JsonConvert.SerializeObject(beams);
  var watch=System.Diagnostics.Stopwatch.StartNew(); var dossier=Build(beams,names); var buildMs=watch.ElapsedMilliseconds;
  Check(dossier.SectionCount==2,"Expected two distinct sections"); Check(dossier.Rows.Count==3 && dossier.Rows[0].Quantity==4 && dossier.Rows.Sum(r=>r.Quantity)==6,"Member grouping/SL");
  Check(before==Newtonsoft.Json.JsonConvert.SerializeObject(beams),"Mutated source");
  var titles=dossier.Drawing.OfType<D.cSTR_DrawingText>().Where(t=>t.layer==clsSYS_TYPE.ENUM_DrawingObjectLayer.TEXT_TCK).ToList();
  Check(titles.Count==3,"Lost member title"); Check(titles[0].text_string=="%%uD2-2 (SL=04, L=5.05m)",titles[0].text_string); Check(titles[1].text_string=="%%uD2-3 (SL=01, L=3.89m)",titles[1].text_string);
  Check(titles[0].insertPoint.Y>titles[1].insertPoint.Y && titles[1].insertPoint.Y>titles[2].insertPoint.Y,"Vertical ordering"); Check(titles.All(t=>t.insertPoint.X==titles[0].insertPoint.X),"Section column axis");
  var sectionDrawing=new D.KCS_DrawingObjectData();var scheduleDrawing=new D.KCS_DrawingObjectData();
  foreach(var item in dossier.Drawing) { R.cSTR_RCB_DrawingBeamOwner owner=null;string detail=null;if(clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata,ref owner,ref detail)) scheduleDrawing.Add(item);else sectionDrawing.Add(item); }
  var sb=clsRCB_FloorRenderer.Get_Preview_Bounds(sectionDrawing);var tb=clsRCB_FloorRenderer.Get_Preview_Bounds(scheduleDrawing);
  Check(tb.Left>sb.Right,"Schedule overlaps sections"); Check(Math.Abs(tb.Bottom-sb.Bottom)<0.01,"Schedule not aligned to top");
  Check(Cell(dossier,1,"RCB_SCHEDULE_1_4")=="5000","Length of 5.05m member"); Check(Cell(dossier,5,"RCB_SCHEDULE_1_4")=="3840","Length of 3.89m member");
  Check(int.Parse(Cell(dossier,1,"RCB_SCHEDULE_1_6"))==4*int.Parse(Cell(dossier,1,"RCB_SCHEDULE_1_5")),"SL multiplied incorrectly");
  Check(Cell(dossier,1,"RCB_SCHEDULE_7_6")=="136","Stirrup total for 4x5.05m"); Check(Cell(dossier,5,"RCB_SCHEDULE_7_6")=="26","Stirrup total for 3.89m");
  watch.Restart();var cached=Build(beams,names,25,dossier);var cacheMs=watch.ElapsedMilliseconds;Check(object.ReferenceEquals(cached,dossier),"Cache not reused");
  var keyMethod=typeof(molFunc_BeamDossier).GetMethod("Build_Beam_Dossier_Ex_Section_Key",BindingFlags.Static|BindingFlags.NonPublic);var input=clsRBS_NoteProfiles.Create_Preview_Section(250,450);var key=keyMethod.Invoke(null,new object[]{input}); input.Label="Other";input.Length+=333;input.Quantity=8;Check(key.Equals(keyMethod.Invoke(null,new object[]{input})),"Name/length/SL split a section");input.Rebar.TopLayers[0].Diameter+=2;Check(!key.Equals(keyMethod.Invoke(null,new object[]{input})),"Different steel grouped"); input.Rebar.TopLayers[0].Diameter-=2;input.Stirrup.Main.Spacing1+=10;Check(!key.Equals(keyMethod.Invoke(null,new object[]{input})),"Different stirrup spacing grouped");
  beams[4].epoint.X+=100;var changed=Build(beams,names,25,dossier);Check(!object.ReferenceEquals(changed,dossier),"Length cache invalidation");
  foreach(string property in new[]{"SectionDrawings","Schedules"}) {
    var p=typeof(cSTR_SanHopBeamDossier).GetProperty(property,BindingFlags.Instance|BindingFlags.NonPublic);
    var oldEntries=(System.Collections.IDictionary)p.GetValue(dossier,null);var newEntries=(System.Collections.IDictionary)p.GetValue(changed,null);
    int reused=0;foreach(var k in newEntries.Keys) if(oldEntries.Contains(k)&&object.ReferenceEquals(oldEntries[k],newEntries[k])) reused++;
    Check(reused==2,"Expected two reused "+property+", got "+reused);
  }
  Check(Newtonsoft.Json.JsonConvert.SerializeObject(changed.Drawing)==Newtonsoft.Json.JsonConvert.SerializeObject(Build(beams,names).Drawing),"Partial rebuild differs from fresh render");
  beams[4].epoint.X-=100;
  var scaled=Build(beams,names,50,dossier);Check(!object.ReferenceEquals(scaled,dossier),"Scale cache invalidation");Check(Math.Abs(scaled.Bounds.Width/dossier.Bounds.Width-2)<0.01,"Scale mismatch");
  var errors=new List<string>{"old"}; beams[0].section.b=0;Check(molFunc_BeamDossier.Build_Beam_Dossier(beams,names,25,"3.9",errors)==null && errors.Count>0 && !errors.Contains("old"),"Invalid input/error clear");beams[0].section.b=250;
  var editor=new ucBeamDrawingEditor();SaveImage(editor,"initial.png",1550,950);editor.Show_Beams(beams,names,25,"3.9");Wait(editor);
  var grid=(DataGrid)editor.FindName("grdBeams");var preview=(kcs_drawingvisual.ctrDrawingVisual)editor.FindName("drawingPreview");Check(grid.Items.Count==3,"UI grouped rows");var drawing=preview.SYS_DrawingObjectData;grid.SelectedIndex=2;Pump();Check(object.ReferenceEquals(drawing,preview.SYS_DrawingObjectData),"Selecting row rebuilt dossier");
  SaveImage(editor,"beam-dossier.png",1550,950);
  editor.Show_Beams(beams,names,25,"3.9");Wait(editor);Check(object.ReferenceEquals(drawing,preview.SYS_DrawingObjectData),"Same input reset drawing");
  editor.Show_Beams(beams,names,50,"3.9");editor.Show_Beams(new List<clsSYS_TYPE.cSTR_Model_Beam>(),new Dictionary<int,string>());Wait(editor,false);for(int i=0;i<15;i++)Pump();Check(preview.SYS_DrawingObjectData.Count==0 && grid.Items.Count==0,"Stale result after empty floor");
  beams[0].radius=100;editor.Show_Beams(beams,names);Wait(editor,false);Check(preview.SYS_DrawingObjectData.Count==0,"Stale result after error");beams[0].radius=0;editor.Show_Beams(beams,names,25,"3.9");Wait(editor);
  File.WriteAllText(Path.Combine(root,"result.txt"),"PASS: 6 beams / 3 name-length rows / 2 sections; titles, exact steel grouping, per-length quantities, table right/top, source immutability, cache invalidation, scale, background WPF, selection, stale cancellation, empty/error/recovery. First build="+buildMs+"ms; unchanged="+cacheMs+"ms.");Console.WriteLine(File.ReadAllText(Path.Combine(root,"result.txt")));return 0;
 }catch(Exception ex) { File.WriteAllText(Path.Combine(root,"error.txt"),ex.ToString());Console.WriteLine(ex);return 1; } }
}


