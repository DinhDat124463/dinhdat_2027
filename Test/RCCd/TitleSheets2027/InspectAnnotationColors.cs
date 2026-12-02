using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rccd_core;
using kcs_common_oda;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
class InspectAnnotationColors {
 static T Wait<T>(Task<T> task){var frame=new DispatcherFrame();task.GetAwaiter().OnCompleted(()=>frame.Continue=false);if(!task.IsCompleted)Dispatcher.PushFrame(frame);return task.GetAwaiter().GetResult();}
 static string Geometry(object data){var token=JToken.Parse(JsonConvert.SerializeObject(data));foreach(var property in ((JContainer)token).Descendants().OfType<JProperty>().Where(p=>p.Name=="stroke_color"||p.Name=="color_index_cad").ToList())property.Remove();return token.ToString(Formatting.None);}
 [STAThread] static int Main(string[] args){try{Run(args[0]);return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{ctrODA_Object.ShutdownOda();}}
 static void Run(string root){
  new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new kcs_rccd_app.MainWindow();var files=new clsRccdProjectFile();cRccdProjectData project=null;
  if(!files.Load_Project(Path.Combine(root,"Columns.rccd26"),ref project))throw new Exception(string.Join("/",files.msg_error));
  string phase=Environment.GetEnvironmentVariable("ANN_PHASE")??"after";
  var service=new clsRccdDrawingService();var details=service.Build_Preview_Details(project);
  var section=details.Values.First().First().Section_Objects;
  var geometryPath=Path.Combine(root,"Annotations-Geometry-before.json");var nativePages=service.Build_Drawing_Pages(project);
  var geometry=Geometry(new{Preview=details,Sheets=service.TitleSheets.Select(s=>s.Contents).ToArray()});
  if(phase=="before")File.WriteAllText(geometryPath,geometry);
  else if(File.ReadAllText(geometryPath)!=geometry)throw new Exception("Unexpected geometry/layer/text change");
  else Console.WriteLine("Geometry, text, layers and layout unchanged across preview and dossier.");
  Console.WriteLine("Preview strokes: "+string.Join("; ",section.Where(o=>o.layer==C.ENUM_DrawingObjectLayer.CHI||o.layer==C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE).GroupBy(o=>o.GetType().Name+"/"+o.layer+"/"+o.stroke_color+"/ACI="+o.color_index_cad).Select(g=>g.Key+":"+g.Count())));
  var view=new kcs_drawingvisual.ctrDrawingVisual();view.Measure(new Size(850,650));view.Arrange(new Rect(0,0,850,650));view.UpdateLayout();view.config_isWithThickness=false;view.Set_DrawingObjectData(section);
  Rect bounds=Rect.Empty;foreach(var item in section)bounds.Union(item.Get_Bounds());
  view.Zoom_Window((decimal)bounds.Left,(decimal)bounds.Top,(decimal)bounds.Right,(decimal)bounds.Bottom,60);view.Draw();
  var bitmap=new RenderTargetBitmap(850,650,96,96,PixelFormats.Pbgra32);var bg=new DrawingVisual();using(var dc=bg.RenderOpen())dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(18,29,65)),null,new Rect(0,0,850,650));bitmap.Render(bg);bitmap.Render(view.SYS_DrawingVisual);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var output=File.Create(Path.Combine(root,"Annotations-"+phase+".png")))encoder.Save(output);
  if(phase!="before"){
   foreach(var target in section.Where(o=>o.layer==C.ENUM_DrawingObjectLayer.CHI&&(o is D.cSTR_DrawingLine||o is D.cSTR_DrawingPolyline)||o.layer==C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE&&o is D.cSTR_DrawingCircle))if(target.stroke_color!=C.Get_ColorIndex_byLayer(C.ENUM_DrawingObjectLayer.DIM)||target.color_index_cad!=8)throw new Exception("Annotation does not match DIM color");
   foreach(bool link in (Environment.GetEnvironmentVariable("ANN_RENDER_ONLY")=="1"?new bool[0]:new[]{false,true})){
    string dwg=Path.Combine(root,"Annotations-"+(link?"XREF":"Block")+".dwg");var errors=new List<string>();var adapter=new kcs_rccd_oda_2026.clsRccdTitleDwg();
    if(!adapter.Export_Dwg(dwg,project.title_block,service.TitleSheets.Take(1).ToList(),false,link,errors))throw new Exception(string.Join("/",errors));
    using(var cad=new ctrODA_Object()){
     if(!Wait(cad.OpenFileAsync(dwg,false)))throw new Exception(Convert.ToString(cad.LastError));
     var all=cad.ExtractDrawingEntities();var targets=all.Where(e=>(e.LayerName==C.Get_CAD_Layer_Ex(C.ENUM_DrawingObjectLayer.CHI)&& (e.Kind==OdaExtractedEntityKind.Line||e.Kind==OdaExtractedEntityKind.Polyline))||(e.LayerName==C.Get_CAD_Layer_Ex(C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)&&e.Kind==OdaExtractedEntityKind.Circle)).ToList();
     Console.WriteLine((link?"XREF":"Block")+" exported annotations: "+string.Join("; ",targets.GroupBy(e=>e.LayerName+"/ACI="+e.ColorIndex).Select(g=>g.Key+":"+g.Count())));
     // Level-symbol block strokes remain independent from rebar leader annotations.
     if(!targets.Any(e=>e.LayerName==C.Get_CAD_Layer_Ex(C.ENUM_DrawingObjectLayer.CHI)&&e.ColorIndex==8)||!targets.Any(e=>e.LayerName==C.Get_CAD_Layer_Ex(C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)&&e.ColorIndex==8))throw new Exception("DWG missing gray annotations on original layers");
    }
   }
  }
  ui.Close();
 }
}


