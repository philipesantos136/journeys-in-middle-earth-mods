$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesSource = Join-Path $repoRoot 'runtime\Chapter3Rules.cs'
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

# 1. Constantes e escalonamento 2-7 jogadores
Assert-Equal ([JimeMods.Chapter3Rules]::CampaignId) 99 'CampaignId'
Assert-Equal ([JimeMods.Chapter3Rules]::AdventureId) 9903 'AdventureId'
Assert-Equal ([JimeMods.Chapter3Rules]::ClampPlayerCount(1)) 2 'Clamp low -> 2'
Assert-Equal ([JimeMods.Chapter3Rules]::ClampPlayerCount(9)) 7 'Clamp high -> 7'
Assert-Equal ([JimeMods.Chapter3Rules]::CalculateJourneyTileCount(2)) 11 '2p -> 11 tiles'
Assert-Equal ([JimeMods.Chapter3Rules]::CalculateJourneyTileCount(4)) 13 '4p -> 13 tiles'
Assert-Equal ([JimeMods.Chapter3Rules]::CalculateJourneyTileCount(7)) 16 '7p -> 16 tiles'
Assert-Equal ([JimeMods.Chapter3Rules]::GetThreatLimit(2)) 56 'Threat limit 2p'
Assert-Equal ([JimeMods.Chapter3Rules]::GetThreatLimit(7)) 136 'Threat limit 7p'
Assert-Equal ([JimeMods.Chapter3Rules]::GetThreatMilestone1(4)) 30 'M1 4p (35% de 88)'
Assert-Equal ([JimeMods.Chapter3Rules]::GetThreatMilestone2(4)) 66 'M2 4p (75% de 88)'
Assert-Equal ([JimeMods.Chapter3Rules]::GetBarricadeTarget(2)) 3 'Barricade target 2p'
Assert-Equal ([JimeMods.Chapter3Rules]::GetBarricadeMaxCounter(2)) 6 'Barricade max counter 2p floor 6'
Assert-Equal ([JimeMods.Chapter3Rules]::GetBarricadeMaxCounter(7)) 14 'Barricade max counter 7p'

# 2. Catalogo de 16 pecas sem colisao fisica A/B + fallback JME01
$corePlusExtra = @([JimeMods.Chapter3Rules]::CoreTileIds) + @([JimeMods.Chapter3Rules]::ExtraTileIds)
Assert-Equal $corePlusExtra.Length 16 'Core + Extra = 16 tiles'
Assert-True (-not [JimeMods.Chapter3Rules]::HasDuplicatePhysicalTileNumbers($corePlusExtra)) 'Core + Extra must have zero A/B collision'
Assert-Equal ([JimeMods.Chapter3Rules]::FallbackCoreTileIds.Length) 16 'Fallback = 16 tiles'
Assert-True (-not [JimeMods.Chapter3Rules]::HasDuplicatePhysicalTileNumbers([JimeMods.Chapter3Rules]::FallbackCoreTileIds)) 'Fallback must have zero A/B collision'
Assert-True ($corePlusExtra -contains '209A') 'Includes 209A stream tile'
Assert-True ($corePlusExtra -contains '311A') 'Includes 311A stream tile'
Assert-True ($corePlusExtra -contains '214B') 'Includes 214B shelter mouth'
Assert-True ($corePlusExtra -contains '213B') 'Includes 213B goblin crack'
Assert-Equal ([JimeMods.Chapter3Rules]::GetFallbackTileIdFor('214B')) '206A' 'Fallback 214B -> 206A'
Assert-Equal ([JimeMods.Chapter3Rules]::GetFallbackTileIdFor('213B')) '208A' 'Fallback 213B -> 208A'

