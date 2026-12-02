$ErrorActionPreference='Stop'
$root='D:\dinhdat_2027\Test\RCCd\DetailLayoutWpf\App'
function Edit($file,$action){$p=Join-Path $root $file;$s=[IO.File]::ReadAllText($p).Replace("`r`n","`n");$s=&$action $s;[IO.File]::WriteAllText($p,$s.Replace("`n","`r`n"),[Text.UTF8Encoding]::new($false))}
Edit 'kcs_rccd_app.vbproj' {param($s) $s.Replace('Include="..\kcs_rccd_core\kcs_rccd_core.vbproj"','Include="D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_core\kcs_rccd_core.vbproj"')}
Edit 'MainWindow.xaml' {param($s) $s.Replace('<ColumnDefinition Width="240" />','<ColumnDefinition Width="180" />').Replace('<ColumnDefinition Width="12" />','<ColumnDefinition Width="10" />')}
Edit 'MainWindow.Preview.vb' {param($s)
 $s=$s.Replace('Return 220.0','Return 160.0').Replace('preview_column_label_height As Double = 42.0','preview_column_label_height As Double = 24.0')
 $s=$s.Replace('Math.Max(280, Math.Min(340, preview_viewport.ScreenWidth / slots))','Math.Max(300, preview_viewport.ScreenWidth / slots)')
 $s=$s.Replace('122.0, 26.0','106.0, 26.0').Replace('New Rect(30.0, screen_y - 13.0','New Rect(26.0, screen_y - 13.0').Replace('New Rect(40.0, center_y - 17.0, 112.0, 34.0)','New Rect(26.0, center_y - 16.0, 106.0, 32.0)')
 $s=$s.Replace('separator_pen.DashStyle = DashStyles.Dash','separator_pen.DashStyle = DashStyles.Solid')
 $s=$s.Replace('plot_bottom + (preview_column_label_height - label.Height) / 2.0','Math.Max(8, separator_top - 40)')
 $s=$s.Replace('screen_x - label.WidthIncludingTrailingWhitespace / 2.0,','left_x + 18,').Replace('column_context.DrawText(label, label_point)','scene_context.DrawText(label, label_point)')
 return $s
}
Edit 'MainWindow.TopOffset.vb' {param($s)
 $s=$s.Replace('Draw_Preview_Ex_Create_Text(text, 13 * zoom','Draw_Preview_Ex_Create_Text(text, 12 * zoom')
 $s=$s.Replace('screen_x - label.WidthIncludingTrailingWhitespace / 2, top_y - label.Height - 18 * zoom','screen_x + spacing_pixels / 2 - label.WidthIncludingTrailingWhitespace - 18 * zoom, top_y - label.Height - 22 * zoom')
 $s=$s.Replace('        context.DrawRoundedRectangle(background, New Pen(border, 1), bounds, 4 * zoom, 4 * zoom)',"        If column.top_offset_mm <> 0 OrElse selected Then`n            context.DrawRoundedRectangle(background, New Pen(border, 1), bounds, 4 * zoom, 4 * zoom)`n        Else`n            label.SetForegroundBrush(New SolidColorBrush(Color.FromRgb(165, 184, 209)))`n        End If")
 return $s
}
Edit 'MainWindow.Detail.vb' {param($s)
 $s=$s.Replace('Return {"Cx: " & cx_text, "Cy: " & cy_text}','Return {cx_text & " × " & cy_text & " mm"}').Replace('Return {"D: " & cx_text}','Return {"Ø" & cx_text & " mm"}')
 $s=$s.Replace('available_width = spacing_pixels - Draw_Detail_Preview_Ex_Elevation_Width(column.id) - 36 * zoom','available_width = spacing_pixels - Math.Max(106 * zoom, Draw_Detail_Preview_Ex_Elevation_Width(column.id) + 24 * zoom) - 20 * zoom')
 $s=$s.Replace('left = screen_x + (Draw_Detail_Preview_Ex_Elevation_Width(column.id) + 12 * zoom - width) / 2','left = screen_x - spacing_pixels / 2 + Math.Max(106 * zoom, Draw_Detail_Preview_Ex_Elevation_Width(column.id) + 24 * zoom)')
 $s=$s.Replace('14 * zoom, text_brush','13 * zoom, text_brush').Replace('14 * zoom, hover_brush','13 * zoom, hover_brush')
 $s=$s.Replace('bounds.Top + 2 * line_height + 8 * zoom','bounds.Top + line_height + 10 * zoom')
 return $s
}
Edit 'MainWindow.DetailPreview.vb' {param($s)
 $start=$s.IndexOf('        Dim info_width As Double = Draw_Preview_Ex_Info_Width(column, spacing)')
 $end=$s.IndexOf('    End Function',$start)
 if($start -lt 0 -or $end -lt 0){throw 'Body layout block missing'}
 $s=$s.Substring(0,$start)+@"
        Dim left As Double = screen_x - spacing / 2 + 18 * Draw_Detail_Preview_Ex_Zoom()
        Return left + (cell.Elevation_Bounds.Left + cell.Elevation_Bounds.Width / 2 - extent.Left) * scale
"@+"`n"+$s.Substring($end)
 $s=$s.Replace('Dim source As Rect = detail_preview_section_extents(column_id)',@"
Dim source As Rect = Rect.Empty
        For Each column_extent In detail_preview_section_extents.Values
            source.Union(column_extent)
        Next
"@)
 $s=$s.Replace(' - 20 * zoom - 2 * line_height',' - 20 * zoom - line_height')
 return $s
}
'Trial-only WPF layout patched.'