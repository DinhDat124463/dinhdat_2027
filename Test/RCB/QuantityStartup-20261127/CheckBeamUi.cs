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

    static object RenderRows() {return typeof(clsRCB_RebarJoin).Assembly.GetType("kcs_rcb_core.molRender").GetField("List_Beam_Rebar_Rendered").GetValue(null);}
    static void Run(string dir,string configuration) {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var saved=new kcs_common.clsSYS_TYPE.STR_Design_Config();saved.Load();
        Console.WriteLine("Saved custom mode="+saved.BeamDesign_Config.BarCapacity_isFreeMode);
        kcs_common.clsSYS_TYPE.SYS_Design_Config.Set_Default();
        kcs_common.clsSYS_TYPE.SYS_Design_Config.Load_Roof_LIVE=12345;
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Min=65;
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=!saved.BeamDesign_Config.BarCapacity_isFreeMode;
        var settings=new clsSYS_VAR.cSTR_Config_Settings();settings.Set_Default();
        clsSYS_VAR.SYS_Config_Settings=settings;
        Project project=null;var errors=new List<string>();
        Check(kcs_rcb_app.clsRCB_Project.Try_Load(@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26",ref project,ref errors),"Load two-span fixture");
        var seed=project.Floors[0].Beams[0];
        seed.Model.BarCapacity=kcs_common.clsSYS_TYPE.ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai1;
        foreach(var span in seed.Model.List_Beam)span.BarCapacity=kcs_common.clsSYS_TYPE.ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai1;
        var top=seed.Model.Design.First(b=>b.Layer_ID.ToString()=="TOP");
        var middle=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_Beam_Bar_Info>(Newtonsoft.Json.JsonConvert.SerializeObject(top));
        middle.id=seed.Model.Design.Max(b=>b.id)+1;middle.Loc_ID=kcs_common.clsSYS_TYPE.ENUM_Beam_Bar_Loc.M_BAR;middle.Info.N=1;middle.Info.Fi=16;
        seed.Model.Design.Add(middle);
        var seedJson=Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model);
        // Opening the real constructor must refresh the persisted mode even with a prefilled spacing.
        var editor=new vRCB_BeamDesigner(seed,1,settings);SkipWindowSizeSave(editor);
        Check(kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode==saved.BeamDesign_Config.BarCapacity_isFreeMode,"Constructor loads saved mode with spacing already 65");
        Check(kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Min==saved.BeamDesign_Config.Bar_Spacing_Min && kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Max==saved.BeamDesign_Config.Bar_Spacing_Max,"Constructor loads saved spacings");
        Check(kcs_common.clsSYS_TYPE.SYS_Design_Config.Load_Roof_LIVE==12345,"Unrelated in-memory configuration preserved");
        // Test the custom render mode against data retaining a preset layout in both model and spans.
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
        bool initialized=(bool)Call(editor,"InitializeDesigner",false);
        Check(initialized,"Designer initializes with stale preset layout and 1 M bar");
        var working=Current(editor).Model;
        var selected=working.Design.Single(b=>b.id==middle.id);
        var selectedBars=(List<clsSYS_VAR.cSTR_Beam_Bar_Info>)Field(editor,"_selectedBars");selectedBars.Clear();selectedBars.Add(selected);
        typeof(vRCB_BeamDesigner).GetField("_selectedBar",PrivateInstance).SetValue(editor,selected);
        Call(editor,"LoadBarEditor",selected);Call(editor,"UpdateEditorState");
        var control=(ucRCB_BarEditor)editor.FindName("barEditor");control.PropertiesEnabled=true;
        Check(control.AllowQuantityInput,"Custom mode accepts typed quantity");
        var quick=(TextBox)control.FindName("txtQuickBar");quick.Text="2D16";Call(control,"ApplyQuickBarText");Check(Current(editor).Model.Design.Single(b=>b.id==middle.id).Info.N==2,"Quick input first commits 2D16");quick.Text="1D16";Call(control,"ApplyQuickBarText");
        Check(Current(editor).Model.Design.Single(b=>b.id==middle.id).Info.N==1,"Quick input 1D16 is accepted");
        var rendered=typeof(clsRCB_RebarJoin).Assembly.GetType("kcs_rcb_core.molRender");
        var bars=(List<clsSYS_VAR.cSTR_Beam_Bar_Rendered_Info>)RenderRows();
        var regions=(List<List<kcs_common.clsSYS_TYPE.cSTR_Point>>)rendered.GetField("List_Region_Beam").GetValue(null);
        var sections=clsRCB_SectionLayout.Collect(Current(editor).Model,bars,regions,ref errors);
        Check(errors.Count==0 && sections.All(g=>g.DrawingInfo.BarCapacity==kcs_common.clsSYS_TYPE.ENUM_Beam_BarCapacity.BarCapacity_Free),"All section layouts use current custom mode");
        Check(sections.Any(g=>g.DrawingInfo.Rebar.TopM.IsEnabled && g.DrawingInfo.Rebar.TopM.Quantity==1),"Section retains 1 M bar");
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(seed.Model)==seedJson,"Original source model unchanged");

        var active=Current(editor);
        var cache=new clsRCB_PreviewCache();
        var floor=new clsSYS_VAR.cSTR_Floor{id=1,Name="Test"};
        floor.Beams.Add(active);
        clsSYS_VAR.cSTR_RCB_RenderResult cached=null;
        Check(kcs_rcb_core.clsFunc_RCB.Try_Render_Beam(active.Model,settings,project.SectionNoteSettings,ref cached,ref errors),"Prepare snapshot in custom mode");
        Check(cache.Try_Prepare_Beam(floor,active,cached,errors),"Prime normal Main/Designer cache");
        clsSYS_VAR.cSTR_RCB_RenderResult restored=null;
        Check(cache.Try_Get_Designer_Result(1,active,ref restored),"Unchanged custom snapshot is reusable");

        var customKey=Newtonsoft.Json.JsonConvert.SerializeObject(clsRCB_PreviewCache.Get_Common_Config_Key());
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=false;
        var presetKey=Newtonsoft.Json.JsonConvert.SerializeObject(clsRCB_PreviewCache.Get_Common_Config_Key());
        Check(customKey!=presetKey,"Cache distinguishes custom and preset modes");

        clsSYS_VAR.cSTR_RCB_RenderResult stale=null;
        Check(!cache.Try_Get_Designer_Result(1,active,ref stale),"Changing mode invalidates real Designer snapshot");
        var presetSections=clsRCB_SectionLayout.Collect(Current(editor).Model,bars,regions,ref errors);
        Check(errors.Count==0 && presetSections.All(g=>g.DrawingInfo.BarCapacity==kcs_common.clsSYS_TYPE.ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai1),"Preset section keeps stored fixed layout");

        var choices=clsRCB_BarCapacity.GetQuantityChoices(Current(editor).Model,selected);string message="";
        Check(!clsRCB_BarCapacity.TryValidateQuantity(Current(editor).Model,selected,1,ref message),"Preset rejects unsupported 1 M");
        Check(choices.Count>0 && clsRCB_BarCapacity.TryValidateQuantity(Current(editor).Model,selected,choices[0],ref message),"Preset accepts configured M quantity");
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
        Call(editor,"RebuildDrawing",false,false);
        Check(Current(editor).Model.Design.Single(b=>b.id==middle.id).Info.N==1,"Custom quantity remains after rebuild");
        editor.Close();
        // Reopen with the actual stored mode after deliberately polluting the in-memory state again.
        kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=!saved.BeamDesign_Config.BarCapacity_isFreeMode;
        editor=new vRCB_BeamDesigner(seed,1,settings);SkipWindowSizeSave(editor);
        Check(kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode==saved.BeamDesign_Config.BarCapacity_isFreeMode,"Reopen rereads persisted mode even after first-load flag");
        editor.Close();
    }
}