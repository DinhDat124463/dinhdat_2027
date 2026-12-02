$ErrorActionPreference='Stop'
$s=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'verify.ps1'))
$head=$s.Substring(0,$s.IndexOf('$checks=0'))
. ([scriptblock]::Create($head.Replace('$PSScriptRoot',"'$PSScriptRoot'")))
$p=Make-Project 1 2 1 40
$p.lap_story_interval=2
$p.center_longitudinal_bar_notes=$true
$e=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($p)
$line=$e.Return_Column_Line_Info_by_Column_Story_ID($p.columns[0].id,2)
$e.Draw_Main_Column_Unit($line,0,0,3900,1)
$e.Drawing_Objects | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.insertPoint.X -lt 1000} | ForEach-Object {"$($_.text_string): $($_.insertPoint.X), $($_.insertPoint.Y)"}
$viewer=[kcs_drawingvisual.ctrDrawingVisual]::new()
$viewer.Width=900; $viewer.Height=720; $viewer.config_DrawingScale=25
$viewer.Measure([Windows.Size]::new(900,720)); $viewer.Arrange([Windows.Rect]::new(0,0,900,720)); $viewer.UpdateLayout()
$viewer.SYS_Viewport.ScreenWidth=900; $viewer.SYS_Viewport.ScreenHeight=720
$viewer.Set_DrawingObjectData([kcs_rccd_core.clsRccdDrawingAdapter]::Convert_To_Visual($e.Drawing_Objects))
$viewer.Zoom_Window(0,-300,3000,2700,15)
$image=[Windows.Media.Imaging.RenderTargetBitmap]::new(900,720,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$image.Render($viewer)
$png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'straight-notes.png'))
try{$png.Save($stream)}finally{$stream.Dispose()}