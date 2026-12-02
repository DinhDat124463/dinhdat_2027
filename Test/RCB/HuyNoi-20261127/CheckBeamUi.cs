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
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir,string configuration) {
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings=new clsSYS_VAR.cSTR_Config_Settings(); settings.Set_Default(); clsSYS_VAR.SYS_Config_Settings=settings;
        var fixture=@"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Dam-2-den-6-nhip.rcb26";
        Project project=null; var errors=new List<string>();
        bool loaded=kcs_rcb_app.clsRCB_Project.Try_Load(fixture,ref project,ref errors);
        Check(loaded,"Load input "+string.Join(" ",errors)); var floor=project.Floors[0]; var seed=floor.Beams[0];
        project.Floors.RemoveRange(1,project.Floors.Count-1); floor.Beams.RemoveRange(1,floor.Beams.Count-1);
        seed.Model.List_Beam[1].Section.B=500; seed.Model.List_Beam[1].Section.Dx=250;
        var editor=Editor(seed,settings); var panel=Open(editor); var preview=PanelData(panel);
        var paths=preview.Bars.ToDictionary(b=>b.IsLeft+"/"+b.RowIndex,PathOf);
        Check(paths.Count==4,"Fixture has two independent bars on each side");
        // Stage two actual pairs in the same lane and commit them in one Designer history entry.
        var draft=typeof(clsRCB_RebarJoin).GetMethod("Create_Join_Draft",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{Current(editor).Model,typeof(clsRCB_RebarJoin).Assembly.GetType("kcs_rcb_core.molRender").GetField("List_Beam_Rebar_Rendered").GetValue(null),preview});
        var choices=(System.Collections.IEnumerable)draft.GetType().GetProperty("Choices").GetValue(draft);
        foreach(var pair in choices) {
            var t=pair.GetType(); var left=preview.Bars[(int)t.GetProperty("LeftIndex").GetValue(pair)]; var right=preview.Bars[(int)t.GetProperty("RightIndex").GetValue(pair)];
            if(left.RowIndex==right.RowIndex) Check((string)t.GetProperty("Problem").GetValue(pair)=="","Valid batch pair "+left.RowIndex);
            t.GetProperty("IsStaged").SetValue(pair,left.RowIndex==right.RowIndex);
        }
        var drafts=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(draft.GetType())); drafts.Add(draft);
        Call(editor,"Join_Preview_Batch_Requested",drafts);
        var joined=Current(editor).Model; Check(joined.RebarJoins.Count==2,"One batch committed two links");
        var removed=joined.RebarJoins[0]; var retained=joined.RebarJoins[1]; seed.Model=joined; seed.SavedDrawing=null;
        var file=Path.Combine(dir,"joined.rcb26"); bool saved=kcs_rcb_app.clsRCB_Project.Try_Save(project,file,ref errors); Check(saved,"Save joined project "+string.Join(" ",errors));
        editor.Close(); project=null;
        loaded=kcs_rcb_app.clsRCB_Project.Try_Load(file,ref project,ref errors); Check(loaded,"Reopen joined project "+string.Join(" ",errors));
        seed=project.Floors[0].Beams[0]; editor=Editor(seed,settings); panel=Open(editor); preview=PanelData(panel);
        Check(preview.Bars.Count(b=>b.JoinId>0)==2,"Preview restores two saved links");
        Pick(panel,preview.Bars.FindIndex(b=>b.JoinId==removed.id)); Press(panel,Key.Delete);
        var result=Current(editor).Model; Check(result.RebarJoins.Count==1 && result.RebarJoins[0].id==retained.id,"Delete removes only selected link");
        preview=PanelData(panel); var free=preview.Bars.Where(b=>b.JoinId==0).ToList();
        Check(free.Count==2 && free.All(b=>paths[b.IsLeft+"/"+b.RowIndex]==PathOf(b)),"Both original 3D bar paths including anchors restored");
        Check(preview.Bars.Single(b=>b.JoinId>0).JoinId==retained.id,"Other link still drawn");
        clsSYS_VAR.cSTR_RCB_RenderResult snapshot=null;
        bool drawn=kcs_rcb_core.clsFunc_RCB.Try_Render_Beam(result,settings,project.SectionNoteSettings,ref snapshot,ref errors);
        Check(drawn,"Render sections and schedule after selective Delete");
        var remainingBar=preview.Bars.Single(b=>b.JoinId==retained.id);
        foreach(var isLeft in new[]{true,false}) {
            var section=new cSTR_RBS_RebarLayerInfo();
            decimal station=isLeft?result.List_Beam[0].Length/2:result.List_Beam[0].Length+result.List_Beam[1].Length/2;
            bool read=clsRCB_RebarJoin.Try_Get_Section_Layer(result,snapshot.RenderedBars,preview.Layer,preview.Location,station,section);
            var freeBar=free.Single(b=>b.IsLeft==isLeft);
            Console.WriteLine("Section read="+read+" quantity="+section.Quantity+" labels="+section.Label+" expected free="+freeBar.Mark+" joined="+remainingBar.Mark+" Fi="+remainingBar.Diameter+" rows="+string.Join(",",(section.TransverseBars??new List<kcs_common.clsSYS_TYPE.cSTR_BAR_INFO>()).Select(b=>b.SH+"/"+b.Fi)));
            Check(read && section.Quantity==2 && section.TransverseBars.Count(b=>b.SH==freeBar.Mark && b.Fi==freeBar.Diameter)==1 && section.TransverseBars.Count(b=>b.SH==remainingBar.Mark && b.Fi==remainingBar.Diameter)==1,"Section marks and quantities at "+station);
        }
        List<kcs_common.KCS_CTK_FileService.cSTR_CTK_Info> rows=null;
        bool collected=clsRCB_RebarSchedule.Try_Collect(snapshot,settings,ref rows,errors);
        Check(collected,"Collect schedule rows");
        foreach(var group in preview.Bars.GroupBy(b=>b.Mark)) Check(rows.Where(r=>r.label==group.Key && r.Fi==group.First().Diameter).Sum(r=>r.SL)==group.Count(),"Schedule mark and count for "+group.Key);
        Pick(panel,preview.Bars.FindIndex(b=>b.JoinId==0)); Press(panel,Key.Delete);
        Check(object.ReferenceEquals(result,Current(editor).Model),"Delete on free bar preserves model");
        Call(editor,"Undo_Designer"); Check(Current(editor).Model.RebarJoins.Count==2,"One Undo restores canceled link");
        Call(editor,"Redo_Designer"); Check(Current(editor).Model.RebarJoins.Single().id==retained.id,"Redo cancels the same link");
        seed.Model=Current(editor).Model; seed.SavedDrawing=null; file=Path.Combine(dir,"unjoined.rcb26"); saved=kcs_rcb_app.clsRCB_Project.Try_Save(project,file,ref errors); Check(saved,"Save after unjoin");
        editor.Close(); project=null; loaded=kcs_rcb_app.clsRCB_Project.Try_Load(file,ref project,ref errors); Check(loaded && project.Floors[0].Beams[0].Model.RebarJoins.Single().id==retained.id,"Unjoin persists after reopen");
        editor=Editor(project.Floors[0].Beams[0],settings); panel=Open(editor); preview=PanelData(panel);
        Pick(panel,preview.Bars.FindIndex(b=>b.JoinId==retained.id)); Press(panel,Key.Delete);
        preview=PanelData(panel); Check(Current(editor).Model.RebarJoins.Count==0 && preview.Bars.Count==4 && preview.Bars.All(b=>paths[b.IsLeft+"/"+b.RowIndex]==PathOf(b)),"Deleting last link restores all four free bars");
        editor.Close();
    }
}