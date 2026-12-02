using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RCB_2026;
using kcs_rcb_core;
using Kcs = kcs_common.clsSYS_TYPE;
using Dwg = kcs_drawingvisual.clsSYS_TYPE;
using DrawData = kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData;

public static class TitleBlockUITests {
    static string root, product;
    static int checks;
    static List<string> log = new List<string>();
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    [STAThread] public static int Main(string[] args) {
        root = args[0]; product = args[1];
        AppDomain.CurrentDomain.AssemblyResolve += (s,e) => {
            string file = Path.Combine(product, new AssemblyName(e.Name).Name + ".dll");
            if (!File.Exists(file)) file = Path.ChangeExtension(file, ".exe");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        try { Run(); File.WriteAllLines(Path.Combine(root,"results.txt"), log.Concat(new[]{"PASS " + checks + " checks"})); return 0; }
        catch(Exception ex) { while(ex is TargetInvocationException && ex.InnerException != null)ex=ex.InnerException; log.Add("FAIL " + ex); File.WriteAllLines(Path.Combine(root,"results.txt"),log); return 1; }
    }
    static void Run() {
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var errors = new List<string>();
        var original = molFunc_RCB_TitleBlock.Build_Title_Block(Fixture(false), Kcs.ENUM_PageSize.A3, errors);
        Check(original!=null, "fixture recognized: " + string.Join(";",errors));
        original.SourceName = "UITest_TitleBlock_A3.dwg";
        original.UseDrawingTags = false;
        string before = Json(original);
        bool applied=false,cancelled=false;
        var ui = new ucRCB_TitleBlockEditor(original, null, null, data => {applied=true; return true;});
        ui.Cancelled += (s,e) => cancelled=true;
        Layout(ui,1400,900);
        Check(F<FrameworkElement>(ui,"pnlRegionTools").IsEnabled,"region tools enabled on existing data");
        Check(Math.Abs(F<FrameworkElement>(ui,"scrFunctions").ActualWidth-312)<2,"left column fits 340px structure");
        Check(F<FrameworkElement>(ui,"preview").ActualWidth>900,"preview uses remaining right column");
        Render(ui,"control-initial.png",1400,900);
        Call(ui,"Pick_Region","tbv_space","Tên bản vẽ");
        Call(ui,"preview_Mouse_Picked",P(280,45));
        Check(Draft(ui).Config.tbv_space.Get_Dx()>0,"closed-cell name region selected");
        F<RadioButton>(ui,"rdbPickRec").IsChecked=true;
        Call(ui,"Pick_Region","sbv_space","Số bản vẽ");
        Call(ui,"preview_Mouse_Picked",P(330,10)); Call(ui,"preview_Mouse_Picked",P(410,30));
        Check(Math.Abs(Draft(ui).Config.sbv_space.Get_Dx()-80)<0.001m,"REC width uses WCS points");
        F<RadioButton>(ui,"rdbPickPolygon").IsChecked=true;
        Call(ui,"Pick_Region","drawing_space","không gian vẽ");
        foreach(var p in new[]{P(10,67),P(10,287),P(410,287),P(410,67)})Call(ui,"preview_Mouse_Picked",p);
        Check((bool)Call(ui,"Complete_Region_Pick"),"polygon completed");
        Check(Draft(ui).DrawingSpaceContour.Count==4,"polygon contour retained");
        string picked=Json(Draft(ui));
        Call(ui,"Pick_Region","drawing_space","không gian vẽ"); Call(ui,"preview_Mouse_Picked",P(15,70));
        Call(ui,"Cancel_Region_Pick");
        Check(Json(Draft(ui))==picked,"cancel partial pick retains accepted draft regions");
        Check(Json(original)==before,"draft edits do not mutate source model");
        Render(ui,"control-regions.png",1400,900);
        Call(ui,"btnCancel_Click",null,new RoutedEventArgs());
        Check(cancelled && !applied,"cancel does not commit");

        Func<Task<ValueTuple<DrawData,string>>> noSource=()=>Task.FromResult(new ValueTuple<DrawData,string>(null,null));
        ((Task)Call(ui,"Read_Source",noSource,"reading","DWG")).GetAwaiter().GetResult();
        Check(Json(Draft(ui))==picked && !ui.IsBusy,"source cancel retains draft and resets busy");
        Func<Task<ValueTuple<DrawData,string>>> badSource=()=>Task.FromResult(new ValueTuple<DrawData,string>(new DrawData{new Dwg.cSTR_DrawingLine{start_point=P(0,0),end_point=P(100,0)}},"bad.dwg"));
        ((Task)Call(ui,"Read_Source",badSource,"reading","DWG")).GetAwaiter().GetResult();
        Check(Json(Draft(ui))==picked && !ui.IsBusy,"invalid source retains draft");
        Func<Task<ValueTuple<DrawData,string>>> failed=()=>Task.FromException<ValueTuple<DrawData,string>>(new IOException("injected read failure"));
        ((Task)Call(ui,"Read_Source",failed,"reading","DWG")).GetAwaiter().GetResult();
        Check(Json(Draft(ui))==picked && !ui.IsBusy,"source exception retains draft");
        var deferred = new TaskCompletionSource<ValueTuple<DrawData,string>>();
        Func<Task<ValueTuple<DrawData,string>>> pending=()=>deferred.Task;
        var task=(Task)Call(ui,"Read_Source",pending,"reading","DWG");
        Check(ui.IsBusy && !F<Button>(ui,"btnApply").IsEnabled,"async source marks busy and disables commit");
        deferred.SetResult(new ValueTuple<DrawData,string>(null,null)); PumpUntil(task);
        Check(!ui.IsBusy,"async source completion releases busy");

        Func<Task<ValueTuple<DrawData,string>>> tagged=()=>Task.FromResult(new ValueTuple<DrawData,string>(Fixture(true),"attributes.dwg"));
        ((Task)Call(ui,"Read_Source",tagged,"reading","DWG")).GetAwaiter().GetResult();
        Check(Draft(ui).SourceName=="attributes.dwg","source name accepted with new model only");
        Check(F<CheckBox>(ui,"chkUseDrawingTags").Visibility==Visibility.Visible,"ATT offered only for tagged source");
        Check(F<StackPanel>(ui,"pnlPlainTitleFields").Visibility==Visibility.Visible,"new source starts with manual-region mode");
        F<CheckBox>(ui,"chkUseDrawingTags").IsChecked=true;
        Check(F<StackPanel>(ui,"pnlPlainTitleFields").Visibility==Visibility.Collapsed && F<StackPanel>(ui,"pnlAttributeTitleFields").Visibility==Visibility.Visible,"ATT and manual panels mutually exclusive");
        F<ComboBox>(ui,"cbbDrawingNameTag").SelectedItem="DRAWING_NAME";
        F<ComboBox>(ui,"cbbDrawingNumberTag").SelectedItem="DRAWING_NUMBER";
        Check(Draft(ui).DrawingNameTag=="DRAWING_NAME" && Draft(ui).DrawingNumberTag=="DRAWING_NUMBER","ATT picks persist in draft");
        F<ComboBox>(ui,"cbbDrawingNumberTag").SelectedItem="DRAWING_NAME";
        Check(Draft(ui).DrawingNumberTag=="DRAWING_NUMBER","duplicate ATT rejected without losing prior choice");
        Render(ui,"control-attributes.png",1400,900);
        bool eventBusy=true;
        ui.Applied+=(s,e)=>eventBusy=ui.IsBusy;
        Call(ui,"btnApply_Click",null,new RoutedEventArgs());
        Check(applied && !eventBusy,"validated apply commits and raises event after busy released");
        Check(Json(original)==before,"successful replacement still leaves caller original immutable");

        var rejected = new ucRCB_TitleBlockEditor(original,null,null,d=>false);
        bool rejectedClosed=false; rejected.Applied+=(s,e)=>rejectedClosed=true;
        Call(rejected,"btnApply_Click",null,new RoutedEventArgs());
        Check(!rejectedClosed && !rejected.IsBusy && Draft(rejected)!=null,"failed host apply retains open draft");
        TestMain(original);
        log.Add("Native DWG/KSD execution not exercised by this WPF harness; adapters have separate validation.");
    }
    static void TestMain(cSTR_RCB_TitleBlockData original) {
        var main=new MainWindow();
        S(main,"_selectionFile",Path.Combine(root,"ProjectSelection.test.json"));
        var project=new kcs_rcb_core.clsSYS_VAR.cSTR_Project{TitleBlock=original};
        S(main,"_project",project);
        Call(main,"Update_Project_Surface");
        object cache=F<object>(main,"_previewCache"), drawing=F<object>(main,"_drawing");
        var disabled=F<Button>(main,"btnUpdateCadBeams"); disabled.IsEnabled=false;
        bool oldMenu=F<MenuItem>(main,"menuFile").IsEnabled;
        var grid=(FrameworkElement)main.Content;
        Layout(grid,1500,940);
        Call(main,"btnTitleBlock_Click",null,new RoutedEventArgs());
        var editor=F<ucRCB_TitleBlockEditor>(main,"_titleBlockEditor");
        Check(editor!=null,"Main embeds titleblock editor");
        Check(F<FrameworkElement>(main,"grdBeamSidebar").Visibility==Visibility.Collapsed && F<FrameworkElement>(main,"borPreview").Visibility==Visibility.Collapsed,"Main replaces beam list and preview");
        var host=F<ContentControl>(main,"titleBlockHost");
        Check(Grid.GetColumn(host)==1 && Grid.GetColumnSpan(host)==3,"host spans beam list, splitter and preview columns");
        Check(!F<MenuItem>(main,"menuFile").IsEnabled,"project mutations locked during editing");
        var pickButtons = new[]{F<RadioButton>(editor,"rdbPickCell"),F<RadioButton>(editor,"rdbPickRec"),F<RadioButton>(editor,"rdbPickPolygon")};
        var normalStyles=pickButtons.Select(r=>r.Style).ToArray();
        try {
            foreach(var radio in pickButtons)radio.Style=(Style)editor.FindResource("KCS_RadioButton_ButtonStyle");
            Layout(grid,1500,940);
            log.Add("OLD_STYLE_MAIN_PARENT: succeeded");
        } catch(Exception ex) {
            log.Add("OLD_STYLE_MAIN_PARENT: "+ex.Message);
            if(ex.InnerException!=null)log.Add("OLD_STYLE_MAIN_PARENT_INNER: "+ex.InnerException.Message);
        } finally {
            for(int i=0;i<pickButtons.Length;i++)pickButtons[i].Style=normalStyles[i];
        }
        Layout(grid,1500,940); Call(editor,"Refresh_Editor",true,null); Render(grid,"main-embedded.png",1500,940);
        Call(editor,"btnCancel_Click",null,new RoutedEventArgs());
        Check(F<ucRCB_TitleBlockEditor>(main,"_titleBlockEditor")==null && host.Visibility==Visibility.Collapsed,"Main removes editor on cancel");
        Check(F<FrameworkElement>(main,"grdBeamSidebar").Visibility==Visibility.Visible && F<FrameworkElement>(main,"borPreview").Visibility==Visibility.Visible,"Main restores beam list and preview");
        Check(F<MenuItem>(main,"menuFile").IsEnabled==oldMenu && !disabled.IsEnabled,"original enabled/disabled commands restored");
        Check(object.ReferenceEquals(cache,F<object>(main,"_previewCache")) && object.ReferenceEquals(drawing,F<object>(main,"_drawing")),"beam preview/cache identity retained");
        Check(object.ReferenceEquals(project.TitleBlock,original),"cancel leaves accepted project titleblock intact");
        Call(main,"btnTitleBlock_Click",null,new RoutedEventArgs());
        editor=F<ucRCB_TitleBlockEditor>(main,"_titleBlockEditor");
        Call(editor,"btnApply_Click",null,new RoutedEventArgs());
        F<DispatcherTimer>(main,"_selectionSaveTimer").Stop();
        Check(F<ucRCB_TitleBlockEditor>(main,"_titleBlockEditor")==null,"Main closes editor on complete");
        Check(!object.ReferenceEquals(project.TitleBlock,original) && Json(project.TitleBlock)==Json(original),"Main commits a copy on complete");
        Check(F<bool>(main,"_projectHasUnsavedChanges"),"Main marks project dirty for ordinary Save");
        Check(!main.IsVisible,"Main was never shown or activated");
    }
    static DrawData Fixture(bool tags) {
        var data=new DrawData(); Rect(data,0,0,420,297); Rect(data,10,67,410,287); Rect(data,240,30,410,60); Rect(data,330,10,410,30);
        if(tags) { var at=new kcs_common.clsKCS_DATA_Tag_v3.KCS_DATA_Tag_Object(); at.Add("DRAWING_NAME","Tên");at.Add("DRAWING_NUMBER","01");data.Add(new Dwg.cSTR_DrawingBlock{block_name="TITLE",insertPoint=P(0,0),attribute=at}); }
        return data;
    }
    static void Rect(DrawData d,decimal x1,decimal y1,decimal x2,decimal y2) {
        var ps=new[]{P(x1,y1),P(x1,y2),P(x2,y2),P(x2,y1)};
        for(int i=0;i<4;i++)d.Add(new Dwg.cSTR_DrawingLine{start_point=ps[i],end_point=ps[(i+1)%4],stroke_color=Kcs.ENUM_Color.White});
    }
    static Kcs.cSTR_Point P(decimal x,decimal y){return new Kcs.cSTR_Point(x,y);}
    static cSTR_RCB_TitleBlockData Draft(object o){return F<cSTR_RCB_TitleBlockData>(o,"titleBlock");}
    static string Json(object o){return Newtonsoft.Json.JsonConvert.SerializeObject(o);}
    static T F<T>(object o,string n){var field=o.GetType().GetField(n,flags);if(field!=null)return (T)field.GetValue(o);var property=o.GetType().GetProperty(n,flags);if(property!=null)return (T)property.GetValue(o);var element=o as FrameworkElement;if(element!=null)return (T)element.FindName(n);throw new Exception("Missing member "+n);}
    static void S(object o,string n,object v){o.GetType().GetField(n,flags).SetValue(o,v);}
    static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,flags).Invoke(o,args);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;log.Add("PASS "+message);}
    static void Layout(FrameworkElement e,int w,int h){e.Measure(new Size(w,h));e.Arrange(new Rect(0,0,w,h));e.UpdateLayout();}
    static void Render(FrameworkElement e,string name,int w,int h){Layout(e,w,h);if(e is ucRCB_TitleBlockEditor)Call(e,"Refresh_Editor",true,null);var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bitmap.Render(e);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(Path.Combine(root,name)))png.Save(stream);}
    static void PumpUntil(Task task){while(!task.IsCompleted){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);}task.GetAwaiter().GetResult();}
}




