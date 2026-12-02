using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Windows;
using kcs_common_oda;
using Newtonsoft.Json.Linq;

internal static class CheckDwg {
    [STAThread]
    static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s,e) => {
            foreach(var dir in args.Skip(1)) {
                var path = Path.Combine(dir,new AssemblyName(e.Name).Name+".dll");
                if(File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try { Run(args[0],args[1]); return 0; }
        catch(Exception ex){Console.Error.WriteLine(ex); return 1;}
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message); Console.WriteLine("PASS "+message);}
    static bool Near(double a,double b){return Math.Abs(a-b)<0.00001;}
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string directory,string bin){
        var data=JObject.Parse(File.ReadAllText(Path.Combine(directory,"CAD-probes.json")));
        var dwg=Path.Combine(directory,"AllType-D1-DIM-"+DateTime.Now.ToString("HHmmssfff")+".dwg");
        var sample=Path.Combine(Directory.GetParent(Directory.GetParent(bin).FullName).FullName,"DuLieuKiemTra","AllType.dwg");
        File.Copy(sample,dwg);
        File.SetAttributes(dwg,FileAttributes.Normal);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var handles=new List<string>();
        try{
            using(var db=new ctrODA_Object()){
                Require(db.OpenFile(dwg),"open independent AllType DWG test copy");
                foreach(var dim in (JArray)data["dims"]){
                    double x1=(double)dim["x1"],x2=(double)dim["x2"],y1=(double)dim["y1"],y2=(double)dim["y2"],foot=(double)dim["foot"]*(double)dim["side"];
                    bool horizontal=Near(y1,y2);
                    string handle=null,style=(string)dim["style"];
                    Require(db.GetDimStyleList().Contains(style),"drawing has native style "+style);
                    var defp = new []{horizontal?(x1+x2)/2:x1-foot,horizontal?y1+foot:(y1+y2)/2,0.0};
                    Require(db.AddRotatedDimension(new[]{x1,y1,0.0},new[]{x2,y2,0.0},defp,horizontal?0.0:Math.PI/2,style,(string)dim["label"],"0",ref handle,null),"write live rotated dimension");
                    db.SetDrawingOverrides(handle,-1,(double)dim["height"],(double)dim["factor"]);
                    handles.Add(handle);
                }
                var note=data["note"]; string noteHandle=null;
                Require(db.AddDbText((double)note["x"],(double)note["y"],0,(string)note["value"],(double)note["height"],1,0,0,0,(string)note["style"],"0",ref noteHandle,null),"write RCB annotation");
                handles.Add(noteHandle);
                Require(db.SaveDrawing(),"save native modelspace");
            }
            using(var db=new ctrODA_Object()){
                Require(db.OpenFile(dwg),"reopen native DWG");
                var records=db.ExtractDrawingEntities(handles).ToDictionary(o=>o.Handle,StringComparer.OrdinalIgnoreCase);
                for(int i=0;i<2;i++){
                    var dim=records[handles[i]];
                    OdaDimensionDefinition def=null;
                    Require(db.TryGetDimensionDefinition(handles[i],ref def),"read dimension extension points");
                    var p=def.ExtensionLine1Point;var q=def.ExtensionLine2Point;
                    double dist=Math.Sqrt((p.X-q.X)*(p.X-q.X)+(p.Y-q.Y)*(p.Y-q.Y));
                    Console.WriteLine("DWG "+dim.Name+" distance="+dist+" LFAC="+dim.WidthFactor+" DIMTXT="+dim.Height+" DIMSCALE="+dim.DimensionScale+" text="+dim.Text);
                    Require(Near(dist*dim.WidthFactor,i==0?5000:500),"native DIM measures "+(dist*dim.WidthFactor)+" mm");
                    Require(Near(dim.Height,2.5) && Near(dim.DimensionScale,25) && Near(dim.Height*dim.DimensionScale/25,2.5),"native dimension text plots at 2.5 mm");
                }
                var note=records[handles[2]];
                Require(Near(note.Height,62.5) && Near(note.Height/25,2.5),"native text plots at 2.5 mm");
                File.WriteAllText(Path.Combine(directory,"native-dwg-path.txt"),dwg);
            }
        }finally{ctrODA_Object.ShutdownOda();app.Shutdown();}
    }
}