$ErrorActionPreference = 'Stop'
$workspace = 'D:\kcs-devteam-2027\detailing-softs\sfd-2026'
$bin = Join-Path $workspace 'kcs_sfde_app/kcs_sfde_app/bin/Debug'
$resolve = [ResolveEventHandler] {
    param($sender, $eventArgs)
    $name = ([Reflection.AssemblyName]$eventArgs.Name).Name + '.dll'
    $path = Join-Path $bin $name
    if (Test-Path $path) { return [Reflection.Assembly]::LoadFrom($path) }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolve)
[Reflection.Assembly]::LoadFrom((Join-Path $bin 'Newtonsoft.Json.dll')) | Out-Null
[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sfde_core.dll')) | Out-Null
$app = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sfde_app.exe'))
$reader = $app.GetType('kcs_sfde_app.clsSFDe_SFDsReader', $true).GetMethod('Read_Project')
$folder = Join-Path $PSScriptRoot ('SFDsImport-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($folder) | Out-Null
function Assert($condition, $message) { if (-not $condition) { throw $message } }
function Read-Project($path) {
    $errors = New-Object 'System.Collections.Generic.List[string]'
    $arguments = New-Object object[] 3
    $arguments[0] = [string]$path
    $arguments[1] = $errors.PSObject.BaseObject
    $project = $reader.Invoke($null, $arguments)
    return @{ Project = $project; Errors = $errors }
}
function Save-Fixture($path, $text, $gzip) {
    $bytes = [Text.Encoding]::UTF8.GetBytes($text)
    if ($gzip) {
        $file = [IO.File]::Create($path)
        $stream = New-Object IO.Compression.GZipStream($file, [IO.Compression.CompressionMode]::Compress)
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Dispose()
        $file.Dispose()
    } else { [IO.File]::WriteAllBytes($path, $bytes) }
}
try {
    $serial = @{ A_n = 3; B_i = 18; C_m = 0; D_j = 0; E_k = 0; F_t = 0; G_k3 = 0; H_t3 = 0 }
    $node = @{ Bar_Top = $serial; Bar_Bottom = $serial; Stirrup = @{ Type_ID = 1; Fi = 8; A1 = 100; A2 = 200; SoNhanhDai = 2 } }
    $span = @{ Length = 6000; Section = @{ t2 = 300; t3 = 600 }; BarCapacity = 1; Design = @{ SNode = $node; MNode = $node; ENode = $node } }
    $supports = @(0..2 | ForEach-Object { @{ id = $_; type = 10; section_b = 300; section_h = 3000; section_dx = 150; axis_label = "A$_" } })
    $design = @{ id = 1; label = 'MB1'; story = 'Mong'; span_list = @($span, $span); support_list = $supports }
    $group = @{ id = 1; label = 'MB1'; line_ids = @(1) }
    $line = @{ id = 1; section = @{ Type_ID = 0; Bm = 1200; H1 = 200; H2 = 150; Bd = 300; Hd = 600; Dx = 0 } }
    $slab = @{ id = 1; label = 'MB1'; strip_list = @(@{ label = 'S1'; rebar_max = @{ Fi = 12; A = 150 }; rebar_min = @{ Fi = 10; A = 200 } }) }
    $parts = @('TABLE*Data_SFD_Group_Table', ($group | ConvertTo-Json -Depth 30 -Compress), 'TABLE*Data_SFD_Line_Table', ($line | ConvertTo-Json -Depth 30 -Compress), 'TABLE*Data_Design_Beam', ($design | ConvertTo-Json -Depth 30 -Compress), 'TABLE*Data_Design_Slab', ($slab | ConvertTo-Json -Depth 30 -Compress))
    $text = $parts -join "`n"
    foreach ($gzip in @($false, $true)) {
        $path = Join-Path $folder "valid-$gzip.sfds"
        Save-Fixture $path $text $gzip
        $result = Read-Project $path
        Assert ($null -ne $result.Project) ($result.Errors -join '; ')
        $beam = $result.Project.Floors[0].Beams[0]
        Assert ($beam.Model.List_Beam.Count -eq 2) 'Lost spans'
        Assert ($beam.Model.FoundationSlab.Bm -eq 1200) 'Wrong foundation width'
        Assert ($beam.Model.Design.Count -eq 2) 'Wrong main bar count'
        Assert ($beam.Model.Design[0].Info.N -eq 3 -and $beam.Model.Design[0].Info.Fi -eq 18) 'Wrong main rebar'
        Assert ($beam.Model.List_Beam[0].StirrupSettings.SpacingMiddle -eq 200) 'Wrong stirrups'
        Assert ($null -ne $beam.SFDsSlabDesign) 'Lost slab design'
        $roundTrip = [Newtonsoft.Json.JsonConvert]::SerializeObject($result.Project)
        Assert ($roundTrip.Contains('rebar_max')) 'Slab design not saved'
    }
    $bad = Join-Path $folder 'invalid.sfds'
    Save-Fixture $bad ($text.Replace('"B_i":18', '"B_i":0')) $false
    $result = Read-Project $bad
    Assert ($null -eq $result.Project -and $result.Errors.Count -gt 0) 'Invalid bar accepted'
    Save-Fixture $bad ($text.Replace('TABLE*Data_Design_Beam', 'TABLE*Ignored')) $false
    $result = Read-Project $bad
    Assert ($null -eq $result.Project -and $result.Errors.Count -gt 0) 'Missing designs accepted'
    $gzipPath = Join-Path $folder 'valid-True.sfds'
    $bytes = [IO.File]::ReadAllBytes($gzipPath)
    [IO.File]::WriteAllBytes($bad, $bytes[0..($bytes.Length - 7)])
    $result = Read-Project $bad
    Assert ($null -eq $result.Project -and $result.Errors.Count -gt 0) 'Truncated gzip accepted'
    'PASS: plain/gzip, geometry, main bars, stirrups, slab preservation, invalid bars, truncated gzip.'
} finally {
    [AppDomain]::CurrentDomain.remove_AssemblyResolve($resolve)
    if ([IO.Path]::GetDirectoryName((Resolve-Path -LiteralPath $folder).Path) -eq (Resolve-Path -LiteralPath $PSScriptRoot).Path -and [IO.Path]::GetFileName($folder) -match '^SFDsImport-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $folder -Recurse -Force
    }
}