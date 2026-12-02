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
using clsFunc_RCB = kcs_rcb_core.clsFunc_RCB;
using clsRCB_Project = kcs_rcb_core.clsRCB_Project;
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

    static void Legend(vRCB_BeamDesigner editor,bool standard,bool yellow,bool red,bool purple,string label){
        Idle(editor);
        var names=new[]{"legendStandardPoints","legendBreakpoints","legendJoinablePoints","legendDiameterMismatch"};
        var expected=new[]{standard,yellow,red,purple};
        bool previous=false;
        for(int i=0;i<names.Length;i++){
            var item=(FrameworkElement)editor.FindName(names[i]);
            Check(item.Visibility==(expected[i]?Visibility.Visible:Visibility.Collapsed),label+" "+names[i]);
            if(expected[i]){
                Check(item.IsVisible && Math.Abs(item.Margin.Left-(previous?14:0))<0.001,label+" spacing "+names[i]);
                previous=true;
            } else Check(item.ActualWidth==0 || !item.IsVisible,label+" collapsed icon and text");
        }
        Check(((FrameworkElement)editor.FindName("selectionLegend")).Visibility==(previous?Visibility.Visible:Visibility.Collapsed),label+" legend container");
    }
    static void Capture(vRCB_BeamDesigner editor,string file){
        Idle(editor);
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(editor.ActualWidth),(int)Math.Ceiling(editor.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(editor);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var stream=File.Create(file))encoder.Save(stream);
    }
    static clsSYS_VAR.cSTR_RCB_RenderResult Render(Project project,clsSYS_VAR.cSTR_RCB_INFO model) {
        var messages=new List<string>();clsSYS_VAR.cSTR_RCB_RenderResult result=null;
        Check(clsFunc_RCB.Try_Render_Beam(model,project.RenderSettings,project.SectionNoteSettings,ref result,ref messages,project.CommonDrawingConfig),"Render: "+String.Join(" | ",messages));
        return result;
    }
    static cSTR_RCB_JoinPreview Preview(clsSYS_VAR.cSTR_RCB_RenderResult data, string layer, int support) {
        var messages=new List<string>();
        var lane=clsRCB_BarSelection.CreateLanes(data.RenderedModel,100).First(l=>l.Location.ToString()=="I_BAR" && l.Layer.ToString()==layer);
        cSTR_RCB_JoinPreview result=null;
        Check(clsRCB_RebarJoin.Try_Create_Preview(data.RenderedModel,data.RenderedBars,data.BeamRegions,data.SupportRegions,lane,support,ref result,messages),"Preview "+layer+" support "+(support+1)+" "+String.Join(" | ",messages));
        return result;
    }
    static void Points(vRCB_BeamDesigner editor) {
        var lanes=(List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(editor,"_lanes");
        foreach(var lane in lanes.Where(l=>l.Location.ToString()=="I_BAR")) foreach(decimal x in new[]{4200m,10200m}) {
            var point=lane.Points.Single(p=>p.X==x);
            Check(point.PointType.ToString()=="GeometryBreakpoint" && point.CanJoinRebar==(lane.Layer.ToString()=="BOTTOM") && !point.HasJoinDiameterMismatch,"UI marker "+lane.Layer+" X="+x);
        }
    }
    static void GeometryCases(Project project, clsSYS_VAR.cSTR_RCB_RenderResult data) {
        var model=data.RenderedModel;var messages=new List<string>();
        var lanes=clsRCB_BarSelection.CreateLanes(model,100);
        Check(clsRCB_RebarJoin.Try_Update_Join_Availability(model,data.RenderedBars,data.BeamRegions,data.SupportRegions,lanes,messages),"Availability");
        foreach(var lane in lanes.Where(l=>l.Location.ToString()=="I_BAR")) foreach(decimal x in new[]{4200m,10200m})
            Check(lane.Points.Single(p=>p.X==x).CanJoinRebar==(lane.Layer.ToString()=="BOTTOM"),"Core marker "+lane.Layer+" X="+x);
        var sourceJson=Newtonsoft.Json.JsonConvert.SerializeObject(model);
        foreach(string layer in new[]{"TOP","BOTTOM"}) foreach(int support in new[]{1,2}) {
            var preview=Preview(data,layer,support);int accepted=0;
            foreach(var left in preview.Bars.Where(b=>b.IsLeft)) foreach(var right in preview.Bars.Where(b=>!b.IsLeft)) {
                clsSYS_VAR.cSTR_RCB_INFO joined=null;
                bool ok=clsRCB_RebarJoin.Try_Join(model,data.RenderedBars,preview,left,right,ref joined,messages);
                Check(ok==(layer=="BOTTOM"),"Pair "+layer+" support "+(support+1)+" rows "+left.RowIndex+"/"+right.RowIndex+" "+String.Join(" | ",messages));
                if(ok){accepted++;Check(joined!=model && joined.RebarJoins.Count==1,"Independent candidate");}
                else Check(joined==null && messages.Any(m=>m.Contains("lớp bảo vệ")),"Invalid top anchor rejected");
            }
            Check(accepted==(layer=="BOTTOM"?4:0),"Expected pair count");
            if(layer=="BOTTOM") {
                clsSYS_VAR.cSTR_RCB_INFO joined=null;
                Check(clsRCB_RebarJoin.Try_Join(model,data.RenderedBars,preview,preview.Bars.First(b=>b.IsLeft),preview.Bars.First(b=>!b.IsLeft),ref joined,messages),"Join candidate");
                var rebuilt=Render(project,joined);
                Check(rebuilt.RenderedBars.SelectMany(g=>g.Segment_List).Any(s=>s.JoinId>0),"Saved link applied on render at support "+(support+1));
            }
        }
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(model)==sourceJson,"Source model unchanged by availability and pair checks");
        var bottom=Preview(data,"BOTTOM",1);
        var first=bottom.Bars.First(b=>b.IsLeft);var second=bottom.Bars.First(b=>!b.IsLeft);
        var originalPoint=second.Points[0].Y;
        foreach(var point in second.Points) point.Y=500m;
        clsSYS_VAR.cSTR_RCB_INFO rejected=null;
        Check(!clsRCB_RebarJoin.Try_Join(model,data.RenderedBars,bottom,first,second,ref rejected,messages),"True column/span cover violation rejected");
        // Independent path fixtures exercise the interval ownership with actual rendered column faces.
        var cover=typeof(clsRCB_RebarJoin).GetMethod("Has_Cover",BindingFlags.Static|BindingFlags.NonPublic);
        var path=new List<kcs_common.clsSYS_TYPE.cSTR_Point>{new kcs_common.clsSYS_TYPE.cSTR_Point(10000m,153m,0m),new kcs_common.clsSYS_TYPE.cSTR_Point(10390m,153m,0m)};
        Check((bool)cover.Invoke(null,new object[]{model,path,18,data.SupportRegions}),"Anchor inside adjacent 900 mm column accepted");
        path[1].X=10410m;
        Check(!(bool)cover.Invoke(null,new object[]{model,path,18,data.SupportRegions}),"Anchor 10 mm past column into B220 rejected");
        path[0].X=4040m;path[1].X=4400m;
        Check((bool)cover.Invoke(null,new object[]{model,path,18,data.SupportRegions}),"Anchor inside preceding column accepted");
        path[0].X=3990m;
        Check(!(bool)cover.Invoke(null,new object[]{model,path,18,data.SupportRegions}),"Anchor 10 mm before column into B220 rejected");
        var narrow=clsRCB_Project.Clone_Model(model);narrow.List_Support[2].section.H=300m;
        path[0].X=10000m;path[1].X=10390m;
        Check(!(bool)cover.Invoke(null,new object[]{narrow,path,18,data.SupportRegions}),"Narrow adjacent column still enforces its own cover");
        foreach(int kind in new[]{11,12}) {
            var alternate=clsRCB_Project.Clone_Model(model);alternate.List_Support[2].type=(kcs_common.clsSYS_TYPE.ENUM_BeamSupportType)kind;
            Check((bool)cover.Invoke(null,new object[]{alternate,path,18,data.SupportRegions}),"Column support kind "+kind);
        }
        var beamSupport=clsRCB_Project.Clone_Model(model);beamSupport.List_Support[2].type=(kcs_common.clsSYS_TYPE.ENUM_BeamSupportType)30;
        Check(!(bool)cover.Invoke(null,new object[]{beamSupport,path,18,data.SupportRegions}),"Beam support retains span-width check");
    }
    static void Run(string dir,string configuration){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};kcs_common.clsKCS_Config.KCS_Config_Default();
        string source=@"D:\dinhdat_2027\Test\RCB\Cong-trinh-mau-10-dam-da-luu.rcb26";
        var sourceBytes=File.ReadAllBytes(source);Project project=null;var errors=new List<string>();
        Check(clsRCB_ProjectStore.Try_Load(source,ref project,ref errors),"Load user's project "+String.Join(" | ",errors));
        project.RenderSettings.Normalize();clsSYS_VAR.SYS_Config_Settings=project.RenderSettings;
        Check(project.Floors[0].Name=="Tầng 2" && project.Floors[0].Beams[0].Name=="D1 (trục A)","Correct floor and beam");
        var actual=Render(project,project.Floors[0].Beams[0].Model);
        foreach(string layer in new[]{"TOP","BOTTOM"}) foreach(int support in new[]{1,2}) {
            var preview=Preview(actual,layer,support);
            Check(!clsRCB_RebarJoin.Has_Joinable_Pair(actual.RenderedModel,actual.RenderedBars,preview),"Actual saved anchor settings reject "+layer+" support "+(support+1));
        }
        var actualEditor=Editor(project.Floors[0].Beams[0],project.RenderSettings);
        var actualLanes=(List<clsSYS_VAR.cSTR_RCB_SelectionLane>)Field(actualEditor,"_lanes");
        Check(actualLanes.Where(l=>l.Location.ToString()=="I_BAR").All(l=>l.Points.Where(p=>p.X==4200m||p.X==10200m).All(p=>!p.CanJoinRebar)),"Actual saved file UI remains yellow for real out-of-concrete anchors");
        Capture(actualEditor,Path.Combine(dir,"D1-saved-settings.png"));actualEditor.Close();
        // A separate copy uses default anchors to reproduce the false rejection inside the next column.
        project=Newtonsoft.Json.JsonConvert.DeserializeObject<Project>(Newtonsoft.Json.JsonConvert.SerializeObject(project));
        project.RenderSettings=new clsSYS_VAR.cSTR_Config_Settings();project.RenderSettings.Set_Default();project.CommonDrawingConfig=null;
        kcs_common.clsKCS_Config.KCS_Config_Default();clsSYS_VAR.SYS_Config_Settings=project.RenderSettings;
        var seed=project.Floors[0].Beams[0];GeometryCases(project,Render(project,seed.Model));
        var editor=Editor(seed,project.RenderSettings);Points(editor);Capture(editor,Path.Combine(dir,"D1-initial.png"));
        var panel=Open(editor);var data=PanelData(panel);
        Pick(panel,data.Bars.FindIndex(b=>b.JoinId==0 && b.IsLeft));Pick(panel,data.Bars.FindIndex(b=>b.JoinId==0 && !b.IsLeft));
        Press(panel,Key.Space);CheckPanel(editor,panel,1,"after Space");Points(editor);
        Capture(editor,Path.Combine(dir,"D1-joined.png"));
        HistoryKey(editor,false);CheckPanel(editor,panel,0,"after Undo");Points(editor);
        HistoryKey(editor,true);CheckPanel(editor,panel,1,"after Redo");Points(editor);
        var copy=Newtonsoft.Json.JsonConvert.DeserializeObject<Project>(Newtonsoft.Json.JsonConvert.SerializeObject(project));
        copy.Floors[0].Beams[0]=Current(editor);
        string saved=Path.Combine(dir,"D1-one-join.rcb26");File.WriteAllText(saved,Newtonsoft.Json.JsonConvert.SerializeObject(copy));
        Project loaded=null;Check(clsRCB_ProjectStore.Try_Load(saved,ref loaded,ref errors),"Reload joined project copy");
        var reloaded=Render(loaded,loaded.Floors[0].Beams[0].Model);
        Check(reloaded.RenderedBars.SelectMany(g=>g.Segment_List).Any(s=>s.JoinId>0),"Reload preserves joined geometry");
        editor.Close();Check(sourceBytes.SequenceEqual(File.ReadAllBytes(source)),"User's source file unchanged");
    }
}