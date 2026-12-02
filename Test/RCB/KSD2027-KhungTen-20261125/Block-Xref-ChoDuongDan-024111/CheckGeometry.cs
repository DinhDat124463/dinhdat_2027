using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using kcs_common_oda;
using kcs_rcb_core;
using kcs_rcb_oda_2026;
using KCS.CAD.ApplicationServices;
using KCS.CAD.DocumentServices;
using KCS.CAD.ManagedApi;
using KCS.CAD.Commands.Core;
using KCS.CAD.Geometry;
using KCS.CAD.Settings;
using KCS.CAD.EditorInput;
using AppProject = kcs_rcb_app.clsRCB_Project;
using ProjectData = kcs_rcb_core.clsSYS_VAR;
using Export = kcs_rcb_oda_2026.Services.clsRCB_Export;
using License = KCS_Structural_Detailing.Services.Licensing.DetailingLicenseSession;

internal static class CheckTitle {
    [STAThread]
    private static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            foreach (var bin in args.Skip(1)) {
                foreach (var ext in new [] {".dll", ".exe"}) {
                    var path = Path.Combine(bin, new AssemblyName(e.Name).Name + ext);
                    if (File.Exists(path)) return Assembly.LoadFrom(path);
                }
            }
            return null;
        };
        try { Verify(args[0]); return 0; }
        catch (Exception e) { Console.WriteLine(e); return 1; }
    }
    private static T Finish<T>(Task<T> task) {
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!task.IsCompleted && timeout.Elapsed.TotalSeconds < 40) {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(2);
        }
        if (!task.IsCompleted) throw new TimeoutException();
        return task.GetAwaiter().GetResult();
    }
    private static void Require(bool state, string label) {
        if (!state) throw new InvalidOperationException(label);
        Console.WriteLine("PASS " + label);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Verify(string directory) {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new ProjectData.cSTR_Config_Settings(); settings.Set_Default();
        ProjectData.SYS_Config_Settings = settings;
        var issues = new List<string>();
        var previous = Path.Combine(Directory.GetParent(directory).FullName, "Run-091233367", "Khung-hinh-hoc.rcb26");
        var copy = Path.Combine(directory, "Khung-hinh-hoc-thu.rcb26");
        File.Copy(previous, copy, true);
        var resultFile = Path.Combine(directory, "XREF-tu-hinh-hoc.dwg");
        var selected = Path.Combine(directory, "Mau khung T1", "Khung tu hinh hoc.dwg");
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        try {
            ProjectData.cSTR_Project model = null;
            Require(AppProject.Try_Load(copy, ref model, ref issues) && model.TitleBlock.EmbeddedDwg == null, "open a geometry-only project");
            var check = (Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>),typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License",flags));
            License.Configure(new Window{ShowInTaskbar=false}, () => false, s => Console.WriteLine(s));
            try {
                Require(Finish(License.PrepareStartupAsync()) && check(issues), "license accepted");
                using(var viewer=new ctrODA_Object()){
                    var docs=new CadDocumentManager();
                    CadManagedApi.Initialize(new CadApplication(docs,new CadCommandManager(),new CadSettingsService(Path.Combine(directory,"legacy-test-settings.json"))));
                    var service=new CadDocumentService(viewer);
                    Require(service.Create(resultFile),"fresh geometry-only test DWG");
                    docs.Add(service);
                    string resources=null;
                    Require(viewer.ImportBlockDefinition(Path.Combine(directory,"Mau khung T1","KhungTen.dwg"),"ExistingTemplateStyles",ref resources), "load drawing with the original CAD styles required by the legacy vector data");
                    int prompts=0;
                    ((CadEditor)service.Editor).SynchronousPointProvider=opts=>{prompts++;return new PromptPointResult(PromptStatus.OK,new Point3d(400,2200,0));};
                    var host=new KCS_Structural_Detailing.KCS_OdaObject();
                    Func<clsRCB_ExportResponse> go=()=>{
                        var floor=model.Floors.First();
                        var split=(clsRCB_SplitData.SplitResult)floor.GetType().GetProperty("SplitDrawing",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(floor);
                        var req=new clsRCB_ExportRequest{Filename=copy,ProjectId=model.ProjectId,FloorId=floor.id,FramesOnly=true,LinkTitleBlock=true,BeamIds=floor.Beams.Select(b=>b.id).ToList()};
                        Require(clsRCB_ExportDrawing.Try_Prepare(req,floor,new clsRCB_PreviewCache(),split,model.RenderSettings,issues,null,false,model.TitleBlock),"prepare frames "+String.Join(" ",issues));
                        return (clsRCB_ExportResponse)typeof(Export).GetMethod("Export_Beams_Ex_Run",flags).Invoke(null,new object[]{host,req,null,Path.Combine(directory,"CTK-hinh-hoc.txt"),check});
                    };
                    var invalid=go();
                    Require(invalid.Status=="error" && invalid.Messages.Any(s=>s.Contains("Hoàn thành")) && prompts==0 && viewer.ReadModelSpaceEntities().Count==0, "reject an incomplete legacy hatch and roll back its temporary geometry");
                    var lines=new kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData();
                    var corners=new [] {new kcs_common.clsSYS_TYPE.cSTR_Point(0,0),new kcs_common.clsSYS_TYPE.cSTR_Point(420,0),new kcs_common.clsSYS_TYPE.cSTR_Point(420,297),new kcs_common.clsSYS_TYPE.cSTR_Point(0,297)};
                    for(int j=0;j<4;j++) lines.Add(new kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingLine{start_point=corners[j],end_point=corners[(j+1)%4],layer=kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.byName,layer_cad="0"});
                    lines.Add(new kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingText{text_string="KHUNG KSD",text_style_cad="Standard",height=3,insertPoint=new kcs_common.clsSYS_TYPE.cSTR_Point(12,16),layer=kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.byName,layer_cad="0"});
                    model.TitleBlock=molFunc_RCB_TitleBlock.Build_Title_Block(lines,kcs_common.clsSYS_TYPE.ENUM_PageSize.A3,issues);
                    Require(model.TitleBlock!=null && model.TitleBlock.EmbeddedDwg==null,"prepare a compatible legacy frame with no embedded DWG");
                    var ready=AppProject.Try_Save(model,copy,ref issues,null,null,false);
                    Require(ready,"persist compatible legacy frame "+String.Join(" ",issues));
                    var response=go();
                    Require(response.Status==clsRCB_ExportResponse.Save_Title_Block_Status && response.TitleBlockDwg.Length>1000 && prompts==0,"ask for template path before insertion: "+response.Status+" "+String.Join(" ",response.Messages));
                    Require(viewer.ReadModelSpaceEntities().Count==0 && viewer.GetXrefs().Count==0, "no visible geometry or XREF left in destination while selecting filename");
                    File.WriteAllBytes(selected,response.TitleBlockDwg);
                    model.TitleBlock.SavedXrefPath=selected;
                    model.TitleBlock.SavedXrefDefinition=molFunc_RCB_TitleBlock.Get_Title_Block_Definition_Name(model.TitleBlock);
                    var stored=AppProject.Try_Save(model,copy,ref issues,null,null,false); Require(stored,"save selected geometry-only template in a test project "+String.Join(" ",issues));
                    var result=go();
                    Require(result.Status=="ok" && prompts==1 && viewer.GetXrefs().Single().ReferenceCount>0,"export geometry-only project as a native XREF "+result.Status+" "+String.Join(" ",result.Messages));
                    Require(service.Save(),"save derived XREF drawing");
                    service.Close();
                }
                using(var db=new ctrODA_Object()){
                    Require(db.OpenFile(resultFile) && Path.GetFullPath(Path.Combine(directory,db.GetXrefs().Single().StoredPath))==selected,"reopen derived XREF DWG and resolve chosen file");
                }
            } finally { License.Shutdown(); }
        } finally { ctrODA_Object.ShutdownOda();app.Shutdown(); }
    }
}