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
    static clsSYS_VAR.cSTR_RCB_RenderResult Render(clsSYS_VAR.cSTR_RCB_INFO model,clsSYS_VAR.cSTR_Config_Settings settings) {
        clsSYS_VAR.cSTR_RCB_RenderResult result=null;var errors=new List<string>();
        Check(clsFunc_RCB.Try_Render_Beam(model,settings,new cSTR_RBS_NoteSettingsFile(),ref result,ref errors),"Render "+String.Join(" | ",errors));return result;
    }
    static List<Tuple<decimal,decimal,decimal>> Vertical(kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData drawing){
        var lines=new List<Tuple<decimal,decimal,decimal>>();
        foreach(var poly in drawing.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingPolyline>().Where(p=>p.layer.ToString()=="BORDER"))
            for(int i=1;i<poly.points.Count;i++) if(poly.points[i-1].X==poly.points[i].X)
                lines.Add(Tuple.Create(poly.points[i].X,Math.Min(poly.points[i-1].Y,poly.points[i].Y),Math.Max(poly.points[i-1].Y,poly.points[i].Y)));
        return lines;
    }
    static void Outline(){
        foreach(bool reverse in new[]{false,true}) foreach(decimal dx in new[]{0m,300m,600m,1100m,-500m}){
            var p=new cSTR_RCB_JoinPreview{MinimumX=-1000,LeftFace=-150,RightFace=150,MaximumX=1000,ColumnDepth=900,LeftWidth=300,RightWidth=600,LeftCenter=0,RightCenter=300-dx};
            if(reverse){p.LeftWidth=600;p.RightWidth=300;p.LeftCenter=300-dx;p.RightCenter=0;}
            var lines=Vertical(clsRCB_RebarJoin.Draw_Preview(p,new List<int>()));
            foreach(bool left in new[]{false,true}){
                decimal x=left?-150:150,width=left?p.LeftWidth:p.RightWidth,center=-(left?p.LeftCenter:p.RightCenter);
                for(decimal y=-1000.5m;y<1000;y+=7){
                    bool column=y>-450 && y<450,beam=y>center-width/2 && y<center+width/2;
                    int count=lines.Count(l=>l.Item1==x && y>l.Item2 && y<l.Item3);
                    CheckBoundary(count==(column^beam?1:0),"Outline reverse="+reverse+" dx="+dx+" x="+x+" y="+y);
                }
            }
            Check(true,"Outline exposed edges and open interface reverse="+reverse+" Dx="+dx);
        }
    }
    static void CheckBoundary(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Run(string dir,string configuration){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings=new clsSYS_VAR.cSTR_Config_Settings();settings.Set_Default();settings.Misc.InsertRebarJoinDetails=true;clsSYS_VAR.SYS_Config_Settings=settings;
        Project project=null;var errors=new List<string>();
        Check(clsRCB_ProjectStore.Try_Load(@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26",ref project,ref errors),"Load fixture");
        var seed=project.Floors[0].Beams[0];seed.Model.List_Beam[0].Section.B=300;seed.Model.List_Beam[0].Section.Dx=150;
        seed.Model.List_Beam[1].Section.B=600;seed.Model.List_Beam[1].Section.Dx=300;
        foreach(var s in seed.Model.List_Support)s.section.H=900;
        foreach(var b in seed.Model.Design.Where(b=>b.Loc_ID.ToString()=="I_BAR" && b.Layer_ID.ToString()=="BOTTOM")){b.Info.N=2;b.Info.Fi=16;b.PieceInfos.Clear();}
        seed.Model.RebarJoins=null;
        var data=Render(seed.Model,settings);var lane=clsRCB_BarSelection.CreateLanes(data.RenderedModel,100).First(l=>l.Location.ToString()=="I_BAR"&&l.Layer.ToString()=="BOTTOM");
        cSTR_RCB_JoinPreview preview=null;Check(clsRCB_RebarJoin.Try_Create_Preview(data.RenderedModel,data.RenderedBars,data.BeamRegions,data.SupportRegions,lane,1,ref preview,errors),"Join preview");
        for(int row=0;row<2;row++){
            clsSYS_VAR.cSTR_RCB_INFO joined=null;
            Check(clsRCB_RebarJoin.Try_Join(seed.Model,data.RenderedBars,preview,preview.Bars.First(b=>b.IsLeft&&b.RowIndex==row),preview.Bars.First(b=>!b.IsLeft&&b.RowIndex==row),ref joined,errors),"Seed join row "+row+" "+String.Join(" | ",errors));seed.Model=joined;
        }
        var seedJson=Newtonsoft.Json.JsonConvert.SerializeObject(seed);
        foreach(decimal dx in new[]{0m,600m}){
            var beam=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_Beam>(seedJson);
            var editor=Editor(beam,settings);Call(editor,"SelectGeometry",clsSYS_VAR.ENUM_RCB_GeometryTarget.Beam,1);var geometry=(ucRCB_GeometryEditor)Field(editor,"geometryEditor");geometry.ShowBeam(1);
            var button=(Button)geometry.FindName(dx==0?"btnBeamAlignLeft":"btnBeamAlignRight");button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Idle(editor);
            var current=Current(editor).Model;
            Check(current.List_Beam[1].Section.Dx==dx,"Arrow commits Dx="+dx);
            Check(current.RebarJoins.Count==1,"Only invalid pair removed Dx="+dx);
            var keptId=current.RebarJoins[0].id;
            Check(keptId==(dx==0?1:2),"Correct source row retained Dx="+dx);
            Check(((TextBox)geometry.FindName("txtBeamDx")).Text==dx.ToString(),"Editor field synchronized");
            Check(((kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)Field(editor,"_sectionDrawing")).Any(o=>(o.xdata??"").StartsWith("RCB_JOIN_")),"Join detail remains for surviving pair");
            Capture(editor,Path.Combine(dir,"Dx-"+dx+".png"));
            ((UIElement)editor.FindName("mainDrawingVisual")).Focus();HistoryKey(editor,false);
            Check(Current(editor).Model.List_Beam[1].Section.Dx==300 && Current(editor).Model.RebarJoins.Count==2,"One Undo restores Dx and both pairs");
            HistoryKey(editor,true);Check(Current(editor).Model.List_Beam[1].Section.Dx==dx && Current(editor).Model.RebarJoins.Count==1,"Redo repeats exact edit");
            var saveProject=Newtonsoft.Json.JsonConvert.DeserializeObject<Project>(Newtonsoft.Json.JsonConvert.SerializeObject(project));
            saveProject.Floors[0].Beams[0]=Current(editor);
            var savedPath=Path.Combine(dir,"Dx-"+dx+".rcb26");File.WriteAllText(savedPath,Newtonsoft.Json.JsonConvert.SerializeObject(saveProject));
            Project reopened=null;Check(clsRCB_ProjectStore.Try_Load(savedPath,ref reopened,ref errors),"Open saved project copy "+String.Join(" | ",errors));
            var rebuilt=Render(reopened.Floors[0].Beams[0].Model,settings);Check(rebuilt.RenderedBars.SelectMany(g=>g.Segment_List).Count(p=>p.JoinId>0)==1,"Reload renders only surviving pair");
            geometry.ShowBeam(1);((Button)geometry.FindName("btnBeamAlignCenter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Idle(editor);
            Check(Current(editor).Model.List_Beam[1].Section.Dx==300 && Current(editor).Model.RebarJoins.Count==1,"Center preserves valid pair without recreating removed pair");
            editor.Close();
        }
        // One pair that becomes invalid: last join removed, detail vanishes, Undo restores it.
        var single=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_Beam>(seedJson);single.Model.RebarJoins.RemoveAt(0);
        var singleEditor=Editor(single,settings);Call(singleEditor,"SelectGeometry",clsSYS_VAR.ENUM_RCB_GeometryTarget.Beam,1);var ge=(ucRCB_GeometryEditor)Field(singleEditor,"geometryEditor");ge.ShowBeam(1);
        ((Button)ge.FindName("btnBeamAlignLeft")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Idle(singleEditor);
        Check(Current(singleEditor).Model.List_Beam[1].Section.Dx==0 && Current(singleEditor).Model.RebarJoins.Count==0,"Last invalid join removed");
        var section=(kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)Field(singleEditor,"_sectionDrawing");
        Check(!section.Any(o=>(o.xdata??"").StartsWith("RCB_JOIN")),"Join detail absent after last removal");
        ((UIElement)singleEditor.FindName("mainDrawingVisual")).Focus();HistoryKey(singleEditor,false);
        Check(Current(singleEditor).Model.List_Beam[1].Section.Dx==300 && Current(singleEditor).Model.RebarJoins.Count==1,"Undo restores final pair");
        Check(((kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData)Field(singleEditor,"_sectionDrawing")).Any(o=>(o.xdata??"").StartsWith("RCB_JOIN_")),"Undo restores final detail");
        singleEditor.Close();Outline();
        var strict=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_Beam>(seedJson);strict.Model.List_Beam[1].Section.Dx=0;
        string strictBefore=Newtonsoft.Json.JsonConvert.SerializeObject(strict.Model);clsSYS_VAR.cSTR_RCB_RenderResult rejected=null;
        Check(!clsFunc_RCB.Try_Render_Beam(strict.Model,settings,new cSTR_RBS_NoteSettingsFile(),ref rejected,ref errors) && errors.Count>0,"Normal render still rejects invalid saved joins");
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(strict.Model)==strictBefore,"Normal render does not remove saved joins");
        var original=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_Beam>(seedJson).Model;
        var changedSection=Newtonsoft.Json.JsonConvert.DeserializeObject<clsSYS_VAR.cSTR_RCB_Section_Info>(Newtonsoft.Json.JsonConvert.SerializeObject(original.List_Beam[1].Section));changedSection.Dx=0;changedSection.H=-1;
        var change=new clsSYS_VAR.cSTR_RCB_GeometryChange{Target=clsSYS_VAR.ENUM_RCB_GeometryTarget.Beam,Index=1,Section=changedSection,BeamType=original.List_Beam[1].Type_Beam};
        var originalJson=Newtonsoft.Json.JsonConvert.SerializeObject(original);clsSYS_VAR.cSTR_RCB_INFO updated=null;
        Check(!clsRCB_EditService.Try_Update_Geometry(original,change,ref updated,ref errors) && errors.Count>0,"Invalid geometry edit rejected");
        Check(updated==null && Newtonsoft.Json.JsonConvert.SerializeObject(original)==originalJson,"Rejected geometry preserves Dx and joins");
        changedSection.H=500;
        Check(clsRCB_EditService.Try_Update_Geometry(original,change,ref updated,ref errors),"Dx service works without Designer cache "+String.Join(" | ",errors));
        Check(updated.List_Beam[1].Section.Dx==0 && updated.RebarJoins.Count==1 && updated.RebarJoins[0].id==1,"Uncached edit retains correct pair");
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(original)==originalJson,"Successful service edits owned copy only");
        Check(Newtonsoft.Json.JsonConvert.SerializeObject(seed)==seedJson,"Seed model unchanged");
    }
}