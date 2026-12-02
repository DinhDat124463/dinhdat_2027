$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'ODA\bin'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};"PASS $label"}
function As-Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data,[Newtonsoft.Json.Formatting]::None)}
function Copy-Of($data){return ,[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $data),$data.GetType())}
$asm=[kcs_sanhop_core.molFunc_ColumnCap].Assembly
function Method($name){foreach($t in $asm.GetTypes()){$m=$t.GetMethod($name,$static);if($m){return $m}};throw "missing $name"}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$v=$args0[$i];if($null -ne $v){$v=$v.psobject.BaseObject};$a[$i]=$v}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}

$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$before=As-Json $building
$restore=Method 'Restore_Scan_Objects'
$captureObjects=(Method 'Capture_Scan_Objects')
$openingsOf=Method 'Get_Plan_Structural_Openings'
$defaultOrigin=Method 'Get_Default_Box_Origin'
$boundaries=Method 'Get_Structural_Boundaries'
$lay=Method 'Lay_Boxes'
$slab=Method 'Rebuild_Automatic_Slab_Rebar'
$capRebuild=Method 'Rebuild_Automatic_Cap_Rebar'
$isAuto=Method 'Is_Automatic_Bottom_Rebar'

$settings=New-Object kcs_sanhop_core.cSTR_BottomRebarSettings
$settings.Direction=[kcs_common.clsSYS_TYPE+ENUM_Direction]::X
$settings.BarInfo.Fi=10; $settings.BarInfo.A=200
$boxSettings=New-Object kcs_sanhop_core.cSTR_BoxSettings
$layoutFloors=0
foreach($floor in $building.Floors){
 $plan=$floor.Plan
 if($null -eq $plan -or $plan.Beams.Count -eq 0){"skip $($floor.Name): no beams";continue}
 $layoutFloors++
 $openings=Call $openingsOf $plan
 Check ($null -ne $openings) "openings resolved: $($floor.Name) ($($openings.Count))"

 # Gốc mặc định = min X/Y của biên sàn
 $errors=[Collections.Generic.List[string]]::new()
 $origin=Call $defaultOrigin (Copy-Of $plan.Beams) (Copy-Of $plan.Columns) $errors
 $errors2=[Collections.Generic.List[string]]::new()
 $envs=Call $boundaries (Copy-Of $plan.Beams) (Copy-Of $plan.Columns) $errors2
 $pts=$envs | ForEach-Object { $_.Points }
 $minX=($pts | Measure-Object X -Minimum).Minimum; $minY=($pts | Measure-Object Y -Minimum).Minimum
 Check ($errors.Count -eq 0 -and [Math]::Abs([double]$origin.X - $minX) -lt 0.001 -and [Math]::Abs([double]$origin.Y - $minY) -lt 0.001) "default origin = bottom-left of slab boundary: $($floor.Name) ($($origin.X), $($origin.Y))"

 # Rải hộp: Nothing ≡ truyền gốc mặc định tường minh
 $caps=[System.Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($c in (Call $restore $plan.ColumnCaps)){ if($c -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]){$caps.Add($c)} }
 $e1=[Collections.Generic.List[string]]::new(); $e2=[Collections.Generic.List[string]]::new()
 $auto=Call $lay (Call $restore $openings) '' 'KCS_CHI' '' (Copy-Of $plan.Beams) $caps (Copy-Of $plan.LoweredRegions) $null $boxSettings $e1 (Copy-Of $plan.Slabs) (Copy-Of $plan.Columns) $null
 $explicit=Call $lay (Call $restore $openings) '' 'KCS_CHI' '' (Copy-Of $plan.Beams) $caps (Copy-Of $plan.LoweredRegions) $origin $boxSettings $e2 (Copy-Of $plan.Slabs) (Copy-Of $plan.Columns) $null
 "  boxes auto=$($auto.Count) errors=$($e1 -join ' ')"
 Check ((As-Json $auto) -ceq (As-Json $explicit) -and ($e1 -join '|') -eq ($e2 -join '|')) "Lay_Boxes without origin equals explicit default origin: $($floor.Name)"
 if($auto.Count -gt 0){
  $minBoxX=($auto | ForEach-Object { $_.Points } | Measure-Object X -Minimum).Minimum
  $minBoxY=($auto | ForEach-Object { $_.Points } | Measure-Object Y -Minimum).Minimum
  Check ($minBoxX -ge [double]($origin.X + $boxSettings.OriginOffsetX) - 0.001 -and $minBoxY -ge [double]($origin.Y + $boxSettings.OriginOffsetY) - 0.001) "boxes start at or after default origin + offset: $($floor.Name)"
 }

 # Thép sàn tự động: giữ thép thủ công, chạy lại cho cùng kết quả
 foreach($layer in 'Bottom','Top'){
  $s=Copy-Of $settings
  if($layer -eq 'Top'){$s.DrawingLayer=[kcs_common.clsSYS_TYPE+ENUM_DrawingObjectLayer]::STEEL_TOP}
  $source=if($layer -eq 'Top'){$plan.TopRebars}else{$plan.BottomRebars}
  $existing=Call $restore $source
  $manualBefore=@($existing | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] -and -not ((Call $isAuto $_ ([kcs_common.clsSYS_TYPE+ENUM_Direction]::X)) -or (Call $isAuto $_ ([kcs_common.clsSYS_TYPE+ENUM_Direction]::Y))) }).Count
  $errs=[Collections.Generic.List[string]]::new(); $count=0
  $p=$slab.GetParameters(); $a=New-Object object[] $p.Count
  $a[0]=$existing;$a[1]=$openings;$a[2]=(Copy-Of $plan.Beams);$a[3]=(Copy-Of $plan.Columns);$a[4]=$s;$a[5]=$errs;$a[6]=0;$a[7]=$null
  $result=$slab.Invoke($null,$a); $count=$a[6]
  if($null -eq $result){"  $layer rebar failed: $($errs -join ' ')";continue}
  $manualAfter=@($result | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] -and -not ((Call $isAuto $_ ([kcs_common.clsSYS_TYPE+ENUM_Direction]::X)) -or (Call $isAuto $_ ([kcs_common.clsSYS_TYPE+ENUM_Direction]::Y))) }).Count
  Check ($manualAfter -eq $manualBefore) "$layer manual bars kept: $($floor.Name) ($manualBefore)"
  Check ($count -gt 0) "$layer automatic bars created: $($floor.Name) ($count)"
  $a2=New-Object object[] $p.Count
  $a2[0]=$result;$a2[1]=$openings;$a2[2]=(Copy-Of $plan.Beams);$a2[3]=(Copy-Of $plan.Columns);$a2[4]=$s;$a2[5]=[Collections.Generic.List[string]]::new();$a2[6]=0;$a2[7]=$null
  $again=$slab.Invoke($null,$a2)
  Check ((As-Json $again) -ceq (As-Json $result)) "$layer rerun replaces automatic bars without duplicates: $($floor.Name)"
  # Đổi một thanh tự động thành thanh thủ công dịch 50 mm, chạy lại phải giữ nguyên thanh đó
  $withManual=Call $restore (Call $captureObjects $result)
  $bar=$withManual | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] } | Select-Object -First 1
  $meta=[Newtonsoft.Json.Linq.JObject]::Parse($bar.xdata); $meta['AutomaticBottomRebar']=$false; $bar.xdata=$meta.ToString()
  foreach($pt in $bar.points){$pt.Y=$pt.Y+50}
  $manualJson=As-Json $bar
  $a3=New-Object object[] $p.Count
  $a3[0]=$withManual;$a3[1]=$openings;$a3[2]=(Copy-Of $plan.Beams);$a3[3]=(Copy-Of $plan.Columns);$a3[4]=$s;$a3[5]=[Collections.Generic.List[string]]::new();$a3[6]=0;$a3[7]=$null
  $kept=$slab.Invoke($null,$a3)
  $keptBars=@($kept | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] -and ([Newtonsoft.Json.Linq.JObject]::Parse($_.xdata))['AutomaticBottomRebar'].ToString() -eq 'False' })
  Check ($keptBars.Count -eq 1 -and $a3[6] -eq $count) "$layer manual bar kept after rerun, automatic count unchanged: $($floor.Name)"
 }

 # Thép mũ
 $openCaps=[System.Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($c in (Call $restore $plan.OpenCaps)){ if($c -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]){$openCaps.Add($c)} }
 $regions=[System.Collections.Generic.List[System.Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]]::new()
 foreach($b in $plan.Beams){$regions.Add($b.Get_Regions())}
 $p=$capRebuild.GetParameters(); $a=New-Object object[] $p.Count
 $capErrors=[Collections.Generic.List[string]]::new()
 $a[0]=(Call $restore $plan.CapRebars);$a[1]=$caps;$a[2]=$openCaps;$a[3]=$regions;$a[4]=(Copy-Of $settings);$a[5]=$capErrors;$a[6]=0;$a[7]=$null
 $capResult=$capRebuild.Invoke($null,$a)
 if($null -eq $capResult){"  cap rebar skipped: $($capErrors -join ' ')"}else{Check ($a[6] -gt 0) "cap rebar created: $($floor.Name) ($($a[6]))"}
}
Check ($layoutFloors -gt 0) 'fixture has floors with beams'
Check ((As-Json $building) -ceq $before) 'floor records not modified by Core functions'
