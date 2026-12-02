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
    static List<KeyValuePair<string,Data>> Groups(Data drawing) {
        var result=new List<KeyValuePair<string,Data>>();
        foreach(var group in drawing.GroupBy(item=>{
            clsSYS_VAR.cSTR_RCB_DrawingBeamOwner owner=null;string detail=null;
            clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata,ref owner,ref detail);
            return detail.Split('|')[0];
        })) {
            var data=new Data();data.AddRange(group);result.Add(new KeyValuePair<string,Data>(group.Key,data));
        }
        return result;
    }
    static void VerifyRow(Data drawing,string label) {
        var groups=Groups(drawing);
        var bounds=groups.Select(group=>clsRCB_FloorRenderer.Get_Preview_Bounds(group.Value)).ToList();
        Check(bounds.All(b=>Near(b.Bottom,0)),label+": all content top edges aligned");
        if(bounds.Count>1) {
            double gap=bounds[1].Left-bounds[0].Right;
            Check(gap>0,label+": positive spacing");
            Check(Enumerable.Range(1,bounds.Count-1).All(i=>Near(bounds[i].Left-bounds[i-1].Right,gap)),label+": equal edge-to-edge spacing");
            Console.WriteLine("Measured gap="+gap.ToString(CultureInfo.InvariantCulture));
        }
        var all=clsRCB_FloorRenderer.Get_Preview_Bounds(drawing);
        Check(Near(all.Left+all.Right,0),label+": row centered at world X=0");
    }
    static void VerifySize(Data before,Data after,string label) {
        var left=Groups(before);var right=Groups(after);
        Check(left.Select(g=>g.Key).SequenceEqual(right.Select(g=>g.Key)),label+": original section/joint order");
        for(int i=0;i<left.Count;i++) {
            var a=clsRCB_FloorRenderer.Get_Preview_Bounds(left[i].Value);
            var b=clsRCB_FloorRenderer.Get_Preview_Bounds(right[i].Value);
            Check(Near(a.Width,b.Width)&&Near(a.Height,b.Height),label+": unchanged dimensions "+left[i].Key);
            Check(left[i].Value.Count==right[i].Value.Count,label+": no objects lost "+left[i].Key);
            var originalTexts=left[i].Value.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingText>().Select(t=>t.text_string+"|"+t.height+"|"+t.rotate+"|"+t.width_factor).ToList();
            var arrangedTexts=right[i].Value.OfType<kcs_drawingvisual.clsSYS_TYPE.cSTR_DrawingText>().Select(t=>t.text_string+"|"+t.height+"|"+t.rotate+"|"+t.width_factor).ToList();
            Check(originalTexts.SequenceEqual(arrangedTexts),label+": text content and scale unchanged "+left[i].Key);
        }
    }
    static void Arrange(Data drawing,int scale) {
        typeof(clsRCB_DesignerRender).GetMethod("Arrange_Section_Preview",StaticFlags).Invoke(null,new object[]{drawing,scale});
    }
    static void Capture(FrameworkElement element,string path) {
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth),(int)Math.Ceiling(element.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
        var visual=new System.Windows.Media.DrawingVisual();
        using(var context=visual.RenderOpen()) context.DrawRectangle(new System.Windows.Media.VisualBrush(element),null,new Rect(0,0,element.ActualWidth,element.ActualHeight));
        bitmap.Render(visual);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var stream=File.Create(path)) encoder.Save(stream);
    }
    static Data RawDesignerDrawing() {
        var module=typeof(clsRCB_DesignerRender).Assembly.GetType("kcs_rcb_core.molRender");
        var sections=(Data)module.GetField("Section_Data_Object",StaticFlags).GetValue(null);
        var drawing=clsRCB_DrawingXData.Copy_Drawing(sections);
        if(clsSYS_VAR.SYS_Config_Settings.Misc.InsertRebarJoinDetails) {
            var result=new clsSYS_VAR.cSTR_RCB_RenderResult {RenderedModel=clsSYS_VAR.SYS_ConfigBeam};
            foreach(var pair in new[]{new[]{"RenderedBars","List_Beam_Rebar_Rendered"},new[]{"BeamRegions","List_Region_Beam"},new[]{"SupportRegions","List_Region_Support"}}) {
                typeof(clsSYS_VAR.cSTR_RCB_RenderResult).GetProperty(pair[0]).SetValue(result,module.GetField(pair[1],StaticFlags).GetValue(null));
            }
            typeof(clsRCB_RebarJoin).GetMethod("Append_To_Sheet",StaticFlags).Invoke(null,new object[]{drawing,result,"D2N",clsSYS_VAR.SYS_Config_Settings});
        }
        return drawing;
    }
    static void SkipSizeSave(Window window) {
        var save=typeof(clsRCB_WindowSize).GetMethod("Attach_Ex_Save",StaticFlags);
        window.Closing-=(CancelEventHandler)Delegate.CreateDelegate(typeof(CancelEventHandler),save);
    }
    static void VerifyViewport(vRCB_BeamDesigner editor,string label) {
        var data=(Data)Field(editor,"_sectionDrawing");
        var control=(kcs_drawingvisual.ctrDrawingVisual)editor.FindName("sectionDrawingVisual");
        var viewport=control.SYS_Viewport;
        var bounds=clsRCB_FloorRenderer.Get_Preview_Bounds(data);
        var center=viewport.WorldToScreen(new Point((bounds.Left+bounds.Right)/2,(bounds.Top+bounds.Bottom)/2));
        Check(Near(center.X,viewport.ScreenWidth/2)&&Near(center.Y,viewport.ScreenHeight/2),label+": group centered in actual viewport");
        var left=viewport.WorldToScreen(new Point(bounds.Left,bounds.Bottom));
        var right=viewport.WorldToScreen(new Point(bounds.Right,bounds.Top));
        Check(left.X>=19.9&&left.Y>=19.9&&right.X<=viewport.ScreenWidth-19.9&&right.Y<=viewport.ScreenHeight-19.9,label+": all content fits viewport");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir,string configuration) {
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.KCS_Config_Default();
        string fixture=@"D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26";
        byte[] fileBefore=File.ReadAllBytes(fixture);
        Project project=null;var errors=new List<string>();
        Check(clsRCB_ProjectStore.Try_Load(fixture,ref project,ref errors),"load fixture: "+string.Join(" ",errors));
        var seed=project.Floors[0].Beams[0];
        string modelBefore=Json(seed.Model);
        var settings=project.RenderSettings;
        settings.Normalize();settings.Misc.InsertRebarJoinDetails=true;settings.ShowSectionPreview=true;
        clsSYS_VAR.SYS_Config_Settings=settings;
        var editor=new vRCB_BeamDesigner(seed,1,settings);
        SkipSizeSave(editor);editor.Show();Pump(editor);
        editor.WindowState=WindowState.Normal;editor.Width=1450;editor.Height=900;Pump(editor);
        ((RowDefinition)editor.FindName("sectionPreviewRow")).Height=new GridLength(320);Pump(editor);
        var current=(Data)Field(editor,"_sectionDrawing");
        Check(Groups(current).Count==3,"real Designer shows two cross sections and one joint");
        var raw=RawDesignerDrawing();
        var rawBefore=Json(raw);
        VerifyRow(current,"real Designer");
        VerifySize(raw,current,"real Designer");
        VerifyViewport(editor,"wide window");
        Call(editor,"FitSectionDrawing");
        ((kcs_drawingvisual.ctrDrawingVisual)editor.FindName("sectionDrawingVisual")).Draw(false);
        Capture((FrameworkElement)editor.FindName("sectionPreviewHost"),Path.Combine(dir,"mat-cat-joint-cach-deu.png"));
        Capture(editor,Path.Combine(dir,"designer-wide.png"));
        var copy=clsRCB_DrawingXData.Copy_Drawing(raw);
        Arrange(copy,25);VerifyRow(copy,"arranged copy");VerifySize(raw,copy,"arranged copy");
        var once=Json(copy);Arrange(copy,25);
        var beforeValues=Newtonsoft.Json.Linq.JToken.Parse(once).SelectTokens("$..*").OfType<Newtonsoft.Json.Linq.JValue>().ToList();
        var afterValues=Newtonsoft.Json.Linq.JToken.Parse(Json(copy)).SelectTokens("$..*").OfType<Newtonsoft.Json.Linq.JValue>().ToList();
        double maxDelta=0;
        bool equivalent=beforeValues.Count==afterValues.Count;
        for(int i=0;equivalent&&i<beforeValues.Count;i++) {
            if(beforeValues[i].Type==Newtonsoft.Json.Linq.JTokenType.Float||beforeValues[i].Type==Newtonsoft.Json.Linq.JTokenType.Integer) {
                var delta=Math.Abs(Convert.ToDouble(beforeValues[i].Value)-Convert.ToDouble(afterValues[i].Value));
                maxDelta=Math.Max(maxDelta,delta);
                equivalent=delta<0.001;
            } else equivalent=Newtonsoft.Json.Linq.JToken.DeepEquals(beforeValues[i],afterValues[i]);
        }
        Check(equivalent,"repeat arranging stable; maximum numeric delta="+maxDelta);
        Check(rawBefore==Json(raw),"raw rendering unchanged");
        var one=clsRCB_DrawingXData.Copy_Drawing(Groups(raw)[0].Value);
        var oneBefore=clsRCB_DrawingXData.Copy_Drawing(one);
        Arrange(one,25);VerifyRow(one,"single section");VerifySize(oneBefore,one,"single section");
        var separate=new Data();foreach(var g in Groups(raw).Where(g=>g.Key.StartsWith("RCB_SECTION_"))) separate.AddRange(g.Value);
        var sections=clsRCB_DrawingXData.Copy_Drawing(separate);
        Arrange(sections,25);VerifyRow(sections,"joint hidden");VerifySize(separate,sections,"joint hidden");
        var modelSnapshot=Json(((clsSYS_VAR.cSTR_Beam)Field(editor,"_editingBeam")).Model);
        editor.Width=950;editor.Height=720;Pump(editor);
        VerifyRow((Data)Field(editor,"_sectionDrawing"),"narrow window");
        VerifyViewport(editor,"narrow window");
        Capture((FrameworkElement)editor.FindName("sectionPreviewHost"),Path.Combine(dir,"mat-cat-joint-narrow.png"));
        Check(modelSnapshot==Json(((clsSYS_VAR.cSTR_Beam)Field(editor,"_editingBeam")).Model),"window resize preserves beam model and joins");
        editor.Close();
        Check(modelBefore==Json(seed.Model),"source beam and saved joins unchanged");
        Check(fileBefore.SequenceEqual(File.ReadAllBytes(fixture)),"saved project bytes unchanged");
        Console.WriteLine("TOTAL PASSED="+checks);
        app.Shutdown();
    }
}