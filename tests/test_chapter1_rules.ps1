$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../runtime/Chapter1Rules.cs'
if (!(Test-Path $source)) { throw "Missing $source" }
Add-Type -TypeDefinition (Get-Content -Raw $source) -WarningAction SilentlyContinue

function Assert-Equal($actual, $expected, $label) {
    if ($actual -ne $expected) { throw "${label}: expected '$expected'; got '$actual'" }
}
function Assert-True($condition, $label) {
    if (!$condition) { throw "${label}: expected true; got false" }
}
function Assert-False($condition, $label) {
    if ($condition) { throw "${label}: expected false; got true" }
}

# 1. Tile scaling: 4 + Clamp(playerCount, 2, 7) -> 6..11 tiles (JiME requires min 2 heroes)
Assert-Equal ([JimeMods.Chapter1Rules]::MinPlayers) 2 'MinPlayers = 2'
Assert-Equal ([JimeMods.Chapter1Rules]::MaxPlayers) 7 'MaxPlayers = 7'
Assert-Equal ([JimeMods.Chapter1Rules]::MinExteriorTiles) 6 'MinExteriorTiles = 6'
Assert-Equal ([JimeMods.Chapter1Rules]::MaxExteriorTiles) 11 'MaxExteriorTiles = 11'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(0)) 6 '0p clamps to 2p (6 tiles)'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(1)) 6 '1p clamps to 2p (6 tiles)'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(2)) 6 '2p = 6 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(3)) 7 '3p = 7 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(4)) 8 '4p = 8 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(5)) 9 '5p = 9 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(6)) 10 '6p = 10 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(7)) 11 '7p = 11 tiles'
Assert-Equal ([JimeMods.Chapter1Rules]::CalculateExteriorTileCount(8)) 11 '8p clamps to 7p (11 tiles)'

# 2. Threat limit scaling: 14 + 12 * Clamp(playerCount, 2, 7)
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(1)) 38 '1p threat limit clamps to 2p'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(2)) 38 '2p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(3)) 50 '3p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(4)) 62 '4p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(5)) 74 '5p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(6)) 86 '6p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(7)) 98 '7p threat limit'
Assert-Equal ([JimeMods.Chapter1Rules]::GetThreatLimit(8)) 98 '8p threat limit clamps to 7p'

# 2.1 Dynamic interior task & Thorin song counter scaling
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(1)) 3 '1p clamps to 3 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(2)) 3 '2p = 3 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(3)) 3 '3p = 3 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(4)) 4 '4p = 4 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(5)) 4 '5p = 4 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(6)) 5 '6p = 5 interior tasks'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRequiredInteriorTaskCount(7)) 5 '7p = 5 interior tasks'

Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(2)) 12 '2p song max counter = 12'
Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(3)) 12 '3p song max counter = 12'
Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(4)) 12 '4p song max counter = 12'
Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(5)) 15 '5p song max counter = 15'
Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(6)) 18 '6p song max counter = 18'
Assert-Equal ([JimeMods.Chapter1Rules]::GetSongMaxCounter(7)) 21 '7p song max counter = 21'

# 2.2 Interior & exterior threat classification helpers
Assert-True ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenDespensa)) 'Despensa is interior'
Assert-True ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenOinGloin)) 'OinGloin (9936) is interior'
Assert-True ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenBomburFeast)) 'BomburFeast (9937) is interior'
Assert-True ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenNoriCellar)) 'NoriCellar (9938) is interior'
Assert-True ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenHallChaos)) 'HallChaos (9939) is interior'
Assert-False ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenDoor)) 'Door (9901) is exterior'
Assert-False ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenDockPonies)) 'DockPonies (9961) is exterior'
Assert-False ([JimeMods.Chapter1Rules]::IsInteriorTokenId([JimeMods.Chapter1Rules]::TokenLakesideRumor)) 'LakesideRumor (9970) is exterior'

foreach ($thId in @(
    [JimeMods.Chapter1Rules]::TokenLobelia,
    [JimeMods.Chapter1Rules]::TokenGossipNeighbors,
    [JimeMods.Chapter1Rules]::TokenBridgeDwarves,
    [JimeMods.Chapter1Rules]::TokenBarnWatch,
    [JimeMods.Chapter1Rules]::TokenCabinDog,
    [JimeMods.Chapter1Rules]::TokenLakesideRumor
)) {
    Assert-True ([JimeMods.Chapter1Rules]::IsExteriorThreatTokenId($thId)) "Token $thId is exterior threat"
}
foreach ($nonThId in @(
    [JimeMods.Chapter1Rules]::TokenDoor,
    [JimeMods.Chapter1Rules]::TokenMarket,
    [JimeMods.Chapter1Rules]::TokenVillager,
    [JimeMods.Chapter1Rules]::TokenDockPonies,
    [JimeMods.Chapter1Rules]::TokenFlowerPicnic,
    [JimeMods.Chapter1Rules]::TokenCreekDwarf
)) {
    Assert-False ([JimeMods.Chapter1Rules]::IsExteriorThreatTokenId($nonThId)) "Token $nonThId is not exterior threat"
}

# 3. Exterior plan invariants for 2..7 players
foreach ($p in 2..7) {
    $plan = [JimeMods.Chapter1Rules]::BuildExteriorPlan($p)
    $expectedCount = [JimeMods.Chapter1Rules]::CalculateExteriorTileCount($p)
    Assert-Equal $plan.Count $expectedCount "Plan length for ${p}p"
    Assert-Equal $plan[0].Role ([JimeMods.ExteriorTileRole]::Start) "Start tile for ${p}p"
    Assert-Equal $plan[$plan.Count - 1].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) "BagEnd tile for ${p}p"
    Assert-Equal $plan[$plan.Count - 1].TokenId ([JimeMods.Chapter1Rules]::TokenDoor) "Door token id for ${p}p"
    $tokenIds = @($plan | ForEach-Object { $_.TokenId })
    Assert-True ($tokenIds -contains [JimeMods.Chapter1Rules]::TokenVillager) "Has villager ${p}p"
    Assert-True ($tokenIds -contains [JimeMods.Chapter1Rules]::TokenGandalfClue) "Has Gandalf clue ${p}p"
    Assert-True ($tokenIds -contains [JimeMods.Chapter1Rules]::TokenLobelia) "Has Lobelia ${p}p"
    Assert-True ($tokenIds -contains [JimeMods.Chapter1Rules]::TokenBasket) "Has Basket ${p}p"
    Assert-Equal ([JimeMods.Chapter1Rules]::WagonTileIndex) 0 "Wagon spawns farthest from door"
}

