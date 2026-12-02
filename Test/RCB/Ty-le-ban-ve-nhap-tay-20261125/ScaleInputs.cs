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
using kcs_rcb_core;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;
using Settings = kcs_rcb_core.clsRCB_SplitData.SplitSettings;

internal static class ScaleInputs {
    static int checks;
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
        var name="RCBScaleTest"+Guid.NewGuid().ToString("N");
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
    static void Assert(bool ok, string message) { if(!ok) throw new Exception(message); checks++; }
    static void Pump() {Dispatcher.CurrentDispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);}
    static T Get<T>(FrameworkElement root,string name) where T:FrameworkElement {return (T)root.FindName(name);}
    static TextBox Editor(ComboBox box) {
        box.ApplyTemplate(); Pump();
        var tb=(TextBox)box.Template.FindName("PART_EditableTextBox",box);
        Assert(box.IsEditable && tb!=null && tb.Visibility==Visibility.Visible,"Missing editable part");
        return tb;
    }
    static void TypeValue(ComboBox box,string value) {
        var tb=Editor(box); tb.SelectAll(); tb.SelectedText=value;
        Pump();
        Assert(tb.Text==value && box.Text==value,"After input '"+value+"' text is '"+tb.Text+"', Combo.Text='"+box.Text+"'");
    }
    static void Press(ComboBox box,Key key) {
        var tb=Editor(box);
        var args=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(tb),Environment.TickCount,key) {RoutedEvent=Keyboard.PreviewKeyDownEvent};
        tb.RaiseEvent(args);
        if(!args.Handled) {args.RoutedEvent=Keyboard.KeyDownEvent;tb.RaiseEvent(args);} Pump();
    }
    static void Pick(ComboBox box,int value) {
        box.IsDropDownOpen=true; box.UpdateLayout(); Pump();
        var data=box.Items.Cast<KeyValuePair<int,string>>().Single(it=>it.Key==value);
        var item=(ComboBoxItem)box.ItemContainerGenerator.ContainerFromItem(data);
        if(item==null) throw new Exception("Preset item unavailable: "+value);
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
        Pump();
        Assert(!box.IsDropDownOpen && box.Text=="1:"+value,"Click on preset 1:"+value+" left text '"+box.Text+"', selected="+box.SelectedValue);
    }
    static void Click(FrameworkElement view,string name) {
        Get<Button>(view,name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Pump();
    }
    static void Modal(vRCB_SplitSettings form,Action<vRCB_SplitSettings> run,bool accepted) {
        form.ShowActivated=false; form.ShowInTaskbar=false; form.Opacity=0; form.WindowStartupLocation=WindowStartupLocation.Manual;
        form.Left=-25000; form.Top=-25000;
        var methods=typeof(clsRCB_WindowSize);
        var st=BindingFlags.Static|BindingFlags.NonPublic;
        form.SourceInitialized-=(EventHandler)Delegate.CreateDelegate(typeof(EventHandler),methods.GetMethod("Attach_Ex_Restore",st));
        form.Closing-=(CancelEventHandler)Delegate.CreateDelegate(typeof(CancelEventHandler),methods.GetMethod("Attach_Ex_Save",st));
        Exception error=null;
        form.ContentRendered+=(s,e)=> form.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
            try {run(form);} catch(Exception ex) {error=ex;} finally {if(form.IsVisible) form.Close();}
        }));
        var answer=form.ShowDialog();
        if (error!=null) throw error;
        Assert(answer==accepted,"Expected modal result "+accepted+" actual "+answer);
    }
    static string Effective(cSTR_RCB_TitleBlockData title,int scale) {
        return String.Format(CultureInfo.CurrentCulture,"Vùng vẽ: {0:0.##} × {1:0.##} mm",
             title.Config.drawing_space.Get_Dx()*scale*title.Config.scale_for_plan,title.Config.drawing_space.Get_Dy()*scale*title.Config.scale_for_plan);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string dir,string fixture) {
        var app=new System.Windows.Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        kcs_common.clsKCS_Config.File_Load_KCS_Config();
        var config=new kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings(); config.Set_Default();
        kcs_rcb_core.clsSYS_VAR.SYS_Config_Settings=config;
        var errors=new List<string>(); Project project=null;
        Assert(kcs_rcb_app.clsRCB_Project.Try_Load(fixture,ref project,ref errors),"Valid source fixture: "+String.Join(" ",errors));
        var original=project.TitleBlock;
        var oldScale=original.FrameScale;
        var displayScale=oldScale>0?oldScale:25;
        var settings=project.RenderSettings.SplitDrawing;
        cSTR_RCB_TitleBlockData applied=null; int calls=0;
        var edit=new ucRCB_TitleBlockEditor(original,null,null,t=>{applied=t;calls++;return true;},25);
        var combo=Get<ComboBox>(edit,"cbbFrameScale");
        Assert(Editor(combo).Text=="1:"+displayScale,"Initial editor text: "+combo.Text+" / "+Editor(combo).Text+" expected "+displayScale+" (stored "+oldScale+")");
        Assert(combo.Items.Count>=10, "Standard rates no longer available");
        foreach(var invalid in new[]{"","0","-3","2.5","1:0","abc","2147483648","2:37"}) {
            TypeValue(combo,invalid); Click(edit,"btnApply");
            Assert(calls==0 && Get<TextBlock>(edit,"lblStatus").Text.Contains("số nguyên"),"Accepted or failed to flag invalid: "+invalid);
        }
        TypeValue(combo,"37");
        Click(edit,"btnApply");
        Assert(calls==1 && applied.FrameScale==37 && original.FrameScale==oldScale,"Direct 37 or draft isolation failed");
        Console.WriteLine("Title editor: positive custom denominator, invalid values and draft isolation passed");
        var fresh=new ucRCB_TitleBlockEditor(applied,null,null,t=>{calls++;return true;},25);
        var freshBox=Get<ComboBox>(fresh,"cbbFrameScale");
        Assert(Editor(freshBox).Text=="1:37" && (int)freshBox.SelectedValue==37,"Custom value not restored");
        TypeValue(freshBox,"43"); Click(fresh,"btnCancel");
        Assert(calls==1 && applied.FrameScale==37,"Cancel changed scale");
        var split=new vRCB_SplitSettings(settings,25,applied);
        Modal(split,v=>{
            var cb=Get<ComboBox>(v,"cbbFrameScale"); var label=Get<TextBlock>(v,"lblEffectiveSpace");
            Assert(Editor(cb).Text=="1:37","Shared value not restored in split form: "+cb.Text);
            TypeValue(cb,"1:43");
            Assert(label.Text==Effective(applied,43),"No live dimensions on input: "+label.Text+" expected "+Effective(applied,43));
            Press(cb,Key.Enter);
            Assert(cb.Text=="1:43" && label.Text==Effective(applied,43),"Enter discarded custom value "+cb.Text);
            Pick(cb,75);
            Assert(label.Text==Effective(applied,75),"Preset did not update "+cb.Text+" / "+label.Text);
            TypeValue(cb,"42");
            Pick(cb,75);
            Assert(label.Text==Effective(applied,75),"Reselecting preset ignored after typing: "+cb.Text+" / "+label.Text);
            TypeValue(cb,"46");
            Get<Button>(v,"btnSave").Focus(); Pump();
            Assert(cb.Text=="46" && label.Text==Effective(applied,46),"Moving focus discarded typed scale");
            
            TypeValue(cb,"38");
            Click(v,"btnSave");
        },true);
        Assert(split.Result.Scale==38 && split.ResultTitleBlock.FrameScale==38 && applied.FrameScale==37,"Split custom result or draft isolation");
        var cancelled=new vRCB_SplitSettings(settings,25,split.ResultTitleBlock);
        Modal(cancelled,v=>{
            var cb=Get<ComboBox>(v,"cbbFrameScale");
            TypeValue(cb,"0"); Click(v,"btnSave");
            Assert(v.Result==null && v.IsVisible,"Invalid input used previous selection");
            TypeValue(cb,"48"); Click(v,"btnCancel");
        },false);
        Assert(split.ResultTitleBlock.FrameScale==38 && cancelled.ResultTitleBlock==null,"Split Cancel mutated model");
        var manual=new vRCB_SplitSettings(settings,25,null);
        Modal(manual,v=>{
            var tb=Get<TextBox>(v,"txtB"); var th=Get<TextBox>(v,"txtH");
            var beforeB=tb.Text;var beforeH=th.Text;
            TypeValue(Get<ComboBox>(v,"cbbFrameScale"),"41");
            Assert(tb.Text==beforeB && th.Text==beforeH,"Manual dimensions changed while entering scale");
            Click(v,"btnSave");
        },true);
        Assert(manual.Result.Scale==41 && manual.Result.B==settings.B && manual.Result.H==settings.H && manual.ResultTitleBlock==null,"Manual B/H settings changed");
        project.TitleBlock=split.ResultTitleBlock;
        var file=Path.Combine(dir,"Khung-1-38.rcb26");
        Assert(kcs_rcb_app.clsRCB_Project.Try_Save(project,file,ref errors,null,null,!File.Exists(file)),"Save RCB: "+String.Join(" ",errors));
        Project read=null;Assert(kcs_rcb_app.clsRCB_Project.Try_Load(file,ref read,ref errors),"Reopen RCB: "+String.Join(" ",errors));
        var reopened=new ucRCB_TitleBlockEditor(read.TitleBlock,null,null,null,25);
        Assert(Editor(Get<ComboBox>(reopened,"cbbFrameScale")).Text=="1:38","Persisted scale missing after save/reopen");
        Console.WriteLine("Split form: custom 1:43, preset 1:75, direct save 1:38, live B/H, cancellation and manual B/H passed");
        Console.WriteLine("Reopened saved .rcb26 with 1:38. Checks="+checks);
        app.Shutdown();
    }
}