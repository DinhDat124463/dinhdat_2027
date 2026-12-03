param([string]$Bin,[string]$Mode,[switch]$Baseline)
$ErrorActionPreference='Stop'; Set-Location -LiteralPath $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$module=[kcs_sanhop_core.molFunc_ShearRebar];$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$checks=[Collections.Generic.List[string]]::new();$errors=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label : $($errors -join '; ')"};$checks.Add($label)}
function Json($o){[Newtonsoft.Json.JsonConvert]::SerializeObject($o)}
function CopyPlan($p){[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $p),[kcs_sanhop_core.cSTR_SanHopProject])}
function Length($item){([kcs_common.clsSYS_TYPE+cSTR_Line]::new($item.StartPoint,$item.EndPoint)).Get_L()}
function DrawSig($items){Json ([kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($module::Render_Shear_Rebar($items,$false)))}
function Legend($p){$a=[object[]]@($p.ShearRebars,[kcs_common.clsSYS_TYPE+cSTR_Line]::new(0,0,1000,1000),[decimal]0,[int]50,$p.ShearRebarSettings);$r=$module.GetMethod('Render_Shear_Rebar_Legend',$flags).Invoke($null,$a);return ($r.text_string -join "`n")}
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
$beforeAll=Json $building;$defaults=@{}
if(-not $Baseline){$reference=ConvertFrom-Json ([IO.File]::ReadAllText("$PSScriptRoot\baseline.json"))}
foreach($floor in $building.Floors){
 if($floor.Name -eq 'Tầng 1'){continue}
 $p=CopyPlan $floor.Plan;$p.ShearRebars.Clear();$before=Json $p
 $items=$module::Build_Shear_Rebar($p,$errors)
 Check ($null -ne $items -and $errors.Count -eq 0) "$($floor.Name) defaults build"
 Check ((Json $p) -ceq $before) "$($floor.Name) build does not mutate source"
 $key=$module::Get_Shear_Rebar_Layout_Key($p);$draw=DrawSig $items
 if($Baseline){$defaults[$floor.Name]=@{Items=(Json $items);Key=$key;Drawing=$draw};continue}
 $ref=$reference.($floor.Name)
 Check ((Json $items) -ceq $ref.Items) "$($floor.Name) default placements unchanged"
 Check ($key -ceq $ref.Key) "$($floor.Name) legacy source key unchanged"
 Check ($draw -ceq $ref.Drawing) "$($floor.Name) default symbols unchanged"
 $p.ShearRebars=$items;$p.ShearRebarLayoutKey=$key
 Check ($module::Check_Shear_Rebar_Current($p,$errors)) "$($floor.Name) default current"
 $ctBefore=Json @($items|Where-Object Kind -eq Punching)
 foreach($length in [decimal]600.5,[decimal]1200){
  $p.ShearRebarSettings.PunchingDiameter=12;$p.ShearRebarSettings.ShearDiameter=10;$p.ShearRebarSettings.ClusterLength=$length
  Check (-not $module::Check_Shear_Rebar_Current($p,$errors)) "$($floor.Name) setting change invalidates layout"
  $before=Json $p;$pending=$module::Build_Shear_Rebar($p,$errors)
  Check ($null -ne $pending -and $errors.Count -eq 0) "$($floor.Name) L=$length builds"
  Check ((Json $p) -ceq $before) "$($floor.Name) L=$length leaves input unchanged"
  $cc=@($pending|Where-Object Kind -eq Shear)
  Check (@($cc|Where-Object {[math]::Abs((Length $_)-$length) -gt 0.001}).Count -eq 0) "$($floor.Name) every automatic CC has L=$length"
  Check ((Json @($pending|Where-Object Kind -eq Punching)) -ceq $ctBefore) "$($floor.Name) CT layout/pitch unchanged L=$length"
  $p.ShearRebars=$pending;$p.ShearRebarLayoutKey=$module::Get_Shear_Rebar_Layout_Key($p)
  Check ($module::Check_Shear_Rebar_Current($p,$errors)) "$($floor.Name) rebuilt layout current"
  $legend=Legend $p
  Check ($legend.Contains('%%c12a150') -and $legend.Contains('%%c10, L='+$length.ToString('0.###'))) "$($floor.Name) legend diameter/actual length"
 }
}
if($Baseline){[IO.File]::WriteAllText("$PSScriptRoot\baseline.json",(ConvertTo-Json $defaults -Depth 6));'Saved baseline for 7 real floors';exit}
Check ((Json $building) -ceq $beforeAll) 'all source floors unchanged'
# Legacy load and real persistence including nondefault settings.
$p=CopyPlan ($building.Floors|Where-Object Name -eq 'Tầng 6').Plan
$p.TitleBlock=$building.TitleBlock;$p.ShearRebars.Clear();$p.ShearRebars=$module::Build_Shear_Rebar($p,$errors);$p.ShearRebarLayoutKey=$module::Get_Shear_Rebar_Layout_Key($p)
$path="$PSScriptRoot\$Mode-roundtrip.sanhop"
$legacy=[regex]::Replace((Json $p),',"ShearRebarSettings":\{[^}]*\}','');[IO.File]::WriteAllText($path,$legacy)
$source=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new();$loaded=[kcs_sanhop_core.molFunc_Project]::Load_Project($path,[ref]$source,$errors,$false)
Check ($null -ne $loaded -and $loaded.ShearRebarSettings.PunchingDiameter -eq 10 -and $loaded.ShearRebarSettings.ShearDiameter -eq 8 -and $loaded.ShearRebarSettings.ClusterLength -eq 900) 'old file gets defaults'
Check ($module::Check_Shear_Rebar_Current($loaded,$errors)) 'old file valid layout accepted without regenerating'
# Preserve manually positioned 900 mm CC while changing automatic length to 600 mm.
$manual=@($p.ShearRebars|Where-Object Kind -eq Shear)[0];$manual.IsManual=$true;$manualBefore=Json $manual
$p.ShearRebarSettings.PunchingDiameter=16;$p.ShearRebarSettings.ShearDiameter=12;$p.ShearRebarSettings.ClusterLength=600
$p.ShearRebars=$module::Build_Shear_Rebar($p,$errors)
Check ($null -ne $p.ShearRebars -and $errors.Count -eq 0) 'mixed manual and automatic lengths build'
Check ((Json ($p.ShearRebars|Where-Object IsManual)) -ceq $manualBefore) 'manual ID endpoints source key and length retained'
$p.ShearRebarLayoutKey=$module::Get_Shear_Rebar_Layout_Key($p)
$legend=Legend $p;Check ($legend.Contains('%%c16a150') -and $legend.Contains('%%c12, L=600:') -and $legend.Contains('%%c12, L=900:')) 'mixed lengths have accurate legend rows'
Check ([kcs_sanhop_core.molFunc_Project]::Save_Project($path,$p,$errors)) 'save nondefault settings'
$loaded=[kcs_sanhop_core.molFunc_Project]::Load_Project($path,[ref]$source,$errors,$false)
Check ($null -ne $loaded -and (Json $loaded.ShearRebarSettings) -ceq (Json $p.ShearRebarSettings)) 'load retains diameter and length'
Check ((Json $loaded.ShearRebars) -ceq (Json $p.ShearRebars)) 'load retains mixed geometry'
Check ($module::Check_Shear_Rebar_Current($loaded,$errors)) 'roundtrip source key valid'
$ids=[Collections.Generic.List[int]]::new();$auto=@($p.ShearRebars|Where-Object { $_.Kind -eq 'Shear' -and -not $_.IsManual })[0];$ids.Add($auto.Id)
$moved=$module::Move_Shear_Rebar($p,$ids,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0),$errors)
Check ($null -ne $moved -and (Length ($moved|Where-Object Id -eq $auto.Id)) -eq 600) 'move validates actual nondefault length'
# Export uses the same geometry and configured legend.
$args1=[object[]]@($p,$errors,'Tầng 6',[kcs_sanhop_core.ENUM_PlanSheet]::ShearRebar,$true,$null,$false)
$sheets=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Sheets_Ex_Select',$flags).Invoke($null,$args1)
Check ($null -ne $sheets -and $errors.Count -eq 0) 'CAD sheet generation with configured CT/CC'
$sheet=@($sheets|Where-Object Kind -eq ShearRebar)[0];$texts=$sheet.FooterObjects.text_string -join "`n"
Check ($texts.Contains('%%c16a150') -and $texts.Contains('%%c12, L=600:') -and $texts.Contains('%%c12, L=900:')) 'CAD footer matches actual mixed lengths and diameters'
$expected=$module::Render_Shear_Rebar($p.ShearRebars,$false)
Check ($sheet.RebarObjects.Count -eq $expected.Count) 'CAD symbol count matches preview'
# Very long L cannot silently shrink to fit.
$p.ShearRebarSettings.ClusterLength=100000;$p.ShearRebars.Clear();$long=$module::Build_Shear_Rebar($p,$errors)
Check ($null -ne $long -and @($long|Where-Object Kind -eq Shear).Count -eq 0) 'oversize CC omitted instead of shortened'
foreach($field in 'PunchingDiameter','ShearDiameter','ClusterLength'){
 $s=[kcs_sanhop_core.cSTR_ShearRebarSettings]::new();$s.$field=0
 Check (-not $module::Validate_Shear_Rebar_Settings($s,$errors) -and $errors.Count -gt 0) "reject zero $field"
 $s.$field=-1;Check (-not $module::Validate_Shear_Rebar_Settings($s,$errors)) "reject negative $field"
}
Check (-not $module::Validate_Shear_Rebar_Settings($null,$errors)) 'reject missing settings'
# Four symbols stay inside even a short/fractional CC, in either orientation.
foreach($len in [decimal]1,[decimal]100,[decimal]600.5,[decimal]1200){foreach($vertical in $false,$true){
 $item=[kcs_sanhop_core.cSTR_ShearRebar]::new();$item.Id=1;$item.Kind='Shear';$item.StartPoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0)
 $item.EndPoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($len,0);if($vertical){$item.EndPoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,$len)}
 $list=[Collections.Generic.List[kcs_sanhop_core.cSTR_ShearRebar]]::new();$list.Add($item);$drawing=$module::Render_Shear_Rebar($list,$false)
 $circles=@($drawing|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingCircle]})
 Check ($circles.Count -eq 4) "4 CC circles L=$len vertical=$vertical"
 foreach($circle in $circles){$axis=$circle.center_point.X;if($vertical){$axis=$circle.center_point.Y};Check ($axis-$circle.radius -ge 0 -and $axis+$circle.radius -le $len) "circle within actual CC L=$len vertical=$vertical"}
}}
# Floor export grouping includes CT/CC parameters while unrelated sheets still group.
$signature=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Get_Plan_Floor_Groups_Ex_Signature',$flags)
$a=CopyPlan ($building.Floors|Where-Object Name -eq 'Tầng 6').Plan;$b=CopyPlan $a
$kind=[kcs_sanhop_core.ENUM_PlanSheet]::ShearRebar
$original=$signature.Invoke($null,[object[]]@($a,$kind,$null))
Check ($original -ceq $signature.Invoke($null,[object[]]@($b,$kind,$null))) 'identical CT/CC floors can group'
foreach($field in 'PunchingDiameter','ShearDiameter','ClusterLength'){
 $b=CopyPlan $a;$b.ShearRebarSettings.$field+=1
 Check ($original -cne $signature.Invoke($null,[object[]]@($b,$kind,$null))) "different $field prevents merging CT/CC sheets"
 $boxKind=[kcs_sanhop_core.ENUM_PlanSheet]::Boxes
 Check ($signature.Invoke($null,[object[]]@($a,$boxKind,$null)) -ceq $signature.Invoke($null,[object[]]@($b,$boxKind,$null))) "different $field does not split box sheets"
}
# Malformed persisted configuration is rejected on open.
$badPath="$PSScriptRoot\$Mode-invalid.sanhop"
foreach($settings in $null,[kcs_sanhop_core.cSTR_ShearRebarSettings]::new()){
 $invalid=CopyPlan $a;$invalid.ShearRebarSettings=$settings
 if($null -ne $settings){$settings.ClusterLength=0}
 [IO.File]::WriteAllText($badPath,(Json $invalid));$bad=[kcs_sanhop_core.molFunc_Project]::Load_Project($badPath,[ref]$source,$errors,$false)
 Check ($null -eq $bad -and $errors.Count -gt 0) 'invalid persisted settings rejected'
}
[IO.File]::WriteAllText("$PSScriptRoot\core-$Mode-checks.json",(ConvertTo-Json $checks));"PASS $($checks.Count) Core checks"