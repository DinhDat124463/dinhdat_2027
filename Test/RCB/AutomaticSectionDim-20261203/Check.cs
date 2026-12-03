using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Runtime.CompilerServices;using System.Windows;using System.Windows.Media;using System.Windows.Media.Imaging;using Newtonsoft.Json;using Newtonsoft.Json.Linq;using kcs_rcb_core;using kcs_drawingvisual;using S=kcs_rcb_core.clsSYS_VAR;using D=kcs_drawingvisual.clsSYS_TYPE;using C=kcs_common.clsSYS_TYPE;
class Check {
static string lib,root,phase; static MethodInfo footprint; static int checkedPairs;
[STAThread]static int Main(string[] a){lib=a[0];root=a[1];phase=a[2];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var f=Path.Combine(lib,new AssemblyName(e.Name).Name+".dll");return File.Exists(f)?Assembly.LoadFrom(f):null;};try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
static void Assert(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("PASS "+s);}
static bool Note(D.cSTR_DrawingObject x){return x.indentify_data!=null&&x.indentify_data.order_id>=1001&&x.indentify_data.order_id<=1015;}
static Geometry Shape(D.cSTR_DrawingObject x,clsRCB_PrimitiveClip renderer){var g=(Geometry)footprint.Invoke(renderer,new object[]{x});if(g.Bounds.IsEmpty)return g;if(x is D.cSTR_DrawingText)return new RectangleGeometry(g.Bounds);if(x is D.cSTR_DrawingCircle)return new EllipseGeometry(g.Bounds);return g;}
static void Collisions(D.KCS_DrawingObjectData drawing,int scale,string name){var renderer=new clsRCB_PrimitiveClip(scale);int count=0;foreach(var group in drawing.GroupBy(x=>x.xdata)){
var notes=group.Where(Note).Select(x=>new{Item=x,Shape=Shape(x,renderer)}).ToList();
foreach(var dim in group.OfType<D.cSTR_DrawingDIM>().Where(x=>x.dim_direction==C.ENUM_Direction.Y))foreach(var part in clsRCB_DimensionLayout.Create_Preview(dim)){
var shape=Shape(part,renderer);foreach(var note in notes){bool glyph=note.Item is D.cSTR_DrawingText||note.Item is D.cSTR_DrawingCircle;if(!(part is D.cSTR_DrawingText)&&!glyph)continue;checkedPairs++;if(!shape.Bounds.IntersectsWith(note.Shape.Bounds))continue;if(shape.FillContainsWithDetail(note.Shape,0.00001,ToleranceType.Absolute)!=IntersectionDetail.Empty){count++;Console.WriteLine("COLLISION "+name+" "+group.Key+" part="+part.GetType().Name+" note="+note.Item.indentify_data.object_part_id);}}}}
Assert(count==0,name+" DIM-note collisions="+count);}
static void Picture(D.KCS_DrawingObjectData data,int scale,string file){data=clsRCB_DrawingXData.Create_Preview_Drawing(data);var view=new KCS_Viewport2D{ScreenWidth=1500,ScreenHeight=850,DrawingScale=scale};view.ZoomExtents(data);view.Scale*=0.9;var dv=new KCS_DrawingVisual(view);dv.Draw(data.ToList());var bg=new DrawingVisual();using(var dc=bg.RenderOpen())dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,new Rect(0,0,1500,850));var png=new RenderTargetBitmap(1500,850,96,96,PixelFormats.Pbgra32);png.Render(bg);png.Render(dv);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(png));using(var f=File.Create(file))enc.Save(f);}
static void Directed(){
var saved=molSYS_VAR_RBS.SYS_RBS_Section_Info;
try{
 molSYS_VAR_RBS.SYS_RBS_Section_Info=new cSTR_RBS_Section_Info{Section=new cSTR_RBS_BeamSection{B=300,H=500},ScaleFactor=1};
 var d=new D.KCS_DrawingObjectData();d.Add_DIM_Y(200,-500,0,150,C.ENUM_SideValue.BottomRight,25);d.Add_DIM_Y(200,-500,0,300,C.ENUM_SideValue.BottomRight,25);
 var first=d.OfType<D.cSTR_DrawingDIM>().First();var second=d.OfType<D.cSTR_DrawingDIM>().Last();
 var circle=(D.cSTR_DrawingCircle)d.Add_Circle(350,-250,40,C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE);circle.indentify_data=new C.cSTR_DrawingObject_IndentifyData{order_id=1003};
 molFunc_RBS.RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(d,0,62.5m);
 Assert(first.dim_foot>150,"Actual overlap pushes DIM out");Assert(first.x1==200&&first.x2==200&&first.y1==-500&&first.y2==0,"Overlapping case retains measurement points");Assert(Math.Abs(second.dim_foot-first.dim_foot-150)<0.001,"Two DIM tiers keep separation");Collisions(d,25,"direct-overlap");
 double foot=first.dim_foot;molFunc_RBS.RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(d,0,62.5m);Assert(first.dim_foot==foot,"Repeated placement does not drift");
 var blocked=new D.KCS_DrawingObjectData();blocked.Add_DIM_Y(200,-500,0,150,C.ENUM_SideValue.BottomRight,25);blocked.Add_Circle(200,0,40,C.ENUM_DrawingObjectLayer.SOTHEP_CIRCLE);
 bool rejected=false;try{molFunc_RBS.RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(blocked,0,62.5m);}catch(InvalidOperationException){rejected=true;}
 Assert(rejected&&blocked.OfType<D.cSTR_DrawingDIM>().Single().dim_foot==150,"Blocked witness is rejected and original feet restored");
}finally{molSYS_VAR_RBS.SYS_RBS_Section_Info=saved;}
}
[MethodImpl(MethodImplOptions.NoInlining)]static void Run(){var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();footprint=typeof(clsRCB_PrimitiveClip).GetMethod("Capture_Footprint",BindingFlags.Instance|BindingFlags.NonPublic);string json=File.ReadAllText(@"D:\dinhdat_2027\Test\RCB\Cong-trinh-mau-10-dam-da-luu.rcb26");Directory.CreateDirectory(Path.Combine(root,phase));
foreach(bool compact in new[]{false,true})foreach(bool joined in new[]{true,false})foreach(int scale in new[]{25,50}){
if(phase=="picture"&&(compact||!joined||scale!=25))continue;var p=JsonConvert.DeserializeObject<S.cSTR_Project>(json);var b=p.Floors[0].Beams[0];p.RenderSettings.DrawScale=scale;p.RenderSettings.SectionDrawScale=scale;p.RenderSettings.Misc.UseCompactRBSSectionNotes=compact;
if(!joined)b.Model.RebarJoins.Clear();string original=JsonConvert.SerializeObject(b.Model);string name=(compact?"compact":"auto")+(joined?"-joined":"-free")+"-"+scale;
S.cSTR_RCB_RenderResult r=null;List<string> errors=null;Assert(clsFunc_RCB.Try_Render_Beam(b.Model,p.RenderSettings,p.SectionNoteSettings,ref r,ref errors,p.CommonDrawingConfig),name+" render "+string.Join(";",errors??new List<string>()));Assert(original==JsonConvert.SerializeObject(b.Model),name+" source model unchanged");
var dims=r.Sections.OfType<D.cSTR_DrawingDIM>().Where(x=>x.dim_direction==C.ENUM_Direction.Y).ToList();
var values=dims.Select(x=>new{id=x.xdata,x.x1,x.x2,x.y1,x.y2,x.dim_foot,x.text_string,x.dim_linear_factor}).ToList();
string noteJson=JsonConvert.SerializeObject(r.Sections.Where(Note).ToList());string dimJson=JsonConvert.SerializeObject(values);
File.WriteAllText(Path.Combine(root,phase,name+".notes.json"),noteJson);File.WriteAllText(Path.Combine(root,phase,name+".dims.json"),dimJson);
if(phase!="before"){
 Assert(noteJson==File.ReadAllText(Path.Combine(root,"before",name+".notes.json")),name+" notes unchanged");
 var old=JArray.Parse(File.ReadAllText(Path.Combine(root,"before",name+".dims.json")));var now=JArray.Parse(dimJson);Assert(old.Count==now.Count,name+" dimension count unchanged");int closer=0;for(int i=0;i<old.Count;i++){
 foreach(string key in new[]{"id","y1","y2","text_string","dim_linear_factor"})Assert(JToken.DeepEquals(old[i][key],now[i][key]),name+" DIM "+i+" "+key);
 double previous=(double)old[i]["x1"]+(double)old[i]["dim_foot"],current=(double)now[i]["x1"]+(double)now[i]["dim_foot"];if(current<previous-0.001)closer++;
 if(compact)Assert(Math.Abs(previous-current)<0.001,name+" compact DIM position unchanged");
 }
 if(!compact&&joined)Assert(closer>0,name+" moves DIM closer: "+closer);
 Collisions(r.Sections,scale,name);
}
if(joined&&scale==25){var drawing=new D.KCS_DrawingObjectData();drawing.AddRange(r.Sections.Where(x=>x.xdata=="RCB_SECTION_1"||x.xdata=="RCB_SECTION_2"||x.xdata=="RCB_SECTION_3"));Picture(drawing,scale,Path.Combine(root,phase,name+".png"));}
Console.WriteLine(name+" joints="+b.Model.RebarJoins.Count+" DIM="+dims.Count);
}
if(phase!="before"&&phase!="picture")Directed();Console.WriteLine("PASS section matrix; compared pairs="+checkedPairs);app.Shutdown();}
}