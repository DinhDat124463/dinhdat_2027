using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Reflection; using System.Runtime.CompilerServices; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using kcs_rcb_core; using kcs_drawingvisual; using C=kcs_common.clsSYS_TYPE; using D=kcs_drawingvisual.clsSYS_TYPE;
class RbsBlindingChecks {
static string lib,core,output; static int checks;
[STAThread] static int Main(string[] a){lib=a[0];core=a[1];output=a[2];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var n=new AssemblyName(e.Name).Name;var p=n=="kcs_rcb_core"?core:Path.Combine(lib,n+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();Directory.CreateDirectory(output);
decimal t1=kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1,t2=kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T2;Console.WriteLine("T1="+t1+" T2="+t2);
foreach(int scale in new[]{20,25,50})foreach(int height in new[]{400,500})foreach(bool fnd in new[]{false,true}){
var input=new cSTR_RBS_Section_Info {Label="D4",Length=5000,SectionCount=1,IsFoundationBeam=fnd}; input.Section.B=220;input.Section.H=height;input.Section.Dx=110;input.DrawingConfig.DrawScale=scale;
foreach(var q in new[]{new[]{18,1},new[]{16,2},new[]{14,3}}){input.Rebar.TopLayers.Add(new cSTR_RBS_RebarLayerInfo{IsEnabled=true,Quantity=2,Diameter=q[0],Label=(q[1]+3).ToString()});input.Rebar.BottomLayers.Add(new cSTR_RBS_RebarLayerInfo{IsEnabled=true,Quantity=2,Diameter=q[0],Label=q[1].ToString()});}
input.Stirrup.Main.Label="7";input.Stirrup.Main.Diameter=8;input.Stirrup.Main.Spacing1=150;input.Stirrup.Main.Spacing2=200;
var notes=clsRBS_NoteProfiles.Prepare_Settings(new cSTR_RBS_NoteSettingsFile());cSTR_RBS_RenderResult r=null;List<string> errors=null;
if(!clsFunc_RBS.Try_Render(input,notes,ref r,ref errors,null,true))throw new Exception(string.Join(";",errors));
var hatches=r.Drawing.OfType<D.cSTR_DrawingHatch>().Where(x=>x.layer==C.ENUM_DrawingObjectLayer.HATCH).ToList();
var blt=hatches.Where(x=>x.PatternName=="BTLOT").ToList();
var arc=hatches.Where(x=>x.PatternName=="AR-CONC").ToList();
if(arc.Count>0)throw new Exception("AR-CONC still present");
if(!fnd){if(blt.Count>0)throw new Exception("BTLOT on non-foundation");}
else{
 if(blt.Count!=1)throw new Exception("BTLOT count="+blt.Count);var h=blt[0];
 if(h.render_pattern)throw new Exception("render_pattern true");if(h.fill_brush!=C.ENUM_Color.LightYellow||Math.Abs(h.opacity-0.22)>1e-9)throw new Exception("fill");if(h.scale!=scale)throw new Exception("scale "+h.scale);
 decimal w=(decimal)(h.points.Max(p=>p.X)-h.points.Min(p=>p.X)),th=(decimal)(h.points.Max(p=>p.Y)-h.points.Min(p=>p.Y));
 decimal sf=th/t1;decimal ew=(220+2*t2)*sf,et=t1*sf;Console.WriteLine("  geomFactor="+sf);if(Math.Abs(w-ew)>0.01m||Math.Abs(th-et)>0.01m)throw new Exception("size w="+w+" exp="+ew+" t="+th+" exp="+et);
 var border=r.Drawing.OfType<D.cSTR_DrawingPolyline>().Where(x=>x.layer==C.ENUM_DrawingObjectLayer.BORDER).Any(pl=>pl.points.Count>=4 && Math.Abs((decimal)(pl.points.Max(p=>p.X)-pl.points.Min(p=>p.X))-w)<0.01m && Math.Abs((decimal)(pl.points.Max(p=>p.Y)-pl.points.Min(p=>p.Y))-th)<0.01m);
 if(!border)throw new Exception("blinding border not matching hatch");
}
Console.WriteLine("scale="+scale+" H="+height+" fnd="+fnd+" BTLOT="+blt.Count+" OK");checks++;
if(height==500&&scale==25)Save(clsRCB_DrawingXData.Create_Preview_Drawing(r.Drawing),scale,Path.Combine(output,(fnd?"foundation":"normal")+"-H500-1_25.png"));
}
Console.WriteLine("PASS "+checks+" cases");app.Shutdown();
}
static void Save(D.KCS_DrawingObjectData items,int scale,string path){var v=new KCS_Viewport2D{ScreenWidth=1100,ScreenHeight=1400,DrawingScale=scale,Scale=1};var dv=new KCS_DrawingVisual(v);dv.Draw(items.ToList());var bounds=dv.Drawing.Bounds;double zoom=Math.Min(1000/bounds.Width,1300/bounds.Height);var composed=new DrawingVisual();using(var dc=composed.RenderOpen()){dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,new Rect(0,0,1100,1400));dc.PushTransform(new TranslateTransform((1100-bounds.Width*zoom)/2-bounds.Left*zoom,(1400-bounds.Height*zoom)/2-bounds.Top*zoom));dc.PushTransform(new ScaleTransform(zoom,zoom));dc.DrawDrawing(dv.Drawing);dc.Pop();dc.Pop();}var bmp=new RenderTargetBitmap(1100,1400,96,96,PixelFormats.Pbgra32);bmp.Render(composed);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);}
}



