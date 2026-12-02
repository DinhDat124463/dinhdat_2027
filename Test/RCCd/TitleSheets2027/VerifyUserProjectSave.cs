using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading;using System.Threading.Tasks;using System.Windows;using System.Windows.Input;using System.Windows.Threading;using Newtonsoft.Json.Linq;using kcs_rccd_app;using kcs_rccd_core;
class VerifyUserProjectSave{
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;static int checks;
 static object Field(object o,string n){return o.GetType().GetField(n,Flags).GetValue(o);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,Flags).Invoke(o,a);}
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);checks++;Console.WriteLine("PASS "+s);}
 static T Wait<T>(Task<T> task){var f=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};var limit=DateTime.UtcNow.AddSeconds(30);timer.Tick+=(s,e)=>{if(task.IsCompleted||DateTime.UtcNow>limit)f.Continue=false;};timer.Start();if(!task.IsCompleted)Dispatcher.PushFrame(f);timer.Stop();if(!task.IsCompleted)throw new Exception("Timeout");return task.GetAwaiter().GetResult();}
 [STAThread]static int Main(string[] a){try{Run(a[0]);Console.WriteLine("CHECKS "+checks);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
 static void Run(string root){
 new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
 string original=@"D:\ZaloDownload\Dự án mới.rccd26",copy=Path.Combine(root,"UserProjectSave-"+Guid.NewGuid().ToString("N")+".rccd26");
 string originalJson=File.ReadAllText(original);File.WriteAllText(copy,originalJson);Console.WriteLine("TEST COPY "+copy);
 var ui=new MainWindow();Check((bool)Call(ui,"Open_Project_Ex_Load",copy),"Open exact user-file copy");Check(Field(ui,"project_title")==null,"Original file has no persisted title block");
 var fixture=JObject.Parse(File.ReadAllText(Path.Combine(root,"Columns.rccd26")))["title_block"].ToObject<kcs_rcb_core.cSTR_RCB_TitleBlockData>();
 fixture.DrawingName="KIỂM TRA LƯU KHUNG TÊN";fixture.DrawingNumberPrefix="SAVE-";fixture.DrawingStartNumber=7;fixture.DrawPlotterDiagonal=true;
 Check(Wait((Task<bool>)Call(ui,"Apply_Title_Block",fixture)),"Apply title to legacy user project");
 var expected=JToken.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(Field(ui,"project_title")));
 Check(ApplicationCommands.Save.CanExecute(null,ui),"Real WPF Save command enabled");
 ApplicationCommands.Save.Execute(null,ui);
 Check(!(bool)Field(ui,"is_saving_project"),"Real Save command completes");
 var saved=JObject.Parse(File.ReadAllText(copy));Check(saved["title_block"]!=null && saved["title_block"].Type==JTokenType.Object,"Save command writes title_block into the same project");
 Check(JToken.DeepEquals(expected,saved["title_block"]),"Every title setting and embedded source persists");
 var reopened=new MainWindow();Check((bool)Call(reopened,"Open_Project_Ex_Load",copy),"Fresh MainWindow opens saved user-file copy");
 Check(JToken.DeepEquals(expected,JToken.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(Field(reopened,"project_title")))),"Fresh window restores all title data");
 Call(reopened,"Edit_Title_Block",null,null);
 var editor=((System.Windows.Controls.ContentControl)reopened.FindName("titleEditorHost")).Content as ucRccdTitleBlockEditor;
 Check(editor!=null && ((System.Windows.Controls.TextBox)editor.FindName("txtDrawingName")).Text==fixture.DrawingName,"Reopened title editor shows persisted name");
 Check(((System.Windows.Controls.CheckBox)editor.FindName("chkDrawPlotterDiagonal")).IsChecked==true,"Reopened title editor restores print-region line setting");
 Check(File.ReadAllText(original)==originalJson,"Original user file remains unchanged");
 }
}

