param([string]$BinDirectory,[string]$Phase)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$reports=@()
foreach($file in 'input.sanhop','input2.sanhop'){
 $doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)))
 foreach($f in $doc['Floors']){
  if($file-eq 'input.sanhop' -and [string]$f['Name']-ne 'Tầng 3'){continue}
  if($file-eq 'input2.sanhop' -and [string]$f['Name']-notin 'Tầng 2','Tầng 3'){continue}
  $plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($f['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
  $o=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
  $sourceBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($o)
  $columnsBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($plan.Columns)
  foreach($merge in $true,$false){
   $errors=[Collections.Generic.List[string]]::new();$ext=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
   $b=[kcs_sanhop_core.molFunc_BeamArrangement]::Arrange_Beams_With_Extensions($o,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors,[ref]$ext,$merge,$null)
   $reports+=[pscustomobject]@{Key="$file|$($f['Name'])|$merge";File=$file;Floor=[string]$f['Name'];Merge=$merge;Count=$b.Count;Beams=[Newtonsoft.Json.JsonConvert]::SerializeObject($b);Extensions=[Newtonsoft.Json.JsonConvert]::SerializeObject($ext);Error=@($errors);SourceUnchanged=($sourceBefore-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($o));ColumnsUnchanged=($columnsBefore-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($plan.Columns))}
   if($file-eq 'input2.sanhop' -and [string]$f['Name']-eq 'Tầng 2' -and $merge){
    $names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($b,$plan.Columns,'D',$errors)
    $drawing=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($b,0,75,$null,$names,$true,$null)
    $columns=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($plan.Columns,0)
    $scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan($o,$drawing,$columns)
    $preview=[kcs_drawingvisual.ctrDrawingVisual]::new();$preview.config_DrawingScale=75
    $preview.Measure([Windows.Size]::new(1600,900));$preview.Arrange([Windows.Rect]::new(0,0,1600,900));$preview.UpdateLayout()
    $preview.Set_DrawingObjectData($scene);$preview.Draw($true);$preview.UpdateLayout()
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1600,900,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($preview)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.File]::Create((Join-Path $PSScriptRoot "floor2-$Phase.png"));try{$encoder.Save($stream)}finally{$stream.Dispose()}
   }
  }
 }
}
$reports|ConvertTo-Json -Depth 5|Set-Content (Join-Path $PSScriptRoot "$Phase.json") -Encoding UTF8
$reports|Select-Object Key,Count,Error,SourceUnchanged,ColumnsUnchanged|ConvertTo-Json -Depth 4