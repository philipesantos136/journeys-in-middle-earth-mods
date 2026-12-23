$ErrorActionPreference = 'Stop'

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$rulesPath = Join-Path $repoRoot 'runtime\Chapter2Rules.cs'
if (!(Test-Path $rulesPath)) { throw "Arquivo ausente: $rulesPath" }

$code = Get-Content -Raw -Encoding UTF8 $rulesPath
Add-Type -TypeDefinition $code -Language CSharp

function Assert-Equal($actual, $expected, [string]$label) {
    if ($actual -ne $expected) {
        throw "FAIL [$label]: esperado '$expected', obtido '$actual'"
    }
}

function Assert-True([bool]$cond, [string]$label) {
    if (!$cond) {
        throw "FAIL [$label]"
    }
}

# 1. Escalonamento dinamico 2-7 jogadores (nunca 1 jogador)
Assert-Equal ([JimeMods.Chapter2Rules]::ClampPlayerCount(1)) 2 'Clamp 1 -> 2'
Assert-Equal ([JimeMods.Chapter2Rules]::ClampPlayerCount(2)) 2 'Clamp 2 -> 2'
Assert-Equal ([JimeMods.Chapter2Rules]::ClampPlayerCount(7)) 7 'Clamp 7 -> 7'
Assert-Equal ([JimeMods.Chapter2Rules]::ClampPlayerCount(9)) 7 'Clamp 9 -> 7'

Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(1)) 11 'Tiles 1p->2p=11'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(2)) 11 'Tiles 2p=11'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(3)) 12 'Tiles 3p=12'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(4)) 13 'Tiles 4p=13'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(5)) 14 'Tiles 5p=14'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(6)) 15 'Tiles 6p=15'
Assert-Equal ([JimeMods.Chapter2Rules]::CalculateJourneyTileCount(7)) 16 'Tiles 7p=16'

Assert-Equal ([JimeMods.Chapter2Rules]::GetThreatLimit(2)) 54 'Threat 2p=54'
Assert-Equal ([JimeMods.Chapter2Rules]::GetThreatLimit(4)) 86 'Threat 4p=86'
Assert-Equal ([JimeMods.Chapter2Rules]::GetThreatLimit(7)) 134 'Threat 7p=134'
Assert-True (([JimeMods.Chapter2Rules]::GetThreatMilestone1(2)) -lt ([JimeMods.Chapter2Rules]::GetThreatMilestone2(2))) 'M1 < M2'
Assert-True (([JimeMods.Chapter2Rules]::GetThreatMilestone2(7)) -lt ([JimeMods.Chapter2Rules]::GetThreatLimit(7))) 'M2 < Limit'

Assert-Equal ([JimeMods.Chapter2Rules]::GetDawnTarget(2)) 3 'DawnTarget 2p=3'
Assert-Equal ([JimeMods.Chapter2Rules]::GetDawnTarget(7)) 8 'DawnTarget 7p=8'
Assert-True (([JimeMods.Chapter2Rules]::GetDawnMaxCounter(7)) -ge ([JimeMods.Chapter2Rules]::GetDawnTarget(7))) 'DawnMax >= DawnTarget 7p'

