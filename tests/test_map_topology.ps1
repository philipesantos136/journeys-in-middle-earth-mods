$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesSource = Join-Path $repoRoot 'runtime\MapTopologyRules.cs'
if (!(Test-Path $rulesSource)) { throw "Missing $rulesSource" }

Add-Type -TypeDefinition (Get-Content -Raw -Encoding UTF8 $rulesSource) -WarningAction SilentlyContinue

function Assert-Equal($actual, $expected, $label) {
    if ($actual -ne $expected) {
        throw "ASSERT FAILED ($label): expected '$expected'; got '$actual'"
    }
}

function Assert-True($condition, $message) {
    if (-not $condition) {
        throw "ASSERT FAILED: $message"
    }
}

# 1. CalculateBranchCount
Assert-Equal ([JimeMods.MapTopologyRules]::CalculateBranchCount(3)) 1 '3 tiles -> 1 branch'
foreach ($n in 4..8) {
    Assert-Equal ([JimeMods.MapTopologyRules]::CalculateBranchCount($n)) 2 "$n tiles -> 2 branches"
}
foreach ($n in 9..16) {
    Assert-Equal ([JimeMods.MapTopologyRules]::CalculateBranchCount($n)) 3 "$n tiles -> 3 branches"
}

# 2. Exaustivo Cap. 1 (6..11 tiles, climaxReserved = 1)
foreach ($total in 6..11) {
    $bCount = [JimeMods.MapTopologyRules]::CalculateBranchCount($total)
    for ($climax = 0; $climax -lt $bCount; $climax++) {
        $targets = [JimeMods.MapTopologyRules]::ComputeBranchTargetSizes($total, $bCount, 1, $climax)
        Assert-Equal $targets.Length $bCount "Ch1 targets len ($total/$bCount/$climax)"
        $sum = 0; $min = 999; $max = -1
        foreach ($sz in $targets) {
            $sum += $sz
            if ($sz -lt $min) { $min = $sz }
            if ($sz -gt $max) { $max = $sz }
        }
        Assert-Equal $sum ($total - 1) "Ch1 sum ($total/$bCount/$climax)"
        Assert-True ($min -ge 2) "Ch1 no dead-end root ($total/$bCount/$climax): min=$min"
        Assert-True ($targets[$climax] -ge 2) "Ch1 climax branch size ($total/$bCount/$climax)"
        Assert-True (($max - $min) -le 1) "Ch1 balanced ($total/$bCount/$climax): min=$min max=$max"

        $plan = [JimeMods.MapTopologyRules]::BuildBranchAssignmentPlan($total, $bCount, 1, $climax)
        Assert-Equal $plan.Length ($total - 2) "Ch1 plan len ($total/$bCount/$climax)"
        for ($i = 0; $i -lt $bCount; $i++) {
            Assert-Equal $plan[$i] $i "Ch1 root order slot $i ($total/$bCount/$climax)"
        }
        $counts = New-Object int[] $bCount
        foreach ($b in $plan) { $counts[$b]++ }
        $counts[$climax] += 1
        for ($b = 0; $b -lt $bCount; $b++) {
            Assert-Equal $counts[$b] $targets[$b] "Ch1 plan matches target branch $b ($total/$bCount/$climax)"
        }
    }
}

