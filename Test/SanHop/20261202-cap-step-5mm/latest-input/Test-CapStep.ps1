param($bin, [switch]$Baseline)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
function Assert($value,$label){if(!$value){throw $label}}
function Get-Result($plan,$caps,$open,$beam,$existing,$settings){
 $msg=New-Object 'Collections.Generic.List[string]'
 $added=0
 $bars=[kcs_sanhop_core.molFunc_CapRebar]::Rebuild_Automatic_Cap_Rebar($existing,$caps,$open,$beam,$settings,$msg,[ref]$added,$null)
 Assert ($bars -and !$msg.Count) ("build failed: "+($msg -join ', '))
 return ,$bars
}
function Snapshot($bars){
 $res=[ordered]@{}
 for($index=0;$index -lt $bars.Count;$index+=2){
 $b=$bars[$index]; $dim=$bars[$index+1]; $v=$b.xdata | ConvertFrom-Json; $id=[string]$v.ColumnId
 $pts=@($b.points | ForEach-Object { '{0:F2},{1:F2}' -f $_.X,$_.Y })
 $sig=($pts -join '/')+(' range={0:F2},{1:F2}/{2:F2},{3:F2} d={4} fi={5} a={6}' -f $dim.x1,$dim.y1,$dim.x2,$dim.y2,$v.Direction,$v.BarInfo.Fi,$v.BarInfo.A)
 $res[$id]=@($res[$id] | Where-Object {$_})+@($sig)
 }
 return $res
}
$all=[ordered]@{}
foreach($floor in $building.Floors){
 $p=$floor.Plan
 if(!$p.CapRebars.Count){continue}
 $existing=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.CapRebars)
 $caps=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 $open=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($r in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.ColumnCaps)){$caps.Add($r)}
 foreach($r in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.OpenCaps)){$open.Add($r)}
 $beam=[Collections.Generic.List[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]]::new()
 foreach($b in $p.Beams){$beam.Add($b.Get_Regions())}
 $settings=[Newtonsoft.Json.JsonConvert]::DeserializeObject($existing[0].xdata,[kcs_sanhop_core.cSTR_BottomRebarSettings])
 $source=[Newtonsoft.Json.JsonConvert]::SerializeObject(@($caps,$open))
 $bars=Get-Result $p $caps $open $beam $existing $settings
 $snap=Snapshot $bars
 Assert ($source -ceq [Newtonsoft.Json.JsonConvert]::SerializeObject(@($caps,$open))) 'moved source geometry'
 $all[$floor.Name]=$snap
 if($Baseline){continue}
 $old=Get-Content -Encoding utf8 -Raw "$PSScriptRoot\baseline.json" | ConvertFrom-Json
 $changed=@()
 foreach($key in $snap.Keys){$previous=$old.($floor.Name).$key; if(($previous -join '|') -cne ($snap[$key] -join '|')){$changed+=$key}}
 "$($floor.Name) changed=$($changed -join ',') bars=$($bars.Count/2)"
 if($floor.Name -match '[345]$'){
 Assert ($snap['1'].Count -eq 2) 'C-5 count'
 for($i=0;$i -le 1;$i++){
 $bar=$bars[2*$i];$meta=$bar.xdata|ConvertFrom-Json;$dim=$bars[2*$i+1]
 Assert ($meta.ColumnId -eq '1' -and $meta.Direction -eq (1+$i) -and $meta.BarInfo.Fi -eq 12 -and $meta.BarInfo.A -eq 150) 'C-5 metadata'
 $length=[math]::Sqrt([math]::Pow($bar.points[-1].X-$bar.points[-2].X,2)+[math]::Pow($bar.points[-1].Y-$bar.points[-2].Y,2))
 $width=[math]::Sqrt([math]::Pow($dim.x2-$dim.x1,2)+[math]::Pow($dim.y2-$dim.y1,2))
 "$($floor.Name) C-5 $($meta.BarInfo.SH) length=$([math]::Round($length)) spread=$([math]::Round($width))"
 Assert ([math]::Round($length) -eq @(1685,1440)[$i] -and [math]::Round($width) -eq @(1270,1535)[$i]) 'length/spread'
 }
 }
 if($floor.Name -match '5$'){
 $again=Get-Result $p $caps $open $beam $bars $settings
 Assert ((ConvertTo-Json (Snapshot $again) -Compress) -ceq (ConvertTo-Json $snap -Compress)) 'repeat build changed bars'
 foreach($region in @($caps[0],$open[0])){ $region.points.Reverse();$region.points.Add($region.points[0].Copy(0,0,0)) }
 $flipped=Get-Result $p $caps $open $beam $existing $settings
 Assert (((Snapshot $flipped)['1'] -join '|') -ceq ($snap['1'] -join '|')) 'reversed/closed result changed'
 foreach($region in @($caps[0],$open[0])){foreach($pt in $region.points){if($pt.X -lt 19143513){$pt.X-=2}}}
 $larger=Get-Result $p $caps $open $beam $existing $settings
 Assert ((Snapshot $larger)['1'].Count -eq 4) '7 mm real step collapsed'
 'PASS repeat, reversed closed contour, 7 mm step'
 }
}
if($Baseline){$all | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 "$PSScriptRoot\baseline.json";'Baseline saved'}

