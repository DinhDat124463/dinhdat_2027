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
    static void Run(string dir,string configuration) {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings=new clsSYS_VAR.cSTR_Config_Settings();settings.Set_Default();clsSYS_VAR.SYS_Config_Settings=settings;
        Project project=null;var errors=new List<string>();
        Check(kcs_rcb_app.clsRCB_Project.Try_Load(@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26",ref project,ref errors),"Load project");
        var floor=project.Floors[0];var seed=floor.Beams[0];
        project.Floors.RemoveRange(1,project.Floors.Count-1);floor.Beams.RemoveRange(1,floor.Beams.Count-1);
        seed.Model.List_Beam[1].Section.B=500;seed.Model.List_Beam[1].Section.Dx=250;
        foreach(var bar in seed.Model.Design)bar.Info.N=4;
        var editor=Editor(seed,settings);var panel=Open(editor);var preview=PanelData(panel);
        var originalPaths=preview.Bars.ToDictionary(b=>b.IsLeft+"/"+b.RowIndex,PathOf);
        Check(originalPaths.Count==8,"Four free bars each side");
        var draft=typeof(clsRCB_RebarJoin).GetMethod("Create_Join_Draft",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{Current(editor).Model,typeof(clsRCB_RebarJoin).Assembly.GetType("kcs_rcb_core.molRender").GetField("List_Beam_Rebar_Rendered").GetValue(null),preview});
        foreach(var pair in (System.Collections.IEnumerable)draft.GetType().GetProperty("Choices").GetValue(draft)) {
            var type=pair.GetType();
            var left=preview.Bars[(int)type.GetProperty("LeftIndex").GetValue(pair)];
            var right=preview.Bars[(int)type.GetProperty("RightIndex").GetValue(pair)];
            if(left.RowIndex==right.RowIndex)Check((string)type.GetProperty("Problem").GetValue(pair)=="","Pair valid");
            type.GetProperty("IsStaged").SetValue(pair,left.RowIndex==right.RowIndex && left.RowIndex<3);
        }
        var drafts=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(draft.GetType()));drafts.Add(draft);
        Call(editor,"Join_Preview_Batch_Requested",drafts);Check(Current(editor).Model.RebarJoins.Count==3,"Join three pairs");
        seed.Model=Current(editor).Model;seed.SavedDrawing=null;
        var file=Path.Combine(dir,"three-joins.rcb26");
        Check(kcs_rcb_app.clsRCB_Project.Try_Save(project,file,ref errors),"Save three joins");editor.Close();
        project=null;Check(kcs_rcb_app.clsRCB_Project.Try_Load(file,ref project,ref errors),"Reload three joins");
        seed=project.Floors[0].Beams[0];editor=Editor(seed,settings);panel=Open(editor);
        preview=PanelData(panel);
        var selected=preview.Bars.Select((bar,index)=>new{bar,index}).Where(item=>item.bar.JoinId>0).ToList(); var retain=selected[2].bar.JoinId;
        Pick(panel,selected[0].index);Pick(panel,selected[1].index);Press(panel,Key.Delete);
        CheckState(editor,panel,1,"Pick two and Delete");
        Check(Current(editor).Model.RebarJoins.Single().id==retain,"Unselected join retained");
        preview=PanelData(panel);
        Check(preview.Bars.Where(b=>b.JoinId==0).Count()==6 && preview.Bars.Where(b=>b.JoinId==0).All(b=>originalPaths[b.IsLeft+"/"+b.RowIndex]==PathOf(b)),"Six free source bars and anchors retained");
        HistoryKey(editor,false);CheckState(editor,panel,3,"One Ctrl+Z restores both joins");
        HistoryKey(editor,true);CheckState(editor,panel,1,"One Ctrl+Shift+Z cancels both joins");
        preview=PanelData(panel);
        WindowSelect(panel,new[]{preview.Bars.FindIndex(b=>b.JoinId>0),preview.Bars.FindIndex(b=>b.JoinId==0)});
        Press(panel,Key.Delete);CheckState(editor,panel,0,"Mixed joined and free selection");
        preview=PanelData(panel);
        Check(preview.Bars.Count==8 && preview.Bars.All(b=>originalPaths[b.IsLeft+"/"+b.RowIndex]==PathOf(b)),"All original bars and anchors intact");
        HistoryKey(editor,false);CheckState(editor,panel,1,"Undo mixed selection");
        HistoryKey(editor,false);CheckState(editor,panel,3,"Undo previous multi-delete");
        WindowSelect(panel,Enumerable.Range(0,PanelData(panel).Bars.Count));Press(panel,Key.Delete);
        CheckState(editor,panel,0,"Window selects all joins");
        HistoryKey(editor,false);CheckState(editor,panel,3,"Undo restores entire window deletion");
        // A stale selection must fail as a whole before cloning/removing anything.
        var model=Current(editor).Model;var before=Newtonsoft.Json.JsonConvert.SerializeObject(model);
        var unjoin=typeof(clsRCB_RebarJoin).GetMethod("Try_Unjoin",BindingFlags.Static|BindingFlags.NonPublic);
        var arguments=new object[]{model,1,new List<int>{retain,99999},null,errors};
        Check(!(bool)unjoin.Invoke(null,arguments) && arguments[3]==null && errors.Count>0 && Newtonsoft.Json.JsonConvert.SerializeObject(model)==before,"Invalid list preserves every join");
        arguments=new object[]{model,0,new List<int>{retain},null,errors};
        Check(!(bool)unjoin.Invoke(null,arguments) && arguments[3]==null,"Wrong support preserves joins");
        arguments=new object[]{model,1,new List<int>{retain,retain},null,errors};
        Check((bool)unjoin.Invoke(null,arguments) && ((clsSYS_VAR.cSTR_RCB_INFO)arguments[3]).RebarJoins.Count==2 && errors.Count==0,"Duplicate IDs removed once and old errors cleared");
        WindowSelect(panel,Enumerable.Range(0,PanelData(panel).Bars.Count));Press(panel,Key.Delete);
        var unchanged=Current(editor).Model;
        WindowSelect(panel,Enumerable.Range(0,PanelData(panel).Bars.Count));Press(panel,Key.Delete);
        Check(object.ReferenceEquals(unchanged,Current(editor).Model),"Free-only selection keeps model");
        WindowSelect(panel,new int[0]);Press(panel,Key.Delete);
        Check(object.ReferenceEquals(unchanged,Current(editor).Model),"Empty selection keeps model");
        seed.Model=unchanged;seed.SavedDrawing=null;file=Path.Combine(dir,"all-unjoined.rcb26");
        Check(kcs_rcb_app.clsRCB_Project.Try_Save(project,file,ref errors),"Save batch cancellation");
        editor.Close();project=null;
        Check(kcs_rcb_app.clsRCB_Project.Try_Load(file,ref project,ref errors) && project.Floors[0].Beams[0].Model.RebarJoins.Count==0,"Batch cancellation persists");
    }
}