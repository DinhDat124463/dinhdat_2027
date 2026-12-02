$ErrorActionPreference='Stop'
$root='D:\kcs-devteam-2027\detailing-softs\rccd\2026'
$backup='D:\dinhdat_2027\Test\RCCd\EndAnchor2027\before'
function Edit($relative,$action){
 $path=Join-Path $root $relative
 $backupPath=Join-Path $backup $relative
 New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($backupPath)) -Force|Out-Null
 if(-not (Test-Path $backupPath)){Copy-Item -LiteralPath $path -Destination $backupPath}
 $bytes=[IO.File]::ReadAllBytes($path)
 $bom=$bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191
 $s=[IO.File]::ReadAllText($path).Replace("`r`n","`n")
 $s=&$action $s
 [IO.File]::WriteAllText($path,$s.Replace("`n","`r`n"),[Text.UTF8Encoding]::new($bom))
}
function Replace($s,$old,$new){if(-not $s.Contains($old)){throw ('Missing match: '+$old)};return $s.Replace($old,$new)}
Edit 'kcs_rccd_core\Models\cRccdColumnData.vb' {param($s)
 $s=Replace $s '    Public Property section_type As Integer' @"
    ' Đầu thép tại đỉnh tầng: True neo kết thúc, False để thẳng; không dùng cho chu kỳ nối.
    Public Property end_anchor_by_level As New Dictionary(Of Integer, Boolean)

    Public Function Resolve_End_Anchor(level_id As Integer, stories As IEnumerable(Of cSTR_Story_byLevel)) As Boolean
        Dim value As Boolean
        If end_anchor_by_level IsNot Nothing AndAlso end_anchor_by_level.TryGetValue(level_id, value) Then Return value
        Dim top_story = stories.OrderByDescending(Function(item) item.level).FirstOrDefault()
        Return top_story IsNot Nothing AndAlso top_story.id = level_id
    End Function

    Public Property section_type As Integer
"@
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdBatchEditService.vb' {param($s)
 $s=Replace $s '            column.lap_after_by_level.Remove(story_id)' "            column.lap_after_by_level.Remove(story_id)`n            column.end_anchor_by_level.Remove(story_id)"
 $s=Replace $s '    Public Function Delete_Segments(' @"
    Public Function Apply_End_Anchors(columns As IList(Of cRccdColumnData), stories As IList(Of cSTR_Story_byLevel),
                                      targets As IEnumerable(Of Tuple(Of Integer, Integer)), anchored As Boolean,
                                      ByRef result As List(Of cRccdColumnData)) As Boolean
        result = Nothing
        If Not Check_Targets(columns, stories, targets) Then Return False
        Dim candidate As List(Of cRccdColumnData) = JSON_Make_Copy(columns.ToList())
        For Each target In targets.Distinct()
            Dim column = candidate.Single(Function(item) item.id = target.Item1)
            column.end_anchor_by_level(target.Item2) = anchored
        Next
        result = candidate
        Return True
    End Function

    Public Function Delete_Segments(
"@
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdColumnService.Sections.vb' {param($s)
 $s=Replace $s '        If column.lap_after_by_level Is Nothing Then' @"
        If column.end_anchor_by_level Is Nothing Then
            msg_error.Add("Thiết lập neo kết thúc theo tầng không hợp lệ.")
            Return
        End If
        For Each id In column.end_anchor_by_level.Keys
            If Not column.sections.Any(Function(item) item IsNot Nothing AndAlso item.level_id = id) Then
                msg_error.Add("Thiết lập neo kết thúc tham chiếu đến tầng không có tiết diện.")
            End If
        Next
        If column.lap_after_by_level Is Nothing Then
"@
 $s=Replace $s '            For Each id In column.lap_after_by_level.Keys.Where(Function(value) Not story_ids.Contains(value)).ToList()' @"
            For Each id In column.end_anchor_by_level.Keys.Where(Function(value) Not story_ids.Contains(value)).ToList()
                column.end_anchor_by_level.Remove(id)
            Next
            For Each id In column.lap_after_by_level.Keys.Where(Function(value) Not story_ids.Contains(value)).ToList()
"@
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdColumnElevationService.vb' {param($s)
 $s=Replace $s '        If index + 1 < ordered.Count Then following = Build_Elevation_Ex_Saved(column, ordered(index + 1).id)' @"
        If index + 1 < ordered.Count Then following = Build_Elevation_Ex_Saved(column, ordered(index + 1).id)
        Dim end_anchor As Boolean = column.Resolve_End_Anchor(story_id, ordered)
        If end_anchor Then following = Nothing
        If index > 0 AndAlso column.Resolve_End_Anchor(ordered(index - 1).id, ordered) Then previous = Nothing
"@
 $s=Replace $s '            ElseIf index = ordered.Count - 1 Then' '            ElseIf end_anchor OrElse index = ordered.Count - 1 Then'
 $s=Replace $s '            If index = ordered.Count - 1 Then hook = config.WGet_Rebar_L_Doan_Be_Moc(group_diameter)' '            If end_anchor Then hook = config.WGet_Rebar_L_Doan_Be_Moc(group_diameter)'
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdLapCycleService.vb' {param($s)
 $s=Replace $s '            Dim mandatory_break As Boolean = run Is Nothing OrElse signature <> previous_signature' @"
            Dim previous_anchored As Boolean = previous_story_id <> 0 AndAlso column.Resolve_End_Anchor(previous_story_id, ordered)
            Dim mandatory_break As Boolean = run Is Nothing OrElse signature <> previous_signature OrElse previous_anchored
"@
 $s=Replace $s '                If mandatory_break AndAlso Not force_lap Then' '                If mandatory_break AndAlso Not force_lap AndAlso Not previous_anchored Then'
 return $s
}
Edit 'kcs_rccd_core\Modules\clsRccdCadDrawingEngine.Data.vb' {param($s)
 $s=Replace $s 'If project.lap_cycle > 1 OrElse project.columns.Any(Function(item) item.lap_after_by_level IsNot Nothing AndAlso item.lap_after_by_level.Count > 0) Then' 'If project.lap_cycle > 1 OrElse project.columns.Any(Function(item) (item.lap_after_by_level IsNot Nothing AndAlso item.lap_after_by_level.Count > 0) OrElse (item.end_anchor_by_level IsNot Nothing AndAlso item.end_anchor_by_level.Count > 0)) Then'
 $s=Replace $s 'If project.lap_cycle > 1 OrElse (column.lap_after_by_level IsNot Nothing AndAlso column.lap_after_by_level.Count > 0) Then' 'If project.lap_cycle > 1 OrElse (column.lap_after_by_level IsNot Nothing AndAlso column.lap_after_by_level.Count > 0) OrElse (column.end_anchor_by_level IsNot Nothing AndAlso column.end_anchor_by_level.Count > 0) Then'
 return $s
}
Edit 'kcs_rccd_app\MainWindow.LapEdit.vb' {param($s)
 $s=Replace $s '        Edit_Preview_Lap_Ex_Add_Choice(menu, choices, "Chạy thẳng", targets, False)' @"
        Dim anchor_states = targets.Select(Function(target) project_columns.Single(Function(column) column.id = target.Item1).Resolve_End_Anchor(target.Item2, project_stories)).Distinct().ToList()
        Dim selected_state As Boolean? = Nothing
        If anchor_states.Count = 1 Then selected_state = anchor_states(0)
        Edit_Preview_Lap_Ex_Add_Choice(menu, choices, "Chạy thẳng", targets, False, selected_state)
"@
 $s=Replace $s '        Edit_Preview_Lap_Ex_Add_Choice(menu, choices, "Nối thép", targets, True)' '        Edit_Preview_Lap_Ex_Add_Choice(menu, choices, "Neo kết thúc", targets, True, selected_state)'
 $s=Replace $s '        AddHandler menu.Opened, Sub(sender, e) DirectCast(choices.Children(0), Button).Focus()' @"
        AddHandler menu.Opened, Sub(sender, e)
            Dim focus_index As Integer = 0
            If selected_state.GetValueOrDefault() Then focus_index = 1
            DirectCast(choices.Children(focus_index), Button).Focus()
        End Sub
"@
 $s=Replace $s 'targets As List(Of Tuple(Of Integer, Integer)), choice As Boolean)' 'targets As List(Of Tuple(Of Integer, Integer)), choice As Boolean, selected_state As Boolean?)'
 # Restore the save method signature, which has no menu selection argument.
 $s=$s.Replace('Private Sub Save_Preview_Lap(targets As List(Of Tuple(Of Integer, Integer)), choice As Boolean, selected_state As Boolean?)','Private Sub Save_Preview_Lap(targets As List(Of Tuple(Of Integer, Integer)), choice As Boolean)')
 $s=Replace $s '        row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(28)})' @"
        row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(28)})
