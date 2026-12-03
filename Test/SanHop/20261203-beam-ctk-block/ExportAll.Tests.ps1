$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_rcb_core','kcs_sanhop_core','kcs_common_oda','kcs_sanhop_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
# Chỉ trên bản sao test: bỏ hộp/CT-CC đã cũ nguồn để luồng xuất chạy tới KC-09.
foreach($fl in $d.Floors){ if($fl.Plan){ $fl.Plan.Boxes.Clear(); $fl.Plan.BoxLayoutKey=''; $fl.Plan.ShearRebars.Clear(); $fl.Plan.ShearRebarLayoutKey='' } }
$e=[Collections.Generic.List[string]]::new()
$out=[kcs_sanhop_core.molFunc_PlanExport]::Build_Building_Plan_Output($d,$e,$false)
if(-not $out){ throw "FAIL Xuất tất cả: $($e -join ' | ')" }
$ctk=@($out | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock] -and ($_.block_name -like 'TK_*' -or $_.block_name -in 'THONGKE_TITLE','CTK_THKL','CTK_THKL2') })
$titles=@($ctk | Where-Object block_name -eq 'THONGKE_TITLE').Count
"Xuất tất cả: $($out.Count) đối tượng, $($ctk.Count) block CTK, $titles block tiêu đề"
$preview=@($out | Where-Object { "$($_.xdata)" -like 'RCB_SCHEDULE*' }).Count
"Nét/chữ bảng xem trước còn lại=$preview"
if($ctk.Count -eq 0 -or $preview -ne 0){ throw 'FAIL' }
'PASS Xuất tất cả có bảng CTK dạng block cho các tầng'
