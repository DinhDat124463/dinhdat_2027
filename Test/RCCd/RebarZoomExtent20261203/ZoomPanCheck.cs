using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using kcs_rccd_core;
using kcs_drawingvisual;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
using Application=System.Windows.Application;
class ZoomPanCheck {
 static int checks;
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,flags).GetValue(o);}
 static void Set(object o,string n,object v){o.GetType().GetField(n,flags).SetValue(o,v);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,flags).Invoke(o,args);}
 static T UI<T>(Window w,string n) where T:class {return (T)w.FindName(n);}
 static string Json(object o){return JsonConvert.SerializeObject(o);}
 static void Check(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static void Near(double a,double b,string m,double tol=0.0001){Check(Math.Abs(a-b)<tol,m+": "+a+" vs "+b);}
 static void Pump(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static Matrix Map(vColumnRebar w){return Get<Matrix>(w,"last_mapping");}
 static void SameMap(Matrix a,Matrix b,string m){Near(a.M11,b.M11,m+" scale");Near(a.OffsetX,b.OffsetX,m+" X");Near(a.OffsetY,b.OffsetY,m+" Y");}
 static MouseWheelEventArgs Wheel(vColumnRebar w,int delta,UIElement source=null){var e=new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,delta){RoutedEvent=Mouse.PreviewMouseWheelEvent};(source??UI<Border>(w,"sectionPreview")).RaiseEvent(e);return e;}
 static MouseButtonEventArgs Button(vColumnRebar w,MouseButton b,RoutedEvent routed){var e=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,b){RoutedEvent=routed};UI<Border>(w,"sectionPreview").RaiseEvent(e);return e;}
 static void Reset(vColumnRebar w,Matrix m){var v=Get<KCS_Viewport2D>(w,"section_viewport");v.Scale=m.M11;v.CenterX=(v.ScreenWidth/2-m.OffsetX)/v.Scale;v.CenterY=(m.OffsetY-v.ScreenHeight/2)/v.Scale;Call(w,"Render_Preview");}
 static void Save(vColumnRebar w,string path){w.UpdateLayout();Pump();var root=(FrameworkElement)w.Content;var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);}
 static void Hits(vColumnRebar w){var map=Map(w);var drawing=Get<cRccdColumnCrossSection>(w,"last_drawing");foreach(var b in drawing.Bars){var pos=map.Transform(new Point((double)b.Position.X,(double)b.Position.Y));Check(Object.ReferenceEquals(Call(w,"Find_Bar",pos),b),"Bar hit lost after viewport change");}}
 static object MainNote(vColumnRebar w){return ((IEnumerable)Call(w,"Get_Note_Hits")).Cast<object>().First(h=>Get<object>(h,"target").ToString()=="MainBar");}
 static void OpenNote(vColumnRebar w){var hit=MainNote(w);var r=Get<Rect>(hit,"bounds");var point=Map(w).Transform(new Point(r.Left+r.Width/2,r.Top+r.Height/2));Check((bool)Call(w,"Note_MouseDown",point),"Note click missed after zoom/pan");Check(UI<TextBox>(w,"txtNoteEdit").Visibility==Visibility.Visible,"Note editor hidden");}
 static void Pan(vColumnRebar w,Vector delta){
  var border=UI<Border>(w,"sectionPreview");var host=UI<FrameworkElement>(w,"hostSection");var before=Map(w);
  Check(Button(w,MouseButton.Middle,Mouse.PreviewMouseDownEvent).Handled,"Middle mouse not handled");
  Check(border.IsMouseCaptured&&Get<bool>(w,"is_panning_section"),"Pan capture did not start");
  // Keep desktop pointer untouched. Model a release displaced from the captured start.
  Set(w,"section_pan_start",Mouse.GetPosition(host)-delta);
  Check(Button(w,MouseButton.Middle,Mouse.MouseUpEvent).Handled,"Middle release not handled");
  var after=Map(w);Near(after.OffsetX,before.OffsetX+delta.X,"Pan X");Near(after.OffsetY,before.OffsetY+delta.Y,"Pan Y");Near(after.M11,before.M11,"Pan changed scale");
  Check(!border.IsMouseCaptured&&!Get<bool>(w,"is_panning_section"),"Pan capture not released");
 }
 static vColumnRebar Open(cRccdColumnData column,cRccdProjectData p,C.cSTR_Story_byLevel story){var w=new vColumnRebar(column,p.stories,story,p.drawing_config,p.general_settings){WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};w.Show();w.UpdateLayout();Pump();return w;}
 static void VerifyTieClick(vColumnRebar w){
  var host=UI<FrameworkElement>(w,"hostSection");var v=Get<KCS_Viewport2D>(w,"section_viewport");var restore=Map(w);
  UI<RadioButton>(w,"radToolHook").IsChecked=true;
  var draft=(cRccdColumnRebar)Call(w,"Read_Settings");var original=clsRccdColumnRebarService.Get_Section_Ties(draft,1);
  var model=Get<cRccdColumnCrossSection>(w,"last_drawing");
  var selected=model.Bars.First(b=>((IEnumerable)Call(w,"Get_Bar_Lines",b.Position)).Cast<Tuple<int,int>>().Any(line=>(bool)Call(w,"Is_Inner_Line",line)&&!original.Any(t=>t.direction==line.Item1&&(t.bar1==line.Item2||t.bar2==line.Item2))));
  // Place that bar under the event coordinates without moving the desktop pointer.
  var pos=Mouse.GetPosition(host);v.CenterX=(double)selected.Position.X-(pos.X-v.ScreenWidth/2)/v.Scale;v.CenterY=(double)selected.Position.Y+(pos.Y-v.ScreenHeight/2)/v.Scale;Call(w,"Render_Preview");
  var before=Map(w);Check(Button(w,MouseButton.Left,Mouse.MouseDownEvent).Handled,"Bar click not handled");
  var changed=(cRccdColumnRebar)Call(w,"Read_Settings");Check(clsRccdColumnRebarService.Get_Section_Ties(changed,1).Count==original.Count+1,"Click after zoom/pan did not add hook at bar");SameMap(before,Map(w),"Adding hook reset viewport");
  Check(Button(w,MouseButton.Left,Mouse.MouseDownEvent).Handled,"Second bar click not handled");changed=(cRccdColumnRebar)Call(w,"Read_Settings");Check(Json(clsRccdColumnRebarService.Get_Section_Ties(changed,1))==Json(original),"Second click did not remove hook");SameMap(before,Map(w),"Removing hook reset viewport");Reset(w,restore);
 }
 static void Extent(vColumnRebar w){
  var border=UI<Border>(w,"sectionPreview");var host=UI<FrameworkElement>(w,"hostSection");
  var objects=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");var pending=Get<C.cSTR_Point>(w,"pending_point");
  var e=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Middle){RoutedEvent=Mouse.PreviewMouseDownEvent};
  typeof(MouseButtonEventArgs).GetProperty("ClickCount").SetValue(e,2,null);border.RaiseEvent(e);
  Check(e.Handled,"Double middle click not handled");
  Check(!border.IsMouseCaptured&&!Get<bool>(w,"is_panning_section"),"Extent left pan active");
  Check(Object.ReferenceEquals(objects,Get<D.KCS_DrawingObjectData>(w,"section_with_notes")),"Extent rebuilt geometry");
  Check(Object.ReferenceEquals(pending,Get<C.cSTR_Point>(w,"pending_point")),"Extent lost pending tie bar");
  var bounds=Get<DrawingVisual>(w,"section_visual").ContentBounds;
  Check(bounds.Left>=0&&bounds.Top>=0&&bounds.Right<=host.ActualWidth+1&&bounds.Bottom<=host.ActualHeight+1,"Extent clips geometry or notes: "+bounds);


  var fit=Map(w);Button(w,MouseButton.Middle,Mouse.MouseUpEvent);SameMap(fit,Map(w),"Release after extent moved camera");Hits(w);
 }
 static void Verify(vColumnRebar w,string label,string root){
  var host=UI<FrameworkElement>(w,"hostSection");var border=UI<Border>(w,"sectionPreview");var v=Get<KCS_Viewport2D>(w,"section_viewport");
  var drawing=Get<cRccdColumnCrossSection>(w,"last_drawing");var objects=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");
  Check(drawing!=null&&objects!=null&&objects.Count>0,"No initial drawing: "+UI<TextBlock>(w,"lblInputError").Text);
  var geometry=Json(objects);var draft=Get<cRccdColumnRebar>(w,"preview_draft");var fit=Map(w);
  Check(!fit.IsIdentity&&fit.HasInverse,"Initial viewport not fitted");var bounds=Get<DrawingVisual>(w,"section_visual").ContentBounds;
  Check(bounds.Left>=0&&bounds.Top>=0&&bounds.Right<=host.ActualWidth+1&&bounds.Bottom<=host.ActualHeight+1,"Initial content clipped: "+bounds+" / "+host.RenderSize);
  if(label=="type-1")Save(w,Path.Combine(root,"initial.png"));
  var anchor=Mouse.GetPosition(host);var beforeWorld=v.ScreenToWorld(anchor);double scale=v.Scale;
  Check(Wheel(w,120).Handled,"Wheel event not routed");Near(v.Scale,scale/0.8,"Wheel did not zoom in");var afterWorld=v.ScreenToWorld(anchor);Near((double)beforeWorld.X,(double)afterWorld.X,"Zoom anchor X",0.001);Near((double)beforeWorld.Y,(double)afterWorld.Y,"Zoom anchor Y",0.001);
  Check(Wheel(w,-120).Handled,"Zoom out not routed");SameMap(fit,Map(w),"Inverse wheel");
  Wheel(w,240);Near(v.Scale,scale/(0.8*0.8),"Multi-step wheel");
  Wheel(w,12000);Check(v.Scale<=scale*32.0001,"Upper zoom limit exceeded");Wheel(w,-12000);Check(v.Scale>=scale*0.04999,"Lower zoom limit exceeded");
  Check(Object.ReferenceEquals(drawing,Get<cRccdColumnCrossSection>(w,"last_drawing"))&&Object.ReferenceEquals(objects,Get<D.KCS_DrawingObjectData>(w,"section_with_notes"))&&Object.ReferenceEquals(draft,Get<cRccdColumnRebar>(w,"preview_draft")),"Navigation rebuilt steel geometry");Check(Json(objects)==geometry,"Navigation mutated geometry");
  Extent(w);SameMap(fit,Map(w),"Extent after wheel limits");Reset(w,fit);v.ZoomIn(new Point(host.ActualWidth/2,host.ActualHeight/2));Call(w,"Render_Preview");
  var pending=drawing.Bars.First().Position;Set(w,"pending_point",pending);Call(w,"Render_Preview");Pan(w,new Vector(27,-19));
  Check(Object.ReferenceEquals(pending,Get<C.cSTR_Point>(w,"pending_point")),"Pan lost first bar of closed tie");
  var overlay=Get<DrawingVisual>(w,"interaction_visual").Drawing.Children.OfType<GeometryDrawing>().Select(x=>x.Geometry).OfType<EllipseGeometry>().Single();var expected=Map(w).Transform(new Point((double)pending.X,(double)pending.Y));Near(overlay.Center.X,expected.X,"Pending bar X");Near(overlay.Center.Y,expected.Y,"Pending bar Y");
  Extent(w);SameMap(fit,Map(w),"Extent after pan");Set(w,"pending_point",null);Call(w,"Render_Preview");Hits(w);
  var beforeIgnore=Map(w);Check(!Button(w,MouseButton.Right,Mouse.PreviewMouseDownEvent).Handled,"Right click intercepted");SameMap(beforeIgnore,Map(w),"Right click moved camera");
  Button(w,MouseButton.Middle,Mouse.PreviewMouseDownEvent);border.ReleaseMouseCapture();Check(!Get<bool>(w,"is_panning_section"),"Lost capture left pan active");
  Button(w,MouseButton.Middle,Mouse.PreviewMouseDownEvent);Call(w,"Pan_Section_Ex_Deactivated",w,EventArgs.Empty);Check(!border.IsMouseCaptured&&!Get<bool>(w,"is_panning_section"),"Deactivate did not release capture");
  var editedMap=Map(w);OpenNote(w);var edit=UI<TextBox>(w,"txtNoteEdit");edit.Text="D20";edit.Select(1,1);
  Wheel(w,120,edit);Check(edit.Visibility==Visibility.Visible&&edit.Text=="D20"&&edit.SelectionStart==1&&edit.SelectionLength==1,"Wheel lost uncommitted note text/selection");Check(edit.Width<=host.ActualWidth+0.001&&edit.Margin.Left>=0&&edit.Margin.Left+edit.Width<=host.ActualWidth+0.01,"Note editor outside viewport after zoom");
  Reset(w,editedMap);var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.KeyDownEvent};edit.RaiseEvent(key);Pump();Check(key.Handled&&(int)UI<ComboBox>(w,"cboBarDiameter").SelectedItem==20,"Enter note edit failed");SameMap(editedMap,Map(w),"Note edit reset viewport");Hits(w);
  var refreshed=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");Check(!Object.ReferenceEquals(refreshed,objects),"Changed steel did not invalidate geometry");Check(refreshed.OfType<D.cSTR_DrawingText>().Any(x=>x.text_string.Contains("20")),"Edited notes are stale");
  OpenNote(w);edit.Text="D18";Pan(w,new Vector(-8,7));Pump();Check((int)UI<ComboBox>(w,"cboBarDiameter").SelectedItem==18&&edit.Visibility==Visibility.Collapsed,"Pan did not commit current note");
  var stableMap=Map(w);refreshed=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");var stableDrawing=Get<cRccdColumnCrossSection>(w,"last_drawing");double cx=v.CenterX,cy=v.CenterY,ss=v.Scale;
  w.Width+=80;w.UpdateLayout();Pump();Near(v.CenterX,cx,"Resize center X");Near(v.CenterY,cy,"Resize center Y");Near(v.Scale,ss,"Resize scale");Check(Object.ReferenceEquals(refreshed,Get<D.KCS_DrawingObjectData>(w,"section_with_notes"))&&Object.ReferenceEquals(stableDrawing,Get<cRccdColumnCrossSection>(w,"last_drawing")),"Resize rebuilt steel geometry");Hits(w);
  Extent(w);stableMap=Map(w);UI<ComboBox>(w,"cboBarDiameter").SelectedIndex=-1;Pump();Check(Get<cRccdColumnCrossSection>(w,"last_drawing")==null,"Invalid draft not cleared");UI<ComboBox>(w,"cboBarDiameter").SelectedItem=18;Pump();SameMap(stableMap,Map(w),"Recovering invalid input reset viewport");Hits(w);
  var clock=new Stopwatch();var times=new List<double>();refreshed=Get<D.KCS_DrawingObjectData>(w,"section_with_notes");
  for(int i=0;i<30;i++){clock.Restart();v.Start_Pan();v.Pan(1,-1);Call(w,"Render_Preview");clock.Stop();times.Add(clock.Elapsed.TotalMilliseconds);}
  Check(Object.ReferenceEquals(refreshed,Get<D.KCS_DrawingObjectData>(w,"section_with_notes")),"Repeated pan rebuilt geometry");
  Console.WriteLine(label+": camera redraw median "+times.OrderBy(x=>x).ElementAt(15).ToString("0.00")+" ms; "+refreshed.Count+" objects");
  if(label=="type-1"){VerifyTieClick(w);Save(w,Path.Combine(root,"zoomed-panned.png"));}
 }
 [STAThread] static int Main(string[] args){
  var root=args[0];var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  try{
   var p=JsonConvert.DeserializeObject<cRccdProjectData>(File.ReadAllText(Path.Combine(root,"columns.rccd26")));p.drawing_config=clsRccdDrawSettings.Create_Default_Config();p.general_settings=new cRccdGeneralSettings();var story=p.stories.OrderBy(x=>x.level).First();
   foreach(var column in p.columns){var settings=column.reinforcement.Single(x=>x.level_id==story.id);var bars=settings.bars;bars.D_Fi1=12;bars.E_Fi2=18;bars.F_IsHaveFi2=true;if(column.section_type==1){bars.A_Ns_t2=5;bars.B_Ns_t3=5;}settings.bars=bars;var original=Json(column);var w=Open(column,p,story);try{Verify(w,"type-"+column.section_type,root);Check(original==Json(column),"Preview altered original column");}finally{w.Close();}}
   var targets=p.columns.Select(c=>Tuple.Create(c.id,story.id)).ToList();var batch=new vColumnRebar(p.columns,p.stories,targets,p.drawing_config,p.general_settings){WindowStartupLocation=WindowStartupLocation.Manual,Left=-15000,Top=0,ShowInTaskbar=false,ShowActivated=false};try{batch.Show();Pump();var map=Map(batch);Check(Wheel(batch,120).Handled,"Batch wheel failed");Wheel(batch,-120);SameMap(map,Map(batch),"Batch zoom round trip");Pan(batch,new Vector(10,15));var view=Map(batch);UI<ComboBox>(batch,"cboBarDiameter").SelectedItem=20;Pump();SameMap(view,Map(batch),"Batch edit reset viewport");Hits(batch);Extent(batch);}finally{batch.Close();}
   Console.WriteLine("PASS "+checks+" checks: actual WPF routed wheel/capture/release, four sections and batch, anchor/limits, geometry reuse, hit tests, note Enter/edit placement, resize and draft isolation.");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{foreach(Window w in app.Windows.Cast<Window>().ToArray())w.Close();app.Shutdown();}
 }
}