# 4. State serialization round-trip (preserving unrelated rules)
$state = New-Object JimeMods.Chapter1State
$state.RevealedTileCount = 4
$state.MarkSectionRevealed(1)
$state.MarkSectionRevealed(2)
$state.MarkSectionRevealed(4)
$state.MarkSectionExplored(1)
$state.BagEndSectionId = 4
$state.EnteredBagEnd = $true
$state.ShowViewButton = $true
$state.HasBasketBonus = $true
$state.LobeliaDistracted = $true
$state.GandalfHelped = $true
$state.WagonSpawned = $true
$state.WagonResolved = $false
$state.DespensaDone = $true
$state.DwalinFails = 1
$state.LastRoundEventShown = 3

Assert-True ($state.IsSectionRevealed(0)) 'Section 0 revealed by default'
Assert-True ($state.IsSectionRevealed(1)) 'Section 1 revealed'
Assert-False ($state.IsSectionRevealed(3)) 'Section 3 hidden'
Assert-True ($state.IsSectionExplored(0)) 'Section 0 explored by default'
Assert-True ($state.IsSectionExplored(1)) 'Section 1 explored'
Assert-False ($state.IsSectionExplored(2)) 'Section 2 unexplored'

$rules = New-Object 'System.Collections.Generic.List[string]'
$rules.Add('UNRELATED_CUSTOM_RULE')
$state.SaveToRules($rules)
Assert-True ($rules.Contains('UNRELATED_CUSTOM_RULE')) 'Unrelated rule preserved'
Assert-True ($rules.Contains('9901_BAGEND_SEC_4')) 'BagEnd section id saved'

$loaded = New-Object JimeMods.Chapter1State
$loaded.LoadFromRules($rules)
Assert-Equal $loaded.RevealedTileCount 4 'Round-trip RevealedTileCount'
Assert-Equal $loaded.RevealedSectionMask $state.RevealedSectionMask 'Round-trip RevealedSectionMask'
Assert-Equal $loaded.ExploredSectionMask $state.ExploredSectionMask 'Round-trip ExploredSectionMask'
Assert-Equal $loaded.BagEndSectionId 4 'Round-trip BagEndSectionId'
Assert-True ($loaded.IsSectionRevealed(4)) 'Loaded section 4 revealed'
Assert-False ($loaded.IsSectionRevealed(3)) 'Loaded section 3 hidden'
Assert-True ($loaded.IsSectionExplored(1)) 'Loaded section 1 explored'
Assert-False ($loaded.IsSectionExplored(2)) 'Loaded section 2 unexplored'
Assert-True $loaded.EnteredBagEnd 'Round-trip EnteredBagEnd'
Assert-True $loaded.ShowViewButton 'Round-trip ShowViewButton'
Assert-True $loaded.HasBasketBonus 'Round-trip HasBasketBonus'
Assert-True $loaded.LobeliaDistracted 'Round-trip LobeliaDistracted'
Assert-True $loaded.GandalfHelped 'Round-trip GandalfHelped'
Assert-True $loaded.WagonSpawned 'Round-trip WagonSpawned'
Assert-False $loaded.WagonResolved 'Round-trip WagonResolved'
Assert-True $loaded.DespensaDone 'Round-trip DespensaDone'
Assert-Equal $loaded.DwalinFails 1 'Round-trip DwalinFails'
Assert-Equal $loaded.LastRoundEventShown 3 'Round-trip LastRoundEventShown'

# Legacy save compatibility (only 9901_TILES_REVELADOS_ present)
$legacyRules = New-Object 'System.Collections.Generic.List[string]'
$legacyRules.Add('9901_TILES_REVELADOS_3')
$legacyLoaded = New-Object JimeMods.Chapter1State
$legacyLoaded.LoadFromRules($legacyRules)
Assert-Equal $legacyLoaded.RevealedTileCount 3 'Legacy RevealedTileCount'
Assert-True ($legacyLoaded.IsSectionRevealed(0)) 'Legacy sec 0 revealed'
Assert-True ($legacyLoaded.IsSectionRevealed(1)) 'Legacy sec 1 revealed'
Assert-True ($legacyLoaded.IsSectionRevealed(2)) 'Legacy sec 2 revealed'
Assert-False ($legacyLoaded.IsSectionRevealed(3)) 'Legacy sec 3 hidden'

# 5. Door entry: all together vs late heroes (RR #22.3 / #22.9-22.11)
$doorState = New-Object JimeMods.Chapter1State
$allRes = [JimeMods.Chapter1Rules]::EnterBagEnd($doorState, 0)
Assert-Equal $allRes.LoreDelta 1 'All together gives +1 Lore'
Assert-True $doorState.EnteredBagEnd 'EnteredBagEnd set'
Assert-True $doorState.ShowViewButton 'ShowViewButton set'
Assert-True $doorState.WagonSpawned 'WagonSpawned set'
Assert-True $allRes.ShouldSpawnWagon 'ShouldSpawnWagon true on entry'

$late0 = [JimeMods.Chapter1Rules]::ResolveDoorLateHero(0)
Assert-Equal $late0.FacedownFear 2 '0 successes = 2 facedown fear'
Assert-Equal $late0.ThreatDelta 1 '0 successes = +1 threat'
$late1 = [JimeMods.Chapter1Rules]::ResolveDoorLateHero(1)
Assert-Equal $late1.FacedownFear 1 '1 success = 1 facedown fear'
Assert-Equal $late1.ThreatDelta 1 '1 success = +1 threat'
$late2 = [JimeMods.Chapter1Rules]::ResolveDoorLateHero(2)
Assert-Equal $late2.FacedownFear 0 '2 successes = 0 fear'
Assert-Equal $late2.ThreatDelta 0 '2 successes = 0 threat'
$late4 = [JimeMods.Chapter1Rules]::ResolveDoorLateHero(4)
Assert-Equal $late4.FacedownFear 0 '4 successes clamped to 0 fear'

# 6. Exterior encounters including Wagon (Espertalhao title difficulty reduction)
$ext = New-Object JimeMods.Chapter1State
$ext.EnteredBagEnd = $true
$ext.WagonSpawned = $true

$vFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenVillager, 1, $ext)
Assert-Equal $vFail.ThreatDelta 1 'Villager fail = +1 threat'
Assert-False $vFail.RemoveToken 'Villager stays on fail'
$vPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenVillager, 2, $ext)
Assert-Equal $vPass.LoreDelta 1 'Villager pass = +1 Lore'
Assert-True $vPass.RemoveToken 'Villager removed on pass'

$gPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenGandalfClue, 2, $ext)
Assert-Equal $gPass.LoreDelta 1 'Gandalf clue pass = +1 Lore'
Assert-Equal $gPass.InspirationDelta 1 'Gandalf clue pass = +1 Inspiration'
Assert-True $ext.GandalfClueFound 'GandalfClueFound set'

$bFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenBasket, 0, $ext)
Assert-Equal $bFail.FacedownFear 1 'Basket fail = 1 facedown fear'
Assert-True $bFail.RemoveToken 'Basket discarded on fail'
$ext2 = New-Object JimeMods.Chapter1State
$bPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenBasket, 2, $ext2)
Assert-True $ext2.HasBasketBonus 'Basket bonus enabled'
Assert-Equal $bPass.InspirationDelta 1 'Basket pass = +1 Inspiration'

# Wagon requires 3 successes BEFORE Lobelia distracted
Assert-Equal ([JimeMods.Chapter1Rules]::GetWagonDifficulty($ext)) 3 'Wagon difficulty 3 without Lobelia distracted'
$wFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenWagon, 2, $ext)
Assert-False $wFail.GrantWagonTitle 'Wagon 2 successes fails without Lobelia'
Assert-Equal $wFail.ThreatDelta 2 'Wagon fail = +2 threat'
Assert-Equal $wFail.FacedownFear 1 'Wagon fail = 1 facedown fear'

# Distract Lobelia -> Wagon difficulty drops to 2!
$lPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenLobelia, 2, $ext)
Assert-Equal $lPass.ThreatDelta -2 'Lobelia pass = -2 threat'
Assert-True $ext.LobeliaDistracted 'LobeliaDistracted set'
Assert-Equal ([JimeMods.Chapter1Rules]::GetWagonDifficulty($ext)) 2 'Wagon difficulty 2 with Lobelia distracted'

$wPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenWagon, 2, $ext)
Assert-True $wPass.GrantWagonTitle 'Wagon grants Sly Tongue title'
Assert-Equal $wPass.LoreDelta 2 'Wagon pass = +2 Lore'
Assert-True $ext.WagonResolved 'WagonResolved set'
Assert-True $ext.WagonTitleAwarded 'WagonTitleAwarded set'

# 7. Interior tasks: real tests, bonuses, 2-fail pity rule, Thorin spawn
$intState = New-Object JimeMods.Chapter1State
$intState.EnteredBagEnd = $true
$intState.HasBasketBonus = $true
Assert-Equal ([JimeMods.Chapter1Rules]::GetDespensaDifficulty($intState)) 1 'Despensa reduced to 1 with basket'
$dPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDespensa, 1, $intState)
Assert-True $dPass.CompletedTask 'Despensa passes at 1 with basket'
Assert-Equal $dPass.InspirationDelta 1 'Despensa pass = +1 Inspiration'
Assert-False $dPass.ShouldSpawnThorin 'Thorin waits for all 3'

# Dwalin fails twice -> auto-advances on 2nd fail with +2 threat (anti-frustration)
$dwFail1 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDwalin, 0, $intState)
Assert-False $dwFail1.CompletedTask 'Dwalin 1st fail does not complete'
Assert-Equal $dwFail1.FacedownDamage 1 'Dwalin fail = 1 facedown damage'
Assert-Equal $dwFail1.ThreatDelta 1 'Dwalin fail = +1 threat'
$dwFail2 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDwalin, 1, $intState)
Assert-True $dwFail2.CompletedTask 'Dwalin 2nd fail auto-completes'
Assert-Equal $dwFail2.ThreatDelta 2 'Dwalin 2nd fail costs +2 threat'
Assert-True $intState.DwalinDone 'DwalinDone set'

# Fili pass triggers Thorin!
$fPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenFili, 2, $intState)
Assert-True $fPass.CompletedTask 'Fili passes at 2'
Assert-Equal $fPass.ThreatDelta -1 'Fili pass = -1 threat'
Assert-True $fPass.ShouldSpawnThorin 'Thorin spawns on 3/3'
Assert-True $intState.ThorinSpawned 'ThorinSpawned set'

# 8. Gandalf support once
$gHelp1 = [JimeMods.Chapter1Rules]::ResolveGandalfSupport($intState)
Assert-Equal $gHelp1.InspirationDelta 1 'Gandalf gives +1 Inspiration'
Assert-True $gHelp1.PromptHeroSelect 'Gandalf asks which hero'
Assert-True $intState.GandalfHelped 'GandalfHelped set'
$gHelp2 = [JimeMods.Chapter1Rules]::ResolveGandalfSupport($intState)
Assert-Equal $gHelp2.InspirationDelta 0 'Gandalf cannot be triggered twice'

# 9. Round events & alternate threat ending
$rState = New-Object JimeMods.Chapter1State
$evExt2 = [JimeMods.Chapter1Rules]::GetRoundEventKey(2, $rState)
Assert-True (![string]::IsNullOrEmpty($evExt2)) 'Exterior round 2 has event'
Assert-Equal ([JimeMods.Chapter1Rules]::GetRoundEventKey(2, $rState)) '' 'Round event fires only once per round'
$rState.EnteredBagEnd = $true
$evInt3 = [JimeMods.Chapter1Rules]::GetRoundEventKey(3, $rState)
Assert-True ($evInt3 -like '*INT*') 'Interior round 3 uses interior event'

Assert-False ([JimeMods.Chapter1Rules]::IsThreatAlternateEnding(24, 26)) '24/26 not alternate ending yet'
Assert-True ([JimeMods.Chapter1Rules]::IsThreatAlternateEnding(25, 26)) '25/26 triggers alternate ending'

# 10. Contract decision & Cap 2 flags
$cState1 = New-Object JimeMods.Chapter1State
$cState1.EnteredBagEnd = $true
$cState1.ThorinSpawned = $true
$signRes = [JimeMods.Chapter1Rules]::ResolveContractDecision($true, 10, 26, $cState1)
Assert-Equal $signRes.LoreDelta 2 'Sign contract gives +2 Lore'
Assert-True $cState1.ContractSigned 'ContractSigned set'
Assert-False $cState1.AlternativeEndingTriggered 'No alternative ending on clean sign'

$cState2 = New-Object JimeMods.Chapter1State
$cState2.EnteredBagEnd = $true
$cState2.ThorinSpawned = $true
$hesitateRes = [JimeMods.Chapter1Rules]::ResolveContractDecision($false, 10, 26, $cState2)
Assert-Equal $hesitateRes.LoreDelta 0 'Hesitate gives 0 bonus Lore'
Assert-True $cState2.ContractFainted 'ContractFainted set'

$cState3 = New-Object JimeMods.Chapter1State
$cState3.EnteredBagEnd = $true
$altRes = [JimeMods.Chapter1Rules]::ResolveContractDecision($true, 25, 26, $cState3)
Assert-True $cState3.AlternativeEndingTriggered 'Threat near max forces morning-after ending'
Assert-Equal $altRes.LoreDelta 0 'Forced ending gives no bonus Lore'

