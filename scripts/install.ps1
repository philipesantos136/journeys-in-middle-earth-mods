param(
    [string]$GamePath = ""
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot

function Find-JiMEPath {
    param([string]$ProvidedPath)
    if ($ProvidedPath -and (Test-Path (Join-Path $ProvidedPath "JiME.exe"))) {
        return (Resolve-Path $ProvidedPath).Path
    }
    $candidates = @(
        "D:\SteamLibrary\steamapps\common\Journeys in Middle-earth",
        "C:\Program Files (x86)\Steam\steamapps\common\Journeys in Middle-earth",
        "C:\Program Files\Steam\steamapps\common\Journeys in Middle-earth",
        "E:\SteamLibrary\steamapps\common\Journeys in Middle-earth"
    )
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "JiME.exe")) {
            return $c
        }
    }
    throw "Pasta do jogo não encontrada. Informe o caminho via -GamePath `"C:\...\Journeys in Middle-earth`"."
}

$ResolvedGamePath = Find-JiMEPath -ProvidedPath $GamePath
Write-Host "Jogo encontrado em: $ResolvedGamePath" -ForegroundColor Cyan

# Verifica se o jogo está aberto
if (Get-Process -Name "JiME" -ErrorAction SilentlyContinue) {
    Write-Host "ERRO: O jogo (JiME.exe) está em execução. Feche o jogo antes de instalar os mods." -ForegroundColor Red
    exit 1
}

# Verifica dependências Python
$pythonCmd = Get-Command python -ErrorAction SilentlyContinue
if (-not $pythonCmd) {
    Write-Host "ERRO: Python 3 não encontrado no PATH." -ForegroundColor Red
    exit 1
}

# Cria backup com timestamp antes de modificar qualquer arquivo
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backupDir = Join-Path $ResolvedGamePath "mod_backups\$timestamp"
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

$jimeData = Join-Path $ResolvedGamePath "JiME_Data"
$filesToBackup = @(
    @{ Src = (Join-Path $jimeData "Managed\Assembly-CSharp.dll"); Dst = (Join-Path $backupDir "Assembly-CSharp.dll") },
    @{ Src = (Join-Path $jimeData "sharedassets0.assets"); Dst = (Join-Path $backupDir "sharedassets0.assets") },
    @{ Src = (Join-Path $jimeData "resources.assets"); Dst = (Join-Path $backupDir "resources.assets") },
    @{ Src = (Join-Path $jimeData "globalgamemanagers"); Dst = (Join-Path $backupDir "globalgamemanagers") }
)

Write-Host "Criando backup dos arquivos originais em: $backupDir" -ForegroundColor Yellow
foreach ($item in $filesToBackup) {
    if (Test-Path $item.Src) {
        Copy-Item $item.Src $item.Dst -Force
    }
}

# Copia assets do mod (Radagast)
$srcAssets = Join-Path $RepoRoot "assets\characters\radagast"
$dstAssets = Join-Path $ResolvedGamePath "Radagast_Assets"
if (Test-Path $srcAssets) {
    Write-Host "Copiando assets do mod para $dstAssets..." -ForegroundColor Cyan
    Copy-Item $srcAssets $dstAssets -Recurse -Force
}

# Executa injeção de Radagast (models, texturas e ResourceManager)
$injectScript = Join-Path $PSScriptRoot "reinject_radagast.py"
Write-Host "Executando injeção de Radagast..." -ForegroundColor Cyan
& python $injectScript --game-path $ResolvedGamePath --assets-dir $dstAssets --no-restore-backup
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERRO na injeção de Radagast. Você pode restaurar o backup com .\scripts\uninstall.ps1" -ForegroundColor Red
    exit $LASTEXITCODE
}

# Compila e instala plugin BepInEx (JimeMods.dll) se o BepInEx estiver instalado no jogo
$bepInExCore = Join-Path $ResolvedGamePath "BepInEx\core\BepInEx.dll"
$buildScript = Join-Path $PSScriptRoot "build_runtime.ps1"
if ((Test-Path $bepInExCore) -and (Test-Path $buildScript)) {
    Write-Host "Compilando e instalando plugin BepInEx (JimeMods.dll)..." -ForegroundColor Cyan
    $buildOut = Join-Path $RepoRoot "tmp\build"
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -GamePath $ResolvedGamePath -OutputPath $buildOut
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ERRO ao compilar JimeMods.dll." -ForegroundColor Red
        exit $LASTEXITCODE
    }
    $compiledPlugin = Join-Path $buildOut "JimeMods.dll"
    if (Test-Path $compiledPlugin) {
        $pluginsDir = Join-Path $ResolvedGamePath "BepInEx\plugins"
        New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
        Copy-Item $compiledPlugin (Join-Path $pluginsDir "JimeMods.dll") -Force
        Write-Host "Plugin instalado em $pluginsDir\JimeMods.dll" -ForegroundColor Green
    }
}
else {
    Write-Host "BepInEx não detectado em $ResolvedGamePath\BepInEx\core; pulando instalação de JimeMods.dll." -ForegroundColor Yellow
}

Write-Host "`nInstalação concluída com sucesso!" -ForegroundColor Green
Write-Host "Backup salvo em: $backupDir" -ForegroundColor DarkGray
