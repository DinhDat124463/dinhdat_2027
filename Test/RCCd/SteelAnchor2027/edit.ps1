$ErrorActionPreference='Stop'
$root='D:\kcs-devteam-2027\detailing-softs\rccd\2026'
$backup='D:\dinhdat_2027\Test\RCCd\SteelAnchor2027\before'
function Edit($relative,$action){
 $path=Join-Path $root $relative;$save=Join-Path $backup $relative
 New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($save)) -Force|Out-Null
 if(-not (Test-Path $save)){Copy-Item -LiteralPath $path -Destination $save}
 $bytes=[IO.File]::ReadAllBytes($path);$bom=$bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191
 $s=[IO.File]::ReadAllText($path).Replace("`r`n","`n");$s=&$action $s
 [IO.File]::WriteAllText($path,$s.Replace("`n","`r`n"),[Text.UTF8Encoding]::new($bom))
}
function Replace($s,$a,$b){if(-not $s.Contains($a)){throw ('Match missing: '+$a)};return $s.Replace($a,$b)}
Edit 'kcs_rccd_core\Models\cRccdColumnData.vb' {param($s)
 $start=$s.IndexOf("    ' Đầu thép tại đỉnh tầng:");$end=$s.IndexOf('    Public Property section_type As Integer',$start)
 if($start -lt 0 -or $end -lt 0){throw 'Old terminal model missing'}
 $s=$s.Substring(0,$start)+@"
    ' True neo theo thiết lập chung tại tầng này; False cho thanh chạy thẳng, không bẻ chuyển.
    ' Thiếu khóa giữ cách chia vùng neo/nối theo chu kỳ chung và dữ liệu cũ.
    Public Property steel_anchor_by_level As New Dictionary(Of Integer, Boolean)

"@+"`n"+$s.Substring($end)
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdBatchEditService.vb' {param($s)
 return $s.Replace('Apply_End_Anchors','Apply_Steel_Anchors').Replace('end_anchor_by_level','steel_anchor_by_level')
}
Edit 'kcs_rccd_core\Modules\clsRccdColumnService.Sections.vb' {param($s)
 return $s.Replace('end_anchor_by_level','steel_anchor_by_level').Replace('neo kết thúc','neo thép')
}
Edit 'kcs_rccd_core\Modules\clsRccdCadDrawingEngine.Data.vb' {param($s)
 return $s.Replace('end_anchor_by_level','steel_anchor_by_level')
}
Edit 'kcs_rccd_core\Modules\clsRccdLapCycleService.vb' {param($s)
 $s=$s.Replace(' AndAlso Not column.Resolve_End_Anchor(previous_story_id, ordered)','')
 $s=Replace $s '            Dim previous_anchored As Boolean = previous_story_id <> 0 AndAlso column.Resolve_End_Anchor(previous_story_id, ordered)' ''
 $s=$s.Replace(' OrElse previous_anchored','').Replace(' AndAlso Not previous_anchored','')
 $marker="            ' Đếm chu kỳ tự động độc lập với các mốc người dùng thay đổi."
 $s=Replace $s $marker @"
            Dim anchor_choice As Boolean
            If column.steel_anchor_by_level.TryGetValue(story.id, anchor_choice) Then
                If Not anchor_choice AndAlso run IsNot Nothing AndAlso mandatory_break Then
                    msg_error.Add(column.label & " / " & story.label & ": tiết diện hoặc bố trí thép thay đổi; không thể cho thanh chạy thẳng qua.")
                    Return Nothing
                End If
                start_run = mandatory_break OrElse anchor_choice
            End If
            ' Đếm chu kỳ tự động độc lập với các mốc người dùng thay đổi.
"@
 $s=Replace $s '    Public Function Set_Continuous_Stories(' @"
    Public Function Is_Story_Anchored(column As cRccdColumnData, story_id As Integer,
                                       stories As IEnumerable(Of cSTR_Story_byLevel), cycle As Integer) As Boolean?
        msg_error.Clear()
        Dim runs = Build_Runs(column, stories, cycle)
        If runs Is Nothing Then Return Nothing
        Dim run = runs.FirstOrDefault(Function(item) item.Contains(story_id))
        If run Is Nothing Then
            msg_error.Add("Tầng đã chọn chưa có dữ liệu thép.")
            Return Nothing
        End If
        Dim explicit_choice As Boolean
        If column.steel_anchor_by_level.TryGetValue(story_id, explicit_choice) Then Return explicit_choice
        If run(0) <> story_id Then Return False
        Dim ordered = stories.OrderBy(Function(item) item.level).ToList()
        Dim index As Integer = ordered.FindIndex(Function(item) item.id = story_id)
        If index = 0 Then Return True
        Dim previous_id As Integer = ordered(index - 1).id
        Return column.sections.Any(Function(item) item.level_id = previous_id) AndAlso
            column.reinforcement.Any(Function(item) item.level_id = previous_id)
    End Function

    Public Function Set_Continuous_Stories(
"@
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdColumnElevationService.vb' {param($s)
 $s=Replace $s 'Dim has_overrides As Boolean = column IsNot Nothing AndAlso column.lap_after_by_level IsNot Nothing AndAlso column.lap_after_by_level.Count > 0' @"
Dim has_overrides As Boolean = False
        If column IsNot Nothing Then
            has_overrides = (column.lap_after_by_level IsNot Nothing AndAlso column.lap_after_by_level.Count > 0) OrElse
                (column.steel_anchor_by_level IsNot Nothing AndAlso column.steel_anchor_by_level.Count > 0)
        End If
"@
 $s=Replace $s @"
        Dim end_anchor As Boolean = column.Resolve_End_Anchor(story_id, ordered)
        If end_anchor Then following = Nothing
        If index > 0 AndAlso column.Resolve_End_Anchor(ordered(index - 1).id, ordered) Then previous = Nothing
"@ @"
        Dim anchor_choice As Boolean
        Dim has_anchor_choice As Boolean = column.steel_anchor_by_level.TryGetValue(story_id, anchor_choice)
        Dim straight As Boolean = has_anchor_choice AndAlso Not anchor_choice
        Dim has_lap_at_story As Boolean = Not skip_bottom_lap AndAlso (index = 0 OrElse previous IsNot Nothing)
        If has_anchor_choice Then has_lap_at_story = anchor_choice
"@
 $s=Replace $s 'If Not skip_bottom_lap AndAlso (index = 0 OrElse previous IsNot Nothing) Then start = joint_start' 'If has_lap_at_story Then start = joint_start'
 $s=$s.Replace('ElseIf end_anchor OrElse index = ordered.Count - 1 Then','ElseIf index = ordered.Count - 1 Then')
 $s=Replace $s 'Dim has_lap As Boolean = Not skip_bottom_lap AndAlso (index = 0 OrElse previous IsNot Nothing)' 'Dim has_lap As Boolean = has_lap_at_story'
 $s=Replace $s 'If end_anchor Then hook = config.WGet_Rebar_L_Doan_Be_Moc(group_diameter)' 'If index = ordered.Count - 1 AndAlso Not straight Then hook = config.WGet_Rebar_L_Doan_Be_Moc(group_diameter)'
 $s=Replace $s 'If index = 0 AndAlso Not skip_bottom_lap Then' 'If index = 0 AndAlso has_lap Then'
 return $s
}
Edit 'kcs_rccd_app\MainWindow.LapEdit.vb' {param($s)
 $s=Replace $s '        Dim anchor_states As New HashSet(Of Boolean)()' "        Dim anchor_states As New HashSet(Of Boolean)()`n        Dim anchor_service As New clsRccdLapCycleService()"
 $s=Replace $s '            anchor_states.Add(column.Resolve_End_Anchor(selected_target.Item2, project_stories))' @"
            Dim state = anchor_service.Is_Story_Anchored(column, selected_target.Item2, project_stories, project_lap_cycle)
            If Not state.HasValue Then
                ToastService.Show(Me, String.Join(Environment.NewLine, anchor_service.msg_error), ToastService.ENUM_ToastType.Warning)
                Return False
            End If
            anchor_states.Add(state.Value)
"@
 $s=$s.Replace('Neo kết thúc','Neo thép').Replace('Sửa neo kết thúc','Sửa neo thép').Replace('Apply_End_Anchors','Apply_Steel_Anchors')
 $s=$s.Replace('M 6,22 L 6,4 L 12,4 M 16,22 L 16,4 L 22,4','M 6,2 L 6,14 L 10,18 L 10,22 M 14,2 L 14,6 L 18,10 L 18,22')
 return $s
}
'Updated steel anchor behavior in 2027.'