# 11. Objective key progression
$oState = New-Object JimeMods.Chapter1State
Assert-Equal ([JimeMods.Chapter1Rules]::GetObjectiveKey($oState)) 'CH1_OBJ_FIND_BAG_END' 'Objective 1'
$oState.EnteredBagEnd = $true
Assert-Equal ([JimeMods.Chapter1Rules]::GetObjectiveKey($oState)) 'CH1_OBJ_INTERIOR_PROGRESS' 'Objective 2 (0/N)'
$oState.DespensaDone = $true
Assert-Equal ([JimeMods.Chapter1Rules]::GetObjectiveKey($oState)) 'CH1_OBJ_INTERIOR_PROGRESS' 'Objective 2 (1/N)'
$oState.DwalinDone = $true
$oState.FiliDone = $true
$oState.ThorinSpawned = $true
Assert-Equal ([JimeMods.Chapter1Rules]::GetObjectiveKey($oState)) 'CH1_OBJ_THORIN_CONTRACT' 'Objective 3'

# 12. Reset clears state and rule tags
$rules.Clear()
$oState.SaveToRules($rules)
$rules.Add('KEEP_ME')
[JimeMods.Chapter1Rules]::ClearRuleTags($rules)
Assert-Equal $rules.Count 1 'ClearRuleTags removes only 9901_ tags'
Assert-Equal $rules[0] 'KEEP_ME' 'Unrelated tag kept'

# 13. Native ExploreNode enforcement: no TokenExploreBase/ExploreTokenId, valid Circle token types
$rulesType = [JimeMods.Chapter1Rules]
$planType = [JimeMods.ExteriorTilePlan]
Assert-Equal ($rulesType.GetField('TokenExploreBase')) $null 'TokenExploreBase removed'
Assert-Equal ($planType.GetField('ExploreTokenId')) $null 'ExploreTokenId removed'
Assert-False ([JimeMods.Chapter1Rules]::IsValidSpawnedCircleToken(0)) 'None (0) invalid circle token'
Assert-False ([JimeMods.Chapter1Rules]::IsValidSpawnedCircleToken(1)) 'Circle_Explore (1) invalid (no material in pool)'
foreach ($validType in 2..7) {
    Assert-True ([JimeMods.Chapter1Rules]::IsValidSpawnedCircleToken($validType)) "Circle token $validType valid"
}
Assert-False ([JimeMods.Chapter1Rules]::IsValidSpawnedCircleToken(8)) 'Out of range (8) invalid circle token'

# 14. AssignSectionRoles by BFS distance (farthest section becomes BagEndDoor)
$bfsDist = [int[]]@(0, 1, 1, 3, 2, 2)
$bfsPlan = [JimeMods.Chapter1Rules]::AssignSectionRoles(6, $bfsDist)
Assert-Equal $bfsPlan.Count 6 'BFS plan length 6'
Assert-Equal $bfsPlan[0].Role ([JimeMods.ExteriorTileRole]::Start) 'BFS section 0 is Start'
Assert-Equal $bfsPlan[3].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) 'BFS farthest section (3, dist=3) is BagEndDoor'
Assert-Equal $bfsPlan[3].TokenId ([JimeMods.Chapter1Rules]::TokenDoor) 'BFS BagEnd token is TokenDoor'
$bfsTokenIds = @($bfsPlan | ForEach-Object { $_.TokenId })
Assert-True ($bfsTokenIds -contains [JimeMods.Chapter1Rules]::TokenVillager) 'BFS 6p has Villager'
Assert-True ($bfsTokenIds -contains [JimeMods.Chapter1Rules]::TokenGandalfClue) 'BFS 6p has GandalfClue'
Assert-True ($bfsTokenIds -contains [JimeMods.Chapter1Rules]::TokenLobelia) 'BFS 6p has Lobelia'
Assert-True ($bfsTokenIds -contains [JimeMods.Chapter1Rules]::TokenBasket) 'BFS 6p has Basket'

# 5-section branching BFS: BagEnd at section 2 (dist=2), Basket on Start (0), core 4 guaranteed
$bfs5 = [int[]]@(0, 1, 2, 1, 1)
$bfs5Plan = [JimeMods.Chapter1Rules]::AssignSectionRoles(5, $bfs5)
Assert-Equal $bfs5Plan[0].Role ([JimeMods.ExteriorTileRole]::Start) 'BFS5 section 0 is Start'
Assert-Equal $bfs5Plan[0].TokenId ([JimeMods.Chapter1Rules]::TokenBasket) 'BFS5 solo puts Basket on Start'
Assert-Equal $bfs5Plan[2].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) 'BFS5 farthest section (2, dist=2) is BagEndDoor'
$bfs5Ids = @($bfs5Plan | ForEach-Object { $_.TokenId })
Assert-True ($bfs5Ids -contains [JimeMods.Chapter1Rules]::TokenVillager) 'BFS5 has Villager'
Assert-True ($bfs5Ids -contains [JimeMods.Chapter1Rules]::TokenGandalfClue) 'BFS5 has GandalfClue'
Assert-True ($bfs5Ids -contains [JimeMods.Chapter1Rules]::TokenLobelia) 'BFS5 has Lobelia'
Assert-True ($bfs5Ids -contains [JimeMods.Chapter1Rules]::TokenBasket) 'BFS5 has Basket'

# 7..10 section BFS: extras assigned TokenExtraSearchBase + k
$bfs8 = [int[]]@(0, 1, 1, 2, 2, 3, 3, 4)
$bfs8Plan = [JimeMods.Chapter1Rules]::AssignSectionRoles(8, $bfs8)
Assert-Equal $bfs8Plan[7].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) 'BFS8 farthest section (7) is BagEndDoor'
$bfs8Ids = @($bfs8Plan | ForEach-Object { $_.TokenId })
Assert-True ($bfs8Ids -contains [JimeMods.Chapter1Rules]::TokenVillager) 'BFS8 has Villager'
Assert-True ($bfs8Ids -contains [JimeMods.Chapter1Rules]::TokenGandalfClue) 'BFS8 has GandalfClue'
Assert-True ($bfs8Ids -contains [JimeMods.Chapter1Rules]::TokenBasket) 'BFS8 has Basket'
Assert-True ($bfs8Ids -contains [JimeMods.Chapter1Rules]::TokenLobelia) 'BFS8 has Lobelia'
Assert-True ($bfs8Ids -contains [JimeMods.Chapter1Rules]::TokenExtraSearchBase) 'BFS8 has extra search 0'

