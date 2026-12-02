$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\dinhdat_2027\Test\SanHop\20261202-preview-title\ODA\bin'
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText('D:\Design\MR KHUONG\SanHop2.sanhop'),[kcs_sanhop_core.cSTR_SanHopBuilding])
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic';$t=[kcs_sanhop_core.molFunc_PlanExport]
$identity=$t.GetMethod('Get_Plan_Sheet_Identity',$flags);$render=$t.GetMethod('Render_Plan_Title_Block',$flags)
$e=[Collections.Generic.List[string]]::new();$empty=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($d)
$count=0
foreach($f in $d.Floors){if(!$f.Plan -or !$f.Plan.CapRebars.Count){continue}
$scene=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($f.Plan.CapRebars)
$scene.RemoveAll([Predicate[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingObject]]{param($x) $x -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]}) | Out-Null
foreach($kind in 'ColumnPlan','StructuralPlan','BottomRebar','TopRebar','CapRebar','ShearRebar','Boxes'){
$k=[Enum]::Parse([kcs_sanhop_core.ENUM_PlanSheet],$kind)
$s=$identity.Invoke($null,@($k,$f.Name))
$r=$render.Invoke($null,@($d.TitleBlock,$scene,$empty,$empty,[int]75,$e,$s))
if(!$r){throw "$($f.Name) $kind : $($e -join '|')"}
$texts=@($r | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]})
if(@($texts | Where-Object text_string -eq $s.DrawingName).Count -ne 1){throw "name missing $kind"}
if(@($texts | Where-Object text_string -eq $s.DrawingNumber).Count -ne 1){throw "number missing $kind"}
if($kind -ne 'Boxes' -and @($texts | Where-Object text_string -eq ('%%U'+$s.DrawingName)).Count -ne 1){throw "caption missing $kind"}
$count++
if($f.Name -eq 'Tầng 5' -and $kind -eq 'StructuralPlan'){
$all=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new();$all.AddRange($scene);$all.AddRange($r)
$v=[kcs_drawingvisual.KCS_DrawingVisual]::new([kcs_drawingvisual.KCS_Viewport2D]::new());$v.Draw($all)
$b=$v.ContentBounds;$scale=[math]::Min(1360/$b.Width,860/$b.Height)
$dv=[Windows.Media.DrawingVisual]::new();$ctx=$dv.RenderOpen();$ctx.DrawRectangle([Windows.Media.Brushes]::MidnightBlue,$null,[Windows.Rect]::new(0,0,1400,900));$ctx.PushTransform([Windows.Media.MatrixTransform]::new($scale,0,0,$scale,20-$b.Left*$scale,20-$b.Top*$scale));$ctx.DrawDrawing($v.Drawing);$ctx.Close()
$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(1400,900,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bmp.Render($dv);$png=[Windows.Media.Imaging.PngBitmapEncoder]::new();$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp));$file=[IO.File]::Create("$PSScriptRoot\preview.png");$png.Save($file);$file.Dispose()
}
}
}
if($before -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($d)){throw 'source modified'}
"PASS $count floor/sheet combinations, source unchanged"
