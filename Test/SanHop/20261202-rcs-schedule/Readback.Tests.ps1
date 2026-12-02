$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin="D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug"; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_common_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[void][Reflection.Assembly]::LoadFrom('D:\kcs-devteam-2027\detailing-softs\rcs-2023\kcs_common_RCS_SD\bin\Debug\kcs_common_RCS_SD.dll')
function Decode([string]$raw){
 $result=[Collections.Generic.List[object]]::new();$i=0
 while($i -lt $raw.Length){$end=$raw.IndexOf("`n",$i);$code=[int]$raw.Substring($i,$end-$i);$i=$end+1;$end=$raw.IndexOf("`n",$i);$len=[int]$raw.Substring($i,$end-$i);$i=$end+1;$val=$raw.Substring($i,$len);$i+=$len+1;$result.Add([pscustomobject]@{Code=$code;Value=$val})}
 return ,$result
}
$v=[kcs_common_oda.ctrODA_Object]::new()
try {
 if(!$v.OpenFile("$PSScriptRoot\rcs-native.dwg")){throw 'open failed'}
 $map=@{};foreach($e in $v.ReadModelSpaceEntities()){$map[$e.Handle]=$e}
 $bars=0
 foreach($e in $v.ReadModelSpaceEntities()){
  $raw=$v.ReadEntityXData($e.Handle,'RCS_REBAR');if(!$raw){continue};$a=Decode $raw
  if($a.Count -ne 9 -or $a[4].Code -ne 1071 -or $a[7].Code -ne 1010 -or $a[8].Code -ne 1010){throw 'bad typed data'}
  $s=$a[1].Value
  $label=[kcs_common_RCS_SD.cls_Common_Func]::GetReBarLabelFromData($s)
  $qty=[kcs_common_RCS_SD.cls_Common_Func]::GetReBarQuantitiesFromData($s)
  $fi=[kcs_common_RCS_SD.cls_Common_Func]::GetReBarDiaFromData($s)
  $l2=[kcs_common_RCS_SD.cls_Common_Func]::GetReBarL2FromData($s)
  if(!$label -or [double]$qty -le 0 -or [double]$fi -le 0 -or [double]$l2 -le 0){throw 'legacy reader failed'}
  foreach($n in 0,5){$h=$a[$n].Value;if(!$map.ContainsKey($h)){throw 'missing link'};$app='RCS_TAG';if($n -eq 5){$app='RCS_DIM'}; $link=Decode ($v.ReadEntityXData($h,$app));if($link[0].Value -ne $e.Handle){throw 'broken reciprocal link'}}
  $bars++
 }
 if($bars -ne 18){throw "wrong bar count $bars"}
 "PASS reopened DWG: $bars bars, legacy RCS readers, typed XData and reciprocal links"
} finally {$v.Dispose()}