# 15. ComputeAdjacentHiddenSections filters revealed, negative, and duplicate IDs
$adj = [JimeMods.Chapter1Rules]::ComputeAdjacentHiddenSections([int[]]@(-1, 0, 1, 2, 2, 3, 1, 4), (1 -bor (1 -shl 2)))
Assert-Equal ($adj -join ',') '1,3,4' 'Adjacent hidden sections filtered and deduped'

# 16. Curated Shire tile whitelist (no caves, tombs, gallows, dark ruins; distinct physical numbers)
$coreIds = [JimeMods.Chapter1Rules]::ShireCoreTileIds
$extraIds = [JimeMods.Chapter1Rules]::ShireExtraTileIds
Assert-Equal $coreIds.Length 6 '6 curated Shire core tile IDs'
Assert-Equal ($coreIds -join ',') '203A,300B,202A,207A,303A,302A' 'Exact Shire core tile sequence'
$seenNums = New-Object 'System.Collections.Generic.HashSet[string]'
foreach ($tid in ($coreIds + $extraIds)) {
    Assert-True ([JimeMods.Chapter1Rules]::IsShireSafeTileId($tid)) "Shire tile $tid is safe"
    $num = $tid.Substring(0, 3)
    Assert-True ($seenNums.Add($num)) "No front/back physical conflict for tile number $num ($tid)"
}
foreach ($bad in @('204B','206A','207B','210B','303B','306B','307B','205A','100A','208B')) {
    Assert-False ([JimeMods.Chapter1Rules]::IsShireSafeTileId($bad)) "Unsafe/cave/dark tile $bad rejected"
}

# 17. AssignSectionRolesByTiles maps exact physical tiles -> thematic primary + secondary tokens
$tileIds2p = [string[]]@('203A','300B','202A','207A','303A','302A')
$dist2p = [int[]]@(0, 1, 1, 2, 2, 3)
$plan2p = [JimeMods.Chapter1Rules]::AssignSectionRolesByTiles($tileIds2p, $dist2p)
Assert-Equal $plan2p.Count 6 '2p tile-mapped plan length 6'
Assert-Equal $plan2p[0].Role ([JimeMods.ExteriorTileRole]::Start) '203A is Start'
Assert-Equal $plan2p[0].TokenId ([JimeMods.Chapter1Rules]::TokenGandalfClue) '203A has Gandalf clue'
Assert-Equal $plan2p[0].FlavorKey 'CH1_TILE_DESC_203A' '203A flavor key'
Assert-Equal $plan2p[1].TokenId ([JimeMods.Chapter1Rules]::TokenMarket) '300B primary is Market'
Assert-Equal $plan2p[1].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenGossipNeighbors) '300B secondary is GossipNeighbors'
Assert-Equal $plan2p[1].FlavorKey 'CH1_TILE_DESC_300B' '300B flavor key'
Assert-Equal $plan2p[2].TokenId ([JimeMods.Chapter1Rules]::TokenVillager) '202A primary is Villager'
Assert-Equal $plan2p[2].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenBasket) '202A secondary is Basket'
Assert-Equal $plan2p[3].TokenId ([JimeMods.Chapter1Rules]::TokenBridgeDwarves) '207A primary is BridgeDwarves'
Assert-Equal $plan2p[3].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenFallenBarrel) '207A secondary is FallenBarrel'
Assert-Equal $plan2p[4].TokenId ([JimeMods.Chapter1Rules]::TokenLobelia) '303A primary is Lobelia'
Assert-Equal $plan2p[4].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenLostDwarf) '303A secondary is LostDwarf'
Assert-Equal $plan2p[5].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) '302A is BagEndDoor'
Assert-Equal $plan2p[5].TokenId ([JimeMods.Chapter1Rules]::TokenDoor) '302A primary is TokenDoor'
Assert-Equal $plan2p[5].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenFenceShortcut) '302A secondary is FenceShortcut'

$all2pTokens = @($plan2p | ForEach-Object { @($_.TokenId, $_.SecondaryTokenId) } | Where-Object { $_ -gt 0 })
Assert-Equal $all2pTokens.Count 11 '2p exterior spawns 11 tokens (official-style density)'
$threats2p = @($all2pTokens | Where-Object { [JimeMods.Chapter1Rules]::IsExteriorThreatTokenId($_) })
Assert-Equal $threats2p.Count 3 '2p exterior has 3 Threat tokens'

# Dynamic scaling 3p..7p: 7..11 tiles, 13..21 unique tokens, themed extras with zero duplicates
$extraSeq = @('205B','304B','209B','400A','204A')
$expectedTotals = @{ 3 = 13; 4 = 15; 5 = 17; 6 = 19; 7 = 21 }
$expectedThreats = @{ 3 = 4; 4 = 4; 5 = 5; 6 = 5; 7 = 6 }
foreach ($p in 3..7) {
    $extraCount = $p - 2
    $tileIds = [string[]]@('203A','300B','202A','207A','303A') + $extraSeq[0..($extraCount - 1)] + @('302A')
    $dists = [int[]]@(0..($tileIds.Length - 1))
    $planP = [JimeMods.Chapter1Rules]::AssignSectionRolesByTiles($tileIds, $dists)
    Assert-Equal $planP.Count ($p + 4) "${p}p tile count"
    Assert-Equal $planP[$planP.Count - 1].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) "302A remains BagEndDoor for ${p}p"

    $tokensP = @($planP | ForEach-Object { @($_.TokenId, $_.SecondaryTokenId) } | Where-Object { $_ -gt 0 })
    Assert-Equal $tokensP.Count $expectedTotals[$p] "${p}p exterior token total"
    $uniqSet = New-Object 'System.Collections.Generic.HashSet[int]'
    foreach ($tid in $tokensP) {
        Assert-True ($uniqSet.Add($tid)) "${p}p has no duplicate exterior token id $tid"
    }
    $threatsP = @($tokensP | Where-Object { [JimeMods.Chapter1Rules]::IsExteriorThreatTokenId($_) })
    Assert-Equal $threatsP.Count $expectedThreats[$p] "${p}p exterior threat count"
}