# 2. Integridade do catalogo de 16 pecas (sem colisao de face A/B)
$allPreferred = New-Object System.Collections.Generic.List[string]
foreach ($t in [JimeMods.Chapter2Rules]::CoreTileIds) { $allPreferred.Add($t) }
foreach ($t in [JimeMods.Chapter2Rules]::ExtraTileIds) { $allPreferred.Add($t) }
Assert-Equal $allPreferred.Count 16 'Total pecas preferidas = 16'
Assert-True (![JimeMods.Chapter2Rules]::HasDuplicatePhysicalTileNumbers($allPreferred.ToArray())) 'Zero colisoes A/B em pecas preferidas'
Assert-Equal ([JimeMods.Chapter2Rules]::FallbackCoreTileIds.Length) 16 'Total pecas fallback = 16'
Assert-True (![JimeMods.Chapter2Rules]::HasDuplicatePhysicalTileNumbers([JimeMods.Chapter2Rules]::FallbackCoreTileIds)) 'Zero colisoes A/B em fallback JME01'
Assert-True ([JimeMods.Chapter2Rules]::HasDuplicatePhysicalTileNumbers(@('203A', '203B'))) 'Detector pega 203A/203B'
Assert-True ([JimeMods.Chapter2Rules]::CoreTileIds -contains '314A' -and [JimeMods.Chapter2Rules]::CoreTileIds -contains '401A') 'CoreTileIds pareia 314A e 401A (Stream <-> Stream)'
Assert-Equal ([JimeMods.Chapter2Rules]::CoreTileIds[9]) '311B' 'Slot 9 = 311B (TrollClearing diante da caverna)'
Assert-Equal ([JimeMods.Chapter2Rules]::CoreTileIds[10]) '212B' 'Slot 10 = 212B (TrollCave subterranea)'
Assert-Equal ([JimeMods.Chapter2Rules]::GetRoleForTileId('210A')) ([JimeMods.Chapter2TileRole]::MudPit) 'Compatibilidade retroativa de save para 210A -> MudPit'

# 3. AssignSectionRolesByTiles em 2p, 7p e fallback JME01
$tiles2p = [JimeMods.Chapter2Rules]::CoreTileIds
$dist2p = 0..($tiles2p.Length - 1)
$plan2p = [JimeMods.Chapter2Rules]::AssignSectionRolesByTiles($tiles2p, $dist2p)
Assert-Equal $plan2p.Count 11 'Plan 2p = 11'
Assert-Equal $plan2p[0].Role ([JimeMods.Chapter2TileRole]::Start) 'Plan 2p start'
Assert-Equal $plan2p[9].Role ([JimeMods.Chapter2TileRole]::TrollClearing) 'Plan 2p clearing'
Assert-Equal $plan2p[10].Role ([JimeMods.Chapter2TileRole]::TrollCave) 'Plan 2p cave'

$plan7p = [JimeMods.Chapter2Rules]::AssignSectionRolesByTiles($allPreferred.ToArray(), (0..15))
Assert-Equal $plan7p.Count 16 'Plan 7p = 16'
$planFb = [JimeMods.Chapter2Rules]::AssignSectionRolesByTiles([JimeMods.Chapter2Rules]::FallbackCoreTileIds, (0..15))
Assert-Equal $planFb[9].Role ([JimeMods.Chapter2TileRole]::TrollClearing) 'Fallback clearing'
Assert-Equal $planFb[10].Role ([JimeMods.Chapter2TileRole]::TrollCave) 'Fallback cave'

# 4. Variedade de inimigos (>= 10 IDs distintos cobrindo JME01 + JME05 + JME08)
$configuredEnemies = [JimeMods.Chapter2Rules]::GetAllConfiguredEnemyIds()
$distinctEnemies = New-Object System.Collections.Generic.HashSet[int]
foreach ($eid in $configuredEnemies) { [void]$distinctEnemies.Add($eid) }
Assert-True ($distinctEnemies.Count -ge 14) '14 EnemyModel IDs distintos'
foreach ($reqId in @(1, 2, 3, 4, 5, 6, 7, 26, 27, 28, 29, 31, 52, 57)) {
    Assert-True ($distinctEnemies.Contains($reqId)) "EnemyModel $reqId configurado"
}

