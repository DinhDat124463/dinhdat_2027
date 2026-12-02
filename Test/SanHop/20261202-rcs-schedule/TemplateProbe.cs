using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
public class TemplateProbe {
 static double[] P(Point3d p) { return new [] {p.X,p.Y,p.Z}; }
 [CommandMethod("CHECKTEMPLATE")]
 public static void Run() {
 var root=@"D:\dinhdat_2027\Test\SanHop\20261202-rcs-schedule";
 try { using(var db=new Database(false,true)) {
 db.ReadDwgFile(@"C:\KetcauSoft\Com\KCS_STYLE.dwg",FileShare.Read,true,"");
 using(var tr=db.TransactionManager.StartTransaction()) {
 var bt=(BlockTable)tr.GetObject(db.BlockTableId,OpenMode.ForRead);
 var blocks=new List<object>();
 foreach(var name in new[]{"TK_6","TK_9","TK_2","THONGKE_TITLE","CTK_THKL","CTK_THKL2","RCS_Tag2Line"}){
 var b=(BlockTableRecord)tr.GetObject(bt[name],OpenMode.ForRead); var ents=new List<object>();
 foreach(ObjectId id in b){var e=(Entity)tr.GetObject(id,OpenMode.ForRead); var d=new Dictionary<string,object>();d["type"]=e.GetType().Name;
 var ln=e as Line; var mt=e as MText; var tx=e as DBText; var cir=e as Circle;
 if(ln!=null) d["points"]=new[]{P(ln.StartPoint),P(ln.EndPoint)};
 else if(mt!=null){d["contents"]=mt.Contents;d["text"]=mt.Text;d["attachment"]=mt.Attachment.ToString();d["position"]=P(mt.Location);d["height"]=mt.TextHeight;d["rotation"]=mt.Rotation;}
 else if(tx!=null){d["text"]=tx.TextString;d["height"]=tx.Height;d["widthFactor"]=tx.WidthFactor;d["rotation"]=tx.Rotation;d["style"]=((TextStyleTableRecord)tr.GetObject(tx.TextStyleId,OpenMode.ForRead)).Name;d["position"]=P(tx.Position);d["alignment"]=P(tx.AlignmentPoint);d["horizontal"]=tx.HorizontalMode.ToString();d["vertical"]=tx.VerticalMode.ToString(); var a=tx as AttributeDefinition;d["invisible"]=a!=null && a.Invisible;if(a!=null){d["tag"]=a.Tag;d["default"]=a.TextString;}}
 else if(cir!=null){d["center"]=P(cir.Center);d["radius"]=cir.Radius;}
 ents.Add(d);
 }
 blocks.Add(new {name=name,entities=ents});
 }
 File.WriteAllText(Path.Combine(root,"template-current.json"),new JavaScriptSerializer(){MaxJsonLength=int.MaxValue}.Serialize(blocks));
 }} }catch(System.Exception ex){File.WriteAllText(Path.Combine(root,"template-error.txt"),ex.ToString());}
 }
}