# Exact primary + secondary mappings on extra Shire tiles (7p = 11 tiles)
$tileIds7p = [string[]]@('203A','300B','202A','207A','303A','205B','304B','209B','400A','204A','302A')
$dist7p = [int[]]@(0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 6)
$plan7p = [JimeMods.Chapter1Rules]::AssignSectionRolesByTiles($tileIds7p, $dist7p)
Assert-Equal $plan7p[5].FlavorKey 'CH1_TILE_DESC_205B' '205B flavor key'
Assert-Equal $plan7p[5].TokenId ([JimeMods.Chapter1Rules]::TokenDockPonies) '205B primary is DockPonies'
Assert-Equal $plan7p[5].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenBarnWatch) '205B secondary is BarnWatch'
Assert-Equal $plan7p[6].FlavorKey 'CH1_TILE_DESC_304B' '304B flavor key'
Assert-Equal $plan7p[6].TokenId ([JimeMods.Chapter1Rules]::TokenFlowerPicnic) '304B primary is FlowerPicnic'
Assert-Equal $plan7p[6].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenStreamFootprints) '304B secondary is StreamFootprints'
Assert-Equal $plan7p[7].FlavorKey 'CH1_TILE_DESC_209B' '209B flavor key'
Assert-Equal $plan7p[7].TokenId ([JimeMods.Chapter1Rules]::TokenCabinChimney) '209B primary is CabinChimney'
Assert-Equal $plan7p[7].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenCabinDog) '209B secondary is CabinDog'
Assert-Equal $plan7p[8].FlavorKey 'CH1_TILE_DESC_400A' '400A flavor key'
Assert-Equal $plan7p[8].TokenId ([JimeMods.Chapter1Rules]::TokenCreekDwarf) '400A primary is CreekDwarf'
Assert-Equal $plan7p[8].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenCartRut) '400A secondary is CartRut'
Assert-Equal $plan7p[9].FlavorKey 'CH1_TILE_DESC_204A' '204A flavor key'
Assert-Equal $plan7p[9].TokenId ([JimeMods.Chapter1Rules]::TokenLakesideFisherman) '204A primary is LakesideFisherman'
Assert-Equal $plan7p[9].SecondaryTokenId ([JimeMods.Chapter1Rules]::TokenLakesideRumor) '204A secondary is LakesideRumor'
Assert-Equal $plan7p[10].Role ([JimeMods.ExteriorTileRole]::BagEndDoor) '302A remains BagEndDoor on 11 tiles'

# 18. Multi-choice & new exterior/interior encounter resolutions
$ms = New-Object JimeMods.Chapter1State
$mkt0 = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenMarket, 2, $ms, 0)
Assert-Equal $mkt0.LoreDelta 1 'Market choice 0 pass = +1 Lore'
Assert-Equal $mkt0.MessageKey 'CH1_MARKET_PASS_LORE' 'Market choice 0 msg'
Assert-True $ms.MarketDone 'MarketDone set'
Assert-False $ms.HasBasketBonus 'Market choice 0 does not set basket bonus'

$ms2 = New-Object JimeMods.Chapter1State
$mktFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenMarket, 1, $ms2, 1)
Assert-Equal $mktFail.ThreatDelta 1 'Market fail = +1 threat'
Assert-False $mktFail.RemoveToken 'Market stays on fail'
$mkt1 = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenMarket, 2, $ms2, 1)
Assert-Equal $mkt1.InspirationDelta 1 'Market choice 1 pass = +1 Inspiration'
Assert-True $ms2.HasBasketBonus 'Market choice 1 sets HasBasketBonus (Despensa 2->1)'
Assert-Equal $mkt1.MessageKey 'CH1_MARKET_PASS_FOOD' 'Market choice 1 msg'

$gFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenGossipNeighbors, 1, $ms2, 0)
Assert-Equal $gFail.ThreatDelta 2 'GossipNeighbors fail = +2 threat'
$gPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenGossipNeighbors, 2, $ms2, 1)
Assert-Equal $gPass.ThreatDelta -1 'GossipNeighbors pass = -1 threat'
Assert-True $gPass.RemoveToken 'GossipNeighbors removed on pass'
Assert-True $ms2.GossipDone 'GossipDone set'

$vHelp = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenVillager, 2, $ms2, 1)
Assert-Equal $vHelp.InspirationDelta 1 'Villager choice 1 pass = +1 Inspiration'
Assert-Equal $vHelp.LoreDelta 0 'Villager choice 1 gives Inspiration not Lore'
Assert-Equal $vHelp.MessageKey 'CH1_VILLAGER_PASS_HELP' 'Villager choice 1 msg'

$bdFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenBridgeDwarves, 0, $ms2, 0)
Assert-Equal $bdFail.ThreatDelta 2 'BridgeDwarves fail = +2 threat'
$bdPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenBridgeDwarves, 2, $ms2, 0)
Assert-Equal $bdPass.ThreatDelta -1 'BridgeDwarves pass = -1 threat'
Assert-Equal $bdPass.InspirationDelta 1 'BridgeDwarves pass = +1 Inspiration'
Assert-True $ms2.BridgeDwarvesDone 'BridgeDwarvesDone set'

Assert-Equal ([JimeMods.Chapter1Rules]::GetDwalinDifficulty($ms2)) 2 'Dwalin diff 2 without barrel bonus'
$brPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenFallenBarrel, 2, $ms2, 0)
Assert-True $ms2.HasBarrelBonus 'FallenBarrel pass sets HasBarrelBonus'
Assert-Equal $brPass.InspirationDelta 1 'FallenBarrel pass = +1 Inspiration'
Assert-Equal ([JimeMods.Chapter1Rules]::GetDwalinDifficulty($ms2)) 1 'Dwalin diff 1 with barrel bonus'
$brFailState = New-Object JimeMods.Chapter1State
$brFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenFallenBarrel, 0, $brFailState, 0)
Assert-Equal $brFail.FacedownDamage 1 'FallenBarrel fail = 1 facedown damage'
Assert-True $brFail.RemoveToken 'FallenBarrel removed on fail'

$ldPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenLostDwarf, 2, $ms2, 0)
Assert-Equal $ldPass.LoreDelta 1 'LostDwarf pass = +1 Lore'
Assert-Equal $ldPass.ThreatDelta -1 'LostDwarf pass = -1 threat'
Assert-True $ms2.LostDwarfDone 'LostDwarfDone set'

$fsFailState = New-Object JimeMods.Chapter1State
$fsFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenFenceShortcut, 0, $fsFailState, 0)
Assert-Equal $fsFail.FacedownFear 1 'FenceShortcut fail = 1 facedown fear'
Assert-True $fsFail.RemoveToken 'FenceShortcut removed on fail'
$fsPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenFenceShortcut, 2, $ms2, 0)
Assert-Equal $fsPass.InspirationDelta 1 'FenceShortcut pass = +1 Inspiration'
Assert-True $ms2.FenceShortcutDone 'FenceShortcutDone set'

