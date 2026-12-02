using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.ApplicationServices;
using kcs_sanhop_core;
using kcs_drawingvisual;
using Newtonsoft.Json;
public class NativeProbe {
 [CommandMethod("CHECKRCS")]
 public static void Run() {
 var root=@"D:\dinhdat_2027\Test\SanHop\20261202-rcs-schedule";
 try {
 File.WriteAllText(Path.Combine(root,"baseline-progress.txt"),"start "+typeof(molFunc_PlanExport).Assembly.Location+"\n"); kcs_common.clsKCS_Config.File_Load_KCS_Config();
 var b=JsonConvert.DeserializeObject<cSTR_SanHopBuilding>(File.ReadAllText(Path.Combine(root,"input.sanhop")));
 var f=b.Floors.First(x=>x.Plan!=null && x.Plan.BottomRebars.Count>0); f.Plan.TitleBlock=b.TitleBlock;
 File.AppendAllText(Path.Combine(root,"baseline-progress.txt"),"floor loaded\n"); var errors=new List<string>(); var output=new clsSYS_TYPE.KCS_DrawingObjectData(); int expected=0;
 var build=typeof(molFunc_PlanExport).GetMethod("Build_Plan_Output_Ex_At_Scale",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 if(build==null)throw new System.Exception("missing build method"); foreach(var kind in new[]{ENUM_PlanSheet.BottomRebar,ENUM_PlanSheet.TopRebar,ENUM_PlanSheet.CapRebar}){
 var sheet=(clsSYS_TYPE.KCS_DrawingObjectData)build.Invoke(null,new object[]{f.Plan,kind,errors,f,true,false});
 File.AppendAllText(Path.Combine(root,"baseline-progress.txt"),"sheet "+kind+"\n"); if(sheet==null) throw new System.Exception(string.Join("|",errors));
 foreach(var p in sheet.OfType<cSTR_DrawingRcsRebar>()){output.Add(p);expected++;}
 }
 output.AddRange(molFunc_SlabSchedule.Build_Slab_Schedule(f.Plan,f.Name,errors,false));
 output.RemoveAll(x=>x is cSTR_DrawingRcsRebar); var asm=Assembly.LoadFrom(Path.Combine(root,@"AutoCAD2023\bin\kcs_sanhop_oda.dll"));
 var insert=asm.GetType("kcs_sanhop_app.molAutoCadDrawing").GetMethod("Insert_At_Point",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 File.AppendAllText(Path.Combine(root,"baseline-progress.txt"),"built payloads\n"); var doc=Application.DocumentManager.MdiActiveDocument;
 var before=new HashSet<ObjectId>();using(var t=doc.Database.TransactionManager.StartTransaction()){foreach(ObjectId id in (BlockTableRecord)t.GetObject(doc.Database.CurrentSpaceId,OpenMode.ForRead)) before.Add(id);}
 if(!(bool)insert.Invoke(null,new object[]{doc,output,new kcs_common.clsSYS_TYPE.cSTR_Point(123,456),null})) throw new System.Exception("insert cancelled");
 File.AppendAllText(Path.Combine(root,"baseline-progress.txt"),"inserted\n"); var old=Assembly.LoadFrom(@"D:\kcs-devteam-2027\detailing-softs\rcs-2023\kcs_common_RCS_SD\bin\Debug\kcs_common_RCS_SD.dll").GetType("kcs_common_RCS_SD.cls_Common_Func");
 int count=0;
 using(var t=doc.Database.TransactionManager.StartTransaction()){
 foreach(ObjectId id in (BlockTableRecord)t.GetObject(doc.Database.CurrentSpaceId,OpenMode.ForRead)){
 if(before.Contains(id))continue; var e=(Entity)t.GetObject(id,OpenMode.ForRead);
 using(var rb=e.GetXDataForApplication("RCS_REBAR")){
 if(rb==null)continue;var a=rb.AsArray();if(a.Length!=10)throw new System.Exception("RCS field count");
 string s=(string)a[2].Value;
 var label=(string)old.GetMethod("GetReBarLabelFromData").Invoke(null,new object[]{s});
 var fi=(string)old.GetMethod("GetReBarDiaFromData").Invoke(null,new object[]{s});
 var qty=(string)old.GetMethod("GetReBarQuantitiesFromData").Invoke(null,new object[]{s});
 if(string.IsNullOrWhiteSpace(label)||int.Parse(fi)<=0||int.Parse(qty)<=0)throw new System.Exception("legacy reader failed");
 foreach(int n in new[]{1,6}){
 string h=(string)a[n].Value;var target=doc.Database.GetObjectId(false,new Handle(Convert.ToInt64(h,16)),0);var linked=(Entity)t.GetObject(target,OpenMode.ForRead);
 if(n==1 && !(linked is BlockReference))throw new System.Exception("tag type");if(n==6 && !(linked is Dimension))throw new System.Exception("range type");
 using(var x=linked.GetXDataForApplication(n==1?"RCS_TAG":"RCS_DIM")){if(x==null||(string)x.AsArray()[1].Value!=e.Handle.ToString())throw new System.Exception("broken reciprocal link");}
 }
 count++;
 }
 }
 }
 if(count!=expected)throw new System.Exception("bar count "+count+"/"+expected);
 doc.Database.SaveAs(Path.Combine(root,"autocad-native.dwg"),DwgVersion.Current);
 File.WriteAllText(Path.Combine(root,"baseline-result.txt"),"PASS native AutoCAD "+count+" bars; legacy readers; reciprocal links; schedule export");
 }catch(System.Exception ex){File.WriteAllText(Path.Combine(root,"baseline-result.txt"),ex.ToString());}
 }
}





