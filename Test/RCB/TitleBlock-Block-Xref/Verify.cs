using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Security.Cryptography;
using Newtonsoft.Json;
using kcs_common_oda;
using kcs_drawingvisual;
using kcs_rcb_core;
using kcs_rcb_oda_2026;
using KCS.CAD.DocumentServices;
using KCS.CAD.ApplicationServices;
using KCS.CAD.Settings;
using KCS.CAD.ManagedApi;
using KCS.CAD.Commands.Core;
using S = kcs_rcb_core.clsSYS_VAR;
using C = kcs_common.clsSYS_TYPE;
using D = kcs_drawingvisual.clsSYS_TYPE;
using L = kcs_rcb_core.clsRCB_SplitData;
using T = kcs_rcb_core.molFunc_RCB_TitleBlock;
using R = RCB_2026.clsRCB_Project;
using O = kcs_rcb_oda_2026.Services.clsRCB_Export;
using Licensing = KCS_Structural_Detailing.Services.Licensing.DetailingLicenseSession;

static class Program {
    [STAThread]
    static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s,e) => {
            foreach (var dir in args.Skip(2).Take(2)) {
                foreach(var ext in new[]{".dll",".exe"}) {
                    var path=Path.Combine(dir,new AssemblyName(e.Name).Name+ext);
                    if(File.Exists(path)) return Assembly.LoadFrom(path);
                }
            }
            return null;
        };
        try { Verify.Start(args); return 0; } catch (Exception ex) { Console.WriteLine("FAIL "+ex); return 1; }
    }
}
public interface ITestCadDocument : KCS_Interface_ODAHost, IRCB_TitleBlockHost {}
static partial class Verify {
    static string run, projectPath, srcPath, output; static List<string> errors=new List<string>();
    static BindingFlags sn = BindingFlags.Static|BindingFlags.NonPublic;
    static void Check(bool ok,string msg) { if(!ok) throw new Exception(msg+" "+String.Join(" | ",errors)); Console.WriteLine("PASS "+msg); }
    static string FileHash(string path) { using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)); }
    static string Hash(byte[] value) { using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(value)); }
    static TVal Wait<TVal>(Task<TVal> task) {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while(!task.IsCompleted && timer.Elapsed.TotalSeconds<120) {
            var frame=new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>frame.Continue=false));
            Dispatcher.PushFrame(frame); Thread.Sleep(3);
        }
        if(!task.IsCompleted)throw new TimeoutException(); return task.GetAwaiter().GetResult();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Start(string[] args) {
        run=args[1]; projectPath=Path.Combine(run,"Khung-ten.rcb26"); srcPath=Path.Combine(run,"XREF_KHUNGTEN.dwg"); output=Path.Combine(run,"Hai-to.dwg");
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var defaults=new S.cSTR_Config_Settings(); defaults.Set_Default(); S.SYS_Config_Settings=defaults;
        try {
            if(args[0]=="save") Save(args[4]); else if(args[0]=="export") Export(); else if(args[0]=="verify") VerifyOutput(); else if(args[0]=="geometry") CompareGeometry(); else if(args[0]=="ipc") SelectionIpc(); else if(args[0]=="xref") ExternalReference(); else if(args[0]=="legacy") Legacy(); else Modes(args[0]);
        } finally { ctrODA_Object.ShutdownOda(); app.Shutdown(); }
    }
    static string[] TextAndStyles(IEnumerable<OdaExtractedEntity> items) {
        return items.Where(x=>x.Kind==OdaExtractedEntityKind.Text).Select(x=>x.TextStyleName+"|"+x.Text).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    }
    static string[] Counts(IEnumerable<OdaExtractedEntity> items) {
        return items.GroupBy(x=>x.Kind).OrderBy(x=>x.Key).Select(x=>x.Key+"="+x.Count()).ToArray();
    }
    static PropertyInfo FloorData(string name) { return typeof(S.cSTR_Floor).GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public); }
    static L.SplitResult Layout(S.cSTR_Floor floor) { return (L.SplitResult)FloorData("SplitDrawing").GetValue(floor,null); }
    static void Save(string original) {
        File.Copy(original,srcPath);
        var before=FileHash(original);
        var captured=Wait(clsRCB_TitleBlockReader.Read_Dwg(srcPath,errors)) as cSTR_RCB_TitleBlockDrawing;
        Check(captured!=null && captured.EmbeddedDwg.Length>10000,"DWG reader returns a standalone CAD template");
        var title=T.Build_Title_Block(captured,C.ENUM_PageSize.A3,errors);
        Check(title!=null && title.EmbeddedDwg.SequenceEqual(captured.EmbeddedDwg),"A3 recognition retains DWG");
        var b=title.SourceBounds;
        Console.WriteLine("Source WCS: "+b.X1+","+b.Y1+" to "+b.X2+","+b.Y2+"; preview primitives="+captured.Count);
        title=T.Set_Title_Block_Region(title,"drawing_space",new List<C.cSTR_Point>{new C.cSTR_Point(650,500),new C.cSTR_Point(28000,500),new C.cSTR_Point(28000,21600),new C.cSTR_Point(650,21600)},errors);
        Check(title!=null && T.Validate_Title_Block(title,errors),"off-center manual drawing space can be applied");
        title.SourceName="XREF_KHUNGTEN.dwg";
        using(var src=new ctrODA_Object()) {
            Check(Wait(src.OpenFileAsync(srcPath,false)),"open isolated source CAD database");
            var roots=src.ReadModelSpaceEntities().Select(x=>x.Handle).ToArray();
            var entities=src.ExtractDrawingEntities(roots);
            File.WriteAllText(Path.Combine(run,"CAD-source.json"),JsonConvert.SerializeObject(new {Counts=Counts(entities),Texts=TextAndStyles(entities)}));
            Console.WriteLine("CAD source roots="+roots.Length+" inside="+entities.Count+" "+String.Join(", ",Counts(entities)));
            string marker="";
            Check(src.AddLine(-50000,-50000,0,-51000,-49000,0,"0",ref marker),"add unrelated line in memory for selection test");
            var selected=src.SelectEntitiesInWorldWindow(-1000,-1000,40000,27000);
            Check(selected.Any() && !selected.Contains(marker),"KSD window isolates source title block from unrelated entity");
            var fromKsd=Wait(clsRCB_TitleBlockReader.Capture_Title_Block(src,selected));
            var capturedPath=Path.Combine(run,"KSD-selection.dwg");
            File.WriteAllBytes(capturedPath,fromKsd.EmbeddedDwg);
            using(var selectedDb=new ctrODA_Object()) {
                Check(Wait(selectedDb.OpenFileAsync(capturedPath,false)) && Counts(selectedDb.ExtractDrawingEntities()).SequenceEqual(Counts(entities)) && TextAndStyles(selectedDb.ExtractDrawingEntities()).SequenceEqual(TextAndStyles(entities)),"KSD-selected DWG exactly preserves geometry counts and text styles");
            }
        }
        var cfg=new S.cSTR_Config_Settings(); cfg.Set_Default(); S.SYS_Config_Settings=cfg;
        var project=new S.cSTR_Project{Name="Hai tờ thử khung tên",RenderSettings=cfg,TitleBlock=title,SectionNoteSettings=new cSTR_RBS_NoteSettingsFile(),CommonDrawingConfig=kcs_common.clsKCS_Config.KCS_Config_Get_to_String()};
        for(int index=1;index<=1;index++) {
            var floor=new S.cSTR_Floor{id=index,Name="T"+index,Level="+"+index};
            floor.Beams.Add(new S.cSTR_Beam{id=1,Name="D"+index,Model=kcs_rcb_core.clsRCB_Project.Create_Default_Model(cfg)});
            var region=title.Config.drawing_space;
            L.SplitSettings settings=null; int scale=index==1?25:30;
            Check(clsRCB_SplitDrawing.Try_Create_Settings_From_Title_Block(region.Get_Dx(),region.Get_Dy(),scale,cfg.DrawScale,ref settings,errors,L.SplitArrangement.Sections_With_Elevation,10),"create drawing space on floor "+index);
            settings.Place_Full_In_Frame=true;
            L.SplitResult split=null;
            Check(clsRCB_SplitDrawing.Try_Split(floor,settings,cfg,project.SectionNoteSettings,ref split,errors),"create genuine accepted beam layout "+index);
            var count=clsRCB_SplitDrawing.Get_Space_Regions(split).Count;
            Check(count==2,"two sheets on floor "+index+" (found "+count+")");
            FloorData("SplitDrawing").SetValue(floor,split,null);
            FloorData("SplitDrawingSourceKey").SetValue(floor,typeof(R).GetMethod("Get_Floor_Split_Source_Key",sn).Invoke(null,new object[]{floor}),null);
            project.Floors.Add(floor);
        }
        Check(R.Try_Save(project,projectPath,ref errors,null,null,true),"save two layouts and DWG with application project writer");
        File.WriteAllText(Path.Combine(run,"embed.sha256"),Hash(title.EmbeddedDwg));
        File.Move(srcPath,Path.Combine(run,"moved-original-copy.dwg"));
        Check(!File.Exists(srcPath) && FileHash(original)==before,"source copy moved; original DWG stays byte-identical");
    }
    static S.cSTR_Project Reopen() {
        S.cSTR_Project p=null;
        Check(!File.Exists(srcPath) && R.Try_Load(projectPath,ref p,ref errors),"reopen project without original source path in a fresh process");
        Check(Hash(p.TitleBlock.EmbeddedDwg)==File.ReadAllText(Path.Combine(run,"embed.sha256")),"embedded DWG bytes match after restart");
        return p;
    }
    static void Preview(cSTR_RCB_TitleBlockData title) {
        var control=new RCB_2026.ucRCB_TitleBlockEditor(title,null,null,data=>true);
        control.Measure(new Size(1500,864)); control.Arrange(new Rect(0,0,1500,864)); control.UpdateLayout();
        typeof(RCB_2026.ucRCB_TitleBlockEditor).GetMethod("Refresh_Editor",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(control,new object[]{true,null});
        control.UpdateLayout();
        var widget=(kcs_drawingvisual.ctrDrawingVisual)control.FindName("preview");
        Check(widget!=null && !widget.config_isWithThickness,"actual title block preview uses one-pixel strokes");
        var bmp=new RenderTargetBitmap(1500,864,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(control);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(run,"Xem-truoc.png")))png.Save(stream);
    }
    sealed class PointHost : RealProxy {
        readonly KCS_Structural_Detailing.KCS_OdaObject inner=new KCS_Structural_Detailing.KCS_OdaObject();
        public int Imports; public bool CancelPoint, FailDrawing;
        readonly Dictionary<string,Action> commands=new Dictionary<string,Action>();
        public List<C.cSTR_Point> WindowPoints;
        public PointHost():base(typeof(ITestCadDocument)) {}
        public override IMessage Invoke(IMessage message) {
            var call=(IMethodCallMessage)message;
            try {
                object value;
                if(call.MethodName=="Register_CommandAlias") { commands[(string)call.Args[0]]=(Action)call.Args[1]; value=true; }
                else if(call.MethodName=="Run_Command" && commands.ContainsKey((string)call.Args[0])) { commands[(string)call.Args[0]](); value=true; }
                else if(call.MethodName=="Get_Window" && WindowPoints!=null) value=WindowPoints;
                else if(call.MethodName=="Get_Point")value=CancelPoint ? null : new C.cSTR_Point(1500,12000); else if(call.MethodName=="Execute_Drawing" && FailDrawing) throw new IOException("Injected draw failure");
                else { if(call.MethodName=="Import_Title_Block")Imports++; value=((MethodInfo)call.MethodBase).Invoke(inner,call.Args); }
                return new ReturnMessage(value,call.Args,call.ArgCount,call.LogicalCallContext,call);
            } catch(Exception ex){return new ReturnMessage(ex.InnerException??ex,call);}
        }
    }
    static void Export() {
        var p=Reopen(); Preview(p.TitleBlock);
        var entries=new List<clsRCB_ExportRequest>();
        foreach(var floor in p.Floors) {
            var layout=Layout(floor);
            Check(layout!=null && clsRCB_SplitDrawing.Get_Space_Regions(layout).Count==2,"accepted sheets restored "+floor.Name);
            var req=new clsRCB_ExportRequest{Filename=projectPath,ProjectId=p.ProjectId,FloorId=floor.id,BeamIds=floor.Beams.Select(x=>x.id).ToList(),FramesOnly=true};
            var cache=new clsRCB_PreviewCache();
            Check(clsRCB_ExportDrawing.Try_Prepare(req,floor,cache,layout,p.RenderSettings,errors,null,false,p.TitleBlock),"normal RCB frames-only payload "+floor.Name);
            entries.Add(req);
            if(floor==p.Floors[0]) {
                var full=new clsRCB_ExportRequest{Filename=projectPath,ProjectId=p.ProjectId,FloorId=floor.id,BeamIds=req.BeamIds,FramesOnly=false};
                Check(clsRCB_ExportDrawing.Try_Prepare(full,floor,cache,null,p.RenderSettings,errors,null,false,p.TitleBlock) && !full.DrawingPayload.Contains("RCB_KT_"),"full-beam export stays separate from sheet templates");
            }
        }
        var name=T.Get_Title_Block_Definition_Name(p.TitleBlock);
        using(var viewer=new ctrODA_Object()) {
            var docs=new CadDocumentManager();var service=new CadDocumentService(viewer);
            CadManagedApi.Initialize(new CadApplication(docs,new CadCommandManager(),new CadSettingsService(Path.Combine(run,"ksd-settings.json"))));
            Check(service.Create(output),"create real KSD destination drawing"); docs.Add(service);
            var host=new PointHost();var proxy=(ITestCadDocument)host.GetTransparentProxy();
            var request=entries.Single();
            var callback=typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License",sn);
            var check=(Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>),callback);
            var owner=new Window{ShowInTaskbar=false};
            Licensing.Configure(owner,()=>false,s=>Console.WriteLine(s));
            try {
                Check(Wait(Licensing.PrepareStartupAsync()) && check(errors),"KSD licensing session initialized");
                var runExport=typeof(O).GetMethod("Export_Beams_Ex_Run",sn);
                var res=(clsRCB_ExportResponse)runExport.Invoke(null,new object[]{proxy,request,null,Path.Combine(run,"CTK.txt"),check});
                Check(res.Status=="ok" && res.BeamCount==1,"actual beam and two sheets exported: "+res.Status+" "+String.Join(" | ",res.Messages));
                Check(host.Imports==1,"only one DWG definition imported for the batch");
                var ensure=typeof(O).GetMethod("Export_Beams_Ex_Import_Title_Block",sn);
                ensure.Invoke(null,new object[]{proxy,new D.KCS_DrawingObjectData(),p.TitleBlock,name});
                Check(host.Imports==1 && viewer.GetBlockList().Count(x=>x==name)==1,"repeat insertion reuses the existing definition");
                Check(service.Save(),"save real destination DWG"); service.Close();
            } finally { Licensing.Shutdown(); }
        }
    }
    static string ExtraFolder(string name) {
        var path=Path.Combine(run,name+"-"+DateTime.UtcNow.ToString("HHmmssfff"));
        Directory.CreateDirectory(path); return path;
    }
    static CadDocumentService Service(ctrODA_Object viewer,string folder) {
        var docs=new CadDocumentManager(); var service=new CadDocumentService(viewer);
        CadManagedApi.Initialize(new CadApplication(docs,new CadCommandManager(),new CadSettingsService(Path.Combine(folder,"settings.json"))));
        docs.Add(service); return service;
    }
    static void SelectionIpc() {
        var folder=ExtraFolder("ipc");
        var ports=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(x=>x.Port);
        Check(!ports.Contains(21032) && !ports.Contains(20032),"local RCB/KSD ports are free");
        var working=Path.Combine(folder,"source.dwg");
        File.Copy(Path.Combine(run,"moved-original-copy.dwg"),working);
        using(var viewer=new ctrODA_Object()) {
            var service=Service(viewer,folder);
            Check(service.Create(Path.Combine(folder,"select-in-KSD.dwg")),"KSD creates document for window selection");
            using(var source=new ctrODA_Object()) {
                Check(Wait(source.OpenFileAsync(working,false)),"open original fixture in isolated model space");
                var originals=source.ReadModelSpaceEntities().Select(x=>x.Handle).ToArray();
                Check(viewer.PasteEntitiesFrom(source,originals,0,0,0).Count==originals.Length,"transfer source geometry into active KSD document for actual window selection");
            }
            string far="";
            Check(viewer.AddLine(-51000,-50000,0,-49000,-51000,0,"0",ref far),"KSD fixture includes unrelated geometry outside selection");
            var host=new PointHost{WindowPoints=new List<C.cSTR_Point>{new C.cSTR_Point(-1000,-1000),new C.cSTR_Point(40000,27000)}};
            using(var app=new RCB_2026.clsRCB_CadConnection(false)) {
                try {
                    Check(clsRCB.RCB_Api((ITestCadDocument)host.GetTransparentProxy(),errors),"KSD starts title-block command receiver");
                    Check(Wait(app.Start_Receiving(errors)),"RCB starts title-block receiver");
                    var received=Wait(app.Request_Title_Block(errors)) as cSTR_RCB_TitleBlockDrawing;
                    Check(received!=null && received.Count==391 && received.EmbeddedDwg.Length>10000,"KSD window pick returns complete DWG and only selected geometry to RCB via localhost");
                    var chosen=Path.Combine(folder,"selected-by-KSD.dwg"); File.WriteAllBytes(chosen,received.EmbeddedDwg);
                    var baseline=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(run,"CAD-source.json")));
                    using(var db=new ctrODA_Object()) {
                        Check(Wait(db.OpenFileAsync(chosen,false)) && Counts(db.ExtractDrawingEntities()).SequenceEqual(baseline["Counts"].ToObject<string[]>()) &&
                              TextAndStyles(db.ExtractDrawingEntities()).SequenceEqual(baseline["Texts"].ToObject<string[]>()),"DWG received by RCB via KSD preserves real block contents, text and styles");
                    }
                } finally { clsRCB.RCB_Api_Stop(); }
            }
            service.Close();
        }
    }
    static void ExternalReference() {
        var folder=ExtraFolder("xref");
        var external=Path.Combine(folder,"external.dwg");
        var model=Path.Combine(folder,"title-with-relative-ref.dwg");
        var normalized=Path.Combine(folder,"contained.dwg");
        using(var detail=new ctrODA_Object()) {
            Check(Wait(detail.CreateNewDrawingAsync(external,false)),"create external DWG fixture");string tag="";
            Check(detail.AddDbText(25,35,0,"EXTERNAL_NOTE",3,1,0,0,0,"Standard","0",ref tag) && detail.SaveDrawing(false),"save text in external file");
        }
        using(var parent=new ctrODA_Object()) {
            Check(Wait(parent.CreateNewDrawingAsync(model,false)) && parent.AddRectangle(0,0,420,297,"0"),"create title block with external detail");
            string name="",handle="";
            Check(parent.AttachXref(external,"external.dwg","RcbExternalNote",10,10,0,1,0,false,ref name,ref handle) && parent.SaveDrawing(false),"attach external DWG by relative path");
        }
        var captured=Wait(clsRCB_TitleBlockReader.Read_Dwg(model,errors)) as cSTR_RCB_TitleBlockDrawing;
        Check(captured!=null,"capture DWG with relative XREF");
        File.WriteAllBytes(normalized,captured.EmbeddedDwg);File.Move(external,Path.Combine(folder,"moved-external.dwg"));
        using(var open=new ctrODA_Object()) {
            Check(Wait(open.OpenFileAsync(normalized,false)) && !open.GetXrefs().Any(x=>x.ReferenceCount>0) &&
                open.ExtractDrawingEntities().Any(x=>x.Kind==OdaExtractedEntityKind.Text && x.Text=="EXTERNAL_NOTE"),"embedded relative XREF text reopens without dependent DWG");
        }
    }
    static void Legacy() {
        var folder=ExtraFolder("legacy"); var loaded=Reopen();
        var symbols=Path.Combine(folder,"existing-target-styles.dwg");
        File.WriteAllBytes(symbols,loaded.TitleBlock.EmbeddedDwg);
        loaded.TitleBlock.EmbeddedDwg=null;
        var projectFile=Path.Combine(folder,"old-vector-only.rcb26");
        Check(R.Try_Save(loaded,projectFile,ref errors,null,null,true),"write a pre-embedded project with only its saved vector geometry");
        S.cSTR_Project old=null; Check(R.Try_Load(projectFile,ref old,ref errors) && old.TitleBlock.EmbeddedDwg==null,"legacy project reopens with only its original vector data");
        var drawing=new D.KCS_DrawingObjectData(); T.Add_Title_Block_References(drawing,Layout(old.Floors[0]),old.TitleBlock);
        using(var viewer=new ctrODA_Object()) {
            var service=Service(viewer,folder);Check(service.Create(Path.Combine(folder,"Legacy.dwg")),"create real KSD drawing for legacy template");
            var cad=new KCS_Structural_Detailing.KCS_OdaObject();var name=T.Get_Title_Block_Definition_Name(old.TitleBlock);
            var insert=typeof(O).GetMethod("Export_Beams_Ex_Import_Title_Block",sn);
            bool caseHandled=false;
            try { insert.Invoke(null,new object[]{cad,drawing,old.TitleBlock,name});caseHandled=true; }
            catch(TargetInvocationException err) {
                bool message=err.InnerException!=null && err.InnerException.Message.Contains("Hoàn thành");
                Check(message && viewer.ReadModelSpaceEntities().Count==0,"legacy file missing CAD definitions gives a recovery message before placing any sheet");
            }
            if(!caseHandled) {
                string definition="";
                Check(viewer.ImportBlockDefinition(symbols,"TARGET_EXISTING_SYMBOLS",ref definition),"prepare destination that already contains original styles for legacy compatibility");
                try { insert.Invoke(null,new object[]{cad,drawing,old.TitleBlock,name}); }
                catch(TargetInvocationException ex) {
                    Check(ex.InnerException!=null && ex.InnerException.Message.Contains("Hoàn thành") &&
                          ex.GetBaseException().Message.ToUpperInvariant().Contains("HATCH") && viewer.ReadModelSpaceEntities().Count==0,
                          "old flattened hatch cannot be rebuilt losslessly; RCB reports recovery and rolls back every temporary entity");
                    var data=new D.KCS_DrawingObjectData();
                    var corners=new[]{new C.cSTR_Point(0,0),new C.cSTR_Point(420,0),new C.cSTR_Point(420,297),new C.cSTR_Point(0,297)};
                    for(int j=0;j<corners.Length;j++) data.Add(new D.cSTR_DrawingLine{start_point=corners[j],end_point=corners[(j+1)%corners.Length],layer=C.ENUM_DrawingObjectLayer.byName,layer_cad="0"});
                    data.Add(new D.cSTR_DrawingText{text_string="LEGACY TITLE",text_style_cad="Standard",height=3,insertPoint=new C.cSTR_Point(17,22),layer=C.ENUM_DrawingObjectLayer.byName,layer_cad="0"});
                    old.TitleBlock=T.Build_Title_Block(data,C.ENUM_PageSize.A3,errors);
                    Check(old.TitleBlock!=null && old.TitleBlock.EmbeddedDwg==null && T.Validate_Title_Block(old.TitleBlock,errors),"recognize valid older vector format for a separate compatible template");
                    drawing=new D.KCS_DrawingObjectData();T.Add_Title_Block_References(drawing,Layout(old.Floors[0]),old.TitleBlock);
                    name=T.Get_Title_Block_Definition_Name(old.TitleBlock);
                    insert.Invoke(null,new object[]{cad,drawing,old.TitleBlock,name});
                }
            }
            var resolved=drawing.OfType<D.cSTR_DrawingBlock>().First().block_name;
            var names=viewer.GetBlockList();
            Console.WriteLine("Legacy requested="+name+"; resolved="+resolved+"; matching names="+string.Join(", ",names.Where(n=>n.StartsWith("RCB",StringComparison.OrdinalIgnoreCase))));
            var editable=viewer.GetEditableBlockList();
            Console.WriteLine("All blocks: "+names.Count+"; editable: "+editable.Count+"; editable matched: "+string.Join(", ",editable.Where(n=>n.StartsWith("RCB",StringComparison.OrdinalIgnoreCase)))+"; roots before: "+viewer.ReadModelSpaceEntities().Count);
            Check(editable.Contains(resolved,StringComparer.OrdinalIgnoreCase) && drawing.Count==2,"two references point to an existing CAD definition before its first use");
            insert.Invoke(null,new object[]{cad,drawing,old.TitleBlock,name});
            Check(viewer.GetEditableBlockList().Count(n=>n.StartsWith(name,StringComparison.OrdinalIgnoreCase))==1 && viewer.ReadModelSpaceEntities().Count==0,"repeat lookup reuses even an unreferenced legacy definition");
            cad.Draw(drawing,new C.cSTR_Point(0,0));
            var roots=viewer.ReadModelSpaceEntities(); var titleObjects=viewer.ExtractDrawingEntities(new[]{roots[0].Handle});
            Check(roots.Count==2 && titleObjects.Count(x=>x.Kind==OdaExtractedEntityKind.Line)>=4 && titleObjects.Any(x=>x.Kind==OdaExtractedEntityKind.Text),"compatible legacy vector geometry inserted twice in real KSD drawing");
            var external=T.Get_Title_Block_Definition_Name(old.TitleBlock)+".dwg";
            var valid=typeof(O).GetMethod("Export_Beams_Ex_Link_Title_Block",sn);
            var links=new D.KCS_DrawingObjectData();T.Add_Title_Block_References(links,Layout(old.Floors[0]),old.TitleBlock);
            valid.Invoke(null,new object[]{cad,links,old.TitleBlock,name,projectFile,null});
            cad.Draw(links,new C.cSTR_Point(0,-20000));
            Check(File.Exists(Path.Combine(folder,external)) && viewer.GetXrefs().Single().ReferenceCount==2,"compatible vector-only old project materializes a durable native DWG with two real XREF placements");
            Check(service.Save(),"save CAD result with vector-only template");service.Close();
        }
    }
    static bool PointsMatch(IList<OdaPoint3D> original,IList<OdaPoint3D> actual,OdaPoint3D origin,double minX,double minY,double scale) {
        if(original.Count!=actual.Count)return false;
        for(int i=0;i<original.Count;i++) {
            var a=original[i]; var b=actual[i];
            if(Math.Abs((a.X-minX)*scale+origin.X-b.X)>.02 || Math.Abs((a.Y-minY)*scale+origin.Y-b.Y)>.02)return false;
        }
        return true;
    }
    static bool Equivalent(OdaExtractedEntity src,OdaExtractedEntity dst,OdaPoint3D origin,double minX,double minY,double scale) {
        return src.Kind==dst.Kind && src.LayerName==dst.LayerName && src.Text==dst.Text && src.TextStyleName==dst.TextStyleName &&
            src.ColorIndex==dst.ColorIndex && src.PatternName==dst.PatternName && src.IsClosed==dst.IsClosed &&
            src.Attributes.Count==dst.Attributes.Count && src.Attributes.All(item=>dst.Attributes.ContainsKey(item.Key) && dst.Attributes[item.Key]==item.Value) &&
            src.Bulges.SequenceEqual(dst.Bulges) && src.LoopOffsets.SequenceEqual(dst.LoopOffsets) &&
            PointsMatch(src.Points,dst.Points,origin,minX,minY,scale) && PointsMatch(src.VertexPoints,dst.VertexPoints,origin,minX,minY,scale);
    }
    static void CompareGeometry() {
        var title=Reopen().TitleBlock; var name=T.Get_Title_Block_Definition_Name(title);
        using(var source=new ctrODA_Object())using(var dest=new ctrODA_Object()) {
            Check(Wait(source.OpenFileAsync(Path.Combine(run,"moved-original-copy.dwg"),false)) && Wait(dest.OpenFileAsync(output,false)),"open comparison databases after exporting without source");
            var originals=source.ExtractDrawingEntities();
            var groups=dest.ReadModelSpaceEntities().Where(x=>x.TypeName.IndexOf("BlockReference",StringComparison.OrdinalIgnoreCase)>=0).Select(x=>dest.ExtractDrawingEntities(new[]{x.Handle})).Where(g=>g.Count>0 && g[0].Name==name).ToList();
            Check(groups.Count==2,"two native references for geometry comparison");
            int sheet=0;
            foreach(var group in groups) {
                var wrapper=group[0]; var remaining=group.Skip(1).ToList(); double x=(double)title.SourceBounds.X1,y=(double)title.SourceBounds.Y1;
                foreach(var item in originals) {
                    int match=remaining.FindIndex(d=>Equivalent(item,d,wrapper.Points[0],x,y,wrapper.Scale));
                    if(match<0) throw new Exception("Could not match source "+item.Handle+" "+item.Kind+" "+item.LayerName+" "+item.Text);
                    remaining.RemoveAt(match);
                }
                Check(remaining.Count==0,"sheet "+(++sheet)+" matches all source geometry vertices within 0.02 DWG units, layers, color indices, hatch loops, text, styles and attributes");
            }
        }
    }
    static void VerifyOutput() {
        var p=Reopen(); var title=p.TitleBlock; var name=T.Get_Title_Block_Definition_Name(title);
        var sample=new L.SplitResult();
        sample.SharedFrames.Add(new L.SplitFrame{BeamId=7,Key=-1,Bounds=new Rect(1850,5000,10000,6500),Scale=25,Factor=1.15m});
        sample.SharedFrames.Add(new L.SplitFrame{BeamId=8,Key=-2,Bounds=new Rect(18000,-2500,12200,7600),Scale=30,Factor=1m});
        var sheetReferences=new D.KCS_DrawingObjectData(); T.Add_Title_Block_References(sheetReferences,sample,title);
        for(int i=0;i<sample.SharedFrames.Count;i++) {
            var f=sample.SharedFrames[i];var b=(D.cSTR_DrawingBlock)sheetReferences[i];
            var center=title.Config.drawing_space.Get_MidPoint(); var scale=f.Scale*f.Factor;
            Check(Math.Abs(b.scale-(double)(title.Config.outer_frame.Get_Dx()/title.SourceBounds.Get_Dx()*scale))<1e-8 &&
              Math.Abs((double)(b.insertPoint.X+center.X*scale)-(f.Bounds.Left+f.Bounds.Width/2))<.001 &&
              Math.Abs((double)(b.insertPoint.Y+center.Y*scale)-(f.Bounds.Top+f.Bounds.Height/2))<.001,"off-center drawing space alignment at scale "+f.Scale+" x "+f.Factor);
        }
        var source=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(run,"CAD-source.json")));
        using(var db=new ctrODA_Object()) {
            Check(Wait(db.OpenFileAsync(output,false)),"reopen exported DWG");
            var top=db.ReadModelSpaceEntities();
            var groups=top.Where(x=>x.TypeName.IndexOf("BlockReference",StringComparison.OrdinalIgnoreCase)>=0).Select(x=>db.ExtractDrawingEntities(new[]{x.Handle})).Where(g=>g.Count>0 && g[0].Name==name).ToList();
            Check(groups.Count==2,"exactly two native title block references in model space");
            var ordered=groups.OrderBy(g=>g[0].Points[0].X).ToList();
            for(int ix=0;ix<ordered.Count;ix++) {
                var data=ordered[ix]; var wrapper=data[0];var inside=data.Skip(1).ToList();
                Check(Counts(inside).SequenceEqual(source["Counts"].ToObject<string[]>()) && TextAndStyles(inside).SequenceEqual(source["Texts"].ToObject<string[]>()),"sheet "+(ix+1)+" matches every source entity count, original text and text style");
                var expected=clsRCB_SplitDrawing.Get_Space_Regions(Layout(p.Floors[0]))[ix];
                var paperScale=expected.Item4*clsRCB_SplitDrawing.Get_Space_Factor(Layout(p.Floors[0]),expected.Item1,expected.Item2);
                double scale=(double)(title.Config.outer_frame.Get_Dx()/title.SourceBounds.Get_Dx()*paperScale);
                Check(Math.Abs(wrapper.Scale-scale)<1e-7,"sheet "+(ix+1)+" scale agrees with saved layout");
                var border=inside.Where(x=>String.Equals(x.LayerName,"Tpl_Bound",StringComparison.OrdinalIgnoreCase) && x.Kind==OdaExtractedEntityKind.Polyline).SelectMany(x=>x.Points).ToList();
                Check(border.Count>=4 && Math.Abs(border.Min(x=>x.X)-wrapper.Points[0].X)<.02 && Math.Abs(border.Min(x=>x.Y)-wrapper.Points[0].Y)<.02,"sheet "+(ix+1)+" lower left of actual border equals insert origin");
                Console.WriteLine("sheet "+(ix+1)+" scale="+wrapper.Scale+" native items="+inside.Count+" origin="+wrapper.Points[0].X+","+wrapper.Points[0].Y);
                if(ix==0) Check(Math.Abs(border.Min(x=>x.X)-1500)<.05 && Math.Abs(border.Max(x=>x.Y)-12000)<.05,"first physical sheet anchored at selected top left (1500,12000)");
            }
        }
    }
}