param([string]$ProjectFile)
$bin = "D:\dinhdat_2027\Test\RCCd\build_note2\bin"
$asm = [System.Reflection.Assembly]::LoadFrom((Join-Path $bin "kcs_rccd_core.dll"))
$types = $asm.GetTypes()
$fileType = $types | Where-Object { $_.Name -eq "clsRccdProjectFile" }
$engType = $types | Where-Object { $_.Name -eq "clsRccdCadDrawingEngine" }
$pf = [Activator]::CreateInstance($fileType)
$a = [object[]]@($ProjectFile, $null)
[void]$fileType.GetMethod("Load_Project").Invoke($pf, $a)
$project = $a[1]
$col = $project.columns | Where-Object { $_.label -eq "C-1" } | Select-Object -First 1
$keep = $project.columns
$list = [Activator]::CreateInstance($keep.GetType())
$list.Add($col.psobject.BaseObject)
$project.columns = $list
$cfg = $project.drawing_config
$cfg.Draw_Method = 1; $cfg.Is_Auto_Group = $false; $cfg.Is_Stirrup_Explode = $false
$project.drawing_config = $cfg
try {
    $eng = [Activator]::CreateInstance($engType, @($project))
    [void]$engType.GetMethod("Build_Preview_Column_Details").Invoke($eng, @($col.psobject.BaseObject, $project.stories, $project.foundation_level_mm))
    "OK"
} catch {
    $ex = $_.Exception
    while ($ex.InnerException) { $ex = $ex.InnerException }
    $ex.Message
    $ex.StackTrace
}

