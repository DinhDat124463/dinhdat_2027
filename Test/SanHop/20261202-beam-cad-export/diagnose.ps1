$ErrorActionPreference='Stop'
$root=$PSScriptRoot
Set-Location "$root\bin"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_rcb_core','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$root\bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
[kcs_rcb_core.clsRBS_NoteSettingsStore].GetField('Active_Editor_File',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,"$root\notes.json")
$errors=[Collections.Generic.List[string]]::new()
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$load=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$flags)
$argsLoad=[object[]]@("$root\input.sanhop",$null,$null,$errors,$false)
$project=$load.Invoke($null,$argsLoad)
if($null -eq $project){throw ($errors -join '; ')}
$building=$argsLoad[1]
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($building)
'Floors: ' + (($building.Floors | ForEach-Object { $_.Name + ': ' + $_.Plan.Beams.Count + ' beams, ' + $_.Plan.ShearRebars.Count + ' shear' }) -join '; ')
'Common scale: ' + $building.CommonDrawingScale
$floor=$building.Floors[1];$p=$floor.Plan;$p.TitleBlock=$building.TitleBlock;$p.DrawingScale=$building.CommonDrawingScale
$prefix='D2'
$names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($p.Beams,$p.Columns,$prefix,$errors)
$dossier=[kcs_sanhop_core.molFunc_BeamDossier]::Build_Beam_Dossier($p.Beams,$names,$p.DrawingScale,'',$errors)
$export=[kcs_sanhop_core.molFunc_PlanExport]
$boundsMethod=$export.GetMethod('Get_Drawing_Content_Bounds',$flags)
$bounds=$boundsMethod.Invoke($null,[object[]]@($dossier.Drawing,$false))
$export.GetMethod('Add_Plan_Sheet_Title',$flags).Invoke($null,[object[]]@($dossier.Drawing,'MẶT CẮT DẦM TẦNG 2',$bounds,[decimal]$p.TitleBlock.Config.drawing_title_offset,[int]$p.DrawingScale)) | Out-Null
$bounds=$boundsMethod.Invoke($null,[object[]]@($dossier.Drawing,$false))
$cfg=$export.GetMethod('Fit_Plan_Frame',$flags).Invoke($null,[object[]]@($p.TitleBlock.Config,$bounds,[int]$p.DrawingScale,$null))
$cfg.align_h=[kcs_common.clsSYS_TYPE+ENUM_TextHAlign]::Center;$cfg.align_v=[kcs_common.clsSYS_TYPE+ENUM_TextVAlign]::Middle;$cfg.align_offset=0
$origin=$cfg.Cal_Insertion_Point($p.DrawingScale,$bounds);$factor=$p.DrawingScale*$cfg.scale_for_plan
[pscustomobject]@{bounds=($bounds|Select-Object X1,Y1,X2,Y2);factor=$factor;space=($cfg.drawing_space|Select-Object X1,Y1,X2,Y2);origin=($origin|Select-Object X,Y);contour=$p.TitleBlock.DrawingSpaceContour;paperBounds=@((($bounds.X1-$origin.X)/$factor),(($bounds.Y1-$origin.Y)/$factor),(($bounds.X2-$origin.X)/$factor),(($bounds.Y2-$origin.Y)/$factor))} | ConvertTo-Json -Depth 5
$frame=$cfg.Convert_LineToWorld($p.DrawingScale,$bounds,$cfg.outer_frame)
$offset=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(-$frame.X1,-$frame.Y1)
$oldPositions=@($dossier.Drawing|ForEach-Object { $_.Get_Bounds() })
[kcs_sanhop_core.molFunc_ScanData].GetMethod('Move_Scan_Objects',$flags).Invoke($null,[object[]]@($dossier.Drawing,$offset))|Out-Null
$moved=$boundsMethod.Invoke($null,[object[]]@($dossier.Drawing,$false))
$paperOrigin=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(($origin.X+$offset.X),($origin.Y+$offset.Y))
$valid=$export.GetMethod('Build_Plan_Sheets_Ex_Is_In_Region',$flags).Invoke($null,[object[]]@($moved,$cfg.drawing_space,$p.TitleBlock.DrawingSpaceContour,$paperOrigin,$factor))
[pscustomobject]@{moved=($moved|Select-Object X1,Y1,X2,Y2);offset=($offset|Select-Object X,Y);valid=$valid;expected=@(($bounds.X1+$offset.X),($bounds.Y1+$offset.Y),($bounds.X2+$offset.X),($bounds.Y2+$offset.Y))}|ConvertTo-Json -Depth 4
$dossier.Drawing | Where-Object { $_.Get_Bounds().Left -lt 5000 -or $_.Get_Bounds().Top -lt 0 } | Select-Object -First 12 @{n='Class';e={$_.GetType().Name}},type,layer,@{n='Bounds';e={$_.Get_Bounds().ToString()}} | Format-Table -AutoSize