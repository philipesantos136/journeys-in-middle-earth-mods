$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$srcRoot = Join-Path $repoRoot 'src'
$enginePath = Join-Path $srcRoot 'CustomMissionEngine.cs'
$launcherPath = Join-Path $srcRoot 'MissionLauncherPatches.cs'

if (!(Test-Path $enginePath)) { throw "Missing $enginePath" }
if (!(Test-Path $launcherPath)) { throw "Missing $launcherPath" }

function Strip-Comments([string]$text) {
    $noBlock = [regex]::Replace($text, '/\*[\s\S]*?\*/', '')
    return [regex]::Replace($noBlock, '(?m)//.*$', '')
}

$failures = New-Object System.Collections.Generic.List[string]
function Add-Failure([string]$msg) { $failures.Add($msg) }

$engineCode = Strip-Comments (Get-Content -Raw -Encoding UTF8 $enginePath)
$launcherCode = Strip-Comments (Get-Content -Raw -Encoding UTF8 $launcherPath)

# 1. Contratos obrigatorios em CustomMissionEngine.cs
$requiredEngineSymbols = @(
    'TileBoundsDirtyField',
    'SectionBoundsDirtyField',
    'MarkSectionBoundsDirty',
    'ComputeLiveTileCenter',
    'RefreshAllMapBounds',
    'FocusCameraSmooth',
    'SnapCameraSafe',
    'CoroutineRevealSingleTile',
    'CoroutineRevealUnexploredSections',
    'CoroutineRevealAnimatedNode',
    'CoroutineRevealTerrainBatch',
    'CoroutineRevealEncounterBatch',
    'CoroutineRevealDarknessNode',
    'SyncActiveEncountersForNodeVisibility',
    'EnsureFallingNodeSettled',
    'TryAttachCompactRootToStart',
    'TryAttachCompactClusterTile',
    'TryPickAndAttachBestBranchTile',
    'CanEdgesMatchVisually',
    'IsWaterwayCorridorBlocked',
    'ComputeNonOverlappingPosition',
    'PickExploredSpawnSpace',
    'CoroutineAnnounceAndPlaceEnemyGroup',
    'RegisterCustomThreatEvent',
    'TryDispatchCustomThreatEvent',
    'UI_TERRAIN_NODES_REVEAL_FORMATTED',
    'UI_SPAWN_GROUP_FORMAT'
)

foreach ($sym in $requiredEngineSymbols) {
    if ($engineCode -notmatch [regex]::Escape($sym)) {
        Add-Failure "CustomMissionEngine.cs must define/use '$sym'"
    }
}

# Evitar dependencia direta de UnityEngine.AnimationModule
if ($engineCode -match 'GetComponent\s*<\s*Animation\s*>') {
    Add-Failure 'CustomMissionEngine.cs must use reflection GetComponent("Animation") instead of GetComponent<Animation>()'
}

# 2. Proibicoes em CustomMissionEngine.cs
$bannedPatterns = @(
    'UI_PLACE_EXPLORE_TOKEN',
    'UI_PLACE_EXPLORE_TOKENS',
    'ShowNumberedChoiceMessage',
    'AddAdventureRule'
)
foreach ($pat in $bannedPatterns) {
    if ($engineCode -match ('\b' + [regex]::Escape($pat) + '\b')) {
        Add-Failure "CustomMissionEngine.cs must NOT contain '$pat'"
    }
}

# 3. Varredura dinamica de todos os Chapter*Controller.cs (atuais e futuros)
$controllerFiles = @(Get-ChildItem -Path $srcRoot -Filter 'Chapter*Controller.cs' | Sort-Object Name)
if ($controllerFiles.Count -lt 2) {
    Add-Failure "Expected at least 2 Chapter*Controller.cs files; found $($controllerFiles.Count)"
}