# 3. 16 inimigos oficiais distintos + Titulos e Item
$enemies = [JimeMods.Chapter3Rules]::GetAllConfiguredEnemyIds()
Assert-Equal $enemies.Length 16 '16 configured enemies'
$uniqueEnemies = New-Object System.Collections.Generic.HashSet[int]
foreach ($eid in $enemies) { [void]$uniqueEnemies.Add($eid) }
Assert-Equal $uniqueEnemies.Count 16 'All 16 enemy IDs distinct'
Assert-True ($uniqueEnemies.Contains(30)) 'Includes Nameless Thing (30)'
Assert-True ($uniqueEnemies.Contains(51)) 'Includes Fell Beast (51)'
Assert-Equal ([JimeMods.Chapter3Rules]::ItemLegendariumOfThrorId) 77 'Legendarium item ID'
Assert-Equal ([JimeMods.Chapter3Rules]::ItemOldMapFallbackId) 64 'Old Map fallback ID'
Assert-Equal ([JimeMods.Chapter3Rules]::TitleStoneTalkerId) 2 'Title Stone Talker ID'
Assert-Equal ([JimeMods.Chapter3Rules]::TitleGaleRockId) 11 'Title Gale Rock ID'

# 4. SelectCollapsibleSectionId (BFS anti-softlock + apenas secoes reveladas sem ilhar outras reveladas)
# Grafo em linha 0 - 1 - 2 - 3 (1 e cut-vertex; nao pode colapsar!)
$lineAdj = [int[][]]@(
    [int[]]@(1),
    [int[]]@(0, 2),
    [int[]]@(1, 3),
    [int[]]@(2)
)
$allMask4 = 15
$pickedLine = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(4, $lineAdj, 0, 2, 3, $allMask4, [int[]]@(1))
Assert-Equal $pickedLine -1 'Cut-vertex must never collapse when no alternate path exists'

# Grafo com rota alternativa: 0 - 1 - 2 - 3 e 0 - 4 - 2 (1 pode colapsar quando revelado!)
$loopAdj = [int[][]]@(
    [int[]]@(1, 4),
    [int[]]@(0, 2),
    [int[]]@(1, 3, 4),
    [int[]]@(2),
    [int[]]@(0, 2)
)
$allMask5 = 31
$pickedLoop = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(5, $loopAdj, 0, 2, 3, $allMask5, [int[]]@(1, 4))
Assert-Equal $pickedLoop 1 'Preferred bridge collapses when revealed and alternate path 0-4-2 preserves connectivity'

# Peca preferencial NAO revelada (bit 1 apagado em mask 1|4|8|16 = 29) deve ser rejeitada e cair para 4
$unrevealedMask = 1 + 4 + 8 + 16
$pickedHidden = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(5, $loopAdj, 0, 2, 3, $unrevealedMask, [int[]]@(1, 4))
Assert-Equal $pickedHidden 4 'Unrevealed preferred section must be skipped in favor of safe revealed section 4'

# Nunca colapsa Start (0), Shelter (2) ou GoblinCrack (3)
$pickedSafe = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(5, $loopAdj, 0, 2, 3, $allMask5, [int[]]@(0, 2, 3, 4))
Assert-Equal $pickedSafe 4 'Skips Start/Shelter/Crack and picks safe alternate 4'

# Ponte em frente lateral que ilharia outra peca revelada (0-1-4 revelados; Shelter=2, Crack=3 noutra frente) deve ser rejeitada
$sideBranchAdj = [int[][]]@(
    [int[]]@(1, 2),
    [int[]]@(0, 4),
    [int[]]@(0, 3),
    [int[]]@(2),
    [int[]]@(1)
)
$sideMask = 1 + 2 + 4 + 8 + 16
$pickedSide = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(5, $sideBranchAdj, 0, 2, 3, $sideMask, [int[]]@(1))
Assert-Equal $pickedSide 4 'Bridge 1 must NOT collapse when it would isolate revealed tile 4; leaf 4 is safe'

# Somente 0 e 1 revelados (sem Shelter/Crack ainda), mas 4 revelado atras de 1 -> retorna -1 se nao houver folha segura
$onlyBridgeMask = 1 + 2 + 16
$pickedOnlyBridge = [JimeMods.Chapter3Rules]::SelectCollapsibleSectionId(5, $sideBranchAdj, 0, -1, -1, $onlyBridgeMask, [int[]]@(1))
Assert-Equal $pickedOnlyBridge 4 'Skips bridge 1 that isolates 4 even with Shelter=-1'

