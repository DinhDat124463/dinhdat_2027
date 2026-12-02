using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Input;
using kcs_rcb_app;
using Application = System.Windows.Application;
using kcs_rcb_core;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;
using Settings = kcs_rcb_core.clsRCB_SplitData.SplitSettings;

internal static class CheckBeamUi {

    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, uint flags, uint access, IntPtr security);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Startup {
        public int cb;
        public string reserved,desktop,title;
        public int x,y,xSize,ySize,xChars,yChars,fill,flags;
        public short show,reservedSize;
        public IntPtr reservedData,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo {public IntPtr process,thread;public int processId,threadId;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string app,System.Text.StringBuilder command,IntPtr processSecurity,IntPtr threadSecurity,bool inherit,uint flags,IntPtr environment,string current,ref Startup startup,out ProcessInfo info);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle,uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr handle,out int code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr handle);
    static int RunOnHiddenDesktop(string[] args) {
        var name="RCBBeamUi"+Guid.NewGuid().ToString("N");
        var desktop=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0x01FF,IntPtr.Zero);
        if(desktop==IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        try {
            var exe=Assembly.GetExecutingAssembly().Location;
            var command=new System.Text.StringBuilder(String.Join(" ",new[]{exe}.Concat(args).Select(s=>(char)34+s+(char)34))+" hidden");
            var start=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop=name};
            ProcessInfo child;
            if(!CreateProcess(exe,command,IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,null,ref start,out child)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try {if(WaitForSingleObject(child.process,90000)!=0) throw new TimeoutException("Hidden WPF test timed out");int code;GetExitCodeProcess(child.process,out code);return code;}
            finally {CloseHandle(child.thread);CloseHandle(child.process);}
        } finally {CloseDesktop(desktop);}
    }
    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (sender,e) => {
            foreach (var ext in new[]{".dll",".exe"}) {
                var path = Path.Combine(args[1],new AssemblyName(e.Name).Name+ext);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try {
            if(args.Length==3) {
                int code=RunOnHiddenDesktop(args);
                var path=Path.Combine(args[0],"wpf.log");
                if(File.Exists(path)) Console.WriteLine(File.ReadAllText(path));
                return code;
            }
            var output=new StreamWriter(Path.Combine(args[0],"wpf.log"),false){AutoFlush=true};
            Console.SetOut(output);
            Console.SetError(output);
            Run(args[0],args[2]);
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
    static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Check(bool ok, string detail) {
        if (!ok) throw new InvalidOperationException(detail);
        Console.WriteLine("PASS " + detail);
    }
    static void SkipWindowSizeSave(Window window) {
        var save = typeof(clsRCB_WindowSize).GetMethod("Attach_Ex_Save", BindingFlags.NonPublic | BindingFlags.Static);
        window.Closing -= (CancelEventHandler)Delegate.CreateDelegate(typeof(CancelEventHandler), save);
    }
    static void Click(FrameworkElement root, string name) {
        var button = (Button)root.FindName(name);
        if (button == null || !button.IsEnabled) throw new InvalidOperationException("Inactive button " + name);
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
    }
    static kcs_rcb_core.clsSYS_VAR.cSTR_RCB_RenderResult CompleteEditor(MainWindow main, string button, string name, int quantity) {
        bool visited = false;
        Exception failure = null;
        var validation = new List<string>();
        kcs_rcb_core.clsSYS_VAR.cSTR_RCB_RenderResult confirmed = null;
        main.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => {
            var editor = Application.Current.Windows.OfType<vRCB_BeamDesigner>().SingleOrDefault(w => w.IsVisible);
            if (editor == null) { failure = new InvalidOperationException("The beam designer did not open"); return; }
            try {
                visited = true;
                SkipWindowSizeSave(editor);
                editor.ValidationFailed += messages => validation.AddRange(messages);
                editor.Closed += (s,e) => {
                    confirmed = editor.ResultDrawing;
                    // No preference changes in this test. Suppress the optional write to the user's settings file.
                    typeof(vRCB_BeamDesigner).GetField("_resultRebarLength",PrivateInstance).SetValue(editor,null);
                };
                ((TextBox)editor.FindName("txtBeamName")).Text = name;
                ((TextBox)editor.FindName("txtBeamQuantity")).Text = quantity.ToString(CultureInfo.InvariantCulture);
                Click(editor,"btnOk");
                if (editor.IsVisible) throw new InvalidOperationException("Designer refused confirmation: " + String.Join(" / ",validation));
            } catch(Exception e) {
                failure = e;
                if(editor.IsVisible) editor.Close();
            }
        }));
        Click(main,button);
        if(failure != null) throw failure;
        Check(visited && confirmed != null && validation.Count == 0, button+" -> Designer -> Hoan thanh");
        return confirmed;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir, string configuration) {

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var main = new MainWindow();
        app.MainWindow = main;
        SkipWindowSizeSave(main);
        typeof(MainWindow).GetField("_selectionFile",PrivateInstance).SetValue(main,Path.Combine(dir,"selection.json"));
        main.Show();
        main.Dispatcher.Invoke(new Action(()=>{}), DispatcherPriority.ApplicationIdle);
        var config = new kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings();
        config.Set_Default();
        kcs_rcb_core.clsSYS_VAR.SYS_Config_Settings = config;
        var errors = new List<string>();
        Project project = null;
        Check(kcs_rcb_app.clsRCB_Project.Try_Create_Default_Project(ref project,errors), "Create a temporary beam project");
        typeof(MainWindow).GetField("_project",PrivateInstance).SetValue(main,project);
        typeof(MainWindow).GetMethod("RefreshProjectSelection",PrivateInstance).Invoke(main,null);
        var floor = project.Floors.Single();
        var cache = (clsRCB_PreviewCache)typeof(MainWindow).GetField("_previewCache",PrivateInstance).GetValue(main);
        const string firstName = "D2-1";
        var added = CompleteEditor(main,"btnAddBeam",firstName,1);
        var beam = floor.Beams.Single();
        int id = beam.id;
        Check(beam.Name == firstName && beam.Quantity == 1 && project.SelectedBeamId == id, "New beam is listed and selected");
        Check(!beam.Model.DrawingScaleOverride.HasValue && !beam.Model.SectionDrawingScaleOverride.HasValue, "The added model keeps both inherited scales");
        var cached = cache.Get_Beam_Entries(floor).Values.Single();
        Check(Object.ReferenceEquals(added.Drawing,cached.DesignerResult.Drawing),"Main reuses the confirmed native drawing after Add");
        var revised = CompleteEditor(main,"btnEditBeam","D2-1A",2);
        beam = floor.Beams.Single();
        Check(beam.id == id && beam.Name == "D2-1A" && beam.Quantity == 2 && project.SelectedBeamId == id, "Edit keeps the same beam and displays the new name and quantity");
        var grid = (DataGrid)main.FindName("grdBeams");
        Check(Object.ReferenceEquals(grid.SelectedItem,beam),"Edited beam appears in the selected data grid row");
        var after = cache.Get_Beam_Entries(floor).Values.Single();
        var drawing = (kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)typeof(MainWindow).GetField("_drawing",PrivateInstance).GetValue(main);
        Check(Object.ReferenceEquals(revised.Drawing,after.DesignerResult.Drawing) && drawing.Count>0 && after.DesignerResult.Sections.Count>0,"Main displays the completed elevation and sections after Edit");
        var mainErrors = (List<string>)typeof(MainWindow).GetField("msg_error",PrivateInstance).GetValue(main);
        Check(mainErrors.Count==0, "Main reports no preview error");
        Console.WriteLine(configuration+" native entities on Main: "+drawing.Count);
    }
}