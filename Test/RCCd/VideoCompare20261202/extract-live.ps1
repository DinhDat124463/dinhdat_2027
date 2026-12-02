$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$app=[Windows.Application]::new()
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
function Pump($ms){
 $frame=[Windows.Threading.DispatcherFrame]::new()
 $timer=[Windows.Threading.DispatcherTimer]::new()
 $timer.Interval=[TimeSpan]::FromMilliseconds($ms)
 $timer.add_Tick({$timer.Stop();$frame.Continue=$false})
 $timer.Start();[Windows.Threading.Dispatcher]::PushFrame($frame)
}
$media=[Windows.Media.MediaPlayer]::new()
try {
 $media.Volume=0
 $media.Open([uri]'D:\Video\bandicam 2026-12-02 10-47-48-796.mp4')
 $media.Play()
 Pump 1000
 $media.Pause()
 if(-not $media.NaturalDuration.HasTimeSpan){throw 'Video could not be decoded'}
 $duration=$media.NaturalDuration.TimeSpan.TotalSeconds
 "Duration=$duration Width=$($media.NaturalVideoWidth) Height=$($media.NaturalVideoHeight)"
 $width=960
 $height=[int]($width*$media.NaturalVideoHeight/$media.NaturalVideoWidth)
 $video=[Windows.Media.VideoDrawing]::new()
 $video.Player=$media;$video.Rect=[Windows.Rect]::new(0,0,$width,$height)
 $image=[Windows.Controls.Image]::new()
 $image.Source=[Windows.Media.DrawingImage]::new($video)
 $window=[Windows.Window]::new()
 $window.Width=$width;$window.Height=$height;$window.Opacity=0;$window.ShowInTaskbar=$false;$window.ShowActivated=$false
 $window.Content=$image;$window.Show()
 $media.Position=[TimeSpan]::Zero
 $media.Play()
 for($i=0;$i -le 7;$i++){
  Pump 850
  $visual=[Windows.Media.DrawingVisual]::new()
  $dc=$visual.RenderOpen();$dc.DrawVideo($media,[Windows.Rect]::new(0,0,$width,$height));$dc.Close()
  $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
  $bitmap.Render($visual)
  $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
  $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
  $stream=[IO.File]::Create((Join-Path $PSScriptRoot "live-$i.png"))
  try{$encoder.Save($stream)}finally{$stream.Dispose()}
  "$i : $($media.Position.TotalSeconds)"
 }
 $window.Close()
}finally{$media.Close();$app.Shutdown()}