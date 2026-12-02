using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using kcs_rcb_core;
using kcs_rccd_oda_2026;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
class InspectTitle {
 static T Wait<T>(Task<T> t){var frame=new DispatcherFrame();t.GetAwaiter().OnCompleted(()=>frame.Continue=false);if(!t.IsCompleted)Dispatcher.PushFrame(frame);return t.GetAwaiter().GetResult();}
 [STAThread]static int Main(string[] args){
 try{
  var app=new System.Windows.Application();kcs_common.clsKCS_Config.KCS_Config_Default();
  var errors=new List<string>();var reader=new clsRccdTitleDwg();
  var drawing=Wait(reader.Read_Dwg(args[1],errors));
  if(drawing==null)throw new Exception(string.Join("/",errors));
  Console.WriteLine("Objects "+drawing.Count+" "+string.Join(" / ",drawing.GroupBy(x=>x.GetType().Name).Select(g=>g.Key+"="+g.Count())));
  var title=molFunc_RCB_TitleBlock.Build_Title_Block(drawing,C.ENUM_PageSize.A3,errors);
  if(title==null)throw new Exception(string.Join("/",errors));
  Console.WriteLine("Bounds "+JsonConvert.SerializeObject(title.SourceBounds));
  Console.WriteLine("Config "+JsonConvert.SerializeObject(title.Config));
  Console.WriteLine("Tags "+string.Join(",",molFunc_RCB_TitleBlock.Get_Title_Block_Tags(title,errors)));
  var methods=typeof(molFunc_RCB_TitleBlock);
  var lines=(List<C.cSTR_Line>)methods.GetMethod("Build_Title_Block_Ex_Get_Lines",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{drawing});
  var regions=(List<List<C.cSTR_Point>>)methods.GetMethod("Find_Drawing_Space_Ex_Closed_Regions",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{lines});
  File.WriteAllText(Path.Combine(args[0],"SourceLines.json"),JsonConvert.SerializeObject(lines,Formatting.Indented));
  File.WriteAllText(Path.Combine(args[0],"SourceRegions.json"),JsonConvert.SerializeObject(regions,Formatting.Indented));
  Console.WriteLine("Lines "+lines.Count+" Regions "+regions.Count);
  title.FrameScale=25;title.DrawingName="CHI TIẾT CỘT";
  var editor=new kcs_rccd_app.ucRccdTitleBlockEditor(title,null,null,t=>Task.FromResult(true));
  var prepared=(cSTR_RCB_TitleBlockData)editor.GetType().GetField("titleBlock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(editor);
  Console.WriteLine("Editor prepared UseTags="+prepared.UseDrawingTags+" NameTag="+prepared.DrawingNameTag+" NumberTag="+prepared.DrawingNumberTag+" Baselines="+string.Join(",",prepared.AttributeBaselines.Keys));
  var valid=clsRCB_TitleBlockLayout.Validate_Fields(prepared,errors);
  Console.WriteLine("ValidateFields="+valid+" "+string.Join("/",errors));
  var fields=clsRCB_TitleBlockLayout.Create_Fields(prepared,1);
  Console.WriteLine("Fields="+string.Join(" / ",fields.OfType<D.cSTR_DrawingText>().Select(t=>t.text_string)));
  foreach(var f in fields.OfType<D.cSTR_DrawingText>()){
   var region=molFunc_RCB_TitleBlock.Find_Drawing_Space(title,f.insertPoint,errors);
   Console.WriteLine("Pick at generated field '"+f.text_string+"' "+f.insertPoint.X+","+f.insertPoint.Y+" => "+(region==null?string.Join("/",errors):JsonConvert.SerializeObject(region)));
  }



  title.UseDrawingTags=false;
  foreach(var field in fields.OfType<D.cSTR_DrawingText>()){
   string target=field.text_string=="CHI TIẾT CỘT"?"tbv_space":"sbv_space";
   var picked=kcs_rccd_core.clsRccdTitleBlockSelection.Pick_Region(title,target,field.insertPoint,errors);
   if(picked==null)throw new Exception("RCCd real file pick "+target+" "+string.Join("/",errors));
   title=picked;Console.WriteLine("PASS real DWG "+target+" closed pick "+JsonConvert.SerializeObject(target=="tbv_space"?title.Config.tbv_space:title.Config.sbv_space));
  }
  var space=new List<C.cSTR_Point>{new C.cSTR_Point(1000,500),new C.cSTR_Point(27000,500),new C.cSTR_Point(27000,21500),new C.cSTR_Point(1000,21500)};
  title=molFunc_RCB_TitleBlock.Set_Title_Block_Region(title,"drawing_space",space,errors);
  if(!molFunc_RCB_TitleBlock.Validate_Title_Block(title,errors))throw new Exception("Validation "+string.Join("/",errors));
  var realUi=new kcs_rccd_app.ucRccdTitleBlockEditor(title,null,null,t=>Task.FromResult(true));
  var numberButton=(System.Windows.Controls.Button)realUi.FindName("btnPickDrawingNumber");
  numberButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
  var numberPoint=fields.OfType<D.cSTR_DrawingText>().Single(t=>t.text_string=="1").insertPoint;
  realUi.GetType().GetMethod("preview_Mouse_Picked",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(realUi,new object[]{numberPoint});
  var accepted=(cSTR_RCB_TitleBlockData)realUi.GetType().GetField("titleBlock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(realUi);
  if((int)realUi.GetType().GetField("pickMode",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(realUi)!=0 || accepted.DrawingNumberContour.Count!=4)throw new Exception("Real editor did not accept closed cell");
  Console.WriteLine("PASS real DWG editor picks number directly while closed-cell mode stays selected");
  if(!clsRCB_TitleBlockLayout.Validate_Fields(accepted,errors))throw new Exception("Fields "+string.Join("/",errors));
  File.WriteAllText(Path.Combine(args[0],"InspectedTitle.json"),JsonConvert.SerializeObject(accepted));
  Console.WriteLine("PASS real DWG selected fields validate for saving and export");
  return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{kcs_common_oda.ctrODA_Object.ShutdownOda();}
 }
}
