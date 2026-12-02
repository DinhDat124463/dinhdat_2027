$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin=Join-Path $PSScriptRoot 'ODA\bin'
Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_common_wpf','kcs_sanhop_core','kcs_common_oda','kcs_sanhop_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$app=[Windows.Application]::new()
$asm=[Reflection.Assembly]::LoadFrom("$bin\kcs_sanhop_app.exe")
$mwType=$asm.GetType('kcs_sanhop_app.MainWindow')
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$window=$mwType.GetConstructor($flags,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@("$PSScriptRoot\settings.json",$false))
$editor=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.vBottomRebar'))
$points=@([kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0),[kcs_common.clsSYS_TYPE+cSTR_Point]::new(5000,0),[kcs_common.clsSYS_TYPE+cSTR_Point]::new(2500,-1000),[kcs_common.clsSYS_TYPE+cSTR_Point]::new(2500,1000))
function Check($value,[string]$name){if(!$value){throw $name};"PASS $name"}
$errors=[Collections.Generic.List[string]]::new()
$cfg=[kcs_sanhop_core.cSTR_BottomRebarSettings]::new()
$cfg.BarInfo.Fi=10
$cfg.BarInfo.A=200
$cfg.BarInfo.N=0
$pick=[Func[string,kcs_common.clsSYS_TYPE+cSTR_Point,kcs_common.clsSYS_TYPE+cSTR_Point]]{param($prompt,$base) $script:pickIndex++; if($script:cancelAt -eq $script:pickIndex){return $null}; return $points[$script:pickIndex-1]}
$commit=[Func[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData,bool]]{param($data) $script:raw=$data;return $true}
$cfg.DrawRange=$false
foreach($at in 3,4){
 $script:cancelAt=$at;$script:pickIndex=0;$script:raw=$null
 $ok=[kcs_sanhop_core.molFunc_BottomRebar]::Draw_Bottom_Rebar($cfg,$pick,$commit,$errors)
 Check (!$ok -and $null -eq $script:raw -and $script:pickIndex -eq $at) "Cancel P$at leaves drawing untouched"
}
$script:cancelAt=0
foreach($visible in $false,$true){
 foreach($showQty in $false,$true){
  $script:pickIndex=0
  $cfg.DrawRange=$visible
  $cfg.TagFormat='%%cdk@kc'
  if($showQty){$cfg.TagFormat='sl%%cdk@kc'}
  $ok=[kcs_sanhop_core.molFunc_BottomRebar]::Draw_Bottom_Rebar($cfg,$pick,$commit,$errors)
  Check ($ok -and $script:pickIndex -eq 4 -and $raw.Count -eq 2) "P1..P4 and range saved (visible=$visible quantity=$showQty)"
  $numbered=[kcs_sanhop_core.molFunc_BottomRebar]::Number_Rebar($raw)
  $records=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($numbered)
  $restored=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($records)
  $groups=[kcs_sanhop_core.molFunc_SlabSchedule].GetMethod('Build_Slab_Schedule_Ex_Read_Groups',$static).Invoke($null,[object[]](,$records))
  Check ($groups[0].GetType().GetProperty('Rows',$flags).GetValue($groups[0])[0].SL -eq 11) 'schedule quantity after round-trip = 11'
  $rendered=[kcs_sanhop_core.molFunc_BottomRebar]::Render_Bottom_Rebar($restored,50,$false,$errors)
  $editor.FindName('chkDrawRange').IsChecked=$visible
  $preview=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
  [void]$mwType.GetMethod('Add_Slab_Rebar_Preview',$flags).Invoke($window,[object[]]@($preview,$rendered,[kcs_common.clsSYS_TYPE+ENUM_ElementType]::Slab_Rebar_Bottom,$editor))
  $leaders=@($preview | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLeader]})
  $texts=@($preview | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]})
  $circles=@($preview | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingCircle]})
  Check ($leaders.Count -eq 2*[int]$visible -and $texts.Count -eq 2 -and $circles.Count -eq 1 -and $texts[1].text_string -eq '1' -and ($texts[0].text_string.StartsWith('11') -eq $showQty)) "plan leaders=$($leaders.Count), note=$($texts[0].text_string), mark=1"
  $sheet=[kcs_sanhop_core.cSTR_PlanSheet]::new()
  $sheet.Kind=[kcs_sanhop_core.ENUM_PlanSheet]::BottomRebar
  $cad=[kcs_sanhop_core.molFunc_BottomRebar]::Render_Bottom_Rebar($restored,50,$true,$errors)
  $sheet.RebarObjects.AddRange($cad);$sheet.Objects.AddRange($cad)
  [void][kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Output_Ex_Prepare_Rcs_Rebar',$static).Invoke($null,[object[]](,$sheet))
  $bar=$sheet.Objects[0]
  Check ($sheet.Objects.Count -eq 1 -and $null -ne $bar.TagCircle -and $null -ne $bar.RangeStart -and $null -ne $bar.RangeEnd) 'native payload retains quantity geometry and tag'
  $dwg="$PSScriptRoot\range-$visible-$showQty.dwg"
  $v=[kcs_common_oda.ctrODA_Object]::new()
  try{
   if(!$v.CreateNewDrawing($dwg)){throw 'Create DWG'}
   $client=[kcs_sanhop_oda.clsOdaCadClient]::new($v)
   $client.Insert_At_Point($sheet.Objects,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(100,200),$null)
   $v.SaveDrawing($false)
  }finally{$v.Dispose()}
  $v=[kcs_common_oda.ctrODA_Object]::new()
  try{
   if(!$v.OpenFile($dwg)){throw 'Reopen DWG'}
   $dimCount=0;$tagCount=0;$barCount=0
   foreach($ent in $v.ReadModelSpaceEntities()){
    if($v.ReadEntityXData($ent.Handle,'RCS_TAG')){$tagCount++}
    if($v.ReadEntityXData($ent.Handle,'RCS_DIM')){$dimCount++}
    $rcs=$v.ReadEntityXData($ent.Handle,'RCS_REBAR')
    if($rcs){$barCount++;if(!$rcs.Contains('$11$10$200$')){throw "Wrong DWG quantity: $rcs"}}
   }
   Check ($barCount -eq 1 -and $tagCount -eq 1 -and $dimCount -eq [int]$visible) "reopened DWG range=$visible showQuantity=$showQty, native tag=$tagCount DIM=$dimCount qty=11"
  }finally{$v.Dispose()}
 }
}


