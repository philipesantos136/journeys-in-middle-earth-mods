param(
    [string]$GamePath = ""
)

$ErrorActionPreference = "Stop"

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
if (Get-Process -Name "JiME" -ErrorAction SilentlyContinue) {
    Write-Host "ERRO: O jogo (JiME.exe) está em execução. Feche o jogo antes de restaurar o backup." -ForegroundColor Red
    exit 1
}

$backupsRoot = Join-Path $ResolvedGamePath "mod_backups"
if (-not (Test-Path $backupsRoot)) {
    Write-Host "Nenhum backup encontrado em $backupsRoot. Use a verificação de integridade da Steam se necessário." -ForegroundColor Yellow
    exit 1
}

$latestBackup = Get-ChildItem $backupsRoot -Directory | Sort-Object Name -Descending | Select-Object -First 1
if (-not $latestBackup) {
    Write-Host "Nenhum diretório de backup encontrado em $backupsRoot." -ForegroundColor Yellow
    exit 1
}

$jimeData = Join-Path $ResolvedGamePath "JiME_Data"
Write-Host "Restaurando backup: $($latestBackup.FullName)" -ForegroundColor Cyan

$map = @{
    "Assembly-CSharp.dll"  = (Join-Path $jimeData "Managed\Assembly-CSharp.dll")
    "sharedassets0.assets" = (Join-Path $jimeData "sharedassets0.assets")
    "resources.assets"     = (Join-Path $jimeData "resources.assets")
    "globalgamemanagers"   = (Join-Path $jimeData "globalgamemanagers")
}

foreach ($entry in $map.GetEnumerator()) {
    $src = Join-Path $latestBackup.FullName $entry.Key
    if (Test-Path $src) {
        Copy-Item $src $entry.Value -Force
        Write-Host "  Restaurado: $($entry.Key)" -ForegroundColor Green
    }
}

Write-Host "`nBackup restaurado com sucesso!" -ForegroundColor Green
Write-Host "Dica: você também pode restaurar os arquivos originais pela Steam em Propriedades -> Arquivos Instalados -> Verificar integridade dos arquivos." -ForegroundColor DarkGray
