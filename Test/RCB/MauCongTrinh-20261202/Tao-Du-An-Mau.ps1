# Sinh dự án RCB mẫu (.rcb26): nhà phố/văn phòng 2 tầng điển hình, 10 dầm nhịp khác nhau.
param(
    [string]$Template = 'D:\dinhdat_2027\Test\RCB\KSD2027-ThuXuat-20261123\run-33faf069fe394520a9f53d338c08f6f2\Beam.rcb26',
    [string]$Output = 'D:\dinhdat_2027\Test\RCB\MauCongTrinh-20261202\Cong-trinh-mau-10-dam.rcb26'
)
$ErrorActionPreference = 'Stop'
$tpl = [IO.File]::ReadAllText($Template, [Text.Encoding]::UTF8) | ConvertFrom-Json

function New-Node([int]$type, [int]$id, [bool]$isSpan = $false, [int]$spanIndex = -1, [decimal]$dist = 0, [int]$origin = 0) {
    [ordered]@{ IsSpanStation = $isSpan; SpanIndex = $spanIndex; Distance = $dist; StationOrigin = $origin; AnchorByManual = $false; PreserveManualAnchorDimensions = $false; Type = $type; ID = $id; L1_User = 0.0; L2_User = 0.0; xPoint = $null }
}
function New-Bar([int]$id, [int]$n, [int]$fi, [string]$sh, [int]$layer, [int]$loc, $sNode, $eNode) {
    [ordered]@{ id = $id; Info = [ordered]@{ N = $n; Fi = $fi; A = 0; SH = $sh }; PieceInfos = @{}; PieceAnchors = @{}; HiddenPieces = @(); Layer_ID = $layer; Loc_ID = $loc; SNode = $sNode; ENode = $eNode; Cut_Rebar = $false; Length_ORG = 0.0; Length_CutRebar = 0.0 }
}
function Round50([decimal]$v) { [decimal]([Math]::Ceiling([double]$v / 50.0) * 50) }

