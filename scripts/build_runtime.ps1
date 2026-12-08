<#
.SYNOPSIS
    Compila o plugin BepInEx do repositorio (src/JimeMods.csproj) em JimeMods.dll, sem
    instalar nada na pasta do jogo.

.DESCRIPTION
    Fluxo (ADR 001): preflight offline -> compila src/JimeMods.csproj referenciando as DLLs
    que JA existem (Managed do jogo + BepInEx\core, somente leitura) -> confere que a saida
    nao arrastou nenhuma DLL proprietaria -> publica apenas JimeMods.dll em -OutputPath.

    Assembly-CSharp nao e recompilada nem escrita; o jogo e a instalacao do BepInEx nunca sao
    alterados. Se o preflight ou a compilacao falhar, nada e publicado.

    Preflight offline: sem BepInEx\core (loader oficial) o build para antes de compilar, com
    uma mensagem acionavel. Use -Preflight para rodar so as validacoes.

    Base validada: BepInEx 5.4.23.2 x86 (BepInEx_win_x86_5.4.23.2.zip, 0Harmony 2.9.0) com o
    Managed do JiME (Unity 2022.3.62f2, netstandard 2.1). O pacote e so extraido; o build nao
    instala o loader no jogo.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build_runtime.ps1 `
        -GamePath "D:/SteamLibrary/steamapps/common/Journeys in Middle-earth" `
        -OutputPath "tmp/build"

.EXAMPLE
    # BepInEx extraido fora da Steam (nao instalado no jogo):
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build_runtime.ps1 `
        -GamePath "D:/SteamLibrary/steamapps/common/Journeys in Middle-earth" `
        -BepInExPath "D:/mods/BepInEx" -OutputPath "tmp/build"
