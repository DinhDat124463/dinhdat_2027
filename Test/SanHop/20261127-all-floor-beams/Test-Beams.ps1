param([string]$Mode)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot "$Mode\bin"
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$appFile='kcs_sanhop_app.exe'
if($Mode -eq 'AutoCAD2023'){
 $appFile='kcs_sanhop_oda.dll'
 $cad='C:\Program Files\Autodesk\AutoCAD 2023';$env:PATH=$cad+';'+$env:PATH
 foreach($name in 'AcCoreMgd','AcDbMgd','AcMgd'){[void][Reflection.Assembly]::LoadFrom((Join-Path $cad "$name.dll"))}
}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin $appFile))
$instance=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$mw=$asm.GetType('kcs_sanhop_app.MainWindow',$true)
$run=Join-Path $PSScriptRoot $Mode
$fixture=Join-Path $PSScriptRoot 'input.sanhop'
$dest=Join-Path $run 'project.sanhop'
$session=Join-Path $run 'session.sanhop'
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};"PASS $label"}
function Read-JsonFile($path){return ,([Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($path)))}

$doc=Read-JsonFile $fixture
$doc['ActiveFloorId']=$doc['Floors'][1]['Id'].DeepClone()
$activeId=$doc['ActiveFloorId'].ToString()
$floors=$doc['Floors']
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($doc.ToString(),[kcs_sanhop_core.cSTR_SanHopBuilding])
$core=[kcs_sanhop_core.molFunc_BeamArrangement]
$batch=$core.GetMethod('Recognize_All_Floor_Beams',$static)
$one=$core.GetMethod('Recognize_Floor_Beams',$static)
$results=[Collections.Generic.List[string]]::new()
$errors=[Collections.Generic.List[string]]::new()
function As-Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data,[Newtonsoft.Json.Formatting]::None)}
$byMode=@{}
foreach($choice in 'merged','split'){
 $merge=$choice -eq 'merged'
 $got=$batch.Invoke($null,[object[]]@($building.Floors,$merge,$results,$null))
 $byMode[$choice]=$got
 "$choice $($results -join ' / ')"
 Check ($results.Count -eq $floors.Count -and $got.ContainsKey($building.ActiveFloorId)) "$choice results per floor, includes active floor"
 foreach($floor in $building.Floors){
  $expected=$one.Invoke($null,[object[]]@($floor.Plan,$merge,$errors,$null))
  if($errors.Count -gt 0){ Check (-not $got.ContainsKey($floor.Id)) "$choice failed floor omitted: $($floor.Name)";continue }
  foreach($field in 'Beams','BeamExtensions','StructuralOpenings'){Check ((As-Json $expected.$field) -ceq (As-Json $got[$floor.Id].$field)) "$choice $field identical to single-floor: $($floor.Name)"}
 }
}
Check ($byMode['split'][$building.Floors[2].Id].Beams.Count -gt $byMode['merged'][$building.Floors[2].Id].Beams.Count) 'split and merged modes give distinct results'
# Recompute from saved opening markers after removing their CAD layer from the scanned background.
$copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $building.Floors[1].Plan),[kcs_sanhop_core.cSTR_SanHopProject])
foreach($record in $copy.SourceObjects.ToArray()){
 $entity=[Newtonsoft.Json.Linq.JObject]::Parse($record.Json)
 if($entity['layer_cad'].ToString() -eq 'KCS_CHI'){[void]$copy.SourceObjects.Remove($record)}
}
$entity=[Newtonsoft.Json.Linq.JObject]::Parse($copy.StructuralOpenings[0].Json)
$entity['xdata']=[Newtonsoft.Json.Linq.JValue]::new('SanHop.ManualOpening')
$copy.StructuralOpenings[0].Json=$entity.ToString()
$manual=$one.Invoke($null,[object[]]@($copy,$true,$errors,$null))
Check ($null -ne $manual -and $manual.StructuralOpenings.Count -eq $copy.StructuralOpenings.Count -and $manual.StructuralOpenings[0].Json -like '*SanHop.ManualOpening*') 'uses stored and manually marked openings when scan has no markers'
$bad=$building.Floors[1].Plan.SourceObjects[0];$oldKind=$bad.ObjectKind;$bad.ObjectKind='UnrecognizedTestObject'
$exceptionResult=$batch.Invoke($null,[object[]]@($building.Floors,$true,$results,$null))
Check (-not $exceptionResult.ContainsKey($building.Floors[1].Id) -and $exceptionResult.ContainsKey($building.Floors[7].Id) -and $results[1] -like '*UnrecognizedTestObject*') 'corrupt records confined to failed floor'
$bad.ObjectKind=$oldKind
# Make a manual edit on the active floor, a missing plan and an invalid boundary on another floor.
$floors[0]['Plan']['Beams']=$floors[1]['Plan']['Beams'].DeepClone()
$floors[2]['Plan']['BoundaryLayer']=[Newtonsoft.Json.Linq.JValue]::new('MISSING_BORDER')
$floors[1]['Plan']['Beams'][0]['section']['b']=[Newtonsoft.Json.Linq.JValue]::new([int]999)
$doc['ProjectPath']=[Newtonsoft.Json.Linq.JValue]::new($dest)
[IO.File]::WriteAllText($dest,$doc.ToString())
$app=[Windows.Application]::Current
if($null -eq $app){$app=[Windows.Application]::new()}
$w=$mw.GetConstructor($instance,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@([string](Join-Path $run 'settings.json'),$false))
$mw.GetField('sessionPath',$instance).SetValue($w,[string]$session)
function Open-Copy($path){
 $load=[kcs_sanhop_core.cSTR_SanHopProject].Assembly.GetType('kcs_sanhop_core.molFunc_Project').GetMethod('Load_Building',$static)
 $pars=[object[]]@([string]$path,$null,$null,$errors);if($load.GetParameters().Count -eq 5){$pars+= $false}
 $plan=$load.Invoke($null,$pars)
 if($null -eq $plan){throw ($errors -join ' ')}
 [void]$mw.GetMethod('Set_Opened_Building',$instance).Invoke($w,[object[]](,$pars[1]))
 [void]$mw.GetMethod('Apply_Opened_Project',$instance).Invoke($w,[object[]]@($plan,$pars[2],[string]$path))
}

