using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Reflection; using System.Runtime.CompilerServices; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using Newtonsoft.Json; using kcs_rcb_core; using kcs_drawingvisual; using S=kcs_rcb_core.clsSYS_VAR; using D=kcs_drawingvisual.clsSYS_TYPE;
class SectionChecks {
static string lib,baseline; static int collisions;
[STAThread] static int Main(string[] a){lib=a[2];baseline=a[3];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var name=new AssemblyName(e.Name).Name;var f=Path.Combine(lib,name+".dll");if(name=="kcs_rcb_core"&&baseline!="-")f=baseline;return File.Exists(f)?Assembly.LoadFrom(f):null;};try{Run(a);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] a){
var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();var p=JsonConvert.DeserializeObject<S.cSTR_Project>(File.ReadAllText(a[0]));var b=p.Floors[0].Beams[0];int scale=int.Parse(a[4]);p.RenderSettings.DrawScale=scale;p.RenderSettings.SectionDrawScale=scale;
if(a.Length>5 && a[5]=="reverse")b.Model.Design.Reverse();
string before=JsonConvert.SerializeObject(b.Model);S.cSTR_RCB_RenderResult r=null;List<string> errors=null;if(!clsFunc_RCB.Try_Render_Beam(b.Model,p.RenderSettings,p.SectionNoteSettings,ref r,ref errors,p.CommonDrawingConfig))throw new Exception(string.Join(";",errors));if(before!=JsonConvert.SerializeObject(b.Model))throw new Exception("Changed model");
File.WriteAllText(a[1]+".json",JsonConvert.SerializeObject(r.Sections,Formatting.Indented));
var measure=typeof(clsFunc_RCB).Assembly.GetType("kcs_rcb_core.clsRCB_TextMeasure").GetMethod("Get_Bounds",BindingFlags.Static|BindingFlags.NonPublic);
int pairs=0;
foreach(var section in r.Sections.GroupBy(x=>x.xdata)){
var glyphs=section.Where(x=>x.indentify_data!=null && x.indentify_data.order_id>=1001 && x.indentify_data.order_id<=1015 && (x is D.cSTR_DrawingText || x is D.cSTR_DrawingCircle)).ToList();
for(int i=0;i<glyphs.Count;i++)for(int j=i+1;j<glyphs.Count;j++){
var x=glyphs[i];var y=glyphs[j];if(x.indentify_data.object_part_id==y.indentify_data.object_part_id)continue;pairs++;
Geometry gx=Shape(x,measure),gy=Shape(y,measure);if(gx.FillContainsWithDetail(gy)!=IntersectionDetail.Empty){collisions++;Console.WriteLine("COLLISION "+section.Key+" "+x.indentify_data.object_part_id+" / "+y.indentify_data.object_part_id);}}
}
var drawing=new D.KCS_DrawingObjectData();drawing.AddRange(r.SectionPreviewDrawing.Where(x=>x.xdata=="RCB_SECTION_3"));if(drawing.Count==0)drawing.AddRange(r.Sections.Where(x=>x.xdata=="RCB_SECTION_3"));
var v=new KCS_Viewport2D{ScreenWidth=1000,ScreenHeight=1100,DrawingScale=scale};v.ZoomExtents(drawing);v.Scale*=0.88;var dv=new KCS_DrawingVisual(v);dv.Draw(drawing.ToList());var bg=new DrawingVisual();using(var dc=bg.RenderOpen()){dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,new Rect(0,0,1000,1100));}var png=new RenderTargetBitmap(1000,1100,96,96,PixelFormats.Pbgra32);png.Render(bg);png.Render(dv);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(png));using(var f=File.Create(a[1]))enc.Save(f);Console.WriteLine("pairs="+pairs+" collisions="+collisions+" model=unchanged");app.Shutdown();if(baseline=="-"&&collisions!=0)throw new Exception("Note collision remains");
}
static Geometry Shape(D.cSTR_DrawingObject obj,MethodInfo measure){var c=obj as D.cSTR_DrawingCircle;if(c!=null)return new EllipseGeometry(new Point((double)c.center_point.X,(double)c.center_point.Y),Math.Max(0,c.radius-0.001),Math.Max(0,c.radius-0.001));var r=(Rect)measure.Invoke(null,new object[]{obj});if(r.Width>0.002&&r.Height>0.002)r.Inflate(-0.001,-0.001);return new RectangleGeometry(r);}
}
