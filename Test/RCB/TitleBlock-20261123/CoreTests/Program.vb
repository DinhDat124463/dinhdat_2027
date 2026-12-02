Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsKCS_DATA_Tag_v3
Imports kcs_common.clsFunc_JSON
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.molFunc_RCB_TitleBlock
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Module Program
    Private Const OriginX As Decimal = 10000.123456789D
    Private Const OriginY As Decimal = 20000.987654321D
    Private Const SourceScale As Decimal = 25D
    Private ReadOnly results As New List(Of Object)()
    Private outputDirectory As String
    Private failureCount As Integer

    <STAThread>
    Sub Main(args As String())
        outputDirectory = Path.GetFullPath(If(args.Length > 0, args(0), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "results")))
        Directory.CreateDirectory(outputDirectory)
        Run_Case("A3 shifted WCS and T-junction recognition", AddressOf Check_Automatic_Region)
        Run_Case("Closed-cell picks use source coordinates", AddressOf Check_Closed_Cells)
        Run_Case("Boundary pick rejected without mutation", AddressOf Check_Boundary)
        Run_Case("Manual rectangle and concave polygon", AddressOf Check_Manual_Regions)
        Run_Case("Invalid polygons rejected", AddressOf Check_Invalid_Polygons)
        Run_Case("Wrong paper aspect rejected", AddressOf Check_Wrong_Paper)
        Run_Case("ATT tags and duplicate field validation", AddressOf Check_Tags)
        Run_Case("Two ATT blocks rejected", AddressOf Check_Two_Blocks)
        Run_Case("Native DIM Decimal and ATT preservation", AddressOf Check_Native_Data)
        Run_Case("Render uses source WCS and preview-only overlays", AddressOf Check_Render)
        Run_Case("Paper change preserves source and regions", AddressOf Check_Page_Change)
        Run_Case("Snap endpoints remain in WCS", AddressOf Check_Snap)
        Run_Case("Old project without TitleBlock opens", AddressOf Check_Old_Project)
        Run_Case("New project saves and reopens title block", AddressOf Check_Project_Roundtrip)
        Run_Case("Malformed source rejected by project loader", AddressOf Check_Bad_Project)
        Dim report = New With {.ProductAssembly = GetType(cSTR_RCB_TitleBlockData).Assembly.Location,
                               .ProductVersion = File.GetLastWriteTimeUtc(GetType(cSTR_RCB_TitleBlockData).Assembly.Location),
                               .Cases = results.Count, .Passed = results.Count - failureCount, .Failed = failureCount, .Results = results}
        File.WriteAllText(Path.Combine(outputDirectory, "results.json"), JsonConvert.SerializeObject(report, Formatting.Indented))
        Console.WriteLine($"Cases={results.Count}; Passed={results.Count - failureCount}; Failed={failureCount}")
        Environment.ExitCode = failureCount
    End Sub

    Private Sub Run_Case(name As String, work As Action)
        Try
            work()
            results.Add(New With {.Name = name, .Passed = True, .Error = ""})
            Console.WriteLine("PASS " & name)
        Catch ex As Exception
            failureCount += 1
            results.Add(New With {.Name = name, .Passed = False, .Error = ex.ToString()})
            Console.WriteLine("FAIL " & name & ": " & ex.Message)
        End Try
    End Sub

    Private Sub Require(condition As Boolean, message As String)
        If Not condition Then Throw New Exception(message)
    End Sub

    Private Sub Near(actual As Decimal, expected As Decimal, label As String, Optional tolerance As Decimal = 0.000001D)
        Require(Math.Abs(actual - expected) <= tolerance, label & ": expected " & expected & ", actual " & actual)
    End Sub

    Private Function World(x As Decimal, y As Decimal) As cSTR_Point
        Return New cSTR_Point(OriginX + x * SourceScale, OriginY + y * SourceScale)
    End Function

    Private Sub Add_Line(drawing As KCS_DrawingObjectData, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal)
        drawing.Add(New cSTR_DrawingLine With {.start_point = World(x1, y1), .end_point = World(x2, y2), .layer_cad = "TITLE_FRAME"})
    End Sub

    Private Sub Add_Rectangle(drawing As KCS_DrawingObjectData, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal)
        Add_Line(drawing, x1, y1, x2, y1)
        Add_Line(drawing, x2, y1, x2, y2)
        Add_Line(drawing, x2, y2, x1, y2)
        Add_Line(drawing, x1, y2, x1, y1)
    End Sub

    Private Function Fixture(Optional withTags As Boolean = False) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        Add_Rectangle(drawing, 0, 0, 420, 297)
        Add_Rectangle(drawing, 10, 10, 410, 287)
        Add_Line(drawing, 10, 60, 410, 60)
        Add_Line(drawing, 10, 35, 410, 35)
        Add_Line(drawing, 250, 10, 250, 60)
        drawing.Add(New cSTR_DrawingDIM With {.x1 = CDbl(OriginX + 20D * SourceScale), .y1 = CDbl(OriginY + 90D * SourceScale),
                    .x2 = CDbl(OriginX + 80D * SourceScale), .y2 = CDbl(OriginY + 90D * SourceScale), .text_string = "1500",
                    .dim_foot = 123.25R, .dim_linear_factor = 1R, .value_list = New List(Of Decimal) From {11.123456789012345678D, 123.987654321098765432D}})
        If withTags Then drawing.Add(Block_With_Tags())
        Return drawing
    End Function

    Private Function Block_With_Tags() As cSTR_DrawingBlock
        Dim tags As New KCS_DATA_Tag_Object()
        tags.Add("NAME", "Tên gốc")
        tags.Add("NUMBER", "S-001")
        Dim dynamics As New KCS_DATA_Tag_Object()
        dynamics.Add("Width", 420D)
        Return New cSTR_DrawingBlock With {.block_name = "TITLE_A3", .insertPoint = World(0, 0), .scale = 25R, .attribute = tags, .dynamic = dynamics}
    End Function

    Private Function Valid_Title(Optional withTags As Boolean = False) As cSTR_RCB_TitleBlockData
        Dim errors As New List(Of String)()
        Dim result = Build_Title_Block(Fixture(withTags), ENUM_PageSize.A3, errors)
        Require(result IsNot Nothing, "Build failed: " & String.Join(" | ", errors))
        result.SourceName = "fixture-title.dwg"
        Require(Validate_Title_Block(result, errors), "Validation failed: " & String.Join(" | ", errors))
        Return result
    End Function

    Private Sub Check_Automatic_Region()
        Dim data = Valid_Title()
        Near(data.SourceBounds.X1, OriginX, "Source origin X")
        Near(data.SourceBounds.Y1, OriginY, "Source origin Y")
        Near(data.Config.outer_frame.X2, 420D, "Paper width")
        Near(data.Config.outer_frame.Y2, 297D, "Paper height")
        Near(data.Config.drawing_space.X1, 10D, "Space left")
        Near(data.Config.drawing_space.Y1, 60D, "Space bottom")
        Near(data.Config.drawing_space.X2, 410D, "Space right")
        Near(data.Config.drawing_space.Y2, 287D, "Space top")
    End Sub

    Private Sub Check_Closed_Cells()
        Dim data = Valid_Title()
        Dim errors As New List(Of String)()
        Dim named = Set_Title_Block_Region(data, "tbv_space", New List(Of cSTR_Point) From {World(100, 45)}, errors, True)
        Require(named IsNot Nothing, String.Join(" | ", errors))
        Near(named.Config.tbv_space.X1, 10D, "Name cell left")
        Near(named.Config.tbv_space.X2, 250D, "Name cell right")
        Near(named.Config.tbv_space.Y1, 35D, "Name cell bottom")
        Near(named.Config.tbv_space.Y2, 60D, "Name cell top")
        Dim numbered = Set_Title_Block_Region(named, "sbv_space", New List(Of cSTR_Point) From {World(330, 45)}, errors, True)
        Require(numbered IsNot Nothing, String.Join(" | ", errors))
        Near(numbered.Config.sbv_space.X1, 250D, "Number cell left")
        Near(numbered.Config.sbv_space.X2, 410D, "Number cell right")
        Require(Validate_Title_Block(numbered, errors), String.Join(" | ", errors))
    End Sub

    Private Sub Check_Boundary()
        Dim data = Valid_Title()
        Dim before = JsonConvert.SerializeObject(data)
        Dim errors As New List(Of String) From {"stale"}
        Dim result = Set_Title_Block_Region(data, "drawing_space", New List(Of cSTR_Point) From {World(10, 60)}, errors, True)
        Require(result Is Nothing AndAlso errors.Count > 0, "Boundary should fail")
        Require(Not errors.Contains("stale"), "Errors must reset per operation")
        Require(before = JsonConvert.SerializeObject(data), "Rejected pick mutated draft")
    End Sub

    Private Sub Check_Manual_Regions()
        Dim data = Valid_Title()
        Dim errors As New List(Of String)()
        Dim rec = Set_Title_Block_Region(data, "drawing_space", New List(Of cSTR_Point) From {World(20, 70), World(190, 70), World(190, 150), World(20, 150)}, errors)
        Require(rec IsNot Nothing AndAlso Validate_Title_Block(rec, errors), String.Join(" | ", errors))
        Near(rec.Config.drawing_space.Get_Dx(), 170D, "REC width")
        Near(rec.Config.drawing_space.Get_Dy(), 80D, "REC height")
        Dim concave = Set_Title_Block_Region(data, "drawing_space", New List(Of cSTR_Point) From {World(20, 70), World(190, 70), World(190, 90), World(120, 90), World(120, 150), World(20, 150)}, errors)
        Require(concave IsNot Nothing AndAlso Validate_Title_Block(concave, errors), String.Join(" | ", errors))
        Require(concave.DrawingSpaceContour.Count = 6, "Concave contour replaced by bbox")
        Near(concave.DrawingSpaceContour(3).X, 120D, "Concave inner corner X")
        Near(concave.DrawingSpaceContour(3).Y, 90D, "Concave inner corner Y")
    End Sub

    Private Sub Check_Invalid_Polygons()
        Dim data = Valid_Title()
        Dim cases As New List(Of List(Of cSTR_Point)) From {
            New List(Of cSTR_Point) From {World(20, 70), World(100, 150), World(20, 150), World(100, 70)},
            New List(Of cSTR_Point) From {World(20, 70), World(100, 70), World(100, 150), World(20, 70), World(20, 150)},
            New List(Of cSTR_Point) From {World(20, 70), World(50, 70), World(80, 70)},
            New List(Of cSTR_Point) From {World(-1, 70), World(100, 70), World(100, 150), World(-1, 150)}}
        For index = 0 To cases.Count - 1
            Dim errors As New List(Of String)()
            Dim result = Set_Title_Block_Region(data, "drawing_space", cases(index), errors)
            Require(result Is Nothing AndAlso errors.Count > 0, "Invalid polygon accepted: " & index)
        Next
    End Sub

    Private Sub Check_Wrong_Paper()
        Dim drawing As New KCS_DrawingObjectData()
        Add_Rectangle(drawing, 0, 0, 400, 100)
        Dim errors As New List(Of String)()
        Require(Build_Title_Block(drawing, ENUM_PageSize.A3, errors) Is Nothing AndAlso errors.Count > 0, "Wrong aspect stretched to paper")
    End Sub

    Private Sub Check_Tags()
        Dim data = Valid_Title(True)
        Dim errors As New List(Of String)()
        Dim tags = Get_Title_Block_Tags(data, errors)
        Require(tags.SequenceEqual(New String() {"NAME", "NUMBER"}), "Unexpected ATT tags")
        data.DrawingNameTag = "NAME"
        data.DrawingNumberTag = "NUMBER"
        Require(Validate_Title_Block(data, errors), String.Join(" | ", errors))
        data.DrawingNumberTag = "name"
        Require(Not Validate_Title_Block(data, errors), "Same tag assigned to both fields")
        data.DrawingNumberTag = "MISSING"
        Require(Not Validate_Title_Block(data, errors), "Unknown ATT tag accepted")
    End Sub

    Private Sub Check_Two_Blocks()
        Dim drawing = Fixture(True)
        drawing.Add(Block_With_Tags())
        Dim errors As New List(Of String)()
        Require(Build_Title_Block(drawing, ENUM_PageSize.A3, errors) Is Nothing AndAlso errors.Count > 0, "Ambiguous ATT blocks accepted")
    End Sub

    Private Sub Check_Native_Data()
        Dim drawing = Fixture(True)
        Dim original = JToken.FromObject(drawing)
        Dim errors As New List(Of String)()
        Dim data = Build_Title_Block(drawing, ENUM_PageSize.A3, errors)
        Require(data IsNot Nothing, String.Join(" | ", errors))
        Require(JToken.DeepEquals(original, JToken.FromObject(drawing)), "Input changed by build")
        Dim restored = Get_Title_Block_Source(data)
        Require(restored.Count = drawing.Count, "Native source count differs")
        Require(restored.OfType(Of cSTR_DrawingDIM)().Count() = 1, "DIM was flattened")
        Dim dimension = restored.OfType(Of cSTR_DrawingDIM)().Single()
        Require(dimension.text_string = "1500", "DIM override lost")
        Require(dimension.value_list(0) = 11.123456789012345678D, "Decimal DIM value rounded")
        Require(restored.OfType(Of cSTR_DrawingLine)().First().start_point.X = OriginX, "Decimal origin rounded")
        Require(CStr(restored.OfType(Of cSTR_DrawingBlock)().Single().attribute("NAME")) = "Tên gốc", "ATT value changed")
        restored.OfType(Of cSTR_DrawingLine)().First().start_point.X = -123D
        Require(Get_Title_Block_Source(data).OfType(Of cSTR_DrawingLine)().First().start_point.X = OriginX, "Source copy shares mutable points")
    End Sub

    Private Sub Check_Render()
        Dim data = Valid_Title()
        data.DrawPlotterDiagonal = True
        Dim before = JsonConvert.SerializeObject(data)
        Dim rendered = Render_Title_Block(data)
        Dim source = Get_Title_Block_Source(data)
        Require(rendered.Count = source.Count + 2, "Expected one region overlay and one plotter guide")
        Dim overlay = rendered.OfType(Of cSTR_DrawingPolygon)().Single()
        Require(overlay.is_NotForCAD, "Preview polygon would leak into CAD")
        Near(overlay.points.Min(Function(p) p.X), OriginX + 10D * SourceScale, "Overlay WCS left")
        Near(overlay.points.Min(Function(p) p.Y), OriginY + 60D * SourceScale, "Overlay WCS bottom")
        Require(rendered.Last().is_NotForCAD, "Plotter preview guide should be preview-only")
        Require(before = JsonConvert.SerializeObject(data), "Render mutated model")
    End Sub

    Private Sub Check_Page_Change()
        Dim data = Valid_Title(True)
        data.DrawingNameTag = "NAME"
        data.DrawingNumberTag = "NUMBER"
        data.DrawPlotterDiagonal = True
        Dim errors As New List(Of String)()
        Dim changed = Change_Title_Block_Page(data, ENUM_PageSize.A2, errors)
        Require(changed IsNot Nothing AndAlso Validate_Title_Block(changed, errors), String.Join(" | ", errors))
        Near(changed.Config.outer_frame.X2, 594D, "A2 width")
        Near(changed.Config.drawing_space.X1, 10D * 594D / 420D, "A2 space left")
        Require(changed.SourceName = data.SourceName AndAlso changed.DrawingNumberTag = "NUMBER" AndAlso changed.DrawPlotterDiagonal, "Metadata lost on paper change")
        Require(changed.SourceDrawingJson = data.SourceDrawingJson, "Source rewritten on paper change")
        Near(data.Config.outer_frame.X2, 420D, "Original mutated on paper change")
    End Sub

    Private Sub Check_Snap()
        Dim points = Get_Title_Block_Snap_Points(Valid_Title())
        Require(points.Any(Function(point) point.X = OriginX AndAlso point.Y = OriginY), "Outer origin snap missing")
        Require(points.Any(Function(point) point.X = OriginX + 250D * SourceScale AndAlso point.Y = OriginY + 60D * SourceScale), "T-junction endpoint missing")
        Require(points.Select(Function(point) Tuple.Create(point.X, point.Y)).Distinct().Count() = points.Count, "Duplicate snap points")
    End Sub

    Private Sub Check_Old_Project()
        Dim fileName = Path.Combine(outputDirectory, "old-no-title.rcb26")
        File.WriteAllText(fileName, "{""Version"":1,""Name"":""Old project"",""Floors"":[]}")
        Dim project As cSTR_Project = Nothing
        Dim errors As New List(Of String)()
        Require(clsRCB_ProjectStore.Try_Load(fileName, project, errors), String.Join(" | ", errors))
        Require(project.TitleBlock Is Nothing, "Old file fabricated a title block")
    End Sub

    Private Sub Check_Project_Roundtrip()
        Dim data = Valid_Title(True)
        data.DrawingNameTag = "NAME"
        data.DrawingNumberTag = "NUMBER"
        Dim project As New cSTR_Project With {.Name = "Titleblock test", .TitleBlock = data}
        Dim fileName = Path.Combine(outputDirectory, "new-title.rcb26")
        File.WriteAllText(fileName, JSON_Convert_Class_to_String(project))
        Dim before = File.ReadAllText(fileName)
        Dim loaded As cSTR_Project = Nothing
        Dim errors As New List(Of String)()
        Require(clsRCB_ProjectStore.Try_Load(fileName, loaded, errors), String.Join(" | ", errors))
        Require(loaded.TitleBlock.SourceName = "fixture-title.dwg", "SourceName lost")
        Require(loaded.TitleBlock.SourceDrawingJson = data.SourceDrawingJson, "Native payload changed in project")
        Require(loaded.TitleBlock.DrawingNumberTag = "NUMBER", "Selected ATT tag lost")
        Near(loaded.TitleBlock.Config.drawing_space.Y1, 60D, "Stored drawing-space bottom")
        Require(File.ReadAllText(fileName) = before, "Opening project rewrote file")
        Require(Get_Title_Block_Source(loaded.TitleBlock).OfType(Of cSTR_DrawingDIM)().Single().value_list(0) = 11.123456789012345678D, "Native Decimal lost through project")
    End Sub

    Private Sub Check_Bad_Project()
        Dim project As New cSTR_Project With {.TitleBlock = Valid_Title()}
        project.TitleBlock.SourceDrawingJson = "not-json"
        Dim fileName = Path.Combine(outputDirectory, "bad-title.rcb26")
        File.WriteAllText(fileName, JSON_Convert_Class_to_String(project))
        Dim loaded As cSTR_Project = Nothing
        Dim errors As New List(Of String)()
        Require(Not clsRCB_ProjectStore.Try_Load(fileName, loaded, errors) AndAlso loaded Is Nothing AndAlso errors.Count > 0, "Corrupt title block was accepted")
    End Sub
End Module