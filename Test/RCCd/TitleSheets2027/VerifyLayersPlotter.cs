using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using kcs_rccd_app;
using kcs_rccd_core;
using kcs_rcb_core;
using kcs_common_oda;
using D=kcs_drawingvisual.clsSYS_TYPE;
using C=kcs_common.clsSYS_TYPE;
using V=kcs_common.clsSYS_VAR;
class VerifyLayersPlotter {
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static int checks;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;Console.WriteLine("PASS "+message);}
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
 static ucRccdTitleBlockEditor Editor(MainWindow ui){Call(ui,"Edit_Title_Block",null,null);return (ucRccdTitleBlockEditor)((ContentControl)ui.FindName("titleEditorHost")).Content;}
 static CheckBox KL(ucRccdTitleBlockEditor editor){return (CheckBox)editor.FindName("chkDrawPlotterDiagonal");}
 static void Apply(ucRccdTitleBlockEditor editor){var done=new TaskCompletionSource<bool>();editor.Applied+=(s,e)=>done.TrySetResult(true);((Button)editor.FindName("btnApply")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(Wait(done.Task),"Apply title settings");}
 static cRccdTitleSheet Sheet(cSTR_RCB_TitleBlockData title){
  return (cRccdTitleSheet)typeof(cRccdTitleSheet).GetMethod("Create_Sheet",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{new cRccdProjectData{title_block=title},0,true});
 }
 static void Layers(cRccdTitleSheet sheet,cSTR_RCB_TitleBlockData title,int number){
  var numberOnly=cRccdTitleSheet.Copy_Title_Fields(title,"",title.DrawingNumberPrefix,number);
  var n=clsRCB_TitleBlockLayout.Create_Fields(numberOnly,number).Count;
  var fields=sheet.Fields.OfType<D.cSTR_DrawingText>().ToList();
  Check(fields.Count>n && n>0,"Both drawing fields exist");
  Check(fields.Take(fields.Count-n).All(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_TEN),"Every name line uses TEXT_BANVE_TEN");
  Check(fields.Skip(fields.Count-n).All(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_SO),"Every number line uses TEXT_BANVE_SO");
  Check(sheet.PreviewFrame.Skip(sheet.PreviewFrame.Count-sheet.Fields.Count).Select(t=>t.layer).SequenceEqual(sheet.Fields.Select(t=>t.layer)),"Preview and native field layers match");
 }
 static void Export(string root,MainWindow ui,bool link,bool enabled){
  string path=Path.Combine(root,"LayersPlotter-"+enabled+"-"+link+"-"+Guid.NewGuid().ToString("N")+".dwg");var errors=new List<string>();
  var adapter=new kcs_rccd_oda_2026.clsRccdTitleDwg();var sheets=Sheets(ui);
  Check(adapter.Export_Dwg(path,Title(ui),sheets,link,link,errors),"Export "+(link?"XREF":"Block")+" KL="+enabled+" "+string.Join("/",errors));
  using(var viewer=new ctrODA_Object()){
   Check(Wait(viewer.OpenFileAsync(path,false)),"Reopen exported DWG");
   var entities=viewer.ExtractDrawingEntities().ToList();
   Check(entities.Count(e=>e.Kind==OdaExtractedEntityKind.Text && e.LayerName==V.SYS_L_TEXT_BANVE_TEN)==sheets.Sum(s=>s.Fields.Count(f=>f.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_TEN)),"DWG uses configured name layer");
   Check(entities.Count(e=>e.Kind==OdaExtractedEntityKind.Text && e.LayerName==V.SYS_L_TEXT_BANVE_SO)==sheets.Sum(s=>s.Fields.Count(f=>f.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_SO)),"DWG uses configured number layer");
   var lines=entities.Where(e=>e.Kind==OdaExtractedEntityKind.Line && e.LayerName==V.SYS_L_Plotter).ToList();
   Check(lines.Count==(enabled?sheets.Count:0),"Exactly one KL per enabled sheet and none when disabled");
   if(enabled){
    var origins=cRccdTitleSheet.Get_Origins(sheets,link);
    for(int i=0;i<sheets.Count;i++){
     var sh=sheets[i];var origin=origins[i];
     Check(lines.Any(l=>l.Points.Count>=2 &&
       Math.Abs(l.Points[0].X-(double)(origin.X+sh.Frame.insertPoint.X))<.0001 &&
       Math.Abs(l.Points[0].Y-(double)(origin.Y+sh.Frame.insertPoint.Y))<.0001 &&
       Math.Abs(l.Points[1].X-(double)(origin.X+sh.Frame.insertPoint.X+sh.Width))<.0001 &&
       Math.Abs(l.Points[1].Y-(double)(origin.Y+sh.Frame.insertPoint.Y+sh.Height))<.0001),"KL spans placed frame "+i);
    }
   }
   Check(link?viewer.GetXrefs().Count==1:viewer.GetXrefs().Count==0,"Expected native frame reference mode");
  }
 }
 [STAThread] static int Main(string[] args){try{Run(args[0]);Console.WriteLine("CHECKS "+checks);return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{ctrODA_Object.ShutdownOda();}}
 static void Run(string root){
  var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui=new MainWindow();
  var empty=new ucRccdTitleBlockEditor();Check(!KL(empty).IsEnabled,"KL disabled until a template exists");
  Check((bool)Call(ui,"Open_Project_Ex_Load",Path.Combine(root,"Columns.rccd26")),"Open manual-region fixture");
  Set(ui,"is_drawing_mode",true);Call(ui,"Change_Drawing_Mode_Ex_Update_View");
  var title=Title(ui);title.DrawPlotterDiagonal=false;
  Check((bool)Call(ui,"Refresh_Drawing_Output",true),"Build dossier");
  Layers(Sheets(ui)[0],title,title.DrawingStartNumber);
  Check(Sheets(ui).All(s=>s.PlotterDiagonal==null),"KL absent by default");
  string source=title.SourceDrawingJson;
  var editor=Editor(ui);Check(KL(editor).IsEnabled && KL(editor).IsChecked==false,"Editor loads KL setting");
  KL(editor).IsChecked=true;KL(editor).IsChecked=false;KL(editor).IsChecked=true;
  var draft=(cSTR_RCB_TitleBlockData)Field(editor,"titleBlock");
  var rendered=cRccdTitleSheet.Render_Title_Preview(draft);
  Check(rendered.OfType<D.cSTR_DrawingLine>().Count(t=>t.layer==C.ENUM_DrawingObjectLayer.Plotter)==1,"Toggling KL yields one preview diagonal");
  Check(!Title(ui).DrawPlotterDiagonal,"Draft toggle does not change project");
  ((Button)editor.FindName("btnCancel")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(!Title(ui).DrawPlotterDiagonal && Sheets(ui).All(s=>s.PlotterDiagonal==null),"Cancel retains original dossier");
  editor=Editor(ui);KL(editor).IsChecked=true;Apply(editor);
  Check(Title(ui).DrawPlotterDiagonal && Sheets(ui).All(s=>s.PlotterDiagonal!=null),"Apply adds KL on every sheet");
  Check(Title(ui).SourceDrawingJson==source,"KL and layer changes preserve original CAD source");
  var old=Sheets(ui).ToList();
  var panel=(ucRccdDrawingTitleEditor)ui.FindName("drawingTitleEditor");
  ((TextBox)panel.FindName("txtDrawingName")).Text="CHI TIẾT VÁCH";
  ((TextBox)panel.FindName("txtDrawingNumberPrefix")).Text="VC-";
  ((TextBox)panel.FindName("txtDrawingStartNumber")).Text="8";
  Check(Wait(panel.Commit_Changes()),"Quick name and number edit");
  Check(Sheets(ui).Select((s,i)=>ReferenceEquals(s.PlotterDiagonal,old[i].PlotterDiagonal) && ReferenceEquals(s.Contents,old[i].Contents)).All(v=>v),"Quick edit preserves KL and all native details");
  Check(Sheets(ui).All(s=>s.PreviewFrame.Contains(s.PlotterDiagonal)),"Quick edit keeps diagonal in preview");
  Layers(Sheets(ui)[0],Title(ui),8);
  var cache=Field(ui,"drawing_output");var screen=(D.KCS_DrawingObjectData)cache.GetType().GetField("HorizontalObjects").GetValue(cache);
  Check(screen.OfType<D.cSTR_DrawingLine>().Count(t=>t.layer==C.ENUM_DrawingObjectLayer.Plotter)==Sheets(ui).Count,"Quick edit keeps all positioned KL objects");

  var files=new clsRccdProjectFile();var project=Newtonsoft.Json.JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"));
  string saved=Path.Combine(root,"LayersPlotter-"+Guid.NewGuid().ToString("N")+".rccd26");
  Check(files.Save_Project(saved,project),"Save project with KL");
  Check((bool)Call(ui,"Open_Project_Ex_Load",saved) && Title(ui).DrawPlotterDiagonal,"Reopen restores KL");
  editor=Editor(ui);Check(KL(editor).IsChecked==true,"Reopened editor restores checkbox");((Button)editor.FindName("btnCancel")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

  V.SYS_L_TEXT_BANVE_TEN="TEST_DRAWING_NAME";V.SYS_L_TEXT_BANVE_SO="TEST_DRAWING_NUMBER";V.SYS_L_Plotter="TEST_PLOTTER";
  Export(root,ui,false,true);Export(root,ui,true,true);
  editor=Editor(ui);KL(editor).IsChecked=false;Apply(editor);
  Check(!Title(ui).DrawPlotterDiagonal && Sheets(ui).All(s=>s.PlotterDiagonal==null),"Disable removes all generated diagonals");
  Export(root,ui,false,false);
  project=Newtonsoft.Json.JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(ui,"Refresh_Drawing_Output_Ex_Snapshot"));
  Check(files.Save_Project(saved,project),"Save disabled KL");cRccdProjectData reloaded=null;
  Check(files.Load_Project(saved,ref reloaded) && !reloaded.title_block.DrawPlotterDiagonal,"Disabled KL persists");

  var same=cRccdTitleSheet.Copy_Title_Fields(Title(ui),"SAME-01","SAME-",1);
  var sameSheet=Sheet(same);Layers(sameSheet,same,1);
  Check(sameSheet.Fields.OfType<D.cSTR_DrawingText>().All(t=>t.text_string=="SAME-01"),"Identical name and number still get different layers");
  var multiline=kcs_common.clsFunc_JSON.JSON_Make_Copy(Title(ui));
  multiline.DrawingName="CHI TIẾT CỘT VÀ VÁCH CÔNG TRÌNH NHÀ Ở DÂN DỤNG";
  multiline.DrawingNumberPrefix="SỐ BẢN VẼ CỘT ";
  multiline.Config.sbv_space=new C.cSTR_Line(multiline.Config.tbv_space.X1,multiline.Config.tbv_space.Y1,multiline.Config.tbv_space.X1+30,multiline.Config.tbv_space.Y1+50);
  var multiSheet=Sheet(multiline);Layers(multiSheet,multiline,multiline.DrawingStartNumber);
  Check(multiSheet.Fields.Count(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_TEN)>1 && multiSheet.Fields.Count(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_SO)>1,"Multiline name and number layer assignment");
  var shifted=kcs_common.clsFunc_JSON.JSON_Make_Copy(Title(ui));
  shifted.DrawPlotterDiagonal=true;shifted.Config.align_h=C.ENUM_TextHAlign.Left;shifted.Config.align_v=C.ENUM_TextVAlign.Middle;shifted.Config.align_offset=12;shifted.FrameScale=50;
  var shiftedSheet=Sheet(shifted);
  Check(shiftedSheet.Frame.insertPoint.X!=0 && shiftedSheet.PlotterDiagonal.start_point.X==shiftedSheet.Frame.insertPoint.X && shiftedSheet.PlotterDiagonal.end_point.X==shiftedSheet.Frame.insertPoint.X+shiftedSheet.Width,"KL respects scale and nonzero frame insertion");

  var tagged=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(root,"fixtures","Hai-to-tu-dien.rcb26")))["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
  tagged.FrameScale=25;tagged.DrawingName="CHI TIẾT CỘT";tagged.DrawingNumberPrefix="KC-";tagged.DrawingStartNumber=1;tagged.DrawPlotterDiagonal=true;
  var taggedSheet=Sheet(tagged);Layers(taggedSheet,tagged,1);
  var tagPreview=cRccdTitleSheet.Render_Title_Preview(tagged);
  Check(tagPreview.OfType<D.cSTR_DrawingText>().Count(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_TEN)==1 && tagPreview.OfType<D.cSTR_DrawingText>().Count(t=>t.layer==C.ENUM_DrawingObjectLayer.TEXT_BANVE_SO)==1,"ATT editor preview uses dedicated field layers");
  Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",tagged)),"Apply ATT title template");
  Export(root,ui,false,true);
 }
}
