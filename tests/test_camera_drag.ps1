$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesSource = Join-Path $repoRoot 'runtime\CameraDragRules.cs'
if (!(Test-Path $rulesSource)) { throw "Missing $rulesSource" }

Add-Type -TypeDefinition (Get-Content -Raw -Encoding UTF8 $rulesSource) -WarningAction SilentlyContinue

function Assert-Near([double]$actual, [double]$expected, [double]$eps, [string]$label) {
    if ([Math]::Abs($actual - $expected) -gt $eps) {
        throw "ASSERT FAILED ($label): expected ~$expected (+/- $eps); got $actual"
    }
}

function Assert-True($condition, [string]$message) {
    if (-not $condition) {
        throw "ASSERT FAILED: $message"
    }
}

$ref = [JimeMods.CameraDragRules]::ReferenceFrameDelta

# 1. Arraste por mouse/toque independente de FPS (sempre passo de 60 FPS)
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($false, 1.0 / 30.0)) $ref 0.0001 'Mouse drag at 30 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($false, 1.0 / 60.0)) $ref 0.0001 'Mouse drag at 60 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($false, 1.0 / 120.0)) $ref 0.0001 'Mouse drag at 120 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($false, 1.0 / 500.0)) $ref 0.0001 'Mouse drag at 500 FPS'

# 2. Teclado (WASD) preserva dt real e bloqueia negativo
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($true, 0.0167)) 0.0167 0.0001 'Keyboard pan 60 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($true, 0.0083)) 0.0083 0.0001 'Keyboard pan 120 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($true, 0.002)) 0.002 0.0001 'Keyboard pan 500 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeDragStep($true, -0.01)) 0.0 0.0001 'Keyboard pan clamps negative dt'

# 3. Escala de inercia (LateUpdate) proporcional a RealTime.deltaTime * 60
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(1.0 / 60.0)) 1.0 0.001 'Momentum scale 60 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(1.0 / 120.0)) 0.5 0.001 'Momentum scale 120 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(1.0 / 500.0)) 0.12 0.001 'Momentum scale 500 FPS'
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(0.0)) 0.05 0.0001 'Momentum scale clamps zero dt'
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(0.0001)) 0.05 0.0001 'Momentum scale clamps tiny dt'
Assert-Near ([JimeMods.CameraDragRules]::ComputeMomentumStepScale(0.25)) 2.0 0.0001 'Momentum scale clamps huge hitch'

# 4. Guardrails estaticos em CameraDragPatches.cs, CustomMissionEngine.cs e JimeMods.csproj
$patchesSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\CameraDragPatches.cs')
$engineSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\CustomMissionEngine.cs')
$csprojSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $repoRoot 'src\JimeMods.csproj')

Assert-True ($patchesSrc -match 'typeof\(UIDraggableCameraNew\),\s*"Drag"') 'CameraDragPatches.cs must patch UIDraggableCameraNew.Drag'
Assert-True ($patchesSrc -match 'typeof\(UIDraggableCameraNew\),\s*"LateUpdate"') 'CameraDragPatches.cs must patch UIDraggableCameraNew.LateUpdate'
Assert-True ($patchesSrc -match 'if\s*\(\s*___mPanKeyDown\s*\)') 'CameraDragPatches.cs must preserve original keyboard pan when ___mPanKeyDown is true'
Assert-True ($patchesSrc -match 'CameraDragRules\.ComputeDragStep') 'CameraDragPatches.cs must use CameraDragRules.ComputeDragStep'
Assert-True ($patchesSrc -match 'CameraDragRules\.ComputeMomentumStepScale') 'CameraDragPatches.cs must use CameraDragRules.ComputeMomentumStepScale'

$boundsMatch = [regex]::Match($engineSrc, 'public static void UpdateVisibleMapBounds\([\s\S]*?\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
Assert-True $boundsMatch.Success 'CustomMissionEngine.UpdateVisibleMapBounds found'
$boundsBody = $boundsMatch.Groups['body'].Value
Assert-True ($boundsBody -match 'SetGlobalBounds\s*\(\s*MapTileManager\.CalculateBounds\s*\(\s*allTiles\s*\)\s*\)') 'UpdateVisibleMapBounds must pass allTiles to SetGlobalBounds'
Assert-True ($boundsBody -match 'SetVisibleBounds\s*\(\s*MapTileManager\.CalculateBounds\s*\(\s*visibleTiles\s*\)\s*\)') 'UpdateVisibleMapBounds must pass visibleTiles to SetVisibleBounds'

Assert-True ($csprojSrc -match 'CameraDragRules\.cs') 'JimeMods.csproj must include CameraDragRules.cs'

Write-Output 'Camera drag rules & guardrails: PASS'