# Interior optional encounters (Bofur threat + BilboTea search) do NOT block Thorin
$bofFail = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBofur, 0, $ms2)
Assert-Equal $bofFail.ThreatDelta 2 'Bofur fail = +2 threat'
$bofPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBofur, 2, $ms2)
Assert-Equal $bofPass.ThreatDelta -2 'Bofur pass = -2 threat'
Assert-Equal $bofPass.InspirationDelta 1 'Bofur pass = +1 Inspiration'
Assert-True $ms2.BofurDone 'BofurDone set'
Assert-False $bofPass.ShouldSpawnThorin 'Bofur does not spawn Thorin'

$teaFail = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBilboTea, 0, $ms2)
Assert-Equal $teaFail.ThreatDelta 1 'BilboTea fail = +1 threat'
$teaPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBilboTea, 2, $ms2)
Assert-Equal $teaPass.LoreDelta 1 'BilboTea pass = +1 Lore'
Assert-Equal $teaPass.InspirationDelta 1 'BilboTea pass = +1 Inspiration'
Assert-True $ms2.BilboTeaDone 'BilboTeaDone set'
Assert-False $teaPass.ShouldSpawnThorin 'BilboTea does not spawn Thorin'

# Dwalin respects HasBarrelBonus (passes with 1 success)
$dwBarrelPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDwalin, 1, $ms2)
Assert-True $dwBarrelPass.CompletedTask 'Dwalin passes at 1 with barrel bonus'

# 19. Round-trip persistence of all new Chapter1State flags
$newRules = New-Object 'System.Collections.Generic.List[string]'
$ms2.SaveToRules($newRules)
$msLoaded = New-Object JimeMods.Chapter1State
$msLoaded.LoadFromRules($newRules)
Assert-True $msLoaded.MarketDone 'Round-trip MarketDone'
Assert-True $msLoaded.GossipDone 'Round-trip GossipDone'
Assert-True $msLoaded.BridgeDwarvesDone 'Round-trip BridgeDwarvesDone'
Assert-True $msLoaded.HasBarrelBonus 'Round-trip HasBarrelBonus'
Assert-True $msLoaded.LostDwarfDone 'Round-trip LostDwarfDone'
Assert-True $msLoaded.FenceShortcutDone 'Round-trip FenceShortcutDone'
Assert-True $msLoaded.BofurDone 'Round-trip BofurDone'
Assert-True $msLoaded.BilboTeaDone 'Round-trip BilboTeaDone'

# 20. Extra exterior tokens (9961..9970 + fallback 9925) resolution & ResolvedExtraTokenMask persistence
$exState = New-Object JimeMods.Chapter1State
$dpFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenDockPonies, 0, $exState, 0)
Assert-Equal $dpFail.FacedownFear 1 'DockPonies fail = 1 facedown fear'
Assert-True $dpFail.RemoveToken 'DockPonies removed on fail'
Assert-True ($exState.IsExtraTokenDone([JimeMods.Chapter1Rules]::TokenDockPonies)) 'DockPonies marked done in mask'
$dpPassState = New-Object JimeMods.Chapter1State
$dpPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenDockPonies, 2, $dpPassState, 0)
Assert-Equal $dpPass.InspirationDelta 1 'DockPonies pass = +1 Inspiration'

$bwPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenBarnWatch, 2, $exState, 0)
Assert-Equal $bwPass.ThreatDelta -1 'BarnWatch pass = -1 threat'
$fpPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenFlowerPicnic, 2, $exState, 0)
Assert-Equal $fpPass.LoreDelta 1 'FlowerPicnic pass = +1 Lore'
$sfPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenStreamFootprints, 2, $exState, 0)
Assert-Equal $sfPass.InspirationDelta 1 'StreamFootprints pass = +1 Inspiration'
Assert-Equal $sfPass.LoreDelta 1 'StreamFootprints pass = +1 Lore'
$ccPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenCabinChimney, 2, $exState, 0)
Assert-Equal $ccPass.LoreDelta 1 'CabinChimney pass = +1 Lore'
Assert-Equal $ccPass.ThreatDelta -1 'CabinChimney pass = -1 threat'
$cdPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenCabinDog, 2, $exState, 0)
Assert-Equal $cdPass.ThreatDelta -2 'CabinDog pass = -2 threat'
$crdPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenCreekDwarf, 2, $exState, 0)
Assert-Equal $crdPass.LoreDelta 1 'CreekDwarf pass = +1 Lore'
Assert-Equal $crdPass.InspirationDelta 1 'CreekDwarf pass = +1 Inspiration'
$crFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenCartRut, 0, $exState, 0)
Assert-Equal $crFail.FacedownDamage 1 'CartRut fail = 1 facedown damage'
Assert-True $crFail.RemoveToken 'CartRut removed on fail'
$lfPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenLakesideFisherman, 2, $exState, 0)
Assert-Equal $lfPass.LoreDelta 1 'LakesideFisherman pass = +1 Lore'
$lrFail = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenLakesideRumor, 0, $exState, 0)
Assert-Equal $lrFail.ThreatDelta 2 'LakesideRumor fail = +2 threat'
Assert-False $lrFail.RemoveToken 'LakesideRumor stays on fail'
Assert-False ($exState.IsExtraTokenDone([JimeMods.Chapter1Rules]::TokenLakesideRumor)) 'LakesideRumor not marked done on fail'
$lrPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenLakesideRumor, 2, $exState, 0)
Assert-Equal $lrPass.ThreatDelta -2 'LakesideRumor pass = -2 threat'
Assert-True $lrPass.RemoveToken 'LakesideRumor removed on pass'
$fbPass = [JimeMods.Chapter1Rules]::ResolveExteriorEncounter([JimeMods.Chapter1Rules]::TokenExtraSearchBase, 2, $exState, 0)
Assert-True ($exState.IsExtraTokenDone([JimeMods.Chapter1Rules]::TokenExtraSearchBase)) 'Fallback ExtraSearchBase marked done in mask'

$exRules = New-Object 'System.Collections.Generic.List[string]'
$exState.SaveToRules($exRules)
$maskTags = @($exRules | Where-Object { $_ -like '9901_EXTRA_MASK_*' })
Assert-Equal $maskTags.Count 1 'Saved 9901_EXTRA_MASK_* tag'
$exLoaded = New-Object JimeMods.Chapter1State
$exLoaded.LoadFromRules($exRules)
Assert-Equal $exLoaded.ResolvedExtraTokenMask $exState.ResolvedExtraTokenMask 'Round-trip ResolvedExtraTokenMask'
foreach ($doneId in @(
    [JimeMods.Chapter1Rules]::TokenDockPonies,
    [JimeMods.Chapter1Rules]::TokenBarnWatch,
    [JimeMods.Chapter1Rules]::TokenFlowerPicnic,
    [JimeMods.Chapter1Rules]::TokenStreamFootprints,
    [JimeMods.Chapter1Rules]::TokenCabinChimney,
    [JimeMods.Chapter1Rules]::TokenCabinDog,
    [JimeMods.Chapter1Rules]::TokenCreekDwarf,
    [JimeMods.Chapter1Rules]::TokenCartRut,
    [JimeMods.Chapter1Rules]::TokenLakesideFisherman,
    [JimeMods.Chapter1Rules]::TokenLakesideRumor,
    [JimeMods.Chapter1Rules]::TokenExtraSearchBase
)) {
    Assert-True ($exLoaded.IsExtraTokenDone($doneId)) "Loaded extra token $doneId stays done"
}