Open-Copy $dest
$button=$w.FindName('btnRecognizeAllFloorBeams')
$w.FindName('rdbColumnPlan').IsChecked=$true
Check ($button.Visibility -eq 'Collapsed') 'hidden on column plan'
$w.FindName('stepBeamLayout').IsChecked=$true
$toolbar=$w.FindName('borDrawingToolbar').Child
$box=$w.FindName('chkShowArchitecture')
Check ($button.Visibility -eq 'Visible' -and $button.Parent -eq $toolbar -and $w.FindName('btnRecognizeAllFloorColumns').Visibility -eq 'Collapsed') 'only beam batch button visible on structural plan'
$toolbar.Measure([Windows.Size]::new(900,34));$toolbar.Arrange([Windows.Rect]::new(0,0,900,34))
$gap=$box.TranslatePoint([Windows.Point]::new(0,0),$toolbar).X-$button.TranslatePoint([Windows.Point]::new(0,0),$toolbar).X-$button.ActualWidth
Check ($gap -ge 0 -and $gap -le 16 -and $button.ActualWidth -gt 0) 'beam button directly left of architecture checkbox'
$editor=$w.FindName('planLayoutControl')
$combo=$editor.FindName('cbbBeamArrangementMode')
$app.ShutdownMode='OnExplicitShutdown'
function Click-Batch{
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
 $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 $limit=[DateTime]::UtcNow.AddSeconds(45)
 while($mw.GetField('recognitionInProgress',$instance).GetValue($w) -and [DateTime]::UtcNow -lt $limit){
  $frame=[Windows.Threading.DispatcherFrame]::new()
  [void]$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue=$false })
  [Windows.Threading.Dispatcher]::PushFrame($frame)
  Start-Sleep -Milliseconds 8
 }
 $w.FindName('lblStatus').Text
}

