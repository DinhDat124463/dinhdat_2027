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
foreach($it in @($doc['Floors'])){if($it['Name'].ToString() -notin 'Tầng 1','Tầng 2','Tầng 3'){$it.Remove()}}
$floor=@($doc['Floors'] | Where-Object {$_['Name'].ToString() -eq 'Tầng 3'})[0]
$doc['ActiveFloorId']=$floor['Id'].DeepClone()
$errors=[Collections.Generic.List[string]]::new()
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
$bar=$w.FindName('borDrawingToolbar')
$slot=$w.FindName('bottomRebarAllFloorsHost')
$w.FindName('rdbBottomSlabSteel').IsChecked=$true
$editor=$mw.GetField('bottomRebarEditor',$instance).GetValue($w)
$b=$editor.FindName('btnAutoDrawAllFloors')
$one=$editor.FindName('btnAutoDraw')
Check ($slot.Content -eq $b -and $one.Parent.Children.Count -eq 2 -and $one.Parent.Children.Contains($editor.FindName('btnDraw'))) 'single-floor and manual buttons remain together in sidebar'
function Layout{
 $w.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::DataBind)
 $bar.Measure([Windows.Size]::new(780,34))
 $bar.Arrange([Windows.Rect]::new(0,0,780,34))
 $bar.UpdateLayout()
}
Layout
$pt=$b.TranslatePoint([Windows.Point]::new(0,0),$bar)
Check ($pt.X -ge 0 -and $pt.X -le 16 -and $b.ActualWidth -gt 75 -and $slot.Visibility -eq 'Visible') "rendered left of toolbar at $($pt.X), width $($b.ActualWidth)"
foreach($page in 'rdbTopSlabSteel','rdbTopAdditionalSteel','rdbColumnPlan'){
 $w.FindName($page).IsChecked=$true
 Layout
 Check ($slot.Visibility -eq 'Collapsed') "toolbar button hidden on $page"
 if($page -ne 'rdbColumnPlan'){
  $field='topRebarEditor';if($page -eq 'rdbTopAdditionalSteel'){$field='capRebarEditor'}
  $other=$mw.GetField($field,$instance).GetValue($w)
  Check ($other.FindName('btnAutoDrawAllFloors').Parent -eq $other.FindName('btnAutoDraw').Parent) "other batch button stays in sidebar on $page"
 }
}
$w.FindName('rdbBottomSlabSteel').IsChecked=$true
Layout
Check ($slot.Visibility -eq 'Visible' -and $slot.Content -eq $b) 'button restored on returning to bottom rebar'
$editor.FindName('cbbDiameter').SelectedItem=[int]14
$editor.FindName('txtSpacing').Text='175'
$b.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
$status=$w.FindName('lblStatus').Text
$status
Check ($status -like '*2/2 tầng*') 'actual toolbar click processes both floors'
$after=Read-JsonFile $dest
foreach($f in $after['Floors']){
 $name=$f['Name'].ToString()
 if($name -eq 'Tầng 1'){continue}
 $records=$f['Plan']['BottomRebars']
 $raw=$records.ToString()
 Check ($records.Count -gt 0 -and $raw.Contains('175') -and $raw.Contains('14')) "bottom rebar saved with selected settings $name"
}
Check ($b.IsEnabled) 'button available after drawing'