# 21. Dynamic interior scaling for 4p (4 required tasks + NoriCellar threat) & 7p (5 required tasks + HallChaos threat)
$int4 = New-Object JimeMods.Chapter1State
$int4.EnteredBagEnd = $true
[void][JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDespensa, 2, $int4, 4)
[void][JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDwalin, 2, $int4, 4)
$f4 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenFili, 2, $int4, 4)
Assert-False $f4.ShouldSpawnThorin '4p: 3/4 tasks must NOT spawn Thorin'
Assert-Equal ($int4.CompletedInteriorTaskCount(4)) 3 '4p completed count = 3'

$noriFail = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenNoriCellar, 0, $int4, 4)
Assert-Equal $noriFail.ThreatDelta 2 'NoriCellar fail = +2 threat'
$noriPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenNoriCellar, 2, $int4, 4)
Assert-Equal $noriPass.ThreatDelta -2 'NoriCellar pass = -2 threat'
Assert-False $noriPass.ShouldSpawnThorin 'NoriCellar optional threat does not spawn Thorin'
Assert-True $int4.NoriCellarDone 'NoriCellarDone set'

$ogFail1 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenOinGloin, 0, $int4, 4)
Assert-False $ogFail1.CompletedTask 'OinGloin 1st fail does not complete'
Assert-Equal $ogFail1.ThreatDelta 1 'OinGloin 1st fail = +1 threat'
Assert-Equal $ogFail1.FacedownFear 1 'OinGloin 1st fail = 1 facedown fear'
$ogFail2 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenOinGloin, 0, $int4, 4)
Assert-True $ogFail2.CompletedTask 'OinGloin 2nd fail auto-completes'
Assert-Equal $ogFail2.ThreatDelta 2 'OinGloin 2nd fail = +2 threat'
Assert-True $ogFail2.ShouldSpawnThorin '4p: 4/4 tasks spawns Thorin'
Assert-True $int4.ThorinSpawned '4p: ThorinSpawned set'

$int7 = New-Object JimeMods.Chapter1State
$int7.EnteredBagEnd = $true
[void][JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDespensa, 2, $int7, 7)
[void][JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenDwalin, 2, $int7, 7)
[void][JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenFili, 2, $int7, 7)
$og7 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenOinGloin, 2, $int7, 7)
Assert-False $og7.ShouldSpawnThorin '7p: 4/5 tasks must NOT spawn Thorin'
Assert-Equal $og7.LoreDelta 1 'OinGloin pass = +1 Lore'
Assert-Equal ($int7.CompletedInteriorTaskCount(7)) 4 '7p completed count = 4'

$hcFail = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenHallChaos, 0, $int7, 7)
Assert-Equal $hcFail.ThreatDelta 2 'HallChaos fail = +2 threat'
$hcPass = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenHallChaos, 2, $int7, 7)
Assert-Equal $hcPass.ThreatDelta -2 'HallChaos pass = -2 threat'
Assert-False $hcPass.ShouldSpawnThorin 'HallChaos optional threat does not spawn Thorin'
Assert-True $int7.HallChaosDone 'HallChaosDone set'

$bfFail1 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBomburFeast, 0, $int7, 7)
Assert-False $bfFail1.CompletedTask 'BomburFeast 1st fail does not complete'
Assert-Equal $bfFail1.ThreatDelta 2 'BomburFeast 1st fail = +2 threat'
$bfFail2 = [JimeMods.Chapter1Rules]::ResolveInteriorTask([JimeMods.Chapter1Rules]::TokenBomburFeast, 0, $int7, 7)
Assert-True $bfFail2.CompletedTask 'BomburFeast 2nd fail auto-completes'
Assert-Equal $bfFail2.ThreatDelta 2 'BomburFeast 2nd fail = +2 threat'
Assert-True $bfFail2.ShouldSpawnThorin '7p: 5/5 tasks spawns Thorin'
Assert-True $int7.ThorinSpawned '7p: ThorinSpawned set'

# Round-trip persistence of new interior flags & fail counters
$intPersist = New-Object JimeMods.Chapter1State
$intPersist.OinGloinDone = $true
$intPersist.BomburFeastDone = $true
$intPersist.NoriCellarDone = $true
$intPersist.HallChaosDone = $true
$intPersist.OinGloinFails = 1
$intPersist.BomburFails = 1
$intRules = New-Object 'System.Collections.Generic.List[string]'
$intPersist.SaveToRules($intRules)
$intLoaded = New-Object JimeMods.Chapter1State
$intLoaded.LoadFromRules($intRules)
Assert-True $intLoaded.OinGloinDone 'Round-trip OinGloinDone'
Assert-True $intLoaded.BomburFeastDone 'Round-trip BomburFeastDone'
Assert-True $intLoaded.NoriCellarDone 'Round-trip NoriCellarDone'
Assert-True $intLoaded.HallChaosDone 'Round-trip HallChaosDone'
Assert-Equal $intLoaded.OinGloinFails 1 'Round-trip OinGloinFails'
Assert-Equal $intLoaded.BomburFails 1 'Round-trip BomburFails'

# 22. Battleboard visibility on scene load (zero-flicker guard)
Assert-False ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($false, $true, $false, $false)) 'Never hide vanilla battleboards while loading'
Assert-False ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($false, $false, $false, $true)) 'Never hide active vanilla battleboards'
Assert-True ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($true, $true, $false, $false)) 'Hide BattleBoard_Town during Chapter 1 load'
Assert-True ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($true, $true, $true, $true)) 'Hide BattleBoard_Town during Chapter 1 hotload'
Assert-True ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($true, $false, $false, $false)) 'Hide BattleBoard_Town in exterior phase'
Assert-True ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($true, $false, $true, $false)) 'Hide BattleBoard_Town when viewing exterior after entry'
Assert-False ([JimeMods.Chapter1Rules]::ShouldHideBattleboardOnSceneLoad($true, $false, $true, $true)) 'Keep BattleBoard_Town visible in Bag End interior view'

Write-Output 'Chapter 1 rules: PASS'
