param([string]$Mode)
$ErrorActionPreference='Stop'
$bin=Join-Path $env:SANHOP_CHECKOUT 'kcs_sanhop_app\bin\Debug'
if ($Mode -eq 'AutoCAD2023') { $bin=Join-Path $env:SANHOP_CHECKOUT 'kcs_sanhop_oda\bin\Debug\AutoCAD2023' }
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
$doc['ActiveFloorId']=$doc['Floors'][7]['Id'].DeepClone()
$activeId=$doc['ActiveFloorId'].ToString()
$floors=$doc['Floors']
$active=@($floors | Where-Object {$_['Id'].ToString() -eq $activeId})[0]
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($doc.ToString(),[kcs_sanhop_core.cSTR_SanHopBuilding])
$core=[kcs_sanhop_core.molFunc_PlanEditing]
$batch=$core.GetMethod('Recognize_All_Floor_Columns',$static)
$one=$core.GetMethod('Recognize_Floor_Columns',$static)
$results=[Collections.Generic.List[string]]::new()
$errors=[Collections.Generic.List[string]]::new()
$got=$batch.Invoke($null,[object[]]@($building.Floors,$results,$null))
Check ($got.Count -eq 7 -and $results.Count -eq 8) 'real eight-floor project, seven assigned plans'
foreach($floor in $building.Floors){
 $cols=$one.Invoke($null,[object[]]@($floor.Plan,$errors,$null))
 if($errors.Count -eq 0){Check ([Newtonsoft.Json.JsonConvert]::SerializeObject($cols) -eq [Newtonsoft.Json.JsonConvert]::SerializeObject($got[$floor.Id])) "same as single-floor recognition $($floor.Name) ($($cols.Count) columns)"}
}
$bad=$building.Floors[1].Plan.SourceObjects[0];$kind=$bad.ObjectKind;$bad.ObjectKind='broken'
$got=$batch.Invoke($null,[object[]]@($building.Floors,$results,$null))
Check ($got.Count -eq 6 -and $results[1] -like '*broken*') 'corrupt floor isolated, later floors continue'
$bad.ObjectKind=$kind
# Exercise the wired WPF button with editable fixtures and isolated settings/session paths.
$floors[0]['Plan']['Columns']=$floors[1]['Plan']['Columns'].DeepClone()
$floors[2]['Plan']['ColumnLayer']=[Newtonsoft.Json.Linq.JValue]::new('NOT_IN_SCAN')
$active['Plan']['Columns'][0]['cx']=[Newtonsoft.Json.Linq.JValue]::new([int]1001)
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
$button=$w.FindName('btnRecognizeAllFloorColumns')
$w.FindName('rdbSettings').IsChecked=$true
Check ($button.Visibility -eq 'Collapsed') 'hidden outside column plan'
$w.FindName('rdbColumnPlan').IsChecked=$true
Check ($button.Visibility -eq 'Visible' -and $button.Content -eq 'Nhận diện cột tất cả tầng') 'visible in column plan'
$toolbar=$w.FindName('borDrawingToolbar')
$checkBox=$w.FindName('chkShowArchitecture')
Check ($toolbar.Child -eq $button.Parent -and $checkBox.Parent -eq $button.Parent) 'button and checkbox share drawing toolbar'
foreach($width in 650,1245){
 $panel=$toolbar.Child
 $panel.Measure([Windows.Size]::new($width,34))
 $panel.Arrange([Windows.Rect]::new(0,0,$width,34))
 $buttonAt=$button.TranslatePoint([Windows.Point]::new(0,0),$panel)
 $checkAt=$checkBox.TranslatePoint([Windows.Point]::new(0,0),$panel)
 $gap=$checkAt.X-($buttonAt.X+$button.ActualWidth)
 Check ($button.ActualWidth -gt 0 -and $gap -ge 0 -and $gap -le 16 -and $buttonAt.Y -lt ($checkAt.Y+$checkBox.ActualHeight)) "button directly left of checkbox at width $width"
}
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
$status=Click-Batch
$status
Check ($status -like '*6/8*' -and $status -like '*Tầng 3*giữ cột cũ*') 'per-floor status after mixed success'
$after=Read-JsonFile $dest
Check ($after['ActiveFloorId'].ToString() -eq $activeId -and $w.FindName('rdbColumnPlan').IsChecked) 'active floor and page retained'
foreach($i in 0,2){Check ([Newtonsoft.Json.Linq.JToken]::DeepEquals($after['Floors'][$i]['Plan']['Columns'],$floors[$i]['Plan']['Columns'])) "old columns retained on skipped floor $i"}
$now=@($after['Floors']|Where-Object {$_['Id'].ToString() -eq $activeId})[0]
Check ($now['Plan']['Columns'][0]['cx'].ToString() -ne '1001' -and $mw.GetField('recognizedColumns',$instance).GetValue($w)[0].cx -ne 1001) 'manually edited column replaced on disk and in active view'
Check ([IO.File]::ReadAllText($dest) -eq [IO.File]::ReadAllText($session)) 'project and session committed together'
Check ($w.FindName('mnuUndo').IsEnabled) 'active floor undo available'
foreach($i in 0..7){Check ([Newtonsoft.Json.Linq.JToken]::DeepEquals($after['Floors'][$i]['Plan']['Beams'],$floors[$i]['Plan']['Beams'])) "beams preserved $i"}
$status=Click-Batch
Check ($status -like '*6/8*' -and (Read-JsonFile $dest)['Floors'].Count -eq 8) 'repeat succeeds without duplicate floors'

# Failed save to an existing directory must roll back the staged project.
$live=$mw.GetField('recognizedColumns',$instance).GetValue($w)
$live[0].cx=1002
$beforeBytes=[IO.File]::ReadAllText($dest)
$mw.GetField('sessionPath',$instance).SetValue($w,[string]$run)
$status=Click-Batch
Check ($status -like '*Chưa lưu*' -and $mw.GetField('recognizedColumns',$instance).GetValue($w)[0].cx -eq 1002) 'save failure leaves active model untouched'
Check ($beforeBytes -ceq [IO.File]::ReadAllText($dest)) 'save failure rolls back project file'
$mw.GetField('sessionPath',$instance).SetValue($w,[string]$session)
$single=Join-Path $run 'legacy.sanhop'
$legacy=$now['Plan'].DeepClone();$legacy['ProjectPath']=[Newtonsoft.Json.Linq.JValue]::new($single)
$legacy['Columns'][0]['cx']=[Newtonsoft.Json.Linq.JValue]::new([int]1003)
[IO.File]::WriteAllText($single,$legacy.ToString())
Open-Copy $single
$w.FindName('rdbColumnPlan').IsChecked=$true
$status=Click-Batch
$updated=Read-JsonFile $single
Check ($status -like '*1/1*' -and $updated['Version'].ToString() -eq '5' -and -not $updated['Floors'] -and $updated['Columns'][0]['cx'].ToString() -ne '1003') 'legacy single-floor format and replacement'
$src=$mw.GetField('sourceObjects',$instance).GetValue($w)
$src.Clear()
$beforeBytes=[IO.File]::ReadAllText($single)
$status=Click-Batch
Check ($status -like '*0/1*' -and $beforeBytes -ceq [IO.File]::ReadAllText($single)) 'all floors skipped, no project write'


