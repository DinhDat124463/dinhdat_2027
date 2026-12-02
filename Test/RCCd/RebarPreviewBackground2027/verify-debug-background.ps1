$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Debug'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$asm
$app=[Windows.Application]::new(); $app.ShutdownMode='OnExplicitShutdown'
$project=[kcs_rccd_core.cRccdProjectData]::new()
foreach($num in 1,2){
 $s=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new(); $s.id=$num;$s.label="Tầng $num";$s.level=3900*$num
 $project.stories.Add($s)
}
$svc=[kcs_rccd_core.clsRccdColumnService]::new()
$cols=$null
if(!$svc.Create_Sample_Columns($project.stories,[ref]$cols)){throw ($svc.msg_error -join ', ')}
$t=$asm.GetType('kcs_rccd_app.vColumnRebar')
$form=$null
try {
 foreach($batch in @($false,$true)){
  if($batch) {
   $targets=[Collections.Generic.List[Tuple[int,int]]]::new()
   $targets.Add([Tuple]::Create([int]$cols[0].id,1));$targets.Add([Tuple]::Create([int]$cols[0].id,2))
   $form=[Activator]::CreateInstance($t,[object[]]@($cols,$project.stories,$targets,$null,$null))
  }else{$form=[Activator]::CreateInstance($t,[object[]]@($cols[0],$project.stories,$project.stories[1],$null,$null))}
  $form.ShowActivated=$false;$form.ShowInTaskbar=$false;$form.Opacity=0
  $form.Show();$form.UpdateLayout()
  $form.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
  foreach($n in @('btnAutoTies','bdState','lblState')){if($null -ne $form.FindName($n)){throw "Unexpected $n"}}
  $viewport=$form.FindName('sectionPreview')
  if($viewport.ActualHeight -lt 80 -or $viewport.ActualWidth -lt 150 -or !$form.FindName('lblHeader').Text){throw 'Missing section layout'}
  $visHost=$form.FindName('hostSection')
  $visual=[Windows.Media.VisualTreeHelper]::GetChild($visHost,0)
  if([Windows.Media.VisualTreeHelper]::GetDrawing($visual).Bounds.IsEmpty){throw 'Empty section drawing'}
  $notes=$form.FindName('chkShowNotes')
  if ($null -eq $notes) { throw 'Missing notes checkbox' }
  foreach($showNotes in @($false,$true)) {
   $notes.IsChecked=$showNotes
   $form.UpdateLayout()
   $form.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
   if ($viewport.Background.Color.ToString() -ne '#FF0F1B41') { throw 'Unexpected preview brush' }
   $rect=[Windows.Rect]::new(0,0,$viewport.ActualWidth,$viewport.ActualHeight)
   $dv=[Windows.Media.DrawingVisual]::new()
   $ctx=$dv.RenderOpen()
   $ctx.DrawRectangle([Windows.Media.VisualBrush]::new($viewport),$null,$rect)
   $ctx.Close()
   $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new([int][Math]::Ceiling($rect.Width),[int][Math]::Ceiling($rect.Height),96,96,[Windows.Media.PixelFormats]::Pbgra32)
   $bmp.Render($dv)
   $sample=New-Object byte[] 4
   $bmp.CopyPixels([Windows.Int32Rect]::new(8,8,1,1),$sample,4,0)
   if (($sample -join ',') -ne '65,27,15,255') { throw "Unexpected pixel $sample" }
   Write-Output "PASS batch=$batch notes=$showNotes pixel=#0F1B41"
  }
  if(!$batch) {
   foreach($name in @('radToolHook','radToolClosed','radToolDelete')){
    $tool=$form.FindName($name)
    if(!$tool.IsVisible){throw "Missing $name"}
    $tool.IsChecked=$true
    if(!$form.FindName('lblTieHint').Text){throw 'No tool hint'}
   }
   $form.FindName('radToolHook').IsChecked=$true
   $target=$form.FindName('borMain')
   $size=[Windows.Rect]::new(0,0,$target.ActualWidth,$target.ActualHeight)
   $view=[Windows.Media.DrawingVisual]::new()
   $dc=$view.RenderOpen();$dc.DrawRectangle([Windows.Media.VisualBrush]::new($target),$null,$size);$dc.Close()
   $image=[Windows.Media.Imaging.RenderTargetBitmap]::new([int][Math]::Ceiling($size.Width),[int][Math]::Ceiling($size.Height),96,96,[Windows.Media.PixelFormats]::Pbgra32)
   $image.Render($view)
   $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
   $file=[IO.File]::Create((Join-Path $PSScriptRoot 'bo-tri-cot-thep.png'))
   try{$encoder.Save($file)}finally{$file.Dispose()}
  }
  $form.Close();$form=$null
 }
 'PASS single and batch rebar editor, section drawing, manual tool selection and hints'
}finally{if($form){$form.Close()}; $app.Shutdown()}