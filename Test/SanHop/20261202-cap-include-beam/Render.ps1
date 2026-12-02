param([string]$Bin)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
foreach($phase in 'before','after-AutoCAD2023'){
 $building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot "$phase.sanhop")),[kcs_sanhop_core.cSTR_SanHopBuilding])
 $p=($building.Floors|Where-Object Name -eq 'Tầng 5').Plan
 $errors=[Collections.Generic.List[string]]::new();$joints=[Collections.Generic.HashSet[int]]::new()
 $names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($p.Beams,$p.Columns,'D5',$errors,[ref]$joints)
 $openings=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
 $boundaries=[kcs_sanhop_core.molFunc_PlanEditing]::Get_Beam_Visible_Boundaries($openings,'','KCS_CHI','',$p.LoweredRegions,$p.Slabs,$errors,$p.Beams,$p.Columns)
 $beams=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($p.Beams,0,50,$boundaries,$names,$true,$joints)
 $columns=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($p.Columns,0)
 $scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan([kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.SourceObjects),$beams,$columns)
 $caps=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($cap in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.ColumnCaps)){$caps.Add($cap)}
 $scene.AddRange([kcs_sanhop_core.molFunc_ColumnCap]::Draw_Mu_Ex_Render($caps))
 if($errors.Count){throw ($errors -join '; ')}
 $view=[kcs_drawingvisual.ctrDrawingVisual]::new();$view.config_DrawingScale=50
 $view.Measure([Windows.Size]::new(1200,640));$view.Arrange([Windows.Rect]::new(0,0,1200,640));$view.UpdateLayout()
 $view.Set_DrawingObjectData($scene);$view.Draw($true);$view.UpdateLayout()
 $view.Zoom_Window(19154200,-339500,19158600,-337100,35);$view.Draw($false);$view.UpdateLayout()
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1200,640,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($view)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $path=Join-Path $PSScriptRoot "floor5-$phase.png";$stream=[IO.File]::Create($path);try{$encoder.Save($stream)}finally{$stream.Dispose()}
 Write-Output $path
}