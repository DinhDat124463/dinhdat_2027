using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Reflection; using System.Runtime.CompilerServices; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using kcs_rcb_core; using kcs_drawingvisual; using C=kcs_common.clsSYS_TYPE; using D=kcs_drawingvisual.clsSYS_TYPE;
class SlabSample {
static string lib,core,output;
[STAThread] static int Main(string[] a){lib=a[0];core=a[1];output=a[2];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var n=new AssemblyName(e.Name).Name;var p=n=="kcs_rcb_core"?core:Path.Combine(lib,n+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
class Case{public string Name;public decimal B,H,Hf1,Cf1,Hf2,Cf2;public bool L,R;}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();
var cases=new List<Case>{
 new Case{Name="Hai bên B300 H500",B=300,H=500,Hf1=120,Cf1=0,Hf2=120,Cf2=0,L=true,R=true},
 new Case{Name="Hai bên B220 H900, Cf2=50",B=220,H=900,Hf1=100,Cf1=0,Hf2=150,Cf2=50,L=true,R=true},
 new Case{Name="Chỉ trái B300 H600",B=300,H=600,Hf1=120,Cf1=0,L=true},
 new Case{Name="Chỉ phải B400 H700",B=400,H=700,Hf2=150,Cf2=0,R=true},
 new Case{Name="Không sàn B300 H500",B=300,H=500}};
foreach(var v in new[]{"before","after-fill"}){
 var imgs=new List<Tuple<string,D.KCS_DrawingObjectData>>();
 foreach(var c in cases){D.KCS_DrawingObjectData dr;
  if(v=="before"){var s=new kcs_rcb_core.clsSYS_VAR.cSTR_RCB_SlabSerialInfo();s.Left.IsEnabled=c.L;s.Left.Thickness=c.Hf1;s.Left.OffsetFromBeamTop=c.Cf1;s.Right.IsEnabled=c.R;s.Right.Thickness=c.Hf2;s.Right.OffsetFromBeamTop=c.Cf2;dr=clsRCB_SlabPreviewRenderer.Render(c.B,c.H,s);}
  else dr=Proposal(c,v=="after-fill");
  imgs.Add(Tuple.Create(c.Name,dr));}
 Grid(imgs,Path.Combine(output,(v=="before"?"actual":v)+".png"));
}
app.Shutdown();}
static string F(decimal x){return x.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);}
static D.KCS_DrawingObjectData Proposal(Case c,bool fill){
 var dr=new D.KCS_DrawingObjectData();decimal ext=Math.Max(700m,c.B*2m),bl=-c.B/2,br=c.B/2,sl=bl-ext,sr=br+ext,top=0,bot=-c.H;
 decimal lt=top-c.Cf1,lb=lt-c.Hf1,rt=top-c.Cf2,rb=rt-c.Hf2;
 decimal h=Math.Max(40m,(sr-sl)*0.03m);
 var outline=new List<C.cSTR_Point>();
 if(c.L){outline.Add(P(sl,lt));outline.Add(P(bl,lt));} outline.Add(P(bl,top));outline.Add(P(br,top));
 if(c.R){outline.Add(P(br,rt));outline.Add(P(sr,rt));outline.Add(P(sr,rb));outline.Add(P(br,rb));}
 outline.Add(P(br,bot));outline.Add(P(bl,bot));
 if(c.L){outline.Add(P(bl,lb));outline.Add(P(sl,lb));}
 if(fill){var ht=(D.cSTR_DrawingHatch)dr.Add_Hatch(outline.ToList(),C.ENUM_HatchName.SOLID,C.ENUM_DrawingObjectLayer.HATCH,50);ht.fill_brush=C.ENUM_Color.LightYellow;ht.opacity=0.22;ht.order_id=-1;}
 // đường bao: hai mép đầu sàn để hở như hiện trạng
 if(c.L&&c.R){dr.Add_Polyline(outline.GetRange(0,6),C.ENUM_DrawingObjectLayer.BORDER,"");dr.Add_Polyline(outline.GetRange(6,6),C.ENUM_DrawingObjectLayer.BORDER,"");}
 else if(c.L||c.R){dr.Add_Polyline(outline,C.ENUM_DrawingObjectLayer.BORDER,"");}
 else{dr.Add_Polyline(outline,C.ENUM_DrawingObjectLayer.BORDER,"",null,true);}
 Txt(dr,0,bot-1.2m*h,"Dầm "+F(c.B)+" x "+F(c.H),h,C.ENUM_Color.White);
 if(c.L)Txt(dr,(sl+bl)/2,Math.Min(lt,lb)-1.5m*h,"Hf1="+F(c.Hf1)+"; Cf1="+F(c.Cf1),h,C.ENUM_Color.LightBlue);
 if(c.R)Txt(dr,(br+sr)/2,Math.Min(rt,rb)-1.5m*h,"Hf2="+F(c.Hf2)+"; Cf2="+F(c.Cf2),h,C.ENUM_Color.LightBlue);
 if(!c.L&&!c.R)Txt(dr,0,top+1.5m*h,"Không có sàn",h,C.ENUM_Color.LightBlue);
 return dr;}
static C.cSTR_Point P(decimal x,decimal y){return new C.cSTR_Point(x,y);}
static void Txt(D.KCS_DrawingObjectData dr,decimal x,decimal y,string s,decimal h,C.ENUM_Color col){var t=(D.cSTR_DrawingText)dr.Add_Text(new C.cSTR_Point(x,y),s,(double)h,0,C.ENUM_TextVAlign.Middle,C.ENUM_TextHAlign.Center,C.ENUM_DrawingObjectLayer.TEXT);t.stroke_color=col;t.order_id=10;}
static void Grid(List<Tuple<string,D.KCS_DrawingObjectData>> imgs,string path){int cw=620,ch=300,cols=2,rows=(imgs.Count+1)/2;var composed=new DrawingVisual();
 using(var dc=composed.RenderOpen()){dc.DrawRectangle(Brushes.White,null,new Rect(0,0,cw*cols,(ch+30)*rows));
 for(int i=0;i<imgs.Count;i++){double ox=(i%cols)*cw,oy=(i/cols)*(ch+30);
  dc.DrawText(new FormattedText(imgs[i].Item1,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),14,Brushes.Black,1.0),new Point(ox+8,oy+5));
  var r=new Rect(ox+4,oy+28,cw-8,ch-4);dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,28,62)),null,r);
  var v=new KCS_Viewport2D{ScreenWidth=1600,ScreenHeight=1600,DrawingScale=50,Scale=1};var dv=new KCS_DrawingVisual(v);dv.Draw(imgs[i].Item2.ToList());var b=dv.Drawing.Bounds;
  double z=Math.Min((r.Width-40)/b.Width,(r.Height-30)/b.Height);
  dc.PushClip(new RectangleGeometry(r));dc.PushTransform(new TranslateTransform(r.Left+(r.Width-b.Width*z)/2-b.Left*z,r.Top+(r.Height-b.Height*z)/2-b.Top*z));dc.PushTransform(new ScaleTransform(z,z));dc.DrawDrawing(dv.Drawing);dc.Pop();dc.Pop();dc.Pop();}}
 var bmp=new RenderTargetBitmap(cw*cols,(ch+30)*rows,96,96,PixelFormats.Pbgra32);bmp.Render(composed);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);}
}




