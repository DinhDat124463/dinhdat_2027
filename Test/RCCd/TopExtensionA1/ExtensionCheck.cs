using System;
using System.Collections.Generic;
using System.Linq;
using kcs_rccd_core;
using C = kcs_common.clsSYS_TYPE;
using D = kcs_drawingvisual.clsSYS_TYPE;
using V = rccd_common.clsSYS_VAR;

public static class ExtensionCheck
{
    static int checks;
    static void Assert(bool condition, string message) {
        checks++;
        if (!condition) throw new Exception(message);
    }
    static void Equal(IEnumerable<decimal> real, IEnumerable<decimal> expected, string msg) {
        var a = real.ToArray(); var b = expected.ToArray();
        Assert(a.SequenceEqual(b), msg + " got [" + String.Join(",",a) + "] expected [" + String.Join(",",b) + "]");
    }
    static cRccdColumnElevation Elevation(cRccdProjectData p, int i) {
        var service = new clsRccdColumnElevationService();
        var e = service.Build_Elevation(p.columns[0],p.stories[i].id,p.stories,p.foundation_level_mm,p.drawing_config);
        Assert(e != null && service.msg_error.Count == 0, "Build elevation " + String.Join("; ",service.msg_error));
        return e;
    }
    static decimal[] Expected(int dh,int pitch) {
        var result = new List<decimal>();
        for(int offset=dh-50;offset>=0;offset-=pitch) result.Add(offset);
        result.Reverse(); return result.ToArray();
    }
    static D.KCS_DrawingObjectData Cad(cRccdProjectData p, int storyIndex) {
        var engine=new clsRccdCadDrawingEngine(p);
        var unit=engine.Return_Column_Line_Info_by_Column_Story_ID(p.columns[0].id, storyIndex+1);
        engine.Draw_Main_Column_Unit_Ex_Column_Ele(unit,0,10,3900);
        return engine.Drawing_Objects;
    }
    static decimal[] CadBars(D.KCS_DrawingObjectData data, decimal sy) {
        return data.OfType<D.cSTR_DrawingLine>().Where(l=>l.layer==C.ENUM_DrawingObjectLayer.STEEL && l.start_point.Y==l.end_point.Y)
                .Select(l=>(l.start_point.Y-10)/sy).OrderBy(y=>y).ToArray();
    }
    static string Zone(cRccdElevationStirrupZone z) {return z.Bottom_Level + "/" + z.Top_Level + "/" + z.Spacing;}
    static bool HasZoneDimension(D.KCS_DrawingObjectData cad, decimal sy,int dh,int spacing) {
        return cad.OfType<D.cSTR_DrawingDIM>().Any(d=>Math.Abs(d.y1-(double)(10+3900*sy))<1e-7 &&
            Math.Abs(d.y2-(double)(10+(3900+dh)*sy))<1e-7 && d.text_string.EndsWith(kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_BarNote_KyHieuKhoangCach+spacing));
    }
    static void Compare(cRccdProjectData p,int dh) {
        var c=p.columns[0]; var cfg=p.drawing_config; decimal sy=cfg.WGet_Scale_Y();
        int z=p.stories.Last().level;
        c.top_offset_mm=0;
        var baseline=Elevation(p,1); var bare=Cad(p,1);
        var lowerBefore=Elevation(p,0).Stirrups.Select(t=>t.Y1).ToArray();
        c.top_offset_mm=dh;
        var set=Elevation(p,1); var cad=Cad(p,1);
        var rises=Expected(dh,cfg.Stirrup_A1);
        Equal(set.Stirrups.Select(l=>l.Y1), baseline.Stirrups.Select(l=>l.Y1).Concat(rises.Select(y=>z+y)), "model "+dh);
        Equal(Elevation(p,0).Stirrups.Select(t=>t.Y1), lowerBefore,"lower floor");
        Assert(baseline.Stirrup_Spacing_Text==set.Stirrup_Spacing_Text,"base pitch note");
        Assert(baseline.Stirrup_Zones.Select(Zone).SequenceEqual(set.Stirrup_Zones.Where(s=>s.Top_Level<=z).Select(Zone)),"base zones changed");
        var extra=set.Stirrup_Zones.Where(s=>s.Top_Level>z).ToList();
        Assert(extra.Count==(dh>0?1:0),"extension zone count");
        if(dh>0) Assert(extra[0].Bottom_Level==z && extra[0].Top_Level==z+dh && extra[0].Spacing==cfg.Stirrup_A1,"extension zone data");
        Equal(CadBars(cad,sy),CadBars(bare,sy).Concat(rises.Select(y=>3900+y)).OrderBy(y=>y),"CAD "+dh);
        Assert(HasZoneDimension(cad,sy,dh,cfg.Stirrup_A1)==(dh>0),"CAD A1 extension annotation");
        if(dh>0){
            Assert(cad.OfType<D.cSTR_DrawingDIM>().Any(d=>Math.Abs(d.y1-(double)(10+(3900+dh)*sy))<1e-7 &&
                Math.Abs(d.y2-(double)(10+3900*sy))<1e-7 && String.IsNullOrEmpty(d.text_string)),"numeric extension dimension");
            var outline=clsRccdCadGeometry.Build_Elevation_Outline(500,z-3900,z+dh,cfg.Beam_Height,set,z);
            Equal(outline.OfType<D.cSTR_DrawingLine>().Where(l=>l.layer==C.ENUM_DrawingObjectLayer.STIRRUP && l.start_point.Y>z)
                  .Select(l=>l.start_point.Y-z),rises.Where(y=>y>0),"secondary geometry");
        }
    }
    public static void Run() {
        var p=new cRccdProjectData {foundation_level_mm=-1500};
        p.stories.Add(new C.cSTR_Story_byLevel{id=3,label="T1",level=2400});
        p.stories.Add(new C.cSTR_Story_byLevel{id=17,label="T2",level=6300});
        List<cRccdColumnData> sample=null;
        var factory=new clsRccdColumnService();
        Assert(factory.Create_Sample_Columns(p.stories,ref sample),"sample");
        p.columns.Add(sample[0]);
        foreach(int kind in new[]{1,2}) foreach(bool joint in new[]{false,true}) foreach(bool denseTop in new[]{false,true}) foreach(int scale in new[]{25,50}) {
            var cfg=clsRccdDrawSettings.Create_Default_Config();
            cfg.Scale_Ele=scale; cfg.Stirrup_Kieu_Bo_Tri=kind; cfg.Stirrup_include_Join=joint; cfg.Stirrup_L1_Condition.L1_Include_Top=denseTop;
            cfg.Stirrup_A1=100;cfg.Stirrup_A2=200; p.drawing_config=cfg;
            foreach(int dh in new[]{0,30,50,51,150,300,330,931}) Compare(p,dh);
        }
        var changedCfg=p.drawing_config; changedCfg.Stirrup_A1=125; p.drawing_config=changedCfg;
        Compare(p,330);
        var service=new clsRccdDrawingService();
        foreach(int method in new[]{1,2,3}) foreach(bool grouped in new[]{false,true}) {
            var cfg=p.drawing_config; cfg.Draw_Method=method; cfg.Is_Auto_Group=grouped; p.drawing_config=cfg;
            var pages=service.Build_Drawing_Pages(p);
            Assert(pages!=null && pages.Count>0,"pages: "+String.Join("; ",service.msg_error));
            Assert(pages.SelectMany(page=>page.OfType<D.cSTR_DrawingDIM>()).Any(d=>
                Math.Abs(Math.Abs(d.y2-d.y1)-(double)(330*cfg.WGet_Scale_Y()))<1e-6 &&
                (d.text_string??"").EndsWith(kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_BarNote_KyHieuKhoangCach+"125")),"extension pitch in actual dossier page");
        }
        var cells=service.Build_Column_Detail(p);
        Assert(cells!=null && cells[p.columns[0].id].Count==2,"detail construction");
        p.columns[0].sections.RemoveAll(s=>s.level_id==17);
        p.columns[0].reinforcement.RemoveAll(s=>s.level_id==17);
        var noTop=CadBars(Cad(p,0),p.drawing_config.WGet_Scale_Y());
        p.columns[0].top_offset_mm=0;
        Equal(noTop,CadBars(Cad(p,0),p.drawing_config.WGet_Scale_Y()),"No extension on absent top floor");
        Console.WriteLine("PASS "+checks+" assertions: model bars, baseline zones, CAD steel, separate pitch/dimensions, section outline, all 3 page layouts, sparse column. H=3900, dh=330, A1=100: +80,+180,+280.");
    }
}