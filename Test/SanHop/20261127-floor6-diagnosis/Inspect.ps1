$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_oda\bin\Debug\AutoCAD2023'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public';$type=[kcs_sanhop_core.molFunc_BeamPerimeter]
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$floor=@($doc['Floors']|Where-Object {[string]$_['Name']-eq 'Tầng 6'})[0];$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$objects=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$errors=[Collections.Generic.List[string]]::new();$states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
$full=[kcs_sanhop_core.molFunc_BeamArrangement]::Arrange_Beams_With_Extensions($objects,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors,[ref]$states,$true,$null)
Write-Output "Floor 6 full recognition: beams=$($full.Count), errors=$($errors -join '; ')"
$errors.Clear();$envelopes=$type.GetMethod('Get_Beam_Perimeters',$flags).Invoke($null,[object[]]@($objects,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors))
$openings=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($objects,$plan.BoundaryLayer,$plan.OpeningLayer,'',$envelopes,$errors)
$report=[ordered]@{Floor='Tầng 6';Sources=$plan.SourceObjects.Count;Columns=$plan.Columns.Count;Envelope=$envelopes;Openings=$openings;Cases=@()}
foreach($region in $envelopes){Write-Output ('Envelope: '+[Newtonsoft.Json.JsonConvert]::SerializeObject($region.Points))}
$index=0
foreach($opening in $openings){
 $index++;$single=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();$single.Add($opening);$states.Clear();$errors.Clear()
 $beams=$type.GetMethod('Create_Perimeter_Beams',$flags).Invoke($null,[object[]]@($envelopes,$single,$plan.Columns,$errors,$states))
 $xs=@($opening.Points|ForEach-Object {$_.X});$ys=@($opening.Points|ForEach-Object {$_.Y});$left=($xs|Measure-Object -Minimum).Minimum;$right=($xs|Measure-Object -Maximum).Maximum;$bottom=($ys|Measure-Object -Minimum).Minimum;$top=($ys|Measure-Object -Maximum).Maximum
 $case=[ordered]@{Index=$index;Left=$left;Right=$right;Bottom=$bottom;Top=$top;Errors=@($errors);Candidates=@()}
 Write-Output "Opening $index bounds=$left,$bottom -> $right,$top errors=$($errors-join '; ')"
 if($errors.Count-eq 0){$report.Cases+=,$case;continue}
 $support=$type.GetMethod('Create_Perimeter_Beams_Ex_Column_Support',$flags)
 $leftSupport=$support.Invoke($null,[object[]]@($plan.Columns,[decimal]$left,[decimal]$bottom,[decimal]$top,$true));$rightSupport=$support.Invoke($null,[object[]]@($plan.Columns,[decimal]$right,[decimal]$bottom,[decimal]$top,$false))
 Write-Output ('Left support: '+[Newtonsoft.Json.JsonConvert]::SerializeObject($leftSupport));Write-Output ('Right support: '+[Newtonsoft.Json.JsonConvert]::SerializeObject($rightSupport))
 $axes=$type.GetMethod('Create_Perimeter_Beams_Ex_Offset',$flags).Invoke($null,[object[]]@($opening.Points,$false))
 foreach($axis in $axes){
  if([math]::Abs($axis.Y1-$axis.Y2)-gt 0.001 -or $null-eq $leftSupport -or $null-eq $rightSupport){continue}
  $first=[kcs_common.clsFunc_MATH]::Return_Giao_Diem_Hai_Doan_Thang($axis,$leftSupport);$last=[kcs_common.clsFunc_MATH]::Return_Giao_Diem_Hai_Doan_Thang($axis,$rightSupport)
  if($null-eq $first -or $null-eq $last){continue}
  $core=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($first,$last)
  $p1=[kcs_common.clsFunc_MATH]::Return_Doi_He_Toa_Do_Back([kcs_common.clsSYS_TYPE+cSTR_Point]::new(-500,0),$first,$core.Get_Anfa($false));$p2=[kcs_common.clsFunc_MATH]::Return_Doi_He_Toa_Do_Back([kcs_common.clsSYS_TYPE+cSTR_Point]::new(($core.Get_L()+500),0),$first,$core.Get_Anfa($false))
  $extended=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($p1,$p2)
  $case.Candidates+=,@{Core=$core;Extended=$extended}
  Write-Output ("Header at Y={0}: base X={1}..{2}, extended X={3}..{4}" -f $axis.Y1,$first.X,$last.X,$p1.X,$p2.X)
 }
 $report.Cases+=,$case
}
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'diagnosis.json'),[Newtonsoft.Json.JsonConvert]::SerializeObject($report,[Newtonsoft.Json.Formatting]::Indented),[Text.UTF8Encoding]::new($true))