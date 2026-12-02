param([string]$Mode='ODA',[string]$Bin)
$ErrorActionPreference='Stop'
if(!$Bin){$Bin=Join-Path $PSScriptRoot "$Mode\bin"}
$old='D:\dinhdat_2027\Test\SanHop\20261202-box-block-and-move'
Copy-Item -LiteralPath (Join-Path $old 'input.sanhop') -Destination (Join-Path $PSScriptRoot 'input.sanhop') -Force
$harness=[IO.File]::ReadAllText((Join-Path $old 'UI.Tests.ps1'))
$head=$harness.Substring($harness.IndexOf('Set-Location $Bin'),$harness.IndexOf('function Click(')-$harness.IndexOf('Set-Location $Bin'))
$caseDir=$PSScriptRoot
Invoke-Expression ($head.Replace('$PSScriptRoot','$caseDir'))
Write-Host 'stage OpenFloor _Tầng 3_'
OpenFloor 'Tầng 3'
$floor=Call 'Get_Active_Floor' ([object[]]@())
$before=Call 'Capture_Project' ([object[]]@([string]$dest))
$coljson=Json $before.Columns
# Remove one column only in the independent input snapshot to exercise recovery.
$missing=$before.Columns[0]
$before.Columns.RemoveAt(0)
$mod=[kcs_sanhop_core.cSTR_SanHopProject].Assembly.GetType('kcs_sanhop_core.molFunc_FloorProposal')
$adj=[Collections.Generic.List[kcs_sanhop_core.cSTR_SanHopFloor]]::new()
$adj.Add((Field 'building').Floors[1])
Write-Host 'stage $pr=$mod'
$pr=$mod.GetMethod('Propose_Columns',$static).Invoke($null,[object[]]@($before,$adj,$errors))
Check ($null -ne $pr) ("proposal: "+($errors -join ', '))
Check ($pr.Candidates.Count -gt 0) 'candidate found on real floor'
$oldcols=Json $before.Columns
Write-Host 'stage $draft=$mod'
$draft=$mod.GetMethod('Build_Floor_Draft',$static).Invoke($null,[object[]]@($before,$pr.Candidates,$true,$errors))
Check ($null -ne $draft) ("prepare beams: "+($errors -join ', '))
Check ($oldcols -ceq (Json $before.Columns)) 'source unchanged'
for($i=0;$i -lt $before.Columns.Count;$i++){Check ((Json $before.Columns[$i]) -ceq (Json $draft.Columns[$i])) "fixed column $i intact"}
$bars=[Collections.Generic.List[kcs_sanhop_core.cSTR_BottomRebarSettings]]::new()
foreach($kind in 'bottom-rebar','top-rebar','cap-rebar'){$bars.Add((Call 'Open_Floor_Agent_Ex_Read_Steel' ([object[]]@($kind))))}
$dtype=$asm.GetType('kcs_sanhop_app.vFloorAgent',$true)
Write-Host 'stage $d=$dtype'
$d=$dtype.GetConstructors($instance)[0].Invoke([object[]]@($before,'Tầng 3',$adj,$true,$bars,$true))
Write-Host 'stage [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
$d.WindowStartupLocation='Manual';$d.Left=-24000;$d.Top=-24000;$d.ShowActivated=$false;$d.ShowInTaskbar=$false;$d.Show()
$null=$d.Measure'
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
$d.WindowStartupLocation='Manual';$d.Left=-24000;$d.Top=-24000;$d.ShowActivated=$false;$d.ShowInTaskbar=$false;$d.Show()
$null=$d.Measure([Windows.Size]::new(980,680))
$d.Arrange([Windows.Rect]::new(0,0,980,680))
$baseHash=(Get-FileHash $dest).Hash
function Pump {
 $frame=[Windows.Threading.DispatcherFrame]::new()
 $null=$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{$frame.Continue=$false})
 [Windows.Threading.Dispatcher]::PushFrame($frame)
 Start-Sleep -Milliseconds 15
}
function EnterCommand($cmd){
 $d.FindName('txtCommand').Text=$cmd
 $d.FindName('btnRun').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 $watch=[Diagnostics.Stopwatch]::StartNew()
 while(!$d.FindName('btnRun').IsEnabled -and $watch.Elapsed.TotalSeconds -lt 80){Pump}
}
Write-Host 'stage EnterCommand _Lập'
EnterCommand 'Lập phương án kết cấu tầng này'
Check ($d.FindName('btnApply').IsEnabled) ('draft on WPF: '+$d.FindName('lblResult').Text)
Write-Host 'stage EnterCommand _Bỏ cột P1_'
$d.UpdateLayout()
$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new([int]$d.ActualWidth,[int]$d.ActualHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($d.Content)
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$out=[IO.File]::Create((Join-Path $run 'floor-agent-preview.png'));try{$enc.Save($out)}finally{$out.Dispose()}
EnterCommand 'Bỏ cột P1'
Check ($d.FindName('btnApply').IsEnabled -and $d.FindName('lstColumns').Items[0].Contains('đã bỏ')) 'remove proposed column and redraw'
EnterCommand 'Thêm lại cột P1'
Check ($d.FindName('btnApply').IsEnabled -and !$d.FindName('lstColumns').Items[0].Contains('đã bỏ')) 'restore proposal'
EnterCommand 'Bỏ cột P999999'
Check (!$d.FindName('btnApply').IsEnabled) 'unknown column cannot apply'
Check ((Get-FileHash $dest).Hash -eq $baseHash) 'all previews leave file intact'
$mock=Start-Job -ArgumentList $run -ScriptBlock {
 param($folder)
 $server=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
 $server.Start()
 try {
 [IO.File]::WriteAllText((Join-Path $folder 'model-port.txt'),[string]$server.LocalEndpoint.Port)
 $socket=$server.AcceptTcpClient()
 $socket.ReceiveTimeout=10000
 try {
 $stream=$socket.GetStream()
 $header=[Text.StringBuilder]::new()
 while(!$header.ToString().EndsWith("`r`n`r`n")){ $v=$stream.ReadByte(); if($v -lt 0){throw 'closed'}; [void]$header.Append([char]$v) }
 if($header.ToString() -match 'Expect: 100-continue'){$ack=[Text.Encoding]::ASCII.GetBytes("HTTP/1.1 100 Continue`r`n`r`n");$stream.Write($ack,0,$ack.Length)}
 $len=[int]([regex]::Match($header.ToString(),'(?i)Content-Length: (\d+)').Groups[1].Value)
 $buf=[byte[]]::new($len);$offset=0
 while($offset -lt $len){$read=$stream.Read($buf,$offset,$len-$offset);if(!$read){throw 'closed'};$offset+=$read}
 $request=[Text.Encoding]::UTF8.GetString($buf)|ConvertFrom-Json
 if($request.model -ne 'sanhop-test'){throw 'unexpected model'}
 $evidence=$request.messages[1].content|ConvertFrom-Json
 if(!$evidence.candidates -or !$evidence.outlines){throw 'missing geometric evidence'}
 $json='{"choices":[{"message":{"content":"{\"selected\":[],\"beams\":[{\"startColumn\":\"C3\",\"endColumn\":\"C4\",\"reason\":\"Noi hai cot tren truc\"}]}"}}]}'
 $reply=[Text.Encoding]::UTF8.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: application/json`r`nContent-Length: $($json.Length)`r`nConnection: close`r`n`r`n$json")
 $stream.Write($reply,0,$reply.Length)
 }finally{$socket.Dispose()}
 }finally{$server.Stop()}
}
try {
 $portFile=Join-Path $run 'model-port.txt'
 $until=(Get-Date).AddSeconds(10)
 while(!(Test-Path $portFile) -and (Get-Date) -lt $until){Start-Sleep -Milliseconds 30}
 $env:SANHOP_AI_ENDPOINT='http://127.0.0.1:'+([IO.File]::ReadAllText($portFile))+'/v1'
 $env:SANHOP_AI_MODEL='sanhop-test';$env:SANHOP_AI_KEY=''
 EnterCommand 'Giữ các cột đang có, bỏ toàn bộ cột đề xuất và lập lại phương án'
 Check ($d.FindName('btnApply').IsEnabled -and $d.FindName('lblResult').Text.Contains('Đề xuất 0 cột')) ('model response actually changes draft: '+$d.FindName('lblResult').Text)
 Check ($d.FindName('lstColumns').Items[-1].Contains('C3–C4')) 'model beam route listed'
 $modelDraft=$dtype.GetField('draft',$instance).GetValue($d)
 Check ($modelDraft.Beams.Count -gt $draft.Beams.Count) 'model beam route drawn by Core'
}finally{Stop-Job $mock;Receive-Job $mock;Remove-Job $mock;$env:SANHOP_AI_ENDPOINT='';$env:SANHOP_AI_MODEL='';[IO.File]::Delete($portFile)}

Write-Host 'stage $d.Close()'
$d.Close()
$report=[Action[string]]{param($phase) Write-Host $phase}
Write-Host 'stage $ok=$mod'
$ok=$mod.GetMethod('Detail_Floor_Draft',$static).Invoke($null,[object[]]@($draft,$bars,$report,$errors))
Check $ok ('detail real floor: '+($errors -join ', '))
Check ($draft.Boxes.Count -gt 0 -and $draft.TopRebars.Count -gt 0 -and $draft.BottomRebars.Count -gt 0) 'boxes and both steel layers generated'
$blank=Call 'Capture_Project' ([object[]]@([string]$dest))
$blank.Columns.Clear()
$blank.Beams.Clear()
$blank.BeamExtensions.Clear()
$none=[Collections.Generic.List[kcs_sanhop_core.cSTR_SanHopFloor]]::new()
$emptyPlan=$mod.GetMethod('Propose_Columns',$static).Invoke($null,[object[]]@($blank,$none,$errors))
Check ($null -ne $emptyPlan -and $emptyPlan.Candidates.Count -gt 0) ('propose from scan: '+($errors -join ' '))
$emptyDraft=$mod.GetMethod('Build_Floor_Draft',$static).Invoke($null,[object[]]@($blank,$emptyPlan.Candidates,$true,$errors))
Check ($emptyDraft.Columns.Count -gt 0 -and $emptyDraft.Beams.Count -gt 0) ('generate structure from scan: '+($errors -join ' '))
Write-Host ("From empty: {0} columns, {1} beams" -f $emptyDraft.Columns.Count,$emptyDraft.Beams.Count)
$blank.ColumnLayer=''
$onlyGrid=$mod.GetMethod('Propose_Columns',$static).Invoke($null,[object[]]@($blank,$none,$errors))
Check ($null -ne $onlyGrid -and $onlyGrid.Candidates.Count -gt 0) ('grid only, no column layer: '+($errors -join ' '))
$updated=$mod.GetMethod('Propose_Columns',$static).Invoke($null,[object[]]@($emptyDraft,$none,$errors))
Check ($null -ne $updated -and $updated.Candidates.Count -eq 0) 'repeat does not duplicate fixed positions'
$offsetPlan=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $emptyDraft),[kcs_sanhop_core.cSTR_SanHopProject])
$offsetPlan.Columns[0].dx+=125
$offsetPlan.Columns[0].rotation=0.15
$offsetCols=Json $offsetPlan.Columns
$offsetResult=$mod.GetMethod('Propose_Columns',$static).Invoke($null,[object[]]@($offsetPlan,$none,$errors))
Check ($null -ne $offsetResult -and $offsetResult.Candidates.Count -eq 0 -and (Json $offsetPlan.Columns) -ceq $offsetCols) 'offset rotated existing column not proposed or modified'
$anchors=[Collections.Generic.Dictionary[string,kcs_common.clsSYS_TYPE+cSTR_XDATA_COLUMN]]::new()
foreach($c in $draft.Columns){$anchors.Add(('C'+$c.id),$c)}
$routeType=$mod.Assembly.GetType('kcs_sanhop_core.cSTR_AgentBeamRoute')
$listType=[Collections.Generic.List[string]].GetGenericTypeDefinition().MakeGenericType($routeType)
$routes=[Activator]::CreateInstance($listType)
$bad=[Activator]::CreateInstance($routeType);$bad.StartColumn='C9';$bad.EndColumn='C11'
$routes.Add($bad)
$routesOk=$mod.GetMethod('Add_Proposed_Beams',$static).Invoke($null,[object[]]@($draft,$anchors,$pr,$routes,$errors))
Check (!$routesOk -and ($errors -join ' ').Contains('lỗ mở')) 'reject beam through stair opening'
$cad=[kcs_sanhop_core.molFunc_PlanExport]::Build_Plan_Output($draft,$null,$errors,$floor,$true)
Check ($cad.Count -gt 0) ('generate current floor CAD sheets: '+($errors -join ' '))
Write-Host ("Saved: {0} columns, {1} beams, {2} boxes, {3} CAD entities" -f $draft.Columns.Count,$draft.Beams.Count,$draft.Boxes.Count,$cad.Count)