# spec: Name, Qty, Level, Axes, Spans(mm), B, H, Supports (type,B,H), TopI(n,fi), BotI(n,fi), TopSupport(n,fi), BotAdd(n,fi) cho nhịp >= 5000, Stirrup(fi, s gối, s giữa)
function New-Beam($spec, [int]$beamId) {
    $n = $spec.Spans.Count
    $supports = @()
    for ($i = 0; $i -le $n; $i++) {
        $s = $spec.Supports[$i]
        $supports += [ordered]@{ id = $i; type = $s[0]; section = [ordered]@{ B = [decimal]$s[1]; H = [decimal]$s[2]; Dx = [decimal]($s[1] / 2); Dy = 0.0 } }
    }
    $spans = @()
    $stationId = 1
    $zoneSh = 1
    for ($k = 0; $k -lt $n; $k++) {
        $L = [decimal]$spec.Spans[$k]
        $leftClear = [decimal]($spec.Supports[$k][1] / 2)
        $rightClear = $L - [decimal]($spec.Supports[$k + 1][1] / 2)
        $clear = $rightClear - $leftClear
        $z1 = $leftClear + 50
        $z4 = $rightClear - 50
        $z2 = Round50 ($leftClear + $clear / 4)
        $z3 = $rightClear - (Round50 ($clear / 4))
        $st = $spec.Stirrup
        $zones = @(
            [ordered]@{ id = 1; StartDistance = $z1; EndDistance = $z2; Info = [ordered]@{ N = 0; Fi = $st[0]; A = $st[1]; SH = "$zoneSh" }; LegCount = 2; Type = 0; IsAdditional = $false },
            [ordered]@{ id = 2; StartDistance = $z2; EndDistance = $z3; Info = [ordered]@{ N = 0; Fi = $st[0]; A = $st[2]; SH = "$($zoneSh + 1)" }; LegCount = 2; Type = 0; IsAdditional = $false },
            [ordered]@{ id = 3; StartDistance = $z3; EndDistance = $z4; Info = [ordered]@{ N = 0; Fi = $st[0]; A = $st[1]; SH = "$($zoneSh + 2)" }; LegCount = 2; Type = 0; IsAdditional = $false }
        )
        $stations = @(
            [ordered]@{ id = $stationId; Label = "$($k + 1)A"; Distance = (Round50 ($leftClear + $clear / 6)); Reference = 0; IsVisible = $true },
            [ordered]@{ id = $stationId + 1; Label = "$($k + 1)B"; Distance = [decimal]($L / 2); Reference = 0; IsVisible = $true }
        )
        $stationId += 3
        $spans += [ordered]@{
            id = $k + 1; Length = $L; Section = [ordered]@{ B = [decimal]$spec.B; H = [decimal]$spec.H; Dx = [decimal]($spec.B / 2); Dy = 0.0 }
            StartLevel = 0.0; EndLevel = 0.0; StirrupZones = $zones
            StirrupSettings = [ordered]@{ Enabled = $true; UseCustomZones = $false; Distribution = 1; Fi = $st[0]; SpacingSupport = $st[1]; SpacingMiddle = $st[2]; Shape = 1; HasAdditional = $false; AdditionalLikeMain = $false; AdditionalFi = 8; AdditionalSpacing = 600; AdditionalShape = 13 }
            SectionStations = $stations; SubPoints = @()
            Slab = [ordered]@{ Left = [ordered]@{ IsEnabled = $true; Thickness = 120.0; OffsetFromBeamTop = 0.0 }; Right = [ordered]@{ IsEnabled = $true; Thickness = 120.0; OffsetFromBeamTop = 0.0 } }
            List_Profile = @(); Selected_Object = $false; Type_Beam = 0; HasCustomProfilePoints = $false
        }
    }
    # Thép: 1 = Kieu2 (neo vào gối), AutoLeft = 2, AutoRight = 3; StandardRebarStationsVersion = 0 để app chuẩn hóa mốc L/3, L/8 khi mở.
    $design = @()
    $barId = 1
    $design += New-Bar $barId 2 $spec.TopI[1] '1' 2 0 (New-Node 1 0) (New-Node 1 $n); $barId++
    $design += New-Bar $barId $spec.BotI[0] $spec.BotI[1] '2' 1 0 (New-Node 1 0) (New-Node 1 $n); $barId++
    $mark = 3
    for ($i = 0; $i -le $n; $i++) {
        if ($i -eq 0) {
            $c = [decimal]$spec.Spans[0] - $spec.Supports[0][1] / 2 - $spec.Supports[1][1] / 2
            $sNode = New-Node 1 0
            $eNode = New-Node 1 1 $true 0 (Round50 ($spec.Supports[0][1] / 2 + $c / 3)) 2
        } elseif ($i -eq $n) {
            $c = [decimal]$spec.Spans[$n - 1] - $spec.Supports[$n - 1][1] / 2 - $spec.Supports[$n][1] / 2
            $sNode = New-Node 1 ($n - 1) $true ($n - 1) ([decimal]$spec.Spans[$n - 1] - $spec.Supports[$n][1] / 2 - (Round50 ($c / 3))) 3
            $eNode = New-Node 1 $n
        } else {
            $cl = [decimal]$spec.Spans[$i - 1] - $spec.Supports[$i - 1][1] / 2 - $spec.Supports[$i][1] / 2
            $cr = [decimal]$spec.Spans[$i] - $spec.Supports[$i][1] / 2 - $spec.Supports[$i + 1][1] / 2
            $sNode = New-Node 1 ($i - 1) $true ($i - 1) ([decimal]$spec.Spans[$i - 1] - $spec.Supports[$i][1] / 2 - (Round50 ($cl / 3))) 3
            $eNode = New-Node 1 ($i + 1) $true $i (Round50 ($spec.Supports[$i][1] / 2 + $cr / 3)) 2
        }
        $design += New-Bar $barId $spec.TopSupport[0] $spec.TopSupport[1] "$mark" 2 1 $sNode $eNode
        $barId++
        $mark++
    }
    for ($k = 0; $k -lt $n; $k++) {
        $L = [decimal]$spec.Spans[$k]
        if ($L -lt 5000) { continue }
        $leftClear = [decimal]($spec.Supports[$k][1] / 2)
        $rightClear = $L - [decimal]($spec.Supports[$k + 1][1] / 2)
        $c = $rightClear - $leftClear
        $sNode = New-Node 1 $k $true $k (Round50 ($leftClear + $c / 8)) 2
        $eNode = New-Node 1 ($k + 1) $true $k ($rightClear - (Round50 ($c / 8))) 3
        $design += New-Bar $barId $spec.BotAdd[0] $spec.BotAdd[1] "$mark" 1 1 $sNode $eNode
        $barId++
        $mark++
    }
    $levels = @(); for ($k = 0; $k -lt $n; $k++) { $levels += $spec.Level }
    [ordered]@{
        id = $beamId; Name = $spec.Name; Quantity = $spec.Qty
        SplitSpaceScales = @{}; FramedElevationScale = $null; FramedSectionScales = @{}; FramedSectionFrameScales = @{}; SplitSpaceFactors = @{}
        Model = [ordered]@{
            ShowDetachedLongitudinalBars = $false; id = $beamId; IsFoundationBeam = $false; IsRoofBeam = $spec.Roof
            SoNhip = $n; Level = $levels; LabelAxit = $spec.Axes; List_Support = $supports; List_Beam = $spans
            Bar_Info = [ordered]@{ N = 0; Fi = 0; A = 0; SH = $null }; Design = $design
            StandardRebarStationsVersion = 0; RebarNotePositions = @{}; RebarNoteLeftSides = @{}; MiddleStirrups = @(); HangerBars = @(); BarCapacity = 2
        }
    }
}

