$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\RCCd\EndAnchor2027\bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')){[Reflection.Assembly]::LoadFrom((Join-Path $bin $name))|Out-Null}
$script:checks=0
function Check($ok,$message){if(-not $ok){throw $message};$script:checks++}
function Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data)}
function Clone($data,$type){[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $data),$type)}
$files=New-Object kcs_rccd_core.clsRccdProjectFile
$project=New-Object kcs_rccd_core.cRccdProjectData
$project.foundation_level_mm=-1500
foreach($i in 1..4){
 $story=New-Object 'kcs_common.clsSYS_TYPE+cSTR_Story_byLevel'
 $story.id=$i;$story.label='Tầng '+$i;$story.level=$i*3900
 $project.stories.Add($story)
}
$columnService=New-Object kcs_rccd_core.clsRccdColumnService
$columns=$null
Check ($columnService.Create_Sample_Columns($project.stories,[ref]$columns)) 'Create section types failed'
$project.columns=$columns
$stories=$project.stories
$elevationService=New-Object kcs_rccd_core.clsRccdColumnElevationService
$cycleService=New-Object kcs_rccd_core.clsRccdLapCycleService
$batch=New-Object kcs_rccd_core.clsRccdBatchEditService
$config=$project.drawing_config
$config.Rebar_Hook_Type=[rccd_common.clsSYS_VAR]::SYS_ID_REBAR_HOOK_L_01_FIX
$config.Rebar_Hook_Value=150
foreach($column in $columns){
 Check ($column.end_anchor_by_level.Count -eq 0) 'Old file must default without overrides'
 Check (-not $column.Resolve_End_Anchor($stories[1].id,$stories)) 'Intermediate floor default is not straight'
 Check ($column.Resolve_End_Anchor($stories[3].id,$stories)) 'Top floor default is not anchored'
 foreach($cycle in 1..3){
  $column.end_anchor_by_level[$stories[1].id]=$true
  $middle=$elevationService.Build_Elevation($column,$stories[1].id,$stories,$project.foundation_level_mm,$config,$cycle)
  Check ($null -ne $middle) ('Middle anchor build failed: '+($elevationService.msg_error -join ';'))
  foreach($group in $middle.Bar_Groups){
   $last=$group.Schedule_Bar.points[$group.Schedule_Bar.points.Count-1]
   $previous=$group.Schedule_Bar.points[$group.Schedule_Bar.points.Count-2]
   Check ($last.Y -eq $previous.Y -and $last.X-$previous.X -eq 150) 'Fixed hook wrong'
   Check ($last.Y -lt $stories[1].level) 'Anchor extends beyond floor'
   Check ($group.Last_Story_Id -eq $stories[1].id) 'Run passes anchored floor'
  }
  $above=$elevationService.Build_Elevation($column,$stories[2].id,$stories,$project.foundation_level_mm,$config,$cycle)
  Check ($null -ne $above) 'Floor above anchor failed'
  foreach($group in $above.Bar_Groups){Check ($group.First_Story_Id -eq $stories[2].id) 'Upper run starts below anchor'}
 }
 $column.end_anchor_by_level[$stories[3].id]=$false
 $top=$elevationService.Build_Elevation($column,$stories[3].id,$stories,$project.foundation_level_mm,$config,1)
 foreach($group in $top.Bar_Groups){
  $last=$group.Schedule_Bar.points[$group.Schedule_Bar.points.Count-1]
  $previous=$group.Schedule_Bar.points[$group.Schedule_Bar.points.Count-2]
  Check ($last.X -eq $previous.X -and $last.Y -gt $previous.Y) 'Straight top still has hook'
 }
 $factorConfig=$config
 $factorConfig.Rebar_Hook_Type=[rccd_common.clsSYS_VAR]::SYS_ID_REBAR_HOOK_L_02_D
 $factorConfig.Rebar_Hook_Value=10
 $middle=$elevationService.Build_Elevation($column,$stories[1].id,$stories,$project.foundation_level_mm,$factorConfig,1)
 foreach($group in $middle.Bar_Groups){
  $points=$group.Schedule_Bar.points
  Check ($points[$points.Count-1].X-$points[$points.Count-2].X -eq 10*$group.Diameter) 'Diameter-based hook wrong'
 }
}
# Distinct main and supplement diameters must use their own hook length.
$mixed=$columns[0].reinforcement.Find([Predicate[kcs_rccd_core.cRccdColumnRebar]]{param($r)$r.level_id -eq $stories[1].id})
$bars=$mixed.bars;$bars.F_IsHaveFi2=$true;$bars.D_Fi1=16;$bars.E_Fi2=20;$mixed.bars=$bars
$middle=$elevationService.Build_Elevation($columns[0],$stories[1].id,$stories,$project.foundation_level_mm,$factorConfig,1)
Check (($middle.Bar_Groups|Select-Object -ExpandProperty Diameter -Unique).Count -eq 2) 'Expected two diameters'
foreach($group in $middle.Bar_Groups){$points=$group.Schedule_Bar.points;Check ($points[-1].X-$points[-2].X -eq 10*$group.Diameter) 'Group hook length mismatch'}
# Batch isolation, duplicate targets, no alteration of lap policy, invalid targets atomic.
$targets=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]'
$targets.Add([Tuple]::Create([int]$columns[0].id,[int]$stories[0].id));$targets.Add($targets[0])
$before=Json $columns
$updated=$null
Check ($batch.Apply_End_Anchors($columns,$stories,$targets,$true,[ref]$updated)) 'Batch anchor failed'
Check ((Json $columns) -ceq $before) 'Batch mutated source'
Check ((Json $updated[1]) -ceq (Json $columns[1])) 'Other column changed'
Check ((Json $updated[0].lap_after_by_level) -ceq (Json $columns[0].lap_after_by_level)) 'Lap overrides changed'
Check ($updated[0].end_anchor_by_level[$stories[0].id]) 'Selected floor not saved'
$invalid=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]';$invalid.Add([Tuple]::Create([int]$columns[0].id,999999))
$invalidResult=$updated
Check (-not $batch.Apply_End_Anchors($columns,$stories,$invalid,$true,[ref]$invalidResult)) 'Invalid target accepted'
Check ($null -eq $invalidResult) 'Invalid result leaked'
$project.drawing_config=$config
Check ($files.Save_Project('D:\dinhdat_2027\Test\RCCd\EndAnchor2027\anchors.rccd26',$project)) ('Save failed: '+($files.msg_error -join ';'))
$loaded=$null
Check ($files.Load_Project('D:\dinhdat_2027\Test\RCCd\EndAnchor2027\anchors.rccd26',[ref]$loaded)) 'Reload failed'
Check ((Json $loaded.columns) -ceq (Json $columns)) 'Anchor persistence mismatch'
$removed=$null
$deleteTargets=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]';$deleteTargets.Add([Tuple]::Create([int]$columns[0].id,[int]$stories[1].id))
Check ($batch.Delete_Segments($columns,$stories,$deleteTargets,[ref]$removed)) 'Delete anchored floor failed'
Check (-not $removed[0].end_anchor_by_level.ContainsKey($stories[1].id)) 'Orphan anchor state'
# Older project JSON has no end-anchor property and must retain default behavior.
$oldJson=[Newtonsoft.Json.Linq.JObject]::Parse((Json $project))
foreach($item in $oldJson['columns']){[void]$item.Remove('end_anchor_by_level')}
[IO.File]::WriteAllText('D:\dinhdat_2027\Test\RCCd\EndAnchor2027\old-format.rccd26',$oldJson.ToString(),[Text.UTF8Encoding]::new($false))
$oldLoaded=$null
Check ($files.Load_Project('D:\dinhdat_2027\Test\RCCd\EndAnchor2027\old-format.rccd26',[ref]$oldLoaded)) 'Old JSON cannot load'
Check ($oldLoaded.columns[0].end_anchor_by_level.Count -eq 0) 'Old JSON creates unwanted override'
Check ($oldLoaded.columns[0].Resolve_End_Anchor($stories[3].id,$stories)) 'Old top hook default lost'
Check (-not $oldLoaded.columns[0].Resolve_End_Anchor($stories[1].id,$stories)) 'Old middle default lost'
# An explicit end anchor breaks a continuous run even if an old lap override says continue.
$runColumn=Clone $columns[1] ([kcs_rccd_core.cRccdColumnData])
$runColumn.lap_after_by_level[$stories[1].id]=$false
$runs=$cycleService.Build_Runs($runColumn,$stories,3)
Check ($null -ne $runs) 'Anchor incompatible with old lap choice'
Check (-not ($runs|Where-Object { $_.Contains($stories[1].id) -and $_.Contains($stories[2].id)})) 'Run passes end anchor'
$gapColumn=Clone $runColumn ([kcs_rccd_core.cRccdColumnData])
[void]$gapColumn.sections.RemoveAll([Predicate[kcs_common.clsSYS_TYPE+cSTR_Model_Column_Section]]{param($s)$s.level_id -eq $stories[2].id})
[void]$gapColumn.reinforcement.RemoveAll([Predicate[kcs_rccd_core.cRccdColumnRebar]]{param($r)$r.level_id -eq $stories[2].id})
$gapRuns=$cycleService.Build_Runs($gapColumn,$stories,3)
Check ($null -ne $gapRuns) 'End anchor must override old continuation at a gap'
# Applying to several floors is confined to those pairs.
$multi=New-Object 'System.Collections.Generic.List[System.Tuple[int,int]]'
$multi.Add([Tuple]::Create([int]$columns[0].id,[int]$stories[0].id));$multi.Add([Tuple]::Create([int]$columns[1].id,[int]$stories[2].id))
$multiResult=$null
Check ($batch.Apply_End_Anchors($columns,$stories,$multi,$true,[ref]$multiResult)) 'Multiple anchors failed'
Check ($multiResult[0].end_anchor_by_level[$stories[0].id] -and $multiResult[1].end_anchor_by_level[$stories[2].id]) 'Missing batch anchor'
Check ((Json $multiResult[2]) -ceq (Json $columns[2])) 'Batch changed unselected column'
# Shared preview and CAD pipeline must build with both terminal modes and all cycles.
$drawing=New-Object kcs_rccd_core.clsRccdDrawingService
foreach($cycle in 1..3){
 $project.lap_cycle=$cycle
 $preview=$drawing.Build_Preview_Details($project)
 Check ($null -ne $preview) ('Preview failed: '+($drawing.msg_error -join ';'))
 Check ($preview.Count -eq 4) 'Wrong preview count'
 $pages=$drawing.Build_Drawing_Pages($project)
 Check ($null -ne $pages -and $pages.Count -gt 0) ('CAD drawing failed: '+($drawing.msg_error -join ';'))
}
# Open menu through actual MainWindow path, test ticks, input, history.
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$assembly
$app=New-Object Windows.Application;$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
$type=$assembly.GetType('kcs_rccd_app.MainWindow');$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$view=[Activator]::CreateInstance($type)
function Field($name){return ,$type.GetField($name,$flags).GetValue($view)}
function Call($name,[object[]]$arguments=@()){
 $raw=New-Object object[] $arguments.Count
 for($i=0;$i -lt $arguments.Count;$i++){if($null -ne $arguments[$i]){$raw[$i]=$arguments[$i].PSObject.BaseObject}}
 return $type.GetMethod($name,$flags).Invoke($view,$raw)
}
function Pump{$view.UpdateLayout();$view.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
function Menu($selected){
 $selection=Field 'preview_lap_selection';$selection.Clear();foreach($pair in $selected){[void]$selection.Add($pair)}
 Check (Call 'Edit_Preview_Lap' @([Windows.Point]::new(-100,-100))) 'Cannot open end menu'
 $popup=Field 'lap_menu_popup';$popup.Opacity=0
 $choices=$popup.Child.Children[0].Child
 return ,$choices
}
function Tick($button){return ($button.Content.Children|Where-Object {$_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '✓'}).Visibility -eq [Windows.Visibility]::Visible}
try{
 $view.WindowState=[Windows.WindowState]::Normal;$view.ShowInTaskbar=$false;$view.ShowActivated=$false;$view.Opacity=0;$view.Left=-20000;$view.Width=1400;$view.Height=900;$view.Show();Pump
 $appCols=Field 'project_columns';$appCols.Clear();foreach($column in $columns){$appCols.Add($column)}
 $appStories=Field 'project_stories';$appStories.Clear();foreach($story in $stories){$appStories.Add($story)}
 Call 'Clear_Column_History'
 $pair=[Tuple]::Create([int]$columns[0].id,[int]$stories[1].id)
 $choices=Menu @($pair)
 Check ([Windows.Automation.AutomationProperties]::GetName($choices.Children[1]) -eq 'Neo kết thúc') 'Menu caption wrong'
 Check (-not (Tick $choices.Children[0]) -and (Tick $choices.Children[1])) 'Anchor tick missing'
 $choices.Children[0].Focus()|Out-Null
 Check (Tick $choices.Children[1]) 'Focus changes selected state tick'
 $appBefore=Json $appCols
 $choices.Children[0].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent));Pump
 Check (-not $appCols[0].end_anchor_by_level[$stories[1].id]) 'Click straight did not save'
 Check ((Field 'column_undo_history').Count -eq 1) 'History not recorded'
 $appAfter=Json $appCols
 $choices=Menu @($pair)
 Check ((Tick $choices.Children[0]) -and -not (Tick $choices.Children[1])) 'Straight tick missing on reopen'
 (Field 'lap_menu_popup').IsOpen=$false
 Call 'Apply_Column_History' @($false);Pump
 Check ((Json $appCols) -ceq $appBefore) 'Undo failed'
 Call 'Apply_Column_History' @($true);Pump
 Check ((Json $appCols) -ceq $appAfter) 'Redo failed'
 $otherPair=[Tuple]::Create([int]$columns[1].id,[int]$stories[1].id)
 $choices=Menu @($pair,$otherPair)
 Check (-not (Tick $choices.Children[0]) -and -not (Tick $choices.Children[1])) 'Mixed selection must not claim a common state'
 $choices.Children[1].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent));Pump
 Check ($appCols[0].end_anchor_by_level[$stories[1].id] -and $appCols[1].end_anchor_by_level[$stories[1].id]) 'Batch menu anchor not applied'
 $choices=Menu @($pair,$otherPair)
 Check (-not (Tick $choices.Children[0]) -and (Tick $choices.Children[1])) 'Batch anchor tick missing after reopen'
 (Field 'lap_menu_popup').IsOpen=$false
 Write-Output ('PASS: '+$script:checks+' end-anchor, hook configuration, floor isolation, cycles, preview/CAD, persistence, menu and Undo/Redo checks.')
}finally{if($null -ne (Field 'lap_menu_popup')){(Field 'lap_menu_popup').IsOpen=$false};$view.Close();$app.Shutdown()}