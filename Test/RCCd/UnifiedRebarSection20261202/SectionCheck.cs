using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using kcs_rccd_core;
using kcs_rccd_app;
using Application=System.Windows.Application;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
public static class SectionCheck {
 static int checks;
 static BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,flags).GetValue(o);}
 static void Set(object o,string n,object v){o.GetType().GetField(n,flags).SetValue(o,v);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,flags).Invoke(o,a);}
 static T UI<T>(Window w,string n) where T:class{return w.FindName(n) as T;}
 static string Json(object o){return JsonConvert.SerializeObject(o);}
 static Newtonsoft.Json.Linq.JToken Normalized(object o){var t=Newtonsoft.Json.Linq.JToken.FromObject(o);foreach(var v in ((Newtonsoft.Json.Linq.JContainer)t).Descendants().OfType<Newtonsoft.Json.Linq.JValue>()){if(v.Type==Newtonsoft.Json.Linq.JTokenType.Float||v.Type==Newtonsoft.Json.Linq.JTokenType.Integer)v.Value=Math.Round(Convert.ToDecimal(v.Value),6);}return t;}
 static T Clone<T>(T o){return JsonConvert.DeserializeObject<T>(Json(o));}
 static void Check(bool ok,string m){checks++;if(!ok)throw new Exception(m);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static void Save(Visual v,int width,int height,string path){var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(v);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);}
 static byte[] Pixels(Visual v,int width,int height){var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(v);var data=new byte[width*height*4];bmp.CopyPixels(data,width*4,0);return data;}
 static IEnumerable<Drawing> Leaves(DrawingGroup group){foreach(var d in group.Children){var g=d as DrawingGroup;if(g==null)yield return d;else foreach(var x in Leaves(g))yield return x;}}
 static vColumnRebar Open(cRccdColumnData col,cRccdProjectData p,C.cSTR_Story_byLevel story){var w=new vColumnRebar(col,p.stories,story,p.drawing_config,p.general_settings){WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};w.Show();Pump();return w;}
 static D.KCS_DrawingObjectData DossierSection(cRccdProjectData p,cRccdColumnData col,C.cSTR_Story_byLevel story,cRccdColumnRebar draft){
  var snapshot=Clone(p);snapshot.columns=new List<cRccdColumnData>{Clone(col)};
  var c=snapshot.columns[0];c.reinforcement.RemoveAll(x=>x.level_id==story.id);c.reinforcement.Add(Clone(draft));
  var config=snapshot.drawing_config;config.Is_Stirrup_Explode=false;snapshot.drawing_config=config;
  var engine=new clsRccdCadDrawingEngine(snapshot);
  // Same per-section emitter called by Build_Drawing/Build_Pages; the full project retains other floors.
  var cell=engine.Build_Preview_Column_Details(c,snapshot.stories,snapshot.foundation_level_mm).Single(x=>x.Story_Id==story.id);
  Check(engine.msg_error.Count==0,"Dossier failed: "+String.Join(";",engine.msg_error));
  return clsRccdDrawingAdapter.Copy_Objects(cell.Section_Objects,-(decimal)cell.Section_Bounds.Left,-(decimal)cell.Section_Bounds.Top,1m);
 }
 static void Verify(vColumnRebar w,cRccdProjectData p,cRccdColumnData col,C.cSTR_Story_byLevel story,string name,string output){
  var draft=(cRccdColumnRebar)Call(w,"Read_Settings");var svc=new clsRccdDrawingService();
  var actual=svc.Build_Section_Drawing(col,story,draft,p.drawing_config,p.general_settings,p.stories);
  Check(actual!=null&&svc.msg_error.Count==0,name+": section failed");
  var expected=DossierSection(p,col,story,draft);
  Check(Newtonsoft.Json.Linq.JToken.DeepEquals(Normalized(actual),Normalized(expected)),name+": raw objects differ from dossier");
  Check(actual.OfType<D.cSTR_DrawingDIM>().Count()>=2,name+": missing real dimensions");
  var full=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");var plain=Get<D.KCS_DrawingObjectData>(w,"section_without_notes");
  var visualExpected=clsRccdDrawingAdapter.Convert_To_Visual(expected);
  Check(Newtonsoft.Json.Linq.JToken.DeepEquals(Normalized(full),Normalized(visualExpected)),name+": rendered data differ from dossier");
  Check(plain.OfType<D.cSTR_DrawingText>().Any(),name+": hiding notes removed dimensions");
  Check(!plain.Any(x=>x.layer==C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE||x.layer==C.ENUM_DrawingObjectLayer.SOTHEP_TEXT),name+": mark notes not removed");
  Check(Newtonsoft.Json.Linq.JToken.DeepEquals(Normalized(plain),Normalized(clsRccdDrawingAdapter.Convert_To_Visual(expected.Where(x=>!clsRccdCadDrawingEngine.Is_Section_Note(x))))),name+": plain geometry differs");
  var nodes=full.OfType<D.cSTR_DrawingCircle>().Where(n=>n.layer==C.ENUM_DrawingObjectLayer.STEEL_SNODE).ToList();
  Check(nodes.Count>0&&nodes.All(n=>Math.Abs(n.radius-11)<0.00001),name+": nodes not diameter 22");
  var model=Get<cRccdColumnCrossSection>(w,"last_drawing");
  foreach(var bar in model.Bars)Check(nodes.Any(n=>Math.Abs(n.center_point.X-bar.Position.X)<0.01m&&Math.Abs(n.center_point.Y-bar.Position.Y)<0.01m),name+": hit bars differ from rendered bars");
  UI<CheckBox>(w,"chkShowNotes").IsChecked=true;Pump();
  var map=Get<Matrix>(w,"last_mapping");
  foreach(var bar in model.Bars){var screen=map.Transform(new Point((double)bar.Position.X,(double)bar.Position.Y));Check(Call(w,"Find_Bar",screen)!=null,name+": hit lost after note fit");}
  var host=UI<FrameworkElement>(w,"hostSection");var rendered=Get<kcs_drawingvisual.KCS_DrawingVisual>(w,"section_visual");
  Check(rendered.ContentBounds.Left>=-1&&rendered.ContentBounds.Top>=-1&&rendered.ContentBounds.Right<=host.ActualWidth+1&&rendered.ContentBounds.Bottom<=host.ActualHeight+1,name+": clipped "+rendered.ContentBounds+" / "+host.RenderSize);
  var reference=new kcs_drawingvisual.KCS_DrawingVisual(Get<kcs_drawingvisual.KCS_Viewport2D>(w,"section_viewport"));reference.Draw(clsRccdDrawingAdapter.Convert_To_Visual(expected));
  Check(Pixels(rendered,(int)host.ActualWidth,(int)host.ActualHeight).SequenceEqual(Pixels(reference,(int)host.ActualWidth,(int)host.ActualHeight)),name+": editor pixels differ from dossier renderer");
  if(output!=null){var root=(FrameworkElement)w.Content;Save(root,(int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),Path.Combine(output,name+".png"));}
  var pending=model.Bars.First().Position;Set(w,"pending_point",pending);Set(w,"hover_point",pending);Call(w,"Render_Preview");
  Check(Get<DrawingVisual>(w,"interaction_visual").Drawing.Bounds.Width>0,name+": hover/pending overlay absent");
  Check(Pixels(rendered,(int)host.ActualWidth,(int)host.ActualHeight).SequenceEqual(Pixels(reference,(int)host.ActualWidth,(int)host.ActualHeight)),name+": interaction changed drawing");
  UI<CheckBox>(w,"chkShowNotes").IsChecked=false;Pump();Check(Object.ReferenceEquals(pending,Get<C.cSTR_Point>(w,"pending_point")),name+": checkbox lost pending tie");
  Check(Object.ReferenceEquals(plain,Get<D.KCS_DrawingObjectData>(w,"rendered_section")),name+": plain cache ignored");
  Set(w,"pending_point",null);Set(w,"hover_point",null);
  UI<CheckBox>(w,"chkShowNotes").IsChecked=true;Pump();
 }
 static void VerifyNoteEdit(vColumnRebar w){
  var hits=((IEnumerable)Call(w,"Get_Note_Hits")).Cast<object>().ToList();
  foreach(string marker in new[]{"1","S1"}){
   var hit=hits.First(h=>Get<string>(h,"marker")==marker);var caption=Get<D.cSTR_DrawingText>(hit,"caption");var r=caption.Get_Bounds();var map=Get<Matrix>(w,"last_mapping");
   var point=map.Transform(new Point(r.Left+r.Width/2,r.Top+r.Height/2));
   Check((bool)Call(w,"Note_MouseDown",point),"Click note did not open editor");
   Check(UI<TextBox>(w,"txtNoteEdit").Visibility==Visibility.Visible,"Note input hidden");
   UI<TextBox>(w,"txtNoteEdit").Text=marker=="1"?"D20":"D8";Call(w,"Note_Edit_Apply");Pump();
   Check((int)UI<ComboBox>(w,marker=="1"?"cboBarDiameter":"cboStirrupDiameter").SelectedItem==(marker=="1"?20:8),"Note did not update actual input");
   hits=((IEnumerable)Call(w,"Get_Note_Hits")).Cast<object>().ToList();
  }
 }
 public static void Run(string output){
  var p=JsonConvert.DeserializeObject<cRccdProjectData>(File.ReadAllText(@"D:\dinhdat_2027\Test\RCCd\LapStoryInterval\interval.rccd26"));
  p.drawing_config=clsRccdDrawSettings.Create_Default_Config();var cfg=p.drawing_config;cfg.Stirrup_A1=150;cfg.SubStirrup_A=250;p.drawing_config=cfg;p.general_settings=new cRccdGeneralSettings();
  Application.ResourceAssembly=typeof(MainWindow).Assembly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  try{
   var story=p.stories.OrderBy(x=>x.level).First();
   foreach(var col in p.columns){var steel=col.reinforcement.Single(x=>x.level_id==story.id);var bars=steel.bars;bars.D_Fi1=12;bars.E_Fi2=18;bars.F_IsHaveFi2=true;if(col.section_type==1){bars.A_Ns_t2=5;bars.B_Ns_t3=5;}if(col.section_type==3){bars.A_Ns_t2=15;bars.B_Ns_t3=2;}steel.bars=bars;steel.stirrup_diameter=10;
    var before=Json(col);var w=Open(col,p,story);
    try{Verify(w,p,col,story,"type-"+col.section_type,output);VerifyNoteEdit(w);Verify(w,p,col,story,"type-"+col.section_type+"-edited",null);Check(before==Json(col),"Draft mutated source");}
    finally{w.Close();}
   }
   var rectangle=p.columns[0];var saved=rectangle.reinforcement.Single(x=>x.level_id==story.id);
   foreach(var ties in new[]{new List<cRccdSectionTie>{new cRccdSectionTie{direction=2,type=1,bar1=2,bar2=4},new cRccdSectionTie{direction=1,type=1,bar1=2,bar2=4}},new List<cRccdSectionTie>{new cRccdSectionTie{direction=2,type=2,bar1=3,bar2=3}},new List<cRccdSectionTie>()}){
    saved.custom_ties=ties;var w=Open(rectangle,p,story);try{Verify(w,p,rectangle,story,"manual-"+ties.Count,output);var model=Get<cRccdColumnCrossSection>(w,"last_drawing");Check(model.Ties.Count==ties.Count,"Manual ties changed");foreach(var bar in model.Bars){var lines=(IEnumerable)Call(w,"Get_Bar_Lines",bar.Position);Check(lines.Cast<object>().Any(),"Lost tie row hit data");}}
    finally{w.Close();}
   }
   var wall=p.columns.Single(c=>c.section_type==3);var wallSteel=wall.reinforcement.Single(x=>x.level_id==story.id);wallSteel.layout=C.ENUM_BoTriThep_Column.TAP_TRUNG_THEO_PHUONG_T2;wallSteel.boundary_length=350;wallSteel.web_count=5;var wb=wallSteel.bars;wb.A_Ns_t2=3;wb.B_Ns_t3=3;wallSteel.bars=wb;
   var boundary=Open(wall,p,story);try{Verify(boundary,p,wall,story,"wall-boundary",output);}finally{boundary.Close();}
   var targets=p.columns.Select(c=>Tuple.Create(c.id,story.id)).ToList();var batch=new vColumnRebar(p.columns,p.stories,targets,p.drawing_config,p.general_settings){WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};
   try{batch.Show();Pump();UI<CheckBox>(batch,"chkShowNotes").IsChecked=true;Pump();Check(Get<D.KCS_DrawingObjectData>(batch,"section_with_notes")!=null,"Batch failed");}finally{batch.Close();}
   var invalid=new clsRccdDrawingService();Check(invalid.Build_Section_Drawing(null,story,saved,p.drawing_config,p.general_settings)==null&&invalid.msg_error.Count==1,"Missing input error");Check(invalid.Build_Section_Drawing(rectangle,story,saved,p.drawing_config,p.general_settings)!=null&&invalid.msg_error.Count==0,"Stale errors");
   Console.WriteLine("PASS "+checks+" checks: complete dossier geometry and exact renderer pixels; four types, boundary wall, manual closed/hook/deleted ties, 22 mm nodes, hit data, quick notes, checkbox, batch, source isolation.");
  } finally{foreach(Window w in app.Windows.Cast<Window>().ToArray())w.Close();app.Shutdown();}
 }
}
