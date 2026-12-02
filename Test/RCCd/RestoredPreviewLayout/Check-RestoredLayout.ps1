$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin=Join-Path $PSScriptRoot 'bin'
foreach($lib in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')){ [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib)) }
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$asm
$app=[Windows.Application]::new()
$app.ShutdownMode='OnExplicitShutdown'
$w=$null
try{
    $w=[Activator]::CreateInstance($asm.GetType('kcs_rccd_app.MainWindow'))
    $w.WindowState='Normal'
    $w.Width=1440
    $w.Height=850
    $w.ShowActivated=$false
    $w.ShowInTaskbar=$false
    $w.Opacity=0
    $w.Show()
    $w.UpdateLayout()
    $w.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
    $flags=[Reflection.BindingFlags]'Instance,NonPublic'
    $w.GetType().GetMethod('Reset_Preview',$flags).Invoke($w,$null)
    $names=$w.GetType().GetField('preview_column_name_targets',$flags).GetValue($w)
    $targets=$w.GetType().GetField('preview_section_targets',$flags).GetValue($w)
    $vp=$w.GetType().GetField('preview_viewport',$flags).GetValue($w)
    if($names.Count -lt 1){throw 'Missing column names'}
    foreach($n in $names){if($n.Item2.Top -lt $vp.ScreenHeight){throw 'Column name not below plot'}}
    $offsets=@($targets | Where-Object {$_.Item2 -eq 0})
    if(!$offsets.Count -or $offsets[0].Item3.Bottom -ge $vp.ScreenHeight){throw 'Offset missing in drawing'}
    if($w.FindName('borDrawingModeBadge').HorizontalAlignment -ne 'Right'){throw 'Badge misplaced'}
    if($w.FindName('drawingOutput').ToolTip){throw 'Dossier tooltip has reappeared'}
    'PASS old layout: bottom column names, drawing offsets, right badge, dossier tooltip removed.'
} finally { if($w){$w.Close()};$app.Shutdown() }