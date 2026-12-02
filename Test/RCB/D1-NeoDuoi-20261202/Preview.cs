using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using kcs_rcb_core;
using kcs_drawingvisual;
using S=kcs_rcb_core.clsSYS_VAR;
class Preview {
 static string libs;
 [STAThread] static int Main(string[] a) {
 libs=a[2]; AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=> {var p=Path.Combine(libs,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
 try{Run(a);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}
 }
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] a){
 var app=new Application(); kcs_common.clsKCS_Config.KCS_Config_Default();
 var p=JsonConvert.DeserializeObject<S.cSTR_Project>(File.ReadAllText(a[0]));
 var b=p.Floors.First().Beams.First(x=>x.Name.StartsWith("D1"));
 S.cSTR_RCB_RenderResult r=null; List<string> errors=null;
 if(!clsFunc_RCB.Try_Render_Beam(b.Model,p.RenderSettings,p.SectionNoteSettings,ref r,ref errors,p.CommonDrawingConfig))throw new Exception(string.Join("\n",errors));
 File.WriteAllText(a[1]+".geometry.json",JsonConvert.SerializeObject(r.RenderedBars,Formatting.Indented));
 var v=new KCS_Viewport2D{ScreenWidth=1300,ScreenHeight=950,DrawingScale=25};
 v.ZoomToWorldRect(new Rect(-400,-850,2300,1250),25);
 var d=new KCS_DrawingVisual(v); d.Draw(r.Drawing.ToList());
 var background=new DrawingVisual();using(var dc=background.RenderOpen()){dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,new Rect(0,0,1300,950));}
 var png=new RenderTargetBitmap(1300,950,96,96,PixelFormats.Pbgra32);png.Render(background);png.Render(d);
 var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(png));using(var fs=File.Create(a[1]))encoder.Save(fs);
 Console.WriteLine("OK "+a[1]); app.Shutdown();
 }
}
