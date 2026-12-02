using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using kcs_rcb_core;
using C = kcs_common.clsSYS_TYPE;
using D = kcs_drawingvisual.clsSYS_TYPE;
using S = kcs_rcb_core.clsSYS_VAR;
using Row = System.ValueTuple<kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData, decimal, decimal, decimal, bool>;

internal static class DetachedOverlapChecks
{
    static readonly BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Arranger = typeof(clsFunc_RCB).Assembly.GetType("kcs_rcb_core.clsRCB_DetachedBars", true);
    static int checks;
    static void Check(bool valid, string label)
    {
        if (!valid) throw new InvalidOperationException(label);
        checks++;
    }
    static string Json(object item) { return JsonConvert.SerializeObject(item); }
    static Rect Bounds(D.KCS_DrawingObjectData drawing, clsRCB_PrimitiveClip renderer)
    {
        return (Rect)Arranger.GetMethod("Get_Render_Bounds", Hidden).Invoke(null, new object[] { drawing, renderer });
    }
    static D.KCS_DrawingObjectData Steel(D.KCS_DrawingObjectData drawing)
    {
        var result = new D.KCS_DrawingObjectData();
        result.AddRange(drawing.Where(item => item.layer == C.ENUM_DrawingObjectLayer.STEEL));
        return result;
    }
    static Row MakeRow(int id, decimal left, decimal right, decimal hook, int scale, bool kink, bool isTop = true)
    {
        var body = new List<C.cSTR_Point> { new C.cSTR_Point(left, 0) };
        if (kink)
        {
            body.Add(new C.cSTR_Point((left + right) / 2, 0));
            body.Add(new C.cSTR_Point((left + right) / 2 + 200, -100));
            body.Add(new C.cSTR_Point(right, -100));
            if (hook != 0) body.Add(new C.cSTR_Point(right, -100 + hook));
        }
        else
        {
            body.Add(new C.cSTR_Point(right, 0));
            if (hook != 0) body.Add(new C.cSTR_Point(right, hook));
        }
        var info = new C.cSTR_BAR_INFO { N = 1, Fi = 16 };
        var steel = new D.cSTR_DrawingStructureElement_Rebar {
            info = info, points = body.Select(point => new C.cSTR_Point(point.X, point.Y)).ToList(),
            xdata = "RCB_BAR_" + id,
            indentify_data = new C.cSTR_DrawingObject_IndentifyData { object_id = id, object_part_id = 1 }
        };
        var source = new D.KCS_DrawingObjectData { steel };
        var input = Json(source);
        var args = new object[] { source, info, id.ToString(), right-left+Math.Abs(hook), 2.5m*scale,
            scale, new clsRCB_PrimitiveClip(scale), new List<decimal> { 0, right-100 }, body, false, 0m, body };
        var createRow = Arranger.GetMethod("Try_Arrange_Ex_Create_Row", Hidden);
        if (createRow.GetParameters().Length > args.Length) args = args.Concat(new object[] { isTop }).ToArray();
        var row = (D.KCS_DrawingObjectData)createRow.Invoke(null, args);
        Check(Json(source) == input, "Creating a detached row preserves its source steel");
        var rebar = row.OfType<D.cSTR_DrawingStructureElement_Rebar>().Single();
        if (hook != 0)
            Check(Math.Abs(rebar.points.Last().Y-rebar.points[rebar.points.Count-2].Y) == 5m*scale, "Symbolic hook is 2H");
        return new Row(row, left, right, (decimal)args[10], hook != 0);
    }
    static void Arrange(List<Row> rows, int scale)
    {
        var corrected = Arranger.GetMethod("Try_Arrange_Ex_Separate_Pieces", Hidden);
        if (corrected != null)
            corrected.Invoke(null, new object[] { rows, 2.5m*scale, new clsRCB_PrimitiveClip(scale) });
        else
            Arranger.GetMethod("Try_Arrange_Ex_Lift_Main_Pieces", Hidden).Invoke(null, new object[] { rows, 2.5m*scale });
    }
    static int Overlaps(List<Row> rows, int scale)
    {
        var renderer = new clsRCB_PrimitiveClip(scale);
        int result = 0;
        for (int index=0; index<rows.Count; index++)
        for (int other=index+1; other<rows.Count; other++)
        {
            var first = Bounds(Steel(rows[index].Item1), renderer);
            var last = Bounds(Steel(rows[other].Item1), renderer);
            if (Math.Min(first.Right,last.Right)-Math.Max(first.Left,last.Left) <= .001) continue;
            if (Math.Min(first.Bottom,last.Bottom)-Math.Max(first.Top,last.Top) >= -.001) result++;
        }
        return result;
    }
    static void Save(D.KCS_DrawingObjectData native, string file, int scale, Rect? zoom)
    {
        var preview = clsRCB_DrawingXData.Create_Preview_Drawing(native);
        var viewport = new kcs_drawingvisual.KCS_Viewport2D { ScreenWidth = 1450, ScreenHeight = 560, DrawingScale=scale };
        var bounds = zoom.GetValueOrDefault(clsRCB_FloorRenderer.Get_Preview_Bounds(preview));
        viewport.ZoomToWorldRect(bounds, 32);
        var content = new kcs_drawingvisual.KCS_DrawingVisual(viewport);
        content.Draw(preview.OrderBy(item=>item.order_id).ToList());
        var visual = new DrawingVisual();
        using(var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(new SolidColorBrush(Color.FromRgb(15,27,65)),null,new Rect(0,0,1450,560));
            drawing.DrawDrawing(content.Drawing);
        }
        var bitmap = new RenderTargetBitmap(1450,560,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(file)) encoder.Save(stream);
    }
    static void PieceCases(string directory, bool before)
    {
        foreach(int scale in new[] { 20, 25, 50 })
        {
            S.SYS_Config_Settings.DrawScale=scale;
            var rows = new List<Row> {
                MakeRow(1,0,4000,150,scale,false), MakeRow(2,0,4000,500,scale,false),
                MakeRow(3,0,4000,650,scale,false), MakeRow(4,0,4000,150,scale,false) };
            var dims=rows.SelectMany(row=>row.Item1.OfType<D.cSTR_DrawingDIM>()).Select(dim=>dim.text_string).ToArray();
            var lengths=rows.SelectMany(row=>row.Item1.OfType<D.cSTR_DrawingText>()).Select(text=>text.text_string).ToArray();
            Arrange(rows,scale);
            int overlaps=Overlaps(rows,scale);
            if(before) Check(overlaps>0,"Baseline reproduces overlapping 2H hooks");
            else Check(overlaps==0,"Four hooked pieces have no overlapping steel footprints");
            Check(dims.SequenceEqual(rows.SelectMany(row=>row.Item1.OfType<D.cSTR_DrawingDIM>()).Select(dim=>dim.text_string)),
                "Real hook dimension text remains unchanged");
            Check(lengths.SequenceEqual(rows.SelectMany(row=>row.Item1.OfType<D.cSTR_DrawingText>()).Select(text=>text.text_string)),
                "Mark, quantity and fabrication length remain unchanged");
            if(scale==25)
            {
                var drawing=new D.KCS_DrawingObjectData();
                foreach(var row in rows) drawing.AddRange(row.Item1);
                Save(drawing,Path.Combine(directory,before?"before-hooks.png":"after-hooks.png"),scale,null);
            }
            if(before) continue;
            foreach(int direction in new[] {-1,1})
            {
                var mixed=new List<Row> {MakeRow(11,0,3000,direction*400,scale,true),MakeRow(12,0,3000,0,scale,false)};
                Arrange(mixed,scale);
                Check(Overlaps(mixed,scale)==0,"Hooked/profile piece and straight piece remain separate");
                Check(mixed[1].Item1.OfType<D.cSTR_DrawingStructureElement_Rebar>().Single().points[0].Y >
                    mixed[0].Item1.OfType<D.cSTR_DrawingStructureElement_Rebar>().Single().points[0].Y,"Hooked piece remains below straight piece");
            }
            var straight=new List<Row>{MakeRow(21,0,3000,0,scale,false),MakeRow(22,0,3000,0,scale,false)};
            Arrange(straight,scale);
            Check(straight[1].Item1.OfType<D.cSTR_DrawingStructureElement_Rebar>().Single().points[0].Y -
                straight[0].Item1.OfType<D.cSTR_DrawingStructureElement_Rebar>().Single().points[0].Y ==2.5m*scale,
                "Straight pieces retain exactly one text height between body references");
            var disjoint=new List<Row>{MakeRow(31,0,1000,150,scale,false),MakeRow(32,1500,3000,500,scale,false)};
            string disjointBefore=Json(disjoint);
            Arrange(disjoint,scale);
            Check(Json(disjoint)==disjointBefore,"Pieces without shared X range stay on the original row");
        }
    }
    static void FullPipeline(string directory, bool before)
    {
        var settings = new S.cSTR_Config_Settings();
        settings.Set_Default();
        settings.DrawScale=25;
        settings.SectionDrawScale=25;
        S.SYS_Config_Settings=settings;
        var model=clsRCB_Project.Create_Default_Model(settings);
        model.ShowDetachedLongitudinalBars=true;
        string source=Json(model);
        var notes=new cSTR_RBS_NoteSettingsFile();
        var errors=new List<string>();
        S.cSTR_RCB_RenderResult rendered=null;
        Check(clsFunc_RCB.Try_Render_Beam(model,settings,notes,ref rendered,ref errors,null),string.Join(" | ",errors));
        Check(Json(model)==source,"Normal renderer preserves source model");
        string physical=Json(rendered.RenderedBars);
        string physicalPath=Path.Combine(directory,"before-physical.json");
        if(before) File.WriteAllText(physicalPath,physical);
        else Check(File.ReadAllText(physicalPath)==physical,"Physical steel pieces and fabrication lengths match the original build");
        if(before) return;

        var primitives=rendered.Drawing.Where(item=>item.layer==C.ENUM_DrawingObjectLayer.STEEL
            &&item.indentify_data!=null&&(item.xdata??"").StartsWith("RCB_BAR_"));
        var groups=primitives.GroupBy(item=>new{item.indentify_data.object_id,item.indentify_data.object_part_id});
        var families=new Dictionary<string,List<Row>>();
        foreach(var group in groups)
        {
            var bar=model.Design.Single(item=>item.id==group.Key.object_id);
            string key=bar.Layer_ID+"_"+bar.Loc_ID;
            if(!families.ContainsKey(key))families.Add(key,new List<Row>());
            var drawing=new D.KCS_DrawingObjectData();drawing.AddRange(group);
            families[key].Add(new Row(drawing,0,0,0,false));
            string dimPrefix="RCB_DETACHED_"+group.First().xdata+"_PIECE_"+group.Key.object_part_id+"_";
            foreach(var dimension in rendered.Drawing.OfType<D.cSTR_DrawingDIM>().Where(dim=>
                dim.type==C.ENUM_DrawingObjectType.Dimension_X&&(dim.xdata??"").StartsWith(dimPrefix)))
                Check(bar.Layer_ID==C.ENUM_Beam_Bar_Layer.TOP?
                    clsRCB_DimensionLayout.Get_Line_Y(dimension)<dimension.y1:clsRCB_DimensionLayout.Get_Line_Y(dimension)>dimension.y1,
                    "Full renderer wires the horizontal DIM side to the actual steel layer");
        }
        foreach(var pair in families) Check(Overlaps(pair.Value,25)==0,"Normal renderer keeps separate steel pieces in "+pair.Key);
        Save(rendered.Drawing,Path.Combine(directory,"after-normal-beam.png"),25,null);
        Console.WriteLine("Normal pipeline rendered "+rendered.RenderedBars.Count+" bars.");
    }