# Objetivo do HUD nao deve antecipar Capataz da Fenda antes de AmbushAlerted
$objState = New-Object JimeMods.Chapter3State
$objState.Act = 3
$objState.AmbushAlerted = $false
Assert-Equal ([JimeMods.Chapter3Rules]::GetObjectiveKey($objState)) 'CH3_OBJ_ACT2_SHELTER' 'Act 3 without ambush keeps Act 2 objective'
$objState.AmbushAlerted = $true
Assert-Equal ([JimeMods.Chapter3Rules]::GetObjectiveKey($objState)) 'CH3_OBJ_ACT3_SEAL' 'Act 3 with ambush shows seal/foreman objective'

# 5. ComputeAdjacentHiddenSections ignora secao colapsada
$hidden = [JimeMods.Chapter3Rules]::ComputeAdjacentHiddenSections([int[]]@(0, 1, 2, 3), 1, 2)
Assert-Equal ($hidden -join ',') '1,3' 'Skips revealed Start (0) and collapsed section (2)'

# 6. Orcamento de Lore (nucleo 6-9, extras ESTRITAMENTE 0)
$state = New-Object JimeMods.Chapter3State
$coreTokens = @(
    [JimeMods.Chapter3Rules]::TokenPassCairn,
    [JimeMods.Chapter3Rules]::TokenStoneBridgeCrossing,
    [JimeMods.Chapter3Rules]::TokenRidgeRiverFord,
    [JimeMods.Chapter3Rules]::TokenRazorSpireLookout,
    [JimeMods.Chapter3Rules]::TokenDwarfRelic,
    [JimeMods.Chapter3Rules]::TokenSteepCragsClimb,
    [JimeMods.Chapter3Rules]::TokenWindSweptGiants,
    [JimeMods.Chapter3Rules]::TokenRuinedSpan,
    [JimeMods.Chapter3Rules]::TokenStatueWatchers,
    [JimeMods.Chapter3Rules]::TokenSulphurCrevice,
    [JimeMods.Chapter3Rules]::TokenPonyBaggage,
    [JimeMods.Chapter3Rules]::TokenShelterCamp
)
$coreLore = 0
foreach ($tk in $coreTokens) {
    $res = [JimeMods.Chapter3Rules]::ResolveEncounter($tk, 0, 2, $state, 4)
    $coreLore += $res.LoreDelta
}
# Climax via barricada (+2 Lore)
[void][JimeMods.Chapter3Rules]::ResolveEncounter([JimeMods.Chapter3Rules]::TokenGoblinCrackSeal, 0, 2, $state, 4)
$barricadeRes = [JimeMods.Chapter3Rules]::ResolveEncounter([JimeMods.Chapter3Rules]::TokenGoblinCrackSeal, 0, 5, $state, 4)
Assert-True $barricadeRes.EndChapterVictory 'Barricade reaching target finishes chapter'
Assert-Equal $barricadeRes.GrantTitleId 11 'Barricade victory awards Title 11 (Gale Rock)'
$coreLore += $barricadeRes.LoreDelta
Assert-True ($coreLore -ge 6 -and $coreLore -le 9) "Core max Lore must be 6..9; got $coreLore"

$extraTokens = 10340..10349
foreach ($etk in $extraTokens) {
    $es = New-Object JimeMods.Chapter3State
    $erPass = [JimeMods.Chapter3Rules]::ResolveEncounter($etk, 0, 2, $es, 7)
    Assert-Equal $erPass.LoreDelta 0 "Extra token $etk pass must give 0 Lore"
    $es2 = New-Object JimeMods.Chapter3State
    $erFail = [JimeMods.Chapter3Rules]::ResolveEncounter($etk, 0, 0, $es2, 7)
    Assert-Equal $erFail.LoreDelta 0 "Extra token $etk fail must give 0 Lore"
}

# 7. Rota alternativa de vitoria: derrotar o Capataz da Fenda em combate
$combatState = New-Object JimeMods.Chapter3State
$combatState.AmbushAlerted = $true
$foremanRes = [JimeMods.Chapter3Rules]::OnForemanDefeatedInCombat('CH3_ENEMY_GOBLIN_FOREMAN', $combatState)
Assert-True $foremanRes.EndChapterVictory 'Defeating Foreman ends chapter'
Assert-Equal $foremanRes.LoreDelta 2 'Defeating Foreman gives +2 Lore'
Assert-Equal $foremanRes.GrantTitleId 11 'Defeating Foreman awards Title 11'
Assert-True $combatState.ForemanDefeated 'ForemanDefeated flag set'

