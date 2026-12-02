param([ValidateSet('ODA','AutoCAD2023')][string]$Mode='ODA')
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot "$Mode\bin"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
Set-Location $bin
foreach($name in 'kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$assemblyName='kcs_sanhop_app.exe';if($Mode-eq 'AutoCAD2023'){$assemblyName='kcs_sanhop_oda.dll'}
if($Mode-eq 'AutoCAD2023'){
 $cadDirectory='C:\Program Files\Autodesk\AutoCAD 2023'
 $env:PATH=$cadDirectory+';'+$env:PATH
 foreach($cadLibrary in 'AcCoreMgd.dll','AcDbMgd.dll','AcMgd.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $cadDirectory $cadLibrary))}
}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin $assemblyName))
$type=$assembly.GetType('kcs_sanhop_app.ucDrawingSetupEditor',$true)
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$constructor=@($type.GetConstructors()|Where-Object {$_.GetParameters().Count-eq 7})[0]
$refresh=$type.GetMethod('Refresh_Drawing_Setup',$flags)
$titleField=$type.GetField('titleBlock',$flags)
$document=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$title=[Newtonsoft.Json.JsonConvert]::DeserializeObject($document['TitleBlock'].ToString(),[kcs_sanhop_core.cSTR_TitleBlockData])
$grids=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Grid]]::new()
$results=[Collections.Generic.List[object]]::new()
function Check([string]$name,[bool]$ok){if(-not $ok){throw "FAIL: $name"};$results.Add([pscustomobject]@{Name=$name;Passed=$true})}
function New-Editor($titleData,[bool]$isTitle,[int]$scale){return $constructor.Invoke([object[]]@($isTitle,$titleData,$grids,'',$scale,$null,$null))}
function Render-Preview($preview,[string]$filename){
 $preview.UpdateLayout();$preview.Draw($true)
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new([int][math]::Ceiling($preview.ActualWidth),[int][math]::Ceiling($preview.ActualHeight),96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($preview)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $stream=[IO.File]::Create((Join-Path $PSScriptRoot $filename))
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($title)
$view=New-Editor $title $true 75
$view.Measure([Windows.Size]::new(2600,1100));$view.Arrange([Windows.Rect]::new(0,0,2600,1100));$view.UpdateLayout()
$preview=$view.FindName('preview')
[void]$refresh.Invoke($view,[object[]]@($true))
Check 'Real editor uses fractional source-to-paper scale' ([math]::Abs([double]$preview.SYS_Viewport.DrawingScale-429.0/420)-lt 0.000001)
$penMethod=[kcs_drawingvisual.KCS_DrawingVisual].GetMethod('GetCachedPen',$flags)
$line=@($preview.SYS_DrawingObjectData|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine]})[0]
$pen=$penMethod.Invoke($preview.SYS_DrawingVisual,[object[]]@($line.PSObject.BaseObject,$preview.SYS_Viewport.DrawingScale))
Check 'Rendered line width is about 0.133 source mm' ([math]::Abs($pen.Thickness-0.132785714285714)-lt 0.000001)
Render-Preview $preview "preview-after-$Mode.png"
# Reproduce prior display on the same real control, then exercise refresh/cache reset.
$preview.config_DrawingScale=75;$preview.Draw($false)
$oldPen=$penMethod.Invoke($preview.SYS_DrawingVisual,[object[]]@($line.PSObject.BaseObject,$preview.SYS_Viewport.DrawingScale))
Check 'Prior display reproduces 9.75 mm strokes' ([math]::Abs($oldPen.Thickness-9.75)-lt 0.000001)
Render-Preview $preview "preview-before-$Mode.png"
[void]$refresh.Invoke($view,[object[]]@($false))
$newPen=$penMethod.Invoke($preview.SYS_DrawingVisual,[object[]]@($line.PSObject.BaseObject,$preview.SYS_Viewport.DrawingScale))
Check 'Refresh invalidates old thick pen cache' ([math]::Abs($newPen.Thickness-0.132785714285714)-lt 0.000001)
# New source at half scale and subsequent page change, on the same editor.
$clone=[Newtonsoft.Json.JsonConvert]::DeserializeObject($before,[kcs_sanhop_core.cSTR_TitleBlockData])
$clone.SourceBounds.X2=$clone.SourceBounds.X1+210
$titleField.SetValue($view,$clone);[void]$refresh.Invoke($view,[object[]]@($false))
Check 'Source smaller than paper retains scale 0.5' ($preview.SYS_Viewport.DrawingScale-eq 0.5D)
$clone.Config.outer_frame.X2=$clone.Config.outer_frame.X1+297
[void]$refresh.Invoke($view,[object[]]@($false))
Check 'Paper size update recalculates fractional scale' ([math]::Abs([double]$preview.SYS_Viewport.DrawingScale-210.0/297)-lt 0.000001)
$view100=New-Editor $title $true 100
Check 'Title preview independent of plan scale 100' ($view100.FindName('preview').SYS_Viewport.DrawingScale-eq (429D/420D))
$empty=New-Editor $null $true 75
Check 'Empty title preview uses positive unit scale' ($empty.FindName('preview').SYS_Viewport.DrawingScale-eq 1)
$grid=New-Editor $null $false 75
Check 'Grid editor keeps plan scale 75' ($grid.FindName('preview').SYS_Viewport.DrawingScale-eq 75 -and $grid.FindName('preview').config_DrawingScale-eq 75)
Check 'Persisted title data is unchanged' ($before-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($title))
[pscustomobject]@{Host=$Mode;Passed=$results.Count;Cases=$results;BeforeThickness=$oldPen.Thickness;AfterThickness=$newPen.Thickness}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $PSScriptRoot "test-$Mode.json") -Encoding UTF8
Get-Content -Raw (Join-Path $PSScriptRoot "test-$Mode.json")