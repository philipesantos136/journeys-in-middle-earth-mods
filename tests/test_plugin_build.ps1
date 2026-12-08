$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$builder = Join-Path $root 'scripts/build_runtime.ps1'
$project = Join-Path $root 'src/JimeMods.csproj'
if (!(Test-Path -LiteralPath $project -PathType Leaf)) { throw 'Missing independent plugin project: src/JimeMods.csproj' }
[xml]$xml = Get-Content -LiteralPath $project -Raw
$assemblyNames = @($xml.SelectNodes('/Project/PropertyGroup/AssemblyName') | ForEach-Object { $_.InnerText })
if ($assemblyNames.Count -eq 0 -or @($assemblyNames | Where-Object { $_ -cne 'JimeMods' }).Count -gt 0) { throw 'Expected the project to produce JimeMods, not Assembly-CSharp' }
$tmp = Join-Path $root ('tmp/plugin-build-test-' + [Guid]::NewGuid())
try {
    $game = Join-Path $tmp 'fake game'
    $managed = Join-Path $game 'JiME_Data/Managed'
    $output = Join-Path $tmp 'out'
    New-Item -ItemType Directory -Path $managed -Force | Out-Null
    $original = Join-Path $managed 'Assembly-CSharp.dll'
    Set-Content -LiteralPath $original -Value 'synthetic sentinel' -Encoding ASCII
    $before = (Get-FileHash -LiteralPath $original).Hash
    $lines = & powershell -NoProfile -ExecutionPolicy Bypass -File $builder -GamePath $game -OutputPath $output 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -eq 0 -or ($lines -join ' ') -notmatch 'BepInEx') { throw "Expected actionable missing BepInEx error, got: $lines" }
    if ((Get-FileHash -LiteralPath $original).Hash -ne $before) { throw 'Plugin builder modified the game assembly' }
    if (@(Get-ChildItem -LiteralPath $tmp -Filter 'JimeMods.dll' -Recurse).Count) { throw 'Failed build published a plugin' }
    $invalidGame = Join-Path $tmp 'no managed'
    New-Item -ItemType Directory -Path $invalidGame | Out-Null
    $invalidOutput = Join-Path $tmp 'invalid output'
    $lines = & powershell -NoProfile -ExecutionPolicy Bypass -File $builder -GamePath $invalidGame -OutputPath $invalidOutput 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -eq 0 -or ($lines -join ' ') -notmatch 'Managed') { throw "Expected actionable missing Managed error, got: $lines" }
    if (Test-Path -LiteralPath $invalidOutput) { throw 'Invalid input created the output directory' }
    Write-Output 'Plugin build preflight: PASS (missing BepInEx and Managed; game assembly unchanged)'
} finally {
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
}
