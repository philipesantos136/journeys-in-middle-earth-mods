$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesSource = Join-Path $repoRoot 'runtime\MissionSelectorRules.cs'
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

# 1. Constantes
Assert-Equal ([JimeMods.MissionSelectorRules]::MinHeroes) 2 'MinHeroes'
Assert-Equal ([JimeMods.MissionSelectorRules]::MaxHeroesWithoutMod) 5 'MaxHeroesWithoutMod'
Assert-Equal ([JimeMods.MissionSelectorRules]::MaxHeroesWithMod) 7 'MaxHeroesWithMod'
Assert-Equal ([JimeMods.MissionSelectorRules]::DebugSaveSlotIndex) -1 'DebugSaveSlotIndex'
Assert-Equal ([JimeMods.MissionSelectorRules]::PreferredCampaignId) 99 'PreferredCampaignId'
Assert-Equal ([JimeMods.MissionSelectorRules]::PreferredCustomAdventureId) 9903 'PreferredCustomAdventureId'

# 2. ClampHeroCount
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(0, $false)) 2 'Clamp low without mod'
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(1, $true)) 2 'Clamp 1 with mod'
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(4, $false)) 4 'Clamp mid without mod'
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(6, $false)) 5 'Clamp 6 without mod'
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(6, $true)) 6 'Clamp 6 with mod'
Assert-Equal ([JimeMods.MissionSelectorRules]::ClampHeroCount(9, $true)) 7 'Clamp high with mod'

# 3. WrapIndex
Assert-Equal ([JimeMods.MissionSelectorRules]::WrapIndex(0, -1, 4)) 3 'Wrap negative'
Assert-Equal ([JimeMods.MissionSelectorRules]::WrapIndex(3, 1, 4)) 0 'Wrap positive'
Assert-Equal ([JimeMods.MissionSelectorRules]::WrapIndex(1, 1, 4)) 2 'Wrap middle'
Assert-Equal ([JimeMods.MissionSelectorRules]::WrapIndex(2, -5, 4)) 1 'Wrap large negative'
Assert-Equal ([JimeMods.MissionSelectorRules]::WrapIndex(3, 1, 0)) 0 'Wrap empty'

# 4. FindPreferredCampaignIndex
$campaignIds = [int[]]@(1, 2, 99, 3)
Assert-Equal ([JimeMods.MissionSelectorRules]::FindPreferredCampaignIndex($campaignIds, 99)) 2 'Find preferred campaign 99'
Assert-Equal ([JimeMods.MissionSelectorRules]::FindPreferredCampaignIndex($campaignIds, 77)) 0 'Fallback campaign 0'
Assert-Equal ([JimeMods.MissionSelectorRules]::FindPreferredCampaignIndex([int[]]@(), 99)) 0 'Empty campaigns'

# 5. FindInitialMissionIndex
$customAdvs = [int[]]@(9901, 9902, 9903)
Assert-Equal ([JimeMods.MissionSelectorRules]::FindInitialMissionIndex(99, $customAdvs)) 2 'Campaign 99 prefers 9903'
Assert-Equal ([JimeMods.MissionSelectorRules]::FindInitialMissionIndex(99, [int[]]@(9901))) 0 'Campaign 99 without 9903 falls back to 0'
Assert-Equal ([JimeMods.MissionSelectorRules]::FindInitialMissionIndex(1, $customAdvs)) 0 'Other campaign starts at 0'
Assert-Equal ([JimeMods.MissionSelectorRules]::FindInitialMissionIndex(99, [int[]]@())) 0 'Empty adventures'

# 6. GetPriorCompletedAdventureIds
$prior0 = [JimeMods.MissionSelectorRules]::GetPriorCompletedAdventureIds($customAdvs, 0)
Assert-Equal $prior0.Length 0 'Prior for index 0'
$prior1 = [JimeMods.MissionSelectorRules]::GetPriorCompletedAdventureIds($customAdvs, 1)
Assert-Equal ($prior1 -join ',') '9901' 'Prior for index 1'
$prior2 = [JimeMods.MissionSelectorRules]::GetPriorCompletedAdventureIds($customAdvs, 2)
Assert-Equal ($prior2 -join ',') '9901,9902' 'Prior for index 2'
$priorOver = [JimeMods.MissionSelectorRules]::GetPriorCompletedAdventureIds($customAdvs, 99)
Assert-Equal ($priorOver -join ',') '9901,9902,9903' 'Prior clamped to length'

