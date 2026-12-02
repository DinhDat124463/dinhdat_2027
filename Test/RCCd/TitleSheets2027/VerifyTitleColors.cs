using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using kcs_rccd_app;
using kcs_rccd_core;
using kcs_rcb_core;
using kcs_common_oda;
using D=kcs_drawingvisual.clsSYS_TYPE;
using C=kcs_common.clsSYS_TYPE;
using V=kcs_common.clsSYS_VAR;
class VerifyTitleColors {
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static int checks;
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
 static object Field(object host,string name){return host.GetType().GetField(name,F).GetValue(host);}
 static void Set(object host,string name,object value){host.GetType().GetField(name,F).SetValue(host,value);}
 static object Call(object host,string name,params object[] args){var m=host.GetType().GetMethod(name,F);return m.Invoke(host,m.GetParameters().Select((p,i)=>i<args.Length?args[i]:Type.Missing).ToArray());}
 static T Wait<T>(Task<T> task){
  var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};var limit=DateTime.UtcNow.AddSeconds(60);
  timer.Tick+=(s,e)=>{if(task.IsCompleted||DateTime.UtcNow>limit)frame.Continue=false;};
  timer.Start();if(!task.IsCompleted)Dispatcher.PushFrame(frame);timer.Stop();
  if(!task.IsCompleted)throw new Exception("Timeout");return task.GetAwaiter().GetResult();
 }
 static List<cRccdTitleSheet> Sheets(MainWindow ui){var cache=Field(ui,"drawing_output");return (List<cRccdTitleSheet>)cache.GetType().GetField("Sheets").GetValue(cache);}
 static cSTR_RCB_TitleBlockData Title(MainWindow ui){return (cSTR_RCB_TitleBlockData)Field(ui,"project_title");}
 static void Colors(D.KCS_DrawingObjectData drawing,string label){
  var names=drawing.OfType<D.cSTR_DrawingText>().Where(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_TEN).ToList();
  var numbers=drawing.OfType<D.cSTR_DrawingText>().Where(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_SO).ToList();
  Check(names.Count>0 && names.All(t=>t.stroke_color==C.ENUM_Color.Blue && t.color_index_cad==256),label+" name blue and CAD ByLayer");
  Check(numbers.Count>0 && numbers.All(t=>t.stroke_color==C.ENUM_Color.Red && t.color_index_cad==256),label+" number red and CAD ByLayer");
 }
 static IEnumerable<Color> GlyphColors(Drawing drawing){
  var glyph=drawing as GlyphRunDrawing;
  if(glyph!=null && glyph.ForegroundBrush is SolidColorBrush)yield return ((SolidColorBrush)glyph.ForegroundBrush).Color;
  var group=drawing as DrawingGroup;
  if(group!=null)foreach(var child in group.Children)foreach(var c in GlyphColors(child))yield return c;
 }
 static void Screen(kcs_drawingvisual.ctrDrawingVisual view,string label){
  var colors=GlyphColors(view.SYS_DrawingVisual.Drawing).ToList();
  Check(colors.Contains(System.Windows.Media.Colors.Blue),label+" rendered blue glyphs");
  Check(colors.Contains(System.Windows.Media.Colors.Red),label+" rendered red glyphs");
 }
 static void Export(string root,MainWindow ui,bool xref,string fixture){
  string file=Path.Combine(root,"TitleColors-"+fixture+"-"+xref+"-"+Guid.NewGuid().ToString("N")+".dwg");
  var errors=new List<string>();var adapter=new kcs_rccd_oda_2026.clsRccdTitleDwg();
  Check(adapter.Export_Dwg(file,Title(ui),Sheets(ui).Take(1).ToList(),false,xref,errors),"Export "+fixture+" "+(xref?"XREF":"Block")+" "+string.Join("/",errors));
  using(var viewer=new ctrODA_Object()){
   Check(Wait(viewer.OpenFileAsync(file,false)),"Open exported color DWG");
   var layers=viewer.GetLayerInfos();
   Check(layers.Single(l=>l.Name==V.SYS_L_TEXT_BANVE_TEN).ColorIndex==5,"Name layer blue ACI 5");
   Check(layers.Single(l=>l.Name==V.SYS_L_TEXT_BANVE_SO).ColorIndex==1,"Number layer red ACI 1");
   Check(layers.Single(l=>l.IsCurrent).Name=="0","Export restores current layer");
   var fields=viewer.ExtractDrawingEntities().Where(e=>e.Kind==OdaExtractedEntityKind.Text && (e.LayerName==V.SYS_L_TEXT_BANVE_TEN || e.LayerName==V.SYS_L_TEXT_BANVE_SO)).ToList();
   Check(fields.Count>=2 && fields.All(f=>f.ColorIndex==256),"Exported TEXT uses ByLayer, not original ATT color");
   var expectedFields=Sheets(ui)[0].Fields.OfType<D.cSTR_DrawingText>().Where(f=>!string.IsNullOrWhiteSpace(f.text_style_cad)).ToList();
   foreach(var expected in expectedFields){
    var actual=fields.First(f=>f.Text==expected.text_string);
    var expectedStyle=expected.text_style_cad;
    
    Check(actual.TextStyleName==expectedStyle,"Export keeps original text style for "+expected.text_string+" actual="+actual.TextStyleName+" expected="+expectedStyle);
   }
  }
 }
 [STAThread] static int Main(string[] args){try{Run(args[0]);Console.WriteLine("CHECKS "+checks);return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{ctrODA_Object.ShutdownOda();}}
 static void Run(string root){
  var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new MainWindow();Check((bool)Call(ui,"Open_Project_Ex_Load",Path.Combine(root,"Columns.rccd26")),"Open manual fixture");
  Set(ui,"is_drawing_mode",true);Call(ui,"Change_Drawing_Mode_Ex_Update_View");
  var view=(kcs_drawingvisual.ctrDrawingVisual)ui.FindName("drawingOutput");
  view.Measure(new Size(900,600));view.Arrange(new Rect(0,0,900,600));view.UpdateLayout();
  Check((bool)Call(ui,"Refresh_Drawing_Output",true),"Build dossier");
  foreach(bool tagged in new[]{false,true}){
   if(tagged){
    var title=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(root,"fixtures","Hai-to-tu-dien.rcb26")))["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
    title.FrameScale=25;title.DrawingName="CHI TIẾT CỘT";title.DrawingNumberPrefix="KC-";title.DrawingStartNumber=3;
    Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",title)),"Apply ATT fixture");
   }
   var current=Title(ui);string original=current.SourceDrawingJson;
   var sheet=Sheets(ui)[0];
   Colors(sheet.Fields,"Native fields");Colors(sheet.PreviewFrame,"Sheet preview");
   Colors(cRccdTitleSheet.Render_Title_Preview(current),"Settings preview");
   var editor=new ucRccdTitleBlockEditor(current,null,null,null,25);
   var editorView=(kcs_drawingvisual.ctrDrawingVisual)editor.FindName("preview");
   editorView.Measure(new Size(900,600));editorView.Arrange(new Rect(0,0,900,600));editorView.UpdateLayout();editorView.Draw(true);
   Screen(editorView,"Settings");
   view.Zoom_Window(0,0,sheet.Width,sheet.Height,30);view.Draw();Screen(view,"Dossier");
   var panel=(ucRccdDrawingTitleEditor)ui.FindName("drawingTitleEditor");
   ((TextBox)panel.FindName("txtDrawingName")).Text="CHI TIẾT VÁCH";
   ((TextBox)panel.FindName("txtDrawingStartNumber")).Text="12";
   Check(Wait(panel.Commit_Changes()),"Commit quick title fields");
   Colors(Sheets(ui)[0].Fields,"Quick edit");
   Screen(view,"Quick redraw");
   Check(Title(ui).SourceDrawingJson==original,"Original title template stays unchanged");
   V.SYS_L_TEXT_BANVE_TEN="COLOR_TEST_NAME";V.SYS_L_TEXT_BANVE_SO="COLOR_TEST_NUMBER";
   Export(root,ui,false,tagged?"ATT":"Plain");Export(root,ui,true,tagged?"ATT":"Plain");
  }
  var project=Newtonsoft.Json.JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"));
  var files=new clsRccdProjectFile();string saved=Path.Combine(root,"TitleColors-"+Guid.NewGuid().ToString("N")+".rccd26");
  Check(files.Save_Project(saved,project),"Save colored title project");
  Check((bool)Call(ui,"Open_Project_Ex_Load",saved),"Reopen project");Colors(Sheets(ui)[0].Fields,"Reopened project");
  var first=Sheets(ui)[0];var bounds=Rect.Empty;foreach(var field in first.Fields)bounds.Union(field.Get_Bounds());
  view.Zoom_Window((decimal)bounds.Left,(decimal)bounds.Top,(decimal)bounds.Right,(decimal)bounds.Bottom,40);view.Draw();
  var bitmap=new RenderTargetBitmap(900,600,96,96,PixelFormats.Pbgra32);bitmap.Render(view.SYS_DrawingVisual);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(Path.Combine(root,"TitleColors.png")))png.Save(stream);
 }
}

