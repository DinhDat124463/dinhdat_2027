try {
$ErrorActionPreference = 'Stop'
$testRoot = Split-Path -Parent $PSCommandPath
Set-Location "$testRoot\bin"
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('kcs_common','kcs_common_wpf','kcs_drawingvisual','kcs_rcb_core','kcs_sanhop_core')) {
    [void][Reflection.Assembly]::LoadFrom("$testRoot\bin\$name.dll")
}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
[kcs_rcb_core.clsRCB_BarCapacity]::RefreshSharedConfiguration()
$settings = [kcs_common.clsSYS_TYPE]::SYS_Design_Config
$beamConfig = $settings.BeamDesign_Config
$beamConfig.BarCapacity_isFreeMode = $true
$settings.BeamDesign_Config = $beamConfig
[kcs_common.clsSYS_TYPE]::SYS_Design_Config = $settings
[kcs_common.clsSYS_TYPE]::Add_Row_BarCapacity_Free_BarNum(0,300,[kcs_common.clsSYS_TYPE+ENUM_Beam_Bar_Loc]::I_BAR,4)
[kcs_rcb_core.clsRBS_NoteSettingsStore].GetField('Active_Editor_File',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,"$testRoot\notes.json")
$errors = New-Object 'System.Collections.Generic.List[string]'
$beam = New-Object 'kcs_common.clsSYS_TYPE+cSTR_Model_Beam'
$beam.id = 1
$beam.section.b = 300
$beam.section.h = 500
$beam.epoint.X = 4200
$core = [kcs_sanhop_core.molFunc_BeamSection]
$convert = $core.GetMethod('Convert_Beam_To_Rbs',[Reflection.BindingFlags]'Static,NonPublic')
$input = $convert.Invoke($null,@($beam.PSObject.BaseObject,'D2-1',1,25,'3.3',$errors.PSObject.BaseObject))
function Assert($condition,$message) { if (-not $condition) { throw $message } }
Assert ($input.Section.B -eq 300 -and $input.Section.H -eq 500 -and $input.Length -eq 4200) 'Geometry mapping'
Assert ($input.SectionCount -eq 1 -and $input.Quantity -eq 1) 'Section and member counts'
Assert ($input.Rebar.TopLayers[0].Quantity -eq 4 -and $input.Rebar.BottomLayers[0].Quantity -eq 4) 'Configured bar quantity'
foreach ($layer in @($input.Rebar.TopLayers) + @($input.Rebar.BottomLayers)) { Assert ($layer.Diameter -eq 18) 'Longitudinal diameter' }
Assert ($input.Stirrup.Main.Diameter -eq 6 -and $input.Stirrup.Additional.Diameter -eq 6) 'Stirrup diameter'
$bounds = [Windows.Rect]::Empty
$drawing = [kcs_sanhop_core.molFunc_BeamSection]::Build_Beam_Section($beam,'D2-1',1,25,'3.3',$errors,[ref]$bounds)
Assert ($null -ne $drawing -and $drawing.Count -gt 0) ('Render failed: ' + ($errors -join '; '))
Write-Output ('Rendered objects=' + $drawing.Count)
$beam.radius = 1000
$invalid = [kcs_sanhop_core.molFunc_BeamSection]::Build_Beam_Section($beam,'D2-1',1,25,'3.3',$errors,[ref]$bounds)
Assert ($null -eq $invalid -and $errors.Count -gt 0) 'Curved beam validation'
$beam.radius = 0
$beam.section.b = 0
$invalid = [kcs_sanhop_core.molFunc_BeamSection]::Build_Beam_Section($beam,'D2-1',1,25,'3.3',$errors,[ref]$bounds)
Assert ($null -eq $invalid -and $errors.Count -eq 1) 'Validation clears previous errors'
'PASS: geometry, configured main quantities, all longitudinal diameters 18, stirrups 6, one section, rendering, invalid inputs.' | Set-Content "$testRoot\core-result.txt" -Encoding UTF8
Get-Content "$testRoot\core-result.txt"
} catch { Write-Output ($_ | Out-String); [Environment]::Exit(1) }
[Environment]::Exit(0)