"@
 $s=Replace $s '        Dim icon_path As String = "M 7,2 L 7,22 M 15,2 L 15,22"' @"
        row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(24)})
        Dim check As New TextBlock With {.Text = "✓", .FontSize = 16, .VerticalAlignment = VerticalAlignment.Center,
            .HorizontalAlignment = HorizontalAlignment.Right, .Visibility = Visibility.Hidden}
        If selected_state.HasValue AndAlso selected_state.Value = choice Then check.Visibility = Visibility.Visible
        check.SetBinding(TextBlock.ForegroundProperty, New System.Windows.Data.Binding("Foreground") With {.Source = item})
        Grid.SetColumn(check, 2)
        row.Children.Add(check)
        Dim icon_path As String = "M 7,2 L 7,22 M 15,2 L 15,22"
"@
 $s=Replace $s 'If choice Then icon_path = "M 6,2 L 6,14 L 10,18 L 10,22 M 14,2 L 14,6 L 18,10 L 18,22"' 'If choice Then icon_path = "M 6,22 L 6,4 L 12,4 M 16,22 L 16,4 L 22,4"'
 $start=$s.IndexOf('        Dim candidate = project_columns.ToList()', $s.IndexOf('    Private Sub Save_Preview_Lap'))
 $finish=$s.IndexOf('        Dim changed_ids As New HashSet', $start)
 if($start -lt 0 -or $finish -lt 0){throw 'Save block not found'}
 $s=$s.Substring(0,$start)+@"
        Dim candidate As List(Of cRccdColumnData) = Nothing
        Dim service As New clsRccdBatchEditService()
        If Not service.Apply_End_Anchors(project_columns, project_stories, targets, choice, candidate) Then
            msg_error.AddRange(service.msg_error)
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Warning)
            Return
        End If
"@+"`n"+$s.Substring($finish)
 $s=Replace $s 'Record_Column_History("Sửa nối thép " & targets.Count.ToString() & " vùng", before, True)' 'Record_Column_History("Sửa neo kết thúc " & targets.Count.ToString() & " tầng", before, True)'
 return $s
}
'Applied end-anchor changes in checkout 2027.'