$ErrorActionPreference='Stop'
$testRoot='D:\dinhdat_2027\Test\RCCd\DossierZoomAll2027'
$testBin=Join-Path $testRoot 'bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $testBin $name))
}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $testBin 'kcs_rccd_app.exe'))
[System.Windows.Application]::ResourceAssembly=$assembly
$application=[System.Windows.Application]::new()
$application.ShutdownMode=[System.Windows.ShutdownMode]::OnExplicitShutdown
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$window=$null
function Switch-Mode {
    $task=$window.GetType().GetMethod('Change_Drawing_Mode_Ex_Apply',$flags).Invoke($window,$null)
    $watch=[Diagnostics.Stopwatch]::StartNew()
    while(-not $task.IsCompleted) {
        if($watch.Elapsed.TotalSeconds -gt 30) {throw 'Mode switch timed out.'}
        $window.Dispatcher.Invoke([Action]{},[System.Windows.Threading.DispatcherPriority]::ApplicationIdle)
    }
    [void]$task.GetAwaiter().GetResult()
    $window.UpdateLayout()
}
function Check-FullExtent($description) {
    if(-not [bool]$window.GetType().GetField('is_drawing_mode',$flags).GetValue($window)) {throw 'Dossier mode did not open.'}
    $viewport=$drawing.SYS_Viewport
    $expected=[kcs_drawingvisual.KCS_Viewport2D]::new()
    $expected.ScreenWidth=$viewport.ScreenWidth
    $expected.ScreenHeight=$viewport.ScreenHeight
    $expected.DrawingScale=$viewport.DrawingScale
    $expected.ZoomExtents($drawing.SYS_DrawingObjectData)
    foreach($property in @('Scale','CenterX','CenterY')) {
        $tolerance=[Math]::Max(1,[Math]::Abs($expected.$property))*0.00000001
        if([Math]::Abs($viewport.$property-$expected.$property) -gt $tolerance) {throw ($description+': '+$property+' does not fit all drawing objects.')}
    }
    [pscustomobject]@{Case=$description;Scale=$viewport.Scale;CenterX=$viewport.CenterX;CenterY=$viewport.CenterY} | ConvertTo-Json -Compress
}
try {
    $window=[Activator]::CreateInstance($assembly.GetType('kcs_rccd_app.MainWindow'))
    $window.WindowState=[System.Windows.WindowState]::Normal
    $window.ShowActivated=$false
    $window.ShowInTaskbar=$false
    $window.Opacity=0
    $window.Show()
    $window.UpdateLayout()
    $window.Dispatcher.Invoke([Action]{},[System.Windows.Threading.DispatcherPriority]::ApplicationIdle)
    [void][Reflection.Assembly]::LoadFrom((Join-Path $testBin 'kcs_rcb_core.dll'))
    $fixture=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText('D:\dinhdat_2027\Test\RCCd\TitleSheets2027\fixtures\Hai-to-co-ten-va-so.rcb26'))
    $title=[Newtonsoft.Json.JsonConvert]::DeserializeObject($fixture['TitleBlock'].ToString(),[kcs_rcb_core.cSTR_RCB_TitleBlockData])
    $title.FrameScale=25
    $columns=$window.GetType().GetField('project_columns',$flags).GetValue($window)
    $seed=$columns[0]
    for($i=0;$i -lt 12;$i++){
        $copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($seed),$seed.GetType())
        $copy.id=100+$i
        $copy.label='ZOOM-'+$i
        $columns.Add($copy)
    }
    $window.GetType().GetField('project_title',$flags).SetValue($window,$title)
    $configField=$window.GetType().GetField('project_draw_config',$flags)
    $config=$configField.GetValue($window)
    $config.Draw_Method=[rccd_common.clsSYS_VAR]::SYS_ID_DRAW_METHOD_02_BY_COMLUMN
    $config.Is_Auto_Group=$false
    $configField.SetValue($window,$config)
    $drawing=$window.FindName('drawingOutput')
    $cacheField=$window.GetType().GetField('drawing_output',$flags)
    Switch-Mode
    $cache=$cacheField.GetValue($window)
    if($cache.Pages.Count -lt 2) {throw 'Multiple drawing pages were not generated.'}
    Check-FullExtent 'First entry: all horizontal pages'
    $drawing.SYS_Viewport.Scale*=4
    $drawing.SYS_Viewport.CenterX+=2000
    $drawing.SYS_Viewport.CenterY-=1300
    $drawing.Draw($false)
    Switch-Mode
    Switch-Mode
    if(-not [Object]::ReferenceEquals($cache,$cacheField.GetValue($window))) {throw 'Unchanged project unexpectedly rebuilt its drawing cache.'}
    Check-FullExtent 'Cached re-entry after zoom and pan'
    $window.FindName('cboDrawingLayout').SelectedIndex=1
    $watch=[Diagnostics.Stopwatch]::StartNew()
    while([bool]$window.GetType().GetField('is_changing_drawing_mode',$flags).GetValue($window)) {
        if($watch.Elapsed.TotalSeconds -gt 30) {throw 'Layout change timed out.'}
        $window.Dispatcher.Invoke([Action]{},[System.Windows.Threading.DispatcherPriority]::ApplicationIdle)
    }
    if(-not [bool]$window.GetType().GetField('drawing_layout_vertical',$flags).GetValue($window)) {throw 'Vertical layout was not applied.'}
    $drawing.SYS_Viewport.Scale*=3
    $drawing.SYS_Viewport.CenterX-=1700
    $drawing.SYS_Viewport.CenterY+=1500
    $drawing.Draw($false)
    Switch-Mode
    Switch-Mode
    Check-FullExtent 'Cached re-entry: all vertical pages'
    if(-not [Object]::ReferenceEquals($cache,$cacheField.GetValue($window))) {throw 'Vertical cached re-entry rebuilt the drawing.'}
    'PASS: first entry and repeated entry fit all pages, while retaining the existing drawing cache.'
} finally {
    if($null -ne $window) {$window.Close()}
    $application.Shutdown()
}