$col = 10; $bm = 30
$c300 = @($col, 300, 900); $c400 = @($col, 400, 900); $c500 = @($col, 500, 900)
$floors = @(
    @{ Name = 'Tầng 2'; Level = '+3.900'; Roof = $false; Beams = @(
        @{ Name = 'D1 (trục A)'; Qty = 1; Axes = @('1','2','3','4','5'); Spans = @(4200,6000,6000,4200); B = 220; H = 500; Supports = @($c300,$c400,$c400,$c400,$c300); TopI = @(2,18); BotI = @(2,18); TopSupport = @(2,18); BotAdd = @(2,18); Stirrup = @(8,100,200) },
        @{ Name = 'D2 (trục B, C)'; Qty = 2; Axes = @('1','2','3','4','5'); Spans = @(4200,6000,6000,4200); B = 250; H = 600; Supports = @($c400,$c500,$c500,$c500,$c400); TopI = @(2,20); BotI = @(2,20); TopSupport = @(2,22); BotAdd = @(2,18); Stirrup = @(8,100,200) },
        @{ Name = 'D3 (trục 2, 4)'; Qty = 2; Axes = @('A','B','C','D'); Spans = @(5400,2400,5400); B = 250; H = 550; Supports = @($c400,$c500,$c500,$c400); TopI = @(2,20); BotI = @(2,20); TopSupport = @(2,20); BotAdd = @(2,20); Stirrup = @(8,100,200) },
        @{ Name = 'D4 (trục 3)'; Qty = 1; Axes = @('A','B','C','D'); Spans = @(5400,2400,5400); B = 300; H = 600; Supports = @($c400,$c500,$c500,$c400); TopI = @(2,20); BotI = @(2,20); TopSupport = @(2,22); BotAdd = @(2,20); Stirrup = @(8,100,200) },
        @{ Name = 'D5 (trục 1, 5)'; Qty = 2; Axes = @('A','B','C','D'); Spans = @(5400,2400,5400); B = 220; H = 450; Supports = @($c300,$c400,$c400,$c300); TopI = @(2,16); BotI = @(2,16); TopSupport = @(2,16); BotAdd = @(2,16); Stirrup = @(6,100,200) },
        @{ Name = 'DP1 (dầm phụ)'; Qty = 4; Axes = @('2','3'); Spans = @(5800); B = 200; H = 400; Supports = @(@($bm,250,600),@($bm,300,600)); TopI = @(2,14); BotI = @(2,16); TopSupport = @(2,14); BotAdd = @(2,16); Stirrup = @(6,150,200) }
    ) },
    @{ Name = 'Tầng mái'; Level = '+11.700'; Roof = $true; Beams = @(
        @{ Name = 'DM1 (trục A, D)'; Qty = 2; Axes = @('1','2','3','4','5'); Spans = @(4200,6000,6000,4200); B = 220; H = 500; Supports = @($c300,$c300,$c300,$c300,$c300); TopI = @(2,16); BotI = @(2,18); TopSupport = @(2,16); BotAdd = @(2,16); Stirrup = @(6,100,200) },
        @{ Name = 'DM2 (trục 3)'; Qty = 1; Axes = @('A','B','C','D'); Spans = @(5400,2400,5400); B = 250; H = 550; Supports = @($c300,$c400,$c400,$c300); TopI = @(2,18); BotI = @(2,18); TopSupport = @(2,18); BotAdd = @(2,18); Stirrup = @(8,150,200) },
        @{ Name = 'DM3 (sảnh, trục 4-5)'; Qty = 1; Axes = @('4','5'); Spans = @(7800); B = 300; H = 700; Supports = @($c500,$c500); TopI = @(2,22); BotI = @(2,22); TopSupport = @(2,22); BotAdd = @(2,22); Stirrup = @(8,100,200) },
        @{ Name = 'DPM (dầm phụ mái)'; Qty = 2; Axes = @('A','A1','B'); Spans = @(3000,2400); B = 200; H = 350; Supports = @(@($bm,220,500),@($bm,200,400),@($bm,250,550)); TopI = @(2,14); BotI = @(2,14); TopSupport = @(2,14); BotAdd = @(2,14); Stirrup = @(6,150,200) }
    ) }
)

