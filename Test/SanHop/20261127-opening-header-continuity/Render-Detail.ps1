param([string]$BinDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$floor=@($doc['Floors']|Where-Object {[string]$_['Name']-eq 'Tầng 6'})[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$errors=[Collections.Generic.List[string]]::new();$method=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',[Reflection.BindingFlags]'Static,NonPublic,Public')
$updated=$method.Invoke($null,[object[]]@($plan,$true,$errors,$null));if($errors.Count-gt 0){throw ($errors-join '; ')}
$joints=[Collections.Generic.HashSet[int]]::new();$names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($updated.Beams,$updated.Columns,'D',$errors,[ref]$joints)
$openings=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($updated.StructuralOpenings)
$boundaries=[kcs_sanhop_core.molFunc_PlanEditing]::Get_Beam_Visible_Boundaries($openings,'','KCS_CHI','',$updated.LoweredRegions,$updated.Slabs,$errors,$updated.Beams,$updated.Columns)
$beamDrawing=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($updated.Beams,0,75,$boundaries,$names,$true,$joints)
$source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($updated.SourceObjects)
$columns=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($updated.Columns,0)
$scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan($source,$beamDrawing,$columns)
$view=[kcs_drawingvisual.ctrDrawingVisual]::new();$view.config_DrawingScale=75;$view.Measure([Windows.Size]::new(1600,900));$view.Arrange([Windows.Rect]::new(0,0,1600,900));$view.UpdateLayout();$view.Set_DrawingObjectData($scene);$view.Draw($true);$view.UpdateLayout()
$view.Zoom_Window(19153300,-363500,19159300,-359700,35);$view.Draw($false);$view.UpdateLayout();$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1600,900,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($view)
$encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'floor6-detail-after.png'));try{$encoder.Save($stream)}finally{$stream.Dispose()}
Write-Output "Rendered current floor: $($updated.Beams.Count) beams; errors=$($errors.Count)"