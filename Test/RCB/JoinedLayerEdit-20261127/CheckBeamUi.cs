using Data=kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData;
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

using Application = System.Windows.Application;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;
using Settings = kcs_rcb_core.clsRCB_SplitData.SplitSettings;

using static kcs_common.clsSYS_TYPE;
using static kcs_rcb_core.clsSYS_VAR;
using static kcs_drawingvisual.clsSYS_TYPE;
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
    static readonly BindingFlags InstanceFlags=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly BindingFlags StaticFlags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static int checks;
    static void Check(bool value,string message) {
        if(!value) throw new InvalidOperationException(message);
        checks++;Console.WriteLine("PASS "+message);
    }
    static bool Near(double a,double b){return Math.Abs(a-b)<0.01;}
    static object Field(object target,string name){return target.GetType().GetField(name,InstanceFlags).GetValue(target);}
    static object Call(object target,string name,params object[] args){return target.GetType().GetMethod(name,InstanceFlags).Invoke(target,args);}
    static string Json(object value){return Newtonsoft.Json.JsonConvert.SerializeObject(value);}
    static void Pump(Window window){window.UpdateLayout();window.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);}
    static cSTR_RCB_INFO Working(vRCB_BeamDesigner w){return ((cSTR_Beam)Field(w,"_editingBeam")).Model;}
    static List<cSTR_Beam_Bar_Rendered_Info> Rendered(){return (List<cSTR_Beam_Bar_Rendered_Info>)typeof(clsRCB_Project).Assembly.GetType("kcs_rcb_core.molRender").GetField("List_Beam_Rebar_Rendered",StaticFlags).GetValue(null);}
    static kcs_common.clsSYS_TYPE.cSTR_BAR_INFO Info(cSTR_RCB_INFO m,int index,int barId=2){return clsRCB_BarSelection.Get_Piece_Bar(m.Design.First(b=>b.id==barId),index).Info;}
    static ucRCB_BarEditor BarEditor(vRCB_BeamDesigner w){return (ucRCB_BarEditor)w.FindName("barEditor");}
    static void SelectPiece(vRCB_BeamDesigner w,int part,int barId=2){
        Call(w,"mainDrawingVisual_Object_Selected",new List<cSTR_DrawingObject_IndentifyData>{new cSTR_DrawingObject_IndentifyData{object_id=barId,object_part_id=part,object_type=ENUM_ElementType.Slab_Rebar_Top}},ENUM_SelectMode.byPick,MouseButton.Left);
        Pump(w);
    }
    static void Quick(vRCB_BeamDesigner w,string text){
        var e=BarEditor(w);((TextBox)e.FindName("txtQuickBar")).Text=text;Call(e,"ApplyQuickBarText");Pump(w);
    }
    static void SkipSizeSave(Window w){
        var save=typeof(clsRCB_WindowSize).GetMethod("Attach_Ex_Save",StaticFlags);
        w.Closing-=(CancelEventHandler)Delegate.CreateDelegate(typeof(CancelEventHandler),save);
    }
    static void Capture(FrameworkElement element,string path){
        int width=(int)Math.Ceiling(element.ActualWidth),height=(int)Math.Ceiling(element.ActualHeight);
        var visual=new System.Windows.Media.DrawingVisual();
        using(var dc=visual.RenderOpen())dc.DrawRectangle(new System.Windows.Media.VisualBrush(element),null,new Rect(0,0,width,height));
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(width,height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var stream=File.Create(path))encoder.Save(stream);
    }
    static cSTR_RCB_RenderResult Render(cSTR_RCB_INFO model,Project p){
        cSTR_RCB_RenderResult result=null;List<string> errors=new List<string>();
        Check(clsFunc_RCB.Try_Render_Beam(model,p.RenderSettings,p.SectionNoteSettings,ref result,ref errors,p.CommonDrawingConfig),"cold render: "+String.Join(" | ",errors));
        return result;
    }
    static Dictionary<int,List<int>> Select(params int[] indices){return new Dictionary<int,List<int>>{{2,indices.ToList()}};}
    static void CheckSources(cSTR_RCB_INFO m,int leftN,int rightN,int diameter,string label){
        Check(Info(m,0).N==leftN&&Info(m,1).N==rightN&&Info(m,0).Fi==diameter&&Info(m,1).Fi==diameter,label);
    }
    static vRCB_BeamDesigner Open(cSTR_Beam seed,cSTR_Config_Settings settings){
        var w=new vRCB_BeamDesigner(seed,1,settings);
        SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
        SkipSizeSave(w);w.Show();Pump(w);w.WindowState=WindowState.Normal;w.Width=1450;w.Height=900;Pump(w);
        return w;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir,string configuration){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        string fixture=@"D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26";
        byte[] fileBefore=File.ReadAllBytes(fixture);Project project=null;var errors=new List<string>();
        Check(clsRCB_ProjectStore.Try_Load(fixture,ref project,ref errors),"load D2N three-join fixture");
        var seed=project.Floors[0].Beams[0];var seedBefore=Json(seed.Model);
        var settings=project.RenderSettings;settings.Normalize();settings.Misc.InsertRebarJoinDetails=true;settings.ShowSectionPreview=true;SYS_Config_Settings=settings;
        var w=Open(seed,settings);
        int reported=0;w.ValidationFailed+=(messages)=>{reported++;Console.WriteLine("VALIDATION "+String.Join(" | ",messages));};
        SelectPiece(w,2);
        Check(BarEditor(w).SelectedQuantity==4&&BarEditor(w).SelectedDiameter==16,"remaining bar loads total layer 4D16");
        ((ComboBox)BarEditor(w).FindName("cbbDiameter")).SelectedItem=18;Pump(w);
        CheckSources(Working(w),4,4,18,"diameter dropdown updates both source layers to 18");
        Check(Working(w).RebarJoins.Select(j=>j.id).SequenceEqual(new[]{1,2,3}),"diameter retains all original join IDs");
        Check(BarEditor(w).SelectedQuantity==4&&BarEditor(w).SelectedDiameter==18,"editor retains 4D18 after render");
        Check(Rendered().First(b=>b.bar_id==2).Segment_List.Count(p=>p.JoinId>0&&p.Info.Fi==18)==3,"three joined paths render diameter 18");
        Check(Working(w).Design.First(b=>b.id!=2).Info.Fi==22,"other layer remains diameter 22");
        Check((bool)Call(w,"Undo_Designer"),"undo diameter");
        CheckSources(Working(w),4,4,16,"undo restores both diameters");
        Check((bool)Call(w,"Redo_Designer"),"redo diameter");
        CheckSources(Working(w),4,4,18,"redo restores both diameters");

        SelectPiece(w,2);
        Working(w).RebarJoins[0].SupportIndex=99;
        var failedBefore=Json(Working(w));var drawingBefore=Json(Field(w,"_drawing"));
        ((ComboBox)BarEditor(w).FindName("cbbDiameter")).SelectedItem=20;Pump(w);
        Check(reported>0,"failed dropdown edit reports a visible validation event");
        Check(Json(Working(w))==failedBefore,"failed render restores every source and join");
        Check(Json(Field(w,"_drawing"))==drawingBefore,"failed edit keeps accepted drawing");
        Check(BarEditor(w).SelectedDiameter==18,"failed edit restores editor to accepted diameter");
        Working(w).RebarJoins[0].SupportIndex=1;

        ((Dictionary<int,List<int>>)Field(w,"_selectedPieces")).Clear();
        Quick(w,"6D20");
        CheckSources(Working(w),6,6,20,"whole-group quick input applies 6D20 to every source piece");
        Check(Working(w).RebarJoins.All(j=>j.LeftQuantity==6&&j.RightQuantity==6),"whole-group edit refreshes join source counts");
        SelectPiece(w,2);Quick(w,"2D20");
        CheckSources(Working(w),6,2,20,"piece edit applies total 2 to selected span only");
        Check(Working(w).RebarJoins.Select(j=>j.id).SequenceEqual(new[]{1,2}),"decrease removes only pair for deleted third row");
        Check(Working(w).RebarJoins.All(j=>j.LeftQuantity==6&&j.RightQuantity==2),"surviving join counts follow updated source");
        Check(BarEditor(w).SelectedQuantity==2,"editor keeps 2 even when both bars joined");
        Check((bool)Call(w,"Undo_Designer"),"undo quantity decrease");
        CheckSources(Working(w),6,6,20,"undo quantity restores sources");
        Check(Working(w).RebarJoins.Count==3,"undo restores removed third pair");
        Check((bool)Call(w,"Redo_Designer"),"redo quantity decrease");
        CheckSources(Working(w),6,2,20,"redo quantity restores intended sources");
        SelectPiece(w,2);Quick(w,"5D20");
        CheckSources(Working(w),6,5,20,"increasing quantity retains custom value 5");
        Check(Working(w).RebarJoins.Count==2,"increasing count does not invent new joins");
        var cloned=clsRCB_Project.Clone_Model(Working(w));var cold=Render(cloned,project);
        CheckSources(cloned,6,5,20,"JSON round trip keeps quantities and diameters");
        Check(cloned.RebarJoins.Count==2&&cold.RenderedBars.First(b=>b.bar_id==2).Segment_List[1].Info.N==3,"round trip renders three free bars plus two joined on right");
        Capture(w,Path.Combine(dir,"edited-layer-5D20.png"));
        w.Close();

        w=Open(seed,settings);
        var joinIndex=Rendered().First(b=>b.bar_id==2).Segment_List.FindIndex(p=>p.JoinId==1);
        SelectPiece(w,joinIndex+1);
        var selected=(Dictionary<int,List<int>>)Field(w,"_selectedPieces");
        Check(selected[2].OrderBy(i=>i).SequenceEqual(new[]{0,1}),"picking joined path selects its two source layers");
        Check(BarEditor(w).SelectedQuantity==4&&BarEditor(w).SelectedDiameter==16,"joined path also loads total 4D16");
        Quick(w,"3D18");
        CheckSources(Working(w),3,3,18,"quick input updates selected joined source layers");
        Check(Rendered().First(b=>b.bar_id==2).Segment_List.Take(2).All(p=>p.Info.N==0),"all three bars are now joined");
        joinIndex=Rendered().First(b=>b.bar_id==2).Segment_List.FindIndex(p=>p.JoinId==1);
        SelectPiece(w,joinIndex+1);
        Check(BarEditor(w).SelectedQuantity==3&&BarEditor(w).SelectedDiameter==18,"fully joined layer remains selectable and editable");
        Quick(w,"4D20");
        CheckSources(Working(w),4,4,20,"fully joined layer accepts new quantity and diameter");
        var highlighted=(List<cSTR_DrawingObject_IndentifyData>)Call(w,"Refresh_Selection_Ex_Get_Pieces");
        Check(highlighted.Count==5,"selection highlights both source pieces and three joined paths");
        Capture(w,Path.Combine(dir,"edited-layer-4D20.png"));
        w.Close();

        SYS_Config_Settings=settings;SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
        var plain=clsRCB_Project.Clone_Model(seed.Model);plain.RebarJoins.Clear();
        var plainRendered=Render(plain,project);
        Check(clsRCB_BarSelection.Update_Pieces(plain,Select(1),plainRendered.RenderedBars,7,22,errors),"unjoined piece still accepts quantity and diameter");
        Render(plain,project);
        Check(Info(plain,0).N==4&&Info(plain,0).Fi==16&&Info(plain,1).N==7&&Info(plain,1).Fi==22,"unjoined edit does not spread to another span");
        string validBefore=Json(plain);
        Check(!clsRCB_BarSelection.Update_Pieces(plain,Select(1),plainRendered.RenderedBars,0,22,errors)&&Json(plain)==validBefore,"invalid quantity changes no model");
        var mixed=clsRCB_Project.Clone_Model(seed.Model);
        mixed.Design.First(b=>b.id==2).PieceInfos[0]=new kcs_common.clsSYS_TYPE.cSTR_BAR_INFO{N=3,Fi=16};
        mixed.Design.First(b=>b.id==2).PieceInfos[1]=new kcs_common.clsSYS_TYPE.cSTR_BAR_INFO{N=5,Fi=16};
        foreach(var link in mixed.RebarJoins){link.LeftQuantity=3;link.RightQuantity=5;}
        var mixedRendered=Render(mixed,project);
        Check(clsRCB_BarSelection.Update_Pieces(mixed,Select(1),mixedRendered.RenderedBars,5,18,errors),"different source counts accept diameter change");
        Render(mixed,project);CheckSources(mixed,3,5,18,"diameter sync preserves different unselected quantity");
        var savedProject=Newtonsoft.Json.JsonConvert.DeserializeObject<Project>(Json(project));
        savedProject.Floors[0].Beams[0].Model=cloned;savedProject.Floors[0].Beams[0].SavedDrawing=null;
        var savedPath=Path.Combine(dir,"edited-layer.rcb26");File.WriteAllText(savedPath,Json(savedProject));
        Project reopened=null;
        Check(clsRCB_ProjectStore.Try_Load(savedPath,ref reopened,ref errors),"reopen edited project from file");
        CheckSources(reopened.Floors[0].Beams[0].Model,6,5,20,"saved file keeps source layers");
        var reopenedRender=Render(reopened.Floors[0].Beams[0].Model,reopened);
        Check(reopenedRender.RenderedBars.First(b=>b.bar_id==2).Segment_List.Count(p=>p.JoinId>0)==2,"saved file rebuilds surviving pairs");

        var dropped=clsRCB_Project.Clone_Model(seed.Model);dropped.RebarJoins.RemoveAll(j=>j.id!=3);
        var droppedRendered=Render(dropped,project);
        Check(clsRCB_BarSelection.Update_Pieces(dropped,Select(1),droppedRendered.RenderedBars,1,20,errors),"reduce below the only joined row");
        Check(dropped.RebarJoins.Count==0&&Info(dropped,0).Fi==16&&Info(dropped,1).Fi==20,"removed pair does not spread diameter to unselected source");
        Render(dropped,project);

        var chain=clsRCB_Project.Clone_Model(seed.Model);
        chain.List_Beam.Add(Newtonsoft.Json.JsonConvert.DeserializeObject<cSTR_RCB_BEAM>(Json(chain.List_Beam[0])));
        var supportType=chain.List_Support[1].GetType();
        chain.List_Support.Add((cSTR_RCB_SUPPORT)Newtonsoft.Json.JsonConvert.DeserializeObject(Json(chain.List_Support.Last()),supportType));
        chain.List_Support[2]=(cSTR_RCB_SUPPORT)Newtonsoft.Json.JsonConvert.DeserializeObject(Json(chain.List_Support[1]),supportType);
        for(int i=0;i<chain.List_Beam.Count;i++)chain.List_Beam[i].id=i+1;
        for(int i=0;i<chain.List_Support.Count;i++)chain.List_Support[i].id=i;
        chain.List_Support[2].section.H=1000;
        foreach(var bar in chain.Design)bar.ENode.ID=3;
        chain.RebarJoins.Clear();
        var chainRendered=Render(chain,project);
        for(int support=1;support<=2;support++){
            cSTR_RCB_JoinPreview preview=null;
            var lane=new cSTR_RCB_SelectionLane{Layer=ENUM_Beam_Bar_Layer.BOTTOM,Location=ENUM_Beam_Bar_Loc.I_BAR};
            Check(clsRCB_RebarJoin.Try_Create_Preview(chain,chainRendered.RenderedBars,chainRendered.BeamRegions,chainRendered.SupportRegions,lane,support,ref preview,errors),"prepare valid chain join at support "+support);
            bool joined=false;
            foreach(var left in preview.Bars.Where(b=>b.IsLeft&&b.JoinId==0)){
                foreach(var right in preview.Bars.Where(b=>!b.IsLeft&&b.JoinId==0)){
                    cSTR_RCB_INFO candidate=null;
                    if(!clsRCB_RebarJoin.Try_Join(chain,chainRendered.RenderedBars,preview,left,right,ref candidate,errors))continue;
                    cSTR_RCB_RenderResult candidateRendered=null;
                    if(!clsFunc_RCB.Try_Render_Beam(candidate,settings,project.SectionNoteSettings,ref candidateRendered,ref errors,project.CommonDrawingConfig))continue;
                    chain=candidate;chainRendered=candidateRendered;joined=true;break;
                }
                if(joined)break;
            }
            Check(joined,"created real valid pair at support "+support);
        }
        Check(clsRCB_BarSelection.Update_Pieces(chain,Select(2),chainRendered.RenderedBars,4,18,errors),"edit third source in connected chain");
        Check(Enumerable.Range(0,3).All(i=>Info(chain,i).Fi==18),"diameter propagates through multiple connected supports");
        Render(chain,project);
        Check(seedBefore==Json(seed.Model),"source seed unchanged");
        Check(fileBefore.SequenceEqual(File.ReadAllBytes(fixture)),"original saved file bytes unchanged");
        Console.WriteLine("TOTAL PASSED="+checks);
        app.Shutdown();
    }
}