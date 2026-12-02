using Drawing = kcs_drawingvisual.clsSYS_TYPE;
using Identity = kcs_common.clsSYS_TYPE.cSTR_DrawingObject_IndentifyData;
using ElementType = kcs_common.clsSYS_TYPE.ENUM_ElementType;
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
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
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
    static object Field(object target,string name) { return target.GetType().GetField(name,PrivateInstance).GetValue(target); }
    static object Call(object target,string name,params object[] args) { return target.GetType().GetMethod(name,PrivateInstance).Invoke(target,args); }
    static clsSYS_VAR.cSTR_Beam Current(vRCB_BeamDesigner editor) { return (clsSYS_VAR.cSTR_Beam)Field(editor,"_editingBeam"); }
    static cSTR_RCB_JoinPreview PanelData(ucRCB_RebarJoinPreview panel) { return (cSTR_RCB_JoinPreview)Field(panel,"_preview"); }
    static void Press(ucRCB_RebarJoinPreview panel, Key key) {
        panel.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle); var e = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(panel),Environment.TickCount,key) { RoutedEvent=Keyboard.PreviewKeyDownEvent };
        panel.Focus(); panel.RaiseEvent(e); Check(e.Handled,"Designer handled "+key);
    }
    static void Pick(ucRCB_RebarJoinPreview panel,int index) {
        var identity = new kcs_common.clsSYS_TYPE.cSTR_DrawingObject_IndentifyData { object_id=index,object_type=kcs_common.clsSYS_TYPE.ENUM_ElementType.Slab_Rebar_Top };
        Call(panel,"joinDrawing_Object_Selected",new List<kcs_common.clsSYS_TYPE.cSTR_DrawingObject_IndentifyData>{identity},kcs_common.clsSYS_TYPE.ENUM_SelectMode.byPick, MouseButton.Left);
    }
    static ucRCB_RebarJoinPreview Open(vRCB_BeamDesigner editor) {
        var lanes=(List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor,"_lanes");
        var lane=lanes.First(l=>l.Location.ToString()=="I_BAR" && l.Layer.ToString()=="TOP");
        Call(editor,"Show_Join_Preview",lane,1);
        editor.UpdateLayout(); editor.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle); return (ucRCB_RebarJoinPreview)Field(editor,"_joinPreview");
    }
    static string PathOf(cSTR_RCB_JoinBar bar) { return string.Join("|",bar.Points.Select(p=>p.X+"/"+p.Y+"/"+p.Z)); }
    static vRCB_BeamDesigner Editor(clsSYS_VAR.cSTR_Beam beam,clsSYS_VAR.cSTR_Config_Settings settings) {
        var editor=new vRCB_BeamDesigner(beam,1,settings); SkipWindowSizeSave(editor);
        editor.Show(); editor.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
        return editor;
    }
    static Identity PointIdentity(clsSYS_VAR.cSTR_RCB_SelectionLane lane, clsSYS_VAR.cSTR_RCB_SelectionPoint point)
    {
        return new Identity
        {
            object_type = ElementType.Model_Joint,
            object_id = lane.Id,
            object_part_id = lane.Points.IndexOf(point),
            order_id = 3
        };
    }

    static List<Drawing.cSTR_DrawingPolygon> Markers(vRCB_BeamDesigner editor)
    {
        var lanes = (List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor, "_lanes");
        return clsRCB_BarSelection.DrawLanes(lanes, Current(editor).Model, 75)
            .OfType<Drawing.cSTR_DrawingPolygon>()
            .Where(item => item.xdata == "RCB_JOIN_BREAKPOINT").ToList();
    }

    static List<Drawing.cSTR_DrawingObject> Sweep(
        List<Drawing.cSTR_DrawingPolygon> markers, Rect bounds, bool crossing)
    {
        var module = typeof(Drawing.KCS_DrawingObjectData).Assembly.GetType("kcs_drawingvisual.molSelect");
        var select = module.GetMethod("Select_by_Window",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var data = markers.Cast<Drawing.cSTR_DrawingObject>().ToList();
        return (List<Drawing.cSTR_DrawingObject>)select.Invoke(null, new object[] { bounds, crossing, data });
    }

    static List<cSTR_RCB_JoinPreview> Rows(ucRCB_RebarJoinPreview panel)
    {
        var drafts = Field(panel, "_drafts") as System.Collections.IEnumerable;
        if (drafts != null)
        {
            var rows = drafts.Cast<object>().Select(draft =>
                (cSTR_RCB_JoinPreview)draft.GetType().GetProperty("Preview").GetValue(draft, null)).ToList();
            if (rows.Count > 0) return rows;
        }
        return new List<cSTR_RCB_JoinPreview> { PanelData(panel) };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir, string configuration)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new clsSYS_VAR.cSTR_Config_Settings();
        settings.Set_Default();
        clsSYS_VAR.SYS_Config_Settings = settings;
        var fixture = @"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26";
        Project project = null;
        var errors = new List<string>();
        Check(kcs_rcb_app.clsRCB_Project.Try_Load(fixture, ref project, ref errors),
            "Load the actual RCB beam fixture " + string.Join(" ", errors));
        var seed = project.Floors[0].Beams[0];
        seed.Model.List_Beam[1].Section.B = 500;
        seed.Model.List_Beam[1].Section.Dx = 250;
        var source = Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model);
        var editor = Editor(seed, settings);
        var lanes = (List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor, "_lanes");
        var model = Current(editor).Model;
        decimal x = model.Return_Position_by_Point(1);
        var targetPoints = lanes.SelectMany(lane => lane.Points
            .Where(point => point.PointType == clsSYS_VAR.ENUM_RCB_SelectionPointType.GeometryBreakpoint &&
                Math.Abs(point.X - x) < 0.001m)
            .Select(point => new { Lane = lane, Point = point })).ToList();
        var red = targetPoints.Where(item => item.Point.CanJoinRebar).ToList();
        var yellow = targetPoints.Where(item => !item.Point.CanJoinRebar).ToList();
        Check(red.Count > 0 && yellow.Count > 0,
            "The real fixture contains both joinable red points and unjoinable yellow points");
        var markers = Markers(editor).Where(item => Math.Abs(item.points.Average(point => point.X) - x) < 0.001m).ToList();
        Check(markers.Count == targetPoints.Count, "All red and yellow diamonds remain visible");
        Check(markers.Count(item => item.is_ForSelectObject) == red.Count,
            "Only red diamonds have selectable native primitives");
        Check(markers.Where(item => item.stroke_color_byInput == System.Windows.Media.Color.FromRgb(255, 179, 0))
            .All(item => !item.is_ForSelectObject && item.indentify_data == null),
            "Yellow diamonds have no selectable join identity");
        var whole = new Rect((double)x - 100, (double)lanes.Min(lane => lane.Y) - 100,
            200, (double)(lanes.Max(lane => lane.Y) - lanes.Min(lane => lane.Y)) + 200);
        foreach (bool crossing in new[] { false, true })
        {
            var selected = Sweep(markers, whole, crossing);
            Check(selected.Count == red.Count && selected.All(item =>
                item.indentify_data != null && item.indentify_data.object_type == ElementType.Model_Joint),
                "The shared " + (crossing ? "crossing" : "window") + " selector returns only joinable red points");
        }
        var redPoint = red[0];
        var redPartial = new Rect((double)x - 1, (double)redPoint.Lane.Y - 1, 2, 2);
        Check(Sweep(markers, redPartial, false).Count == 0 &&
            Sweep(markers, redPartial, true).Count == 1,
            "Crossing retains partial-diamond selection while window selection needs full containment");
        var yellowPartial = new Rect((double)x - 1, (double)yellow[0].Lane.Y - 1, 2, 2);
        Check(Sweep(markers, yellowPartial, true).Count == 0,
            "A crossing rectangle over only a yellow point selects nothing");

        var host = (ContentControl)editor.FindName("joinPreviewHost");
        var yellowIdentities = yellow.Select(item => PointIdentity(item.Lane, item.Point)).ToList();
        Check((bool)Call(editor, "Try_Select_Join_Breakpoint", yellowIdentities) &&
            host.Visibility != Visibility.Visible,
            "A stale all-yellow selection is consumed without opening the join preview");
        var mixed = targetPoints.Select(item => PointIdentity(item.Lane, item.Point)).ToList();
        mixed.Add(new Identity { object_type = ElementType.Truc, object_part_id = 1 });
        Call(editor, "mainDrawingVisual_Object_Selected", mixed,
            kcs_common.clsSYS_TYPE.ENUM_SelectMode.byWindow, MouseButton.Left);
        var panel = (ucRCB_RebarJoinPreview)Field(editor, "_joinPreview");
        var rows = Rows(panel);
        Check(host.Visibility == Visibility.Visible && rows.Count == red.Count,
            "The normal Designer window-selection entry point opens only eligible rows");
        Check(rows.All(row => red.Any(item => item.Lane.Layer == row.Layer && item.Lane.Location == row.Location)),
            "No yellow row is included in the batch join preview");

        Call(editor, "Hide_Join_Preview");
        var top = red.First(item => item.Lane.Layer.ToString() == "TOP");
        var oneSide = new List<Identity>
        {
            PointIdentity(top.Lane, top.Point),
            new Identity { object_type = ElementType.Truc, object_part_id = 1 }
        };
        Call(editor, "mainDrawingVisual_Object_Selected", oneSide,
            kcs_common.clsSYS_TYPE.ENUM_SelectMode.byWindow, MouseButton.Left);
        panel = (ucRCB_RebarJoinPreview)Field(editor, "_joinPreview");
        rows = Rows(panel);
        Check(host.Visibility == Visibility.Visible && rows.Count == 1 &&
            rows[0].Layer == top.Lane.Layer && rows[0].Location == top.Lane.Location,
            "A single eligible side plus the same axis still opens its row");
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model) == source,
            "Sweeping red/yellow points preserves the original beam model");

        var preview = PanelData(panel);
        int left = preview.Bars.FindIndex(bar => bar.JoinId == 0 && bar.IsLeft);
        int right = preview.Bars.FindIndex(bar => bar.JoinId == 0 && !bar.IsLeft);
        Check(left >= 0 && right >= 0, "An eligible row still exposes an actual join pair");
        Pick(panel, left);
        Pick(panel, right);
        Press(panel, Key.Space);
        Check(Current(editor).Model.RebarJoins.Count == 1,
            "Space still commits the eligible pair after filtered sweep selection");
        lanes = (List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor, "_lanes");
        var joinedPoint = lanes.First(lane => lane.Id == top.Lane.Id).Points.First(point =>
            point.PointType == clsSYS_VAR.ENUM_RCB_SelectionPointType.GeometryBreakpoint &&
            Math.Abs(point.X - x) < 0.001m);
        Check(joinedPoint.CanJoinRebar && Markers(editor).Any(item =>
            item.is_ForSelectObject && item.indentify_data != null &&
            Convert.ToInt32(item.indentify_data.object_id) == top.Lane.Id &&
            Math.Abs(item.points.Average(point => point.X) - x) < 0.001m),
            "A joined red point remains selectable for the existing unjoin workflow");
        editor.Close();
        Console.WriteLine("PASS filtered sweep, native selectors, mixed axes, source preservation, and join regression.");
    }
}