# Climax com os 3 Trolls (Tom=6, Bert=6, William=31) + flanqueadores em 5-7p
$trolls2p = [JimeMods.Chapter2Rules]::GetTrollClimaxSpawns(2, $true)
Assert-Equal $trolls2p.Length 3 'Climax 2p = 3 trolls'
Assert-Equal $trolls2p[0].EnemyId 6 'Tom = Hill Troll (6)'
Assert-Equal $trolls2p[1].EnemyId 6 'Bert = Hill Troll (6)'
Assert-Equal $trolls2p[2].EnemyId 31 'William = Cave Troll (31)'
$trolls7p = [JimeMods.Chapter2Rules]::GetTrollClimaxSpawns(7, $false)
Assert-Equal $trolls7p.Length 4 'Climax 7p = 3 trolls + flanqueadores'
Assert-Equal $trolls7p[3].EnemyId 52 'Flanqueador 7p = Warg Rider (52)'
Assert-True $trolls7p[2].MakeElite 'William Elite em 4+p nao enfraquecido'

# Marcos de Ameaca (52 Warg Rider e 57 Uruk Warrior)
$m1 = [JimeMods.Chapter2Rules]::GetMilestoneSpawns(1, 4)
Assert-Equal $m1[0].EnemyId 52 'M1 = Warg Rider (52)'
$m2 = [JimeMods.Chapter2Rules]::GetMilestoneSpawns(2, 6)
Assert-Equal $m2[0].EnemyId 57 'M2 = Uruk Warrior (57)'

# 5. Via Furtiva / Aurora -> Petrificacao dos 3 Trolls + Chave
$st = New-Object JimeMods.Chapter2State
$rStealth = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCampfire, 0, 2, $st, 2)
Assert-True $rStealth.Passed 'Stealth passou'
Assert-True $rStealth.SpawnTrolls 'Stealth revela os 3 trolls'
Assert-Equal $rStealth.GrantTitleId 15 'Stealth concede Coney Foot (15)'
Assert-True $st.StealthSucceeded 'State StealthSucceeded'

$rStall1 = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCampfire, 0, 2, $st, 2)
Assert-True (!$rStall1.PetrifyTrolls) 'Ainda faltam pontos para Aurora (2/3)'
$rStall2 = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCampfire, 0, 1, $st, 2)
Assert-True $rStall2.PetrifyTrolls 'Aurora atingida (3/3) petrifica trolls'
Assert-True $rStall2.SpawnKey 'Petrificacao revela chave'
Assert-Equal $rStall2.LoreDelta 1 'Petrificacao concede +1 Lore'
Assert-Equal $st.Act 3 'Avanca para Ato 3'

# 6. Via Combate Direto (Tom, Bert, William)
$stC = New-Object JimeMods.Chapter2State
$rc1 = [JimeMods.Chapter2Rules]::OnTrollDefeatedInCombat('CH2_ENEMY_TOM', $stC)
Assert-True (!$stC.TrollsDefeatedInCombat) 'Apos Tom ainda faltam 2'
$rc2 = [JimeMods.Chapter2Rules]::OnTrollDefeatedInCombat('CH2_ENEMY_BERT', $stC)
Assert-True (!$stC.TrollsDefeatedInCombat) 'Apos Bert ainda falta 1'
$rc3 = [JimeMods.Chapter2Rules]::OnTrollDefeatedInCombat('CH2_ENEMY_WILLIAM', $stC)
Assert-True $stC.TrollsDefeatedInCombat 'Apos William os 3 cairam'
Assert-True $rc3.SpawnKey 'Combate revela chave'
Assert-Equal $rc3.LoreDelta 1 'Combate concede +1 Lore'

# 7. Toca dos Trolls trancada -> chave -> Adaga de Gondolin (8) + Ouro (Luckwearer 20)
$rLocked = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCaveBlades, 0, 2, $st, 2)
Assert-True (!$rLocked.Passed) 'Toca trancada sem chave'
$rKey = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollKey, 0, 0, $st, 2)
Assert-True $rKey.UnlockCave 'Chave destranca toca'
$rBlades = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCaveBlades, 0, 0, $st, 2)
Assert-True $rBlades.GrantGondolinDagger 'Toca concede Adaga de Gondolin'
Assert-True $rBlades.EndChapterVictory 'Toca encerra capitulo em vitoria'
Assert-Equal $rBlades.LoreDelta 2 'Adaga concede +2 Lore'
$rGold = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenTrollCaveGold, 0, 2, $st, 2)
Assert-Equal $rGold.GrantTitleId 20 'Ouro concede Luckwearer (20)'
Assert-Equal $rGold.LoreDelta 1 'Ouro concede +1 Lore'

