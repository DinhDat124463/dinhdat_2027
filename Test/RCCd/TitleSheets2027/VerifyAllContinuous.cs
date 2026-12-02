using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rccd_core;
using D = kcs_drawingvisual.clsSYS_TYPE;
class VerifyAllContinuous {
 static int checks;
 static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
 static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; Console.WriteLine("PASS " + message); }
 static cRccdProjectData Load(string root) {
  var files = new clsRccdProjectFile(); cRccdProjectData project = null;
  if (!files.Load_Project(Path.Combine(root, "Columns.rccd26"), ref project)) throw new Exception(string.Join(" / ", files.msg_error));
  return project;
 }
 static Rect Bounds(D.KCS_DrawingObjectData objects) {
  return (Rect)typeof(clsRccdDrawingService).GetMethod("Measure_Detail_Bounds", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[]{objects});
 }
 static string Snapshot(object value) {
  var token = JToken.Parse(JsonConvert.SerializeObject(value));
  foreach(var number in ((JContainer)token).Descendants().OfType<JValue>().Where(x => x.Type == JTokenType.Float)) number.Value = Math.Round(Convert.ToDecimal(number.Value), 6);
  return token.ToString(Formatting.None);
 }
 [STAThread] static int Main(string[] args) {
  try { Run(args[0]); Console.WriteLine("CHECKS " + checks); return 0; }
  catch(Exception e) { Console.Error.WriteLine(e); return 1; }
 }
 static void Run(string root) {
  new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
  System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  var ui = new kcs_rccd_app.MainWindow();
  bool capture = Environment.GetEnvironmentVariable("RCCD_CAPTURE_BASELINE") == "1";
  for(int mode = 2; mode <= 3; mode++) {
   var p = Load(root); var config = p.drawing_config; config.Draw_Method = mode; p.drawing_config = config;
   var service = new clsRccdDrawingService(); var pages = service.Build_Drawing_Pages(p);
   Check(pages != null && pages.Count > 1, "Sequential mode " + mode + " retains multiple sheets");
   var snapshot = Snapshot(service.TitleSheets.Select(s => new { s.Region, s.Contents, s.Fields, s.Frame }).ToArray());
   var path = Path.Combine(root, "AllContinuous-Baseline-" + mode + ".json");
   if(capture) File.WriteAllText(path, snapshot);
   else Check(File.ReadAllText(path) == snapshot, "Sequential mode " + mode + " geometry, frame and numbering unchanged");
  }
  foreach(bool grouping in new[]{false,true}) {
   var original = Load(root); original.title_block = null;
   var config = original.drawing_config; config.Draw_Method = 1; config.Is_Auto_Group = grouping; original.drawing_config = config;
   var originalService = new clsRccdDrawingService(); var originalPages = originalService.Build_Drawing_Pages(original);
   Check(originalPages != null && originalPages.Count == 1, "Original ALL stays continuous; grouping=" + grouping);
   var objects = originalPages[0]; var bounds = Bounds(objects);
   for(int scenario = 0; scenario < 4; scenario++) {
    bool narrow = (scenario & 1) != 0, shortHeight = (scenario & 2) != 0;
    var p = Load(root); p.drawing_config = config;
    var title = p.title_block; title.FrameScale = 1000;
    var titleConfig = title.Config; var region = titleConfig.drawing_space;
    decimal scale = title.FrameScale * titleConfig.scale_for_plan;
    region.X2 = region.X1 + (decimal)(bounds.Width * (narrow ? 0.5 : 1.2)) / scale;
    region.Y2 = region.Y1 + (decimal)(bounds.Height * (shortHeight ? 0.5 : 1.2)) / scale;
    titleConfig.drawing_space = region; title.Config = titleConfig; title.DrawingSpaceContour = new List<kcs_common.clsSYS_TYPE.cSTR_Point> { new kcs_common.clsSYS_TYPE.cSTR_Point(region.X1,region.Y1), new kcs_common.clsSYS_TYPE.cSTR_Point(region.X2,region.Y1), new kcs_common.clsSYS_TYPE.cSTR_Point(region.X2,region.Y2), new kcs_common.clsSYS_TYPE.cSTR_Point(region.X1,region.Y2) };
    var service = new clsRccdDrawingService(); var pages = service.Build_Drawing_Pages(p);
    string name = "ALL grouping=" + grouping + ", widthOverflow=" + narrow + ", heightOverflow=" + shortHeight;
    Check(pages != null && pages.Count == 1 && service.TitleSheets.Count == 1, name + " -> one sheet; " + string.Join(" / ",service.msg_error));
    var sheet = service.TitleSheets[0];
    var expected = clsRccdDrawingAdapter.Copy_Objects(objects, (decimal)(sheet.Region.Left - bounds.Left), (decimal)(sheet.Region.Top - bounds.Top));
    Check(Snapshot(sheet.Contents) == Snapshot(expected), name + " preserves every original object and scale");
    var resultBounds = Bounds(sheet.Contents);
    Check((resultBounds.Width > sheet.Region.Width) == narrow && (resultBounds.Height > sheet.Region.Height) == shortHeight, name + " keeps requested region without shrinking");
    Check(sheet.Fields.OfType<D.cSTR_DrawingText>().Any(t => t.text_string == title.DrawingNumberPrefix + title.DrawingStartNumber.ToString("D2")), name + " retains first drawing number");
    if(grouping && scenario == 3) {
     var path = Path.Combine(root,"AllContinuous-Overflow.rccd26"); var files = new clsRccdProjectFile();
     Check(files.Save_Project(path,p), "Save ALL overflow test project");
     Check((bool)ui.GetType().GetMethod("Open_Project_Ex_Load",F).Invoke(ui,new object[]{path}), "MainWindow opens ALL overflow project");
     ui.GetType().GetField("is_drawing_mode",F).SetValue(ui,true);
     ui.GetType().GetMethod("Change_Drawing_Mode_Ex_Update_View",F).Invoke(ui,new object[0]);
     ui.GetType().GetMethod("Refresh_Drawing_Output",F).Invoke(ui,new object[]{true});
     var cache = ui.GetType().GetField("drawing_output",F).GetValue(ui);
     var sheets = (List<cRccdTitleSheet>)cache.GetType().GetField("Sheets").GetValue(cache);
     Check(sheets.Count == 1 && Snapshot(sheets[0].Contents) == Snapshot(sheet.Contents), "Actual dossier caller keeps the complete single frame after reopen");
    }
   }
  }
  ui.Close();
 }
}


