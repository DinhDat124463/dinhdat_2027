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
$ctrl.FindName('btnDrawOpenCap').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
$status=$w.FindName('lblStatus').Text
$status
Check ($status -like '*9/12*' -and $status -like '*7, 11, 12*') 'button reports 9 caps and skipped columns'
$saved=Read-JsonFile $dest
$f=@($saved['Floors']|Where-Object {$_['Id'].ToString() -eq $floor['Id'].ToString()})[0]
$p=[Newtonsoft.Json.JsonConvert]::DeserializeObject($f['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$cap=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.OpenCaps)
$want=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $run 'actual-caps.json')),$p.OpenCaps.GetType())
$expected=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($want)
foreach($id in '9','10'){
 $a=@($cap|Where-Object xdata -eq $id)[0];$b=@($expected|Where-Object xdata -eq $id)[0]
 Check ($a.points.Count -eq 4 -and [Newtonsoft.Json.JsonConvert]::SerializeObject($a.points) -ceq [Newtonsoft.Json.JsonConvert]::SerializeObject($b.points)) "approved polygon persisted at $id"
}
Open-Copy $dest
Check ($mw.GetField('openCapRegions',$instance).GetValue($w).Count -eq 9) 'reopening restores new caps'