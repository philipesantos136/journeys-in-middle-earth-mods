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
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('300B', 9901)) 'da praça da vila' 'Ch1 square 300B'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('207A', 9901)) 'da pequena ponte sobre o riacho' 'Ch1 bridge 207A'
Assert-Equal ([JimeMods.MapTopologyRules]::GetLandmarkPhraseForTileId('999Z', 9902)) 'da trilha enevoada' 'Fallback phrase'

# 6. Guardrails estaticos nos controladores Cap. 1 e Cap. 2
$ch1Src = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\Chapter1Controller.cs')
$ch2Src = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\Chapter2Controller.cs')

$ch2ResetMatch = [regex]::Match($ch2Src, 'public static void ResetAndPersistState\(\)\s*\{(?<body>[\s\S]*?)\}')
Assert-True $ch2ResetMatch.Success 'Chapter2Controller.ResetAndPersistState found'
$ch2ResetBody = $ch2ResetMatch.Groups['body'].Value
Assert-True ($ch2ResetBody -notmatch 'CurrentPlan\.Clear\(\)') 'Chapter2Controller.ResetAndPersistState must NOT call CurrentPlan.Clear()'
Assert-True ($ch2ResetBody -match 'SyncSpecialSectionIdsFromPlan\(\)') 'Chapter2Controller.ResetAndPersistState must call SyncSpecialSectionIdsFromPlan()'

$ch1ResetMatch = [regex]::Match($ch1Src, 'public static void ResetAndPersistState\(\)\s*\{(?<body>[\s\S]*?)\}')
Assert-True $ch1ResetMatch.Success 'Chapter1Controller.ResetAndPersistState found'
$ch1ResetBody = $ch1ResetMatch.Groups['body'].Value
Assert-True ($ch1ResetBody -match 'SyncBagEndSectionIdFromPlan\(\)') 'Chapter1Controller.ResetAndPersistState must call SyncBagEndSectionIdFromPlan()'

foreach ($pair in @(@{ Name = 'Chapter1Controller.cs'; Src = $ch1Src }, @{ Name = 'Chapter2Controller.cs'; Src = $ch2Src })) {
    Assert-True ($pair.Src -match 'MapTopologyRules\.CalculateBranchCount') "$($pair.Name) must call MapTopologyRules.CalculateBranchCount"
    Assert-True ($pair.Src -match 'MapTopologyRules\.BuildBranchAssignmentPlan') "$($pair.Name) must call MapTopologyRules.BuildBranchAssignmentPlan"
    Assert-True ($pair.Src -match 'MapTopologyRules\.FindNextLandmarkSectionOnPath') "$($pair.Name) must call MapTopologyRules.FindNextLandmarkSectionOnPath"
    Assert-True ($pair.Src -match 'MapTopologyRules\.GetLandmarkPhraseForTileId') "$($pair.Name) must call MapTopologyRules.GetLandmarkPhraseForTileId"

    Assert-True ($pair.Src -match 'TileBoundsDirtyField') "$($pair.Name) must define TileBoundsDirtyField"
    Assert-True ($pair.Src -match 'MarkSectionBoundsDirty') "$($pair.Name) must define/use MarkSectionBoundsDirty"
    Assert-True ($pair.Src -match 'ComputeLiveTileCenter') "$($pair.Name) must define/use ComputeLiveTileCenter"
    Assert-True ($pair.Src -match 'RefreshAllMapBounds') "$($pair.Name) must define/use RefreshAllMapBounds"

    foreach ($fnName in @('TryAttachSpreadToStart', 'TryAttachScoredToTargets')) {
        $fnMatch = [regex]::Match($pair.Src, "private static bool $fnName\([^)]*\)\s*\{(?<body>[\s\S]*?)\r?\n        \}")
        Assert-True $fnMatch.Success "$($pair.Name).$fnName found"
        $fnBody = $fnMatch.Groups['body'].Value
        Assert-True ($fnBody -notmatch '\btile\.Bounds\b') "$($pair.Name).$fnName must NOT read tile.Bounds (freezes _boundsDirty)"
    }
}

Write-Output 'Map topology rules & guardrails: PASS'
