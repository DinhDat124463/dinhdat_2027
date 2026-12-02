$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework
$bin='D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_core/bin/Debug'
foreach($name in @('Newtonsoft.Json','kcs_common','kcs_drawingvisual','kcs_rcb_core')) {[Reflection.Assembly]::LoadFrom("$bin/$name.dll") | Out-Null}
foreach($case in @(@('RCB_JOIN_1_BOTTOM_I_BAR',$true),@('RCB_SECTION_1',$true),@('RCB_ELEVATION',$false))) {
 $drawing=New-Object 'kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData'
 $item=New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText'
 $item.xdata=$case[0]
 $drawing.Add($item)
 [kcs_rcb_core.clsRCB_DrawingXData]::Set_Beam_Owner($drawing,1,'D2-1')
 $owner=$null
 $detail=$null
 if(-not [kcs_rcb_core.clsRCB_DrawingXData]::Try_Read_Beam_Owner($item.xdata,[ref]$owner,[ref]$detail)) {throw 'Missing owner'}
 if($owner.IsSection -ne $case[1]) {throw "Wrong section: $($case[0])"}
 if($detail -ne $case[0]) {throw 'Detail metadata changed'}
}
'PASS: Join detail and section map to section scale; elevation remains elevation; detail keys preserved.'