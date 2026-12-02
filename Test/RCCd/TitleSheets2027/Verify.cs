using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using kcs_rcb_core;
using kcs_rccd_core;
using kcs_rccd_oda_2026;
using kcs_common_oda;
using D = kcs_drawingvisual.clsSYS_TYPE;
class Verify {
 static void Check(bool ok, string text) { if (!ok) throw new Exception(text); Console.WriteLine(text); }
 static T Wait<T>(Task<T> work) {
   var frame = new DispatcherFrame();
   work.GetAwaiter().OnCompleted(()=>frame.Continue=false);
   if(!work.IsCompleted) Dispatcher.PushFrame(frame);
   return work.GetAwaiter().GetResult();
 }
 [STAThread] static int Main(string[] args) {
   try { Run(args[0]); return 0; } catch(Exception e) { Console.Error.WriteLine(e); return 1; } finally { ctrODA_Object.ShutdownOda(); }
 }
 static void Run(string root) {
  var app=new System.Windows.Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
  System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new kcs_rccd_app.MainWindow();
  var fixture=Path.Combine(root,"fixtures");
  var json=JObject.Parse(File.ReadAllText(Path.Combine(fixture,"Hai-to-co-ten-va-so.rcb26")));
  var title=json["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
  title.SavedXrefPath=null; title.SavedXrefDefinition=null; title.FrameScale=25; title.DrawingName="CHI TIẾT CỘT"; title.DrawingNumberPrefix="KC-";
  var adapter=new clsRccdTitleDwg(); var errors=new List<string>();
  var read=Wait(adapter.Read_Dwg(Path.Combine(fixture,"Khung-ten.dwg"),errors));
  Check(read!=null && read.Count>0,"DWG read "+string.Join(" / ",errors));
  bool busy=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e=>e.Port==20032);
  if(busy){
   Check(Wait(adapter.Pick_Title_Block(errors))==null && errors.Count>0,"Busy KSD endpoint handled "+string.Join(" / ",errors));
  } else using(var host=new clsRCB_CadConnection(true)){
   Check(Wait(host.Start_Receiving(errors)),"Test KSD listener "+string.Join(" / ",errors));
   bool cancelled=false;
   host.Title_Block_Requested += async id=>{await host.Send_Title_Block(cancelled?null:read,id,cancelled?"cancelled":"ok","");};
   var picked=Wait(adapter.Pick_Title_Block(errors)) as cSTR_RCB_TitleBlockDrawing;
   Check(picked!=null && picked.EmbeddedDwg.SequenceEqual(((cSTR_RCB_TitleBlockDrawing)read).EmbeddedDwg),"KSD selection via simulated host "+string.Join(" / ",errors));
   cancelled=true; Check(Wait(adapter.Pick_Title_Block(errors))==null && errors.Count==0,"KSD cancel");
  }
  var files=new clsRccdProjectFile(); cRccdProjectData project=null;
  Check(files.Load_Project(@"D:\dinhdat_2027\Test\RCCd\EndAnchor2027\old-format.rccd26", ref project), "Old file "+string.Join(" / ",files.msg_error));
  var service=new clsRccdDrawingService();
  Check(project.title_block==null && service.Build_Drawing_Pages(project).Count>0,"Legacy pages");
  project.title_block=title; project.sheet_factors=new List<decimal>{1,1.1m};
  var projectFile=Path.Combine(root,"Columns.rccd26");
  Check(files.Save_Project(projectFile,project),"Save "+string.Join(" / ",files.msg_error));
  Check(files.Load_Project(projectFile,ref project) && project.sheet_factors[1]==1.1m && project.title_block.EmbeddedDwg.SequenceEqual(title.EmbeddedDwg),"Reopen project "+string.Join(" / ",files.msg_error));
  var method=ui.GetType().GetMethod("Open_Project_Ex_Load",BindingFlags.Instance|BindingFlags.NonPublic);
  Check((bool)method.Invoke(ui,new object[]{projectFile}),"Main open");
  ui.GetType().GetMethod("Edit_Title_Block",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{null,null});
  var editor=((System.Windows.Controls.ContentControl)ui.FindName("titleEditorHost")).Content;
  Check(editor!=null,"Main editor opens");
  var apply=ui.GetType().GetMethod("Apply_Title_Block",BindingFlags.Instance|BindingFlags.NonPublic);
  var factors=(System.Windows.Controls.TextBox)((FrameworkElement)editor).FindName("txtSheetFactors");
  Check(Wait((Task<bool>)apply.Invoke(ui,new object[]{title})),"Main apply");
  var savedTitle=ui.GetType().GetField("project_title",BindingFlags.Instance|BindingFlags.NonPublic);
  var cache=ui.GetType().GetField("drawing_output",BindingFlags.Instance|BindingFlags.NonPublic);
  var oldTitle=savedTitle.GetValue(ui); var oldCache=cache.GetValue(ui);
  factors.Text="0.01";
  Check(!Wait((Task<bool>)apply.Invoke(ui,new object[]{title})) && object.ReferenceEquals(oldTitle,savedTitle.GetValue(ui)) && object.ReferenceEquals(oldCache,cache.GetValue(ui)),"Invalid edit preserved accepted title and cache");
  for(int mode=1;mode<=3;mode++){
    var cfg=project.drawing_config; cfg.Draw_Method=mode; project.drawing_config=cfg;
    var pages=service.Build_Drawing_Pages(project);
    Check(pages!=null && pages.Count>0,"Mode "+mode+" "+string.Join(" / ",service.msg_error));
    var sheets=service.TitleSheets;
    for(int i=0;i<sheets.Count;i++){
     var sh=sheets[i]; var visual=clsRccdDrawingAdapter.Convert_To_Visual(sh.Contents);
     var bounds=kcs_drawingvisual.molFunc.Get_Bounds(visual);
     foreach(var label in visual.OfType<D.cSTR_DrawingText>()) bounds.Union(label.Get_Bounds());
     var allowed=sh.Region; allowed.Inflate(.001,.001);
     if(!allowed.Contains(bounds))throw new Exception("Detail outside region "+bounds+" "+allowed);
     if(!sh.Fields.OfType<D.cSTR_DrawingText>().Any(x=>x.text_string=="KC-"+(title.DrawingStartNumber+i).ToString("D2")))throw new Exception("Wrong number");
     if(i==1 && Math.Abs((double)(sh.Width/sheets[0].Width)-1.1)>0.00001)throw new Exception("Scale");
    }
    if(mode!=2)continue;
    Check(sheets.Count>1,"Multiple sheets "+sheets.Count);
    foreach(bool link in new[]{false,true}){
     var output=Path.Combine(root,link?"XREF.dwg":"Block.dwg");
     Check(adapter.Export_Dwg(output,project.title_block,sheets,link,link,errors),"Export "+output+" "+string.Join(" / ",errors));
     using(var view=new ctrODA_Object()){
      Check(Wait(view.OpenFileAsync(output,false)),"DWG reopen");
      var xrefs=view.GetXrefs();
      var blocks=view.ReadModelSpaceEntities().Where(e=>{string name=null; return view.TryGetBlockReferenceDisplayNameByHandle(e.Handle,ref name) && (name.StartsWith("RCCd_KhungTen",StringComparison.OrdinalIgnoreCase) || xrefs.Any(r=>r.Name==name));}).ToList();
      if(link)Check(xrefs.Count==1 && xrefs[0].ReferenceCount==sheets.Count && File.Exists(Path.Combine(root,xrefs[0].StoredPath)),"XREF placements="+xrefs[0].ReferenceCount+" path="+xrefs[0].StoredPath);
      else Check(blocks.Count==sheets.Count && xrefs.Count==0,"Block placements="+blocks.Count);
      var originsForFrames=cRccdTitleSheet.Get_Origins(sheets,link);
      var boundaries=view.ReadModelSpaceEntities().Where(e=>e.TypeName.IndexOf("Reference",StringComparison.OrdinalIgnoreCase)>=0).Select(e=>{
        var points=view.ExtractDrawingEntities(new string[]{e.Handle}).Where(v=>v.Kind==OdaExtractedEntityKind.Line || (v.Kind==OdaExtractedEntityKind.Polyline && !v.Bulges.Any(b=>Math.Abs(b)>0.000001))).SelectMany(v=>v.Kind==OdaExtractedEntityKind.Polyline && v.VertexPoints.Count>=2?v.VertexPoints:v.Points).ToList();
        return new double[]{points.Min(v=>v.X),points.Min(v=>v.Y),points.Max(v=>v.X),points.Max(v=>v.Y)};
      }).ToList();
      for(int j=0;j<sheets.Count;j++){
       var sheet=sheets[j]; double fx=(double)(originsForFrames[j].X+sheet.Frame.insertPoint.X), fy=(double)(originsForFrames[j].Y+sheet.Frame.insertPoint.Y);
       if(!boundaries.Any(b=>Math.Abs(b[0]-fx)<0.2 && Math.Abs(b[1]-fy)<0.2 && Math.Abs(b[2]-fx-(double)sheet.Width)<0.2 && Math.Abs(b[3]-fy-(double)sheet.Height)<0.2))throw new Exception("Native frame bounds sheet "+j+" expected "+fx+","+fy+" "+sheet.Width+"x"+sheet.Height+" first actual "+string.Join(",", boundaries.First()));
      }
      var texts=view.ExtractDrawingEntities().Where(e=>e.Kind==OdaExtractedEntityKind.Text).ToList();
      var origins=cRccdTitleSheet.Get_Origins(sheets,link);
      for(int j=0;j<sheets.Count;j++){
       string number="KC-"+(title.DrawingStartNumber+j).ToString("D2");
       var actual=texts.Single(x=>x.Text==number);
       var expected=sheets[j].Fields.OfType<D.cSTR_DrawingText>().Single(x=>x.text_string==number);
       if(Math.Abs(actual.Points[0].X-(double)(expected.insertPoint.X+origins[j].X))>.05 || Math.Abs(actual.Points[0].Y-(double)(expected.insertPoint.Y+origins[j].Y))>.05)throw new Exception("Field position "+number+" actual="+actual.Points[0].X+","+actual.Points[0].Y+" expected="+(expected.insertPoint.X+origins[j].X)+","+(expected.insertPoint.Y+origins[j].Y));
      }
      Check(texts.Count>sheets.Count,"DWG detail, numbers and coordinates");
     }
    }
  }
  var tagFixture=Path.Combine(fixture,"Hai-to-tu-dien.rcb26");
  var tagged=JObject.Parse(File.ReadAllText(tagFixture))["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
  tagged.FrameScale=25; tagged.DrawingName="CHI TIẾT CỘT"; tagged.DrawingNumberPrefix="VC-";
  project.title_block=tagged;
  Check(tagged.UseDrawingTags && clsRCB_TitleBlockLayout.Validate_Fields(tagged,errors),"ATT fields "+string.Join(" / ",errors));
  Check(service.Build_Drawing_Pages(project)!=null && service.TitleSheets[0].Fields.OfType<D.cSTR_DrawingText>().Any(x=>x.text_string=="CHI TIẾT CỘT"),"ATT preview");
  var tagFile=Path.Combine(root,"Tags.dwg");
  Check(adapter.Export_Dwg(tagFile,tagged,service.TitleSheets,false,false,errors),"ATT export "+string.Join(" / ",errors));
  using(var tagView=new ctrODA_Object()){
    Check(Wait(tagView.OpenFileAsync(tagFile,false)) && tagView.ExtractDrawingEntities().Any(x=>x.Text=="CHI TIẾT CỘT"),"Reopen native ATT template with RCCd fields");
  }
  var baseRegion=title.Config.drawing_space;
  decimal x1=baseRegion.X1, y1=baseRegion.Y1, x2=baseRegion.X2, y2=baseRegion.Y2;
  decimal sourceScale=title.SourceBounds.Get_Dx()/title.Config.outer_frame.Get_Dx();
  Func<decimal,decimal,kcs_common.clsSYS_TYPE.cSTR_Point> point=(x,y)=>new kcs_common.clsSYS_TYPE.cSTR_Point(title.SourceBounds.X1+x*sourceScale,title.SourceBounds.Y1+y*sourceScale);
  var l=new List<kcs_common.clsSYS_TYPE.cSTR_Point>{point(x1,y1),point(x2-30,y1),point(x2-30,y1+40),point(x2,y1+40),point(x2,y2),point(x1,y2)};
  var concave=molFunc_RCB_TitleBlock.Set_Title_Block_Region(title,"drawing_space",l,errors);
  Check(concave!=null && concave.DrawingSpaceContour.Count>=6,"L shape contour "+string.Join(" / ",errors));
  project.title_block=concave;
  concave.Config.scale_for_plan=1.2m;
  Check(service.Build_Drawing_Pages(project)!=null && Math.Abs(service.TitleSheets[0].Region.Width-(double)((x2-x1)*25m*1.2m))<0.001,"L shape bounding rectangle and template factor");
 }
}
