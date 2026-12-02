$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_oda\bin\Debug\AutoCAD2023'
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public';$type=[kcs_sanhop_core.molFunc_BeamPerimeter]
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
$plan=@($building.Floors|Where-Object {$_.Name-eq 'Tầng 6'})[0].Plan
$errors=[Collections.Generic.List[string]]::new();$objects=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$envelopes=$type.GetMethod('Get_Beam_Perimeters',$flags).Invoke($null,[object[]]@($objects,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors))
$openings=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($objects,$plan.BoundaryLayer,$plan.OpeningLayer,'',$envelopes,$errors)
$single=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();$single.Add($openings[0]);$states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
$firstBeams=$type.GetMethod('Create_Perimeter_Beams',$flags).Invoke($null,[object[]]@($envelopes,$single,$plan.Columns,$errors,$states))
$axes=$type.GetMethod('Create_Perimeter_Beams_Ex_Offset',$flags).Invoke($null,[object[]]@($openings[1].Points,$false))
$middle=@($axes|Where-Object {$_.Y1-eq -360664 -and $_.Y2-eq -360664})[0]
$skip=$type.GetMethod('Create_Perimeter_Beams_Ex_Has_Overlap',$flags).Invoke($null,[object[]]@($middle.PSObject.BaseObject,$firstBeams))
$left=@($firstBeams|Where-Object {$_.spoint.Y-eq -360664 -and $_.epoint.Y-eq -360664})[0]

$recognize=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',$flags)
$updated=$recognize.Invoke($null,[object[]]@($plan,$true,$errors,$null))
$top=@($updated.Beams|Where-Object {$_.spoint.Y-eq -360664 -and $_.epoint.Y-eq -360664}|Sort-Object {$_.spoint.X})
$report=[pscustomobject]@{MiddleAxis=[pscustomobject]@{X1=$middle.X1;X2=$middle.X2;Y=$middle.Y1};ExistingLeft=[pscustomobject]@{X1=$left.spoint.X;X2=$left.epoint.X};MiddleSkipped=$skip;GapStart=$top[0].epoint.X;GapEnd=$top[1].spoint.X;GapLength=($top[1].spoint.X-$top[0].epoint.X);Errors=@($errors)}
$report|ConvertTo-Json -Depth 4|Set-Content (Join-Path $PSScriptRoot 'gap.json') -Encoding UTF8
$report|ConvertTo-Json -Depth 4