# 8. Falha nos Gigantes aciona colapso uma unica vez
$gState = New-Object JimeMods.Chapter3State
$gRes = [JimeMods.Chapter3Rules]::ResolveEncounter([JimeMods.Chapter3Rules]::TokenWindSweptGiants, 0, 0, $gState, 3)
Assert-True $gRes.TriggerCollapse 'Giants fail triggers mountain collapse'
$gState.CollapseTriggered = $true
$gRes2 = [JimeMods.Chapter3Rules]::ResolveEncounter([JimeMods.Chapter3Rules]::TokenWindSweptGiants, 1, 0, $gState, 3)
Assert-True (-not $gRes2.TriggerCollapse) 'Collapse does not trigger twice'

# 9. Round-trip de persistencia em CurrentAdventureRules
$rt = New-Object JimeMods.Chapter3State
$rt.RevealedSectionMask = 19
$rt.ExploredSectionMask = 3
$rt.ShelterSectionId = 9
$rt.GoblinCrackSectionId = 10
$rt.CollapsedSectionId = 6
$rt.CollapseTriggered = $true
$rt.Act = 3
$rt.CluesFound = 2
$rt.AmbushAlerted = $true
$rt.BarricadeProgress = 4
$rt.ForemanDefeated = $true
$rt.CrackSealed = $false
$rt.SuppliesSaved = $true
$rt.RelicAwarded = $true
$rt.ThreatMilestone1Triggered = $true
$rt.ThreatMilestone2Triggered = $true
$rt.CarryoverGondolin = $true
$rt.CarryoverTrollsPetrified = $true
$rt.CarryoverCh1Wagon = $true
$rt.MarkCoreTokenDone([JimeMods.Chapter3Rules]::TokenDwarfRelic)
$rt.MarkExtraTokenDone([JimeMods.Chapter3Rules]::TokenExtraLakeMist)

$rulesList = New-Object 'System.Collections.Generic.List[string]'
$rulesList.Add('9902_KEEP_OTHER_PREFIX')
$rt.SaveToRules($rulesList)
Assert-True ($rulesList.Contains('9902_KEEP_OTHER_PREFIX')) 'SaveToRules preserves other chapters prefixes'

$loaded = New-Object JimeMods.Chapter3State
$loaded.LoadFromRules($rulesList)
Assert-Equal $loaded.RevealedSectionMask 19 'RT RevealedSectionMask'
Assert-Equal $loaded.ExploredSectionMask 3 'RT ExploredSectionMask'
Assert-Equal $loaded.ShelterSectionId 9 'RT ShelterSectionId'
Assert-Equal $loaded.GoblinCrackSectionId 10 'RT GoblinCrackSectionId'
Assert-Equal $loaded.CollapsedSectionId 6 'RT CollapsedSectionId'
Assert-True $loaded.CollapseTriggered 'RT CollapseTriggered'
Assert-Equal $loaded.Act 3 'RT Act'
Assert-Equal $loaded.BarricadeProgress 4 'RT BarricadeProgress'
Assert-True $loaded.ForemanDefeated 'RT ForemanDefeated'
Assert-True $loaded.SuppliesSaved 'RT SuppliesSaved'
Assert-True $loaded.RelicAwarded 'RT RelicAwarded'
Assert-True $loaded.CarryoverGondolin 'RT CarryoverGondolin'
Assert-True $loaded.CarryoverTrollsPetrified 'RT CarryoverTrollsPetrified'
Assert-True $loaded.CarryoverCh1Wagon 'RT CarryoverCh1Wagon'
Assert-True (-not $loaded.IsSectionRevealed(6)) 'Collapsed section reports not revealed'
Assert-True (-not $loaded.IsSectionExplored(6)) 'Collapsed section reports not explored'
Assert-True ($loaded.IsCoreTokenDone([JimeMods.Chapter3Rules]::TokenDwarfRelic)) 'RT Core token done'
Assert-True ($loaded.IsExtraTokenDone([JimeMods.Chapter3Rules]::TokenExtraLakeMist)) 'RT Extra token done'

Write-Output "Chapter 3 rules: PASS (coreMaxLore=$coreLore, tiles=$($corePlusExtra.Length), enemies=$($enemies.Length))"
