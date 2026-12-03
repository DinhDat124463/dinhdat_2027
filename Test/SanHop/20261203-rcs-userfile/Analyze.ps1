$ErrorActionPreference='Stop'
$d=$PSScriptRoot
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'; Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_common_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
# Chuỗi ODA trả theo bộ ba dòng: mã nhóm, độ dài, giá trị.
function Parse($text){ if(-not $text){ return ,@() }; $l=$text -split "`r?`n"; $r=@(); for($i=0;$i+2 -lt $l.Count+1;$i+=3){ if($i -ge $l.Count){break}; $r+=,@($l[$i],$l[$i+2]) }; return ,$r }
function Analyze($file,$label){
 $o=[kcs_common_oda.ctrODA_Object]::new()
 try {
  [void]$o.OpenFile($file)
  $all=$o.ReadModelSpaceEntities(); $byHandle=@{}; foreach($x in $all){ $byHandle[$x.Handle.ToUpper()]=$x }
  $issues=New-Object Collections.Generic.List[string]; $tagUse=@{}; $rangeUse=@{}; $elements=@{}; $bars=0; $shapes=@{}; $layers=@{}
  foreach($x in $all){
   $raw=$o.ReadEntityXData($x.Handle,'RCS_REBAR'); if(-not $raw){ continue }
   $bars++; $f=Parse $raw
   $layers[$x.LayerName]=1+[int]$layers[$x.LayerName]
   if($x.TypeName -notmatch 'Polyline'){ $issues.Add("$($x.Handle): loại $($x.TypeName) không phải polyline") }
   if($f.Count -ne 9){ $issues.Add("$($x.Handle): XData $($f.Count) nhóm (cần 9)"); continue }
   $data=$f[1][1]; $parts=$data -split '\$'
   $shapes[$parts[1]]=1+[int]$shapes[$parts[1]]
   if($parts.Count -ne 19){ $issues.Add("$($x.Handle): dữ liệu chính $($parts.Count) trường") }
   $key="$($parts[0]) | SLCK=$($parts[-1])"; $elements[$key]=1+[int]$elements[$key]
   $tag=$f[0][1].ToUpper(); $range=$f[5][1].ToUpper()
   if($tag){ $tagUse[$tag]+=@($x.Handle)
    if(-not $byHandle.ContainsKey($tag)){ $issues.Add("$($x.Handle): tag $tag không tồn tại") }
    else { $back=Parse ($o.ReadEntityXData($tag,'RCS_TAG')); if($back.Count -lt 1 -or $back[0][1].ToUpper() -ne $x.Handle.ToUpper()){ $issues.Add("$($x.Handle): tag $tag trỏ ngược về '" + ($(if($back.Count){$back[0][1]}else{'(không XData)'})) + "'") } }
   } else { $issues.Add("$($x.Handle): không có tag") }
   if($range){ $rangeUse[$range]+=@($x.Handle); if(-not $byHandle.ContainsKey($range)){ $issues.Add("$($x.Handle): DIM khoảng rải $range không tồn tại") } }
  }
  foreach($k in $tagUse.Keys){ if($tagUse[$k].Count -gt 1){ $issues.Add("tag $k dùng chung cho $($tagUse[$k].Count) thanh: $($tagUse[$k] -join ',')") } }
  foreach($k in $rangeUse.Keys){ if($rangeUse[$k].Count -gt 1){ $issues.Add("DIM $k dùng chung cho $($rangeUse[$k].Count) thanh") } }
  # Tag/DIM RCS mồ côi: XData trỏ về thanh không còn.
  $orphan=0; foreach($x in $all){ foreach($app in 'RCS_TAG','RCS_DIM'){ $raw=$o.ReadEntityXData($x.Handle,$app); if($raw){ $p=Parse $raw; if($p.Count -ge 1 -and -not $byHandle.ContainsKey($p[0][1].ToUpper())){ $orphan++ } } } }
  $other=@{}; foreach($x in $all){ foreach($app in 'RCS_THEPGIA','RCS_THEPKE','RCS_THEP_GIA','RCS_THEP_KE'){ if($o.ReadEntityXData($x.Handle,$app)){ $other[$app]=1+[int]$other[$app] } } }
  "===== ${label}: $($all.Count) đối tượng, $bars thanh RCS_REBAR"
  "Layer thanh: " + (($layers.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')
  "Mã hình: " + (($shapes.GetEnumerator() | Sort-Object Key | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')
  "Cấu kiện: " + (($elements.GetEnumerator() | Sort-Object Key | ForEach-Object { "[$($_.Key)]=$($_.Value)" }) -join ', ')
  "Tag/DIM RCS mồ côi: $orphan; đối tượng RCS khác: " + (($other.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')
  "Bất thường: $($issues.Count)"; $issues | Select-Object -First 40
 } finally { $o.Dispose() }
}
Analyze "$d\check.dwg" 'FILE LỚN'
Analyze 'D:\dinhdat_2027\Test\SanHop\20261203-rcs-userfile\small.dwg' 'FILE NHỎ'