    static void SavedBeam(string directory, bool before)
    {
        string file = @"D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\AllType.rcb26";
        var originalBytes = File.ReadAllBytes(file);
        var errors = new List<string>();
        S.cSTR_Project project = null;
        Check(clsRCB_ProjectStore.Try_Load(file,ref project,ref errors),string.Join(" | ",errors));
        var beam=project.Floors.SelectMany(floor=>floor.Beams).First(item=>item.Name=="D1");
        kcs_common.clsKCS_Config.KCS_Config_Set_from_String(project.CommonDrawingConfig);
        var config=project.RenderSettings;
        config.DrawScale=25;
        config.SectionDrawScale=25;
        beam.Model.DrawingScaleOverride=25;
        beam.Model.ShowDetachedLongitudinalBars=true;
        S.SYS_Config_Settings=config;
        var input=Json(beam.Model);
        S.cSTR_RCB_RenderResult rendered=null;
        Check(clsFunc_RCB.Try_Render_Beam(beam.Model,config,project.SectionNoteSettings,ref rendered,ref errors,project.CommonDrawingConfig),string.Join(" | ",errors));
        Check(Json(beam.Model)==input,"Saved D1 rendering keeps physical model unchanged");
        string physicalFile=Path.Combine(directory,"before-alltype-physical.json");
        string physical=Json(rendered.RenderedBars);
        if(before) File.WriteAllText(physicalFile,physical);
        else
        {
            Check(File.ReadAllText(physicalFile)==physical,"Saved D1 fabrication geometry equals baseline");
            var families=new Dictionary<string,List<Row>>();
            var renderer=new clsRCB_PrimitiveClip(25);
            foreach(var group in rendered.Drawing.Where(item=>item.layer==C.ENUM_DrawingObjectLayer.STEEL&&item.indentify_data!=null
                &&(item.xdata??"").StartsWith("RCB_BAR_")).GroupBy(item=>new{item.indentify_data.object_id,item.indentify_data.object_part_id}))
            {
                var bar=beam.Model.Design.Single(item=>item.id==group.Key.object_id);
                string key=bar.Layer_ID+"_"+bar.Loc_ID;
                if(!families.ContainsKey(key)) families.Add(key,new List<Row>());
                var row=new D.KCS_DrawingObjectData();row.AddRange(group);
                families[key].Add(new Row(row,0,0,0,false));
            }
            foreach(var family in families) Check(Overlaps(family.Value,25)==0,"Saved D1 steel pieces do not overlap in "+family.Key);
            var previous=new Dictionary<C.ENUM_Beam_Bar_Layer,Rect>();
            foreach(var side in new[]{C.ENUM_Beam_Bar_Layer.TOP,C.ENUM_Beam_Bar_Layer.BOTTOM})
            {
                var order=side==C.ENUM_Beam_Bar_Layer.TOP?new[]{C.ENUM_Beam_Bar_Loc.I_BAR,C.ENUM_Beam_Bar_Loc.K3_BAR,C.ENUM_Beam_Bar_Loc.K_BAR,C.ENUM_Beam_Bar_Loc.M_BAR}
                    :new[]{C.ENUM_Beam_Bar_Loc.I_BAR,C.ENUM_Beam_Bar_Loc.M_BAR,C.ENUM_Beam_Bar_Loc.K_BAR,C.ENUM_Beam_Bar_Loc.K3_BAR};
                Rect? edge=null;
                foreach(var location in order)
                {
                    List<Row> rows;
                    if(!families.TryGetValue(side+"_"+location,out rows))continue;
                    var steel=new D.KCS_DrawingObjectData();
                    foreach(var row in rows)steel.AddRange(row.Item1);
                    var bounds=Bounds(steel,renderer);
                    if(edge.HasValue)
                    {
                        double gap=side==C.ENUM_Beam_Bar_Layer.TOP?bounds.Top-edge.Value.Bottom:edge.Value.Top-bounds.Bottom;
                        double expected = 2.5 * (double)kcs_common.Helper_KCSConfig.Get_TextHeight(25); Check(Math.Abs(gap-expected)<.001,"Saved D1 retains 2.5H gap for "+side+": gap="+gap+", expected="+expected);
                    }
                    edge=bounds;
                }
            }
            Save(rendered.Drawing,Path.Combine(directory,"after-D1.png"),25,null);
        }
        Check(File.ReadAllBytes(file).SequenceEqual(originalBytes),"Original AllType file remains byte-identical");
    }


