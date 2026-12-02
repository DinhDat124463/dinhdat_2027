$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
$bin=Join-Path $PSScriptRoot 'bin'
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rcb_core.dll','kcs_rccd_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
function Assert($value,$message){if(-not $value){throw $message}}
function Json($value){return [Newtonsoft.Json.JsonConvert]::SerializeObject($value)}
$project=[kcs_rccd_core.cRccdProjectData]::new()
$project.foundation_level_mm=-1500
foreach($i in 1..4){
 $story=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new()
 $story.id=$i;$story.label="Tầng $i";$story.level=$i*3900
 $project.stories.Add($story)
}
$columnService=[kcs_rccd_core.clsRccdColumnService]::new()
$columns=$null
Assert ($columnService.Create_Sample_Columns($project.stories,[ref]$columns)) ($columnService.msg_error -join '; ')
$project.columns=$columns
$batch=[kcs_rccd_core.clsRccdBatchEditService]::new()
$policy=[kcs_rccd_core.clsRccdLapCycleService]::new()
$drawing=[kcs_rccd_core.clsRccdDrawingService]::new()
function Snapshot{
 $details=$drawing.Build_Preview_Details($project)
 Assert ($null -ne $details -and $drawing.msg_error.Count -eq 0) ($drawing.msg_error -join '; ')
 $preview=Json $details
 $pages=$drawing.Build_Drawing_Pages($project)
 Assert ($null -ne $pages -and $drawing.msg_error.Count -eq 0) ($drawing.msg_error -join '; ')
 return @($preview,(Json $pages))
}
function Select-Anchors($targets,$choice){
 $updated=$null
 Assert ($batch.Apply_Steel_Anchors($project.columns,$project.stories,$targets,$choice,[ref]$updated)) ($batch.msg_error -join '; ')
 $project.columns=$updated
}
$count=0
foreach($cycle in 1..3){
 foreach($location in 1..2){
  foreach($column in $project.columns){$column.steel_anchor_by_level.Clear();$column.lap_after_by_level.Clear()}
  $project.lap_cycle=$cycle
  $config=$project.drawing_config;$config.Lap_Location=$location;$config.Lap_Type=2;$config.Is_Auto_Group=$true
  $project.drawing_config=$config
  $baseline=Snapshot
  foreach($column in @($project.columns)){
   foreach($story in $project.stories){
    if(-not $policy.Is_Story_Anchored($column,$story.id,$project.stories,$cycle)){continue}
    $targets=[Collections.Generic.List[Tuple[int,int]]]::new()
    $targets.Add([Tuple]::Create([int]$column.id,[int]$story.id))
    Select-Anchors $targets $false
    $straight=Snapshot
    Assert ($straight[0] -cne $baseline[0]) "Straight preview did not change: $cycle/$location/$($column.id)/$($story.id)"
    Select-Anchors $targets $true
    $restored=Snapshot
    if($restored[0] -cne $baseline[0] -or $restored[1] -cne $baseline[1]){
     [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'baseline-preview.json'),$baseline[0])
     [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'restored-preview.json'),$restored[0])
     throw "Roundtrip differs: $cycle/$location/$($column.id)/$($story.id); preview=$($restored[0] -ceq $baseline[0]); dossier=$($restored[1] -ceq $baseline[1])"
    }
    $count++
   }
  }
  "PASS: preview/dossier object equality, cycle=$cycle, lap location=$location, all four column types."
 }
}
"PASS: $count Neo -> Straight -> Neo roundtrips restore complete geometry, text, dimensions and page arrangement."
# The explicit True settings must stay stored for future cycle changes.
Assert (@($project.columns | Where-Object {$_.steel_anchor_by_level.Count -gt 0}).Count -eq 4) 'Explicit choices were discarded'
'PASS: explicit choices preserved.'