$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_rcb_core','kcs_sanhop_core','kcs_common_oda','kcs_sanhop_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$pass=0
function Check($ok,$label){ if(-not $ok){ throw "FAIL $label" }; $script:pass++; "PASS $label" }
function Key($o){
 $a=''; if($o.attribute){ $a=(($o.attribute.GetEnumerator() | Sort-Object Key | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ';') }
 $t=''; if($o -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]){ $t=$o.text_string + '@' + [Math]::Round([double]$o.height,3) }
 $n=''; if($o -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock]){ $n=$o.block_name + ' s=' + $o.scale }
 $p=''; if($o.insertPoint){ $p='{0:0.###},{1:0.###}' -f [double]$o.insertPoint.X,[double]$o.insertPoint.Y }
 "$($o.GetType().Name)|$n|$t|$p|$a"
}

$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
$f=$d.Floors | Where-Object Name -eq 'Tầng 2'; $f.Plan.TitleBlock=$d.TitleBlock
$e=[Collections.Generic.List[string]]::new()
$export=[kcs_sanhop_core.molFunc_PlanExport]
$sheet=$export.GetMethod('Build_Beam_Dossier_Sheet',$flags).Invoke($null,@($f.Plan,$f.Name,'+0.000',$e))
if(-not $sheet){ throw ($e -join ' | ') }
$objs=@($sheet.Objects)
$blocks=@($objs | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock] -and ($_.block_name -like 'TK_*' -or $_.block_name -in 'THONGKE_TITLE','CTK_THKL','CTK_THKL2') })
"Objects=$($objs.Count) CTK blocks=$($blocks.Count)"
($blocks | Group-Object block_name | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join ', '
Check (@($objs | Where-Object { "$($_.xdata)" -like 'RCB_SCHEDULE*' }).Count -eq 0) 'KC-09 không còn nét/chữ bảng xem trước'
Check (@($blocks | Where-Object block_name -eq 'THONGKE_TITLE').Count -ge 1) 'có block tiêu đề THONGKE_TITLE'
Check (@($blocks | Where-Object { $_.block_name -like 'TK_*' -and $_.attribute.Count -gt 0 }).Count -gt 0) 'dòng thép là block TK_* có thuộc tính'
Check (@($blocks | Where-Object { "$($_.layer_cad)" -ne [kcs_common.clsSYS_VAR]::SYS_L_THONGKE }).Count -eq 0) 'block CTK nằm layer thống kê theo cấu hình KCS'
$frame=$sheet.FrameBounds
$out=@($blocks | Where-Object { $_.insertPoint.X -lt $frame.X1 -or $_.insertPoint.X -gt $frame.X2 -or $_.insertPoint.Y -lt $frame.Y1 -or $_.insertPoint.Y -gt $frame.Y2 })
Check ($out.Count -eq 0) 'mọi block CTK nằm trong khung tờ KC-09'

# Đối chiếu với KSD: dựng cùng dòng CTK bằng molFunc_CTK của KSD (một cột) và bằng module Sàn Hộp.
$dossierType=[kcs_sanhop_core.molFunc_BeamDossier]
function FindM($n,$c){ foreach($ty in [kcs_sanhop_core.molFunc_PlanExport].Assembly.GetTypes()){ $m=$ty.GetMethods($flags) | Where-Object { $_.Name -eq $n -and $_.GetParameters().Count -eq $c } | Select-Object -First 1; if($m){ return $m } } }
$names=FindM 'Get_Beam_Names' 4
$prefixM=FindM 'Get_Floor_Beam_Prefix' 2
$prefix=$prefixM.Invoke($null,@($f.Plan.BeamNamePrefix,$f.Name))
$beamNames=$names.Invoke($null,@($f.Plan.Beams,$f.Plan.Columns,$prefix,$e))
$dossier=[kcs_sanhop_core.molFunc_BeamDossier]::Build_Beam_Dossier($f.Plan.Beams,$beamNames,$f.Plan.DrawingScale,'+0.000',$e,$null,[Threading.CancellationToken]::None,$f.Plan.BeamDesigns)
$rows=$dossier.GetType().GetProperty('CtkRows',[Reflection.BindingFlags]'Instance,NonPublic,Public').GetValue($dossier)
$scale=[decimal]$f.Plan.DrawingScale
$ext=$null
$ours=[kcs_sanhop_core.molFunc_PlanExport].Assembly.GetType('kcs_sanhop_core.molFunc_BeamCtkTable',$true).GetMethod('Build_Beam_Ctk_Table',$flags).Invoke($null,[object[]]@($rows,[decimal]0,[decimal]0,$scale,[decimal]1e9,$ext))
$ksdAsm=[Reflection.Assembly]::LoadFrom('D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Debug\KCS Structural Detailing.exe')
$ctk=$ksdAsm.GetTypes() | Where-Object Name -eq 'molFunc_CTK' | Select-Object -First 1
$ctk.GetField('drawingObjects',$flags).SetValue($null,[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new())
$ctk.GetField('SYS_TK_Scale_Factor',$flags).SetValue($null,$scale)
$ctk.GetMethod('Insert_TK_Title',$flags).Invoke($null,@([kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0)))
$groups=$ctk.GetMethod('Build_TK_Groups',$flags).Invoke($null,[object[]]@(,$rows))
$column=$ctk.GetMethod('Create_TK_Column',$flags).Invoke($null,@([kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0),0,[decimal](189*$scale),[decimal]1e9))
$column.UsedHeight+=35*$scale
foreach($g in $groups){ $ctk.GetMethod('Draw_TK_Group',$flags).Invoke($null,@($g,$column)); $column.UsedHeight+=$g.Get_Total_Height($scale) }
$ksd=$ctk.GetField('drawingObjects',$flags).GetValue($null)
$a=@($ours | ForEach-Object { Key $_ }); $b=@($ksd | ForEach-Object { Key $_ })
"Sàn Hộp=$($a.Count) đối tượng, KSD=$($b.Count) đối tượng"
$diff=Compare-Object $a $b
if($diff){ $diff | Select-Object -First 10 | ForEach-Object { "DIFF $($_.SideIndicator) $($_.InputObject)" } }
Check (-not $diff -and $a.Count -eq $b.Count) 'bảng CTK của Sàn Hộp trùng KSD từng block/thuộc tính/vị trí/chữ'

# Chèn tờ KC-09 vào DWG mới qua ODA của Sàn Hộp.
$v=[kcs_common_oda.ctrODA_Object]::new()
try {
 if(-not $v.CreateNewDrawing("$PSScriptRoot\kc09-ctk.dwg")){ throw 'create drawing failed' }
 $client=[kcs_sanhop_oda.clsOdaCadClient]::new($v)
 $before=$v.ReadModelSpaceEntities().Count
 $ok=$client.Insert_At_Point($sheet.Objects,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0),$null)
 Check $ok 'ODA chèn được KC-09 có block CTK'
 $v.SaveDrawing($false)
 $refs=@($v.ReadModelSpaceEntities() | Where-Object { $_.TypeName -match 'BlockReference' -and $_.LayerName -match 'THONGKE|TK' })
 "BlockReference layer thống kê trong DWG=$($refs.Count) (tổng đối tượng mới=$($v.ReadModelSpaceEntities().Count - $before))"
 ($v.ReadModelSpaceEntities() | Where-Object { $_.TypeName -match 'BlockReference' } | Group-Object LayerName | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join ', '
 Check ($refs.Count -ge $blocks.Count) 'DWG có đủ BlockReference cho các block CTK'
} finally { $v.Dispose() }
"TỔNG PASS=$pass"