# 8. Calibracao de Lore: nucleo em 6-9 e ZERO Lore nos extras 3-7p
$stLore = New-Object JimeMods.Chapter2State
$coreLoreSum = 0
$coreLoreTokens = @(
    [JimeMods.Chapter2Rules]::TokenWatchHillLookout,
    [JimeMods.Chapter2Rules]::TokenBrambleSpider,
    [JimeMods.Chapter2Rules]::TokenGloomShadow,
    [JimeMods.Chapter2Rules]::TokenTrollCaveBlades,
    [JimeMods.Chapter2Rules]::TokenTrollCaveGold
)
$stLore.HasCaveKey = $true
foreach ($tok in $coreLoreTokens) {
    $res = [JimeMods.Chapter2Rules]::ResolveEncounter($tok, 0, 3, $stLore, 2)
    $coreLoreSum += $res.LoreDelta
}
$coreLoreSum += 1 # Ato 2 (Aurora ou combate)
Assert-True ($coreLoreSum -ge 6 -and $coreLoreSum -le 9) "Lore maximo do nucleo ($coreLoreSum) deve ficar em 6..9"

$extraTokens = @(
    [JimeMods.Chapter2Rules]::TokenHollowGoblins,
    [JimeMods.Chapter2Rules]::TokenHollowTracks,
    [JimeMods.Chapter2Rules]::TokenDeepWoodsCache,
    [JimeMods.Chapter2Rules]::TokenDeepWoodsOrcs,
    [JimeMods.Chapter2Rules]::TokenRidgeWargs,
    [JimeMods.Chapter2Rules]::TokenRidgeVantage,
    [JimeMods.Chapter2Rules]::TokenGladeFlowers,
    [JimeMods.Chapter2Rules]::TokenGladeAmbush,
    [JimeMods.Chapter2Rules]::TokenBattlefieldRelic,
    [JimeMods.Chapter2Rules]::TokenBattlefieldUruk
)
foreach ($et in $extraTokens) {
    $rp = [JimeMods.Chapter2Rules]::ResolveEncounter($et, 0, 3, (New-Object JimeMods.Chapter2State), 7)
    $rf = [JimeMods.Chapter2Rules]::ResolveEncounter($et, 0, 0, (New-Object JimeMods.Chapter2State), 7)
    Assert-Equal $rp.LoreDelta 0 "Extra $et pass deve dar 0 Lore"
    Assert-Equal $rf.LoreDelta 0 "Extra $et fail deve dar 0 Lore"
}

# 9. Guardrail Circle_Explore (1) bloqueado e icones coerentes
Assert-True (![JimeMods.Chapter2Rules]::IsValidSpawnedCircleToken(1)) 'Circle_Explore (1) bloqueado'
Assert-True ([JimeMods.Chapter2Rules]::IsValidSpawnedCircleToken(2)) 'Circle_Search (2) valido'
Assert-True ([JimeMods.Chapter2Rules]::IsValidSpawnedCircleToken(3)) 'Circle_Threat (3) valido'
Assert-True (![JimeMods.Chapter2Rules]::IsPersonTokenId([JimeMods.Chapter2Rules]::TokenBramblePony)) 'TokenBramblePony nao deve ser pessoa'
Assert-True ([JimeMods.Chapter2Rules]::IsPersonTokenId([JimeMods.Chapter2Rules]::TokenCapturedPonies)) 'TokenCapturedPonies representa anoes capturados (pessoa)'

