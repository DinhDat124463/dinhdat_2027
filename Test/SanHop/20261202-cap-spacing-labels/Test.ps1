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
 $old=Snapshot $existing
 $changes=@(foreach($key in $old.Keys){if(($old[$key] -join '|') -ne ($snap[$key] -join '|')){$key}})
 "$($floor.Name) modified IDs=$($changes -join ',') bands=$($snap.Values | ForEach-Object {$_.Count} | Measure-Object -Sum | Select-Object -ExpandProperty Sum)"
 if($floor.Name -ne 'Tầng 3'){continue}
 Assert ($snap['5'].Count -eq 3) 'C1 should have three bands'
 Assert ($snap['8'].Count -eq 2) 'C2 should have two bands'
 foreach($id in '5','8'){"id=$id "+($snap[$id] -join '; ')}
 $setCopy=[Newtonsoft.Json.JsonConvert]::DeserializeObject($existing[0].xdata,[kcs_sanhop_core.cSTR_BottomRebarSettings])
 $setCopy.BarInfo.A=142
 $alternate=Get-Result $p $caps $open $beam $existing $setCopy
 $altSnap=Snapshot $alternate
 Assert ($altSnap['5'].Count -eq 4) '142 mm should keep the short X'
 $cx=($p.Columns|Where-Object id -eq 5).insertion_point
 $xRows=@($alternate | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and ($_.xdata|ConvertFrom-Json).ColumnId -eq '5' -and ($_.xdata|ConvertFrom-Json).Direction -eq 1})
 Assert ([math]::Abs($xRows[1].points[-1].Y-$cx.Y-1124) -lt 0.02) 'short X off grid'
 Assert ([math]::Abs($xRows[1].points[-1].X-$xRows[1].points[0].X-690) -lt 0.02) 'short X crosses step'
 $dims=@($alternate | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and ($_.xdata|ConvertFrom-Json).ColumnId -eq '5' -and ($_.xdata|ConvertFrom-Json).Direction -eq 1})
 $counts=@($dims | ForEach-Object { 1+[math]::Floor([math]::Abs($_.y2-$_.y1)/142) })
 Assert (($counts -join ',') -eq '7,1') "bad quantities: $counts"
 $again=Get-Result $p $caps $open $beam $bars $settings
 Assert ((ConvertTo-Json (Snapshot $again) -Compress) -ceq (ConvertTo-Json $snap -Compress)) 'repeat build changed bars'
 $scale=$settings.DrawScale
 $errors=[Collections.Generic.List[string]]::new();$joints=[Collections.Generic.HashSet[int]]::new()
 $names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($p.Beams,$p.Columns,'D3',$errors,[ref]$joints)
 $ops=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
 $bounds=[kcs_sanhop_core.molFunc_PlanEditing]::Get_Beam_Visible_Boundaries($ops,'','KCS_CHI','',$p.LoweredRegions,$p.Slabs,$errors,$p.Beams,$p.Columns)
 $db=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($p.Beams,0,$scale,$bounds,$names,$false,$joints)
 $cols=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($p.Columns,0)
 $empty=[Activator]::CreateInstance($bars.GetType())
 $scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan($empty,$db,$cols)
 $scene.AddRange($ops)
 $scene.AddRange([kcs_sanhop_core.molFunc_ScanGrid]::Render_Scan_Grid($p.Grids,$scale))
 $scene.AddRange([kcs_sanhop_core.molFunc_ColumnCap]::Draw_Mu_Ex_Render($caps))
 $scene.AddRange([kcs_sanhop_core.molFunc_ColumnCap]::Draw_Open_Cap_Ex_Render($open))
 $scene.AddRange([kcs_sanhop_core.molFunc_SlabDrawing]::Draw_Slabs($p.Slabs))
 $flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
 $measure=[kcs_sanhop_core.molFunc_SlabRebarTag].GetMethod('Measure_Slab_Rebar_Tag',$flags)
 $preview=[kcs_sanhop_core.molFunc_ColumnCap].GetMethod('Render_Open_Cap_Rebar',$flags)
 $args0=@($bars.PSObject.BaseObject,$open.PSObject.BaseObject,$p.Columns,$scene.PSObject.BaseObject,[int]$scale,$null,$errors.PSObject.BaseObject)
 $result=$preview.Invoke($null,$args0)
 function Count-C2($result) {
 $tags=@($result|Where-Object {$_.GetType().Name -in 'cSTR_DrawingText','cSTR_DrawingCircle' -and ($_.xdata|ConvertFrom-Json).ColumnId -eq '8'})
 Assert ($tags.Count -eq 6) "C2 tags $($tags.Count)"
 $r=@{}
 foreach($tag in $tags){$dir=($tag.xdata | ConvertFrom-Json).Direction;if(!$r.ContainsKey($dir)){$r[$dir]=[Activator]::CreateInstance($bars.GetType())};[void]$r[$dir].Add($tag)}
 $b1=$measure.Invoke($null,@(,$r[1].PSObject.BaseObject));$b2=$measure.Invoke($null,@(,$r[2].PSObject.BaseObject))
 $collisions=0
 foreach($one in $b1){foreach($two in $b2){if($one.IntersectsWith($two)){$collisions++}}}
 return $collisions
 }
 $hits=Count-C2 $result
 "C2 preview scale=$scale collisions=$hits dimErrors=$errors"
 Assert ($hits -eq 0) 'C2 overlapping preview tags'
 $arr=[Array]::CreateInstance($bars.GetType(),1);$arr.SetValue($bars,0)
 $oldLayout=[kcs_sanhop_core.molFunc_SlabRebarTag]::Render_Slab_Rebar_Tags($arr,$scene,$scale,$false,$errors,$false,$false)
 "Overlap count without extended travel: $(Count-C2 $oldLayout[0])"
 $exp=[kcs_sanhop_core.molFunc_SlabRebarTag]::Render_Slab_Rebar_Tags($arr,$scene,$scale,$true,$errors,$false,$true)
 Assert ((Count-C2 $exp[0]) -eq 0) 'C2 export overlapping tags'
 $p.TitleBlock=$building.TitleBlock
 $export=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Output_Ex_At_Scale',$flags)
 foreach($entry in @(@($bars,150),@($alternate,142))){
 $p.CapRebars=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($entry[0])
 $cad=$export.Invoke($null,@($p,[kcs_sanhop_core.ENUM_PlanSheet]::CapRebar,$errors.PSObject.BaseObject,$floor,$true,$false,$null))
 Assert ($cad -ne $null) "export failed: $errors"
 $cadTags=[Activator]::CreateInstance($bars.GetType());$cadCounts=@()
 foreach($payload in $cad){if($payload -isnot [kcs_sanhop_core.cSTR_DrawingRcsRebar]){continue}
 $m=$payload.Bar.xdata|ConvertFrom-Json
 if($m.ColumnId -eq '8'){foreach($tag in $payload.Mark,$payload.Note,$payload.TagCircle){[void]$cadTags.Add($tag)}}
 if($m.ColumnId -eq '5' -and $m.Direction -eq 1){
 $fields=[kcs_sanhop_core.molFunc_RcsExport]::Build_Rcs_XData($payload,'AA','BB',[kcs_common.clsSYS_TYPE+cSTR_Point]::new())
 $cadCounts+=($fields[1].Split([char]36)[3])
 }}
 $cadHits=Count-C2 $cadTags
 Assert ($cadHits -eq 0) "actual CAD tag overlap $cadHits"
 if($entry[1] -eq 150){Assert (($cadCounts -join ',') -eq '7') "native 150 quantities $cadCounts"}else{ Assert (($cadCounts -join ',') -eq '7,1') "native 142 quantities $cadCounts"}
 "CAD RCS A=$($entry[1]) C1 X qty=$cadCounts C2 collisions=$cadHits"
 }
 if($bin -match 'ODA'){
 $view=[kcs_drawingvisual.ctrDrawingVisual]::new();$view.config_DrawingScale=$scale
 $scene.AddRange($result)
 $view.Measure([Windows.Size]::new(660,490));$view.Arrange([Windows.Rect]::new(0,0,660,490));$view.UpdateLayout()
 $view.Set_DrawingObjectData($scene);$view.Draw($true);$view.UpdateLayout()
 foreach($id in '5','8'){
 $c=($p.Columns | Where-Object id -eq $id).insertion_point
 $view.Zoom_Window($c.X-2350,$c.Y-2100,$c.X+1000,$c.Y+1850,15);$view.Draw($false);$view.UpdateLayout()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(660,490,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bmp.Render($view)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $stream=[IO.File]::Create("$PSScriptRoot\floor3-$id.png");try{$enc.Save($stream)}finally{$stream.Dispose()}
 }}
 'PASS 150/142 mm, quantity, notch, rebuild, preview and CAD tag bounds'
}