# 3. Exaustivo Cap. 2 (11..16 tiles, climaxReserved = 2, 3 branches e fallback 2 branches)
foreach ($total in 11..16) {
    foreach ($bCount in @(3, 2)) {
        for ($climax = 0; $climax -lt $bCount; $climax++) {
            $targets = [JimeMods.MapTopologyRules]::ComputeBranchTargetSizes($total, $bCount, 2, $climax)
            Assert-Equal $targets.Length $bCount "Ch2 targets len ($total/$bCount/$climax)"
            $sum = 0; $min = 999; $max = -1
            foreach ($sz in $targets) {
                $sum += $sz
                if ($sz -lt $min) { $min = $sz }
                if ($sz -gt $max) { $max = $sz }
            }
            Assert-Equal $sum ($total - 1) "Ch2 sum ($total/$bCount/$climax)"
            Assert-True ($min -ge 3) "Ch2 >=2 hidden tiles per front ($total/$bCount/$climax): min=$min"
            Assert-True ($targets[$climax] -ge 4) "Ch2 climax branch >=4 ($total/$bCount/$climax)"
            Assert-True (($max - $min) -le 1) "Ch2 balanced ($total/$bCount/$climax): min=$min max=$max"

            $plan = [JimeMods.MapTopologyRules]::BuildBranchAssignmentPlan($total, $bCount, 2, $climax)
            Assert-Equal $plan.Length ($total - 3) "Ch2 plan len ($total/$bCount/$climax)"
            for ($i = 0; $i -lt $bCount; $i++) {
                Assert-Equal $plan[$i] $i "Ch2 root order slot $i ($total/$bCount/$climax)"
            }
            $counts = New-Object int[] $bCount
            foreach ($b in $plan) { $counts[$b]++ }
            $counts[$climax] += 2
            for ($b = 0; $b -lt $bCount; $b++) {
                Assert-Equal $counts[$b] $targets[$b] "Ch2 plan matches target branch $b ($total/$bCount/$climax)"
            }
        }
    }
}

# 4. FindNextLandmarkSectionOnPath
# Grafo: 4 - 1 - 0 - 2 - 5 - 9
$parentsFrom1 = [int[]]@(1, -1, 0, -1, 1, 2, -1, -1, -1, 5)
Assert-Equal ([JimeMods.MapTopologyRules]::FindNextLandmarkSectionOnPath($parentsFrom1, 1, 9)) 2 'Path through 0 skips 0 and picks root 2'
$parentsFrom2 = [int[]]@(2, 0, -1, -1, 1, 2, -1, -1, -1, 5)
Assert-Equal ([JimeMods.MapTopologyRules]::FindNextLandmarkSectionOnPath($parentsFrom2, 2, 9)) 5 'Direct path returns step 5'
$parentsAdj = [int[]]@(-1, -1, -1, -1, -1, -1, -1, -1, -1, 2)
Assert-Equal ([JimeMods.MapTopologyRules]::FindNextLandmarkSectionOnPath($parentsAdj, 2, 9)) -1 'Adjacent target returns -1'
Assert-Equal ([JimeMods.MapTopologyRules]::FindNextLandmarkSectionOnPath($parentsFrom1, 1, 1)) -1 'Same section returns -1'
Assert-Equal ([JimeMods.MapTopologyRules]::FindNextLandmarkSectionOnPath($parentsFrom1, 1, 3)) -1 'Unreachable returns -1'

# 5. GetLandmarkPhraseForTileId
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('403B', 9902)) 'da ponte de madeira sobre o rio' 'Ch2 bridge 403B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('210A', 9902)) 'do lamaçal fundo' 'Ch2 mud 210A'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('202B', 9903)) 'da ponte de pedra sobre as corredeiras' 'Ch3 bridge 202B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('311A', 9903)) 'do pináculo cortante batido pelo vento' 'Ch3 spire 311A'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('214B', 9903)) 'da fenda do abrigo seco' 'Ch3 shelter 214B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('213B', 9903)) 'da rachadura escura no fundo da caverna' 'Ch3 crack 213B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('300B', 9901)) 'da praça da vila' 'Ch1 square 300B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('207A', 9901)) 'da pequena ponte sobre o riacho' 'Ch1 bridge 207A'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('999Z', 9902)) 'da trilha enevoada' 'Fallback phrase'

