using System;using System.IO;using System.Linq;using System.Reflection;using kcs_common_oda;using kcs_rcb_core;
class InspectXrefStyles{
 [STAThread]static int Main(string[] args){try{Run(args[0]);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}finally{ctrODA_Object.ShutdownOda();}}
 static void Run(string root){
 new System.Windows.Application();new kcs_rccd_app.MainWindow();
 var title=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(root,"fixtures","Hai-to-tu-dien.rcb26")))["TitleBlock"].ToObject<cSTR_RCB_TitleBlockData>();
 title.DrawingName="CHI TIẾT";title.DrawingNumberPrefix="KC-";title.DrawingStartNumber=1;
 var fields=clsRCB_TitleBlockLayout.Create_Fields(title,1);
 string template=Path.Combine(root,"InspectXrefStyleTemplate.dwg");
 typeof(kcs_rccd_oda_2026.clsRccdTitleDwg).GetMethod("Write_Template",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{title,template});
 using(var view=new ctrODA_Object()){
 view.CreateNewDrawing(Path.Combine(root,"InspectXrefStyle.dwg"));view.InitializeGraphicsEnvironment();
 string definition=null,handle=null;view.AttachXref(template,template,"RCCd_KhungTen",0,0,0,1,0,false,ref definition,ref handle);
 Console.WriteLine("DEFINITION "+definition);Console.WriteLine("STYLES "+string.Join(" | ",view.GetTextStyleList()));
 foreach(var f in fields.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingText>()){
 Console.WriteLine("FIELD STYLE "+f.text_style_cad);string qualified=definition+"|"+f.text_style_cad;
 string created=null;Console.WriteLine("Qualified append "+view.AddDbText(0,0,0,f.text_string,f.height,f.width_factor,f.rotate,0,0,qualified,"0",ref created,null));
 }
 }
 }
}
