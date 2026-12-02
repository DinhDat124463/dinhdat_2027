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
$floor=@($doc['Floors'] | Where-Object {$_['Name'].ToString() -eq 'Tầng 5'})[0]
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
$w.FindName('rdbTopAdditionalSteel').IsChecked=$true
$ctrl=$w.FindName('capSteelControl')
Check ($w.WindowState -eq 'Maximized') 'startup maximized'
$b=$ctrl.FindName('btnDrawOpenCapAllFloors')
Check ($b.Parent -eq $ctrl.FindName('btnDrawOpenCap').Parent) 'batch button next to single-floor button'
$ctrl.FindName('txtOpenCapDivisor').Text='6'
$b.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
$status=$w.FindName('lblStatus').Text
$status
Check ($status -like '*Đã vẽ mũ mở*') 'batch click completed'
$after=Read-JsonFile $dest
$count=0
foreach($f in $after['Floors']){
 if($f['Name'].ToString() -eq 'Tầng 1'){continue}
 if($f['Plan']['OpenCapDivisor'].ToString() -eq '6.0' -or $f['Plan']['OpenCapDivisor'].ToString() -eq '6'){$count++}
}
Check ($count -gt 1) 'new divisor persisted across multiple floors'
Open-Copy $dest
Check ($mw.GetField('openCapDivisor',$instance).GetValue($w) -eq 6) 'reopen restores divisor'