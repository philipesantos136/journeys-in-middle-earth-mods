$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$modsMenuSrc = Get-Content -Raw (Join-Path $repoRoot 'src\ModsMenu.cs')
$pluginSrc = Get-Content -Raw (Join-Path $repoRoot 'src\Plugin.cs')
$csprojSrc = Get-Content -Raw (Join-Path $repoRoot 'src\JimeMods.csproj')

function Assert-True($condition, $message) {
    if (-not $condition) {
        throw "ASSERT FAILED: $message"
    }
}

# 1. Plugin.cs: prevencao de crash no shutdown do Unity
Assert-True ($pluginSrc -match 'OnApplicationQuit') 'Plugin.cs must track OnApplicationQuit'
Assert-True ($pluginSrc -match 'if\s*\(\s*!isQuitting\s*\)\s*\{\s*harmony\.UnpatchSelf\(\);') 'Plugin.cs must guard harmony.UnpatchSelf() with !isQuitting'

# 2. ModsMenu.cs: clone de botao nativo alinhado a direita sem alterar o botao original
Assert-True ($modsMenuSrc -match '\[HarmonyPatch\(typeof\(StartUpMenuController\),\s*"Show"\)\]') 'ModsMenu.cs must patch StartUpMenuController.Show'
Assert-True ($modsMenuSrc -match 'UnityEngine\.Object\.Instantiate\(templateGo,\s*titleMenuTransform,\s*false\)') 'ModsMenu.cs must instantiate a clone of native menu button'
Assert-True ($modsMenuSrc -match 'Destroy\(sliding\)') 'ModsMenu.cs must destroy SlidingElement on the clone'
Assert-True ($modsMenuSrc -match 'Destroy\(localizers\[i\]\)') 'ModsMenu.cs must strip UILocalize from the clone'
Assert-True ($modsMenuSrc -match 'Sprite_DLC_Available') 'ModsMenu.cs must remove Sprite_DLC_Available if cloned'
Assert-True ($modsMenuSrc -match 'uiButton\.onClick\s*=\s*new List<EventDelegate>\(\);') 'ModsMenu.cs must isolate UIButton.onClick with a new List<EventDelegate>()'
Assert-True ($modsMenuSrc -match 'Mathf\.Abs\(') 'ModsMenu.cs must mirror menu X coordinate to the right edge'
Assert-True ($modsMenuSrc -match 'ModsButtonVisibilitySync') 'ModsMenu.cs must sync visibility with native anchor button'

# 3. JimeMods.csproj: referencia UnityEngine.PhysicsModule sem copiar DLLs proprietarias
Assert-True ($csprojSrc -match 'UnityEngine\.PhysicsModule') 'JimeMods.csproj must reference UnityEngine.PhysicsModule'

# 4. Compilacao real contra Managed + BepInEx se disponiveis
$gameDir = 'D:\SteamLibrary\steamapps\common\Journeys in Middle-earth'
$bepCore = Join-Path $gameDir 'BepInEx\core\BepInEx.dll'
$managed = Join-Path $gameDir 'JiME_Data\Managed\Assembly-CSharp.dll'
if ((Test-Path $bepCore) -and (Test-Path $managed)) {
    $outDir = Join-Path $repoRoot 'tmp\test_build_btn'
    if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repoRoot 'scripts\build_runtime.ps1') -GamePath $gameDir -OutputPath $outDir
    Assert-True ($LASTEXITCODE -eq 0) 'build_runtime.ps1 must succeed with 0 errors'
    Assert-True (Test-Path (Join-Path $outDir 'JimeMods.dll')) 'JimeMods.dll must be produced'
    Remove-Item $outDir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Output 'Mod button & shutdown guard: PASS'
