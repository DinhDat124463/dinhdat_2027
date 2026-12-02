Imports System.Threading.Tasks
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Serialization
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chuẩn bị metadata JSON dùng chung với renderer trong lúc tạo giao diện; không đọc model, khởi tạo control hoặc chạy phép dựng/kiểm tra hình học.</summary>
Friend NotInheritable Class clsRCB_RenderPreparation
    ''' <summary>Mỗi tiến trình chỉ có một lượt chuẩn bị; lỗi tùy chọn được trả trong kết quả, không làm thay đổi đường render thật.</summary>
    Private Shared ReadOnly _preparation As New Lazy(Of Task(Of List(Of String)))(Function() Task.Run(AddressOf Prepare_Ex_Contracts))

    ''' <summary>Bắt đầu công việc metadata không phụ thuộc WPF trên ThreadPool; caller không chờ và không trì hoãn phép kiểm tra model.</summary>
    Friend Shared Function Prepare() As Task(Of List(Of String))
        Return _preparation.Value
    End Function

    ''' <summary>Chỉ làm sẵn contract của resolver mặc định dùng ConcurrentDictionary; duyệt các kiểu DTO được JSON sử dụng, bỏ DependencyObject/Delegate và không tạo đối tượng nghiệp vụ.</summary>
    Private Shared Function Prepare_Ex_Contracts() As List(Of String)
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Try
            Dim resolver = JsonSerializer.CreateDefault().ContractResolver
            If resolver.GetType() IsNot GetType(DefaultContractResolver) Then Return msg_error
            Dim pending As New Queue(Of Type)(New Type() {
                GetType(cSTR_RCB_INFO), GetType(cSTR_Config_Settings), GetType(cSTR_RBS_NoteSettingsFile),
                GetType(cSTR_DrawingLine), GetType(cSTR_DrawingBlock), GetType(cSTR_DrawingBreakLine),
                GetType(cSTR_DrawingStructureElement_ConcreteColumn), GetType(cSTR_DrawingStructureElement_Rebar),
                GetType(cSTR_DrawingStructureElement_Stirrup_Round), GetType(cSTR_DrawingStructureElement_Stirrup_C),
                GetType(cSTR_DrawingStructureElement_RebarNode), GetType(cSTR_DrawingStructureElement_RebarTag_Type1),
                GetType(cSTR_DrawingStructureElement_STRIP), GetType(cSTR_DrawingPolyline), GetType(cSTR_DrawingPolygon),
                GetType(cSTR_DrawingHatch), GetType(cSTR_DrawingCircle), GetType(cSTR_DrawingLevelSymbol),
                GetType(cSTR_DrawingText), GetType(cSTR_DrawingLeader), GetType(cSTR_DrawingDIM)})
            Dim visited As New HashSet(Of Type)()
            While pending.Count > 0
                Dim dataType = pending.Dequeue()
                If dataType Is Nothing OrElse Not visited.Add(dataType) Then Continue While
                If GetType(System.Windows.DependencyObject).IsAssignableFrom(dataType) OrElse GetType([Delegate]).IsAssignableFrom(dataType) Then Continue While
                Dim contract = resolver.ResolveContract(dataType)
                Dim objectContract = TryCast(contract, JsonObjectContract)
                If objectContract IsNot Nothing Then
                    For Each member In objectContract.Properties
                        If Not member.Ignored AndAlso member.Readable AndAlso member.PropertyType IsNot Nothing Then pending.Enqueue(member.PropertyType)
                    Next
                ElseIf TypeOf contract Is JsonArrayContract Then
                    pending.Enqueue(DirectCast(contract, JsonArrayContract).CollectionItemType)
                ElseIf TypeOf contract Is JsonDictionaryContract Then
                    Dim dictionary = DirectCast(contract, JsonDictionaryContract)
                    pending.Enqueue(dictionary.DictionaryKeyType)
                    pending.Enqueue(dictionary.DictionaryValueType)
                End If
            End While
        Catch ex As Exception
            msg_error.Add("Không chuẩn bị trước được metadata render: " & ex.Message)
        End Try
        Return msg_error
    End Function
End Class
