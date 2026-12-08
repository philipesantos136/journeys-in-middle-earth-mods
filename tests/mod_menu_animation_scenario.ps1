# Dot-source inside the existing button fixture, after reopening and before callback checks.
function Assert-AnimationPhase {
    param([string]$Phase, [double[]]$ExpectedX)
    for ($i = 0; $i -lt $ExpectedX.Count; $i++) {
        Assert-Fixture "$Phase original $i X" $ExpectedX[$i] $nativeObjects[$i].transform.localPosition.x
    }
}

$savedPositions = @($nativeObjects[0].transform.localPosition, $nativeObjects[1].transform.localPosition)
try {
$initialX = @(-360, -350)
$finalX = @(-320, -80)
for ($i = 0; $i -lt 2; $i++) {
    $nativeObjects[$i].transform.localPosition = New-Vector3 -X $initialX[$i] -Y 100 -Z 0
}
$controllerGo.SetActive($false)
$controllerGo.SetActive($true)
Invoke-Show
Step-Frame
Assert-AnimationPhase 'entry' $initialX

for ($i = 0; $i -lt 2; $i++) {
    $nativeObjects[$i].transform.localPosition = New-Vector3 -X $finalX[$i] -Y 100 -Z 0
}
Step-Frame
Assert-AnimationPhase 'rest' $finalX
$modsAtRest = @(Get-ClickableButtons 'Mods')
Assert-Fixture 'rest Mods count' 1 $modsAtRest.Count
if ($modsAtRest.Count -eq 1) {
    $nativeMax = ($nativeObjects | ForEach-Object { Get-FlatX $_.transform } | Measure-Object -Maximum).Maximum
    $actualX = Get-FlatX $modsAtRest[0].transform
    Assert-Fixture "rest Mods X=$actualX must exceed original maximum X=$nativeMax" $true ($actualX -gt $nativeMax)
}
} finally {
    for ($i = 0; $i -lt 2; $i++) {
        $nativeObjects[$i].transform.localPosition = $savedPositions[$i]
    }
    Step-Frame
}
