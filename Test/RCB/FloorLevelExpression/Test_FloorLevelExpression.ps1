param([string]$BuildDir = "D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug")
# Kiểm tra quy đổi cao độ nhập theo mm của form Danh sách tầng (chạy ngầm, không mở giao diện).
$ErrorActionPreference = "Stop"
$core = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_core.dll"))
$app = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_app.exe"))
$elev = $core.GetType("kcs_rcb_core.clsRCB_Elevation")
if ($elev -eq $null) { $elev = $core.GetTypes() | Where-Object { $_.Name -eq "clsRCB_Elevation" } | Select-Object -First 1 }
$read = $elev.GetMethod("Try_Read_Millimetres_Input")
$fmtMm = $elev.GetMethod("Format_Millimetres_Text")
$fail = 0
$cases = @(
    @("+3900+3600", $true, "7.5", "+7500"),
    @("3900", $true, "3.9", "+3900"),
    @("3.9", $true, "0.0039", "+3.9"),
    @("+3900", $true, "3.9", "+3900"),
    @("-1500", $true, "-1.5", "-1500"),
    @("-1500-300", $true, "-1.8", "-1800"),
    @("0", $true, "0", "0"),
    @("2*3600+(300)", $true, "7.5", "+7500"),
    @("3900,5", $true, "3.9005", "+3900.5"),
    @("COS SAN", $true, "COS SAN", "COS SAN"),
    @("", $false, "", ""),
    @("3900+", $false, "", ""),
    @("3900/0", $false, "", "")
)
foreach ($c in $cases) {
    $errors = [System.Collections.Generic.List[string]]::new()
    $args2 = New-Object object[] 3; $args2[0] = [string]$c[0]; $args2[1] = ""; $args2[2] = $errors
    $ok = $read.Invoke($null, $args2)
    $level = [string]$args2[1]
    $shown = if ($ok) { [string]$fmtMm.Invoke($null, [object[]]@($level)) } else { "" }
    $pass = ($ok -eq $c[1]) -and (-not $ok -or ($level -eq $c[2] -and $shown -eq $c[3]))
    if (-not $pass) { $fail++ }
    "{0,-4} input='{1}' ok={2} level(m)='{3}' hiển thị(mm)='{4}' err='{5}'" -f $(if ($pass) { "PASS" } else { "FAIL" }), $c[0], $ok, $level, $shown, ($errors -join " | ")
}
# Định dạng dữ liệu cũ lưu theo mét.
foreach ($pair in @(@("3.9", "+3900"), @("+3.900", "+3900"), @("-1.5", "-1500"), @("0", "0"), @("7.5", "+7500"))) {
    $shown = [string]$fmtMm.Invoke($null, [object[]]@($pair[0]))
    $pass = $shown -eq $pair[1]
    if (-not $pass) { $fail++ }
    "{0,-4} Format_Millimetres_Text('{1}') = '{2}'" -f $(if ($pass) { "PASS" } else { "FAIL" }), $pair[0], $shown
}
# Nhập nhanh theo mm qua Try_Prepare_Floors (Friend).
$proj = $app.GetTypes() | Where-Object { $_.Name -eq "clsRCB_Project" } | Select-Object -First 1
$prep = $proj.GetMethod("Try_Prepare_Floors", [System.Reflection.BindingFlags]"Static,Public,NonPublic")
$projType = $prep.GetParameters()[0].ParameterType
$project = [Activator]::CreateInstance($projType)
$floorsProp = $projType.GetProperty("Floors")
$listType = $floorsProp.PropertyType
$floorsProp.SetValue($project, [Activator]::CreateInstance($listType))
$errors = [System.Collections.Generic.List[string]]::new()
$pargs = New-Object object[] 4; $pargs[0] = $project; $pargs[1] = "3900 + 2*3600"; $pargs[3] = $errors
$ok = $prep.Invoke($null, $pargs)
$levels = @($pargs[2] | ForEach-Object { $_.Level })
$pass = $ok -and (($levels -join ";") -eq "3.9;7.5;11.1")
if (-not $pass) { $fail++ }
"{0,-4} Nhập nhanh '3900 + 2*3600' -> {1} err='{2}'" -f $(if ($pass) { "PASS" } else { "FAIL" }), ($levels -join ";"), ($errors -join " | ")
$names = @($pargs[2] | ForEach-Object { $_.Name }) -join ";"
$pass = $names -eq "Tầng 2;Tầng 3;Tầng 4"
if (-not $pass) { $fail++ }
"{0,-4} Tên Nhập nhanh -> {1}" -f $(if ($pass) { "PASS" } else { "FAIL" }), $names
# Sắp tầng theo cao độ tăng dần: số âm, trùng cao độ (giữ thứ tự cũ), nhãn chữ xếp cuối.
$sortMethod = $proj.GetMethod("Sort_Floors_By_Level")
$floorType = $listType.GetGenericArguments()[0]
$sortProject = [Activator]::CreateInstance($projType)
$sortList = [Activator]::CreateInstance($listType)
$data = @(@("A", "7.5"), @("B", "COS MAI"), @("C", "-1.5"), @("D", "3.9"), @("E", "+3.900"), @("F", "0"), @("G", "MAI"))
$n = 1
foreach ($item in $data) { $fl = [Activator]::CreateInstance($floorType); $fl.id = $n; $fl.Name = $item[0]; $fl.Level = $item[1]; $sortList.Add($fl); $n++ }
$floorsProp.SetValue($sortProject, $sortList)
$changed = $sortMethod.Invoke($null, [object[]]@($sortProject))
$order = (@($floorsProp.GetValue($sortProject)) | ForEach-Object { $_.Name }) -join ""
$pass = $changed -and ($order -eq "CFDEABG")
if (-not $pass) { $fail++ }
"{0,-4} Sort_Floors_By_Level -> {1} changed={2}" -f $(if ($pass) { "PASS" } else { "FAIL" }), $order, $changed
$changedAgain = $sortMethod.Invoke($null, [object[]]@($sortProject))
$pass = -not $changedAgain
if (-not $pass) { $fail++ }
"{0,-4} Sắp lần hai không đổi thứ tự: changed={1}" -f $(if ($pass) { "PASS" } else { "FAIL" }), $changedAgain
# Tên tầng tự nhảy khi Thêm tầng.
$follow = $proj.GetMethod("Get_Following_Floor_Name", [System.Reflection.BindingFlags]"Static,Public,NonPublic")
foreach ($case in @(@(@("Tầng 2"), "Tầng 3"), @(@("Tầng 2", "Tầng 5"), "Tầng 6"), @(@(), "Tầng 1"), @(@("Mái", "tầng 4"), "Tầng 5"), @(@("Mái"), "Tầng 1"))) {
    $lst = [Activator]::CreateInstance($listType)
    foreach ($nm in $case[0]) { $fl = [Activator]::CreateInstance($floorType); $fl.Name = $nm; $lst.Add($fl) }
    $fargs = New-Object object[] 1; $fargs[0] = $lst; $got = [string]$follow.Invoke($null, $fargs)
    $pass = $got -eq $case[1]
    if (-not $pass) { $fail++ }
    "{0,-4} Tên tiếp theo [{1}] -> {2}" -f $(if ($pass) { "PASS" } else { "FAIL" }), ($case[0] -join ","), $got
}
"TỔNG LỖI: $fail"