# 10. Evento Pego no Saco dos Trolls (area isolada)
Assert-Equal ([JimeMods.Chapter2Rules]::GetAbductedHeroCount(2)) 1 'Abducted count 2p = 1'
Assert-Equal ([JimeMods.Chapter2Rules]::GetAbductedHeroCount(3)) 1 'Abducted count 3p = 1'
Assert-Equal ([JimeMods.Chapter2Rules]::GetAbductedHeroCount(4)) 2 'Abducted count 4p = 2'
Assert-Equal ([JimeMods.Chapter2Rules]::GetAbductedHeroCount(7)) 2 'Abducted count 7p = 2'

foreach ($p in 2..7) {
    $picked = [JimeMods.Chapter2Rules]::SelectAbductedHeroIndices($p, 12345 + $p * 97)
    Assert-Equal $picked.Length ([JimeMods.Chapter2Rules]::GetAbductedHeroCount($p)) "Picked count for ${p}p"
    foreach ($idx in $picked) {
        Assert-True ($idx -ge 0 -and $idx -lt $p) "Picked index $idx in range for ${p}p"
    }
    if ($picked.Length -eq 2) {
        Assert-True ($picked[0] -ne $picked[1]) "Picked indices distinct for ${p}p"
    }
}

$stAb = New-Object JimeMods.Chapter2State
$stAb.CaveSectionId = -1
Assert-True (![JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'No abduction when CaveSectionId=-1'
$stAb.CaveSectionId = 10
Assert-True ([JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'Abduction triggers when cave hidden'
$stAb.MarkSectionRevealed(10)
Assert-True (![JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'No abduction when cave already revealed'
$stAb.Reset()
$stAb.CaveSectionId = 10
$stAb.TrollAbductionTriggered = $true
Assert-True (![JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'No double abduction'
$stAb.TrollAbductionTriggered = $false
$stAb.TrollsPetrified = $true
Assert-True (![JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'No abduction when trolls petrified'
$stAb.TrollsPetrified = $false
$stAb.TrollsDefeatedInCombat = $true
Assert-True (![JimeMods.Chapter2Rules]::ShouldTriggerTrollAbduction($stAb)) 'No abduction when trolls defeated'

Assert-True ([JimeMods.Chapter2Rules]::IsThreatTokenId([JimeMods.Chapter2Rules]::TokenAbductedSack)) 'Sack is threat token'
Assert-Equal ([JimeMods.Chapter2Rules]::GetCoreTokenBitIndex([JimeMods.Chapter2Rules]::TokenAbductedSack)) 17 'Sack core bit = 17'

$stSack = New-Object JimeMods.Chapter2State
$rSackFailA = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenAbductedSack, 0, 1, $stSack, 2)
Assert-True (!$rSackFailA.Passed -and !$rSackFailA.RemoveToken -and $rSackFailA.LoreDelta -eq 0) 'Sack choice 0 fail keeps token and 0 Lore'
$rSackPassA = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenAbductedSack, 0, 2, $stSack, 2)
Assert-True ($rSackPassA.Passed -and $rSackPassA.RemoveToken -and $stSack.AbductionSackFreed -and $rSackPassA.LoreDelta -eq 0) 'Sack choice 0 pass frees hero and 0 Lore'

$stSackB = New-Object JimeMods.Chapter2State
$rSackFailB = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenAbductedSack, 1, 0, $stSackB, 4)
Assert-True (!$rSackFailB.Passed -and !$rSackFailB.RemoveToken -and $rSackFailB.LoreDelta -eq 0) 'Sack choice 1 fail keeps token and 0 Lore'
$rSackPassB = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenAbductedSack, 1, 2, $stSackB, 4)
Assert-True ($rSackPassB.Passed -and $rSackPassB.RemoveToken -and $stSackB.AbductionSackFreed -and $stSackB.CluesFound -eq 1 -and $rSackPassB.LoreDelta -eq 0) 'Sack choice 1 pass adds clue and 0 Lore'

$stSackDawn = New-Object JimeMods.Chapter2State
$stSackDawn.TrollsAlerted = $true
$rSackDawn = [JimeMods.Chapter2Rules]::ResolveEncounter([JimeMods.Chapter2Rules]::TokenAbductedSack, 1, 2, $stSackDawn, 4)
Assert-True ($rSackDawn.DawnDelta -eq 1 -and $stSackDawn.DawnProgress -eq 1 -and $rSackDawn.LoreDelta -eq 0) 'Sack choice 1 advances Dawn when trolls alerted'

# 11. Round-trip de persistencia SaveToRules -> LoadFromRules
$savedRules = New-Object 'System.Collections.Generic.List[string]'
$savedRules.Add('9901_ENTROU_BOLSAO') # tag de outro capitulo deve permanecer intacta
$stSave = New-Object JimeMods.Chapter2State
$stSave.MarkSectionRevealed(3)
$stSave.MarkSectionExplored(2)
$stSave.ClearingSectionId = 9
$stSave.CaveSectionId = 10
$stSave.Act = 2
$stSave.CluesFound = 2
$stSave.StealthAttempted = $true
$stSave.StealthSucceeded = $true
$stSave.TrollsAlerted = $true
$stSave.DawnProgress = 3
$stSave.TomDefeated = $true
$stSave.HasCaveKey = $true
$stSave.PoniesSaved = $true
$stSave.ThreatMilestone1Triggered = $true
$stSave.Ch1CarryoverBonus = $true
$stSave.TrollAbductionTriggered = $true
$stSave.AbductionSackFreed = $true
$stSave.AbductedHeroMask = [JimeMods.Chapter2Rules]::BuildHeroMask([int[]]@(0, 2))
$stSave.MarkCoreTokenDone([JimeMods.Chapter2Rules]::TokenHoarwellBridge)
$stSave.MarkExtraTokenDone([JimeMods.Chapter2Rules]::TokenHollowGoblins)
$stSave.SaveToRules($savedRules)

Assert-True ($savedRules.Contains('9901_ENTROU_BOLSAO')) 'Preserva tag de outro capitulo'
$stLoad = New-Object JimeMods.Chapter2State
$stLoad.LoadFromRules($savedRules)
Assert-True ($stLoad.IsSectionRevealed(3)) 'Load RevealedSection 3'
Assert-True ($stLoad.IsSectionExplored(2)) 'Load ExploredSection 2'
Assert-Equal $stLoad.ClearingSectionId 9 'Load ClearingSectionId'
Assert-Equal $stLoad.CaveSectionId 10 'Load CaveSectionId'
Assert-Equal $stLoad.Act 2 'Load Act'
Assert-Equal $stLoad.CluesFound 2 'Load CluesFound'
Assert-True $stLoad.StealthSucceeded 'Load StealthSucceeded'
Assert-True $stLoad.TrollsAlerted 'Load TrollsAlerted'
Assert-Equal $stLoad.DawnProgress 3 'Load DawnProgress'
Assert-True $stLoad.TomDefeated 'Load TomDefeated'
Assert-True $stLoad.HasCaveKey 'Load HasCaveKey'
Assert-True $stLoad.PoniesSaved 'Load PoniesSaved'
Assert-True $stLoad.ThreatMilestone1Triggered 'Load Milestone1'
Assert-True $stLoad.Ch1CarryoverBonus 'Load Ch1CarryoverBonus'
Assert-True $stLoad.TrollAbductionTriggered 'Load TrollAbductionTriggered'
Assert-True $stLoad.AbductionSackFreed 'Load AbductionSackFreed'
Assert-Equal $stLoad.AbductedHeroMask 5 'Load AbductedHeroMask'
Assert-True ($stLoad.IsCoreTokenDone([JimeMods.Chapter2Rules]::TokenHoarwellBridge)) 'Load core mask'
Assert-True ($stLoad.IsExtraTokenDone([JimeMods.Chapter2Rules]::TokenHollowGoblins)) 'Load extra mask'

Write-Output 'Chapter 2 rules: PASS (todos os testes de escalonamento, pecas, inimigos, captura, lore e persistencia)'
