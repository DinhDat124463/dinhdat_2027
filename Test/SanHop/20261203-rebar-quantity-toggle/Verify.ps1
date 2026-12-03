param([string]$Bin, [string]$Mode = 'ODA')
$ErrorActionPreference = 'Stop'
$work = Join-Path $PSScriptRoot $Mode
New-Item -ItemType Directory -Path $work -Force | Out-Null
Set-Location -LiteralPath $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach ($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core') { [void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll")) }
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$app = [Windows.Application]::new()
$app.ShutdownMode = 'OnExplicitShutdown'
$assemblyFile = 'kcs_sanhop_app.exe'
if ($Mode -eq 'AutoCAD2023') { $assemblyFile = 'kcs_sanhop_oda.dll' }
$ui = [Reflection.Assembly]::LoadFrom((Join-Path $Bin $assemblyFile))
$flags = [Reflection.BindingFlags]'Instance,Public,NonPublic'
$script:checks = 0
function Check($value, [string]$label) { if (!$value) { throw "FAIL $label" }; $script:checks++; "PASS $label" }
function Field($o, [string]$n) { $f=$o.GetType().GetField($n,$flags);if($null -ne $f){return ,$f.GetValue($o)};return ,$o.GetType().GetProperty($n,$flags).GetValue($o,$null) }
function SetField($o, [string]$n, $v) { $o.GetType().GetField($n,$flags).SetValue($o,$v) }
function Call($o, [string]$n, [object[]]$a = @()) { for($i=0;$i -lt $a.Length;$i++){if($null -ne $a[$i]){$a[$i]=$a[$i].PSObject.BaseObject}}; return ,$o.GetType().GetMethod($n,$flags).Invoke($o,$a) }
function Json($v) { return [Newtonsoft.Json.JsonConvert]::SerializeObject($v) }
function NewWindow([string]$name) {
 $w = $ui.GetType('kcs_sanhop_app.MainWindow').GetConstructor($flags,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@([string](Join-Path $work "$name-settings.json"),$false))
 SetField $w 'sessionPath' (Join-Path $work "$name-session.sanhop")
 SetField $w 'projectLoadedOnce' $true
 return $w
}
function LoadProject($w, [string]$path) {
 $errors = [Collections.Generic.List[string]]::new()
 $b = $null; $drawing = $null
 $loadArgs = [object[]]@($path,$null,$null,$errors.PSObject.BaseObject,$false)
 $p = [kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',[Reflection.BindingFlags]'Static,Public,NonPublic').Invoke($null,$loadArgs)
 $b = $loadArgs[1]; $drawing = $loadArgs[2]
 if ($null -eq $p -or $errors.Count) { throw "Load: $errors" }
 [void](Call $w 'Set_Opened_Building' @($b))
 [void](Call $w 'Apply_Opened_Project' @($p,$drawing,$path))
}
function SwitchTab($w,[string]$radio) { $w.FindName($radio).IsChecked = $true; [void](Call $w 'Refresh_Plan' @($false)) }
function ClickQuantity($ed,[bool]$show) {
 $box = $ed.FindName('chkShowRebarQuantity')
 $box.IsChecked = $show
 $box.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
}
function Geometry($data) {
 $values = foreach ($o in $data) {
  $m = [Newtonsoft.Json.Linq.JObject]::Parse($o.xdata); [void]$m.Remove('TagFormat')
  if ($o -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline]) { (Json $o.points) + $m.ToString() }
  elseif ($o -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]) { "$($o.x1),$($o.y1),$($o.x2),$($o.y2),$($o.x3),$($o.y3)" + $m.ToString() }
 }
 return $values -join '|'
}
function VerifyQuantity($w,$ed,[string]$field,[bool]$show,[string]$label) {
 $data = Field $w $field
 Check ($data.Count -gt 0) "$label has saved rebar"
 $formats = @($data | ForEach-Object { ($_.xdata | ConvertFrom-Json).TagFormat } | Select-Object -Unique)
 $expected = '%%cdk@kc'; if ($show) { $expected = 'sl%%cdk@kc' }; "DIAG $label formats=$formats errors=$(Field $ed 'msg_error') status=$((Field $w 'lblStatus').Text)"
 Check ($formats.Count -eq 1 -and $formats[0] -eq $expected) "$label updates all bars and ranges"
 Check ($ed.FindName('chkShowRebarQuantity').IsChecked -eq $show) "$label checkbox agrees with plan"
 $visual = Field $w 'mainDrawingVisual'
 $texts = @($visual.SYS_DrawingObjectData | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] } | ForEach-Object text_string)
 $mismatch = 0; $missing = 0
 foreach ($dim in $data | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM] }) {
  $info = ($dim.xdata | ConvertFrom-Json).BarInfo
  $note = [kcs_common.clsFunc]::Return_Bar_Notes_Fi_A([int]$info.Fi,[int]$info.A)
  if ($show) { $length = [math]::Sqrt([math]::Pow([double]($dim.x2-$dim.x1),2)+[math]::Pow([double]($dim.y2-$dim.y1),2)); $note = ([math]::Floor($length/$info.A)+1).ToString()+$note }
  if ($dim.text_string -ne $note) { $mismatch++ }
  if ($texts -notcontains $note) { $missing++; "Missing scene note: $note" }
 }
 Check ($mismatch -eq 0) "$label quantities equal floor(range/spacing)+1"
 Check ($missing -eq 0) "$label notes refreshed in real DrawingVisual"
}
function Snapshot($w,[string]$name) {
 $w.WindowState = 'Normal'; $w.Width=1500; $w.Height=900; $w.WindowStartupLocation='Manual'; $w.Left=-30000; $w.Top=-30000; $w.ShowInTaskbar=$false; $w.Show()
 $w.Measure([Windows.Size]::new(1500,900)); $w.Arrange([Windows.Rect]::new(0,0,1500,900)); $w.UpdateLayout()
 $v = Field $w 'mainDrawingVisual'; $v.Draw($true); $v.UpdateLayout()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(1500,900,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bmp.Render($w)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new(); $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $s=[IO.File]::Create((Join-Path $work "$name.png")); try { $enc.Save($s) } finally { $s.Dispose(); $w.Hide() }
}
try {
 $building = [Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
 $floor = $building.Floors | Where-Object Name -eq 'Tầng 2'; $building.ActiveFloorId = $floor.Id
 $project = Join-Path $work 'project.sanhop'
 [IO.File]::WriteAllText($project,(Json $building))
 $w = NewWindow 'main'; LoadProject $w $project
 SwitchTab $w 'rdbBottomSlabSteel'
 $ed = Field $w 'bottomRebarEditor'
 ClickQuantity $ed $false
 [void](Call $w 'Reset_Plan_History')
 $barsBefore = Geometry (Field $w 'bottomRebarDrawing')
 $topBefore = Json (Field $w 'topRebarDrawing'); $capBefore = Json (Field $w 'capRebarDrawing')
 $otherFloors = Json @((Field $w 'building').Floors | Where-Object Id -ne $floor.Id)
 Check ((Field $w 'selectedPlanMembers').Count -eq 0) 'No bars selected before click'
 Snapshot $w 'quantity-hidden'
 ClickQuantity $ed $true
 VerifyQuantity $w $ed 'bottomRebarDrawing' $true 'Bottom no selection'
 Check ((Geometry (Field $w 'bottomRebarDrawing')) -ceq $barsBefore) 'Toggle preserves all geometry and rebar parameters'
 Check ((Json (Field $w 'topRebarDrawing')) -ceq $topBefore -and (Json (Field $w 'capRebarDrawing')) -ceq $capBefore) 'Other layers unchanged'
 Check ((Field $w 'planHistory').Count -eq 2) 'One click adds one undo step'
 Snapshot $w 'quantity-shown'
 $saved = [Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($project),[kcs_sanhop_core.cSTR_SanHopBuilding])
 Check ((Json @($saved.Floors | Where-Object Id -ne $floor.Id)) -ceq $otherFloors) 'Saved other floors unchanged'
 $reopened = NewWindow 'reopened'; LoadProject $reopened $project; SwitchTab $reopened 'rdbBottomSlabSteel'
 VerifyQuantity $reopened (Field $reopened 'bottomRebarEditor') 'bottomRebarDrawing' $true 'Reopen'
 SwitchTab $w 'rdbBottomSlabSteel'
 $pick = [kcs_common.clsSYS_TYPE+cSTR_DrawingObject_IndentifyData]::new()
 $pick.object_type = [kcs_common.clsSYS_TYPE+ENUM_ElementType]::Slab_Rebar_Bottom; $pick.object_id=1; $pick.order_id=200
 (Field $w 'selectedPlanMembers').Add($pick); SetField $w 'selectedMember' $pick
 ClickQuantity $ed $false
 VerifyQuantity $w $ed 'bottomRebarDrawing' $false 'Bottom one selected'
 Check ((Field $w 'selectedPlanMembers').Count -eq 1) 'Toggle preserves selection'
 [void](Call $w 'mnuUndo_Click' @($null,[Windows.RoutedEventArgs]::new()))
 VerifyQuantity $w $ed 'bottomRebarDrawing' $true 'Undo'
 [void](Call $w 'mnuRedo_Click' @($null,[Windows.RoutedEventArgs]::new()))
 VerifyQuantity $w $ed 'bottomRebarDrawing' $false 'Redo'
 $historyCount=(Field $w 'planHistory').Count
 ClickQuantity $ed $false
 Check ((Field $w 'planHistory').Count -eq $historyCount) 'Repeated same value adds no history'
 $mixed=Field $w 'bottomRebarDrawing'; $errors=[Collections.Generic.List[string]]::new(); $marks=[Collections.Generic.List[int]]::new();$marks.Add(1)
 $updated=[kcs_sanhop_core.molFunc_BottomRebar]::Update_Rebar_Info($mixed,$marks,$null,$null,$errors,$true)
 $mixed.Clear();$mixed.AddRange($updated);[void](Call $w 'Refresh_Plan' @($false))
 Check ($null -eq $ed.FindName('chkShowRebarQuantity').IsChecked) 'Mixed legacy notes display indeterminate'
 ClickQuantity $ed $true
 VerifyQuantity $w $ed 'bottomRebarDrawing' $true 'Mixed to all shown'
 (Field $w 'selectedPlanMembers').Clear();(Field $w 'selectedPlanMembers').Add($pick); SetField $w 'selectedMember' $pick
 $errors.Clear();[void](Call $w 'Edit_Selected_Slab_Rebar' @([Nullable[int]]12,$null,$errors))
 $values=@((Field $w 'bottomRebarDrawing') | Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline]} | ForEach-Object {($_.xdata|ConvertFrom-Json).BarInfo})
 Check (@($values|Where-Object {$_.SH -eq '1' -and $_.Fi -eq 12}).Count -eq 1 -and @($values|Where-Object {$_.SH -ne '1' -and $_.Fi -ne 10}).Count -eq 0) 'Diameter edits still affect only selected mark'
 foreach($tab in @(@('rdbTopSlabSteel','topRebarEditor','topRebarDrawing'),@('rdbTopAdditionalSteel','capRebarEditor','capRebarDrawing'))) {
  SwitchTab $w $tab[0];$editor=Field $w $tab[1]
  (Field $w 'selectedPlanMembers').Clear()
  ClickQuantity $editor $true;VerifyQuantity $w $editor $tab[2] $true $tab[0]
  ClickQuantity $editor $false;VerifyQuantity $w $editor $tab[2] $false ($tab[0]+' hidden')
 }
 SwitchTab $w 'rdbBottomSlabSteel'
 $beforeFailure=Json (Field $w 'bottomRebarDrawing');$historyFailure=Json (Field $w 'planHistory')
 $oldSession=Field $w 'sessionPath';$oldProject=Field $w 'projectPath'
 SetField $w 'projectPath' '';SetField $w 'sessionPath' (Join-Path $project 'invalid.sanhop')
 $errors.Clear();$success=Call $w 'Edit_Rebar_Quantity' @($false,$errors)
 Check (!$success -and $errors.Count -gt 0) 'Save failure is reported'
 Check ((Json (Field $w 'bottomRebarDrawing')) -ceq $beforeFailure -and (Json (Field $w 'planHistory')) -ceq $historyFailure) 'Save failure restores notes and history'
 Check ($ed.FindName('chkShowRebarQuantity').IsChecked -eq $true) 'Save failure restores checkbox'
 SetField $w 'sessionPath' $oldSession;SetField $w 'projectPath' $oldProject
 $blocked=Json (Field $w 'bottomRebarDrawing');SetField $w 'recognitionInProgress' $true;ClickQuantity $ed $false
 Check ((Json (Field $w 'bottomRebarDrawing')) -ceq $blocked -and $ed.FindName('chkShowRebarQuantity').IsChecked -eq $true) 'In-progress recognition prevents conflicting toggle'
 SetField $w 'recognitionInProgress' $false
 $empty=NewWindow 'empty';SwitchTab $empty 'rdbBottomSlabSteel';$emptyEd=Field $empty 'bottomRebarEditor'
 ClickQuantity $emptyEd $true
 $errors.Clear();$settings=Call $emptyEd 'Read_Agent_Settings' @(,$errors)
 Check ($settings.TagFormat -eq 'sl%%cdk@kc' -and (Field $empty 'bottomRebarDrawing').Count -eq 0) 'Empty layer remembers quantity for next draw'
 "TOTAL $Mode $script:checks"
} catch { $_ | Format-List * -Force; throw } finally { foreach($window in @($app.Windows)){ $closing=$window.GetType().GetMethod('Project_Closing',$flags); if($null -ne $closing){$handler=[Delegate]::CreateDelegate([ComponentModel.CancelEventHandler],$window,$closing);$window.remove_Closing($handler)} }; $app.Shutdown() }