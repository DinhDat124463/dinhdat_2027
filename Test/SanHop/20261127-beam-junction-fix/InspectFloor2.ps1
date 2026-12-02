$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\SanHop\20261127-beam-junction-fix\AutoCAD2023\bin'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll') { [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name)) }
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$active=[string]$doc['ActiveFloorId']
$floor=@($doc['Floors']|Where-Object { [string]$_['Name'] -eq 'Tầng 2' })[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$objects=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$errors=[Collections.Generic.List[string]]::new()
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$type=[kcs_sanhop_core.molFunc_BeamPerimeter]
$get=$type.GetMethod('Get_Beam_Perimeters',$flags)
$args=[object[]]@($objects.PSObject.BaseObject,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors)
$envelopes=$get.Invoke($null,$args)
$openings=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($objects,$plan.BoundaryLayer,$plan.OpeningLayer,'',$envelopes,$errors)
$reports=[Collections.Generic.List[object]]::new()
$create=$type.GetMethod('Create_Perimeter_Beams',$flags)
$offset=$type.GetMethod('Create_Perimeter_Beams_Ex_Offset',$flags)
$index=0
foreach($opening in $openings) {
 $index++
 $one=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new()
 $one.Add($opening)
 $errors.Clear()
 $extensions=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $beams=$create.Invoke($null,[object[]]@($envelopes,$one,$plan.Columns,$errors,$extensions))
 $axes=$offset.Invoke($null,[object[]]@($opening.Points,$false))
 $reports.Add([pscustomobject]@{Opening=$index;Polygon=$opening.IsPolygonOpening;Points=@($opening.Points|ForEach-Object { "$($_.X),$($_.Y)" });Axes=@($axes|ForEach-Object { "$($_.X1),$($_.Y1) -> $($_.X2),$($_.Y2)" });ReturnedBeams=$beams.Count;Errors=@($errors)})
}
[pscustomobject]@{Floor=[string]$floor['Name'];Envelopes=@($envelopes|ForEach-Object { @($_.Points|ForEach-Object { "$($_.X),$($_.Y)" }) -join ' | ' });Openings=$reports} |
 ConvertTo-Json -Depth 7 | Set-Content (Join-Path $PSScriptRoot 'opening-detail-floor2.json') -Encoding UTF8
Get-Content (Join-Path $PSScriptRoot 'opening-detail-floor2.json')