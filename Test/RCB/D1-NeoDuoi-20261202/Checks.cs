using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using Newtonsoft.Json;
using kcs_rcb_core;
using S=kcs_rcb_core.clsSYS_VAR;
using C=kcs_common.clsSYS_TYPE;
class Checks {
static string libs;static int checks;
[STAThread] static int Main(string[] a){libs=a[2];AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{var p=Path.Combine(libs,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};try{Run(a);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
static void Assert(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] a){
var app=new Application();kcs_common.clsKCS_Config.KCS_Config_Default();
var original=File.ReadAllText(a[0]); S.cSTR_RCB_RenderResult first=null;
foreach(var name in new[]{"D1","reverse","scale20","scale50","noK","hiddenK3","onlyMain","roundtrip"}){
var p=JsonConvert.DeserializeObject<S.cSTR_Project>(original);var b=p.Floors.First().Beams.First(x=>x.Name.StartsWith("D1"));
if(name=="reverse")b.Model.Design.Reverse();
if(name=="scale20")p.RenderSettings.DrawScale=20;
if(name=="scale50")p.RenderSettings.DrawScale=50;
if(name=="noK")b.Model.Design.RemoveAll(x=>x.Layer_ID==C.ENUM_Beam_Bar_Layer.BOTTOM && x.Loc_ID==C.ENUM_Beam_Bar_Loc.K_BAR);
if(name=="hiddenK3")foreach(var bar in b.Model.Design.Where(x=>x.Layer_ID==C.ENUM_Beam_Bar_Layer.BOTTOM && x.Loc_ID==C.ENUM_Beam_Bar_Loc.K3_BAR))bar.HiddenPieces.Add(0);
if(name=="onlyMain")b.Model.Design.RemoveAll(x=>x.Layer_ID==C.ENUM_Beam_Bar_Layer.BOTTOM && x.Loc_ID!=C.ENUM_Beam_Bar_Loc.I_BAR);
if(name=="roundtrip")p=JsonConvert.DeserializeObject<S.cSTR_Project>(JsonConvert.SerializeObject(p));
b=p.Floors.First().Beams.First(x=>x.Name.StartsWith("D1"));var input=JsonConvert.SerializeObject(b.Model);
S.cSTR_RCB_RenderResult r=null;List<string> errors=null;
Assert(clsFunc_RCB.Try_Render_Beam(b.Model,p.RenderSettings,p.SectionNoteSettings,ref r,ref errors,p.CommonDrawingConfig),name+": "+(errors==null?"":string.Join("; ",errors)));
Assert(input==JsonConvert.SerializeObject(b.Model),name+" changed source");
var lines=new List<Tuple<int,int,int,decimal,decimal,decimal>>();
foreach(var bar in r.RenderedBars){var model=b.Model.Design.First(x=>x.id==bar.bar_id);foreach(var piece in bar.Segment_List){var pts=piece.FabricationPoints;if(pts==null||pts.Count<2)continue;int start=piece.HasDisplayStartHook?1:0;int end=pts.Count-1-(piece.HasDisplayEndHook?1:0);for(int i=start+1;i<=end;i++){var u=pts[i-1];var v=pts[i];if(Math.Abs(u.X-v.X)<0.001m && Math.Abs(u.Y-v.Y)>0.001m)lines.Add(Tuple.Create(bar.bar_id,(int)model.Layer_ID,(int)model.Loc_ID,u.X,Math.Min(u.Y,v.Y),Math.Max(u.Y,v.Y)));}}}
for(int i=0;i<lines.Count;i++)for(int j=i+1;j<lines.Count;j++){var u=lines[i];var v=lines[j];if(u.Item1==v.Item1 || (u.Item2==2&&v.Item2==2))continue;if(u.Item2==1&&v.Item2==1&&u.Item3<=1&&v.Item3<=1)continue;bool overlap=Math.Abs(u.Item4-v.Item4)<0.001m && Math.Min(u.Item6,v.Item6)-Math.Max(u.Item5,v.Item5)>0.001m;Assert(!overlap,name+" overlapping bars "+u.Item1+" / "+v.Item1);}
if(name=="D1"){first=r;foreach(var pair in new[]{Tuple.Create(2,-50m),Tuple.Create(12,-25m),Tuple.Create(13,0m)})Assert(r.RenderedBars.First(x=>x.bar_id==pair.Item1).Segment_List[0].FabricationPoints[1].X==pair.Item2,"D1 left lane");}
if(name=="reverse"||name=="roundtrip")foreach(var bar in r.RenderedBars){var same=first.RenderedBars.First(x=>x.bar_id==bar.bar_id);Assert(JsonConvert.SerializeObject(bar.Segment_List.Select(x=>x.FabricationPoints))==JsonConvert.SerializeObject(same.Segment_List.Select(x=>x.FabricationPoints)),name+" different geometry "+bar.bar_id);}
File.WriteAllText(Path.Combine(a[1],name+".checked.json"),JsonConvert.SerializeObject(r.RenderedBars,Formatting.Indented));Console.WriteLine("PASS "+name);
}
Console.WriteLine("PASS assertions="+checks); app.Shutdown();}
}
