$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$pluginSrc = Get-Content -Raw (Join-Path $repoRoot 'src\Plugin.cs')
$modalSrc = Get-Content -Raw (Join-Path $repoRoot 'src\ModsModal.cs')
$patchesSrc = Get-Content -Raw (Join-Path $repoRoot 'src\FeatureTogglePatches.cs')

if ($pluginSrc -notmatch 'ModsModal\.Register\(\)' -or $pluginSrc -notmatch 'ModsModal\.Unregister\(\)') {
    throw 'Plugin.cs must register and unregister ModsModal.'
}
if ($modalSrc -notmatch 'Toggle_Radagast' -or $modalSrc -notmatch 'Toggle_SevenPlayers') {
    throw 'ModsModal.cs must expose Radagast and SevenPlayers toggles.'
}
if ($modalSrc -match 'Hobbit') {
    throw 'ModsModal.cs must not reference Hobbit campaign yet.'
}
if ($patchesSrc -notmatch 'UserCollectionManager' -or $patchesSrc -notmatch 'HeroSelectController') {
    throw 'FeatureTogglePatches.cs must patch UserCollectionManager.GetHeroes and HeroSelectController.Initialize.'
}

Write-Output 'Mod menu & feature toggle patches: PASS'
