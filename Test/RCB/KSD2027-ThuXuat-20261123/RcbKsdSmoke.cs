using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using kcs_drawingvisual;
using kcs_rcb_core;
using Newtonsoft.Json;
using S = kcs_rcb_core.clsSYS_VAR;
using C = kcs_common.clsSYS_TYPE;
using D = kcs_drawingvisual.clsSYS_TYPE;
using Sender = RCB_2026.clsRCB_CadConnection;
using RcbApi = kcs_rcb_oda_2026.clsRCB;
using Receiver = kcs_rcb_oda_2026.clsRCB_CadConnection;
using KsdSession = KCS_Structural_Detailing.Services.Licensing.DetailingLicenseSession;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var paths = new[] { args[1], args[2] };
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            var name = new AssemblyName(e.Name).Name;
            foreach (var dir in paths)
                foreach (var ext in new[] { ".dll", ".exe" }) {
                    var p = Path.Combine(dir, name + ext);
                    if (File.Exists(p)) return Assembly.LoadFrom(p);
                }
            return null;
        };
        try { Smoke.Run(args[0]); return 0; }
        catch (Exception ex) { Console.WriteLine(ex.ToString()); return 1; }
    }
}

static class Smoke
{
    static void Require(bool ok, string text)
    {
        if (!ok) throw new Exception(text);
        Console.WriteLine("PASS " + text);
    }
    static T Wait<T>(Task<T> task)
    {
        var watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed < TimeSpan.FromSeconds(25)) {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(2);
        }
        if (!task.IsCompleted) throw new TimeoutException("Timed out waiting for localhost response.");
        return task.GetAwaiter().GetResult();
    }
    sealed class Host : RealProxy
    {
        public readonly Dictionary<string, Action> Commands = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        public int Points, Entities, Tables;
        public bool AcceptPoint;
        public Host() : base(typeof(KCS_Interface_ODAHost)) {}
        public KCS_Interface_ODAHost Proxy { get { return (KCS_Interface_ODAHost)GetTransparentProxy(); } }
        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            try {
                object value = null;
                switch (call.MethodName) {
                  case "Register_CommandAlias": Commands.Add((string)call.Args[0], (Action)call.Args[1]); value = true; break;
                  case "Run_Command": Commands[(string)call.Args[0]](); value = true; break;
                  case "Get_Point": Points++; if (AcceptPoint) value = new C.cSTR_Point(1500, 2400); break;
                  case "Execute_Drawing": ((Action)call.Args[0])(); break;
                  case "Draw":
                    foreach (var item in (D.KCS_DrawingObjectData)call.Args[0]) item.handle = (++Entities).ToString("X");
                    break;
                  case "Draw_CTK": Tables++; break;
                  default: throw new Exception("Unexpected CAD call " + call.MethodName);
                }
                return new ReturnMessage(value, null, 0, call.LogicalCallContext, call);
            }
            catch (Exception ex) { return new ReturnMessage(ex, call); }
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Run(string folder)
    {
        var ports = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(x => x.Port).ToArray();
        if (ports.Contains((int)Sender.RCB_Port) || ports.Contains((int)Receiver.Cad_Port)) throw new Exception("Ports are in use by another instance.");
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var owner = new Window { ShowActivated = false, ShowInTaskbar = false };
        app.MainWindow = null;
        var errors = new List<string>();
        var sdk = new kcs_lisence_v2.clsLisence();
        var host = new Host();
        var callback = typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License", BindingFlags.Static | BindingFlags.NonPublic);
        var checkKsd = (Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>), callback);
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new S.cSTR_Config_Settings(); settings.Set_Default(); S.SYS_Config_Settings = settings;
        var project = new S.cSTR_Project { RenderSettings = settings, SectionNoteSettings = new cSTR_RBS_NoteSettingsFile(), CommonDrawingConfig = kcs_common.clsKCS_Config.KCS_Config_Get_to_String() };
        var floor = new S.cSTR_Floor { id = 1, Name = "T1", Level = "+3.600" };
        floor.Beams.Add(new S.cSTR_Beam { id = 1, Name = "D1", Model = clsRCB_Project.Create_Default_Model(settings) }); project.Floors.Add(floor);
        var file = Path.Combine(folder, "Beam.rcb26");
        File.WriteAllText(file, JsonConvert.SerializeObject(project));
        var request = new clsRCB_ExportRequest { Filename = file, ProjectId = project.ProjectId, FloorId = floor.id, BeamIds = new List<int> {1}, FramesOnly = false };
        var prepared = clsRCB_ExportDrawing.Try_Prepare(request, floor, new clsRCB_PreviewCache(), null, settings, errors);
        Require(prepared && request.Has_Native_Drawing, "Prepared one full beam using RCB's native export path. " + String.Join(" ", errors));
        try {
            using (var client = new Sender(false)) {
                Require(RcbApi.RCB_Api(host.Proxy, errors, checkKsd), "Started ODA with the callback from the built KSD executable. " + String.Join(" ", errors));
                Require(Wait(client.Start_Receiving(errors)), "Started the RCB application's loopback connection. " + String.Join(" ", errors));
                client.Export_License_Check = e => sdk.Check_Lisence_Start(info => {});
                var server = (Receiver)typeof(RcbApi).GetField("_cadConnection", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                clsRCB_ExportRequest received = null;
                server.Export_Requested += (id, packet) => received = packet;
                var denied = Wait(client.Export_Beams(request, errors));
                Require(denied == null && errors.Any(x => x.Contains("KSD")) && host.Points == 0 && received == null, "With no KSD licensing session the receiver rejects the handshake before a CAD command.");
                KsdSession.Configure(owner, () => false, reason => Console.WriteLine(reason));
                Require(Wait(KsdSession.PrepareStartupAsync()) && checkKsd(errors), "KSD verifies the RCB session using the configured development SDK.");
                var picked = Wait(client.Export_Beams(request, errors));
                Require(picked != null && picked.Status == "cancelled" && host.Points == 1 && host.Entities == 0 && received != null && received.Has_Native_Drawing, "RCB reaches insertion point via localhost and receives Esc from KSD. " + String.Join(" ", picked == null ? errors : picked.Messages));
                host.AcceptPoint = true;
                var path = Path.Combine(folder, "CTK Export.txt");
                var runExport = typeof(kcs_rcb_oda_2026.Services.clsRCB_Export).GetMethod("Export_Beams_Ex_Run", BindingFlags.Static | BindingFlags.NonPublic);
                var finished = (clsRCB_ExportResponse)runExport.Invoke(null, new object[] {host.Proxy, received, null, path, checkKsd});
                Require(finished.Status == "ok" && finished.BeamCount == 1 && host.Entities > 0 && host.Tables == 1 && File.Exists(path), "Drew the received beam on the CAD test host and saved CTK in the test directory. " + String.Join(" ", finished.Messages));
                Console.WriteLine("Beams={0}, CAD entities={1}, CTK tables={2}", finished.BeamCount, host.Entities, host.Tables);
            }
        } finally { RcbApi.RCB_Api_Stop(); KsdSession.Shutdown(); }
        app.Shutdown();
    }
}
