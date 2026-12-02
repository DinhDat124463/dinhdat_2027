Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Cô lập các biến tạm của renderer RCB/RBS và khôi phục chúng khi kết thúc, kể cả khi kiểm tra hoặc dựng hình phát sinh lỗi.</summary>
Friend NotInheritable Class clsRCB_RenderContext
    Implements IDisposable

    Friend Const Framed_Note_Height_On_Paper As Decimal = 2.5D
    Private ReadOnly _previousPaperTextHeight As Decimal

    ''' <summary>Model dầm thuộc ngữ cảnh trước khi dựng.</summary>
    Private ReadOnly _previousBeam As cSTR_RCB_INFO
    ''' <summary>Thiết lập RCB thuộc ngữ cảnh trước khi dựng.</summary>
    Private ReadOnly _previousSettings As cSTR_Config_Settings
    ''' <summary>Mẫu ghi chú thuộc ngữ cảnh trước khi dựng.</summary>
    Private ReadOnly _previousNoteSettings As cSTR_RBS_NoteSettingsFile
    ''' <summary>Bản vẽ mặt đứng đang được caller giữ trước lượt mới.</summary>
    Private ReadOnly _previousDrawing As KCS_DrawingObjectData
    ''' <summary>Bản vẽ mặt cắt đang được caller giữ trước lượt mới.</summary>
    Private ReadOnly _previousSections As KCS_DrawingObjectData
    ''' <summary>Vùng bê tông dầm trước lượt dựng.</summary>
    Private ReadOnly _previousBeamRegions As List(Of List(Of cSTR_Point))
    ''' <summary>Vùng gối trước lượt dựng.</summary>
    Private ReadOnly _previousSupportRegions As List(Of List(Of cSTR_Point))
    ''' <summary>Đoạn biên trên trước lượt dựng.</summary>
    Private ReadOnly _previousTopSegments As List(Of cSTR_RCB_Segment)
    ''' <summary>Đoạn biên dưới trước lượt dựng.</summary>
    Private ReadOnly _previousBottomSegments As List(Of cSTR_RCB_Segment)
    ''' <summary>Các thanh và mảnh thép đã dựng trong ngữ cảnh trước.</summary>
    Private ReadOnly _previousBars As List(Of cSTR_Beam_Bar_Rendered_Info)
    ''' <summary>Chiều cao chữ tạm của renderer, mm.</summary>
    Private ReadOnly _previousTextHeight As Decimal
    ''' <summary>Chiều dài móc hiển thị tạm trước lượt dựng, mm.</summary>
    Private ReadOnly _previousDiagonalLength As Decimal
    ''' <summary>Chiều cao móc hiển thị tạm trước lượt dựng, mm.</summary>
    Private ReadOnly _previousDiagonalHeight As Decimal
    ''' <summary>Bộ đếm nhận diện đối tượng trước lượt dựng.</summary>
    Private ReadOnly _previousObjectId As Integer
    ''' <summary>Dữ liệu mặt cắt RBS trước lượt dựng.</summary>
    Private ReadOnly _previousRBSSection As cSTR_RBS_Section_Info
    ''' <summary>Danh sách vị trí ghi chú RBS trước lượt dựng, giữ nguyên tham chiếu.</summary>
    Private ReadOnly _previousRBSPlacements As Dictionary(Of Integer, cSTR_RBS_NotePlacement)
    ''' <summary>Danh sách thông báo RBS trước lượt dựng.</summary>
    Private ReadOnly _previousRBSMessages As List(Of String)
    ''' <summary>Cờ chỉnh tay mẫu RBS trước lượt dựng.</summary>
    Private ReadOnly _previousKeepRBSPositions As Boolean
    ''' <summary>Giá trị khoảng chữ chung có thể bị phép đo DIM cập nhật.</summary>
    Private ReadOnly _previousTextSpace As Decimal
    ''' <summary>Giá trị chân DIM chung có thể bị phép đo cập nhật.</summary>
    Private ReadOnly _previousDimFoot As Decimal
    ''' <summary>Giá trị chân DIM phụ chung có thể bị phép đo cập nhật.</summary>
    Private ReadOnly _previousDimFoot2 As Decimal
    ''' <summary>Tỷ lệ bản vẽ chung trước lượt dựng.</summary>
    Private ReadOnly _previousDrawScale As Integer
    ''' <summary>Cấu hình đồ họa chung được chụp bằng API hiện có khi caller truyền cấu hình tạm.</summary>
    Private ReadOnly _previousCommonConfig As String
    ''' <summary>Hệ số chữ kỹ thuật trước lượt dựng.</summary>
    Private ReadOnly _previousTextWidth As Decimal
    ''' <summary>Bán kính uốn hiển thị trước lượt dựng.</summary>
    Private ReadOnly _previousBendingRadius As Integer
    ''' <summary>Khoảng dịch thanh trước lượt dựng.</summary>
    Private ReadOnly _previousBarOffset As Integer
    ''' <summary>Chiều dài ký hiệu mặt cắt trước lượt dựng.</summary>
    Private ReadOnly _previousSectionSymbolLength As Decimal
    ''' <summary>Tỷ lệ mặt bằng trước lượt dựng.</summary>
    Private ReadOnly _previousPlanScale As Integer
    ''' <summary>Đánh dấu ngữ cảnh đã được phục hồi để Dispose gọi nhiều lần vẫn an toàn.</summary>
    Private _isDisposed As Boolean

    ''' <summary>Sao chép thiết lập và tạo các bộ đệm mới trước khi dựng; không đọc tệp hoặc sửa model/thiết lập của caller.</summary>
    Friend Sub New(settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, Optional commonConfig As String = Nothing, Optional scheduleEnvironment As cSTR_RCB_ScheduleRequest = Nothing, Optional framedDrawing As Boolean = False)
        Dim msg_error As New List(Of String)()
        If Not clsRBS_NoteSettingsStore.Validate_Settings(noteSettings, msg_error) Then
            Throw New ArgumentException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim detachedSettings = JSON_Make_Copy(settings)
        Dim detachedNotes = JSON_Make_Copy(noteSettings)
        If detachedSettings Is Nothing OrElse detachedNotes Is Nothing Then Throw New ArgumentException("Không sao chép được thiết lập dựng hình.")
        detachedSettings.Normalize()
        detachedNotes = clsRBS_NoteProfiles.Prepare_Settings(detachedNotes)
        _previousBeam = SYS_ConfigBeam
        _previousSettings = SYS_Config_Settings
        _previousNoteSettings = clsFunc_RCB.Current_Note_Settings
        _previousDrawing = molRender.Data_Object
        _previousSections = molRender.Section_Data_Object
        _previousBeamRegions = molRender.List_Region_Beam
        _previousSupportRegions = molRender.List_Region_Support
        _previousTopSegments = molRender.List_Segment_Top
        _previousBottomSegments = molRender.List_Segment_Bottom
        _previousBars = molRender.List_Beam_Rebar_Rendered
        _previousTextHeight = molRender.TextHeight_MID
        _previousPaperTextHeight = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_TEXT_HEIGHT
        _previousDiagonalLength = molRender.SYS_L_Cheo
        _previousDiagonalHeight = molRender.SYS_H_Cheo
        _previousObjectId = id_object
        _previousRBSSection = molSYS_VAR_RBS.SYS_RBS_Section_Info
        _previousRBSPlacements = molSYS_VAR_RBS.SYS_RBS_Note_Placements
        _previousRBSMessages = molSYS_VAR_RBS.msg_error
        _previousKeepRBSPositions = molSYS_VAR_RBS.SYS_RBS_Keep_Note_Template_Positions
        _previousTextSpace = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_Space
        _previousDimFoot = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_DIM_Foot
        _previousDimFoot2 = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_DIM_Foot2
        _previousDrawScale = kcs_common.clsSYS_TYPE.SYS_DrawScale
        _previousTextWidth = kcs_common.clsSYS_VAR.SYS_CAD_TextWF
        _previousBendingRadius = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius
        _previousBarOffset = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset
        _previousSectionSymbolLength = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght
        _previousPlanScale = kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan
        If commonConfig IsNot Nothing Then _previousCommonConfig = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
        Try
            SYS_ConfigBeam = Nothing
            SYS_Config_Settings = detachedSettings
            clsFunc_RCB.Current_Note_Settings = detachedNotes
            molRender.Data_Object = New KCS_DrawingObjectData()
            molRender.Section_Data_Object = New KCS_DrawingObjectData()
            molRender.List_Region_Beam = New List(Of List(Of cSTR_Point))()
            molRender.List_Region_Support = New List(Of List(Of cSTR_Point))()
            molRender.List_Segment_Top = New List(Of cSTR_RCB_Segment)()
            molRender.List_Segment_Bottom = New List(Of cSTR_RCB_Segment)()
            molRender.List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
            id_object = 1
            molSYS_VAR_RBS.SYS_RBS_Section_Info = New cSTR_RBS_Section_Info()
            molSYS_VAR_RBS.SYS_RBS_Note_Placements = New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
            molSYS_VAR_RBS.msg_error = New List(Of String)()
            molSYS_VAR_RBS.SYS_RBS_Keep_Note_Template_Positions = False
            If commonConfig IsNot Nothing Then kcs_common.clsKCS_Config.KCS_Config_Set_from_String(commonConfig)
            If framedDrawing Then kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_TEXT_HEIGHT = Framed_Note_Height_On_Paper
            If scheduleEnvironment IsNot Nothing Then
                kcs_common.clsSYS_VAR.SYS_CAD_TextWF = scheduleEnvironment.TextWidthFactor
                kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius = scheduleEnvironment.BarBendingRadius
                kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset = scheduleEnvironment.BarOffset
                kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght = scheduleEnvironment.SectionSymbolLength
                kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan = scheduleEnvironment.PlanDrawScale
                kcs_common.clsSYS_TYPE.SYS_DrawScale = scheduleEnvironment.DrawingScale
            End If
        Catch
            Dispose()
            Throw
        End Try
    End Sub

    ''' <summary>Phục hồi nguyên tham chiếu các bộ đệm trước lượt dựng cùng các giá trị cấu hình chung bị dùng tạm.</summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        If _isDisposed Then Return
        _isDisposed = True
        Try
            If _previousCommonConfig IsNot Nothing Then kcs_common.clsKCS_Config.KCS_Config_Set_from_String(_previousCommonConfig)
        Finally
            SYS_ConfigBeam = _previousBeam
            SYS_Config_Settings = _previousSettings
            clsFunc_RCB.Current_Note_Settings = _previousNoteSettings
            molRender.Data_Object = _previousDrawing
            molRender.Section_Data_Object = _previousSections
            molRender.List_Region_Beam = _previousBeamRegions
            molRender.List_Region_Support = _previousSupportRegions
            molRender.List_Segment_Top = _previousTopSegments
            molRender.List_Segment_Bottom = _previousBottomSegments
            molRender.List_Beam_Rebar_Rendered = _previousBars
            molRender.TextHeight_MID = _previousTextHeight
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_TEXT_HEIGHT = _previousPaperTextHeight
            molRender.SYS_L_Cheo = _previousDiagonalLength
            molRender.SYS_H_Cheo = _previousDiagonalHeight
            id_object = _previousObjectId
            molSYS_VAR_RBS.SYS_RBS_Section_Info = _previousRBSSection
            molSYS_VAR_RBS.SYS_RBS_Note_Placements = _previousRBSPlacements
            molSYS_VAR_RBS.msg_error = _previousRBSMessages
            molSYS_VAR_RBS.SYS_RBS_Keep_Note_Template_Positions = _previousKeepRBSPositions
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_Space = _previousTextSpace
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_DIM_Foot = _previousDimFoot
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_DIM_Foot2 = _previousDimFoot2
            kcs_common.clsSYS_TYPE.SYS_DrawScale = _previousDrawScale
            kcs_common.clsSYS_VAR.SYS_CAD_TextWF = _previousTextWidth
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius = _previousBendingRadius
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset = _previousBarOffset
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght = _previousSectionSymbolLength
            kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan = _previousPlanScale
        End Try
    End Sub
End Class
