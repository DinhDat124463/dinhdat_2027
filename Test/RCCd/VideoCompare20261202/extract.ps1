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
 for($i=0;$i -le 7;$i++){
  $seconds=[Math]::Max(0,[Math]::Min($duration-0.1,$i*$duration/7))
  $media.Position=[TimeSpan]::FromSeconds($seconds)
  $media.Play();Pump 250;$media.Pause()
  $visual=[Windows.Media.DrawingVisual]::new()
  $dc=$visual.RenderOpen();$dc.DrawVideo($media,[Windows.Rect]::new(0,0,$width,$height));$dc.Close()
  Pump 150
  $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
  $bitmap.Render($visual)
  $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
  $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
  $path=Join-Path $PSScriptRoot "frame-$i.png"
  $stream=[IO.File]::Create($path);try{$encoder.Save($stream)}finally{$stream.Dispose()}
  "$i : $seconds"
 }
}finally{$media.Close();$app.Shutdown()}