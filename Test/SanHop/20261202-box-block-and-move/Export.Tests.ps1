param([string]$Mode,[string]$Bin)
$ErrorActionPreference='Stop'
if(-not $Bin){$Bin=Join-Path $PSScriptRoot "$Mode\bin"}
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$n.dll"))}
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic';$inst=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$checks=[Collections.Generic.List[string]]::new();function Check($ok,$label){if(-not $ok){throw "FAIL $label"};$checks.Add($label)}
function Json($v){[Newtonsoft.Json.JsonConvert]::SerializeObject($v)}
$b=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
$e=[Collections.Generic.List[string]]::new();$export=[kcs_sanhop_core.molFunc_PlanExport];$scan=[kcs_sanhop_core.molFunc_ScanData]
$select=$export.GetMethod('Build_Plan_Sheets_Ex_Select',$flags)
$native=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
foreach($f in $b.Floors){
 if($f.Plan.Boxes.Count -eq 0){continue}
 $p=$f.Plan;$p.TitleBlock=$b.TitleBlock;$source=Json $p
 foreach($kind in [kcs_sanhop_core.ENUM_PlanSheet]::Boxes,[kcs_sanhop_core.ENUM_PlanSheet]::ShearRebar){
  $out=$export::Build_Plan_Output($p,$kind,$e,$f,$false)
  Check ($null -ne $out -and $e.Count -eq 0) "$($f.Name) $kind export succeeds: $e"
  $parents=@($out|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock] -and $_.block_name.EndsWith('_HOP')})
  Check ($parents.Count -eq 1) "$($f.Name) $kind one parent block"
  Check (@($out|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock] -and $_.IsBoxBlock}).Count -eq 0) "$($f.Name) $kind no loose box references"
  $children=$scan::Restore_Scan_Objects($parents[0].Members)
  Check ($children.Count -eq $p.Boxes.Count -and @($children|Where-Object {-not $_.IsBoxBlock}).Count -eq 0) "$($f.Name) $kind all boxes nested once"
  $sheets=$select.Invoke($null,[object[]]@($p,$e,[string]$f.Name,$kind,$false,$null,$false));$sheet=$sheets[0]
  $offset=$sheet.GetType().GetProperty('LayoutOffset',$inst).GetValue($sheet)
  $frameOrigin=$sheet.FrameBounds.Get_P1();$good=$true;$lower=0
  for($i=0;$i -lt $children.Count;$i++){
   $child=$children[$i];$box=$p.Boxes[$i]
   $xmin=($box.Points.X|Measure-Object -Minimum).Minimum;$ymin=($box.Points.Y|Measure-Object -Minimum).Minimum
   $wantX=[decimal]$xmin+$offset.X-$frameOrigin.X;$wantY=[decimal]$ymin+$offset.Y-$frameOrigin.Y
   $actualX=$child.insertPoint.X+$parents[0].insertPoint.X;$actualY=$child.insertPoint.Y+$parents[0].insertPoint.Y
   if([math]::Abs($wantX-$actualX) -gt 0.001 -or [math]::Abs($wantY-$actualY) -gt 0.001){$good=$false}
   $primitives=$scan::Restore_Scan_Objects($child.Members)
   if($box.IsLowered){$lower++;if($primitives.Count -ne 2 -or $child.block_name -notlike '*HA_COT*'){$good=$false}}elseif($primitives.Count -ne 1){$good=$false}
   $bulges=@($primitives[0].bulges|Where-Object {[math]::Abs($_) -gt 0.001});if($bulges.Count -ne 4){$good=$false}
  }
  Check $good "$($f.Name) $kind positions, lowered diagonals and rounded corners preserved"
  $script:definitions=@{}
  $create=[Func[string,kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData,string]]{
   param($name,$members);$script:definitions[$name]=$members
   foreach($child in $members){if($child -is [kcs_sanhop_core.cSTR_DrawingPlanBlock]){throw 'unresolved nested block'}}
   return $name
  }
  $payload=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new();foreach($parent in $parents){$payload.Add($parent)}; $materialized=$scan::Materialize_Plan_Blocks($payload,$create)
  Check ($materialized.Count -eq 1 -and $definitions[$parents[0].block_name].Count -eq $p.Boxes.Count) "$($f.Name) $kind materialized to one CAD insert with all children"
  $unique=@($children.block_name|Sort-Object -Unique).Count
  Check ($definitions.Count -eq $unique+1) "$($f.Name) $kind reuse each child definition"
  if($f.Name -in 'Tầng 2','Tầng 3' -and $kind -eq [kcs_sanhop_core.ENUM_PlanSheet]::Boxes){$native.Add($parents[0])}
 }
 Check ((Json $p) -ceq $source) "$($f.Name) export source unchanged"
}
$buildingBefore=Json $b
$all=$export::Build_Building_Plan_Output($b,$e,$false)
Check ($null -ne $all -and $e.Count -eq 0) "all floors export succeeds: $e"
Check (@($all|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock] -and $_.IsBoxBlock}).Count -eq 0) 'all floors contain no loose boxes'
$allParents=@($all|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock] -and $_.block_name.EndsWith('_HOP')})
Check ($allParents.Count -gt 0 -and @($allParents.block_name|Sort-Object -Unique).Count -eq $allParents.Count) 'all floor sheet block names unique'
Check ((Json $b) -ceq $buildingBefore) 'whole building unchanged'
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Mode-box-blocks.json"),(Json ($scan::Capture_Scan_Objects($native))))
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Mode-export-checks.json"),($checks|ConvertTo-Json))
"PASS $($checks.Count) export checks; $($allParents.Count) box groups across exported sheets"