foreach($choice in 'split','merged'){
 if($choice -eq 'split'){$combo.SelectedIndex=0}else{$combo.SelectedIndex=1}
 $status=Click-Batch
 $status
 Check ($status -like '*Đã nhận diện dầm*' -and $status -like '*Tầng 1: giữ dầm cũ*' -and $status -like '*Tầng 3: giữ dầm cũ*') "$choice partial failures reported"
 $after=Read-JsonFile $dest
 Check ($after['ActiveFloorId'].ToString() -eq $activeId -and $w.FindName('stepBeamLayout').IsChecked) "$choice keeps active floor and structural plan"
 Check ([IO.File]::ReadAllText($dest) -ceq [IO.File]::ReadAllText($session)) "$choice project and session committed together"
 $parsed=[Newtonsoft.Json.JsonConvert]::DeserializeObject($after.ToString(),[kcs_sanhop_core.cSTR_SanHopBuilding])
 foreach($i in 0..($floors.Count-1)){
  $f=$parsed.Floors[$i]
  $fields='Beams','BeamExtensions','StructuralOpenings'
  if($i -in 0,2 -or -not $byMode[$choice].ContainsKey($f.Id)){
   foreach($field in $fields){ Check ((As-Json $f.Plan.$field) -ceq (As-Json $building.Floors[$i].Plan.$field) -or [Newtonsoft.Json.Linq.JToken]::DeepEquals($after['Floors'][$i]['Plan'][$field],$floors[$i]['Plan'][$field])) "$choice preserves skipped $field $i" }
  }else{
   foreach($field in $fields){
Check ([Newtonsoft.Json.Linq.JToken]::DeepEquals([Newtonsoft.Json.Linq.JToken]::FromObject($f.Plan.$field),[Newtonsoft.Json.Linq.JToken]::FromObject($byMode[$choice][$f.Id].$field))) "$choice saved recognized $field $i"}
  }
  Check ((As-Json $f.Plan.Columns) -ceq (As-Json $building.Floors[$i].Plan.Columns)) "$choice columns preserved $i"
 }
 Check ($mw.GetField('beamMembers',$instance).GetValue($w)[0].section.b -ne 999) 'active manual beam replaced'
}
$live=$mw.GetField('beamMembers',$instance).GetValue($w)
$live[0].section.b=998
$bytes=[IO.File]::ReadAllText($dest)
$mw.GetField('sessionPath',$instance).SetValue($w,[string]$run)
$status=Click-Batch
Check ($status -like '*Chưa lưu*' -and $live[0].section.b -eq 998 -and [IO.File]::ReadAllText($dest) -ceq $bytes) 'failed transaction retains project and active manual beam'
$mw.GetField('sessionPath',$instance).SetValue($w,[string]$session)
$single=Join-Path $run 'legacy.sanhop'
$legacy=$after['Floors'][1]['Plan'].DeepClone()
$legacy['ProjectPath']=[Newtonsoft.Json.Linq.JValue]::new($single)
$legacy['Beams'][0]['section']['b']=[Newtonsoft.Json.Linq.JValue]::new([int]997)
[IO.File]::WriteAllText($single,$legacy.ToString())
Open-Copy $single
$w.FindName('stepBeamLayout').IsChecked=$true
$status=Click-Batch
$saved=Read-JsonFile $single
Check ($status -like '*1/1*' -and -not $saved['Floors'] -and $saved['Beams'][0]['section']['b'].ToString() -ne '997') 'old single-floor file retains format'