    static void DimensionSides(string directory)
    {
        foreach(int scale in new[]{20,25,50})
        {
            S.SYS_Config_Settings.DrawScale=scale;
            foreach(bool isTop in new[]{true,false})
            {
                var row=MakeRow(isTop?71:72,-100,4000,isTop?-150:150,scale,false,isTop);
                var dimensions=row.Item1.OfType<D.cSTR_DrawingDIM>().Where(dim=>dim.type==C.ENUM_DrawingObjectType.Dimension_X).ToList();
                Check(dimensions.Count==2,"Both left and right support dimensions are present");
                foreach(var dimension in dimensions)
                {
                    double line=clsRCB_DimensionLayout.Get_Line_Y(dimension);
                    Check(isTop?line<dimension.y1:line>dimension.y1,"Horizontal DIM line uses the correct side for its steel layer");
                    Check(dimension.dim_side==(isTop?C.ENUM_SideValue.BottomRight:C.ENUM_SideValue.TopLeft),"Native DIM side matches its steel layer");
                    Check(Math.Abs(Math.Abs(line-dimension.y1)-(2*scale+2.5*scale))<.001,"DIM line retains the 2 mm foot plus one text height");
                    Check(dimension.text_string=="100"&&Math.Abs(dimension.x2-dimension.x1)==100&&dimension.dim_linear_factor==1,"DIM remains a real 100 mm measurement");
                    var preview=clsRCB_DimensionLayout.Create_Preview(dimension);
                    var label=preview.OfType<D.cSTR_DrawingText>().Single();
                    var glyph=Bounds(new D.KCS_DrawingObjectData{label},new clsRCB_PrimitiveClip(scale));
                    Check(isTop?glyph.Bottom<dimension.y1:glyph.Top>dimension.y1,"Common renderer positions the whole DIM label on the requested side");
                }
                var second=MakeRow(isTop?73:74,-100,4000,isTop?-650:650,scale,false,isTop);
                var pieces=new List<Row>{row,second};
                Arrange(pieces,scale);
                Arranger.GetMethod("Try_Arrange_Ex_Align_Main_Dimensions",Hidden).Invoke(null,new object[]{pieces,isTop});
                var aligned=pieces.SelectMany(item=>item.Item1.OfType<D.cSTR_DrawingDIM>()).Where(dim=>dim.type==C.ENUM_DrawingObjectType.Dimension_X).ToList();
                double outer=clsRCB_DimensionLayout.Get_Line_Y(aligned[0]);
                Check(aligned.All(dim=>Math.Abs(clsRCB_DimensionLayout.Get_Line_Y(dim)-outer)<.001),"Overlapping I pieces share one outer horizontal DIM line");
                Check(aligned.All(dim=>isTop?outer<dim.y1:outer>dim.y1),"Aligned I dimensions stay outside every body on the correct side");
            }
            if(scale==25)
            {
                var rows=new List<Row>{MakeRow(1,0,4000,150,scale,false,false),MakeRow(2,0,4000,500,scale,false,false),
                    MakeRow(3,0,4000,650,scale,false,false),MakeRow(4,0,4000,150,scale,false,false)};
                Arrange(rows,scale);
                var drawing=new D.KCS_DrawingObjectData();
                foreach(var row in rows)drawing.AddRange(row.Item1);
                Save(drawing,Path.Combine(directory,"after-bottom-dimensions.png"),scale,null);
            }
        }
    }

    [STAThread] static int Main(string[] args)
    {
        try
        {
            new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            kcs_common.clsKCS_Config.KCS_Config_Default();
            var config=new S.cSTR_Config_Settings();config.Set_Default();S.SYS_Config_Settings=config;
            bool before=args[1]=="before";
            PieceCases(args[0],before);
            if (!before) DimensionSides(args[0]);
            FullPipeline(args[0],before);
            SavedBeam(args[0],before);
            Console.WriteLine("PASS "+checks+" "+args[1]+" detached overlap checks");
            return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}




