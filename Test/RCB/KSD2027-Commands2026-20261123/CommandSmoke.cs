using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using KCS.CAD.ApplicationServices;
using KCS.CAD.Commands.Core;
using KCS.CAD.DocumentServices;
using KCS.CAD.ManagedApi;
using KCS.CAD.Settings;
using KCS_Structural_Detailing;
using KCS_Structural_Detailing.Services.Licensing;
using kcs_drawingvisual;
using RcbApi = kcs_rcb_oda_2026.clsRCB;

internal static class CommandSmoke
{
    [STAThread]
    public static int Main(string[] args)
    {
        var bin = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (sender, eventArgs) => {
            string name = new AssemblyName(eventArgs.Name).Name;
            foreach (var extension in new[] { ".dll", ".exe" }) {
                var path = Path.Combine(bin, name + extension);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        // Keep the product's asynchronous usage counters inside this test process/machine.
        WebRequest.DefaultWebProxy = new WebProxy("http://127.0.0.1:1", false);
        try { Run(args[1]); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        Console.WriteLine("PASS " + description);
    }

    private sealed class RecordingHost : RealProxy
    {
        private readonly KCS_OdaObject host = new KCS_OdaObject();
        public readonly Dictionary<string, Action> Bindings = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, int> Registrations = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Views = new List<string>();
        public readonly List<string> Errors = new List<string>();
        public int OtherCalls;

        public RecordingHost() : base(typeof(KCS_Interface_ODAHost)) { }

        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            try {
                object result;
                if (call.MethodName == "Register_CommandAlias") {
                    string name = (string)call.Args[0];
                    var action = (Action)call.Args[1];
                    Bindings[name] = action;
                    int count;
                    Registrations.TryGetValue(name, out count);
                    Registrations[name] = count + 1;
                    result = host.Register_CommandAlias(name, action);
                } else if (call.MethodName == "KCS_Show_Window") {
                    var factory = call.Args.OfType<Delegate>().Single();
                    // Exercise the production WPF factory but leave the drawing unconfirmed.
                    var view = (Window)factory.DynamicInvoke();
                    Views.Add(view.GetType().Name);
                    result = view;
                } else {
                    OtherCalls++;
                    throw new InvalidOperationException("Unexpected CAD call: " + call.MethodName);
                }
                return new ReturnMessage(result, null, 0, call.LogicalCallContext, call);
            } catch (Exception ex) {
                Errors.Add(ex.ToString());
                return new ReturnMessage(ex, call);
            }
        }
    }

    private static T FinishOnDispatcher<T>(Task<T> task)
    {
        var watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed.TotalSeconds < 20) {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(2);
        }
        if (!task.IsCompleted) throw new TimeoutException("Timed out preparing the development licence.");
        return task.GetAwaiter().GetResult();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string output)
    {
        Directory.SetCurrentDirectory(output);
        new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var callbacks = new RecordingHost();
        var host = (KCS_Interface_ODAHost)callbacks.GetTransparentProxy();
        var manager = new CadCommandManager();
        CadManagedApi.Initialize(new CadApplication(new CadDocumentManager(), manager, new CadSettingsService(Path.Combine(output, "cad-settings.xml"))));
        var module = typeof(KCS_OdaObject).Assembly.GetType("KCS_Structural_Detailing.molCommands_Register", true);
        var register = module.GetMethod("RegisterReferencedPackageCommands");
        register.Invoke(null, new object[] { new CadExtensionLoader(), host });
        var owned = module.GetMethod("IsReferencedPackageCommand");
        var commands = new[] { "kcs_rcb_open_2026", "kcs_rbs_design_2026", "kcs_rcb_design_2026" };
        var expected = new[] { "vRCB_Import", "vMain_RBS", "vRCB_BeamDesigner" };
        var names = manager.GetRegisteredCommandNames();
        foreach (var name in commands) {
            Check(names.Contains(name, StringComparer.OrdinalIgnoreCase) && callbacks.Registrations[name] == 1 &&
                  (bool)owned.Invoke(null, new object[] { name.ToLowerInvariant() }), name + " registered once through KSD and recognized as a package command.");
            Check(manager.GetCommandSuggestions(name.ToLowerInvariant(), 12).Contains(name, StringComparer.OrdinalIgnoreCase),
                  name + " is offered in command-line autocomplete.");
        }
        Check(callbacks.Bindings["rcbdraw"].Method.Name == "Call_RCB_rcbdraw" && callbacks.Registrations["rcbdraw"] == 1, "RCBDRAW retains its legacy handler.");
        Check(!callbacks.Bindings.ContainsKey("RBS_DRAW") && !callbacks.Bindings.ContainsKey("RCB_DESIGN"), "No unversioned aliases were added.");
        foreach (var oldName in new[] { "RCB2026", "RBS_DRAW2026", "RCB_DESIGN2026" }) {
            Check(!callbacks.Bindings.ContainsKey(oldName) && !manager.Execute(oldName),
                  oldName + " was replaced and is no longer registered.");
        }

        foreach (var name in commands) {
            Check(manager.Execute(name.ToLowerInvariant()) && callbacks.Views.Count == 0 && callbacks.OtherCalls == 0 && callbacks.Errors.Count == 0,
                  name + " stops before any dialog or drawing without an RCB licence session.");
        }

        var owner = new Window { ShowInTaskbar = false, ShowActivated = false };
        var messages = new List<string>();
        try {
            DetailingLicenseSession.Configure(owner, () => false, text => messages.Add(text));
            Check(FinishOnDispatcher(DetailingLicenseSession.PrepareStartupAsync()), "Prepared the development licence session.");
            for (int i = 0; i < commands.Length; i++) {
                bool recognized = manager.Execute(commands[i].ToLowerInvariant());
                if (callbacks.Errors.Count > 0) throw new Exception(String.Join(Environment.NewLine, callbacks.Errors));
                if (messages.Count > 0) throw new Exception(String.Join(Environment.NewLine, messages));
                Check(recognized && callbacks.Views.Count == i + 1 && callbacks.Views[i] == expected[i] && callbacks.OtherCalls == 0,
                      commands[i] + " constructed " + expected[i] + " via the licensed KSD command.");
            }
            DetailingLicenseSession.Shutdown();
            foreach (var name in commands) {
                Check(manager.Execute(name) && callbacks.Views.Count == commands.Length && callbacks.OtherCalls == 0,
                      name + " rechecks on the next execution after the session closes.");
            }
        } finally {
            RcbApi.RCB_Api_Stop();
            DetailingLicenseSession.Shutdown();
        }
    }
}