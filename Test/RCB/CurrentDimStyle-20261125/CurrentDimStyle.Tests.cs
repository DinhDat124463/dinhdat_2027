using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Windows;
using System.Windows.Threading;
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
using Import = kcs_rcb_oda_2026.Services.clsRCB_Import;

public interface ITestDimHost : KCS_Interface_ODAHost, IRCB_DimStyleHost {}

public class Program
{
    [STAThread] public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, request) => {
            foreach (string ext in new [] { ".dll", ".exe" }) {
                string path = Path.Combine(args[1], new AssemblyName(request.Name).Name + ext);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try { DimStyleChecks.Run(args[0]); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}

static class DimStyleChecks
{
    static int count;
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        count++;
        Console.WriteLine("PASS " + description);
    }

    sealed class FailingStyleHost : RealProxy
    {
        readonly KCS_Structural_Detailing.KCS_OdaObject inner;
        public bool FailSetting = true;
        public FailingStyleHost(KCS_Structural_Detailing.KCS_OdaObject value) : base(typeof(ITestDimHost)) { inner = value; }
        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            try {
                object value;
                if (call.MethodName == "Get_Point") value = new C.cSTR_Point(0, -200000);
                else value = ((MethodInfo)call.MethodBase).Invoke(inner, call.Args);
                if (FailSetting && call.MethodName == "Set_Current_DimStyle" && (string)call.Args[0] == "KCS_DIM30")
                    value = false;
                return new ReturnMessage(value, call.Args, call.ArgCount, call.LogicalCallContext, call);
            }
            catch (Exception ex) { return new ReturnMessage(ex.InnerException ?? ex, call); }
        }
    }

    static S.cSTR_RCB_RenderResult Dimensions(params int[] scales)
    {
        var result = new S.cSTR_RCB_RenderResult();
        for (int index = 0; index < scales.Length; index++)
            result.Drawing.Add_DIM_X(0m, 3000m, index * -2000m, 300m, C.ENUM_SideValue.TopLeft, scales[index]);
        return result;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Run(string folder)
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new S.cSTR_Config_Settings();
        settings.Set_Default();
        S.SYS_Config_Settings = settings;
        var errors = new List<string>();
        var path = Path.Combine(folder, "Current-DIM.dwg");
        try {
            using (var viewer = new ctrODA_Object()) {
                var documents = new CadDocumentManager();
                var service = new CadDocumentService(viewer);
                CadManagedApi.Initialize(new CadApplication(documents, new CadCommandManager(),
                    new CadSettingsService(Path.Combine(folder, "KSD-settings.json"))));
                Check(service.Create(path), "Create native KSD database");
                documents.Add(service);
                var cad = new KCS_Structural_Detailing.KCS_OdaObject();
                var styles = (IRCB_DimStyleHost)cad;
                int notifications = 0;
                service.SymbolTablesChanged += (sender, args) => notifications++;
                foreach (int scale in new [] {25, 30, 50}) {
                    int beforeNotifications = notifications;
                    var result = Dimensions(scale);
                    string original = Newtonsoft.Json.JsonConvert.SerializeObject(result.Drawing);
                    Check(Import.Try_Draw(cad, result, new C.cSTR_Point(0, scale * -2000), null, ref errors),
                        "RCB inserts DIM at scale " + scale + " " + string.Join(" | ", errors));
                    Check(service.GetCurrentDimStyle() == "KCS_DIM" + scale &&
                        styles.Get_Current_DimStyle() == "KCS_DIM" + scale,
                        "Database current DIM equals KCS_DIM" + scale);
                    Check(notifications > beforeNotifications, "Notify KSD ribbon after current DIM changes");
                    Check(Newtonsoft.Json.JsonConvert.SerializeObject(result.Drawing) == original,
                        "Export preserves source DIM data");
                }
                Check(Import.Try_Draw(cad, Dimensions(25, 50), new C.cSTR_Point(0, -120000), null, ref errors) &&
                    service.GetCurrentDimStyle() == "KCS_DIM25", "Mixed scales select first exported DIM style");
                var explicitStyle = Dimensions(25);
                ((D.cSTR_DrawingDIM)explicitStyle.Drawing[0]).dim_style_name = "KCS_DIM50";
                Check(Import.Try_Draw(cad, explicitStyle, new C.cSTR_Point(0, -130000), null, ref errors) &&
                    service.GetCurrentDimStyle() == "KCS_DIM50", "Current DIM uses the explicit style actually drawn");
                var failing = (ITestDimHost)new FailingStyleHost(cad).GetTransparentProxy();
                int beforeCount = viewer.ReadModelSpaceEntities().Count;
                Check(!Import.Try_Draw(failing, Dimensions(30), new C.cSTR_Point(0, -140000), null, ref errors) &&
                    errors.Any(message => message.Contains("KCS_DIM30")), "Set-current failure returns export error");
                Check(service.GetCurrentDimStyle() == "KCS_DIM50", "Failure restores previous current DIM");
                Check(viewer.ReadModelSpaceEntities().Count == beforeCount, "Failure removes newly inserted geometry");
                var noDimensions = new S.cSTR_RCB_RenderResult();
                noDimensions.Drawing.Add_Line(0, 0, 2000, 0, C.ENUM_DrawingObjectLayer.DIM);
                Check(Import.Try_Draw(cad, noDimensions, new C.cSTR_Point(0, -150000), null, ref errors) &&
                    service.GetCurrentDimStyle() == "KCS_DIM50", "Drawing without DIM retains current style");
                var beamFloor = new S.cSTR_Floor { id = 1, Name = "T2", Level = "+3.900" };
                var beam = clsRCB_Project.Create_Default_Model();
                beam.DrawingScaleOverride = 30;
                beamFloor.Beams.Add(new S.cSTR_Beam { id = 1, Name = "D1", Model = beam });
                S.cSTR_RCB_RenderResult fullBeam = null;
                Check(Import.Try_Render(beamFloor, new []{1}, settings, new cSTR_RBS_NoteSettingsFile(),
                    kcs_common.clsKCS_Config.KCS_Config_Get_to_String(), ref fullBeam, ref errors),
                    "Prepare full RCB beam with scale override 1:30 " + string.Join(" | ", errors));
                Check(Import.Try_Draw(cad, fullBeam, new C.cSTR_Point(0, -170000), null, ref errors) &&
                    service.GetCurrentDimStyle() == "KCS_DIM30",
                    "Full beam export sets actual current DIM from effective beam scale");
                var project = new S.cSTR_Project {
                    RenderSettings = settings,
                    SectionNoteSettings = new cSTR_RBS_NoteSettingsFile(),
                    CommonDrawingConfig = kcs_common.clsKCS_Config.KCS_Config_Get_to_String(),
                    SelectedFloorId = 1, SelectedBeamId = 1
                };
                project.Floors.Add(beamFloor);
                string projectPath = Path.Combine(folder, "Full-Beam.rcb26");
                File.WriteAllText(projectPath, Newtonsoft.Json.JsonConvert.SerializeObject(project));
                var request = new clsRCB_ExportRequest {
                    Filename = projectPath, ProjectId = project.ProjectId, FloorId = 1,
                    BeamIds = new List<int> { 1 }, FramesOnly = false
                };
                var pickingHost = new FailingStyleHost(cad) { FailSetting = false };
                var export = typeof(kcs_rcb_oda_2026.Services.clsRCB_Export).GetMethod(
                    "Export_Beams_Ex_Run", BindingFlags.Static | BindingFlags.NonPublic);
                var response = (clsRCB_ExportResponse)export.Invoke(null, new object[] {
                    (ITestDimHost)pickingHost.GetTransparentProxy(), request, null,
                    Path.Combine(folder, "CTK.txt"), new Func<List<string>, bool>(messages => true)
                });
                Check(response.Status == "ok" && response.BeamCount == 1,
                    "Normal RCB export pipeline succeeds with automatic insertion point: " +
                    response.Status + " " + string.Join(" | ", response.Messages));
                Check(service.GetCurrentDimStyle() == "KCS_DIM30",
                    "Normal export retains current DIM after CTK is written and drawn");

                Check(service.Save(), "Save native DWG with current DIM");
                service.Close();
                Check(service.Open(path) && service.GetCurrentDimStyle() == "KCS_DIM30",
                    "Reopened DWG retains current DIM");
                service.Close();
                Console.WriteLine("PASS " + count + " native current-DIM checks");
            }
        }
        finally { ctrODA_Object.ShutdownOda(); application.Shutdown(); }
    }
}