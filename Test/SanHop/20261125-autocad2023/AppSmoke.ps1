
$ErrorActionPreference = 'Stop'
$run = 'D:\dinhdat_2027\Test\SanHop\20261125-autocad2023'
$bin = Join-Path $run 'AppOnly\bin'
[void][IO.Directory]::CreateDirectory($bin)
Get-ChildItem (Join-Path $run 'ODA\bin') -File | Where-Object { $_.Extension -in '.dll','.exe','.config' -and $_.Name -notmatch 'oda|Teigha|Ac.*Mgd|Autodesk' } | Copy-Item -Destination $bin
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
Set-Location $bin
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sanhop_app.exe'))
$core = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sanhop_core.dll'))
$common = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_common.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_drawingvisual.dll'))
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$type = $assembly.GetType('kcs_sanhop_app.MainWindow',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$constructor = $type.GetConstructor($flags,$null,[Type[]]@([string],[bool]),$null)
$view = $constructor.Invoke([object[]]@([string](Join-Path $run 'app-layers.json'),[bool]$false))
$root = $view.Content
$root.Measure([Windows.Size]::new(1280,760))
$root.Arrange([Windows.Rect]::new(0,0,1280,760))
$root.UpdateLayout()
$bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(1280,760,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($root)
$encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$stream = [IO.File]::Create((Join-Path $run 'app-ui.png'))
try {$encoder.Save($stream)} finally {$stream.Dispose()}
$errors = [Collections.Generic.List[string]]::new()
$loader = $assembly.GetType('kcs_sanhop_app.molDrawing_Host',$true)
$method = $loader.GetMethod('Load_Drawing_Host',[Reflection.BindingFlags]'Static,Public,NonPublic')
$loaderArgs = New-Object object[] 1
$loaderArgs[0] = $errors
$hostResult = $method.Invoke($null,$loaderArgs)
if ($null -ne $hostResult -or $errors.Count -eq 0) { throw 'Missing ODA adapter not handled' }
if ([AppDomain]::CurrentDomain.GetAssemblies().GetName().Name -contains 'kcs_common_oda') { throw 'ODA unexpectedly loaded' }
$errors.Clear()
$project = [Activator]::CreateInstance($core.GetType('kcs_sanhop_core.cSTR_SanHopProject',$true))

$module = $core.GetType('kcs_sanhop_core.molFunc_Project',$true)
$path = Join-Path $run 'app-project.sanhop'
if (-not $module.GetMethod('Save_Project').Invoke($null,@([string]$path,$project,$errors))) { throw ($errors -join '; ') }
$arguments = [object[]]@([string]$path,$null,$errors,$false)
$restored = $module.GetMethod('Load_Project').Invoke($null,$arguments)
if ($null -eq $restored -or $errors.Count -gt 0) { throw ('Reload failed: '+($errors -join '; ')) }
@('PASS: App MainWindow and XAML resources instantiated without ODA','PASS: Missing adapter returns contract error','PASS: No ODA runtime loaded','PASS: Project saved/reopened','ALL PASS') | Set-Content (Join-Path $run 'app-smoke.log')