# 6. Continuidade visual de arestas e pontuacao hibrida ("nem Y, nem O")
Assert-True ([JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(0, $true, 0, $true)) 'Std <-> Std ok'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(500, $true, 700, $true)) 'Stream <-> Blocked forbidden'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(0, $true, 700, $true)) 'Std <-> Blocked forbidden'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(0, $true, 600, $true)) 'Std <-> Passage forbidden'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(200, $true, 0, $true)) 'Water <-> Std forbidden'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(100, $true, 0, $true)) 'Prohibited <-> Std forbidden'
Assert-True ([JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(500, $true, 500, $true)) 'Stream <-> Stream ok'
Assert-True ([JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(300, $true, 400, $true)) 'ShoreLeft <-> ShoreRight ok'
Assert-True ([JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(600, $true, 600, $true)) 'Passage(open) <-> Passage(open) ok'
Assert-True (-not [JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(600, $false, 600, $true)) 'Passage(closed) <-> Passage(open) forbidden'
Assert-True ([JimeMods.MapTopologyRules]::CanEdgeTraitsMatchVisually(700, $true, 700, $true)) 'Blocked <-> Blocked ok'
Assert-True (-not [JimeMods.MapTopologyRules]::IsWalkableVisualConnection(700, $true, 700, $true)) 'Blocked <-> Blocked not walkable'
Assert-True ([JimeMods.MapTopologyRules]::IsWalkableVisualConnection(600, $true, 600, $true)) 'Passage(open) <-> Passage(open) walkable'
Assert-True ([JimeMods.MapTopologyRules]::IsChokepointOrDividerTileId('403B')) '403B is divider tile'
Assert-True ([JimeMods.MapTopologyRules]::IsChokepointOrDividerTileId('207A')) '207A is divider tile'
Assert-True ([JimeMods.MapTopologyRules]::IsChokepointOrDividerTileId('202B')) '202B is divider tile'
Assert-True ([JimeMods.MapTopologyRules]::IsChokepointOrDividerTileId('305B')) '305B is divider tile'
Assert-True (-not [JimeMods.MapTopologyRules]::IsChokepointOrDividerTileId('203A')) '203A is not divider tile'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('314A', 9902)) 'do lamaçal fundo' 'Ch2 mud 314A'

$hybridRootIso = [JimeMods.MapTopologyRules]::ScoreHybridRootPlacement(1, 0, 6.0, $true, $false, 0.0)
$hybridRootClumped = [JimeMods.MapTopologyRules]::ScoreHybridRootPlacement(2, 0, 2.0, $true, $true, 0.0)
Assert-True ($hybridRootIso -gt $hybridRootClumped) 'Hybrid isolated root prefers separated placement'

$hybridStreamMatch = [JimeMods.MapTopologyRules]::ScoreHybridBranchPlacement(2, 1, 1, 14.0, 6.0, $false, $false, $false, $false, 0.0)
$hybridDryMatch = [JimeMods.MapTopologyRules]::ScoreHybridBranchPlacement(2, 1, 0, 14.0, 6.0, $false, $false, $false, $false, 0.0)
$hybridIsoViolation = [JimeMods.MapTopologyRules]::ScoreHybridBranchPlacement(3, 2, 1, 12.0, 5.0, $true, $false, $false, $true, 0.0)
$hybridStartLeak = [JimeMods.MapTopologyRules]::ScoreHybridBranchPlacement(3, 2, 1, 12.0, 3.0, $false, $false, $true, $false, 0.0)
Assert-True ($hybridStreamMatch -gt $hybridDryMatch) 'Hybrid branch strongly rewards visual feature edge match'
Assert-True ($hybridDryMatch -gt $hybridIsoViolation) 'Hybrid branch heavily penalizes branch isolation violation'
Assert-True ($hybridDryMatch -gt $hybridStartLeak) 'Hybrid branch heavily penalizes touching Start'

$hybridCaveFlush = [JimeMods.MapTopologyRules]::ScoreHybridClimaxPlacement(3, 3, 18.0, 10.0, $false, $false, 0.0)
$hybridCaveSingle = [JimeMods.MapTopologyRules]::ScoreHybridClimaxPlacement(1, 1, 18.0, 10.0, $false, $false, 0.0)
$hybridCaveForeign = [JimeMods.MapTopologyRules]::ScoreHybridClimaxPlacement(3, 3, 18.0, 10.0, $false, $true, 0.0)
Assert-True ($hybridCaveFlush -gt $hybridCaveSingle) 'Hybrid climax prefers flush cave mouth lock'
Assert-True ($hybridCaveSingle -gt $hybridCaveForeign) 'Hybrid climax penalizes foreign branch touch'

# 6b. ScoreCompactRootPlacement / ScoreCompactClusterPlacement / ScoreCompactClimaxPlacement
$rootSpread = [JimeMods.MapTopologyRules]::ScoreCompactRootPlacement(1, 1, 3.0, 0.0)
$rootCluster = [JimeMods.MapTopologyRules]::ScoreCompactRootPlacement(1, 1, 1.0, 0.0)
$rootMultiEdge = [JimeMods.MapTopologyRules]::ScoreCompactRootPlacement(3, 1, 1.5, 0.0)
Assert-True ($rootMultiEdge -gt $rootCluster) 'Compact root rewards multi-edge contact'
Assert-True ($rootSpread -gt $rootCluster) 'Compact root breaks ties by separating roots around Start'

$clusterMultiEdge = [JimeMods.MapTopologyRules]::ScoreCompactClusterPlacement(3, 1, 2, 10.0, 60.0, 4.0, $false, $false, 0.0)
$clusterDangling = [JimeMods.MapTopologyRules]::ScoreCompactClusterPlacement(1, 1, 1, 10.0, 60.0, 4.0, $false, $false, 0.0)
Assert-True ($clusterMultiEdge -gt $clusterDangling) 'Compact cluster prefers multi-edge bridge over dangling edge'

$clusterCompactSpan = [JimeMods.MapTopologyRules]::ScoreCompactClusterPlacement(2, 1, 1, 8.0, 50.0, 3.0, $false, $false, 0.0)
$clusterElongatedY = [JimeMods.MapTopologyRules]::ScoreCompactClusterPlacement(2, 1, 1, 16.0, 140.0, 6.0, $false, $false, 0.0)
Assert-True ($clusterCompactSpan -gt $clusterElongatedY) 'Compact cluster prefers smaller span/area over elongated Y'

$clusterStartLeak = [JimeMods.MapTopologyRules]::ScoreCompactClusterPlacement(3, 2, 2, 8.0, 50.0, 3.0, $true, $true, 0.0)
Assert-True ($clusterDangling -gt $clusterStartLeak) 'Compact cluster heavily penalizes touchesStartWalkable'

$climaxClean = [JimeMods.MapTopologyRules]::ScoreCompactClimaxPlacement(2, 1, 2, 10.0, 8.0, 8.5, $true, $false, 0.0)
$climaxStartLeak = [JimeMods.MapTopologyRules]::ScoreCompactClimaxPlacement(3, 2, 2, 9.0, 8.0, 8.5, $true, $true, 0.0)
$climaxDangling = [JimeMods.MapTopologyRules]::ScoreCompactClimaxPlacement(1, 1, 1, 14.0, 8.0, 8.5, $false, $false, 0.0)
Assert-True ($climaxClean -gt $climaxStartLeak) 'Compact climax heavily penalizes touchesStartWalkable'
Assert-True ($climaxClean -gt $climaxDangling) 'Compact climax prefers interlocking branch placement'

# 7. Guardrails estaticos em CustomMissionEngine e nos controladores Cap. 1 e Cap. 2
$engineSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\CustomMissionEngine.cs')
$ch1Src = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\Chapter1Controller.cs')
$ch2Src = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\Chapter2Controller.cs')
$ch3Src = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\Chapter3Controller.cs')

Assert-True ($engineSrc -match 'TileBoundsDirtyField') 'CustomMissionEngine.cs must define TileBoundsDirtyField'
Assert-True ($engineSrc -match 'MarkSectionBoundsDirty') 'CustomMissionEngine.cs must define MarkSectionBoundsDirty'
Assert-True ($engineSrc -match 'ComputeLiveTileCenter') 'CustomMissionEngine.cs must define ComputeLiveTileCenter'
Assert-True ($engineSrc -match 'RefreshAllMapBounds') 'CustomMissionEngine.cs must define RefreshAllMapBounds'

Assert-True ($engineSrc -match 'CanEdgesMatchVisually') 'CustomMissionEngine.cs must define CanEdgesMatchVisually'
Assert-True ($engineSrc -match 'IsWaterwayCorridorBlocked') 'CustomMissionEngine.cs must define IsWaterwayCorridorBlocked'

foreach ($fnName in @('TryAttachCompactRootToStart', 'TryAttachCompactClusterTile', 'EvaluateBestSnapForSection', 'TryPickAndAttachBestBranchTile')) {
    $fnMatches = [regex]::Matches($engineSrc, "(?:public|private) static (?:bool|EvaluatedSnap) $fnName\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}")
    Assert-True ($fnMatches.Count -gt 0) "CustomMissionEngine.$fnName found"
    foreach ($fnMatch in $fnMatches) {
        $fnBody = $fnMatch.Groups['body'].Value
        Assert-True ($fnBody -notmatch '\btile\.Bounds\b') "CustomMissionEngine.$fnName must NOT read tile.Bounds (freezes _boundsDirty)"
    }
}

$ch2ResetMatch = [regex]::Match($ch2Src, 'public static void ResetAndPersistState\(\)\s*\{(?<body>[\s\S]*?)\}')
Assert-True $ch2ResetMatch.Success 'Chapter2Controller.ResetAndPersistState found'
$ch2ResetBody = $ch2ResetMatch.Groups['body'].Value
Assert-True ($ch2ResetBody -notmatch 'CurrentPlan\.Clear\(\)') 'Chapter2Controller.ResetAndPersistState must NOT call CurrentPlan.Clear()'
Assert-True ($ch2ResetBody -match 'SyncSpecialSectionIdsFromPlan\(\)') 'Chapter2Controller.ResetAndPersistState must call SyncSpecialSectionIdsFromPlan()'

$ch1ResetMatch = [regex]::Match($ch1Src, 'public static void ResetAndPersistState\(\)\s*\{(?<body>[\s\S]*?)\}')
Assert-True $ch1ResetMatch.Success 'Chapter1Controller.ResetAndPersistState found'
$ch1ResetBody = $ch1ResetMatch.Groups['body'].Value
Assert-True ($ch1ResetBody -match 'SyncBagEndSectionIdFromPlan\(\)') 'Chapter1Controller.ResetAndPersistState must call SyncBagEndSectionIdFromPlan()'

foreach ($pair in @(@{ Name = 'Chapter1Controller.cs'; Src = $ch1Src }, @{ Name = 'Chapter2Controller.cs'; Src = $ch2Src }, @{ Name = 'Chapter3Controller.cs'; Src = $ch3Src })) {
    Assert-True ($pair.Src -match 'MapTopologyRules\.CalculateBranchCount') "$($pair.Name) must call MapTopologyRules.CalculateBranchCount"
    Assert-True ($pair.Src -match 'MapTopologyRules\.BuildBranchAssignmentPlan') "$($pair.Name) must call MapTopologyRules.BuildBranchAssignmentPlan"
    Assert-True ($pair.Src -match 'MapTopologyRules\.FindNextLandmarkSectionOnPath') "$($pair.Name) must call MapTopologyRules.FindNextLandmarkSectionOnPath"
    Assert-True ($pair.Src -match 'MapTopologyRules\.GetLandmarkPhraseForTileId') "$($pair.Name) must call MapTopologyRules.GetLandmarkPhraseForTileId"

    Assert-True ($pair.Src -match 'CustomMissionEngine\.TryAttachCompactRootToStart') "$($pair.Name) must call CustomMissionEngine.TryAttachCompactRootToStart"
    Assert-True ($pair.Src -match 'CustomMissionEngine\.TryAttachCompactClusterTile') "$($pair.Name) must call CustomMissionEngine.TryAttachCompactClusterTile"
    Assert-True ($pair.Src -match 'CustomMissionEngine\.ComputeLiveTileCenter') "$($pair.Name) must call CustomMissionEngine.ComputeLiveTileCenter"
    Assert-True ($pair.Src -match 'CustomMissionEngine\.RefreshAllMapBounds') "$($pair.Name) must call CustomMissionEngine.RefreshAllMapBounds"
}

Write-Output 'Map topology rules & guardrails: PASS'
