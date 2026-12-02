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
        Console.WriteLine("Loaded="+Field(editor,"_isLoaded")+" errors="+string.Join(" ",(List<string>)Field(editor,"msg_error"))+" lanes="+string.Join(",",lanes.Select(l=>l.Layer+"/"+l.Location))); var lane=lanes.First(l=>l.Location.ToString()=="I_BAR" && l.Layer.ToString()=="BOTTOM");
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
    static void WindowSelect(ucRCB_RebarJoinPreview panel,IEnumerable<int> indices) {
        var identities=indices.Select(index=>new kcs_common.clsSYS_TYPE.cSTR_DrawingObject_IndentifyData { object_id=index,object_type=kcs_common.clsSYS_TYPE.ENUM_ElementType.Slab_Rebar_Top }).ToList();
        Call(panel,"joinDrawing_Object_Selected",identities,kcs_common.clsSYS_TYPE.ENUM_SelectMode.byWindow,MouseButton.Left);
    }
    static void CheckState(vRCB_BeamDesigner editor,ucRCB_RebarJoinPreview panel,int count,string label) {
        Idle(editor);
        var preview=PanelData(panel);
        Check(Current(editor).Model.RebarJoins.Count==count && preview.Bars.Count(b=>b.JoinId>0)==count,label);
        Check(panel.IsVisible && panel.IsKeyboardFocusWithin && preview.SupportIndex==1,"Keep panel and focus "+label);
    }
    static kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData Sections(vRCB_BeamDesigner e) {
        return (kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)Field(e,"_sectionDrawing");
    }
    static int Joins(vRCB_BeamDesigner e) {return Sections(e).Count(x=> x.xdata!=null && x.xdata.Contains("RCB_JOIN_"));}
    static void SaveView(FrameworkElement view,string path) {
        view.UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth*2),(int)Math.Ceiling(view.ActualHeight*2),192,192,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(view);
        var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using(var file=File.Create(path))enc.Save(file);
    }
    static decimal JointDepth(vRCB_BeamDesigner editor) {
        var y=Sections(editor).Where(x=>x.layer==kcs_common.clsSYS_TYPE.ENUM_DrawingObjectLayer.BORDER && x.xdata!=null && x.xdata.Contains("RCB_JOIN_1_")).OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingPolyline>().SelectMany(x=>x.points).Select(x=>x.Y).ToList();
        Check(y.Count>0,"Joint outline exists");return y.Max()-y.Min();
    }
    static void Run(string dir,string configuration) {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        Project project=null;var errors=new List<string>();
        Check(kcs_rcb_core.clsRCB_ProjectStore.Try_Load(@"D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26",ref project,ref errors),"Load joined fixture");
        var settings=project.RenderSettings;settings.Normalize();settings.Misc.InsertRebarJoinDetails=true;settings.ShowSectionPreview=true;clsSYS_VAR.SYS_Config_Settings=settings;
        foreach(var type in new[]{kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.COLUMN,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.COLUMN_TOP,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.CONCRETE_SUPPORT,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.WALL,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.BEAM,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.CONSOLE,kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.END_BEARING}) {
            var model=kcs_common.clsFunc_JSON.JSON_Make_Copy(project.Floors[0].Beams[0].Model);model.List_Support[0].type=type;
            var control=new ucRCB_GeometryEditor();control.BindBeam(model);control.ShowSupport(0);
            var label=(TextBlock)control.FindName("lblSupportH");var input=(TextBox)control.FindName("txtSupportH");
            bool plan=type==kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.COLUMN || type==kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.COLUMN_TOP || type==kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.CONCRETE_SUPPORT;
            Check(label.Text==(plan?"H mặt bằng (mm)":"H (mm)"),"Correct H label "+type);
            bool auto=type==kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.BEAM || type==kcs_common.clsSYS_TYPE.ENUM_BeamSupportType.CONSOLE;
            Check(input.IsReadOnly==auto,"H editability preserved "+type);
        }
        var editor=Editor(project.Floors[0].Beams[0],settings);
        Call(editor,"Ensure_Geometry_Editors");
        var support=(ucRCB_GeometryEditor)Field(editor,"supportEditor");support.SelectSupport(1);Idle(editor);
        decimal originalH=Current(editor).Model.List_Support[1].section.H;
        decimal before=JointDepth(editor);
        var box=(TextBox)support.FindName("txtSupportH");box.Text="1200";
        var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(editor),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent};
        Call(support,"txtSupportH_PreviewKeyDown",box,key);Idle(editor);
        Check(key.Handled && Current(editor).Model.List_Support[1].section.H==1200m,"Enter accepts H=1200 from support editor");
        var after=JointDepth(editor);
        Check(after>before && after/before==1200m/originalH,"Joint outline follows entered H");
        box=(TextBox)support.FindName("txtSupportH");box.Text="0";
        Call(support,"txtSupportH_PreviewKeyDown",box,new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(editor),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
        Check(Current(editor).Model.List_Support[1].section.H==1200m,"Invalid H leaves model unchanged");
        Check((bool)Call(editor,"Undo_Designer"),"Undo support H");
        Check(Current(editor).Model.List_Support[1].section.H==originalH && JointDepth(editor)==before,"Undo restores joint depth");
        Check((bool)Call(editor,"Redo_Designer"),"Redo support H");
        Check(Current(editor).Model.List_Support[1].section.H==1200m && JointDepth(editor)==after,"Redo restores updated joint depth");
        Console.WriteLine("Joint depth before="+before+", after="+after);
        editor.Close();app.Shutdown();
    }
}

