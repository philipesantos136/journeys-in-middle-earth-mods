$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$builder = Join-Path $root 'scripts/build_runtime.ps1'
$patcher = Join-Path $root 'scripts/patch_runtime.py'
foreach ($script in @($builder, $patcher)) {
    if (!(Test-Path -LiteralPath $script -PathType Leaf)) { throw "T2: esperado script em $script; ausente" }
}
$game = $env:JIME_GAME_PATH
if (!$game) { $game = 'D:/SteamLibrary/steamapps/common/Journeys in Middle-earth' }
$source = Join-Path $game 'decompiled'
if (!(Test-Path (Join-Path $source 'Assembly-CSharp.csproj'))) { throw "T2: base modificada ausente em $source; configure JIME_GAME_PATH" }
$managedDirs = @(Get-ChildItem -LiteralPath $game -Directory -Filter '*_Data' | ForEach-Object {
    $candidate = Join-Path $_.FullName 'Managed'
    if (Test-Path -LiteralPath $candidate -PathType Container) { $candidate }
})
if ($managedDirs.Count -ne 1) { throw "T2: esperado exatamente um *_Data/Managed em $game; encontrados $($managedDirs.Count). Confira JIME_GAME_PATH" }
$managed = $managedDirs[0]
function Manifest($dir) {
    @(Get-ChildItem -LiteralPath $dir -Recurse -Force -File | Sort-Object FullName | ForEach-Object {
        '{0} {1}' -f $_.FullName.Substring($dir.Length), (Get-FileHash -LiteralPath $_.FullName).Hash
    }) -join "`n"
}
function Invoke-Builder($gamePath, $sourcePath, $outputPath) {
    $ErrorActionPreference = 'Continue'
    $log = & powershell -NoProfile -ExecutionPolicy Bypass -File $builder -GamePath $gamePath -SourcePath $sourcePath -OutputPath $outputPath 2>&1
    @{ Code = $LASTEXITCODE; Text = ($log | Out-String) }
}
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('jime T2 ' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $tmp | Out-Null
try {
    $sandbox = Join-Path $tmp 'game copy'
    $data = Join-Path $sandbox 'Journeys in Middle-earth_Data'
    New-Item -ItemType Directory -Path $data | Out-Null
    $src = Join-Path $sandbox 'decompiled'
    Copy-Item -LiteralPath $source -Destination $src -Recurse
    Copy-Item -LiteralPath $managed -Destination $data -Recurse
    $libs = Join-Path $data 'Managed'
    $beforeSource = Manifest $src
    $beforeLibs = Manifest $libs
    $overlay = Join-Path $tmp 'overlay copy'
    Copy-Item -LiteralPath $src -Destination $overlay -Recurse
    & python $patcher --source-dir $overlay
    if ($LASTEXITCODE -ne 0) { throw "T2 overlay: esperado exit 0, obtido $LASTEXITCODE" }
    $expected = (Get-FileHash -LiteralPath (Join-Path $root 'runtime/ModPreferences.cs')).Hash
    $matching = @(Get-ChildItem -LiteralPath $overlay -Recurse -File -Filter 'ModPreferences.cs' | Where-Object { (Get-FileHash -LiteralPath $_.FullName).Hash -eq $expected })
    if (!$matching.Count) { throw 'T2 overlay: nenhuma copia identica de ModPreferences.cs' }
    $out = Join-Path $tmp 'build output'
    $r = Invoke-Builder $sandbox $src $out
    $dll = Join-Path $out 'Assembly-CSharp.dll'
    if ($r.Code -ne 0 -or !(Test-Path -LiteralPath $dll -PathType Leaf)) { throw "T2 build: esperados exit 0 e $dll; exit $($r.Code): $($r.Text)" }
    if ([Reflection.AssemblyName]::GetAssemblyName($dll).Name -ne 'Assembly-CSharp') { throw 'T2 build: nome do assembly nao corresponde a Assembly-CSharp' }
    $badOut = Join-Path $tmp 'invalid output'
    $missing = Join-Path $tmp 'absent source'
    $r = Invoke-Builder $sandbox $missing $badOut
    if ($r.Code -eq 0 -or $r.Text -notmatch 'source|fonte|decompiled|csproj' -or (Test-Path (Join-Path $badOut 'Assembly-CSharp.dll'))) { throw "T2 fonte ausente: esperados erro acionavel e nenhuma DLL; exit $($r.Code): $($r.Text)" }
    $badGame = New-Item -ItemType Directory -Path (Join-Path $tmp 'no managed')
    $badOut = Join-Path $tmp 'invalid managed output'
    $r = Invoke-Builder $badGame.FullName $src $badOut
    if ($r.Code -eq 0 -or $r.Text -notmatch 'Managed' -or (Test-Path (Join-Path $badOut 'Assembly-CSharp.dll'))) { throw "T2 Managed ausente: esperados erro sobre Managed e nenhuma DLL; exit $($r.Code): $($r.Text)" }
    if ((Manifest $src) -cne $beforeSource) { throw 'T2: manifesto da fonte mudou' }
    if ((Manifest $libs) -cne $beforeLibs) { throw 'T2: manifesto de Managed mudou' }
    Write-Host 'PASS T2: overlay, rebuild isolado, entradas ausentes e manifestos intactos'
} finally {
    Remove-Item -LiteralPath $tmp -Recurse -Force
}
