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
        var output = Path.Combine(directory, "Kiem-tra-XREF.dwg");
        var selected = Path.Combine(directory, "Mau khung T1", "KhungTen.dwg");
        var projectFile = Path.Combine(directory, "Thu-lai.rcb26");
        var sourceDrawing = Path.Combine(directory, "Block.dwg");
        var capturedFile = Path.Combine(directory, "Block chon tu KSD.dwg");
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        try {
            using (var source = new ctrODA_Object()) {
                Require(source.OpenFile(sourceDrawing), "open Block.dwg from interactive RCB export");
                var handles = source.ReadModelSpaceEntities().Select(item => item.Handle).Where(h => {
                    string name = null;
                    return source.TryGetBlockReferenceDisplayNameByHandle(h, ref name) && name.StartsWith("RCB_KT_");
                }).ToArray();
                Require(handles.Length == 2, "find exactly two native title block references");
                var picked = Finish(clsRCB_TitleBlockReader.Capture_Title_Block(source, handles.Take(1)));
                Require(picked.SelectionDocumentPath == sourceDrawing && picked.ExternalSource == null, "KSD capture identifies an ordinary Block and protects its document");
                Require(picked.EmbeddedDwg.Length > 1000, "native bytes returned by KSD for selected Block");
                File.WriteAllBytes(capturedFile, picked.EmbeddedDwg);
                using (var reopened = new ctrODA_Object()) {
                    Require(reopened.OpenFile(capturedFile), "reopen captured native DWG");
                    var roots = reopened.ReadModelSpaceEntities();
                    var geometry = reopened.ExtractDrawingEntities(roots.Select(i => i.Handle).ToArray());
                    Require(roots.Count == 1 && geometry.Count > 300 && geometry.Count(i => i.Kind == OdaExtractedEntityKind.Text) >= 40,
                        "standalone captured DWG contains the selected frame with nested text and geometry only");
                }
            }
            ProjectData.cSTR_Project project = null;
            var errors = new List<string>();
            Require(AppProject.Try_Load(projectFile, ref project, ref errors), "load project saved by RCB after save-file dialog");
            Require(String.Equals(Path.GetFullPath(project.TitleBlock.SavedXrefPath), selected, StringComparison.OrdinalIgnoreCase), "RCB persisted the chosen DWG path");
            var floor = project.Floors.Single();
            var split = (clsRCB_SplitData.SplitResult)floor.GetType().GetProperty("SplitDrawing", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(floor);
            var req = new clsRCB_ExportRequest {Filename = projectFile, ProjectId=project.ProjectId, FloorId=floor.id, FramesOnly=true, LinkTitleBlock=true, BeamIds=floor.Beams.Select(b=>b.id).ToList()};
            Require(clsRCB_ExportDrawing.Try_Prepare(req, floor, new clsRCB_PreviewCache(), split, project.RenderSettings, errors, null, false, project.TitleBlock), "prepare actual RCB two-sheet data " + String.Join(" ", errors));
            var check = (Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>), typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License",flags));
            License.Configure(new Window{ShowInTaskbar=false}, () => false, s => Console.WriteLine(s));
            try {
                Require(Finish(License.PrepareStartupAsync()) && check(errors), "RCB license checked through KSD");
                var blockFile=Path.Combine(directory,"Kiem-tra-Block.dwg");
                using(var blockView=new ctrODA_Object()){
                    var docs=new CadDocumentManager();
                    CadManagedApi.Initialize(new CadApplication(docs,new CadCommandManager(),new CadSettingsService(Path.Combine(directory,"block-test-settings.json"))));
                    var service=new CadDocumentService(blockView);
                    Require(service.Create(blockFile),"create native Block destination on final build");
                    docs.Add(service);
                    ((CadEditor)service.Editor).SynchronousPointProvider=opts=>new PromptPointResult(PromptStatus.OK,new Point3d(1000,2600,0));
                    req.LinkTitleBlock=false;
                    var host=new KCS_Structural_Detailing.KCS_OdaObject();
                    var result=(clsRCB_ExportResponse)typeof(Export).GetMethod("Export_Beams_Ex_Run",flags).Invoke(null,new object[]{host,req,null,Path.Combine(directory,"CTK-block-test.txt"),check});
                    Require(result.Status=="ok" && result.BeamCount==1 && service.Save(),"native Block export and save on final build "+String.Join(" ",result.Messages));
                    service.Close();
                    req.LinkTitleBlock=true;
                }
                using(var reopenBlock=new ctrODA_Object()){
                    Require(reopenBlock.OpenFile(blockFile),"reopen regenerated Block DWG");
                    var titles=new List<string>();
                    foreach(var item in reopenBlock.ReadModelSpaceEntities()){
                        string name=null;
                        if(reopenBlock.TryGetBlockReferenceDisplayNameByHandle(item.Handle,ref name) && name.StartsWith("RCB_KT_"))titles.Add(name);
                    }
                    Require(titles.Count==2 && titles.Distinct().Count()==1 && reopenBlock.GetXrefs().Count==0,"exactly two embedded references to one local definition");
                }
                using (var viewer = new ctrODA_Object()) {
                    var docs = new CadDocumentManager();
                    CadManagedApi.Initialize(new CadApplication(docs, new CadCommandManager(), new CadSettingsService(Path.Combine(directory, "test-settings.json"))));
                    var service = new CadDocumentService(viewer);
                    Require(service.Create(output), "create a distinct destination DWG");
                    docs.Add(service);
                    int prompts = 0;
                    ((CadEditor)service.Editor).SynchronousPointProvider = options => { prompts++; return new PromptPointResult(PromptStatus.OK, new Point3d(1500,12000,0)); };
                    var host = new KCS_Structural_Detailing.KCS_OdaObject();
                    var result = (clsRCB_ExportResponse)typeof(Export).GetMethod("Export_Beams_Ex_Run", flags).Invoke(null, new object[]{host,req,null,Path.Combine(directory,"CTK-test.txt"),check});
                    Require(result.Status == "ok" && prompts == 1 && result.BeamCount == 1, "KSD export via its real host, status=" + result.Status + " " + String.Join(" ",result.Messages));
                    Require(service.Save(),"save KSD DWG");
                    service.Close();
                }
                using (var reopen = new ctrODA_Object()) {
                    Require(reopen.OpenFile(output), "reopen KSD DWG after closing the document");
                    var reference = reopen.GetXrefs().Single();
                    Require(reference.ReferenceCount == 2 && Path.GetFullPath(Path.Combine(directory,reference.StoredPath)) == selected,"one XREF definition with two placements pointing to " + reference.StoredPath);
                    var roots = reopen.ReadModelSpaceEntities();
                    int nativeRefs = 0;
                    foreach(var item in roots) {
                        string name=null;
                        if(!reopen.TryGetBlockReferenceDisplayNameByHandle(item.Handle,ref name) || name != reference.Name) continue;
                        var geometry=reopen.ExtractDrawingEntities(new [] {item.Handle});
                        Require(geometry.Count > 300 && geometry.Count(i => i.Kind == OdaExtractedEntityKind.Text) >= 40, "linked sheet retains title text and geometry");
                        nativeRefs++;
                    }
                    Require(roots.Count > 250 && nativeRefs == 2,"two persisted XREF frames and beam drawing in the saved DWG");
                }
            } finally { License.Shutdown(); }
        } finally { ctrODA_Object.ShutdownOda(); app.Shutdown(); }
    }
}