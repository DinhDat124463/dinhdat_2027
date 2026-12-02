Imports System.Globalization
Imports System.IO
Imports kcs_drawingvisual.clsSYS_TYPE
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Serialization

''' <summary>Adapter JSON native qua pipe; giữ chính xác Rect và kiểu primitive, chỉ nhận các kiểu vẽ đã biết của DLL hiện hành.</summary>
Friend NotInheritable Class clsRCB_SplitWire
    ''' <summary>Dùng lại metadata contract thread-safe của Newtonsoft giữa các thông điệp, không giữ model hoặc serializer dùng chung.</summary>
    Private Shared ReadOnly NativeContracts As New Native_Contract_Resolver()
    Private Shared ReadOnly ProjectSplitContracts As New Native_Contract_Resolver(True)
    ''' <summary>Ghi thông điệp một dòng, không làm tròn tọa độ Decimal hoặc cung uốn Double.</summary>
    Friend Shared Function Write(Of T)(value As T) As String
        Return Write_Ex_Serialize(value, NativeContracts)
    End Function

    Friend Shared Function Write_Project_Split(value As clsRCB_SplitData.SplitResult) As String
        Return Write_Ex_Serialize(value, ProjectSplitContracts)
    End Function

    Private Shared Function Write_Ex_Serialize(Of T)(value As T, contracts As IContractResolver) As String
        Dim serializer = Create_Serializer(contracts)
        Using text As New StringWriter(CultureInfo.InvariantCulture), writer As New JsonTextWriter(text)
            serializer.Serialize(writer, value, GetType(T))
            Return text.ToString()
        End Using
    End Function

    ''' <summary>Đọc trực tiếp vào kiểu khai báo; không chuyển điểm Decimal qua JObject/Double.</summary>
    Friend Shared Function Read(Of T)(line As String) As T
        Return Read_Ex_Deserialize(Of T)(line, NativeContracts)
    End Function

    Friend Shared Function Read_Project_Split(payload As String) As clsRCB_SplitData.SplitResult
        Return Read_Ex_Deserialize(Of clsRCB_SplitData.SplitResult)(payload, ProjectSplitContracts)
    End Function

    Private Shared Function Read_Ex_Deserialize(Of T)(line As String, contracts As IContractResolver) As T
        If String.IsNullOrEmpty(line) Then Throw New InvalidOperationException("Worker chia kết thúc khi chưa trả kết quả.")
        Using text As New StringReader(line), reader As New JsonTextReader(text) With {.FloatParseHandling = FloatParseHandling.Decimal}
            Return Create_Serializer(contracts).Deserialize(Of T)(reader)
        End Using
    End Function

    ''' <summary>Tạo serializer riêng từng thông điệp để không chia sẻ trạng thái JSON giữa các kênh.</summary>
    Private Shared Function Create_Serializer(contracts As IContractResolver) As JsonSerializer
        Dim settings As New JsonSerializerSettings With {
            .TypeNameHandling = TypeNameHandling.Auto, .SerializationBinder = New Drawing_Binder(), .Culture = CultureInfo.InvariantCulture,
            .ObjectCreationHandling = ObjectCreationHandling.Replace, .PreserveReferencesHandling = PreserveReferencesHandling.Objects,
            .ContractResolver = contracts}
        settings.Converters.Add(New Bounds_Converter())
        Return JsonSerializer.Create(settings)
    End Function

    ''' <summary>Giữ profile đã nhập khi trao đổi model với worker, bỏ snapshot khỏi yêu cầu; tệp dự án dùng serializer riêng.</summary>
    Private NotInheritable Class Native_Contract_Resolver
        Inherits DefaultContractResolver
        Private ReadOnly _includeSplitContext As Boolean

        Public Sub New(Optional includeSplitContext As Boolean = False)
            _includeSplitContext = includeSplitContext
        End Sub

        ''' <summary>Bỏ cache lưu bền vững và ghi profile sau kiểu nhịp để setter Type_Beam khởi tạo mẫu trước khi đọc tọa độ đã lưu.</summary>
        Protected Overrides Function CreateProperty(member As Reflection.MemberInfo, memberSerialization As MemberSerialization) As JsonProperty
            Dim result = MyBase.CreateProperty(member, memberSerialization)
            If member.DeclaringType Is GetType(clsSYS_VAR.cSTR_Beam) AndAlso member.Name = NameOf(clsSYS_VAR.cSTR_Beam.SavedDrawing) Then result.Ignored = True
            If member.DeclaringType Is GetType(clsSYS_VAR.cSTR_RCB_BEAM) AndAlso member.Name = NameOf(clsSYS_VAR.cSTR_RCB_BEAM.List_Profile) Then result.Order = 1
            If _includeSplitContext Then
                If member.DeclaringType Is GetType(clsRCB_SplitData.SplitBeamLayout) AndAlso member.Name = NameOf(clsRCB_SplitData.SplitBeamLayout.SourceContext) Then
                    result.Ignored = False
                End If
                If member.DeclaringType Is GetType(clsRCB_SplitData.SplitSettings) AndAlso
                   (member.Name = NameOf(clsRCB_SplitData.SplitSettings.SpaceScale) OrElse member.Name = NameOf(clsRCB_SplitData.SplitSettings.GroupSectionsWithEachPart)) Then
                    result.Ignored = False
                End If
            End If
            Return result
        End Function
    End Class

    ''' <summary>Giới hạn metadata kiểu ở đúng tập primitive native, không nhận tên CLR tùy ý từ pipe.</summary>
    Private NotInheritable Class Drawing_Binder
        Implements ISerializationBinder
        ''' <summary>Tập kiểu native đã được preview hiện có hỗ trợ.</summary>
        Private Shared ReadOnly DrawingTypes As Type() = {
            GetType(cSTR_DrawingLine), GetType(cSTR_DrawingBlock), GetType(cSTR_DrawingBreakLine),
            GetType(cSTR_DrawingStructureElement_ConcreteColumn), GetType(cSTR_DrawingStructureElement_Rebar),
            GetType(cSTR_DrawingStructureElement_Stirrup_Round), GetType(cSTR_DrawingStructureElement_Stirrup_C),
            GetType(cSTR_DrawingStructureElement_RebarNode), GetType(cSTR_DrawingStructureElement_RebarTag_Type1),
            GetType(cSTR_DrawingStructureElement_STRIP), GetType(cSTR_DrawingPolyline), GetType(cSTR_DrawingPolygon),
            GetType(cSTR_DrawingHatch), GetType(cSTR_DrawingCircle), GetType(cSTR_DrawingLevelSymbol),
            GetType(cSTR_DrawingText), GetType(cSTR_DrawingLeader), GetType(cSTR_DrawingDIM)}

        ''' <summary>Chỉ khôi phục kiểu từ whitelist thuộc đúng assembly đã nạp.</summary>
        Public Function BindToType(assemblyName As String, typeName As String) As Type Implements ISerializationBinder.BindToType
            Dim result = DrawingTypes.FirstOrDefault(Function(item) item.FullName = typeName AndAlso item.Assembly.GetName().Name = assemblyName)
            If result Is Nothing Then Throw New JsonSerializationException("Kiểu native của worker chia không hợp lệ: " & typeName)
            Return result
        End Function

        ''' <summary>Ghi tên ngắn của đúng kiểu primitive được hỗ trợ; không cho đối tượng viewport/WPF tùy ý qua pipe.</summary>
        Public Sub BindToName(serializedType As Type, ByRef assemblyName As String, ByRef typeName As String) Implements ISerializationBinder.BindToName
            If Not DrawingTypes.Contains(serializedType) Then Throw New JsonSerializationException("Chưa hỗ trợ kiểu native của worker chia: " & serializedType.FullName)
            assemblyName = serializedType.Assembly.GetName().Name
            typeName = serializedType.FullName
        End Sub
    End Class

    ''' <summary>Tránh TypeConverter Rect rút ngắn chữ số khi truyền bounds; dùng bốn số Double round-trip hoặc mảng rỗng cho Empty.</summary>
    Private NotInheritable Class Bounds_Converter
        Inherits JsonConverter
        ''' <summary>Chỉ xử lý kiểu Rect dùng bởi khung/bounds của bản vẽ chia.</summary>
        Public Overrides Function CanConvert(objectType As Type) As Boolean
            Return objectType Is GetType(Rect)
        End Function
        ''' <summary>Ghi đủ bit Double theo định dạng invariant R, giữ cả bounds Empty.</summary>
        Public Overrides Sub WriteJson(writer As JsonWriter, value As Object, serializer As JsonSerializer)
            Dim bounds = DirectCast(value, Rect)
            writer.WriteStartArray()
            If Not bounds.IsEmpty Then
                For Each number In New Double() {bounds.X, bounds.Y, bounds.Width, bounds.Height}
                    writer.WriteValue(number.ToString("R", CultureInfo.InvariantCulture))
                Next
            End If
            writer.WriteEndArray()
        End Sub
        ''' <summary>Đọc đúng bốn giá trị đã ghi; từ chối frame thiếu hoặc dư tọa độ.</summary>
        Public Overrides Function ReadJson(reader As JsonReader, objectType As Type, existingValue As Object, serializer As JsonSerializer) As Object
            Dim values = serializer.Deserialize(Of List(Of String))(reader)
            If values.Count = 0 Then Return Rect.Empty
            If values.Count <> 4 Then Throw New JsonSerializationException("Bounds worker chia không hợp lệ.")
            Dim numbers = values.Select(Function(value) Double.Parse(value, CultureInfo.InvariantCulture)).ToArray()
            Return New Rect(numbers(0), numbers(1), numbers(2), numbers(3))
        End Function
    End Class
End Class
