param([string]$Root='D:\kcs-devteam-2027')
$ErrorActionPreference='Stop'
$test='D:\dinhdat_2027\Test\RCB\D1-NeoDuoi-20261202'
$paths=@('detailing-softs/rcb/2026/kcs_rcb_core/Rendering/molRender_Support.vb','detailing-softs/rcb/2026/kcs_rcb_core/Rendering/molRender_Span.vb')
function Replace-Required([string]$s,[string]$a,[string]$b){if(-not $s.Contains($a)){throw "Missing replacement: $a"}; return $s.Replace($a,$b)}
function Edit-Support([string]$s){
$s=Replace-Required $s 'Process_Bottom_Anchorage_Ex_Overlaps_Top(hook)' 'Process_Bottom_Anchorage_Ex_Overlaps_Placed_Bars(hook, bar)'
$s=Replace-Required $s 'Private Function Process_Bottom_Anchorage_Ex_Overlaps_Top(candidate As List(Of cSTR_Point)) As Boolean' 'Private Function Process_Bottom_Anchorage_Ex_Overlaps_Placed_Bars(candidate As List(Of cSTR_Point), currentBar As cSTR_Beam_Bar_Info) As Boolean'
$old=@"
            Dim topBar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = rendered.bar_id AndAlso item.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
            If topBar Is Nothing Then Continue For
"@
$new=@"
            Dim placedBar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = rendered.bar_id)
            If placedBar Is Nothing OrElse placedBar.id = currentBar.id Then Continue For
            If placedBar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM Then
                Dim currentUsesMainLane As Boolean = currentBar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse currentBar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR
                Dim placedUsesMainLane As Boolean = placedBar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse placedBar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR
                If currentUsesMainLane AndAlso placedUsesMainLane Then Continue For
            ElseIf placedBar.Layer_ID <> ENUM_Beam_Bar_Layer.TOP Then
                Continue For
            End If
"@
$s=Replace-Required $s $old $new
$s=$s.Replace('So sánh móc đứng ứng viên với hình gia công thép trên đã hoàn tất offset/làm tròn; chỉ xét cùng X và khoảng đứng giao lớn hơn 0,001 mm, bỏ mảnh ẩn hoặc chưa dựng.','So sánh móc đứng với thép trên và các lớp dưới đã hoàn tất; giữ I/M chung làn, bỏ chính thanh, mảnh ẩn/chưa dựng và móc hiển thị. Chỉ xét cùng X và khoảng đứng giao lớn hơn 0,001 mm.')
$s=$s.Replace('móc dưới nhập riêng của mảnh đang chồng móc trên.','móc dưới nhập riêng của mảnh đang chồng móc đã đặt.').Replace('móc dưới nhập riêng đang chồng móc trên;','móc dưới nhập riêng đang chồng móc đã đặt;').Replace('còn chồng móc trên sau khi dựng và làm tròn;','còn chồng móc đã đặt sau khi dựng và làm tròn;')
$s=Replace-Required $s 'Apply_Concrete_Support_Anchorage_Ex_Overlaps_Top(anchor, joint)' 'Apply_Concrete_Support_Anchorage_Ex_Overlaps_Placed_Bars(anchor, joint, bar)'
$s=Replace-Required $s 'Private Function Apply_Concrete_Support_Anchorage_Ex_Overlaps_Top(anchor As List(Of cSTR_Point), joint As cSTR_Point) As Boolean' 'Private Function Apply_Concrete_Support_Anchorage_Ex_Overlaps_Placed_Bars(anchor As List(Of cSTR_Point), joint As cSTR_Point, bar As cSTR_Beam_Bar_Info) As Boolean'
$s=Replace-Required $s 'Return Process_Bottom_Anchorage_Ex_Overlaps_Top(candidate)' 'Return Process_Bottom_Anchorage_Ex_Overlaps_Placed_Bars(candidate, bar)'
return $s
}
function Edit-Span([string]$s){
$old='        Return layerBars.OrderBy(Function(bar) locations(bar.bar_id) = ENUM_Beam_Bar_Loc.M_BAR).ToList()'
$new=@"
        Dim priorities As New Dictionary(Of Integer, Integer)()
        For Each bar In bars
            Dim priority As Integer = CInt(bar.Loc_ID)
            If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                priority = CInt(ENUM_Beam_Bar_Loc.K3_BAR) + 1
            End If
            priorities(bar.id) = priority
        Next
        Return layerBars.OrderBy(Function(bar) priorities(bar.bar_id)).ThenBy(Function(bar) bar.bar_id).ToList()
"@
$s=Replace-Required $s $old $new
$s=$s.Replace('Hoàn tất hình neo I trước khi nhận hai đầu M lấy theo I; giữ thứ tự tương đối trong từng nhóm.','Dựng neo dưới theo I, K, K3 rồi M lấy đầu chung từ I; dùng ID để thứ tự không phụ thuộc cách lưu danh sách model.')
return $s
}
foreach($rel in $paths){
$full=Join-Path $Root $rel
$work=[IO.File]::ReadAllText($full).Replace("`r`n","`n")
$head=((& git -C $Root show "HEAD:$rel") -join "`n")+"`n"
$name=[IO.Path]::GetFileName($rel)
[IO.File]::WriteAllText("$test\pre-edit-$name",$work)
if($name -eq 'molRender_Support.vb'){$after=Edit-Support $work; $staged=Edit-Support $head}else{$after=Edit-Span $work; $staged=Edit-Span $head}
[IO.File]::WriteAllText($full,$after,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText("$test\git-only-$name",$staged,[Text.UTF8Encoding]::new($false))
}
