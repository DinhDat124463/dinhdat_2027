$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_common_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$v=[kcs_common.clsSYS_VAR]
# Danh sách style RCS Thống kê đăng ký (Create_Style_CheckList + dim style + tag 1/2 dòng).
$layers=@($v::SYS_L_AXIS,$v::SYS_L_BORDER,$v::SYS_L_CHI,$v::SYS_L_DIM,$v::SYS_L_HIDDEN,$v::SYS_L_HATCH,$v::SYS_L_STEEL,$v::SYS_L_TEXT,$v::SYS_L_TEXT_TCK,$v::SYS_L_SOTHEP_CIRCLE,$v::SYS_L_SOTHEP_TEXT)
$dims=@('KCS_DIMSD','KCS_DIM_RCS','KCS_DIM_RCS_KC')
$blocks=@('RCS_Tag1Line','RCS_Tag2Line')
$textStyle=$v::SYS_TextStyle
$o=[kcs_common_oda.ctrODA_Object]::new()
try {
 $copy="$PSScriptRoot\sanhop-rcs-copy.dwg"; Copy-Item "$PSScriptRoot\sanhop-rcs.dwg" $copy -Force
 if(-not $o.OpenFile($copy)){ throw 'open failed' }
 $hasL=$o.GetLayerList(); $hasD=$o.GetDimStyleList(); $hasB=$o.GetBlockList(); $hasT=$o.GetTextStyleList()
 "Layer thiếu: "+((@($layers | Where-Object { $_ -and ($hasL -notcontains $_) })) -join ', ')
 "DimStyle thiếu: "+((@($dims | Where-Object { $hasD -notcontains $_ })) -join ', ')
 "Block thiếu: "+((@($blocks | Where-Object { $hasB -notcontains $_ })) -join ', ')
 "TextStyle '$textStyle' có: "+($hasT -contains $textStyle)
} finally { $o.Dispose() }
