param([ValidateSet('Before','After')][string]$Phase,[string]$Configuration='Debug')
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\'+$Configuration
foreach($name in 'kcs_common.dll','kcs_rcb_core.dll','Newtonsoft.Json.dll','kcs_rcb_app.exe'){
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$files=@('D:\ZaloDownload\Tinh dam tang dien hinh.rcbc4','D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra\Thiet ke dam.rcbc4')
$changed=0
$endFree=0
$unchanged=0
foreach($file in $files){
    $hash=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    $messages=[Collections.Generic.List[string]]::new()
    $project=[kcs_rcb_app.clsRCB_RCBcReader]::Read_Project($file,$messages,$null)
    if($null -eq $project){throw ($messages -join '; ')}
    $rows=@()
    $beamCount=0
    $spanCount=0
    foreach($floor in $project.Floors){foreach($beam in $floor.Beams){
        $beamCount++
        $spanCount+=$beam.Model.List_Beam.Count
        for($index=0;$index -lt $beam.Model.List_Support.Count;$index++){
            $support=$beam.Model.List_Support[$index]
            $rows+=[pscustomobject]@{Key=($floor.id.ToString()+'|'+$beam.id+'|'+$index);Beam=$beam.Name;Index=$index;End=($index -eq 0 -or $index -eq $beam.Model.List_Support.Count-1);Type=$support.type.ToString();Section=[Newtonsoft.Json.JsonConvert]::SerializeObject($support.section)}
        }
    }}
    $baseline=Join-Path $PSScriptRoot ([IO.Path]::GetFileNameWithoutExtension($file)+'.before.json')
    if($Phase -eq 'Before'){
        [pscustomobject]@{Hash=$hash;BeamCount=$beamCount;SpanCount=$spanCount;Supports=$rows} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $baseline -Encoding UTF8
        Write-Output ('BASELINE '+[IO.Path]::GetFileName($file)+' beams='+$beamCount+' spans='+$spanCount+' middle FREE='+@($rows|Where-Object{!$_.End -and $_.Type -eq 'FREE'}).Count+' end FREE='+@($rows|Where-Object{$_.End -and $_.Type -eq 'FREE'}).Count)
        continue
    }
    $before=Get-Content -LiteralPath $baseline -Raw | ConvertFrom-Json
    if($hash -ne $before.Hash -or $beamCount -ne $before.BeamCount -or $spanCount -ne $before.SpanCount -or $rows.Count -ne $before.Supports.Count){throw 'Source or geometry counts changed.'}
    for($i=0;$i -lt $rows.Count;$i++){
        $old=$before.Supports[$i];$new=$rows[$i]
        if($old.Key -ne $new.Key -or $old.Section -ne $new.Section){throw ('Support identity or dimensions changed: '+$new.Beam)}
        if(!$old.End -and $old.Type -eq 'FREE'){
            if($new.Type -ne 'BEAM'){throw ('Middle FREE not converted: '+$new.Beam)}
            $changed++
        }else{
            if($old.Type -ne $new.Type){throw ('Recognized or end support changed: '+$new.Beam)}
            $unchanged++
            if($old.End -and $old.Type -eq 'FREE'){$endFree++}
        }
    }
    Write-Output ('PASS reader '+[IO.Path]::GetFileName($file)+' beams='+$beamCount+' spans='+$spanCount)
}
if($Phase -eq 'After'){
    if($changed -lt 15 -or $endFree -eq 0){throw 'Insufficient regression coverage.'}
    [kcs_common.clsKCS_Config]::File_Load_KCS_Config()
    [kcs_rcb_core.molRCB_EditorAdapters]::Load([kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings)
    [kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings.Normalize()
    $loaded=$null;$preview=$null;$messages=$null
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $ok=[kcs_rcb_app.clsRCB_Project]::Try_Load_With_Preview($files[0],[ref]$loaded,[ref]$preview,[ref]$messages,$null)
    $watch.Stop()
    if(!$ok){throw ('Full load failed: '+($messages -join [Environment]::NewLine))}
    if($loaded.Floors.Count -ne 1 -or $loaded.Floors[0].Beams.Count -ne 49 -or $null -eq $preview){throw 'Incomplete loaded project.'}
    if((Get-FileHash -LiteralPath $files[0] -Algorithm SHA256).Hash -ne (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Tinh dam tang dien hinh.before.json') -Raw | ConvertFrom-Json).Hash){throw 'Original file changed.'}
    Write-Output ('PASS full load + preview: 49 beams; '+[math]::Round($watch.Elapsed.TotalSeconds,2)+' seconds')
    Write-Output ('PASS converted='+$changed+' preserved end FREE='+$endFree+' other supports unchanged='+$unchanged+'; original source hash unchanged')
}
