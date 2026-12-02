using System;using System.IO;using System.Linq;using kcs_common_oda;
class InspectSavedStyles{
 [STAThread]static int Main(string[] args){try{
 new System.Windows.Application();new kcs_rccd_app.MainWindow();var root=args[0];
 var path=Directory.GetFiles(root,"TitleColors-ATT-True-*.dwg").OrderByDescending(File.GetLastWriteTimeUtc).First();
 using(var view=new ctrODA_Object()){view.OpenFile(path);Console.WriteLine(path);Console.WriteLine("STYLES "+string.Join("|",view.GetTextStyleList()));
 foreach(var t in view.ExtractDrawingEntities().Where(e=>e.LayerName=="COLOR_TEST_NAME"||e.LayerName=="COLOR_TEST_NUMBER"))Console.WriteLine("TEXT "+t.Text+" STYLE "+t.TextStyleName);
 view.ExportDrawing(Path.Combine(root,"InspectSavedStyles.dxf"),false);
 }return 0;}catch(Exception e){Console.WriteLine(e);return 1;}finally{ctrODA_Object.ShutdownOda();}}
}
