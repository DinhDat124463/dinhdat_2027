param([string]$ProjectFile)
$bin = "D:\dinhdat_2027\Test\RCCd\build_note2\bin"
$asm = [System.Reflection.Assembly]::LoadFrom((Join-Path $bin "kcs_rccd_core.dll"))
$fileType = $asm.GetTypes() | Where-Object { $_.Name -eq "clsRccdProjectFile" }
$svcType = $asm.GetTypes() | Where-Object { $_.Name -eq "clsRccdDrawingService" }
$pf = [Activator]::CreateInstance($fileType)
$args2 = [object[]]@($ProjectFile, $null)
$ok = $fileType.GetMethod("Load_Project").Invoke($pf, $args2)
"Load: $ok"
if (-not $ok) { $pf.msg_error; return }
$project = $args2[1]
$svc = [Activator]::CreateInstance($svcType)
$res = $svcType.GetMethod("Build_Preview_Details").Invoke($svc, @($project))
"Errors:"; $svc.msg_error
foreach ($k in $res.Keys) { "column $k : " + $res[$k].Count + " cells" }
