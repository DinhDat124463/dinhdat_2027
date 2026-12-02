$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$bin=Join-Path $root 'bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$asm
$app=[Windows.Application]::new()
$app.ShutdownMode='OnExplicitShutdown'
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
function Field($name) { ,$w.GetType().GetField($name,$flags).GetValue($w) }
function Call($name,[object[]]$params) { $w.GetType().GetMethod($name,$flags).Invoke($w,$params) }
function Glyphs($drawing) {
    if($drawing -is [Windows.Media.DrawingGroup]) {
        foreach($child in $drawing.Children){ Glyphs $child }
    } elseif($drawing -is [Windows.Media.GlyphRunDrawing]){
        $g=$drawing.GlyphRun
        $value=-join $g.Characters
        if(!$value) {
            $chars=foreach($glyph in $g.GlyphIndices) { $char=$g.GlyphTypeface.CharacterToGlyphMap.GetEnumerator() | Where-Object Value -eq $glyph | Select-Object -First 1; if($char){[char]$char.Key} }
            $value=-join $chars
        }
        [pscustomobject]@{Text=$value;X=$g.BaselineOrigin.X;Y=$g.BaselineOrigin.Y;Color=$drawing.ForegroundBrush.ToString()}
    }
}
function Read-Glyphs($visualName) {Glyphs ([Windows.Media.VisualTreeHelper]::GetDrawing((Field $visualName)))}
function Save-Preview {
    $target=$w.FindName('borDrawing')
    $size=[Windows.Rect]::new(0,0,$target.ActualWidth,$target.ActualHeight)
    $v=[Windows.Media.DrawingVisual]::new()
    $dc=$v.RenderOpen()
    $dc.DrawRectangle($target.Background,$null,$size)
    $dc.DrawRectangle([Windows.Media.VisualBrush]::new($target),$null,$size)
    $dc.Close()
    $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new([int]$size.Width,[int]$size.Height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($v)
    $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $file=[IO.File]::Create((Join-Path $root 'mat-dung-loai-cot.png'))
    try{$enc.Save($file)}finally{$file.Dispose()}
}
try {
    $w=[Activator]::CreateInstance($asm.GetType('kcs_rccd_app.MainWindow'))
    $w.WindowState='Normal'; $w.Width=1620; $w.Height=850
    $w.ShowActivated=$false; $w.ShowInTaskbar=$false; $w.Opacity=0
    $w.Show(); $w.UpdateLayout()
    $w.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
    $cols=Field 'project_columns'; $stories=Field 'project_stories'
    if($stories.Count -ne 4 -or $cols.Count -lt 2) {throw 'Missing sample columns or stories'}
    Call 'Reset_Preview' @()
    $headers=@(Read-Glyphs 'preview_column_visual')
    $txt=$headers.Text -join ''
    foreach($name in @('Cột chữ nhật','Cột tròn')){if(!$txt.Contains($name)){throw "Missing header $name [$txt]"}}
    $scene=@(Read-Glyphs 'preview_scene_visual')
    if(@($scene|Where-Object {$_.Text -match 'Cột chữ nhật|Cột tròn'}).Count){throw 'Uniform type repeated in body'}
    'PASS uniform types in header only'
    $targets=[Collections.Generic.List[Tuple[int,int]]]::new()
    foreach($idx in 0,1){ $targets.Add([Tuple]::Create([int]$cols[1].id,[int]$stories[$idx].id)) }
    $svc=[kcs_rccd_core.clsRccdBatchEditService]::new()
    $updated=$null
    if(!$svc.Apply_Sections($cols,$stories,$targets,1,'500','250',[ref]$updated)){throw ($svc.msg_error -join '; ')}
    $cols[1]=$updated[1]
    Call 'Draw_Preview' @()
    $h=@(Read-Glyphs 'preview_column_visual')
    if(($h.Text -join '').Contains('Cột tròn')){throw 'Mixed column still has uniform header'}
    $scene=@(Read-Glyphs 'preview_scene_visual')
    $mixed=@($scene|Where-Object {$_.Text.Trim() -in @('Cột chữ nhật','Cột tròn')})
    if($mixed.Count -ne 2){throw ('Expected two labels: '+($scene.Text -join '|'))}
    $view=Field 'preview_viewport'
    foreach($item in $mixed){
        $idx=0
        if($item.Text.Trim() -eq 'Cột tròn'){$idx=2; if($item.Color -ne $w.FindResource('KCS_WarningLightColor').ToString()){throw 'Transition color incorrect'}}
        $lower=(Field 'project_foundation_level')
        if($idx){$lower=$stories[$idx-1].level}
        $top=$view.WorldToScreen([Windows.Point]::new(0,$stories[$idx].level)).Y
        $bottom=$view.WorldToScreen([Windows.Point]::new(0,$lower)).Y
        if($item.Y -lt $top -or $item.Y -gt $bottom){throw ('Wrong story for '+$item.Text)}
    }
    $sectionTargets=Field 'preview_section_targets'
    $nameTargets=Field 'preview_column_name_targets'
    $dim=@($sectionTargets|Where-Object {$_.Item1 -eq $cols[0].id -and $_.Item2 -gt 0})[0]
    $offset=@($sectionTargets|Where-Object {$_.Item1 -eq $cols[0].id -and $_.Item2 -eq 0})[0]
    $name=@($nameTargets|Where-Object {$_.Item1 -eq $cols[0].id})[0]
    if(!$dim -or !$offset -or !$name -or $name.Item2.Bottom -gt 42 -or $offset.Item3.Bottom -gt 42 -or $name.Item2.IntersectsWith($offset.Item3) -or $dim.Item3.Top -lt 42){throw 'Invalid header/dimension hit bounds'}
    $rebar=Field 'preview_rebar_targets'
    if(!@($rebar|Where-Object {$_.Item1 -eq $cols[0].id -and $_.Item2 -eq $dim.Item2}).Count){throw 'Missing cross-section target'}
    Save-Preview
    $point=[Windows.Point]::new($name.Item2.Left+4,$name.Item2.Top+$name.Item2.Height/2)
    if(!(Call 'Edit_Preview_Column_Name' @($point)) -or $w.FindName('txtPreviewColumnName').Text -ne $cols[0].label){throw 'Column name editor did not open'}
    Call 'Close_Preview_Column_Name_Editor' @()
    $view.CenterY+=6000
    Call 'Draw_Preview' @()
    $panned=@(Read-Glyphs 'preview_scene_visual')
    if(@($panned|Where-Object {$_.Text.Trim() -eq 'Cột tròn' -and $_.Color -eq $w.FindResource('KCS_WarningLightColor').ToString()}).Count -ne 1){throw 'Incorrect transition after pan'}
    'PASS mixed types on floors 1 and 3 only, transition color, pan, header edit, dimensions and rebar hits'
} finally { if($w){$w.Close()}; $app.Shutdown() }