$requiredControllerCalls = @(
    'CustomMissionEngine.ComputeLiveTileCenter',
    'CustomMissionEngine.RefreshAllMapBounds',
    'CustomMissionEngine.TryAttachCompactRootToStart',
    'CustomMissionEngine.TryAttachCompactClusterTile',
    'CustomMissionEngine.CoroutineRevealUnexploredSections',
    'CustomMissionEngine.CoroutineRevealAnimatedNode',
    'CustomMissionEngine.ComputeNonOverlappingPosition'
)

foreach ($file in $controllerFiles) {
    $code = Strip-Comments (Get-Content -Raw -Encoding UTF8 $file.FullName)
    foreach ($pat in $bannedPatterns) {
        if ($code -match ('\b' + [regex]::Escape($pat) + '\b')) {
            Add-Failure "$($file.Name) must NOT contain '$pat'"
        }
    }
    foreach ($call in $requiredControllerCalls) {
        if ($code -notmatch [regex]::Escape($call)) {
            Add-Failure "$($file.Name) must call '$call'"
        }
    }
    foreach ($legacy in @('TryAttachSpreadToStart', 'TryAttachScoredToTargets')) {
        if ($code -match ('\b' + [regex]::Escape($legacy) + '\b')) {
            Add-Failure "$($file.Name) must NOT define/use legacy '$legacy'"
        }
    }
}

# 4. Varredura dinamica de todos os Chapter*Patches.cs
$patchFiles = @(Get-ChildItem -Path $srcRoot -Filter 'Chapter*Patches.cs' | Sort-Object Name)
if ($patchFiles.Count -lt 2) {
    Add-Failure "Expected at least 2 Chapter*Patches.cs files; found $($patchFiles.Count)"
}

foreach ($file in $patchFiles) {
    $code = Strip-Comments (Get-Content -Raw -Encoding UTF8 $file.FullName)
    $evMatch = [regex]::Match($code, 'public static class AdventureProcessEventPatch\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    if (!$evMatch.Success) {
        Add-Failure "$($file.Name) must define AdventureProcessEventPatch"
    } elseif ($evMatch.Groups['body'].Value -notmatch 'EmptyCoroutine\(\)') {
        Add-Failure "$($file.Name) AdventureProcessEventPatch must return EmptyCoroutine()"
    }
}

# 5. Patches globais em MissionLauncherPatches.cs
if ($launcherCode -notmatch 'typeof\(GameController\),\s*"CoroutinePerformThreatEvent"') {
    Add-Failure 'MissionLauncherPatches.cs must patch GameController.CoroutinePerformThreatEvent'
}
if ($launcherCode -notmatch 'typeof\(Adventure\),\s*"GetFSM"') {
    Add-Failure 'MissionLauncherPatches.cs must patch Adventure.GetFSM'
}
if ($launcherCode -notmatch 'CustomMissionEngine\.TryDispatchCustomThreatEvent') {
    Add-Failure 'MissionLauncherPatches.cs must dispatch via CustomMissionEngine.TryDispatchCustomThreatEvent'
}

# 6. Guardrails especificos do Capitulo 1 (mapa hibrido e bugs auditados)
$ch1Path = Join-Path $srcRoot 'Chapter1Controller.cs'
if (Test-Path $ch1Path) {
    $ch1Code = Strip-Comments (Get-Content -Raw -Encoding UTF8 $ch1Path)
    if ($ch1Code -notmatch 'yield\s+return\s+CoroutineEnsureBattleboardLoaded\s*\(\s*\)') {
        Add-Failure 'Chapter1Controller.cs must await CoroutineEnsureBattleboardLoaded()'
    }
    $bagEndMatch = [regex]::Match($ch1Code, 'private static IEnumerator CoroutineProcessBagEndEntry\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    if (!$bagEndMatch.Success -or $bagEndMatch.Groups['body'].Value -notmatch 'RemoveNodeById\s*\(\s*Chapter1Rules\.TokenDoor\s*\)') {
        Add-Failure 'Chapter1Controller.cs CoroutineProcessBagEndEntry must remove TokenDoor'
    }
    if ($ch1Code -notmatch 'SyncActiveEncountersForNodeVisibility') {
        Add-Failure 'Chapter1Controller.cs must call SyncActiveEncountersForNodeVisibility'
    }
    if ($ch1Code -notmatch 'CoroutineRevealTerrainBatch') {
        Add-Failure 'Chapter1Controller.cs must call CoroutineRevealTerrainBatch'
    }
    if ($ch1Code -notmatch 'CoroutineRevealEncounterBatch') {
        Add-Failure 'Chapter1Controller.cs must call CoroutineRevealEncounterBatch'
    }
    $recreateMatch = [regex]::Match($ch1Code, 'public static void RecreateFromSaveState\s*\(\s*\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    if (!$recreateMatch.Success -or $recreateMatch.Groups['body'].Value -notmatch 'UpdateVisibleMapBounds') {
        Add-Failure 'Chapter1Controller.cs RecreateFromSaveState must call UpdateVisibleMapBounds'
    }
    foreach ($tKey in @('TERRAIN_NODE_INFO_TABLES', 'TERRAIN_NODE_INFO_BARRELS', 'TERRAIN_NODE_INFO_FIRE')) {
        if ($ch1Code -notmatch ('"' + [regex]::Escape($tKey) + '"')) {
            Add-Failure "Chapter1Controller.cs must use native terrain key '$tKey'"
        }
    }
}

