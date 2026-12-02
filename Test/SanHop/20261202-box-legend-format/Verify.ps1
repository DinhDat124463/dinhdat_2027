param([string]$Mode,[string]$Bin)
$ErrorActionPreference='Stop'
if(-not $Bin){$Bin=Join-Path $PSScriptRoot "$Mode\bin"}
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$appFile='kcs_sanhop_app.exe'
if($Mode -like '*AutoCAD*'){
 $appFile='kcs_sanhop_oda.dll';$cad='C:\Program Files\Autodesk\AutoCAD 2023';$env:PATH=$cad+';'+$env:PATH
 foreach($n in 'AcCoreMgd','AcDbMgd','AcMgd'){[void][Reflection.Assembly]::LoadFrom((Join-Path $cad "$n.dll"))}
}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $Bin $appFile));$mw=$asm.GetType('kcs_sanhop_app.MainWindow',$true)
$instance=[Reflection.BindingFlags]'Instance,Public,NonPublic';$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};$checks.Add($label)}
function Json($v){[Newtonsoft.Json.JsonConvert]::SerializeObject($v)}
function Field($name){return ,$mw.GetField($name,$instance).GetValue($w)}
function SetField($name,$v){$mw.GetField($name,$instance).SetValue($w,$v)}
function Call($name,$values){return ,$mw.GetMethod($name,$instance).Invoke($w,$values)}
function ReadBuilding($path){[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($path),[kcs_sanhop_core.cSTR_SanHopBuilding])}
$run=Join-Path $PSScriptRoot "$Mode-ui";[void][IO.Directory]::CreateDirectory($run)
$dest=Join-Path $run 'project.sanhop';$errors=[Collections.Generic.List[string]]::new()
$app=[Windows.Application]::Current;if(-not $app){$app=[Windows.Application]::new()}
$w=$mw.GetConstructor($instance,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@([string](Join-Path $run 'settings.json'),$false))
SetField 'sessionPath' ([string](Join-Path $run 'session.sanhop'))
function OpenFloor($floorName){
 $d=ReadBuilding (Join-Path $PSScriptRoot 'input.sanhop');$f=@($d.Floors|Where-Object Name -eq $floorName)[0]
 $d.ActiveFloorId=$f.Id;$d.ProjectPath=$dest;[IO.File]::WriteAllText($dest,(Json $d))
 OpenCopy
}
function OpenCopy {
 $load=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$static)
 $a=[object[]]@([string]$dest,$null,$null,$errors,$false);$p=$load.Invoke($null,$a)
 if(-not $p){throw ($errors -join '; ')}
 [void](Call 'Set_Opened_Building' ([object[]](,$a[1])));[void](Call 'Apply_Opened_Project' ([object[]]@($p,$a[2],[string]$dest)))
 $w.FindName('rdbBoxes').IsChecked=$true
}
function Click($name){$ctrl.FindName($name).RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))}
function VerifyLayout($label){
 $e=[Collections.Generic.List[string]]::new()
 $p=Call 'Capture_Project' ([object[]]@([string]$dest))
 $caps=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($x in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.ColumnCaps)){$caps.Add($x)}
 $markers=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
 $actual=[kcs_sanhop_core.molFunc_BoxPlacement]::Lay_Boxes($markers,'','KCS_CHI','',$p.Beams,$caps,$p.LoweredRegions,$p.BoxOrigin,$p.BoxSettings,$e,$p.Slabs,$p.Columns,$null)
 Check ($e.Count -eq 0) "$label core succeeds"
 Check ((Json $actual) -ceq (Json (Field 'placedBoxes'))) "$label UI equals recomputed layout"
 Check (Call 'Boxes_Are_Current' ([object[]]@())) "$label layout key current"
 $saved=ReadBuilding $dest;$sf=($saved.Floors|Where-Object Id -eq $saved.ActiveFloorId).Plan
 Check ((Json $sf.BoxOrigin) -ceq (Json $p.BoxOrigin)) "$label origin saved"
 Check ((Json $sf.Boxes) -ceq (Json $actual)) "$label boxes saved"
}
OpenFloor 'Tầng 2'
$ctrl=$w.FindName('boxLayoutControl').FindName('boxSettingsControl')
$normal=$ctrl.FindName('txtNormalBoxName')
$lowered=$ctrl.FindName('txtLoweredBoxName')
function EditName($textBox,$value){
 $textBox.Text=$value
 $textBox.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent,$textBox))
}
function VerifyLabels($a,$b){
 Check ($ctrl.FindName('lblNormalQuantity').Text -eq ($a+': 150') -and $ctrl.FindName('lblLoweredQuantity').Text -eq ($b+': 12')) "sidebar 150/12 $a / $b"
 $scene=$w.FindName('mainDrawingVisual').SYS_DrawingObjectData
 $labels=@($scene|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]}|ForEach-Object {$_.text_string})
 Check (@($labels|Where-Object {$_ -ceq ('– '+$a+': 150 CÁI')}).Count -eq 1 -and @($labels|Where-Object {$_ -ceq ('– '+$b+': 12 CÁI')}).Count -eq 1) "plan legend $a / $b"
}
Check ($normal.Text -eq '' -and $lowered.Text -eq '') 'old file opens with blank optional names'
VerifyLabels 'Hộp không hạ cốt' 'Hộp hạ cốt'
$before=Json (Field 'placedBoxes')
$oldKey=Field 'boxLayoutKey'
EditName $normal ' Hộp thử H20 '
EditName $lowered 'Hộp thấp H15'
VerifyLabels 'Hộp thử H20' 'Hộp thấp H15'
Check ((Json (Field 'placedBoxes')) -ceq $before -and (Field 'boxLayoutKey') -ceq $oldKey -and (Call 'Boxes_Are_Current' ([object[]]@()))) 'geometry and existing layout key preserved'
$building=ReadBuilding $dest
$f=($building.Floors|Where-Object Name -eq 'Tầng 2')
$p=$f.Plan
Check ($p.BoxNames.Normal -ceq 'Hộp thử H20' -and $p.BoxNames.Lowered -ceq 'Hộp thấp H15') 'saved per floor'
Check (@($building.Floors|Where-Object {$_.Id -ne $f.Id -and ($_.Plan.BoxNames.Normal -or $_.Plan.BoxNames.Lowered)}).Count -eq 0) 'other floors keep default names'
OpenCopy
VerifyLabels 'Hộp thử H20' 'Hộp thấp H15'
Check ($normal.Text -ceq 'Hộp thử H20' -and $lowered.Text -ceq 'Hộp thấp H15') 'both inputs restored'
$p.TitleBlock=$building.TitleBlock
$e=[Collections.Generic.List[string]]::new()
$out=[kcs_sanhop_core.molFunc_PlanExport]::Build_Plan_Output($p,[kcs_sanhop_core.ENUM_PlanSheet]::Boxes,$e,$f,$false)
Check ($e.Count -eq 0 -and $out.Count -gt 0) "export $e"
$footer=@($out|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock] -and $_.block_name.EndsWith('_GHI_CHU')})[0]
$members=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($footer.Members)
$texts=@($members|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]}|ForEach-Object {$_.text_string})
Check (@($texts|Where-Object {$_ -ceq '– Hộp thử H20: 150 CÁI'}).Count -eq 1 -and @($texts|Where-Object {$_ -ceq '– Hộp thấp H15: 12 CÁI'}).Count -eq 1) 'exported CAD note block uses exact name and count format'
$signature=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Get_Plan_Floor_Groups_Ex_Signature',$static)
$boxKind=[kcs_sanhop_core.ENUM_PlanSheet]::Boxes
$rebarKind=[kcs_sanhop_core.ENUM_PlanSheet]::BottomRebar
$sig=$signature.Invoke($null,[object[]]@($p,$boxKind,$null))
$other=$signature.Invoke($null,[object[]]@($p,$rebarKind,$null))
$p.BoxNames.Normal='Đổi tên'
Check ($sig -cne $signature.Invoke($null,[object[]]@($p,$boxKind,$null)) -and $other -ceq $signature.Invoke($null,[object[]]@($p,$rebarKind,$null))) 'only box sheets with different displayed names split'
EditName $normal ' '
VerifyLabels 'Hộp không hạ cốt' 'Hộp thấp H15'
OpenCopy
VerifyLabels 'Hộp không hạ cốt' 'Hộp thấp H15'
$legend=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Render_Box_Plan_Quantities',$static)
$sample=[Collections.Generic.List[kcs_sanhop_core.cSTR_PlacedBox]]::new()
$names=[kcs_sanhop_core.cSTR_BoxNames]::new()
$names.Normal='H12.5+6'
$names.Lowered='H9.5+6'
$bounds=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(0,0,5000,5000)
foreach($i in 1..118){
 $box=[kcs_sanhop_core.cSTR_PlacedBox]::new()
 $box.IsLowered=$i -gt 92
 $box.Height=150+$i
 $sample.Add($box)
}
function ReadLegend{
 $drawing=$legend.Invoke($null,[object[]]@($sample,$bounds,[decimal]0,[int]50,$names))
 $drawing | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]} | ForEach-Object {$_.text_string}
}
$lines=@(ReadLegend)
Check ($lines.Count -eq 3 -and $lines[1] -ceq '– H12.5+6: 92 CÁI' -and $lines[2] -ceq '– H9.5+6: 26 CÁI') 'exact example, mixed heights count by box type'
$sample.RemoveRange(0,92)
$lines=@(ReadLegend)
Check ($lines.Count -eq 2 -and $lines[1] -ceq '– H9.5+6: 26 CÁI') 'omit absent normal box type'
$sample.Clear()
Check (@(ReadLegend).Count -eq 0) 'empty floor has no legend'
$checks | ForEach-Object {"PASS $_"}


