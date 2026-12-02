using System;
using System.IO;
using System.Linq;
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
public static class PreviewCheck {
 static int checks;
 static BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,Flags).GetValue(o);}
 static void Set(object o,string n,object x){o.GetType().GetField(n,Flags).SetValue(o,x);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,Flags).Invoke(o,args);}
 static T Control<T>(Window w,string n) where T:class{return w.FindName(n) as T;}
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static string Json(object o){return JsonConvert.SerializeObject(o);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static IEnumerable<Drawing> Leaves(DrawingGroup group){foreach(var d in group.Children){var g=d as DrawingGroup;if(g!=null){foreach(var x in Leaves(g))yield return x;}else yield return d;}}
 static void Render(Window w,string path){w.UpdateLayout();Pump();var root=(FrameworkElement)w.Content;var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(root);var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))e.Save(f);}
 static void VerifyNodes(vColumnRebar w){
  var model=Get<cRccdColumnCrossSection>(w,"last_drawing");var matrix=Get<Matrix>(w,"last_mapping");
  var ellipses=Leaves(Get<DrawingVisual>(w,"section_visual").Drawing).OfType<GeometryDrawing>().Where(g=>g.Geometry is EllipseGeometry).ToList();
  foreach(var n in model.Drawing_Objects.OfType<D.cSTR_DrawingCircle>().Where(n=>n.layer==C.ENUM_DrawingObjectLayer.STEEL)){
   var center=matrix.Transform(new Point((double)n.center_point.X,(double)n.center_point.Y));
   Check(ellipses.Any(g=>{var e=(EllipseGeometry)g.Geometry;return (e.Center-center).Length<0.001&&Math.Abs(e.RadiusX-11*matrix.M11)<0.001;}),"Bar node is not diameter 22");
  }
  var bar=model.Bars.First();var screen=matrix.Transform(new Point((double)bar.Position.X,(double)bar.Position.Y));
  Check(Call(w,"Find_Bar",screen)!=null,"Hit test lost after fit");
 }
 public static void Run(string output){
  var p=JsonConvert.DeserializeObject<cRccdProjectData>(File.ReadAllText(@"D:\dinhdat_2027\Test\RCCd\LapStoryInterval\interval.rccd26"));
  var cfg=clsRccdDrawSettings.Create_Default_Config();cfg.Stirrup_A1=150;cfg.SubStirrup_A=250;
  var general=new cRccdGeneralSettings();
  Application.ResourceAssembly=typeof(MainWindow).Assembly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  try{
   var story=p.stories.OrderBy(s=>s.level).First();
   foreach(var column in p.columns){
    var saved=column.reinforcement.Single(x=>x.level_id==story.id);var b=saved.bars;
    b.D_Fi1=12;b.E_Fi2=18;b.F_IsHaveFi2=true;
    if(column.section_type==1){b.A_Ns_t2=5;b.B_Ns_t3=5;saved.stirrup_shape=C.ENUM_Beam_Stirrup_Shape_Type.Dai_LongKin;}
    saved.bars=b;
    string before=Json(column);
    var w=new vColumnRebar(column,p.stories,story,cfg,general){WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};
    try{w.Show();Pump();var toggle=Control<CheckBox>(w,"chkShowNotes");Check(toggle!=null&&toggle.IsChecked==false,"Default checkbox wrong");VerifyNodes(w);
     string modelBefore=Json(Get<cRccdColumnCrossSection>(w,"last_drawing"));string area=Control<TextBlock>(w,"lblArea").Text;
     var pending=Get<cRccdColumnCrossSection>(w,"last_drawing").Bars.First().Position;Set(w,"pending_point",pending);
     if(column.section_type==1)Render(w,Path.Combine(output,"rectangle-notes-off.png"));
     toggle.IsChecked=true;w.UpdateLayout();Pump();
     var notes=Get<D.KCS_DrawingObjectData>(w,"section_notes");Check(notes!=null&&notes.Count>0,"No notes type "+column.section_type+": "+Control<TextBlock>(w,"lblInputError").Text);
     var labels=notes.OfType<D.cSTR_DrawingText>().Select(t=>t.text_string).ToList();
     Check(labels.Contains("S1")&&labels.Contains("1"),"Missing marks");Check(labels.Any(s=>s.Contains("150")),"Stirrup spacing did not use project config");
     Check(labels.Any(s=>s.Contains("12")),"Notes use display diameter instead of real 12");
     Check(Json(Get<cRccdColumnCrossSection>(w,"last_drawing"))==modelBefore&&Control<TextBlock>(w,"lblArea").Text==area,"Checkbox changed model/area");
     Check(Object.ReferenceEquals(Get<C.cSTR_Point>(w,"pending_point"),pending),"Toggle lost pending closed tie");VerifyNodes(w);
     Set(w,"pending_point",null);Call(w,"Render_Preview");Render(w,Path.Combine(output,"type-"+column.section_type+"-notes-on.png"));
     var visual=Get<DrawingVisual>(w,"section_visual");var view=Control<FrameworkElement>(w,"sectionPreview");
     Check(visual.ContentBounds.Left>=-1&&visual.ContentBounds.Top>=-1&&visual.ContentBounds.Right<=view.ActualWidth+1&&visual.ContentBounds.Bottom<=view.ActualHeight+1,"Notes clipped by viewport type "+column.section_type+" "+visual.ContentBounds+" / "+view.RenderSize);
     Control<ComboBox>(w,"cboBarDiameter").SelectedItem=20;Pump();
     notes=Get<D.KCS_DrawingObjectData>(w,"section_notes");Check(notes.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string.Contains("20")),"Notes stale after diameter edit");VerifyNodes(w);
     var draft=(cRccdColumnRebar)Call(w,"Read_Settings");Check(draft.bars.D_Fi1==20&&draft.bars.E_Fi2==18,"Preview overwrote diameters");
     toggle.IsChecked=false;Pump();Check(!Leaves(visual.Drawing).OfType<GeometryDrawing>().Any(g=>g.Geometry is EllipseGeometry&&g.Pen!=null&&g.Pen.Brush.ToString()==Brushes.White.ToString()),"Annotation tags remain after toggle off");VerifyNodes(w);
     Check(Json(column)==before,"Input column mutated before complete");
    }finally{w.Close();}
   }
   // Manual ties are included in the same section notes as the dossier.
   var rectangle=p.columns[0];var rebar=rectangle.reinforcement.Single(x=>x.level_id==story.id);
   rebar.custom_ties=new List<cRccdSectionTie>{new cRccdSectionTie{direction=2,type=1,bar1=2,bar2=4},new cRccdSectionTie{direction=1,type=1,bar1=2,bar2=4}};
   var svc=new clsRccdDrawingService();string original=Json(rectangle);var manual=svc.Build_Section_Notes(rectangle,story,rebar,cfg,general);
   Check(manual!=null&&svc.msg_error.Count==0,"Manual notes failed");Check(manual.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="S4"),"Closed tie annotation absent");Check(Json(rectangle)==original,"Notes mutated manual ties");
   var explodedCfg=cfg;explodedCfg.Is_Stirrup_Explode=true;var explodedNotes=svc.Build_Section_Notes(rectangle,story,rebar,explodedCfg,general);explodedCfg.Is_Stirrup_Explode=false;var plainNotes=svc.Build_Section_Notes(rectangle,story,rebar,explodedCfg,general);Check(Json(explodedNotes)==Json(plainNotes),"Exploded stirrup tags leaked into editor");
   var targets=p.columns.Select(c=>Tuple.Create(c.id,story.id)).ToList();var batch=new vColumnRebar(p.columns,p.stories,targets,cfg,general){Left=-15000,Top=0,WindowStartupLocation=WindowStartupLocation.Manual,ShowInTaskbar=false,ShowActivated=false};
   try{batch.Show();Pump();Control<CheckBox>(batch,"chkShowNotes").IsChecked=true;Pump();Check(Get<D.KCS_DrawingObjectData>(batch,"section_notes")!=null,"Batch notes failed");}finally{batch.Close();}
   Console.WriteLine("PASS: "+checks+" checks. Four types, 22 mm markers, actual diameters/area preserved, live notes, project spacing, manual ties, batch and hit testing.");
  }finally{foreach(Window w in app.Windows.Cast<Window>().ToArray())w.Close();app.Shutdown();}
 }
}
