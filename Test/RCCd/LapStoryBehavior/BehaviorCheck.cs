using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using kcs_rccd_core;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
using V=rccd_common.clsSYS_VAR;
public static class BehaviorCheck {
 static int checks;
 static void Check(bool x,string s){checks++;if(!x)throw new Exception(s);}
 static T Copy<T>(T o){return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(o));}
 static cRccdProjectData Sample(){return JsonConvert.DeserializeObject<cRccdProjectData>(File.ReadAllText(@"D:\dinhdat_2027\Test\RCCd\LapStoryInterval\interval.rccd26"));}
 static cRccdColumnElevation Elev(cRccdProjectData p,cRccdColumnData c,int index,int interval){
  var service=new clsRccdColumnElevationService();var m=service.GetType().GetMethod("Build_Elevation");
  object[] args={c,p.stories.OrderBy(s=>s.level).ElementAt(index).id,p.stories,p.foundation_level_mm,p.drawing_config};
  if(m.GetParameters().Length==6)args=args.Concat(new object[]{interval}).ToArray();
  var e=(cRccdColumnElevation)m.Invoke(service,args);
  Check(e!=null&&service.msg_error.Count==0,"Elevation failed "+String.Join(";",service.msg_error));return e;
 }
 static object Prop(object o,string n){return o.GetType().GetProperty(n).GetValue(o,null);}
 static IEnumerable<cRccdElevationBarGroup> Physical(cRccdColumnElevation e){return (IEnumerable<cRccdElevationBarGroup>)e.GetType().GetField("Physical_Bar_Groups").GetValue(e);}
 static string Serialize(object o){return JsonConvert.SerializeObject(o);}
 static object ElevSignature(cRccdColumnElevation e){return new{e.Bars,e.Stirrups,e.Section_Bars,e.Section_Width,e.Bar_Count,e.Bar_Diameter,e.Stirrup_Diameter,e.Stirrup_Spacing_Text,e.Stirrup_Shape,e.Stirrup_Zones,Groups=e.Bar_Groups.Select(g=>new{g.Drawing_Objects,g.Quantity,g.Diameter,g.Section_Group_Index,g.Lap_Start,g.Lap_End,g.Starter,g.Lines})};}
 static string Snapshot(cRccdProjectData p){
  var result=new List<object>();p.lap_story_interval=1;
  foreach(int location in new[]{1,2})foreach(int lap in new[]{1,2,3}){
   var cfg=p.drawing_config;cfg.Lap_Location=location;cfg.Lap_Type=lap;p.drawing_config=cfg;
   foreach(var c in p.columns)for(int i=0;i<p.stories.Count;i++)result.Add(ElevSignature(Elev(p,c,i,1)));
   foreach(int mode in new[]{1,2,3})foreach(bool auto in new[]{false,true}){
    cfg.Draw_Method=mode;cfg.Is_Auto_Group=auto;p.drawing_config=cfg;
    var svc=new clsRccdDrawingService();var pages=svc.Build_Drawing_Pages(p);Check(pages!=null,"Pages: "+String.Join(";",svc.msg_error));result.Add(pages);
   }
  }return Serialize(result);
 }
 static List<D.cSTR_DrawingPolyline> Steel(D.KCS_DrawingObjectData d){return d.OfType<D.cSTR_DrawingPolyline>().Where(x=>x.layer==C.ENUM_DrawingObjectLayer.STEEL&&x.points.Count>=2).ToList();}
 static D.KCS_DrawingObjectData Unit(cRccdProjectData p,cRccdColumnData c,int index,int pageMode=1){
  var engine=new clsRccdCadDrawingEngine(p);var line=engine.Return_Column_Line_Info_by_Column_Story_ID(c.id,index+1);
  int lower=p.foundation_level_mm;if(index>0)lower=p.stories[index-1].level;
  engine.Draw_Main_Column_Unit_Ex_Column_Ele_Steel_Thep_Chinh(line,0,0,p.stories[index].level-lower,pageMode);
  return engine.Drawing_Objects;
 }
 static void Extend(cRccdProjectData p,int count){
  var stories=p.stories.OrderBy(s=>s.level).ToList();p.stories=stories;
  while(stories.Count<count){int id=stories.Count+1;var s=Copy(stories.Last());s.id=id;s.label="Tầng "+id;s.level+=3900;stories.Add(s);
   foreach(var c in p.columns){var sec=Copy(c.sections.First());sec.level_id=id;c.sections.Add(sec);var r=Copy(c.reinforcement.First());r.level_id=id;c.reinforcement.Add(r);}}
 }
 static bool HasJoint(cRccdProjectData p,int index){return Unit(p,p.columns[0],index).OfType<D.cSTR_DrawingDIM>().Any();}
 static void ExpectedJoints(cRccdProjectData p,params int[] expected){var actual=Enumerable.Range(0,p.stories.Count).Where(i=>p.columns[0].sections.Any(s=>s.level_id==p.stories[i].id)&&HasJoint(p,i)).Select(i=>i+1);Check(actual.SequenceEqual(expected),"Joints got "+String.Join(",",actual)+" expected "+String.Join(",",expected));}
 public static void Run(string folder,string mode){
  if(mode=="baseline"){File.WriteAllText(Path.Combine(folder,"interval1.json"),Snapshot(Sample()));Console.WriteLine("Baseline saved "+checks);return;}
  var original=Sample();Check(Snapshot(original)==File.ReadAllText(Path.Combine(folder,"interval1.json")),"Interval1 differs from baseline");
  var p=Sample();Extend(p,7);
  foreach(int interval in new[]{2,3})foreach(int location in new[]{1,2})foreach(int lap in new[]{1,2,3}){
   p.lap_story_interval=interval;var cfg=p.drawing_config;cfg.Lap_Location=location;cfg.Lap_Type=lap;p.drawing_config=cfg;
   foreach(var c in p.columns){int physicalCount=0;
    for(int i=0;i<7;i++){
     bool joint=i%interval==0;var e=Elev(p,c,i,interval);var cad=Unit(p,c,i);var bars=Steel(cad);
     Check(bars.Count>0,"No CAD bars");Check(e.Bar_Groups.All(g=>g.Lap_Start.HasValue==joint),"Model lap on skipped floor");
     Check(cad.OfType<D.cSTR_DrawingDIM>().Any()==joint,"CAD lap dims wrong "+interval+"/"+i);
     if(!joint)Check(bars.All(b=>b.points.Take(b.points.Count-(i==6?1:0)).All(v=>v.X==b.points[0].X)),"Dogleg on skipped floor");
     if(i<6&&(i+1)%interval!=0)Check(bars.All(b=>b.points.Last().Y==(p.stories[i].level-(i==0?p.foundation_level_mm:p.stories[i-1].level))*cfg.WGet_Scale_Y()),"Unwanted lap tail into next floor");
     var phys=Physical(e).ToList();Check((phys.Count>0)==joint,"Physical owner repeated/missing");physicalCount+=phys.Sum(g=>g.Quantity);
     if(joint){int last=Math.Min(6,i+interval-1);Check(phys.All(g=>(int)Prop(g,"Start_Story_Id")==p.stories[i].id&&(int)Prop(g,"End_Story_Id")==p.stories[last].id),"Span IDs wrong");
      if(last>i)Check(phys.All(g=>g.Lines.Max(l=>l.Y2)>=p.stories[last].level-50),"Full bar truncated at first floor");
     }
     if(!joint){Check(e.Bar_Groups.SelectMany(g=>g.Lines).All(l=>l.Y1>=p.stories[i-1].level),"Visible fragment below floor");}
    }
    int sectionCount=new clsRccdColumnRebarService().Get_Bar_Layout(c.reinforcement.First(),c.sections.First().section,c.section_type).Count;
    Check(physicalCount==((7+interval-1)/interval)*sectionCount,"Quantities counted once per floor instead of span");
   }
   foreach(int method in new[]{1,2,3})foreach(bool auto in new[]{false,true}){cfg.Draw_Method=method;cfg.Is_Auto_Group=auto;cfg.Draw_Size_Y=6000;p.drawing_config=cfg;var service=new clsRccdDrawingService();var pages=service.Build_Drawing_Pages(p);Check(pages!=null&&pages.Count>0,"Paging failed "+String.Join(";",service.msg_error));}
  }
  p=Sample();Extend(p,7);p.lap_story_interval=3;ExpectedJoints(p,1,4,7);
  foreach(var s in p.columns[0].sections.Where(s=>s.level_id>=3))s.section.cx=450;
  ExpectedJoints(p,1,3,6);
  foreach(var r in p.columns[0].reinforcement.Where(r=>r.level_id>=4)){var b=r.bars;b.D_Fi1=20;r.bars=b;}ExpectedJoints(p,1,3,4,7);
  foreach(var r in p.columns[0].reinforcement.Where(r=>r.level_id>=5)){var b=r.bars;b.A_Ns_t2=6;r.bars=b;}ExpectedJoints(p,1,3,4,5);
  p=Sample();Extend(p,7);p.lap_story_interval=3;p.columns[0].sections.RemoveAll(s=>s.level_id==1||s.level_id==5);p.columns[0].reinforcement.RemoveAll(s=>s.level_id==1||s.level_id==5);ExpectedJoints(p,2,6);
  p=Sample();Extend(p,7);p.lap_story_interval=2;foreach(var r in p.columns[0].reinforcement)r.stirrup_diameter=(r.level_id%2==0?8:6);ExpectedJoints(p,1,3,5,7);
  foreach(var s in p.stories){int old=s.id;s.id=old*17;foreach(var c in p.columns){c.sections.Single(x=>x.level_id==old).level_id=s.id;c.reinforcement.Single(x=>x.level_id==old).level_id=s.id;}}ExpectedJoints(p,1,3,5,7);
  p.stories.Reverse();var plan=new clsRccdCadDrawingEngine(p);Check(plan.Build_Pages().Count>0,"Unsorted IDs broke drawing");
  p=Sample();p.lap_story_interval=2;p.columns[0].top_offset_mm=1000;var eTop=Elev(p,p.columns[0],3,2);Check(Physical(eTop).Count()==0,"Final continuation owns duplicate bars");Check(eTop.Bar_Groups.All(g=>g.Lines.Last().Y2==p.stories.Max(s=>s.level)+1000-clsRccdColumnRebarService.Get_Bar_Center_Offset()),"Top extension/hook lost");
  var continuation=Unit(p,p.columns[0],1,4);Check(!continuation.OfType<D.cSTR_DrawingText>().Any(t=>t.text_string=="THÉP CHỜ"),"False starter on page break");
  p=Sample();p.lap_story_interval=2;
  var singleStart=Elev(p,p.columns[0],0,1);var singleEnd=Elev(p,p.columns[0],1,1);var multi=Elev(p,p.columns[0],0,2);
  for(int i=0;i<singleStart.Bar_Groups.Count;i++){
   var a=singleStart.Bar_Groups[i];var b=singleEnd.Bar_Groups[i];var full=Physical(multi).ElementAt(i);
   decimal expectedLength=a.Lines.Sum(l=>l.Get_L())+b.Lines.Last().Y2-a.Lines.Last().Y2;
   Check(Math.Abs(full.Lines.Sum(l=>l.Get_L())-expectedLength)<0.001m,"Full physical length includes fictitious intermediate lap");
  }
  var conditionCfg=p.drawing_config;conditionCfg.Stirrup_Kieu_Bo_Tri=2;var cond=conditionCfg.Stirrup_L1_Condition;
  cond.L1_Min_isHave=true;cond.L1_Min_Value=400;cond.L1_Htt_isHave=false;cond.L1_Hc_isHave=false;cond.L1_Include_Lap=true;cond.L1_Include_Top=true;cond.L2_min_value=0;conditionCfg.Stirrup_L1_Condition=cond;p.drawing_config=conditionCfg;
  foreach(int location in new[]{1,2}){
   conditionCfg.Lap_Location=location;p.drawing_config=conditionCfg;
   var joint=Elev(p,p.columns[0],0,2);var through=Elev(p,p.columns[0],1,2);
   Check(joint.Stirrup_Zones.First().Top_Level-joint.Stirrup_Zones.First().Bottom_Level>400,"Joint confinement missing");
   Check(through.Stirrup_Zones.First().Top_Level-through.Stirrup_Zones.First().Bottom_Level==400,"Skipped floor still has lap confinement");
   var engine=new clsRccdCadDrawingEngine(p);var line=engine.Return_Column_Line_Info_by_Column_Story_ID(p.columns[0].id,2);engine.Draw_Main_Column_Unit_Ex_Column_Ele(line,0,0,3900);
   double sy=(double)conditionCfg.WGet_Scale_Y();Check(engine.Drawing_Objects.OfType<D.cSTR_DrawingDIM>().Any(d=>Math.Abs(d.y1)<0.001&&Math.Abs(d.y2-400*sy)<0.001),"CAD skipped A1 not 400");
  }
  p=Sample();Extend(p,7);p.lap_story_interval=3;
  foreach(var sec in p.columns[0].sections.Where(s=>s.level_id>=3)){p.columns[0].section_types_by_level[sec.level_id]=2;sec.section.shape=p.columns[1].sections[0].section.shape;sec.section.cx=600;sec.section.cy=600;var r=p.columns[0].reinforcement.Single(x=>x.level_id==sec.level_id);var bars=r.bars;bars.A_Ns_t2=12;r.bars=bars;}
  ExpectedJoints(p,1,3,6);var beforeShape=Physical(Elev(p,p.columns[0],0,3)).ToList();Check(beforeShape.All(g=>g.Lines.Last().Y1==g.Lines.Last().Y2&&g.Lines.Last().Y2<p.stories[1].level),"Shape transition did not terminate old bars");
  Check(Physical(Elev(p,p.columns[0],2,3)).All(g=>g.Starter!=null),"Shape transition lost starters");
  Console.WriteLine("PASS: "+checks+" checks. Baseline 1; intervals 2/3, 4 types, middle/bottom, stagger, transitions, gaps, IDs, quantities, top, pagination.");
 }
}
