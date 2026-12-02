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
        var lane=lanes.First(l=>l.Location.ToString()=="I_BAR" && l.Layer.ToString()=="BOTTOM");
        Call(editor,"Show_Join_Preview",lane,1);
        editor.UpdateLayout(); editor.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle); return (ucRCB_RebarJoinPreview)Field(editor,"_joinPreview");
    }
    static string PathOf(cSTR_RCB_JoinBar bar) { return string.Join("|",bar.Points.Select(p=>p.X+"/"+p.Y+"/"+p.Z)); }
    static vRCB_BeamDesigner Editor(clsSYS_VAR.cSTR_Beam beam,clsSYS_VAR.cSTR_Config_Settings settings) {
        var editor=new vRCB_BeamDesigner(beam,1,settings); SkipWindowSizeSave(editor);
        editor.Show(); editor.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
        return editor;
    }
    [DllImport("user32.dll")] static extern bool GetKeyboardState(byte[] state);
    [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] state);
    static void Idle(Window editor) { editor.UpdateLayout(); editor.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle); }
    static void HistoryKey(vRCB_BeamDesigner editor,bool redo) {
        Idle(editor);
        var element = Keyboard.FocusedElement as UIElement;
        Check(element!=null,"Keyboard target exists");
        var saved=new byte[256]; if(!GetKeyboardState(saved)) throw new Exception("GetKeyboardState");
        try {
            var state=(byte[])saved.Clone(); state[0x11]=state[0xA2]=128;
            if(redo) state[0x10]=state[0xA0]=128;
            if(!SetKeyboardState(state)) throw new Exception("SetKeyboardState");
            var modifiers=redo?ModifierKeys.Control|ModifierKeys.Shift:ModifierKeys.Control;
            Check(Keyboard.Modifiers==modifiers,"Real routed modifiers "+modifiers);
            var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(element),Environment.TickCount,Key.Z){RoutedEvent=Keyboard.PreviewKeyDownEvent};
            element.RaiseEvent(key);
            Check(key.Handled,"Designer received Z");
        } finally {SetKeyboardState(saved);}
        Idle(editor);
    }
    static void CheckPanel(vRCB_BeamDesigner editor,ucRCB_RebarJoinPreview panel,int links,string label) {
        Idle(editor); var data=PanelData(panel);
        Check(panel.IsVisible && panel.IsKeyboardFocusWithin,"Panel open with keyboard focus "+label);
        Check(data.SupportIndex==1 && data.Layer.ToString()=="BOTTOM" && data.Location.ToString()=="I_BAR","Same bottom I at support 2 "+label);
        Check(data.Bars.Count(b=>b.JoinId>0)==links && (Current(editor).Model.RebarJoins?.Count??0)==links,"Correct preview and model "+label);
    }

    static clsSYS_VAR.cSTR_RCB_SelectionLane BottomLane(vRCB_BeamDesigner editor) {
        return ((List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor,"_lanes")).Single(l=>l.Layer.ToString()=="BOTTOM" && l.Location.ToString()=="I_BAR");
    }
    static kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingPolygon Marker(vRCB_BeamDesigner editor,clsSYS_VAR.cSTR_RCB_SelectionLane lane,decimal x) {
        return clsRCB_BarSelection.DrawLanes((List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor,"_lanes"),Current(editor).Model,75)
          .OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingPolygon>()
          .Single(p=>p.xdata=="RCB_JOIN_BREAKPOINT" && Math.Abs(p.points.Average(v=>v.X)-x)<0.001m && Math.Abs(p.points.Average(v=>v.Y)-lane.Y)<0.001m);
    }
    static void CheckColor(vRCB_BeamDesigner editor,System.Windows.Media.Color color,bool canJoin,bool different,string label) {
        var lane=BottomLane(editor);var x=Current(editor).Model.Return_Position_by_Point(1);
        var point=lane.Points.Single(p=>p.PointType==clsSYS_VAR.ENUM_RCB_SelectionPointType.GeometryBreakpoint && p.X==x);
        var marker=Marker(editor,lane,x);
        Check(marker.fill_brush_byInput==color && marker.stroke_color_byInput==color,label+" diamond");
        Check(point.CanJoinRebar==canJoin && point.HasJoinDiameterMismatch==different,label+" state");
        Check(marker.is_ForSelectObject==canJoin,label+" selectable");
    }
    static void Run(string dir,string configuration) {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings=new clsSYS_VAR.cSTR_Config_Settings();settings.Set_Default();clsSYS_VAR.SYS_Config_Settings=settings;
        Project project=null;var errors=new List<string>();
        Check(kcs_rcb_app.clsRCB_Project.Try_Load(@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26",ref project,ref errors),"Load actual two span fixture");
        var seed=project.Floors[0].Beams[0];
        seed.Model.List_Beam[1].Section.B=500;seed.Model.List_Beam[1].Section.Dx=250;
        var original=Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model);
        var editor=Editor(seed,settings);
        CheckColor(editor,System.Windows.Media.Colors.Red,true,false,"Matching diameter");
        var candidate=kcs_rcb_core.clsRCB_Project.Clone_Model(Current(editor).Model);
        var bar=candidate.Design.Single(b=>b.Layer_ID.ToString()=="BOTTOM" && b.Loc_ID.ToString()=="I_BAR");
        bar.Info.N=4;bar.Info.Fi=16;
        bar.PieceInfos[1]=new kcs_common.clsSYS_TYPE.cSTR_BAR_INFO {N=6,Fi=25};
        Check((bool)Call(editor,"CommitBeamModel",candidate,null,null),"Commit 4D16 and 6D25");
        CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Different diameters");
        var lane=BottomLane(editor);var model=Current(editor).Model;
        foreach(var point in lane.Points.Where(p=>p.PointType==clsSYS_VAR.ENUM_RCB_SelectionPointType.GeometryBreakpoint && (p.X==0 || p.X==model.Return_Length_Total()))) {
            Check(!point.CanJoinRebar && !point.HasJoinDiameterMismatch,"End support never mismatch-colored");
        }
        var emptyLane=((List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor,"_lanes")).First(l=>l.Location.ToString()=="M_BAR" && l.Layer.ToString()=="BOTTOM");
        Check(emptyLane.Points.All(p=>!p.HasJoinDiameterMismatch),"Empty M lane stays yellow");
        var visual=(UIElement)editor.FindName("mainDrawingVisual");visual.Focus();
        HistoryKey(editor,false);CheckColor(editor,System.Windows.Media.Colors.Red,true,false,"Undo restores red");
        HistoryKey(editor,true);CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Redo restores purple");
        candidate=kcs_rcb_core.clsRCB_Project.Clone_Model(Current(editor).Model);
        candidate.Design.Single(b=>b.id==bar.id).PieceInfos[1].Fi=16;
        Check((bool)Call(editor,"CommitBeamModel",candidate,null,null),"Change right diameter back to 16");
        CheckColor(editor,System.Windows.Media.Colors.Red,true,false,"Mismatch state clears");
        visual.Focus();HistoryKey(editor,false);CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Undo diameter correction");
        // Read the actual viewport drawing and hover using the same screen coordinates as a mouse.
        lane=BottomLane(editor);

        var drawingVisual=(kcs_drawingvisual.ctrDrawingVisual)editor.FindName("mainDrawingVisual");
        var hoverPoint=drawingVisual.SYS_Viewport.WorldToScreen(new Point((double)Current(editor).Model.Return_Position_by_Point(1),(double)lane.Y));
        Call(editor,"Draw_Join_Hover",hoverPoint);
        Check(drawingVisual.SYS_PreviewVisual.Drawing.Children.Count>0,"Hover draws temporary highlight");
        CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Hover preserves purple base");
        using(var context=drawingVisual.SYS_PreviewVisual.RenderOpen()){}
        CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Leaving hover restores purple");

        Idle(editor);
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(editor.ActualWidth),(int)Math.Ceiling(editor.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(editor);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var file=File.Create(Path.Combine(dir,"different-diameters.png")))encoder.Save(file);
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model)==original,"Selection color never mutates source");

        candidate=kcs_rcb_core.clsRCB_Project.Clone_Model(Current(editor).Model);
        candidate.List_Beam[1].Section.H=600;
        Check((bool)Call(editor,"CommitBeamModel",candidate,null,null),"Change section height");
        CheckColor(editor,System.Windows.Media.Color.FromRgb(255,179,0),false,false,"Ineligible support stays yellow");
        visual.Focus();HistoryKey(editor,false);CheckColor(editor,System.Windows.Media.Colors.MediumPurple,false,true,"Undo section change restores purple");
        candidate=kcs_rcb_core.clsRCB_Project.Clone_Model(Current(editor).Model);
        candidate.Design.Single(b=>b.id==bar.id).PieceInfos[1].Fi=16;
        Check((bool)Call(editor,"CommitBeamModel",candidate,null,null),"Restore matching bars before joining");
        Call(editor,"Show_Join_Preview",BottomLane(editor),1);Idle(editor);
        var panel=(ucRCB_RebarJoinPreview)Field(editor,"_joinPreview");
        var preview=PanelData(panel);
        Pick(panel,preview.Bars.FindIndex(b=>b.IsLeft && b.RowIndex==0));
        Pick(panel,preview.Bars.FindIndex(b=>!b.IsLeft && b.RowIndex==0));Press(panel,Key.Space);
        Check(Current(editor).Model.RebarJoins.Count==1,"A join was committed");
        CheckColor(editor,System.Windows.Media.Colors.Red,true,false,"Joined row keeps red priority");

        editor.Close();
    }
}