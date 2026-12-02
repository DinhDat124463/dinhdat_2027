$ErrorActionPreference='Stop'
. "$PSScriptRoot\Check.ps1"
$e=[Collections.Generic.List[string]]::new()
function Assert($condition,$message){if(!$condition){throw $message}}
$k=[kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan
$g=$groups.Invoke($null,@($d,$k)); Assert ($g[$d.Floors[2].Id].Count -eq 3) 'expected three structural floors'
$copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject($before,[kcs_sanhop_core.cSTR_SanHopBuilding])
$copy.Floors[3].Plan.Beams[0].section.h+=10
$g=$groups.Invoke($null,@($copy,$k)); Assert ($g[$copy.Floors[3].Id].Count -eq 1) 'beam edit did not split'; Assert ($g[$copy.Floors[2].Id].Count -eq 2) 'other two lost group'
$copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject($before,[kcs_sanhop_core.cSTR_SanHopBuilding])
$copy.Floors[3].Plan.BeamNamePrefix='CUSTOM'
$g=$groups.Invoke($null,@($copy,$k)); Assert ($g[$copy.Floors[3].Id].Count -eq 1) 'custom beam prefix did not split'
$copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject($before,[kcs_sanhop_core.cSTR_SanHopBuilding])
$record=$copy.Floors[3].Plan.BottomRebars[0];$j=[Newtonsoft.Json.Linq.JObject]::Parse($record.Json);$meta=[Newtonsoft.Json.Linq.JObject]::Parse($j['xdata'].Value);$meta['BarInfo']['Fi']=[Newtonsoft.Json.Linq.JValue]::new(18);$j['xdata']=[Newtonsoft.Json.Linq.JValue]::new($meta.ToString());$record.Json=$j.ToString()
$g=$groups.Invoke($null,@($copy,[kcs_sanhop_core.ENUM_PlanSheet]::BottomRebar)); Assert ($g[$copy.Floors[3].Id].Count -eq 1) 'bar diameter edit did not split'
$g=$groups.Invoke($null,@($copy,$k)); Assert ($g[$copy.Floors[3].Id].Count -eq 3) 'bar edit split structural sheet'
$copy.Floors[3].Plan.OriginalScanObjects.Clear();$copy.Floors[3].Plan.SourceObjects.Clear()
$g=$groups.Invoke($null,@($copy,$k)); Assert ($g[$copy.Floors[3].Id].Count -eq 1) 'missing source grouped'
'PASS geometry, custom prefix, rebar diameter, per-kind independence, missing source'
$select=$t.GetMethod('Build_Plan_Sheets_Ex_Select',$flags)
$f=$d.Floors[2];$project=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($f.Plan),[kcs_sanhop_core.cSTR_SanHopProject]);$project.TitleBlock=$d.TitleBlock
if($d.CommonDrawingScale.HasValue){$project.DrawingScale=$d.CommonDrawingScale.Value}
$names=[Collections.Generic.Dictionary[kcs_sanhop_core.ENUM_PlanSheet,string]]::new();$names.Add($k,'Tầng 3, 4, 5')
$sheets=$select.Invoke($null,@($project,$e,$f.Name,$k,$false,$names,$true));Assert ($null -ne $sheets) ($e -join '|');Assert ($sheets.Count -eq 1) 'wrong representative count'
$s=$sheets[0];Assert ($s.DrawingName -eq 'MẶT BẰNG KẾT CẤU TẦNG 3, 4, 5') 'wrong grouped name'
Assert (@($s.Objects|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] -and $_.text_string -eq ('%%U'+$s.DrawingName)}).Count -eq 1) 'export caption missing'
$output=[kcs_sanhop_core.molFunc_PlanExport]::Build_Building_Plan_Output($d,$e,$true);Assert ($null -ne $output) ($e -join '|')
$titles=@($output | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] -and $_.text_string -like '%%UMẶT BẰNG*'})
$titles | ForEach-Object {$_.text_string} | Set-Content "$PSScriptRoot\export-titles.txt" -Encoding UTF8
Assert (@($titles|Where-Object text_string -eq '%%UMẶT BẰNG KẾT CẤU TẦNG 3, 4, 5').Count -eq 1) 'combined export repeated or missing'
Assert (@($titles|Where-Object text_string -eq '%%UMẶT BẰNG KẾT CẤU TẦNG 4').Count -eq 0) 'duplicate floor 4 structural'
if($before -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($d)){throw 'source modified'}
"PASS building export $($output.Count) entities; $($titles.Count) captions; immutable source"
$render=$t.GetMethod('Render_Plan_Title_Block',$flags)
$empty=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$scene=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($f.Plan.ColumnCaps)
$identity=$t.GetMethod('Get_Plan_Sheet_Identity',$flags).Invoke($null,@($k,'Tầng 3, 4, 5'))
$r=$render.Invoke($null,@($d.TitleBlock,$scene,$empty,$empty,[int]75,$e,$identity)); Assert ($null -ne $r) ($e -join '|')
$texts=@($r | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]})
Assert (@($texts|Where-Object text_string -eq $identity.DrawingName).Count -eq 1) 'preview frame name missing'
Assert (@($texts|Where-Object text_string -eq ('%%U'+$identity.DrawingName)).Count -eq 1) 'preview caption missing'
'PASS preview caption and frame use grouped name'