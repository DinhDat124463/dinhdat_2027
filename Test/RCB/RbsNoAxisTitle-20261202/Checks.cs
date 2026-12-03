using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Reflection; using System.Runtime.CompilerServices; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using Newtonsoft.Json; using kcs_rcb_core; using kcs_drawingvisual; using C=kcs_common.clsSYS_TYPE; using D=kcs_drawingvisual.clsSYS_TYPE;
class RbsTitleChecks {
static string lib,core,output,tag; static int checks;
[STAThread] static int Main(string[] a){lib=a[0];core=a[1];output=a[2];tag=a[3];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var n=new AssemblyName(e.Name).Name;var p=n=="kcs_rcb_core"?core:Path.Combine(lib,n+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
Console.WriteLine("Core="+typeof(clsFunc_RBS).Assembly.Location);var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();Directory.CreateDirectory(output);
foreach(int scale in new[]{20,25,50})foreach(int height in new[]{260,400})foreach(string axis in new[]{"","A"})foreach(int lines in new[]{1,4}){
var input=new cSTR_RBS_Section_Info {Label="D2-1",Length=16200,SectionCount=1}; input.Section.B=220;input.Section.H=height;input.Section.Dx=110;input.AxisLabel.Text=axis;input.AxisLabel.IsEnabled=axis!="";input.DrawingConfig.DrawScale=scale;
input.Rebar.TopLayers.Add(new cSTR_RBS_RebarLayerInfo{IsEnabled=true,Quantity=2,Diameter=18,Label="3"});
input.Rebar.BottomLayers.Add(new cSTR_RBS_RebarLayerInfo{IsEnabled=true,Quantity=2,Diameter=18,Label="1"});
input.Stirrup.Main.Label="5";input.Stirrup.Main.Diameter=6;input.Stirrup.Main.Spacing1=150;input.Stirrup.Main.Spacing2=150;
var before=JsonConvert.SerializeObject(input);var notes=clsRBS_NoteProfiles.Prepare_Settings(new cSTR_RBS_NoteSettingsFile());cSTR_RBS_RenderResult r=null;List<string> errors=null;
if(!clsFunc_RBS.Try_Render(input,notes,ref r,ref errors,null,true))throw new Exception(string.Join(";",errors));if(before!=JsonConvert.SerializeObject(input))throw new Exception("Input changed");
var title=r.Drawing.OfType<D.cSTR_DrawingText>().First(x=>x.layer==C.ENUM_DrawingObjectLayer.TEXT_TCK);
title.text_string=lines==1?"%%uD2-1 (SL=02, L=16.2m)":"%%uD2-5 (SL=02, L=6.5m)\n%%uD2-3 (SL=01, L=6.28m)\n%%uD2-4 (SL=02, L=1.94m)\n%%uD2-2 (SL=02, L=4.45m)";
decimal h=(decimal)r.Drawing.OfType<D.cSTR_DrawingText>().Where(x=>x.layer==C.ENUM_DrawingObjectLayer.SOTHEP_TEXT).Min(x=>x.height);
string fixedBefore=JsonConvert.SerializeObject(r.Drawing.Where(x=>!Object.ReferenceEquals(x,title)));
clsRBS_NoteLayout.Place_Title(r.Drawing,h);
if(fixedBefore!=JsonConvert.SerializeObject(r.Drawing.Where(x=>!Object.ReferenceEquals(x,title))))throw new Exception("DIM or geometry changed");
var preview=clsRCB_DrawingXData.Create_Preview_Drawing(r.Drawing);var content=new D.KCS_DrawingObjectData();content.AddRange(preview.Where(x=>x.layer!=C.ENUM_DrawingObjectLayer.TEXT_TCK && x.layer!=C.ENUM_DrawingObjectLayer.KHONG_IN));
var titlePreview=preview.Where(x=>x.layer==C.ENUM_DrawingObjectLayer.TEXT_TCK).ToList();
Rect cb=NativeBounds(content.ToList(),scale),tb=NativeBounds(titlePreview,scale);
double gap=tb.Top-cb.Bottom;
Console.WriteLine("scale="+scale+" H="+height+" axis="+(axis==""?"blank":axis)+" lines="+lines+" gap="+gap.ToString("F3")+" expected="+(4*h));
if(tag=="after" && Math.Abs(gap-(double)(4*h))>1)throw new Exception("Wrong title clearance");
decimal placed=title.insertPoint.Y;clsRBS_NoteLayout.Place_Title(r.Drawing,h);if(Math.Abs(placed-title.insertPoint.Y)>0.01m && tag=="after")throw new Exception("Title drift "+(placed-title.insertPoint.Y));
checks++;
if(scale==25 && height==260)Save(preview,scale,Path.Combine(output,tag+"-"+(axis==""?"blank":"axis")+"-"+lines+".png"));
}
Console.WriteLine("PASS "+checks+" cases");app.Shutdown();
}
static Rect NativeBounds(List<D.cSTR_DrawingObject> items,int scale){var v=new KCS_Viewport2D{ScreenWidth=1200,ScreenHeight=1600,DrawingScale=scale,Scale=1};var dv=new KCS_DrawingVisual(v);dv.Draw(items);return dv.Drawing.Bounds;}
static void Save(D.KCS_DrawingObjectData items,int scale,string path){var v=new KCS_Viewport2D{ScreenWidth=1100,ScreenHeight=1400,DrawingScale=scale,Scale=1};var dv=new KCS_DrawingVisual(v);dv.Draw(items.ToList());var bounds=dv.Drawing.Bounds;double zoom=0.42;var composed=new DrawingVisual();using(var dc=composed.RenderOpen()){dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,new Rect(0,0,1100,1400));dc.PushTransform(new TranslateTransform((1100-bounds.Width*zoom)/2-bounds.Left*zoom,40-bounds.Top*zoom));dc.PushTransform(new ScaleTransform(zoom,zoom));dc.DrawDrawing(dv.Drawing);dc.Pop();dc.Pop();}var bmp=new RenderTargetBitmap(1100,1400,96,96,PixelFormats.Pbgra32);bmp.Render(composed);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);}
}