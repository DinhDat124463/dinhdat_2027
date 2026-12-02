Imports System
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Collections.Generic
Imports Autodesk.AutoCAD.Runtime
Imports Autodesk.AutoCAD.DatabaseServices
Imports Autodesk.AutoCAD.Geometry
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_sanhop_core
Imports CadApp = Autodesk.AutoCAD.ApplicationServices.Application

Public Class NativeSmoke
    Private Shared ReadOnly folder As String = "D:\dinhdat_2027\Test\SanHop\20261125-autocad2023"
    Private Shared ReadOnly messages As New List(Of String)
    Private Shared Sub Check(value As Boolean, text As String)
        If Not value Then Throw New InvalidOperationException(text)
        messages.Add("PASS: " & text)
    End Sub
    Private Shared Function CountEntities() As Integer
        Dim db = CadApp.DocumentManager.MdiActiveDocument.Database
        Using tr = db.TransactionManager.StartOpenCloseTransaction()
            Return DirectCast(tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead), BlockTableRecord).Cast(Of ObjectId)().Count()
        End Using
    End Function

    <CommandMethod("SANHOPCADTEST", CommandFlags.Session)>
    Public Shared Sub Run()
        messages.Clear()
        Try
            Dim document = CadApp.DocumentManager.MdiActiveDocument
            File.AppendAllText(Path.Combine(folder,"stages.log"),"Before config" & Environment.NewLine)
            kcs_common.clsKCS_Config.File_Load_KCS_Config()
            File.AppendAllText(Path.Combine(folder,"stages.log"),"After config" & Environment.NewLine)
            Dim plugin = Assembly.LoadFrom(Path.Combine(folder, "AutoCAD2023\bin\kcs_sanhop_oda.dll"))
            Check(Not plugin.GetReferencedAssemblies().Any(Function(item) item.Name = "kcs_sanhop_app" OrElse item.Name = "kcs_common_oda"), "No App or ODA runtime assembly reference")
            Dim adapter = plugin.GetType("kcs_sanhop_app.molAutoCadDrawing", True)
            Dim insert = adapter.GetMethod("Insert_At_Point", BindingFlags.NonPublic Or BindingFlags.Static)
            Dim drawing As New KCS_DrawingObjectData()
            drawing.Add(New cSTR_DrawingLine With {.start_point=New cSTR_Point(0,0), .end_point=New cSTR_Point(1000,0), .layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_TEST"})
            Dim poly As New cSTR_DrawingPolyline With {.is_closed=True, .layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_TEST"}
            poly.points = New List(Of cSTR_Point) From {New cSTR_Point(0,0),New cSTR_Point(100,0),New cSTR_Point(100,100),New cSTR_Point(0,100)}
            poly.bulges.Add(0.4142135623730951)
            poly.bulges.Add(0)
            poly.bulges.Add(0)
            poly.bulges.Add(0)
            drawing.Add(poly)
            Dim polygon As New cSTR_DrawingPolygon With {.points=poly.points,.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_TEST"}
            drawing.Add(polygon)
            Dim members As New KCS_DrawingObjectData From {poly}
            drawing.Add(New cSTR_DrawingPlanBlock With {.block_name="SANHOP_TEST_BLOCK",.Members=Capture_Scan_Objects(members),.insertPoint=New cSTR_Point(300,300),.scale=1,.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_TEST"})
            Dim before = Newtonsoft.Json.JsonConvert.SerializeObject(Capture_Scan_Objects(drawing))
            Dim countBefore = CountEntities()
            Dim ucs = Matrix3d.Displacement(New Vector3d(100,200,0)) * Matrix3d.Rotation(0.4,Vector3d.ZAxis,Point3d.Origin)
            document.Editor.CurrentUserCoordinateSystem = ucs
            File.AppendAllText(Path.Combine(folder,"stages.log"),"Before native insert" & Environment.NewLine)
            Dim cadAssembly = Assembly.LoadFrom(Path.Combine(folder,"AutoCAD2023\bin\kcs_cad_core_acad2013_v3.dll"))
            Dim backend = Activator.CreateInstance(cadAssembly.GetType("kcs_cad_core.KCS_CadObject",True))
            File.AppendAllText(Path.Combine(folder,"stages.log"),"Created CAD backend" & Environment.NewLine)
            Dim inserted = CBool(insert.Invoke(Nothing, New Object(){document,drawing,New cSTR_Point(5000,6000),New Func(Of Boolean)(Function() False)}))
            Check(inserted AndAlso CountEntities()=countBefore+4,"Native line, bulged polyline, hatch and plan block inserted")
            Check(before=Newtonsoft.Json.JsonConvert.SerializeObject(Capture_Scan_Objects(drawing)),"Input data unchanged")
            Check(document.Editor.CurrentUserCoordinateSystem.Equals(ucs),"UCS restored")
            Using tr = document.Database.TransactionManager.StartOpenCloseTransaction()
                Dim space = DirectCast(tr.GetObject(document.Database.CurrentSpaceId,OpenMode.ForRead),BlockTableRecord)
                Dim curves = space.Cast(Of ObjectId)().Select(Function(id) TryCast(tr.GetObject(id,OpenMode.ForRead),Polyline)).Where(Function(item) item IsNot Nothing).ToList()
                Check(curves.Any(Function(item) Math.Abs(item.GetBulgeAt(0)-0.4142135623730951)<0.0000001),"Native bulge retained")
            End Using
            Dim afterInsert = CountEntities()
            Dim cancelled = CBool(insert.Invoke(Nothing, New Object(){document,drawing,New cSTR_Point(),New Func(Of Boolean)(Function() True)}))
            Check(Not cancelled AndAlso CountEntities()=afterInsert,"Cancellation rolls back all inserted entities")
            Dim broken As New KCS_DrawingObjectData From {drawing(0),New cSTR_DrawingBlock With {.block_name="SANHOP_MISSING_BLOCK",.insertPoint=New cSTR_Point(),.scale=1,.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_TEST"}}
            Dim failed As Boolean
            Try
                insert.Invoke(Nothing, New Object(){document,broken,New cSTR_Point(),New Func(Of Boolean)(Function() False)})
            Catch ex As TargetInvocationException
                failed=True
            End Try
            Check(failed AndAlso CountEntities()=afterInsert,"Unsupported/missing block fails with atomic rollback")
            Check(document.Database.TransactionManager.NumberOfActiveTransactions=0,"No native transactions leaked")
            Using document.LockDocument()
                document.Database.SaveAs(Path.Combine(folder,"native-smoke.dwg"),DwgVersion.Current)
            End Using
            messages.Add("ALL PASS")
            File.AppendAllText(Path.Combine(folder,"stages.log"),"Finished" & Environment.NewLine)
        Catch ex As System.Exception
            messages.Add("FAIL: " & ex.ToString())
        Finally
            File.WriteAllLines(Path.Combine(folder,"native-smoke.log"),messages)
        End Try
    End Sub

    <CommandMethod("SANHOPUITEST", CommandFlags.Session)>
    Public Shared Sub RunUi()
        Try
            File.AppendAllText(Path.Combine(folder,"stages.log"),"Before config" & Environment.NewLine)
            kcs_common.clsKCS_Config.File_Load_KCS_Config()
            File.AppendAllText(Path.Combine(folder,"stages.log"),"After config" & Environment.NewLine)
            Dim plugin = Assembly.LoadFrom(Path.Combine(folder,"AutoCAD2023\bin\kcs_sanhop_oda.dll"))
            Dim type = plugin.GetType("kcs_sanhop_app.MainWindow",True)
            Dim constructor = type.GetConstructor(BindingFlags.NonPublic Or BindingFlags.Instance,Nothing,New Type(){GetType(String),GetType(Boolean)},Nothing)
            Dim host=DirectCast(Activator.CreateInstance(plugin.GetType("kcs_sanhop_app.clsAutoCadDrawingHost",True)),ISanHopDrawingHost)
            Dim view = DirectCast(Activator.CreateInstance(type,New Object(){host}),System.Windows.Window)
            If Not view.Title.Contains("AutoCAD 2023") Then Throw New InvalidOperationException("Wrong CAD window title")
            Dim cadMenu=DirectCast(view.FindName("btnConnectCad"),System.Windows.Controls.MenuItem)
            If Not CStr(cadMenu.Header).Contains("AutoCAD") Then Throw New InvalidOperationException("Wrong CAD menu")
            Dim root = DirectCast(view.Content,System.Windows.FrameworkElement)
            root.Measure(New System.Windows.Size(1280,760))
            root.Arrange(New System.Windows.Rect(0,0,1280,760))
            root.UpdateLayout()
            Dim bitmap As New System.Windows.Media.Imaging.RenderTargetBitmap(1280,760,96,96,System.Windows.Media.PixelFormats.Pbgra32)
            bitmap.Render(root)
            Dim encoder As New System.Windows.Media.Imaging.PngBitmapEncoder()
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap))
            Using stream = File.Create(Path.Combine(folder,"cad-ui.png"))
                encoder.Save(stream)
            End Using
            File.WriteAllText(Path.Combine(folder,"ui-smoke.log"),"PASS: MainWindow and shared UI resources instantiated from CAD DLL.")
        Catch ex As System.Exception
            File.WriteAllText(Path.Combine(folder,"ui-smoke.log"),ex.ToString())
        End Try
    End Sub

    <CommandMethod("SANHOPHOSTTEST", CommandFlags.Session)>
    Public Shared Sub RunHost()
        messages.Clear()
        Dim view As New System.Windows.Window With {.Width=200,.Height=100,.ShowInTaskbar=False,.ShowActivated=False,.Opacity=0}
        Dim host As ISanHopDrawingHost = Nothing
        Try
            Dim document = CadApp.DocumentManager.MdiActiveDocument
            Dim plugin = Assembly.LoadFrom(Path.Combine(folder,"AutoCAD2023\bin\kcs_sanhop_oda.dll"))
            host = DirectCast(Activator.CreateInstance(plugin.GetType("kcs_sanhop_app.clsAutoCadDrawingHost",True)),ISanHopDrawingHost)
            view.IsEnabled = False
            view.Show()
            host.Show_Document(view)
            Dim errors As New List(Of String)
            Dim before = CountEntities()
            Dim config = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
            Dim ucs = document.Editor.CurrentUserCoordinateSystem
            Dim scanTask = System.Threading.Tasks.Task.Run(Function() host.Scan_Data(errors,Nothing,KCS_SelectMode.byWindow))
            Dim dispatcherFrame As New System.Windows.Threading.DispatcherFrame()
            scanTask.ContinueWith(Sub(completed) view.Dispatcher.BeginInvoke(New Action(Sub() dispatcherFrame.Continue=False)))
            If Not scanTask.IsCompleted Then System.Windows.Threading.Dispatcher.PushFrame(dispatcherFrame)
            Dim scan = scanTask.GetAwaiter().GetResult()
            Check(errors.Count=0 AndAlso scan IsNot Nothing AndAlso scan.Count>0,"Host scan native window returns drawing data; errors=" & String.Join(" | ",errors) & "; count=" & If(scan Is Nothing,-1,scan.Count))
            Check(CountEntities()=before,"Scanning leaves DWG entities unchanged")
            Check(document.Editor.CurrentUserCoordinateSystem.Equals(ucs),"Scan restores UCS")
            Check(config=kcs_common.clsKCS_Config.KCS_Config_Get_to_String(),"Scan restores KCS drawing config")
            document.Editor.CurrentUserCoordinateSystem = Matrix3d.Identity
            document.Editor.Regen()
            Dim layer = host.Pick_Layer(errors)
            Check(errors.Count=0 AndAlso layer="SANHOP_TEST","Native layer picking through WPF host; layer=" & layer & "; errors=" & String.Join(" | ",errors))
            Dim drawing As New KCS_DrawingObjectData From {New cSTR_DrawingLine With {.start_point=New cSTR_Point(),.end_point=New cSTR_Point(100,0),.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_HOST"}}
            Check(host.Insert_Data(drawing,errors) AndAlso errors.Count=0 AndAlso CountEntities()=before+1,"Native insertion point through WPF host")
            Check(host.Save_Drawing(Path.Combine(folder,"host-save.dwg"),errors) AndAlso errors.Count=0,"Save DWG through host contract")
            host.Dispose()
            Check(CadApp.DocumentManager.MdiActiveDocument Is document,"Disposing host keeps CAD document open")
            Check(document.Database.TransactionManager.NumberOfActiveTransactions=0,"Host leaves no active transactions")
            messages.Add("ALL PASS")
        Catch ex As System.Exception
            messages.Add("FAIL: " & ex.ToString())
        Finally
            If host IsNot Nothing Then host.Dispose()
            view.Close()
            File.WriteAllLines(Path.Combine(folder,"host-smoke.log"),messages)
        End Try
    End Sub


    <CommandMethod("SANHOPDETAILTEST", CommandFlags.Session)>
    Public Shared Sub RunDetails()
        messages.Clear()
        Try
            Dim doc = CadApp.DocumentManager.MdiActiveDocument
            Dim db = doc.Database
            Dim plugin = Assembly.LoadFrom(Path.Combine(folder,"AutoCAD2023\bin\kcs_sanhop_oda.dll"))
            Dim adapter = plugin.GetType("kcs_sanhop_app.molAutoCadDrawing",True)
            Dim insert = adapter.GetMethod("Insert_At_Point",BindingFlags.Static Or BindingFlags.NonPublic)
            Dim frame As New cSTR_DrawingTitleBlockReference With {.insertPoint=New cSTR_Point(9000,0),.block_name="SANHOP_TITLE_TEST"}
            Using doc.LockDocument()
                Using tr = db.TransactionManager.StartTransaction()
                    Dim table = DirectCast(tr.GetObject(db.BlockTableId,OpenMode.ForWrite),BlockTable)
                    Dim definition As New BlockTableRecord With {.Name=frame.block_name}
                    table.Add(definition)
                    tr.AddNewlyCreatedDBObject(definition,True)
                    Dim line As New Line(Point3d.Origin,New Point3d(420,0,0))
                    definition.AppendEntity(line)
                    tr.AddNewlyCreatedDBObject(line,True)
                    Dim att As New AttributeDefinition With {.Tag="TITLE",.TextString="Original",.Position=New Point3d(10,10,0),.Height=5}
                    definition.AppendEntity(att)
                    tr.AddNewlyCreatedDBObject(att,True)
                    Dim space = DirectCast(tr.GetObject(db.CurrentSpaceId,OpenMode.ForWrite),BlockTableRecord)
                    Dim reference As New BlockReference(New Point3d(9000,0,0),definition.ObjectId)
                    space.AppendEntity(reference)
                    tr.AddNewlyCreatedDBObject(reference,True)
                    Dim value As New AttributeReference()
                    value.SetAttributeFromBlock(att,reference.BlockTransform)
                    value.TextString="Original"
                    reference.AttributeCollection.AppendAttribute(value)
                    tr.AddNewlyCreatedDBObject(value,True)
                    frame.handle=reference.Handle.ToString()
                    tr.Commit()
                End Using
            End Using
            Dim before=CountEntities()
            adapter.GetMethod("Scan_Data_Ex_Save_Title_Block",BindingFlags.Static Or BindingFlags.NonPublic).Invoke(Nothing,New Object(){doc,frame})
            Check(Not String.IsNullOrWhiteSpace(frame.NativeDrawing) AndAlso CountEntities()=before,"Title block cloned without changing source entities")
            frame.attribute=New kcs_common.clsKCS_DATA_Tag_v3.KCS_DATA_Tag_Object()
            frame.attribute.Add("TITLE","SanHop 2023")
            frame.insertPoint=New cSTR_Point(0,1000)
            Dim drawing As New KCS_DrawingObjectData From {frame}
            drawing.Add(New cSTR_DrawingText With {.text_string="SanHop text",.insertPoint=New cSTR_Point(),.height=20,.width_factor=0.8,.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_DETAIL"})
            drawing.Add(New cSTR_DrawingDIM With {.type=ENUM_DrawingObjectType.Dimension_X,.x1=0,.x2=1000,.y1=0,.y2=0,.dim_foot=-100,.dim_scale=25,.dim_text_height=25,.dim_linear_factor=1,.layer=ENUM_DrawingObjectLayer.byName,.layer_cad="SANHOP_DETAIL"})
            Dim ok=CBool(insert.Invoke(Nothing,New Object(){doc,drawing,New cSTR_Point(10000,6000),New Func(Of Boolean)(Function() False)}))
            Check(ok AndAlso CountEntities()=before+3,"Native title block, text and dimension inserted")
            Using tr=db.TransactionManager.StartOpenCloseTransaction()
                Dim space=DirectCast(tr.GetObject(db.CurrentSpaceId,OpenMode.ForRead),BlockTableRecord)
                Dim entities=space.Cast(Of ObjectId)().Select(Function(id) DirectCast(tr.GetObject(id,OpenMode.ForRead),Entity)).ToList()
                Dim reference=entities.OfType(Of BlockReference)().Single(Function(item) item.Position.DistanceTo(New Point3d(10000,7000,0))<0.001)
                Dim value=DirectCast(tr.GetObject(reference.AttributeCollection.Cast(Of ObjectId)().Single(),OpenMode.ForRead),AttributeReference)
                Check(value.TextString="SanHop 2023","Title block insertion position and attribute retained")
                Dim text=entities.OfType(Of DBText)().Single(Function(item) item.TextString="SanHop text")
                Check(Math.Abs(text.WidthFactor-0.8)<0.001 AndAlso text.Layer="SANHOP_DETAIL","Text width and named layer retained")
                Dim dimension=entities.OfType(Of Dimension)().Single()
                Check(Math.Abs(dimension.Dimtxt-25)<0.001,"Dimension text height retained")
            End Using
            Check(db.TransactionManager.NumberOfActiveTransactions=0,"Title block and details leave no active transactions")
            messages.Add("ALL PASS")
        Catch ex As System.Exception
            messages.Add("FAIL: " & ex.ToString())
        Finally
            File.WriteAllLines(Path.Combine(folder,"detail-smoke.log"),messages)
        End Try
    End Sub

End Class