$beforeApplyHash=(Get-FileHash $dest).Hash
$oldSession=Field 'sessionPath'
$oldCurrent=Json (Field 'recognizedColumns')
try{
 SetField 'sessionPath' ([string]$run)
 Check (!(Call 'Apply_Floor_Proposal' ([object[]]@($modelDraft)))) 'save failure declined'
 Check ((Get-FileHash $dest).Hash -eq $beforeApplyHash -and (Json (Field 'recognizedColumns')) -ceq $oldCurrent) 'save failure restores original model and project file'
}finally{SetField 'sessionPath' $oldSession}
$originalFloors=ReadBuilding $dest
Check (Call 'Apply_Floor_Proposal' ([object[]]@($draft))) ('commit: '+((Field 'msg_error') -join ', '))
$reopened=ReadBuilding $dest
foreach($f in $originalFloors.Floors|Where-Object Id -ne $floor.Id){$other=$reopened.Floors|Where-Object Id -eq $f.Id; Check ((Json $other.Plan) -ceq (Json $f.Plan)) ('unchanged '+$f.Name)}
$committed=$reopened.Floors|Where-Object Id -eq $floor.Id
Check ($committed.Plan.Boxes.Count -eq $draft.Boxes.Count) 'saved floor after approval'
$w.FindName('mnuUndo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'recognizedColumns')) -ceq $coljson) 'undo entire proposal'
# Exercise the real menu and modal approval with only test-copy paths.
SetField 'projectLoadedOnce' $true
$w.WindowState='Normal';$w.WindowStartupLocation='Manual';$w.Left=-25000;$w.Top=-25000
$w.ShowActivated=$false;$w.ShowInTaskbar=$false;$w.Show()
$w.FindName('stepBeamLayout').IsChecked=$true
$menu=@($w.FindName('mnuUndo').Parent.Parent.Items | Where-Object Header -eq 'Mặt bằng')[0]
$entry=@($menu.Items|Where-Object Header -like 'Trợ lý*')[0]
Check ($null -ne $entry) 'agent reachable through floor menu'
$script:step=0;$script:modalProblem=''
$timer=[Windows.Threading.DispatcherTimer]::new()
$timer.Interval=[TimeSpan]::FromMilliseconds(60)
$watch=[Diagnostics.Stopwatch]::StartNew()
$timer.Add_Tick({
 $agent=@($w.OwnedWindows|Where-Object {$_.GetType().Name -eq 'vFloorAgent'})[0]
 if(!$agent){return}
 try{
 if($watch.Elapsed.TotalSeconds -gt 90){throw ('modal timed out '+$agent.FindName('lblResult').Text)}
 if($script:step -eq 0){
  $agent.Left=-25000;$agent.Top=-25000;$script:step=1
  $agent.FindName('btnRun').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 }elseif($script:step -eq 1 -and $agent.FindName('btnRun').IsEnabled){
  if(!$agent.FindName('btnApply').IsEnabled){throw $agent.FindName('lblResult').Text}
  $script:step=2
  $agent.FindName('btnApply').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 }elseif($script:step -eq 2 -and $agent.FindName('btnRun').IsEnabled){throw $agent.FindName('lblResult').Text}
 }catch{$script:modalProblem=$_.Exception.Message;$timer.Stop();$agent.Close()}
})
$timer.Start()
try{$entry.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))}finally{$timer.Stop();$w.Hide()}
Check ($script:step -eq 2 -and !$script:modalProblem -and $w.FindName('lblStatus').Text.Contains('Đã triển khai')) ('normal menu approval: '+$script:modalProblem+' '+$w.FindName('lblStatus').Text)
[IO.File]::WriteAllText((Join-Path $run 'agent-checks.json'),($checks|ConvertTo-Json))
"PASS $($checks.Count) checks."

