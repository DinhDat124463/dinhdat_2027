$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\RCCd\AnchorRoundTrip20261202\bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')){[Reflection.Assembly]::LoadFrom((Join-Path $bin $name))|Out-Null}
$script:checks=0
function Check($ok,$message){if(-not $ok){throw $message};$script:checks++}
function Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data)}
$project=New-Object kcs_rccd_core.cRccdProjectData;$project.foundation_level_mm=-1500
foreach($i in 1..4){$story=New-Object 'kcs_common.clsSYS_TYPE+cSTR_Story_byLevel';$story.id=$i;$story.label='Tầng '+$i;$story.level=$i*3900;$project.stories.Add($story)}
$columnService=New-Object kcs_rccd_core.clsRccdColumnService
$columns=$null
Check ($columnService.Create_Sample_Columns($project.stories,[ref]$columns)) 'Create four shapes failed'
$project.columns=$columns;$stories=$project.stories
$service=New-Object kcs_rccd_core.clsRccdColumnElevationService
$policy=New-Object kcs_rccd_core.clsRccdLapCycleService
$batch=New-Object kcs_rccd_core.clsRccdBatchEditService
$config=$project.drawing_config
# Geometry assertions, all shapes, bottom/middle locations, cycles and anchor settings.
foreach($column in $columns){
 foreach($cycle in 1..3){
  foreach($location in 1..2){
   $config.Lap_Location=$location
   foreach($lapType in 1..3){
    $config.Lap_Type=$lapType;$config.Lap_Type_BarNum=2
    foreach($floorIndex in 0..3){
     $column.steel_anchor_by_level.Clear()
     $id=$stories[$floorIndex].id
     $column.steel_anchor_by_level[$id]=$false
     $straight=$service.Build_Elevation($column,$id,$stories,$project.foundation_level_mm,$config,$cycle)
     Check ($null -ne $straight) ('Straight failed: '+($service.msg_error -join ';'))
     Check (-not $policy.Is_Story_Anchored($column,$id,$stories,$cycle)) 'Straight state wrong'
     foreach($group in $straight.Bar_Groups){
      Check ($null -eq $group.Lap_Start -and $null -eq $group.Lap_End) 'Straight retains lap dimensions'
      foreach($line in $group.Lines){Check ($line.X1 -eq $line.X2) ('Straight has bend at floor '+$id)}
      Check ($null -eq $group.Starter) 'Straight retains starter'
     }
     $column.steel_anchor_by_level[$id]=$true
     $anchored=$service.Build_Elevation($column,$id,$stories,$project.foundation_level_mm,$config,$cycle)
     Check ($null -ne $anchored) ('Anchor failed: '+($service.msg_error -join ';'))
     Check ($policy.Is_Story_Anchored($column,$id,$stories,$cycle)) 'Anchor state wrong'
     foreach($group in $anchored.Bar_Groups){
      Check ($null -ne $group.Lap_Start -and $null -ne $group.Lap_End) 'Anchor missing dimensions'
      Check (@($group.Lines|Where-Object {$_.X1 -ne $_.X2 -and $_.Y1 -ne $_.Y2}).Count -gt 0) 'Anchor missing dogleg'
     }
     $positions=@($anchored.Bar_Groups|ForEach-Object {$_.Lap_Start}|Sort-Object -Unique)
     if($lapType -eq 1){Check ($positions.Count -eq 1) 'Setting one position ignored'}
     if($lapType -eq 2){Check ($positions.Count -eq 2) 'Setting two positions ignored'}
     if($lapType -eq 3){Check ($positions.Count -eq 2) 'Setting bar-count rule ignored'}
    }
   }
  }
 }
 $column.steel_anchor_by_level.Clear()
}
# Default state must agree with drawing in cycle 1 and cycle 2.
foreach($cycle in 1..3){foreach($story in $stories){
 $data=$service.Build_Elevation($columns[0],$story.id,$stories,$project.foundation_level_mm,$config,$cycle)
 $hasLap=@($data.Bar_Groups|Where-Object {$null -ne $_.Lap_Start}).Count -gt 0
 Check ($policy.Is_Story_Anchored($columns[0],$story.id,$stories,$cycle) -eq $hasLap) 'Default tick disagrees with drawn data'
}}
# Batch update is atomic and independent of saved cycle overrides.
$targets=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]'
$targets.Add([Tuple]::Create([int]$columns[0].id,[int]$stories[1].id));$targets.Add([Tuple]::Create([int]$columns[1].id,[int]$stories[2].id))
$before=Json $columns;$updated=$null
Check ($batch.Apply_Steel_Anchors($columns,$stories,$targets,$false,[ref]$updated)) 'Batch straight failed'
Check ((Json $columns) -ceq $before) 'Source mutated'
Check (-not $updated[0].steel_anchor_by_level[$stories[1].id] -and -not $updated[1].steel_anchor_by_level[$stories[2].id]) 'Batch choices missing'
Check ((Json $updated[2]) -ceq (Json $columns[2])) 'Unselected column changed'
Check ((Json $updated[0].lap_after_by_level) -ceq (Json $columns[0].lap_after_by_level)) 'Cycle policy changed'
$invalid=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]';$invalid.Add([Tuple]::Create([int]$columns[0].id,999999))
$bad=$updated
Check (-not $batch.Apply_Steel_Anchors($columns,$stories,$invalid,$true,[ref]$bad)) 'Invalid floor accepted'
Check ($null -eq $bad) 'Invalid batch leaked result'
$files=New-Object kcs_rccd_core.clsRccdProjectFile
$project.columns=$updated
Check ($files.Save_Project('D:\dinhdat_2027\Test\RCCd\AnchorRoundTrip20261202\choices.rccd26',$project)) ('Save failed: '+($files.msg_error -join ';'))
$loaded=$null;Check ($files.Load_Project('D:\dinhdat_2027\Test\RCCd\AnchorRoundTrip20261202\choices.rccd26',[ref]$loaded)) 'Load failed'
Check ((Json $loaded.columns) -ceq (Json $updated)) 'Saved state changed'
$old=[Newtonsoft.Json.Linq.JObject]::Parse((Json $project));foreach($item in $old['columns']){[void]$item.Remove('steel_anchor_by_level')}
[IO.File]::WriteAllText('D:\dinhdat_2027\Test\RCCd\AnchorRoundTrip20261202\old.rccd26',$old.ToString(),[Text.UTF8Encoding]::new($false))
$legacy=$null;Check ($files.Load_Project('D:\dinhdat_2027\Test\RCCd\AnchorRoundTrip20261202\old.rccd26',[ref]$legacy)) 'Legacy load failed'
Check ($legacy.columns[0].steel_anchor_by_level.Count -eq 0) 'Legacy state corrupted'
$deleted=$null;Check ($batch.Delete_Segments($updated,$stories,$targets,[ref]$deleted)) 'Delete selected failed'
Check (-not $deleted[0].steel_anchor_by_level.ContainsKey($stories[1].id)) 'Orphan state after deletion'
$drawing=New-Object kcs_rccd_core.clsRccdDrawingService
foreach($cycle in 1..3){
 $project.lap_cycle=$cycle
 $preview=$drawing.Build_Preview_Details($project)
 Check ($null -ne $preview -and $preview.Count -eq 4) ('Preview failed: '+($drawing.msg_error -join ';'))
 $pages=$drawing.Build_Drawing_Pages($project)
 Check ($null -ne $pages -and $pages.Count -gt 0) ('CAD failed: '+($drawing.msg_error -join ';'))
}
# Bar-count rule must react to the threshold rather than always split into two.
$probe=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $columns[0]),[kcs_rccd_core.cRccdColumnData])
$probe.steel_anchor_by_level[$stories[1].id]=$true
$config.Lap_Type=3;$config.Lap_Type_BarNum=100
$data=$service.Build_Elevation($probe,$stories[1].id,$stories,$project.foundation_level_mm,$config,1)
Check (@($data.Bar_Groups|ForEach-Object {$_.Lap_Start}|Sort-Object -Unique).Count -eq 1) 'High threshold must produce one position'
$config.Lap_Type_BarNum=2
$data=$service.Build_Elevation($probe,$stories[1].id,$stories,$project.foundation_level_mm,$config,1)
Check (@($data.Bar_Groups|ForEach-Object {$_.Lap_Start}|Sort-Object -Unique).Count -eq 2) 'Low threshold must produce two positions'
# Manual anchor takes priority over old continue flags, including at a section change.
$probe.lap_after_by_level[$stories[0].id]=$false
$probe.sections.Find([Predicate[kcs_common.clsSYS_TYPE+cSTR_Model_Column_Section]]{param($s)$s.level_id -eq $stories[1].id}).section.cx+=50
$runs=$policy.Build_Runs($probe,$stories,2)
Check ($null -ne $runs) ('Manual anchor not prioritized: '+($policy.msg_error -join ';'))
Check ($policy.Is_Story_Anchored($probe,$stories[1].id,$stories,2)) 'Manual anchor resolver wrong'
$probe.steel_anchor_by_level[$stories[1].id]=$false
Check ($null -eq $policy.Build_Runs($probe,$stories,2) -and $policy.msg_error.Count -gt 0) 'Cannot run straight through changed bar positions'
# Selecting all floors straight must remove all bends in the resulting full bar.
$probe=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $columns[0]),[kcs_rccd_core.cRccdColumnData])
foreach($story in $stories){$probe.steel_anchor_by_level[$story.id]=$false}
foreach($story in $stories){
 $data=$service.Build_Elevation($probe,$story.id,$stories,$project.foundation_level_mm,$config,1)
 Check ($null -ne $data) 'Whole-column straight failed'
 foreach($group in $data.Bar_Groups){
  Check ($group.First_Story_Id -eq $stories[0].id -and $group.Last_Story_Id -eq $stories[3].id) 'Straight bar not continuous'
  foreach($line in $group.Lines){Check ($line.X1 -eq $line.X2) 'Whole-column straight has bend'}
 }
}
Write-Output ('PASS CORE: '+$script:checks)
