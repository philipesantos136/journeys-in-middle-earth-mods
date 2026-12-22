$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$pluginSrc = Get-Content -Raw (Join-Path $repoRoot 'src\Plugin.cs')
$modalSrc = Get-Content -Raw (Join-Path $repoRoot 'src\ModsModal.cs')
$patchesSrc = Get-Content -Raw (Join-Path $repoRoot 'src\FeatureTogglePatches.cs')

function Assert-True($condition, $message) {
    if (-not $condition) {
        throw "ASSERT FAILED: $message"
    }
}

Assert-True ($pluginSrc -match 'ModsModal\.Register\(\)' -and $pluginSrc -match 'ModsModal\.Unregister\(\)') 'Plugin.cs must register and unregister ModsModal'
Assert-True ($pluginSrc -match 'MissionSelectorModal\.Register\(\)' -and $pluginSrc -match 'MissionSelectorModal\.Unregister\(\)') 'Plugin.cs must register and unregister MissionSelectorModal'

# Modal deve clonar a arte nativa de Panel_Options e Toggle_ShowZoomBar
Assert-True ($modalSrc -match 'UIOptionsPage') 'ModsModal.cs must clone from UIOptionsPage (Panel_Options)'
Assert-True ($modalSrc -match '"Options_BG"') 'ModsModal.cs must clone Options_BG frame'
Assert-True ($modalSrc -match '"z_Darkening"') 'ModsModal.cs must clone z_Darkening backdrop'
Assert-True ($modalSrc -match '"Label_Options"') 'ModsModal.cs must clone Label_Options title'
Assert-True ($modalSrc -match '"Toggle_ShowZoomBar"') 'ModsModal.cs must clone Toggle_ShowZoomBar native checkbox'
Assert-True ($modalSrc -match 'toggle\.onChange\s*=\s*new List<EventDelegate>\(\);') 'ModsModal.cs must isolate UIToggle.onChange list'
Assert-True ($modalSrc -match 'Toggle_Radagast' -and $modalSrc -match 'Toggle_SevenPlayers' -and $modalSrc -match 'Toggle_CustomCampaign' -and $modalSrc -match 'Toggle_MissionSelector') 'ModsModal.cs must expose Radagast, SevenPlayers, CustomCampaign and MissionSelector toggles'
Assert-True ($modalSrc -notmatch 'Hobbit') 'ModsModal.cs must not reference Hobbit campaign yet'

# FeatureTogglePatches: nunca mutar __result in-place e reinicializar quando Radagast mudar
Assert-True ($patchesSrc -match 'UserCollectionManager' -and $patchesSrc -match 'HeroSelectController') 'FeatureTogglePatches.cs must patch UserCollectionManager.GetHeroes and HeroSelectController.Initialize'
Assert-True ($patchesSrc -notmatch '__result\.RemoveAt') 'FeatureTogglePatches.cs must not mutate __result in-place'
Assert-True ($patchesSrc -match 'new List<HeroModel>') 'FeatureTogglePatches.cs must return a new filtered List<HeroModel>'
Assert-True ($patchesSrc -match '_initialized') 'FeatureTogglePatches.cs must reset HeroSelectController._initialized when Radagast toggle changes'
Assert-True ($patchesSrc -match 'DefaultPartyFrameWidth\s*=\s*474') 'FeatureTogglePatches.cs must restore original 474px party frame width when SevenPlayers is disabled'
Assert-True ($patchesSrc -match 'OnSelectionSlotSelected') 'FeatureTogglePatches.cs must enforce 5-player cap when SevenPlayers is disabled'
Assert-True ($patchesSrc -match 'GetCampaigns' -and $patchesSrc -match 'CampaignSelectController') 'FeatureTogglePatches.cs must patch UserCollectionManager.GetCampaigns and CampaignSelectController.Show'

Write-Output 'Mod menu & native modal: PASS'