$beamId = 1
$floorList = @()
$floorId = 1
foreach ($f in $floors) {
    $beams = @()
    foreach ($spec in $f.Beams) {
        $spec.Level = $f.Level
        $spec.Roof = $f.Roof
        $beams += New-Beam $spec $beamId
        $beamId++
    }
    $floorList += [ordered]@{ id = $floorId; Name = $f.Name; Level = $f.Level; Beams = $beams }
    $floorId++
}

# Bản vẽ A3 tỷ lệ 1:25, ngắt tại trục, mặt cắt xếp cạnh mặt đứng.
$tpl.RenderSettings.SplitDrawing.Method = 0
$tpl.RenderSettings.SplitDrawing.Arrangement = 1
$tpl.RenderSettings.SplitDrawing.Place_Full_In_Frame = $false
$project = [ordered]@{
    ProjectId = [guid]::NewGuid().ToString(); RenderSettings = $tpl.RenderSettings; SectionNoteSettings = $tpl.SectionNoteSettings
    CommonDrawingConfig = $tpl.CommonDrawingConfig; Version = $tpl.Version; Name = 'Công trình mẫu - Nhà văn phòng 3 tầng'
    Floors = $floorList; SelectedFloorId = 0; SelectedBeamId = 0
}
$json = $project | ConvertTo-Json -Depth 30 -Compress
[IO.File]::WriteAllText($Output, $json, (New-Object Text.UTF8Encoding($false)))
"OK $Output ($((Get-Item $Output).Length) bytes, $($beamId - 1) dầm)"
