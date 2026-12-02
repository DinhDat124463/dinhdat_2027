using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using kcs_rccd_app;
using kcs_rccd_core;
using kcs_drawingvisual;
using Application=System.Windows.Application;
using Story=kcs_common.clsSYS_TYPE.cSTR_Story_byLevel;
public static class BatchAddCheck {
 static BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static int checks;
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,F).GetValue(o);}
 static void Set(object o,string n,object v){o.GetType().GetField(n,F).SetValue(o,v);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,F).Invoke(o,a);}
 static void Check(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static string Json(object o){return JsonConvert.SerializeObject(o);}
 static T Copy<T>(T o){return JsonConvert.DeserializeObject<T>(Json(o));}
 static Point Center(Rect r){return new Point(r.X+r.Width/2,r.Y+r.Height/2);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static void Remove(cRccdColumnData c,int s){c.sections.RemoveAll(x=>x.level_id==s);c.reinforcement.RemoveAll(x=>x.level_id==s);c.section_types_by_level.Remove(s);}
 static void VerifyCore(List<cRccdColumnData> all,List<Story> stories){
  var service=new clsRccdColumnService();var input=Copy(all);var targets=new List<Tuple<int,int>>();
  foreach(var col in input){foreach(int i in new[]{0,1,3}){Remove(col,stories[i].id);targets.Add(Tuple.Create(col.id,stories[i].id));}col.top_offset_mm=1000;}
  string before=Json(input);List<cRccdColumnData> result=null;
  Check(service.Create_Segments(input,stories,targets,ref result),String.Join(";",service.msg_error));Check(Json(input)==before,"Batch modified source data");
  foreach(var target in targets){
   cRccdColumnData expected=null;Check(service.Create_Segment(target.Item1,target.Item2,input,stories,ref expected),"Individual expected failed");var col=result.Single(c=>c.id==target.Item1);
   Check(Json(col.sections.Single(s=>s.level_id==target.Item2))==Json(expected.sections.Single(s=>s.level_id==target.Item2)),"Section/source mismatch");
   Check(Json(col.reinforcement.Single(s=>s.level_id==target.Item2))==Json(expected.reinforcement.Single(s=>s.level_id==target.Item2)),"Steel/source mismatch");
   Check(col.top_offset_mm==1000,"Offset lost");
  }
  List<cRccdColumnData> reversed=null;Check(service.Create_Segments(input,stories,targets.AsEnumerable().Reverse(),ref reversed),"Reverse rejected");
  foreach(var col in result)foreach(var r in col.reinforcement)Check(Json(r)==Json(reversed.Single(c=>c.id==col.id).reinforcement.Single(x=>x.level_id==r.level_id)),"Order-dependent steel");
  result[0].reinforcement[0].stirrup_diameter=12;result[0].sections[0].section.cx+=10;Check(Json(input)==before,"Aliasing input");
  var bad=targets.Concat(new[]{Tuple.Create(-1,stories[0].id)}).ToList();Check(!service.Create_Segments(input,stories,bad,ref result)&&result==null,"Partial result after invalid target");Check(Json(input)==before,"Failure changed data");
  Check(!service.Create_Segments(input,stories,new[]{Tuple.Create(input[0].id,stories[2].id)},ref result)&&result==null,"Existing segment overwritten");
  Check(service.Create_Segments(input,stories,new[]{targets[0],targets[0]},ref result)&&result[0].sections.Count==2,"Duplicate target handled twice");
  Check(!service.Create_Segments(input,stories,new Tuple<int,int>[0],ref result),"Empty batch allowed");Check(!service.Create_Segments(input,stories,new Tuple<int,int>[]{null},ref result),"Null target allowed");
  var mixed=Copy(all);var original=mixed[0];var donor=mixed[1];original.sections.Clear();original.reinforcement.Clear();original.section_types_by_level.Clear();
  original.sections.Add(Copy(donor.sections.Single(s=>s.level_id==stories[2].id)));original.reinforcement.Add(Copy(donor.reinforcement.Single(r=>r.level_id==stories[2].id)));original.section_types_by_level[stories[2].id]=donor.section_type;
  Check(service.Create_Segments(mixed,stories,new[]{Tuple.Create(original.id,stories[0].id),Tuple.Create(original.id,stories[1].id)},ref result),String.Join(";",service.msg_error));
  Check(result[0].Resolve_Section_Type(stories[0].id)==donor.section_type&&result[0].Resolve_Section_Type(stories[1].id)==donor.section_type,"Mixed type not inherited");
  original.reinforcement.Clear();Check(service.Create_Segments(mixed,stories,new[]{Tuple.Create(original.id,stories[0].id)},ref result)&&result[0].reinforcement.Count==0,"Invented donor steel");
 }
 static HashSet<Tuple<int,int>> Empty(MainWindow w){return Get<HashSet<Tuple<int,int>>>(w,"preview_empty_segment_targets");}
 static void Sweep(MainWindow w,Rect area,bool additive){
  Set(w,"batch_drag_original",new HashSet<Tuple<int,int>>(Get<HashSet<Tuple<int,int>>>(w,"preview_batch_targets")));
  Set(w,"batch_drag_empty_original",new HashSet<Tuple<int,int>>(Empty(w)));Set(w,"batch_drag_top_offsets",false);Set(w,"batch_drag_additive",additive);
  Set(w,"batch_drag_start",area.TopLeft);Set(w,"batch_drag_pending",true);
  Check((bool)Call(w,"Select_Batch_Ex_Mouse_Move",area.BottomRight,MouseButtonState.Pressed),"Sweep move ignored");
  var e=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=Mouse.MouseUpEvent};Check((bool)Call(w,"Select_Batch_Ex_Mouse_Up",e)&&e.Handled,"Sweep release ignored");
 }
 static Rect Bounds(MainWindow w,cRccdColumnData c,Story s){return (Rect)Call(w,"Add_Batch_Segments_Ex_Empty_Bounds",c,s);}
 static void SetColumns(MainWindow w,List<cRccdColumnData> source){
  Set(w,"is_restoring_column_history",true);var list=Get<ObservableCollection<cRccdColumnData>>(w,"project_columns");list.Clear();foreach(var col in Copy(source))list.Add(col);Set(w,"is_restoring_column_history",false);Call(w,"Clear_Preview_Selection");Call(w,"Sync_Batch_Selection");Call(w,"Draw_Preview");Call(w,"Clear_Column_History");
 }
 static void Render(MainWindow w,string path){w.UpdateLayout();var root=(FrameworkElement)w.Content;var bmp=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);}
 static void Fallback(MainWindow w,bool cancelSecond){
  Exception failure=null;int dialogs=0;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};var seen=new HashSet<Window>();
  timer.Tick+=delegate{var d=Application.Current.Windows.OfType<vBatchColumnSections>().FirstOrDefault(x=>!seen.Contains(x));if(d==null)return;seen.Add(d);dialogs++;
   try{Check(d.Title=="Thêm đoạn cột","Wrong fallback title");Check(Get<List<Tuple<int,int>>>(d,"selected_targets").Count==2,"Fallback not grouped by column");
    if(cancelSecond&&dialogs==2){Call(d,"Close_Click",null,null);return;}
    ((RadioButton)d.FindName("radCircle")).IsChecked=true;((TextBox)d.FindName("txtWidth")).Text="700";Call(d,"Complete_Click",null,null);
   }catch(Exception ex){failure=ex;d.Close();}
  };
  timer.Start();try{Call(w,"Add_Batch_Segments");}finally{timer.Stop();}if(failure!=null)throw failure;Check(dialogs==2,"Expected two empty-column editors");
 }
 public static void Run(string output){
  Application.ResourceAssembly=typeof(MainWindow).Assembly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var w=new MainWindow{Width=1800,Height=1000,WindowState=WindowState.Normal,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false,WindowStartupLocation=WindowStartupLocation.Manual};
  try{w.Show();Pump();var cols=Get<ObservableCollection<cRccdColumnData>>(w,"project_columns");var stories=Get<List<Story>>(w,"project_stories");var original=Copy(cols.ToList());Check(cols.Count==4&&stories.Count==4,"Default fixture changed");VerifyCore(original,stories);
   var missing=Copy(original);foreach(var c in missing)Remove(c,stories[3].id);Remove(missing[0],stories[2].id);SetColumns(w,missing);
   var area=Bounds(w,cols[0],stories[3]);area.Union(Bounds(w,cols[3],stories[3]));area.Inflate(-4,-4);Sweep(w,area,false);Check(Empty(w).Count==4,"Did not sweep four empty cells");Check(Get<HashSet<Tuple<int,int>>>(w,"preview_batch_targets").Count==0,"Empty sweep selected filled cells");
   var extra=Bounds(w,cols[0],stories[2]);extra.Inflate(-4,-4);Sweep(w,extra,true);Check(Empty(w).Count==5,"Additive sweep lost selection");Render(w,Path.Combine(output,"selected-empty-cells.png"));
   var pos=Center(extra);Check((bool)Call(w,"Add_Batch_Segments_Ex_Open_Menu",pos),"Missing batch context menu");var preview=(Grid)w.FindName("previewViewport");var menu=preview.ContextMenu;Check(menu.Items.Count==1&&((MenuItem)menu.Items[0]).Header.ToString()=="Thêm đoạn cột","Wrong context action");
   var selected=new HashSet<Tuple<int,int>>(Empty(w));var v=Get<KCS_Viewport2D>(w,"preview_viewport");double scale=v.Scale,cx=v.CenterX,cy=v.CenterY;menu.IsOpen=false;((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   Check(Empty(w).Count==0&&cols.All(c=>c.sections.Count==4),"Batch did not add all cells");Check(selected.IsSubsetOf(Get<HashSet<Tuple<int,int>>>(w,"preview_batch_targets")),"Added segments not selected");Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy,"Batch changed zoom/pan");
   var history=(System.Collections.ICollection)Get<object>(w,"column_undo_history");Check(history.Count==1,"Batch created multiple undo entries");string added=Json(cols);
   Call(w,"Apply_Column_History",false);Check(Json(cols)==Json(missing)&&Empty(w).SetEquals(selected),"Undo did not restore data and empty selection");Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy,"Undo moved viewport");
   Call(w,"Apply_Column_History",true);Check(Json(cols)==added&&Empty(w).Count==0,"Redo incorrect");Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy,"Redo moved viewport");Render(w,Path.Combine(output,"after-batch-add.png"));
   var p=JsonConvert.DeserializeObject<cRccdProjectData>((string)Call(w,"Refresh_Drawing_Output_Ex_Snapshot"));var file=new clsRccdProjectFile();string path=Path.Combine(output,"batch-added.rccd26");Check(file.Save_Project(path,p),String.Join(";",file.msg_error));cRccdProjectData loaded=null;Check(file.Load_Project(path,ref loaded)&&Json(loaded.columns)==Json(p.columns),"Persistence mismatch");var drawing=new clsRccdDrawingService();Check(drawing.Build_Drawing_Pages(p)!=null,String.Join(";",drawing.msg_error));
   SetColumns(w,missing);var mixed=Bounds(w,cols[0],stories[2]);mixed.Union(Bounds(w,cols[1],stories[3]));mixed.Inflate(-4,-4);Sweep(w,mixed,false);int filled=Get<HashSet<Tuple<int,int>>>(w,"preview_batch_targets").Count;Check(filled>0&&Empty(w).Count>0,"Mixed selection missing one kind");var oldSection=Json(cols[1].sections.Single(s=>s.level_id==stories[2].id));Call(w,"Add_Batch_Segments");Check(Json(cols[1].sections.Single(s=>s.level_id==stories[2].id))==oldSection,"Mixed add overwrote existing segment");
   SetColumns(w,missing);Call(w,"Zoom_Preview_Ex_At_Point",120,new Point(v.ScreenWidth/2,v.ScreenHeight/2));v.CenterX+=650;v.CenterY+=120;Call(w,"Draw_Preview");foreach(var c in cols)Empty(w).Add(Tuple.Create(c.id,stories[3].id));Call(w,"Sync_Batch_Selection");Call(w,"Draw_Preview");scale=v.Scale;cx=v.CenterX;cy=v.CenterY;Call(w,"Add_Batch_Segments");Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy,"Zoomed add moved viewport");Call(w,"Apply_Column_History",false);Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy&&Empty(w).Count==4,"Zoomed undo moved viewport or selection");Call(w,"Apply_Column_History",true);Check(v.Scale==scale&&v.CenterX==cx&&v.CenterY==cy,"Zoomed redo moved viewport");Call(w,"Reset_Preview");
   var blank=Copy(original);foreach(var c in blank.Take(2)){c.sections.Clear();c.reinforcement.Clear();c.section_types_by_level.Clear();}SetColumns(w,blank);foreach(var c in cols.Take(2))foreach(var s in stories.Take(2))Empty(w).Add(Tuple.Create(c.id,s.id));Call(w,"Sync_Batch_Selection");Call(w,"Draw_Preview");string draftBefore=Json(cols);Fallback(w,true);Check(Json(cols)==draftBefore&&((System.Collections.ICollection)Get<object>(w,"column_undo_history")).Count==0,"Cancel partly committed batch");
   Fallback(w,false);Check(cols.Take(2).All(c=>c.sections.Count==2&&c.sections.All(s=>s.section.cx==700)&&c.reinforcement.Count==0),"Fallback dimensions/count/steel incorrect");Call(w,"Apply_Column_History",false);Check(Json(cols)==draftBefore&&Empty(w).Count==4,"Fallback undo incomplete");Call(w,"Apply_Column_History",true);Check(cols.Take(2).All(c=>c.sections.Count==2),"Fallback redo failed");
   SetColumns(w,missing);Empty(w).Add(Tuple.Create(cols[0].id,stories[3].id));Call(w,"Clear_Preview_Selection");Check(Empty(w).Count==0,"Clear selection leaves empty cells");
   var body=(Rect)Call(w,"Get_Preview_Segment_Bounds",cols[1],stories[1]);var args=new object[]{Center(body),null,null};Check((bool)Call(w,"Try_Get_Preview_Column_Story",args),"Existing body selection broke");
   var single=Center(Bounds(w,cols[1],stories[3]));Check((bool)Call(w,"Add_Preview_Segment_Ex_Hover",single),"Single hover broke");var button=Get<Rect>(w,"preview_add_segment_button");Check((bool)Call(w,"Add_Preview_Segment",Center(button))&&cols[1].sections.Count==4,"Single add broke");
   Console.WriteLine("PASS: "+checks+" checks: batch core, original donors, atomic failure, selection, context action, one-step history, viewport, mixed selection, fallback save/cancel, persistence and dossier.");
  }finally{w.Close();app.Shutdown();}
 }
}


