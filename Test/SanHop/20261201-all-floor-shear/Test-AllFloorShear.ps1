$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'bin'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};"PASS $label"}
function As-Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data,[Newtonsoft.Json.Formatting]::None)}

# Mô phỏng vòng lặp của Run_Auto_Layout_All_Floors + handler CT/CC tất cả tầng trên bản sao SanHop2.
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$module=[kcs_sanhop_core.molFunc_ShearRebar]
$ok=0
foreach($floor in $building.Floors){
 if($floor.Name -match '^Tầng\s*1$'){ "SKIP $($floor.Name) (mặt bằng móng)"; continue }
 $plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $floor.Plan),[kcs_sanhop_core.cSTR_SanHopProject])
 $before=As-Json $plan
 $errors=[Collections.Generic.List[string]]::new()
 $pending=$module::Build_Shear_Rebar($plan,$errors)
 Check ((As-Json $plan) -ceq $before) "$($floor.Name): Build_Shear_Rebar không sửa bản ghi nguồn"
 if($null -eq $pending){ "INFO $($floor.Name): giữ CT/CC cũ — $($errors -join ' ')"; continue }
 $manual=@($floor.Plan.ShearRebars | Where-Object { $_.IsManual })
 $kept=@($manual | Where-Object { $m=$_; @($pending | Where-Object { $_.IsManual -and $_.SourceKey -eq $m.SourceKey }).Count -gt 0 })
 Check ($kept.Count -eq $manual.Count) "$($floor.Name): giữ $($manual.Count) CT/CC chỉnh tay"
 $plan.ShearRebars=$pending
 $plan.ShearRebarLayoutKey=$module::Get_Shear_Rebar_Layout_Key($plan)
 $check=[Collections.Generic.List[string]]::new()
 Check ($module::Check_Shear_Rebar_Current($plan,$check)) "$($floor.Name): kết quả được coi là đúng nguồn (không báo bố trí lại)"
 $ct=@($pending | Where-Object { $_.Kind -eq [kcs_sanhop_core.ENUM_ShearRebarKind]::Punching }).Count
 $cc=@($pending | Where-Object { $_.Kind -eq [kcs_sanhop_core.ENUM_ShearRebarKind]::Shear }).Count
 "INFO $($floor.Name): CT $ct vị trí, CC $cc cụm"
 $ok++
}
"INFO thành công $ok tầng"
