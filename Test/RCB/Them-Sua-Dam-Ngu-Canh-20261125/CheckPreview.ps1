$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$binPath=(Get-Location).Path
foreach($refName in 'WindowsBase','PresentationCore','PresentationFramework','System.Xaml') {
    Add-Type -AssemblyName $refName
}
foreach($refName in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $binPath $refName))
}
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$config=[kcs_rcb_core.clsSYS_VAR+cSTR_Config_Settings]::new()
$config.Set_Default()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$config
$noteSettings=$null
$readError=''
if(-not [kcs_rcb_core.clsRBS_NoteSettingsStore]::TryLoad([kcs_rcb_core.clsRBS_NoteSettingsStore]::GetFilePath(),[ref]$noteSettings,[ref]$readError)) {throw $readError}
"Notes profiles=$($noteSettings.Profiles.Count); config scales=$($config.DrawScale)/$($config.SectionDrawScale); frame=$($config.SplitDrawing.Scale)"
$floor=[kcs_rcb_core.clsSYS_VAR+cSTR_Floor]::new()
$floor.id=1
$floor.Name='T1'
$floor.Level='+3.600'
$seed=[kcs_rcb_core.clsSYS_VAR+cSTR_Beam]::new()
$seed.Name='D1'
$seed.Quantity=1
$seed.Model=[kcs_rcb_core.clsRCB_Project]::Create_Default_Model($config)
$messages=New-Object 'System.Collections.Generic.List[string]'
$snapshot=$null
function Assert-Check([bool]$condition, [string]$detail) {
    if(-not $condition) { throw $detail }
    Write-Output "PASS $detail"
}
function Check-Preview($cache, $beam, $result, $label, $reuse, $expectedElevation, $expectedSection) {
    $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($beam)
    if(-not $cache.Try_Prepare_Beam($floor, $beam, $result, $messages)) { throw ($label + ': ' + ($messages -join ' / ')) }
    $entry=$cache.Get_Beam_Entries($floor).Values | Select-Object -First 1
    $native=$entry.DesignerResult
    $sameDrawing = $null -ne $result -and [Object]::ReferenceEquals($result.Drawing,$native.Drawing)
    Assert-Check ($sameDrawing -eq $reuse) "$label - correct native drawing reuse=$reuse"
    $model=$native.RenderedModel
    $ev=[kcs_rcb_core.clsFunc_RCB]::Get_Draw_Scale($model,$config)
    $sc=$model.SectionDrawingScaleOverride
    if($null -eq $sc) { $sc=$config.SectionDrawScale }
    Assert-Check (($ev -eq $expectedElevation) -and ($sc -eq $expectedSection)) "$label - scales=$ev/$sc"
    $key=[kcs_rcb_core.clsRCB_RebarMarks]::Get_Source_Key($model,$config)
    Assert-Check ($key -eq $native.RenderMarks.SourceKey) "$label - current rebar marks"
    $dims=@($native.Drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'})
    Assert-Check (($dims.Count -gt 0) -and ($native.Sections.Count -gt 0)) "$label - native dimensions=$($dims.Count), section entities=$($native.Sections.Count)"
    Assert-Check ($before -ceq [Newtonsoft.Json.JsonConvert]::SerializeObject($beam)) "$label - project beam preserved"
}
function Render-Snapshot($beam) {
    $r=$null
    if(-not [kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($beam.Model,$config,$noteSettings,[ref]$r,[ref]$messages,$null)) { throw ($messages -join ' / ') }
    return $r
}
$snapshot=Render-Snapshot $seed
$added=$null
Assert-Check ([kcs_rcb_app.clsRCB_Project]::Try_Add_Designed_Beam($floor,$seed,[ref]$added,[ref]$messages)) 'add full beam'
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
Check-Preview $cache $added $snapshot 'add inherited' $true 25 25
$seed.Quantity=2
Assert-Check ([kcs_rcb_app.clsRCB_Project]::Try_Update_Beam($floor,$added,$seed,[ref]$messages)) 'edit quantity'
Check-Preview $cache $added $snapshot 'edit inherited' $true 25 25
$flags=[Reflection.BindingFlags]'NonPublic,Instance'
$titleScale=$cache.GetType().GetProperty('TitleFrameScale',$flags)
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$titleScale.SetValue($cache,35,$null)
Check-Preview $cache $added $snapshot 'new frame' $false 35 35
$added.Model.DrawingScaleOverride=30
$mixed=Render-Snapshot $added
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$titleScale.SetValue($cache,35,$null)
Check-Preview $cache $added $mixed 'per-beam elevation plus frame' $false 30 35
$added.Model.SectionDrawingScaleOverride=40
$both=Render-Snapshot $added
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$titleScale.SetValue($cache,35,$null)
Check-Preview $cache $added $both 'both per-beam scales' $true 30 40
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$both.RenderMarks.SourceKey='stale-test'
Check-Preview $cache $added $both 'stale marks' $false 30 40
$both.RenderMarks=$null
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
Check-Preview $cache $added $both 'missing marks' $false 30 40
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
Check-Preview $cache $added $null 'cold preview' $false 30 40
$last=$cache.Get_Beam_Entries($floor).Values | Select-Object -First 1
$original=$added.Model
$added.Model=$null
Assert-Check (-not $cache.Try_Prepare_Beam($floor,$added,$null,$messages)) 'invalid beam rejected'
$added.Model=$original
$retained=$cache.Get_Beam_Entries($floor).Values | Select-Object -First 1
Assert-Check ([Object]::ReferenceEquals($last,$retained)) 'previous preview retained after rejection'

$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$scopeType=[kcs_rcb_core.clsFunc_RCB].Assembly.GetType('kcs_rcb_core.clsRCB_RenderContext',$true)
$scopeCtor=$scopeType.GetConstructors([Reflection.BindingFlags]'NonPublic,Instance') | Where-Object {$_.GetParameters().Length -eq 5} | Select-Object -First 1
$notesField=[kcs_rcb_core.clsRBS_NoteSettingsStore].GetField('Active_Editor_File',[Reflection.BindingFlags]'NonPublic,Static')
$activeNotes=[kcs_rcb_core.clsFunc_RCB].GetField('Current_Note_Settings',[Reflection.BindingFlags]'NonPublic,Static')
$originalFile=$notesField.GetValue($null)
try {
    # This existing test source is deliberately invalid JSON. The project supplies its own notes.
    $notesField.SetValue($null,(Join-Path $PSScriptRoot 'CheckBeamUi.cs'))
    $scope=$scopeCtor.Invoke([object[]]@($config,$noteSettings,$null,$null,$false))
    try {
        Check-Preview $cache $added $null 'project note context with invalid local notes' $false 30 40
        Assert-Check ($null -ne $activeNotes.GetValue($null)) 'outer note context retained'
    } finally { $scope.Dispose() }
    Assert-Check ($null -eq $activeNotes.GetValue($null)) 'outer note context restored on exit'
    $isolated=[kcs_rcb_core.clsRCB_PreviewCache]::new()
    Assert-Check (-not $isolated.Try_Prepare_Beam($floor,$added,$null,$messages) -and $messages.Count -gt 0) 'bad editor note settings still reported when a new preview needs them'
} finally { $notesField.SetValue($null,$originalFile) }

$roundtrip=[kcs_rcb_app.clsRCB_Project]::Create('D1 roundtrip')
$roundtrip.Floors.Add($floor)
[kcs_rcb_app.clsRCB_Project]::Set_Selection($roundtrip,$floor.id,$added.id)
$path=Join-Path $PSScriptRoot ('Edited-beam-'+(Split-Path $binPath -Leaf)+'-'+[Guid]::NewGuid().ToString('N')+'.rcb26')
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$savedDraw=Render-Snapshot $added
if(-not $cache.Try_Prepare_Beam($floor,$added,$savedDraw,$messages)){throw ($messages -join ' / ')}
if(-not [kcs_rcb_app.clsRCB_Project]::Try_Save($roundtrip,$path,[ref]$messages,$null,$cache,$true)){throw ($messages -join ' / ')}
$readback=$null
if(-not [kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($path,[ref]$readback,[ref]$messages)){throw ($messages -join ' / ')}
$reopened=$readback.Floors[0].Beams[0]
Assert-Check ($reopened.Quantity -eq 2 -and $reopened.id -eq $added.id -and $reopened.Model.DrawingScaleOverride -eq 30 -and $reopened.Model.SectionDrawingScaleOverride -eq 40) 'saved project reopens with correct edited beam and scales'
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$floor=$readback.Floors[0]
$readSnapshot=Render-Snapshot $reopened
Check-Preview $cache $reopened $readSnapshot 'reopened edited beam' $true 30 40