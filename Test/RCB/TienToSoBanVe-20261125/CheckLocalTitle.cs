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
        var ports = System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(p => p.Port).ToArray();
        // Require(!ports.Contains((int)kcs_rcb_app.clsRCB_CadConnection.RCB_Port) && !ports.Contains((int)kcs_rcb_oda_2026.clsRCB_CadConnection.Cad_Port), "RCB and KSD test ports available");
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var dispatcher = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        var rcbWindow = new kcs_rcb_app.MainWindow();
        var errors = new List<string>();
        var instance = BindingFlags.Instance | BindingFlags.NonPublic;
        var statics = BindingFlags.Static | BindingFlags.NonPublic;
        var prepare = typeof(kcs_rcb_app.MainWindow).GetMethod("Prepare_Export_RCB_License", instance);
        var checkSender = (Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>), rcbWindow, typeof(kcs_rcb_app.MainWindow).GetMethod("Check_Export_RCB_License",instance));
        var checkKsd = (Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>), typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License",statics));
        var run = typeof(Export).GetMethod("Export_Beams_Ex_Run",statics);
        var appProject = Path.Combine(directory,"Hai-to-tu-dien.rcb26");
        ProjectData.cSTR_Project model = null;
        Require(AppProject.Try_Load(appProject,ref model,ref errors), "load arranged project: "+String.Join(" ",errors));
        Require(clsRCB_TitleBlockLayout.Format_Drawing_Number(model.TitleBlock.DrawingNumberPrefix,1)=="1","old project retains unpadded numbers"); model.TitleBlock.DrawingNumberPrefix="KC-"; model.TitleBlock.DrawingStartNumber=9; appProject=Path.Combine(directory,"Tien-to.rcb26"); Require(AppProject.Try_Save(model,appProject,ref errors,null,null,true) && AppProject.Try_Load(appProject,ref model,ref errors) && model.TitleBlock.DrawingNumberPrefix=="KC-","save/reopen prefix"); Require(clsRCB_TitleBlockLayout.Format_Drawing_Number("KC-",1)=="KC-01","first sheet KC-01"); var floor = model.Floors[0];
        var split = (clsRCB_SplitData.SplitResult)floor.GetType().GetProperty("SplitDrawing",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(floor);
        Require(Finish((Task<bool>)prepare.Invoke(rcbWindow,new object[]{errors})) && checkSender(errors), "actual RCB button license check: "+String.Join(" ",errors));
        License.Configure(new Window { ShowInTaskbar=false }, () => false, reason=>Console.WriteLine(reason));
        string mode = null;
        try {
            Require(Finish(License.PrepareStartupAsync()) && checkKsd(errors), "actual KSD receiver license check");
            using (var client = new kcs_rcb_app.clsRCB_CadConnection(false))
            using (var server = new kcs_rcb_oda_2026.clsRCB_CadConnection(true)) {
                client.Export_License_Check = checkSender;
                server.Export_License_Check = messages => dispatcher.Invoke(() => checkKsd(messages));
                // Require(Finish(server.Start_Receiving(errors)) && Finish(client.Start_Receiving(errors)), "both localhost listeners started: "+String.Join(" ",errors));
                var host = new KCS_Structural_Detailing.KCS_OdaObject();
                server.Export_Requested += (id, packet) => {
                    dispatcher.BeginInvoke(new Action(async () => {
                        clsRCB_ExportResponse response;
                        try {
                            response = (clsRCB_ExportResponse)run.Invoke(null,new object[]{host,packet,null,Path.Combine(directory,"Localhost-"+mode+"-CTK.txt"),checkKsd});
                        } catch(Exception e) {
                            response = new clsRCB_ExportResponse { Status="error",Messages=new List<string>{e.GetBaseException().Message}};
                        }
                        await server.Send_Export_Result(id,response);
                    }));
                };
                foreach (string outputMode in new[]{"Block","XREF"}) {
                    mode = outputMode;
                    var filename = Path.Combine(directory,"Localhost-"+mode+".dwg");
                    var pack = new clsRCB_ExportRequest { Filename=appProject,ProjectId=model.ProjectId,FloorId=floor.id,
                        FramesOnly=true,LinkTitleBlock=mode=="XREF",BeamIds=floor.Beams.Select(b=>b.id).ToList()};
                    Require(clsRCB_ExportDrawing.Try_Prepare(pack,floor,new clsRCB_PreviewCache(),split,model.RenderSettings,errors,null,false,model.TitleBlock),
                            "native "+mode+" payload: "+String.Join(" ",errors));
                    using (var viewer = new ctrODA_Object()) {
                        var docs = new CadDocumentManager();
                        CadManagedApi.Initialize(new CadApplication(docs,new CadCommandManager(),new CadSettingsService(Path.Combine(directory,"localhost-settings.json"))));
                        var service = new CadDocumentService(viewer);
                        Require(service.Create(filename), "create test DWG "+mode);
                        docs.Add(service);
                        int prompts=0;
                        ((CadEditor)service.Editor).SynchronousPointProvider = opts => { prompts++; return new PromptPointResult(PromptStatus.OK,new Point3d(0,10000,0)); };
                        try {
                            var reply=(clsRCB_ExportResponse)run.Invoke(null,new object[]{host,pack,null,Path.Combine(directory,mode+"-CTK.txt"),checkKsd});
                            Require(reply!=null && reply.Status=="ok" && reply.BeamCount==1 && prompts==1,
                                    mode+" through localhost, one insertion: "+String.Join(" ",reply==null?errors:reply.Messages));
                            Require(service.Save(), "saved real KSD "+mode+" output");
                        } finally { service.Close(); } using(var inspect=new ctrODA_Object()){Require(Finish(inspect.OpenFileAsync(filename,false)),"reopen "+mode); var texts=inspect.ExtractDrawingEntities().Select(e=>e.Text).ToList(); Require(texts.Contains("KC-09") && texts.Contains("KC-10"),mode+" contains KC-09 and KC-10");}
                    }
                }
            }
        } finally {
            typeof(kcs_rcb_app.MainWindow).GetMethod("Prepare_Export_RCB_License_Ex_Release",instance).Invoke(rcbWindow,null);
            License.Shutdown();
            ctrODA_Object.ShutdownOda();
            app.Shutdown();
        }
    }
}