# 7. Guardrails especificos do Capitulo 2 (inimigos oficiais e marcos na Fase da Sombra)
$ch2Path = Join-Path $srcRoot 'Chapter2Controller.cs'
if (Test-Path $ch2Path) {
    $ch2Code = Strip-Comments (Get-Content -Raw -Encoding UTF8 $ch2Path)
    $originIdx = $ch2Code.IndexOf('TileSpace originSpace = node != null ? node.Space : null;')
    $destroyIdx = $ch2Code.IndexOf('DestroyChapterNode(node);')
    if ($originIdx -lt 0 -or $destroyIdx -lt 0 -or $originIdx -ge $destroyIdx) {
        Add-Failure 'Chapter2Controller.cs must capture originSpace BEFORE DestroyChapterNode(node)'
    }
    if ($ch2Code -notmatch 'CustomMissionEngine\.CoroutineAnnounceAndPlaceEnemyGroup') {
        Add-Failure 'Chapter2Controller.cs must call CustomMissionEngine.CoroutineAnnounceAndPlaceEnemyGroup'
    }
    if ($ch2Code -notmatch 'CustomMissionEngine\.RegisterCustomThreatEvent') {
        Add-Failure 'Chapter2Controller.cs must call CustomMissionEngine.RegisterCustomThreatEvent'
    }
}

# 8. Guardrails especificos do Capitulo 3 (terreno colapsavel, inimigos oficiais e marcos na Fase da Sombra)
$ch3Path = Join-Path $srcRoot 'Chapter3Controller.cs'
if (Test-Path $ch3Path) {
    $ch3Code = Strip-Comments (Get-Content -Raw -Encoding UTF8 $ch3Path)
    $originIdx3 = $ch3Code.IndexOf('TileSpace originSpace = node != null ? node.Space : null;')
    $destroyIdx3 = $ch3Code.IndexOf('DestroyChapterNode(node);')
    if ($originIdx3 -lt 0 -or $destroyIdx3 -lt 0 -or $originIdx3 -ge $destroyIdx3) {
        Add-Failure 'Chapter3Controller.cs must capture originSpace BEFORE DestroyChapterNode(node)'
    }
    if ($ch3Code -notmatch 'CustomMissionEngine\.CoroutineAnnounceAndPlaceEnemyGroup') {
        Add-Failure 'Chapter3Controller.cs must call CustomMissionEngine.CoroutineAnnounceAndPlaceEnemyGroup'
    }
    if ($ch3Code -notmatch 'CustomMissionEngine\.RegisterCustomThreatEvent') {
        Add-Failure 'Chapter3Controller.cs must call CustomMissionEngine.RegisterCustomThreatEvent'
    }
    if ($ch3Code -notmatch 'Chapter3Rules\.SelectCollapsibleSectionId') {
        Add-Failure 'Chapter3Controller.cs must call Chapter3Rules.SelectCollapsibleSectionId'
    }
    if ($ch3Code -notmatch 'SetVisibility\s*\(\s*false\s*,\s*true\s*\)') {
        Add-Failure 'Chapter3Controller.cs must use HideTile native SetVisibility(false, true)'
    }
    $restoreMatch3 = [regex]::Match($ch3Code, 'public static void RestoreJourneyMap\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    if (!$restoreMatch3.Success -or $restoreMatch3.Groups['body'].Value -notmatch 'LoadStateFromSave\s*\(\s*\)') {
        Add-Failure 'Chapter3Controller.cs RestoreJourneyMap must call LoadStateFromSave()'
    }
    $recreateMatch3 = [regex]::Match($ch3Code, 'public static void RecreateFromSaveState\s*\(\s*\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    if (!$recreateMatch3.Success -or $recreateMatch3.Groups['body'].Value -notmatch 'TileCloudPairs') {
        Add-Failure 'Chapter3Controller.cs RecreateFromSaveState must clean up TileCloudPairs for collapsed tile'
    }
}

