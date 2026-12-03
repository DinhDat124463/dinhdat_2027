param([string]$Bin,[string]$Mode)
$ErrorActionPreference='Stop';Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$appFile='kcs_sanhop_app.exe'
if($Mode -eq 'AutoCAD2023'){$appFile='kcs_sanhop_oda.dll';$cad='C:\Program Files\Autodesk\AutoCAD 2023';$env:PATH=$cad+';'+$env:PATH;foreach($name in 'AcCoreMgd','AcDbMgd','AcMgd'){[void][Reflection.Assembly]::LoadFrom((Join-Path $cad "$name.dll"))}}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $Bin $appFile));$mw=$asm.GetType('kcs_sanhop_app.MainWindow',$true)
$instance=[Reflection.BindingFlags]'Instance,Public,NonPublic';$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$checks=[Collections.Generic.List[string]]::new();$errors=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label : $($errors -join '; ')"};$checks.Add($label)}
function Json($o){[Newtonsoft.Json.JsonConvert]::SerializeObject($o)}
function Field($name){return ,$mw.GetField($name,$instance).GetValue($w)}
function SetField($name,$o){$mw.GetField($name,$instance).SetValue($w,$o)}
function Call($name,$values){$a=[object[]]$values;for($i=0;$i -lt $a.Length;$i++){if($a[$i] -is [Management.Automation.PSObject]){$a[$i]=$a[$i].BaseObject}};try{return ,$mw.GetMethod($name,$instance).Invoke($w,$a)}catch{throw "Call $name arguments=$($a.Length) : $_"}}
$run=Join-Path $PSScriptRoot "$Mode-ui";[void][IO.Directory]::CreateDirectory($run);$dest=Join-Path $run 'project.sanhop'
$app=[Windows.Application]::Current;if(-not $app){$app=[Windows.Application]::new()}
$w=$mw.GetConstructor($instance,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@([string](Join-Path $run 'settings.json'),$false))
SetField 'sessionPath' ([string](Join-Path $run 'session.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding]);$building.ActiveFloorId=($building.Floors|Where-Object Name -eq 'Tầng 6').Id;$building.ProjectPath=$dest
[IO.File]::WriteAllText($dest,(Json $building))
function OpenCopy{
 $a=[object[]]@([string]$dest,$null,$null,$errors,$false);$p=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$static).Invoke($null,$a)
 if(-not $p){throw ($errors -join '; ')}
 [void](Call 'Set_Opened_Building' ([object[]](,$a[1])));[void](Call 'Apply_Opened_Project' ([object[]]@($p,$a[2],[string]$dest)))
 $w.FindName('rdbShearSteel').IsChecked=$true
}
OpenCopy;$ctl=$w.FindName('shearSteelControl');$ct=$ctl.FindName('cbbPunchingDiameter');$cc=$ctl.FindName('cbbShearDiameter');$length=$ctl.FindName('txtClusterLength')
Check ($ct.SelectedItem -eq 10 -and $cc.SelectedItem -eq 8 -and $length.Text -eq '900') 'legacy floor shows defaults'
$read=$ctl.GetType().GetMethod('Read_Settings',$instance)
$ct.SelectedItem=[int]12;$cc.SelectedItem=[int]10;$length.Text='600.5';$length.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent))
$s=Field 'shearRebarSettings';Check ($s.PunchingDiameter -eq 12 -and $s.ShearDiameter -eq 10 -and $s.ClusterLength -eq 600.5) 'actual selection and LostFocus commit parameters'
$saved=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($dest),[kcs_sanhop_core.cSTR_SanHopBuilding]);$savedSettings=($saved.Floors|Where-Object Name -eq 'Tầng 6').Plan.ShearRebarSettings
Check ($savedSettings.ClusterLength -eq 600.5 -and $savedSettings.PunchingDiameter -eq 12) 'edited parameters saved in active floor'
Check (@($saved.Floors|Where-Object {$_.Name -ne 'Tầng 6' -and $_.Plan.ShearRebarSettings.ClusterLength -ne 900}).Count -eq 0) 'other floor settings unchanged'
Check (-not (Call 'Shear_Rebars_Are_Current' @())) 'UI marks old result stale'
# Actual button event -> background build -> commit -> preview.
$ctl.FindName('btnGenerate').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
Check ((Call 'Shear_Rebars_Are_Current' @())) 'Generate button applies settings and sets current key'
$bars=Field 'shearRebars';$auto=@($bars|Where-Object {$_.Kind -eq 'Shear' -and -not $_.IsManual})
Check ($auto.Count -gt 0 -and @($auto|Where-Object {[math]::Abs(([kcs_common.clsSYS_TYPE+cSTR_Line]::new($_.StartPoint,$_.EndPoint)).Get_L()-600.5) -gt 0.001}).Count -eq 0) 'actual UI generates requested CC length'
$view=$w.FindName('mainDrawingVisual');$view.Measure([Windows.Size]::new(1100,700));$view.Arrange([Windows.Rect]::new(0,0,1100,700));$view.UpdateLayout();$view.Draw($true)
$texts=$view.SYS_ViewportObjectData.text_string -join "`n"
Check ($texts.Contains('%%c12a150') -and $texts.Contains('%%c10, L=600.5:')) 'actual DrawingVisual uses configured legend'
# Invalid input remains editable, does not corrupt saved model, and blocks explicit save/commit.
$before=Json (Field 'shearRebarSettings');$length.Text='abc';$length.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent))
Check ((Json (Field 'shearRebarSettings')) -ceq $before) 'invalid edit preserves model'
Check (-not (Call 'Commit_Project_Editor' ([object[]]@($true)))) 'invalid edit blocks save'
$length.Text='0';Check ($null -eq $read.Invoke($ctl,[object[]](,$errors))) 'UI rejects zero length'
$length.Text='-10';Check ($null -eq $read.Invoke($ctl,[object[]](,$errors))) 'UI rejects negative length'
$length.Text='600.5';$length.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent))
$length.Text='1200';$length.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent))
[void](Call 'mnuUndo_Click' ([object[]]@($null,$null)));Check ((Field 'shearRebarSettings').ClusterLength -eq 600.5 -and $length.Text -eq '600.5') 'Undo restores settings and editor'
[void](Call 'mnuRedo_Click' ([object[]]@($null,$null)));Check ((Field 'shearRebarSettings').ClusterLength -eq 1200 -and $length.Text -eq '1200') 'Redo restores settings and editor'
Check (Call 'Save_Session' @()) 'save succeeds';OpenCopy
Check ($ct.SelectedItem -eq 12 -and $cc.SelectedItem -eq 10 -and $length.Text -eq '1200') 'reopen restores configuration controls'
# Changing floors restores each floor configuration rather than carrying values across.
$b=Field 'building';$other=@($b.Floors|Where-Object Name -eq 'Tầng 5')[0];$task=Call 'Switch_Floor' ([object[]]@([guid]$other.Id,$null))
while(-not $task.IsCompleted){$frame=[Windows.Threading.DispatcherFrame]::new();[void]$w.Dispatcher.BeginInvoke([Action]{$frame.Continue=$false},[Windows.Threading.DispatcherPriority]::Background);[Windows.Threading.Dispatcher]::PushFrame($frame)}
Check ($task.Result -and $ct.SelectedItem -eq 10 -and $cc.SelectedItem -eq 8 -and $length.Text -eq '900') 'floor switch restores own settings'
# Real all-floor command on copied data; accept only its own test confirmation dialog.
[void]([Windows.Interop.WindowInteropHelper]::new($w)).EnsureHandle()
$script:confirmed=0
$handler=[Windows.RoutedEventHandler]{param($sender,$eventArgs)
 if($eventArgs.OriginalSource -ne $sender){return}
 if($sender.GetType().Name -eq 'vMessageBox'){
  $sender.Opacity=0;$sender.ShowInTaskbar=$false;$script:confirmed++
  $sender.FindName('butYes').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
 }elseif($sender.GetType().Name -eq 'vAllFloorsResult'){$sender.Opacity=0;$sender.ShowInTaskbar=$false;$sender.Close()}
}
[Windows.EventManager]::RegisterClassHandler([Windows.Window],[Windows.FrameworkElement]::LoadedEvent,$handler)
$ct.SelectedItem=[int]16;$cc.SelectedItem=[int]12;$length.Text='600';$length.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.UIElement]::LostFocusEvent))
$b=Field 'building';$failed=@($b.Floors|Where-Object Name -eq 'Tum')[0];$failed.Plan.OpenCaps.Clear();$failedBefore=Json $failed.Plan;$firstBefore=Json @($b.Floors|Where-Object Name -eq 'Tầng 1')[0].Plan
$ctl.FindName('btnGenerateAllFloors').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
Check ($script:confirmed -eq 1) 'all-floor button reaches confirmation'
$b=Field 'building'
foreach($floor in $b.Floors){
 if($floor.Name -eq 'Tầng 1'){Check ((Json $floor.Plan) -ceq $firstBefore) 'all-floor leaves first floor unchanged';continue}
 if($floor.Name -eq 'Tum'){Check ((Json $floor.Plan) -ceq $failedBefore) 'failed floor retains previous settings and result';continue}
 Check ($floor.Plan.ShearRebarSettings.PunchingDiameter -eq 16 -and $floor.Plan.ShearRebarSettings.ShearDiameter -eq 12 -and $floor.Plan.ShearRebarSettings.ClusterLength -eq 600) ("all-floor settings applied "+$floor.Name)
 Check ([kcs_sanhop_core.molFunc_ShearRebar]::Check_Shear_Rebar_Current($floor.Plan,$errors)) ("all-floor current "+$floor.Name)
}
$frame=[Windows.Threading.DispatcherFrame]::new();[void]$w.Dispatcher.BeginInvoke([Action]{$frame.Continue=$false},[Windows.Threading.DispatcherPriority]::ApplicationIdle);[Windows.Threading.Dispatcher]::PushFrame($frame)
# Render actual editor including fields, no clipped child bounds.
$ctl.Measure([Windows.Size]::new(350,[double]::PositiveInfinity));$ctl.Arrange([Windows.Rect]::new(0,0,350,$ctl.DesiredSize.Height));$ctl.UpdateLayout()
foreach($field in $ct,$cc,$length){$pt=$field.TranslatePoint([Windows.Point]::new(0,0),$ctl);Check ($field.ActualHeight -gt 10 -and $pt.X -ge 0 -and $pt.X+$field.ActualWidth -le 350) ('visible input '+$field.Name)}
$height=[int][math]::Ceiling($ctl.ActualHeight);$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(350,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bmp.Render($ctl);$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp));$stream=[IO.File]::Create("$run\editor.png");try{$enc.Save($stream)}finally{$stream.Dispose()}
[IO.File]::WriteAllText("$run\checks.json",(ConvertTo-Json $checks));"PASS $($checks.Count) WPF checks"