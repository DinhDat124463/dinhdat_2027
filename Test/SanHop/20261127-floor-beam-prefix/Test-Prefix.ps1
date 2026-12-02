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
$doc['Floors'][2]['Plan']['BeamNamePrefix']=[Newtonsoft.Json.Linq.JValue]::new('GC')
$doc['Floors'][6]['Plan']=$doc['Floors'][1]['Plan'].DeepClone()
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
$ctx=[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
$ctrl=$w.FindName('planLayoutControl').FindName('txtBeamPrefix')
$bn=[kcs_sanhop_core.molFunc_BeamNaming].GetMethod('Get_Floor_Beam_Prefix',$static)
foreach($pair in @(@('Tầng 1','D1'),@('Tầng 12','D12'),@('tầng   TUM','DT'),@('Mái','DM'),@('Tầng mái','DM'),@('Tầng hầm','D'))){
 Check ($bn.Invoke($null,@('D',$pair[0])) -ceq $pair[1]) "default $($pair[0])"
}
function Show-Floor($name){
 $building=$mw.GetField('building',$instance).GetValue($w)
 $f=@($building.Floors|Where-Object Name -eq $name)[0]
 if($f.Id -ne $building.ActiveFloorId){
  $task=$mw.GetMethod('Switch_Floor',$instance).Invoke($w,[object[]]@($f.Id,$null))
  while(-not $task.IsCompleted){
   $frame=[Windows.Threading.DispatcherFrame]::new()
   [void]$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{$frame.Continue=$false})
   [Windows.Threading.Dispatcher]::PushFrame($frame)
  }
  if(-not $task.Result){throw $w.FindName('lblStatus').Text}
 }
}
function Check-View($name,$prefix){
 Check ($ctrl.Text -ceq $prefix) "prefix displayed at $name"
 $names=$mw.GetField('beamNames',$instance).GetValue($w)
 Check (@($names.Values|Where-Object {$_ -like "$prefix-1 (*"}).Count -gt 0) "numbering starts at 1 at $name"
 Check (@($names.Values|Where-Object {$_ -and $_ -notlike "$prefix-*"}).Count -eq 0) "all visible beam names $name"
}
function Check-Export($name,$prefix){
 $p=$mw.GetMethod('Capture_Project',$instance).Invoke($w,@([string]$dest))
 $f=$mw.GetMethod('Get_Active_Floor',$instance).Invoke($w,@())
 $drawing=[kcs_sanhop_core.molFunc_PlanExport]::Build_Plan_Output($p,[kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan,$errors,$f,$false)
 if($errors.Count){throw "$name CAD: $($errors -join ' ')"}
 $json=[Newtonsoft.Json.JsonConvert]::SerializeObject($drawing)
 $names=$mw.GetField('beamNames',$instance).GetValue($w)
 foreach($label in $names.Values|Where-Object {$_}|Select-Object -Unique){Check ($json.Contains($label)) "CAD matches preview $label"}
}
$w.FindName('stepBeamLayout').IsChecked=$true
foreach($entry in @(@('Tầng 2','D2'),@('Tầng 3','GC'),@('Tầng mái','DM'),@('Tum','DT'))){
 Show-Floor $entry[0]
 Check-View $entry[0] $entry[1]
 Check-Export $entry[0] $entry[1]
}
$ctrl.Text='TU'
[void]$mw.GetMethod('Commit_Beam_Prefix',$instance).Invoke($w,@())
Show-Floor 'Tầng 2'
Open-Copy $dest
Show-Floor 'Tum'
Check-View 'Tum' 'TU'
$ctrl.Text='D'
[void]$mw.GetMethod('Commit_Beam_Prefix',$instance).Invoke($w,@())
Check-View 'Tum' 'DT'
Show-Floor 'Tầng 2'
Open-Copy $dest
Show-Floor 'Tum'
Check-View 'Tum' 'DT'
$building=$mw.GetField('building',$instance).GetValue($w)
$res=[Collections.Generic.List[string]]::new()
$batch=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_All_Floor_Beams',$static).Invoke($null,@($building.Floors,$true,$res,$null))
foreach($entry in @(@('Tầng 2','D2'),@('Tầng 3','GC'),@('Tầng mái','DM'),@('Tum','DT'))){
 $f=@($building.Floors|Where-Object Name -eq $entry[0])[0]
 $p=$batch[$f.Id]
 if($null -eq $p){throw ($res -join ' ')}
 $prefix=$bn.Invoke($null,@($p.BeamNamePrefix,$f.Name))
 $names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($p.Beams,$p.Columns,$prefix,$errors)
 Check ($prefix -ceq $entry[1] -and @($names.Values|Where-Object {$_ -like "$prefix-1 (*"}).Count -gt 0) "batch recognition $($entry[0])"
}
