param([switch]$Baseline)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing,System.Windows.Forms
$bin=Join-Path $PSScriptRoot 'bin'
foreach($n in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $n))
}
$core=Join-Path $bin 'kcs_rccd_core.dll'
if($Baseline){$core=Join-Path $PSScriptRoot 'before\kcs_rccd_core.dll'}
[void][Reflection.Assembly]::LoadFrom($core)
function Assert($ok,$message){if(-not $ok){throw $message}}
function Make-Project($shape,$lap,$location,$scale){
 $p=[kcs_rccd_core.cRccdProjectData]::new()
 $p.foundation_level_mm=-1500
 for($i=1;$i -le 3;$i++){
  $s=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new()
  $s.id=$i; $s.label='Tầng '+$i; $s.level=$i*3900
  $p.stories.Add($s)
 }
 $svc=[kcs_rccd_core.clsRccdColumnService]::new()
 $samples=$null
 Assert ($svc.Create_Sample_Columns($p.stories,[ref]$samples)) ($svc.msg_error -join ';')
 $p.columns.Add($samples[$shape-1])
 $c=$p.drawing_config
 $c.Lap_Type=$lap; $c.Scale_Ele=$scale; $c.Is_Auto_Group=$false
 $c.Lap_Location=$location
 $p.drawing_config=$c
 return $p
}
function Draw($p){
 $svc=[kcs_rccd_core.clsRccdDrawingService]::new()
 $pages=$svc.Build_Drawing_Pages($p)
 Assert ($null -ne $pages -and $pages.Count -gt 0) ($svc.msg_error -join ';')
 return ,$pages
}
$checks=0
foreach($shape in 1..4){foreach($lap in 1,2){foreach($scale in 25,40){
 $p=Make-Project $shape $lap 1 $scale
 $pages=Draw $p
 $json=[Newtonsoft.Json.JsonConvert]::SerializeObject($pages)
 $name="default-$shape-$lap-$scale.json"
 $file=Join-Path $PSScriptRoot $name
 if($Baseline){[IO.File]::WriteAllText($file,$json);continue}
 Assert ($json -ceq [IO.File]::ReadAllText($file)) "Default changed: $name"
 $p.center_longitudinal_bar_notes=$true
 $center=Draw $p
 $midJson=[Newtonsoft.Json.JsonConvert]::SerializeObject($center)
 Assert ($midJson -cne $json) "Position not changed: $name"
 # Only longitudinal annotation objects may move. Steel/concrete/dimensions stay identical.
 $a=@($pages | ForEach-Object {$_} | Where-Object {$_.layer -notin 'SOTHEP','SOTHEP_TEXT','CHI'})
 $b=@($center | ForEach-Object {$_} | Where-Object {$_.layer -notin 'SOTHEP','SOTHEP_TEXT','CHI'})
 Assert ([Newtonsoft.Json.JsonConvert]::SerializeObject($a) -ceq [Newtonsoft.Json.JsonConvert]::SerializeObject($b)) "Geometry changed: $name"
 $checks++
}}}
if($Baseline){'Baseline cases saved';exit}
$store=[kcs_rccd_core.clsRccdProjectFile]::new()
$f=Join-Path $PSScriptRoot 'settings.rccd26'
Assert ($store.Save_Project($f,$p)) ($store.msg_error -join ';')
$loaded=$null
Assert ($store.Load_Project($f,[ref]$loaded)) ($store.msg_error -join ';')
Assert $loaded.center_longitudinal_bar_notes 'Setting not saved'
$j=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($f))
[void]$j.Remove('center_longitudinal_bar_notes')
[IO.File]::WriteAllText($f,$j.ToString())
Assert ($store.Load_Project($f,[ref]$loaded)) ($store.msg_error -join ';')
Assert (-not $loaded.center_longitudinal_bar_notes) 'Old file default failed'
$j['center_longitudinal_bar_notes']=[Newtonsoft.Json.Linq.JValue]::new('invalid')
[IO.File]::WriteAllText($f,$j.ToString())
Assert (-not $store.Load_Project($f,[ref]$loaded)) 'Invalid field accepted'
# Check exact midpoint and straight-bar path using existing engine geometry.
$p=Make-Project 1 1 1 40
$p.center_longitudinal_bar_notes=$true
$engine=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($p)
$flags=[Reflection.BindingFlags]'Instance,NonPublic,Public'
$et=$engine.GetType()
$set=$et.GetMethod('Draw_Main_Column_Unit_Ex_Set_Note_Anchors',$flags)
$get=$et.GetMethod('Draw_Main_Column_Unit_Ex_Get_Note_Level',$flags)
[void]$set.Invoke($engine,@([decimal]725,[decimal]100,[decimal]900,$false))
Assert ($get.Invoke($engine,@([decimal]725,[decimal]10,$false,[decimal]125)) -eq 500) 'Midpoint wrong'
Assert ($get.Invoke($engine,@([decimal]875,[decimal]10,$false,[decimal]125)) -eq 10) 'Missing bar fallback wrong'
"PASS $checks drawing regressions, persistence and midpoint checks"
# Check actual leaders against bar anchorage bounds, with bottom/middle splices and straight starters.
foreach($location in 1,2){foreach($lap in 1,2){
 $p=Make-Project 1 $lap $location 40
 $p.center_longitudinal_bar_notes=$true
 # More steel above produces the straight starter bar X3/X4.
 $r=$p.columns[0].reinforcement[1]
 $bars=$r.bars; $bars.A_Ns_t2+=2; $r.bars=$bars
 $e=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($p)
 $line=$e.Return_Column_Line_Info_by_Column_Story_ID($p.columns[0].id,2)
 $e.Draw_Main_Column_Unit($line,0,0,3900,1)
 $anchors=$e.GetType().GetField('longitudinal_note_anchors',$flags).GetValue($e)
 $starters=$e.GetType().GetField('starter_note_anchors',$flags).GetValue($e)
 Assert ($starters.ContainsKey([decimal]1025)) "Straight starter anchors missing: $location / $lap"
 $straight=@($e.Drawing_Objects | Where-Object {$_.layer -eq 'STEEL' -and $_.GetType().Name -eq 'cSTR_DrawingLine' -and $_.start_point.X -eq 1025 -and $_.end_point.X -eq 1025})
 Assert ($straight.Count -eq 1) 'Straight starter fixture not built'
 $middle=($straight[0].start_point.Y+$straight[0].end_point.Y)/2
 Assert ([Math]::Abs($starters[[decimal]1025].Get_MidPoint().Y-$middle) -lt 0.001) 'Straight starter midpoint not between endpoints'
 foreach($x in $starters.Keys){
  $expected=$starters[$x].Get_MidPoint().Y
  $leader=@($e.Drawing_Objects | Where-Object {$_.layer -eq 'CHI' -and $_.GetType().Name -eq 'cSTR_DrawingLine' -and $_.end_point.X -eq $x -and $_.end_point.Y -eq $_.start_point.Y -and [Math]::Abs($_.end_point.Y-$expected) -lt 0.001})
  Assert ($leader.Count -gt 0) "Straight starter leader missing at midpoint $x / $location / $lap"
 }
 foreach($x in 725,875,1025,1175){
  if(-not $anchors.ContainsKey([decimal]$x)){continue}
  $expected=$anchors[[decimal]$x].Get_MidPoint().Y
  $leaders=@($e.Drawing_Objects | Where-Object {$_.layer -eq 'CHI' -and $_.GetType().Name -eq 'cSTR_DrawingLine' -and $_.end_point.X -eq $x -and $_.end_point.Y -eq $_.start_point.Y -and [Math]::Abs($_.end_point.Y-$expected) -lt 0.001})
  # X3 may also be used for terminating surplus bars; at least main groups are always annotated.
  if($x -le 875){Assert ($leaders.Count -gt 0) "Main leader missing at midpoint $x / $location / $lap"}
 }
}}
'PASS actual bar geometry including straight starters and both splice locations'
$appAssembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
$app=[Windows.Application]::new()
[Windows.Application]::ResourceAssembly=$appAssembly
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
try {
 $view=[kcs_rccd_app.vGeneralSettings]::new($true)
 $combo=$view.FindName('cboLongitudinalNotePosition')
 Assert ($combo.Items.Count -eq 2 -and $combo.SelectedIndex -eq 1) 'Incorrect setting choices'
 $view.Measure([Windows.Size]::new(700,1000))
 $view.Arrange([Windows.Rect]::new(0,0,700,$view.DesiredSize.Height))
 $view.UpdateLayout()
 $content=$view.Content
 $content.Measure([Windows.Size]::new(700,1000))
 $content.Arrange([Windows.Rect]::new(0,0,700,$content.DesiredSize.Height))
 $content.UpdateLayout()
 $width=[int][Math]::Ceiling($content.ActualWidth); $height=[int][Math]::Ceiling($content.ActualHeight)
 $image=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $image.Render($content)
 $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
 $stream=[IO.File]::Create((Join-Path $PSScriptRoot 'general-settings.png'))
 try{$png.Save($stream)}finally{$stream.Dispose()}
 $view.Close()
 foreach($accept in $true,$false){
  $view=[kcs_rccd_app.vGeneralSettings]::new($false)
  $view.Opacity=0; $view.ShowInTaskbar=$false; $view.ShowActivated=$false
  $combo=$view.FindName('cboLongitudinalNotePosition'); $combo.SelectedIndex=1
  $method='Close_Click'; if($accept){$method='Complete_Click'}
  $timer=[Windows.Threading.DispatcherTimer]::new()
  $timer.Interval=[TimeSpan]::FromMilliseconds(50)
  $timer.add_Tick({
   $timer.Stop()
   $view.GetType().GetMethod($method,[Reflection.BindingFlags]'Instance,NonPublic').Invoke($view,@($null,[Windows.RoutedEventArgs]::new()))
  })
  $timer.Start()
  $result=$view.ShowDialog()
  Assert ($result -eq $accept) 'Dialog accept/cancel incorrect'
  Assert ($view.Result_Center_Longitudinal_Bar_Notes -eq $accept) 'Canceled value changed project setting'
 }
 'PASS form resources, choice initialization, save and cancel'
} finally {
 if($null -ne $view){$view.Close()}
 $app.Shutdown()
}