#>
param(
    [string]$GamePath = "",
    [string]$OutputPath = "",
    [string]$BepInExPath = "",
    [string]$Configuration = "Release",
    [switch]$Preflight
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectPath = Join-Path $RepoRoot 'src/JimeMods.csproj'
$PluginFileName = 'JimeMods.dll'
$PluginSymbolFileName = 'JimeMods.pdb'

$ExitBadInput = 2
$ExitMissingDependency = 3
$ExitBuildFailed = 4

# Mensagem no console (stdout) e nao em stderr: quem chama este script do PowerShell 5.1 com
# $ErrorActionPreference='Stop' + '2>&1' recebe cada linha de stderr como erro terminante e
# nunca chega a ler o exit code. O sinal de falha aqui e o exit code; o texto explica o que
# instalar/onde apontar.
function Fail {
    param([string]$Message, [int]$Code = 1)
    Write-Host "erro: $Message" -ForegroundColor Red
    exit $Code
}

# Localiza a pasta Managed da instalacao (Unity a nomeia <exe>_Data; este jogo usa JiME_Data,
# mas o nome varia entre builds, entao procuramos o Managed real).
function Find-ManagedDir {
    param([string]$Root)
    if (!(Test-Path -LiteralPath $Root -PathType Container)) { return $null }
    $candidates = @()
    $direct = Join-Path $Root 'Managed'
    if (Test-Path -LiteralPath $direct -PathType Container) { $candidates += $direct }
    foreach ($dataDir in Get-ChildItem -LiteralPath $Root -Directory -Filter '*_Data') {
        $managed = Join-Path $dataDir.FullName 'Managed'
        if (Test-Path -LiteralPath $managed -PathType Container) { $candidates += $managed }
    }
    if ($candidates.Count -eq 0) { return $null }
    return $candidates[0]
}

# Pasta com BepInEx.dll e 0Harmony.dll. Aceita tanto a raiz do BepInEx quanto a subpasta core,
# e cai no padrao <jogo>\BepInEx\core quando -BepInExPath nao e informado.
function Find-BepInExCoreDir {
    param([string]$Explicit, [string]$GameRoot)
    $candidates = @()
    if ($Explicit) {
        $candidates += $Explicit
        $candidates += (Join-Path $Explicit 'core')
        $candidates += (Join-Path $Explicit 'BepInEx')
        $candidates += (Join-Path (Join-Path $Explicit 'BepInEx') 'core')
    }
    $candidates += (Join-Path (Join-Path $GameRoot 'BepInEx') 'core')
    foreach ($candidate in $candidates) {
        if (!(Test-Path -LiteralPath $candidate -PathType Container)) { continue }
        if ((Test-Path -LiteralPath (Join-Path $candidate 'BepInEx.dll') -PathType Leaf) -and
            (Test-Path -LiteralPath (Join-Path $candidate '0Harmony.dll') -PathType Leaf)) {
            return $candidate
        }
    }
    return $null
}

# Verdadeiro se $Child for $Parent ou estiver dentro dele.
function Test-PathInside {
    param([string]$Child, [string]$Parent)
    $trimChars = [char[]]@([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
    $childFull = [IO.Path]::GetFullPath($Child).TrimEnd($trimChars)
    $parentFull = [IO.Path]::GetFullPath($Parent).TrimEnd($trimChars)
    $comparison = [StringComparison]::OrdinalIgnoreCase
    if ($childFull.Equals($parentFull, $comparison)) { return $true }
    $prefix = $parentFull + [IO.Path]::DirectorySeparatorChar
    return $childFull.StartsWith($prefix, $comparison)
}

# Roda um executavel e devolve exit code + linhas de saida sem abortar o script.
# No PowerShell 5.1 cada linha de stderr vira ErrorRecord e, com ErrorActionPreference=Stop,
# viraria erro terminante antes de lermos $LASTEXITCODE; por isso a preferencia e relaxada
# apenas durante a chamada (o erro real e decidido pelo exit code do processo).
function Invoke-Native {
    param([string]$FilePath, [string[]]$Arguments)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & $FilePath @Arguments 2>&1
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previous
    }
    return @{ Code = $code; Lines = @($output | ForEach-Object { "$_" }) }
}

# --- Preflight (offline): entradas locais, nada de rede, nada escrito no jogo ---------------

if (!$GamePath) { Fail 'informe -GamePath com a pasta de instalacao do jogo (contem <exe>_Data\Managed)' $ExitBadInput }
if (!$OutputPath) { Fail 'informe -OutputPath com a pasta onde publicar JimeMods.dll' $ExitBadInput }
if (!(Test-Path -LiteralPath $ProjectPath -PathType Leaf)) {
    Fail "projeto do plugin ausente: '$ProjectPath'; o builder publica o plugin de src/, nao a Assembly-CSharp" $ExitBadInput
}

$GameFull = [IO.Path]::GetFullPath($GamePath)
$OutputFull = [IO.Path]::GetFullPath($OutputPath)

$ManagedDir = Find-ManagedDir -Root $GameFull
if (!$ManagedDir) {
    Fail "pasta Managed da instalacao nao encontrada em '$GameFull'\*_Data\Managed; confira -GamePath (o plugin referencia a Assembly-CSharp.dll instalada, so para compilar)" $ExitBadInput
}
$GameAssembly = Join-Path $ManagedDir 'Assembly-CSharp.dll'
if (!(Test-Path -LiteralPath $GameAssembly -PathType Leaf)) {
    Fail "Assembly-CSharp.dll ausente em '$ManagedDir'; o build so referencia a copia existente no jogo, nunca a recompila. Repare o jogo pela Steam" $ExitBadInput
}

$BepInExCore = Find-BepInExCoreDir -Explicit $BepInExPath -GameRoot $GameFull
if (!$BepInExCore) {
    $searched = "'$(Join-Path (Join-Path $GameFull 'BepInEx') 'core')'"
    if ($BepInExPath) { $searched = "'$BepInExPath', '$searched'" }
    Fail ("BepInEx ausente: procurei BepInEx.dll e 0Harmony.dll em $searched. " +
        "Baixe a release oficial BepInEx 5 x86 (BepInEx_win_x86_5.4.x.zip) e extraia FORA da " +
        "instalacao da Steam, depois informe -BepInExPath <pasta extraida> (ou extraia ao lado do " +
        "JiME.exe). Este build nao instala o loader no jogo; ele so compila o plugin.") $ExitMissingDependency
}

# Nunca publicar dentro do jogo nem dentro do BepInEx: isso seria instalar arquivos sem backup.
if (Test-PathInside -Child $OutputFull -Parent $GameFull) {
    Fail "-OutputPath '$OutputFull' esta dentro da instalacao do jogo; o build nao instala nada, use uma pasta separada (ex.: tmp/build)" $ExitBadInput
}
if ($BepInExPath -and (Test-PathInside -Child $OutputFull -Parent ([IO.Path]::GetFullPath($BepInExPath)))) {
    Fail "-OutputPath '$OutputFull' esta dentro de -BepInExPath; publique fora das pastas do loader" $ExitBadInput
}

$DotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if (!$DotnetCmd) { Fail 'dotnet nao encontrado no PATH; instale o .NET SDK 7 (ou mais novo) para compilar o plugin' $ExitBadInput }

Write-Host "Projeto: $ProjectPath"
Write-Host "Managed: $ManagedDir (somente leitura)"
Write-Host "BepInEx: $BepInExCore (somente leitura)"
Write-Host "Saida:   $OutputFull"

if ($Preflight) {
    Write-Host 'Preflight OK: entradas locais completas; nenhuma compilacao executada.'
    exit 0
}

# --- Build ---------------------------------------------------------------------------------

# bin/obj e a area de staging ficam num sandbox proprio dentro de tmp/ (convencao do projeto:
# temporarios so em tmp/, que e ignorado pelo git). Pasta unica por execucao para nao
# reutilizar artefatos antigos e para poder limpar sem tocar em outros temporarios.
$tmpRoot = Join-Path $RepoRoot 'tmp'
New-Item -ItemType Directory -Path $tmpRoot -Force | Out-Null
$sandbox = Join-Path $tmpRoot ('plugin-build-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $sandbox -Force | Out-Null
try {
    $staging = Join-Path $sandbox 'out'
    $objDir = Join-Path $sandbox 'obj/'
    $binDir = Join-Path $sandbox 'bin/'

    Write-Host '1/3 Compilando o plugin...'
    $buildArguments = @(
        'build', $ProjectPath, '-c', $Configuration, '-o', $staging, '--nologo', '-v:m',
        "-p:ManagedDir=$ManagedDir",
        "-p:BepInExCoreDir=$BepInExCore",
        "-p:BaseIntermediateOutputPath=$objDir",
        "-p:BaseOutputPath=$binDir"
    )
    $result = Invoke-Native -FilePath $DotnetCmd.Source -Arguments $buildArguments
    $result.Lines | Where-Object { $_ -match 'warning|error|aviso|erro' } | Select-Object -First 20 | ForEach-Object { Write-Host "    $_" }
    if ($result.Code -ne 0) {
        $tail = ($result.Lines | Select-Object -Last 25) -join [Environment]::NewLine
        Fail "compilacao falhou (exit $($result.Code)): $tail" $ExitBuildFailed
    }

    Write-Host '2/3 Conferindo a saida (nenhuma DLL do jogo/BepInEx pode ser copiada)...'
    $built = Join-Path $staging $PluginFileName
    if (!(Test-Path -LiteralPath $built -PathType Leaf)) {
        Fail "compilacao terminou sem gerar $PluginFileName em '$staging'" $ExitBuildFailed
    }
    $foreign = @(Get-ChildItem -LiteralPath $staging -Filter '*.dll' -File |
            Where-Object { $_.Name -ne $PluginFileName } |
            ForEach-Object { $_.Name })
    if ($foreign.Count -gt 0) {
        Fail ("a saida arrastou DLLs de terceiros ($($foreign -join ', ')); as referencias do jogo e " +
            "do BepInEx devem ser Private=false no src/JimeMods.csproj") $ExitBuildFailed
    }

    Write-Host '3/3 Publicando o plugin...'
    New-Item -ItemType Directory -Path $OutputFull -Force | Out-Null
    $final = Join-Path $OutputFull $PluginFileName
    Copy-Item -LiteralPath $built -Destination $final -Force
    # O .pdb ajuda a ler stack traces dos patches; e opcional, entao sua ausencia nao falha.
    $builtSymbols = Join-Path $staging $PluginSymbolFileName
    if (Test-Path -LiteralPath $builtSymbols -PathType Leaf) {
        Copy-Item -LiteralPath $builtSymbols -Destination (Join-Path $OutputFull $PluginSymbolFileName) -Force
    }
    $size = (Get-Item -LiteralPath $final).Length
    Write-Host "OK: $final ($size bytes)"
}
finally {
    # Limpa apenas o sandbox criado por este script.
    if ($sandbox -and (Test-Path -LiteralPath $sandbox)) {
        Remove-Item -LiteralPath $sandbox -Recurse -Force -ErrorAction SilentlyContinue
    }
}
