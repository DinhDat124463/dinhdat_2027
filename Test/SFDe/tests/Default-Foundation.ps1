$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework
$bin='D:\dinhdat_2027\Test\SFDe\builds\Debug-FloorEditor'
$resolve=[ResolveEventHandler]{param($s,$e) $p=Join-Path $bin (([Reflection.AssemblyName]$e.Name).Name+'.dll');if(Test-Path $p){return [Reflection.Assembly]::LoadFrom($p)};return $null}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolve)
foreach($dep in @('kcs_common','Newtonsoft.Json','kcs_drawingvisual','kcs_sfde_core','kcs_sfd_common')){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($dep+'.dll')))}
$config=[kcs_sfde_core.clsSYS_VAR+cSTR_Config_Settings]::new();$config.Set_Default()
$model=[kcs_sfde_core.clsSFDe_Project]::Create_Default_Model($config)
$shared=[kcs_sfd_common.clsSYS_VAR+STR_SFD_Section]::new();$shared.Set_Default()
if($model.FoundationSlab.Bm -ne $shared.Bm -or $model.FoundationSlab.H1 -ne $shared.H1 -or $model.FoundationSlab.H2 -ne $shared.H2){throw 'Slab default mismatch'}
foreach($span in $model.List_Beam){if($span.Section.B -ne $shared.Bd -or $span.Section.H -ne $shared.Hd){throw 'Rib default mismatch'}}
$result=$null;$errors=$null
$notes=[kcs_sfde_core.cSTR_RBS_NoteSettingsFile]::new()
if(-not [kcs_sfde_core.clsFunc_SFDe]::Try_Render_Beam($model,$config,$notes,[ref]$result,[ref]$errors,$null)){throw ($errors -join ', ')}
$hoops=@($result.Sections | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingStructureElement_Stirrup_Round]})
if($hoops.Count -lt 2){throw 'Missing rib stirrup in normal section or slab detail'}
foreach($hoop in $hoops){if($hoop.info.Fi -ne 8){throw 'Unexpected default stirrup diameter'}}
foreach($span in $model.List_Beam){
    if(-not $span.StirrupSettings.Enabled -or $span.StirrupZones.Count -eq 0){throw 'Missing default stirrup zones'}
    $spacings=@($span.StirrupZones | ForEach-Object {$_.Info.A})
    if($spacings -notcontains 150 -or $spacings -notcontains 200){throw 'Wrong default stirrup spacing'}
}
$data=$result.SectionPreviewDrawing
if($data.Count -eq 0){throw 'No sections rendered'}
$labels=@($result.Sections|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]}|ForEach-Object {$_.text_string})
if(-not ($labels -match 'CẤU TẠO BẢN MÓNG')){throw 'Slab detail missing'}
if(-not ($labels -match 'ĐAI SƯỜN MÓNG')){throw 'Stirrup detail note missing'}
[Windows.Application]::new()|Out-Null
$view=[kcs_drawingvisual.ctrDrawingVisual]::new()
$view.Width=1800;$view.Height=1000;$view.Measure([Windows.Size]::new(1800,1000));$view.Arrange([Windows.Rect]::new(0,0,1800,1000));$view.UpdateLayout()
$view.SYS_Viewport.ScreenWidth=1800;$view.SYS_Viewport.ScreenHeight=1000;$view.config_DrawingScale=25
$view.Set_DrawingObjectData($data);$view.Draw($true)
$view.Export_PNG('D:\dinhdat_2027\Test\SFDe\artifacts\default-foundation-sections.png')
'PASS: shared defaults, all span sections, full beam renderer and foundation slab detail'

$assembly=[kcs_sfde_core.clsFunc_SFDe].Assembly
$helper=$assembly.GetType('kcs_sfde_core.molFunc_RBS').GetMethod('Draw_Foundation_Slab_Ex_Draw_Border',[Reflection.BindingFlags]'Static,NonPublic,Public')
$group=[kcs_sfde_core.clsSYS_VAR+cSTR_SFDe_Section_Group]::new()
$group.FoundationSlab=$model.FoundationSlab
$group.DrawingInfo=[kcs_sfde_core.cSTR_RBS_Section_Info]::new()
$group.DrawingInfo.Section.B=300
$group.DrawingInfo.Section.H=600
$group.DrawingInfo.DrawingConfig.DrawScale=25
foreach($alignment in @('Centered','LeftEdgeFlush','RightEdgeFlush')){
    $group.FoundationSlab.Alignment=[Enum]::Parse([kcs_sfde_core.clsSYS_VAR+ENUM_SFDe_FoundationAlignment],$alignment)
    foreach($slope in @(0,150)){
        $group.FoundationSlab.H2=$slope
        $drawing=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
        [void]$helper.Invoke($null,@($drawing,$group))
        $outlines=@($drawing|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] -and $_.layer.ToString() -eq 'BORDER'})
        if($outlines.Count -ne 2){throw 'Wrong contour count'}
        $widths=@($outlines|ForEach-Object {$xs=@($_.points|ForEach-Object {$_.X});($xs|Measure-Object -Maximum).Maximum-($xs|Measure-Object -Minimum).Minimum})
        if($widths[0] -ne 1200 -or $widths[1] -ne 1400){throw 'Wrong footing or blinding width'}
        $dimValues=@($drawing|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]}|ForEach-Object {$_.text_string})
        if($dimValues -notcontains '1200' -or $dimValues -notcontains '600'){throw 'Wrong native dimensions'}
    }
}
'PASS: six contour cases covering centered/edge-flush and flat/sloping foundations'