# 7. BuildMissionTitleLine
Assert-Equal ([JimeMods.MissionSelectorRules]::BuildMissionTitleLine(2, 'Assado de Carneiro', 9902)) 'Cap. 2: Assado de Carneiro (#9902)' 'Mission title line'
Assert-Equal ([JimeMods.MissionSelectorRules]::BuildMissionTitleLine(1, '', 9901)) 'Cap. 1: Missão 9901 (#9901)' 'Mission title fallback'

# 8. IsCustomManagedAdventureId
Assert-True ([JimeMods.MissionSelectorRules]::IsCustomManagedAdventureId(9901)) '9901 is custom managed'
Assert-True ([JimeMods.MissionSelectorRules]::IsCustomManagedAdventureId(9902)) '9902 is custom managed'
Assert-True ([JimeMods.MissionSelectorRules]::IsCustomManagedAdventureId(9903)) '9903 is custom managed'
Assert-True (-not [JimeMods.MissionSelectorRules]::IsCustomManagedAdventureId(101)) '101 is not custom managed'

# 9. Guardrails estaticos nos arquivos de runtime
$modsMenuSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\ModsMenu.cs')
$modalSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\MissionSelectorModal.cs')
$patchesSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\MissionLauncherPatches.cs')

Assert-True ($modsMenuSrc -match '"JimeMods_MissionsButton"') 'ModsMenu.cs must define JimeMods_MissionsButton'
Assert-True ($modsMenuSrc -match '"Missões"') 'ModsMenu.cs must label button Missões'
Assert-True ($modsMenuSrc -match 'ButtonsVisibility' -and $modsMenuSrc -match 'SlidingInAnimation') 'ModsMenu.cs must keep ButtonsVisibility and SlidingInAnimation sync'
Assert-True ($modsMenuSrc -match 'Feature\.MissionSelector') 'ModsMenu.cs must check Feature.MissionSelector'

Assert-True ($modalSrc -match 'UIOptionsPage') 'MissionSelectorModal.cs must clone UIOptionsPage'
Assert-True ($modalSrc -match 'SaveLoadUtility\.kEditorSaveIndex') 'MissionSelectorModal.cs must use SaveLoadUtility.kEditorSaveIndex'
Assert-True ($modalSrc -notmatch 'GetFirstFreeSlotIndex') 'MissionSelectorModal.cs must never allocate real save slot'
Assert-True ($modalSrc -match 'TitlescreenToGame') 'MissionSelectorModal.cs must launch via TitlescreenToGame'

Assert-True ($patchesSrc -match 'typeof\(Adventure\),\s*"Awake"') 'MissionLauncherPatches.cs must patch Adventure.Awake'
Assert-True ($patchesSrc -match 'typeof\(Adventure\),\s*"BeginAdventure"') 'MissionLauncherPatches.cs must patch Adventure.BeginAdventure'
Assert-True ($patchesSrc -match 'typeof\(Adventure\),\s*"GetFSM"') 'MissionLauncherPatches.cs must patch Adventure.GetFSM'
Assert-True ($patchesSrc -match 'typeof\(GameController\),\s*"CoroutinePerformThreatEvent"') 'MissionLauncherPatches.cs must patch GameController.CoroutinePerformThreatEvent'
Assert-True ($patchesSrc -match 'instance\.Timers\s*=\s*new\s+PlayMakerFSM\[0\]') 'MissionLauncherPatches.cs must clear donor instance.Timers'
Assert-True ($patchesSrc -match 'PlayMakerFSM') 'MissionLauncherPatches.cs must disable PlayMakerFSM on custom prefabs'
Assert-True ($patchesSrc -match 'CoroutineTweenCutscene') 'MissionLauncherPatches.cs must skip prologue cutscene when launching debug mission'

foreach ($pFile in @('Chapter1Patches.cs', 'Chapter2Patches.cs')) {
    $pSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot "src\$pFile")
    $evMatch = [regex]::Match($pSrc, 'public static class AdventureProcessEventPatch\s*\{(?<body>[\s\S]*?)\r?\n        \}')
    Assert-True $evMatch.Success "$pFile AdventureProcessEventPatch found"
    Assert-True ($evMatch.Groups['body'].Value -match 'EmptyCoroutine\(\)') "$pFile AdventureProcessEventPatch must return EmptyCoroutine() for unhandled events"
}

Write-Output 'Mission selector rules & guardrails: PASS'