# 9. Guardrails de spawn seguro e registro de localizacao no seletor
$pickMatch = [regex]::Match($engineCode, 'public static TileSpace PickExploredSpawnSpace\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
if (!$pickMatch.Success -or $pickMatch.Groups['body'].Value -notmatch 'preferredSpace\.Tile\.IsVisible') {
    Add-Failure 'CustomMissionEngine.PickExploredSpawnSpace must validate preferredSpace.Tile.IsVisible'
}
$selectorModalPath = Join-Path $srcRoot 'MissionSelectorModal.cs'
if ($selectorModalPath -and (Test-Path $selectorModalPath)) {
    $selectorModalCode = Strip-Comments (Get-Content -Raw -Encoding UTF8 $selectorModalPath)
    if ($selectorModalCode -notmatch 'Chapter3Localization\.RegisterAll\s*\(\s*\)') {
        Add-Failure 'MissionSelectorModal.cs must call Chapter3Localization.RegisterAll()'
    }
}

# 10. Guardrails contra escuridao sobre escuridao impressa e tokens fora do hex
$nonOverlapMatch = [regex]::Match($engineCode, 'public static Vector3 ComputeNonOverlappingPosition\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
if (!$nonOverlapMatch.Success) {
    Add-Failure 'CustomMissionEngine.ComputeNonOverlappingPosition not found'
} else {
    $noBody = $nonOverlapMatch.Groups['body'].Value
    if ($nonOverlapMatch.Value -notmatch 'excludePrintedDarkness') {
        Add-Failure 'ComputeNonOverlappingPosition must accept excludePrintedDarkness'
    }
    if ($noBody -notmatch 'sp\.HasDarkness') {
        Add-Failure 'ComputeNonOverlappingPosition must check sp.HasDarkness'
    }
    if ($noBody -match '\b0\.95f\b|\b1\.25f\b') {
        Add-Failure 'ComputeNonOverlappingPosition must NOT use oversized radial offsets 0.95f/1.25f (> hex apothem 0.871)'
    }
}
foreach ($ctrlPair in @(@{ Name = 'Chapter2Controller.cs'; Path = $ch2Path }, @{ Name = 'Chapter3Controller.cs'; Path = $ch3Path })) {
    if (Test-Path $ctrlPair.Path) {
        $cc = Strip-Comments (Get-Content -Raw -Encoding UTF8 $ctrlPair.Path)
        if ($cc -notmatch 'excludePrintedDarkness\s*:\s*nodeType\s*==\s*GameNodeTypes\.Darkness') {
            Add-Failure "$($ctrlPair.Name) must pass excludePrintedDarkness: nodeType == GameNodeTypes.Darkness"
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Output "Custom mission engine guardrails: FAIL ($($failures.Count) problemas)"
    foreach ($f in $failures) {
        Write-Output "  - $f"
    }
    exit 1
}

Write-Output "Custom mission engine guardrails: PASS ($($controllerFiles.Count) controllers, $($patchFiles.Count) patch files)"
