$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin="$PSScriptRoot\ODA\bin"; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_sanhop_core','kcs_sanhop_app'){[void][Reflection.Assembly]::LoadFrom("$bin\$n"+$(if($n -eq 'kcs_sanhop_app'){'.exe'}else{'.dll'}))}
$owner=[kcs_sanhop_app.MainWindow]::new()
$factory=$owner.GetType().GetMethod('Show_Confirmation_Ex_Create',[Reflection.BindingFlags]'Instance,NonPublic')
$count=0
foreach($cancel in $false,$true){
 foreach($choice in 'Yes','No','Cancel','Escape','Close'){
 if(!$cancel -and $choice -eq 'Cancel'){continue}
 $dialog=$factory.Invoke($owner,@('Kiểm tra xác nhận tất cả tầng.','Sàn hộp',$cancel))
 $dialog.Opacity=0;$dialog.ShowInTaskbar=$false
 if($dialog.GetType().FullName -ne 'kcs_common_wpf.vMessageBox'){throw 'wrong dialog'}
 foreach($entry in @(@('butYes','Có'),@('butNo','Không'),@('butCancel','Hủy'))){if($dialog.FindName($entry[0]).Content -ne $entry[1]){throw 'wrong caption'}}
 if($dialog.FindName('butCancel').IsCancel){throw 'implicit IsCancel enabled'}
 if(($dialog.FindName('butCancel').Visibility -eq 'Visible') -ne $cancel){throw 'wrong cancel visibility'}
 $action=$choice
 $handler=[EventHandler]{param($sender,$args)
  if($action -eq 'Close'){$sender.Close();return}
  if($action -eq 'Escape'){
   $key=[Windows.Input.KeyEventArgs]::new([Windows.Input.Keyboard]::PrimaryDevice,[Windows.PresentationSource]::FromVisual($sender),0,[Windows.Input.Key]::Escape)
   $key.RoutedEvent=[Windows.UIElement]::PreviewKeyDownEvent;$sender.RaiseEvent($key);return
  }
  $button=$sender.FindName('but'+$action)
  $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 }.GetNewClosure()
 $dialog.Add_ContentRendered($handler)
 $accepted=$dialog.ShowDialog()
 if($choice -eq 'Yes'){if(!$accepted -or $dialog.result.ToString() -ne 'YesOk'){throw 'yes failed'}}
 elseif($choice -eq 'No'){if(!$accepted -or $dialog.result.ToString() -ne 'No'){throw 'no failed'}}
 else {if($accepted){throw "$choice accepted"}}
 "PASS cancel=$cancel action=$choice result=$($dialog.result) accepted=$accepted"
 $count++
 }
}
"PASS $count modal cases"
