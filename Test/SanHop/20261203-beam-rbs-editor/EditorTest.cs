using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using kcs_common;
using kcs_rcb_core;
using kcs_sanhop_core;
using kcs_sanhop_app;
using D = kcs_drawingvisual.clsSYS_TYPE;
class EditorTest {
 static string root;
 static int checks;
 static List<string> errors = new List<string>();
 static void Check(bool ok, string text) { if (!ok) throw new Exception(text); checks++; }
 static T Copy<T>(T value) { return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value)); }
 static void Pump() { var frame = new DispatcherFrame(); var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) }; timer.Tick += delegate { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame); }
 static cSTR_SanHopBeamDossier Build(List<clsSYS_TYPE.cSTR_Model_Beam> beams, Dictionary<int,string> names, Dictionary<int,cSTR_SanHopBeamDesign> designs = null, cSTR_SanHopBeamDossier previous = null) {
  var result = molFunc_BeamDossier.Build_Beam_Dossier(beams,names,25,"3.9",errors,previous,default(CancellationToken),designs);
  Check(result != null, string.Join("; ", errors)); return result;
 }
 static Dictionary<int,cSTR_SanHopBeamDesign> Apply(List<clsSYS_TYPE.cSTR_Model_Beam> beams, Dictionary<int,cSTR_SanHopBeamDesign> designs, IEnumerable<int> ids, cSTR_RBS_Section_Info input) {
  var result = molFunc_BeamDesign.Apply_Beam_Design(beams,designs,ids,input,errors); Check(result != null,string.Join("; ",errors)); return result;
 }
 static object Call(object instance, string method, params object[] arguments) { return instance.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(instance,arguments); }
 static void Image(FrameworkElement element, string name, int width, int height) {
  element.Measure(new Size(width,height)); element.Arrange(new Rect(0,0,width,height)); element.UpdateLayout(); Pump();
  var bitmap = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32); bitmap.Render(element);
  var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using(var file=File.Create(Path.Combine(root,name))) encoder.Save(file);
 }
 [STAThread] static int Main(string[] args) { root=args[0]; try {
  Directory.SetCurrentDirectory(Path.Combine(root,"bin")); var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  clsKCS_Config.File_Load_KCS_Config(); clsRCB_BarCapacity.RefreshSharedConfiguration();
  typeof(clsRBS_NoteSettingsStore).GetField("Active_Editor_File",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Path.Combine(root,"notes.json"));
  var beams = new List<clsSYS_TYPE.cSTR_Model_Beam>(); var names = new Dictionary<int,string>();
  int[] lengths = {6500,6500,6280,1940,1940,4450,4450,16200,16200}; string[] marks={"D2-5","D2-5","D2-3","D2-4","D2-4","D2-2","D2-2","D2-1","D2-1"};
  for(int i=0;i<9;i++) { var beam=new clsSYS_TYPE.cSTR_Model_Beam(); beam.id=i+1; beam.section.b=220; beam.section.h=i<7?260:400; beam.spoint.Y=i*1000; beam.epoint.Y=i*1000; beam.epoint.X=lengths[i]; beams.Add(beam); names.Add(beam.id,marks[i]); }
  var source=JsonConvert.SerializeObject(beams); var initial=Build(beams,names);
  Check(initial.Rows.Count==5 && initial.Sections.Count==2,"Initial row/group count");
  Check(initial.Rows[0].BeamIds.SequenceEqual(new[]{1,2}),"Row must include both physical beam IDs");
  Check(initial.Sections[0].Rows.SelectMany(r=>r.BeamIds).Count()==7,"Group must include seven beam IDs");
  Check(!initial.Sections[0].Bounds.IntersectsWith(initial.Sections[1].Bounds),"Section click areas overlap");
  foreach(var group in initial.Sections) Check(!group.Bounds.IsEmpty,"Missing section click area");
  var titles=initial.Drawing.OfType<D.cSTR_DrawingText>().Where(t=>t.layer==clsSYS_TYPE.ENUM_DrawingObjectLayer.TEXT_TCK).ToList();
  Check(titles.All(t=>!initial.Sections.Any(g=>g.Bounds.Contains((double)t.insertPoint.X,(double)t.insertPoint.Y))),"Title belongs to section click area");
  var input=Copy(initial.Rows[0].Input); input.Slab.Left.IsEnabled=true; input.Slab.Left.Thickness=160; input.Slab.Left.OffsetFromBeamTop=-20; input.Slab.Right.IsEnabled=true; input.Slab.Right.Thickness=140; input.Rebar.TopLayers[0].Diameter=20; input.Stirrup.Main.Diameter=8;
  input.Label="WRONG"; input.Quantity=999; input.Length=123; input.Section.B=999;
  var single=Apply(beams,null,initial.Rows[0].BeamIds,input); var changed=Build(beams,names,single,initial);
  Check(single.Count==2 && single.ContainsKey(1) && single.ContainsKey(2),"Single row modified wrong IDs");
  Check(changed.Sections.Count==3,"Edited row did not split from group");
  Check(changed.Rows[0].Name=="D2-5" && changed.Rows[0].Length==6500 && changed.Rows[0].Quantity==2 && changed.Rows[0].B==220,"Identity or dimensions were overwritten");
  Check(changed.Rows[0].Input.Slab.Left.Thickness==160 && changed.Rows[0].Input.Rebar.TopLayers[0].Diameter==20,"Edited slab/rebar missing");
  Check(changed.Rows.First(r=>r.Name=="D2-3").Input.Slab.Left.IsEnabled==false,"Another row was modified");
  var grouped=Apply(beams,single,initial.Sections[0].Rows.SelectMany(r=>r.BeamIds),input); var common=Build(beams,names,grouped,changed);
  Check(grouped.Count==7 && common.Sections.Count==2,"Whole group did not remerge");
  Check(common.Rows.All(r=>r.Length==initial.Rows.First(x=>x.Name==r.Name).Length && r.Quantity==initial.Rows.First(x=>x.Name==r.Name).Quantity),"Group overwrote lengths or quantities");
  Check(common.Rows.First(r=>r.Name=="D2-1").Input.Stirrup.Main.Diameter==6,"Second group modified");
  var original=Apply(beams,grouped,initial.Sections[0].Rows.SelectMany(r=>r.BeamIds),initial.Rows[0].Input); var restored=Build(beams,names,original);
  Check(restored.SectionCount==2,"Restore identical section failed to merge");
  Check(object.ReferenceEquals(common,Build(beams,names,grouped,common)),"Unchanged cache not reused");
  var remapped=Copy(beams); remapped[1].id=20; var remappedNames=new Dictionary<int,string>(names); remappedNames.Remove(2); remappedNames.Add(20,"D2-5"); var remappedResult=Build(remapped,remappedNames,null,initial);
  Check(!object.ReferenceEquals(remappedResult,initial) && remappedResult.Rows[0].BeamIds.Contains(20),"Cache returned stale physical IDs");
  Check(molFunc_BeamDesign.Copy_Beam_Designs(remapped,single).Count==1,"Reused ID retained stale design");
  var noMatch=molFunc_BeamDesign.Apply_Beam_Design(beams,single,new[]{999},input,errors); Check(noMatch==null && errors.Count>0,"Missing ID accepted");
  Check(JsonConvert.SerializeObject(beams)==source,"Source geometry mutated");
  var clone=Copy(grouped); clone[1].Input.Slab.Left.Thickness=222; Check(grouped[1].Input.Slab.Left.Thickness==160,"Draft aliases saved design");
  var editor = new ucBeamDrawingEditor(); 
  editor.Show_Beams(beams,names,25,"3.9",grouped);
  var wait=System.Diagnostics.Stopwatch.StartNew(); while(((TextBlock)editor.FindName("lblPreviewStatus")).Text=="Đang dựng hồ sơ dầm…" && wait.Elapsed.TotalSeconds<30) Pump();
  Check(((Border)editor.FindName("borPreviewStatus")).Visibility==Visibility.Collapsed,"UI preview failed");
  Image(editor,"dossier-edited.png",1800,1000);
  var rows=new List<cSTR_SanHopBeamDrawingRow>{common.Rows[0]};
  var view=(vMain_RBS)Call(editor,"Open_Beam_Designer_Ex_Create_View",rows,false); view.Session_File=Path.Combine(root,"editor-session.json");
  ((FrameworkElement)view.Content).Measure(new Size(1000,900)); ((FrameworkElement)view.Content).Arrange(new Rect(0,0,1000,900)); view.UpdateLayout(); view.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent,view));
  Check(view.Section_Input!=null,"Designer initial preview failed");
  Check(decimal.Parse(((TextBox)view.FindName("txtHF1")).Text)==160 && decimal.Parse(((TextBox)view.FindName("txtHF2")).Text)==140,"Designer did not restore slab thickness");
  foreach(var name in new[]{"txtB","txtH","txtL","txtLabel","txtQuantity"}) Check(((TextBox)view.FindName(name)).IsReadOnly,"Unlocked plan field: "+name);
  Check(!((ComboBox)view.FindName("cbbSectionCount")).IsEnabled,"Section count was editable");
  Check((bool)Call(view,"Try_Confirm_RBS"),"No-op Designer confirm failed");
  var roundtrip=Apply(beams,grouped,common.Rows[0].BeamIds,view.Section_Input); var afterRoundtrip=Build(beams,names,roundtrip);
  File.WriteAllText(Path.Combine(root,"before-input.json"),JsonConvert.SerializeObject(common.Rows[0].Input,Formatting.Indented)); File.WriteAllText(Path.Combine(root,"after-input.json"),JsonConvert.SerializeObject(afterRoundtrip.Rows[0].Input,Formatting.Indented));
  Check(afterRoundtrip.Sections.Count==2,"Opening and confirming unchanged Designer split the group");
  ((TextBox)view.FindName("txtHF1")).Text="180"; ((TextBox)view.FindName("txtCF1")).Text="-30";
  Check((bool)Call(view,"Try_Confirm_RBS"),"Designer edited parameters rejected");
  Check(view.Section_Input.Slab.Left.Thickness==180 && view.Section_Input.Slab.Left.OffsetFromBeamTop==-30,"Designer output did not capture edits");
  Check(grouped[1].Input.Slab.Left.Thickness==160,"Editing Designer changed saved model before confirm");
  ((FrameworkElement)view.Content).Measure(new Size(1000,900)); ((FrameworkElement)view.Content).Arrange(new Rect(0,0,1000,900)); view.UpdateLayout(); Call(view,"UpdatePreview",false); Image((FrameworkElement)view.Content,"rbs-designer.png",1000,900);
  var groupView=(vMain_RBS)Call(editor,"Open_Beam_Designer_Ex_Create_View",common.Sections[0].Rows,true); groupView.Session_File=Path.Combine(root,"group-session.json"); Check(groupView.Title.Contains("D2-5") && groupView.Title.Contains("D2-2"),"Group scope not visible in Designer title");
  var defaultView=(vMain_RBS)Call(editor,"Open_Beam_Designer_Ex_Create_View",new List<cSTR_SanHopBeamDrawingRow>{initial.Rows[0]},false); defaultView.Session_File=Path.Combine(root,"default-session.json");
  defaultView.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent,defaultView)); Check((bool)Call(defaultView,"Try_Confirm_RBS"),"Default Designer confirmation failed");
  Check(!defaultView.Section_Input.Slab.Left.IsEnabled && !defaultView.Section_Input.Slab.Right.IsEnabled && !defaultView.Section_Input.AxisLabel.IsEnabled,"Opening default Designer enabled slab or axis unexpectedly");
  var defaultDesign=Apply(beams,null,initial.Rows[0].BeamIds,defaultView.Section_Input); var defaultResult=Build(beams,names,defaultDesign);
  Check(defaultResult.SectionCount==2,"Confirming unchanged default Designer split group");
  foreach(var group in changed.Sections) Check(!changed.Sections.Any(other=>!object.ReferenceEquals(group,other) && group.Bounds.IntersectsWith(other.Bounds)),"Split group hit areas overlap");
  var projectType=typeof(molFunc_Project); var staticFlags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
  var load=projectType.GetMethod("Load_Building",staticFlags); var loadArgs=new object[]{Path.Combine(root,"input.sanhop"),null,null,errors,false};
  Check(load.Invoke(null,loadArgs)!=null,"Cannot load real copied building: "+string.Join("; ",errors));
  var building=(cSTR_SanHopBuilding)loadArgs[1]; var floor=building.Floors.First(f=>f.Plan.Beams.Count>0); var plan=Copy(floor.Plan); plan.DrawingScale=building.CommonDrawingScale.Value;
  var realNames=molFunc_BeamNaming.Get_Beam_Names(plan.Beams,plan.Columns,"D2",errors);
  var realDossier=Build(plan.Beams,realNames); var realInput=Copy(realDossier.Rows[0].Input);
  realInput.Slab.Left.IsEnabled=true; realInput.Slab.Left.Thickness=180; realInput.Rebar.TopLayers[0].Diameter=20;
  var realDesigns=Apply(plan.Beams,null,realDossier.Sections[0].Rows.SelectMany(r=>r.BeamIds),realInput);
  plan.BeamDesigns=realDesigns; floor.Plan=plan; building.ActiveFloorId=floor.Id;
  var write=projectType.GetMethod("Write_Project",staticFlags); var savedPath=Path.Combine(root,"edited.sanhop");
  Check((bool)write.Invoke(null,new object[]{savedPath,building,errors}),"Save failed: "+string.Join("; ",errors));
  var reopenArgs=new object[]{savedPath,null,null,errors,false}; Check(load.Invoke(null,reopenArgs)!=null,"Reopen failed: "+string.Join("; ",errors));
  var reopened=(cSTR_SanHopBuilding)reopenArgs[1]; var reopenedFloor=reopened.Floors.First(f=>f.Id==floor.Id); var reopenedPlan=reopenedFloor.Plan;
  Check(reopenedPlan.BeamDesigns.Count==realDesigns.Count,"Lost designs after save/reopen");
  Check(molFunc_BeamDesign.Copy_Beam_Designs(reopenedPlan.Beams,reopenedPlan.BeamDesigns).Count==realDesigns.Count,"Saved geometry keys no longer match");
  Check(reopened.Floors.Where(f=>f.Id!=floor.Id).All(f=>f.Plan.BeamDesigns.Count==0),"Designs leaked to another floor");
  reopenedPlan.DrawingScale=building.CommonDrawingScale.Value; reopenedPlan.TitleBlock=Copy(building.TitleBlock);
  var export=molFunc_PlanExport.Build_Plan_Output(reopenedPlan,ENUM_PlanSheet.BeamSections,errors,reopenedFloor,true);
  Check(export!=null && export.Count>0,"Edited CAD export failed: "+string.Join("; ",errors));
  File.WriteAllText(Path.Combine(root,"edited-export.json"),JsonConvert.SerializeObject(molFunc_ScanData.Capture_Scan_Objects(export)));
  var exportText=string.Join("|",export.OfType<D.cSTR_DrawingText>().Select(t=>t.text_string));
  Check(exportText.Contains("20"),"Edited steel diameter missing from export");
  var buildingBefore=JsonConvert.SerializeObject(reopened); var allOutput=molFunc_PlanExport.Build_Building_Plan_Output(reopened,errors,true);
  Check(allOutput!=null && allOutput.Count>0,"Full edited building export failed: "+string.Join("; ",errors));
  Check(buildingBefore==JsonConvert.SerializeObject(reopened),"Export mutated building");
  var mainType=typeof(MainWindow); var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  var main=(MainWindow)mainType.GetConstructor(flags,null,new[]{typeof(string),typeof(bool)},null).Invoke(new object[]{Path.Combine(root,"main-layers.json"),false});
  Action<string,object> set=(key,value)=>mainType.GetField(key,flags).SetValue(main,value);
  set("changingFloor",true); set("restoringWorkflowSelection",true);
  var baseline=Copy(plan); baseline.BeamDesigns=new Dictionary<int,cSTR_SanHopBeamDesign>();
  Call(main,"Apply_Floor_Project",baseline,molFunc_ScanData.Restore_Scan_Objects(baseline.SourceObjects),"","Tầng 2"); set("sessionReady",false);
  Call(main,"Reset_Plan_History"); Call(main,"Beam_Designs_Changed",Copy(realDesigns));
  var captured=(cSTR_SanHopProject)Call(main,"Capture_Project",""); Check(captured.BeamDesigns.Count==realDesigns.Count,"MainWindow did not capture Designer changes");
  Call(main,"Restore_Plan_History",0); captured=(cSTR_SanHopProject)Call(main,"Capture_Project",""); Check(captured.BeamDesigns.Count==0,"Undo did not restore designs");
  Call(main,"Restore_Plan_History",1); captured=(cSTR_SanHopProject)Call(main,"Capture_Project",""); Check(captured.BeamDesigns.Count==realDesigns.Count,"Redo lost designs");
  var nextPlan=Copy(baseline); nextPlan.Beams=new List<clsSYS_TYPE.cSTR_Model_Beam>(); nextPlan.BeamExtensions.Clear();
  Call(main,"Apply_Floor_Project",nextPlan,molFunc_ScanData.Restore_Scan_Objects(nextPlan.SourceObjects),"","Tầng khác"); set("sessionReady",false);
  Check(((cSTR_SanHopProject)Call(main,"Capture_Project","")).BeamDesigns.Count==0,"Changing floors retained prior designs");
  Call(main,"Apply_Floor_Project",Copy(captured),molFunc_ScanData.Restore_Scan_Objects(captured.SourceObjects),"","Tầng 2"); set("sessionReady",false);
  Check(((cSTR_SanHopProject)Call(main,"Capture_Project","")).BeamDesigns.Count==realDesigns.Count,"Returning to floor lost designs");
  File.WriteAllText(Path.Combine(root,"core-ui-result.txt"),"PASS: "+checks+" checks; individual/group edits, split/merge, defaults, identity, cache, source isolation, Designer round-trip and render.");
  Console.WriteLine(File.ReadAllText(Path.Combine(root,"core-ui-result.txt"))); return 0;
 } catch(Exception ex) { File.WriteAllText(Path.Combine(root,"test-error.txt"),ex.ToString()); Console.WriteLine(ex); return 1; } }
}