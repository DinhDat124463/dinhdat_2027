param([string]$Mode)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$PSScriptRoot\$Mode\bin\$n.dll")}
$e=[Collections.Generic.List[string]]::new()
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$m=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$flags)
$a=[object[]]@("$PSScriptRoot\input.sanhop",$null,$null,$e,$false)
$p=$m.Invoke($null,$a)
if($null -eq $p){throw ($e -join ' ')}
$b=$a[1]
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($b)
$out=[kcs_sanhop_core.molFunc_PlanExport]::Build_Building_Plan_Output($b,$e,$false)
if($null -eq $out){throw ($e -join ' ')}
if($before -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($b)){throw 'source modified'}
"PASS building output $($out.Count) objects at scale $($b.CommonDrawingScale)"
$write=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Sheets_Ex_Write_Scale',$flags)
$block=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock]::new()
$write.Invoke($null,@($block,$b.TitleBlock,[decimal]75))
$block.attribute=[Collections.Generic.Dictionary[string,string]]::new()
$block.attribute.Add('SCALE','1:100')
$block.attribute.Add('NOTE','abc')
$write.Invoke($null,@($block,$b.TitleBlock,[decimal]75))
if($block.attribute['SCALE'] -ne '1:75' -or $block.attribute['NOTE'] -ne 'abc'){throw 'ATT update failed'}
"PASS missing ATT and explicit scale ATT"
$block.attribute.Clear()
$block.attribute.Add('A','1/50')
$block.attribute.Add('B','1/100')
$write.Invoke($null,@($block,$b.TitleBlock,[decimal]75))
if($block.attribute['A'] -ne '1/50' -or $block.attribute['B'] -ne '1/100'){throw 'ambiguous ATT overwritten'}
"PASS ambiguous ATT"