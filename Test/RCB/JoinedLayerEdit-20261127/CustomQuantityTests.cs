using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using kcs_common;
using kcs_rcb_core;
using static kcs_common.clsSYS_TYPE;
using static kcs_rcb_core.clsSYS_VAR;
class CustomQuantityTests {
 static int count;
 static void Check(bool ok,string label) { if(!ok) throw new Exception(label); count++; Console.WriteLine("PASS "+label); }
 static object Call(object obj,string name,params object[] args) {return obj.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,args);}
 static T Field<T>(object obj,string name) {return (T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);}
 static void Set(object obj,string name,object value) {obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(obj,value);}
 [STAThread] static int Main(string[] args) {
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var path=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");return File.Exists(path)?Assembly.LoadFrom(path):null;};
  try { Run(); Console.WriteLine("PASS TOTAL "+count); return 0; } catch(Exception ex) {Console.WriteLine(ex); return 1;}
 }
 static List<cSTR_Beam_Bar_Rendered_Info> Rendered() {return (List<cSTR_Beam_Bar_Rendered_Info>)typeof(clsRCB_Project).Assembly.GetType("kcs_rcb_core.molRender").GetField("List_Beam_Rebar_Rendered",BindingFlags.Static|BindingFlags.Public).GetValue(null);}
 static void Run() {
  var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
  typeof(clsRCB_Project).Assembly.GetType("kcs_rcb_core.clsRCB_RenderPreparation").GetMethod("Prepare",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,null);
  clsKCS_Config.File_Load_KCS_Config(); SYS_Config_Settings=new cSTR_Config_Settings(); SYS_Config_Settings.Set_Default();
  clsRCB_BarCapacity.RefreshSharedConfiguration();
  SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
  var model=clsRCB_Project.Create_Default_Model();
  var bar=model.Design.First();
  string error="";
  foreach(int q in new[]{1,6,9,25,100}) Check(clsRCB_BarCapacity.TryValidateQuantity(model,bar,q,ref error),"custom accepts "+q);
  foreach(int q in new[]{0,-1}) Check(!clsRCB_BarCapacity.TryValidateQuantity(model,bar,q,ref error),"custom rejects "+q);
  bar.Info.N=25;
  clsRCB_BarCapacity.NormalizeMainBars(model);
  Check(bar.Info.N==25,"normalization preserves 25");
  cSTR_RCB_INFO updated=null;
  var errors=new List<string>();
  Check(clsRCB_BarCapacity.Try_Apply_Quantity_Settings(model,ref updated,errors),"apply custom settings");
  Check(updated.Design.First().Info.N==25,"settings preserve 25");
  var middle=clsRCB_BarSelection.Get_Piece_Bar(bar,0);middle.id=99;middle.Loc_ID=ENUM_Beam_Bar_Loc.M_BAR;middle.Info.N=2;model.Design.Add(middle);
  Check(clsRCB_BarCapacity.GetMiddleBarsToRemoveAtMaximum(model,new[]{bar},(int)Bar_Capacity_Free(300).Capacity).Count==0,"custom does not remove additional steel");
  Check(clsRCB_BarCapacity.TryValidateNewMiddleBars(model,new[]{middle},ref error),"custom permits additional steel with large main count");
  model.Design.Remove(middle);bar.Info.N=4;bar.Cut_Rebar=true;bar.Length_CutRebar=6000;
  var window=new vRCB_BeamDesigner(new cSTR_Beam {Name="Test custom",Model=model});
  SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=true;
  bool initialized=(bool)Call(window,"InitializeDesigner",false); if(!initialized) Console.WriteLine(String.Join(Environment.NewLine,Field<List<string>>(window,"msg_error"))); Check(initialized,"Designer initializes hidden");
  Check(!window.IsVisible,"Designer never shown");
  var working=Field<cSTR_Beam>(window,"_editingBeam").Model;
  var selected=working.Design.First();
  var bars=Field<List<cSTR_Beam_Bar_Info>>(window,"_selectedBars");bars.Clear();bars.Add(selected);Set(window,"_selectedBar",selected);
  var pieces=Field<Dictionary<int,List<int>>>(window,"_selectedPieces");
  Call(window,"LoadBarEditor",selected);
  var editor=(ucRCB_BarEditor)window.FindName("barEditor");
  editor.PropertiesEnabled=true;
  Check(editor.AllowQuantityInput,"custom editor permits typing");
  var combo=(ComboBox)editor.FindName("cbbQuantity");
  foreach(int q in new[]{6,9,25}) {
   combo.Text=q.ToString();Call(editor,"Apply_Quantity_Input",true);
   Check(selected.Info.N==q,"whole bar committed "+q);
   Check(editor.SelectedQuantity==q,"whole bar editor retained "+q);
   Check(Rendered().First(r=>r.bar_id==selected.id).Segment_List.All(p=>p.Info.N==q),"rendered pieces retained "+q);
  }
  var rendered=Rendered().First(r=>r.bar_id==selected.id);
  int last=rendered.Segment_List.Count-1;
  Check(last>=0,"fixture has physical piece for separate editing path");
  pieces[selected.id]=new List<int>{last};Call(window,"LoadBarEditor",selected);
  foreach(int q in new[]{6,11,30}) {
   combo.Text=q.ToString();Call(editor,"Apply_Quantity_Input",true);
   Check(selected.PieceInfos[last].N==q,"piece committed "+q);
   Check(editor.SelectedQuantity==q,"piece editor retained "+q);
   Check(Rendered().First(r=>r.bar_id==selected.id).Segment_List[last].Info.N==q,"rendered selected piece retained "+q);
  }
  Check(selected.Info.N==25,"piece edit preserves whole bar quantity");
  var reopened=clsRCB_Project.Clone_Model(working);
  Check(reopened.Design.First().PieceInfos[last].N==30,"serialization preserves custom piece count");
  SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode=false;
  var choices=clsRCB_BarCapacity.GetQuantityChoices(working,selected);
  Check(choices.Count>0,"preset choices exist");
  Check(clsRCB_BarCapacity.TryValidateQuantity(working,selected,choices.First(),ref error),"preset accepts configured count");
  Check(!clsRCB_BarCapacity.TryValidateQuantity(working,selected,100,ref error),"preset still rejects unconfigured count");
 }
}