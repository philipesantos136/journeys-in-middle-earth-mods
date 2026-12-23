$ErrorActionPreference = 'Stop'

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$locPath = Join-Path $repoRoot 'src\Chapter1Localization.cs'
$ctrlPath = Join-Path $repoRoot 'src\Chapter1Controller.cs'
$patchesPath = Join-Path $repoRoot 'src\Chapter1Patches.cs'
$enginePath = Join-Path $repoRoot 'src\CustomMissionEngine.cs'
$pluginPath = Join-Path $repoRoot 'src\Plugin.cs'
$rulesPath = Join-Path $repoRoot 'runtime\Chapter1Rules.cs'

foreach ($p in @($locPath, $ctrlPath, $patchesPath, $enginePath, $pluginPath, $rulesPath)) {
    if (!(Test-Path $p)) { throw "Arquivo ausente: $p" }
}

$locRaw = Get-Content -Raw -Encoding UTF8 $locPath
$ctrlRaw = Get-Content -Raw -Encoding UTF8 $ctrlPath
$patchesRaw = Get-Content -Raw -Encoding UTF8 $patchesPath
$engineRaw = Get-Content -Raw -Encoding UTF8 $enginePath
$pluginRaw = Get-Content -Raw -Encoding UTF8 $pluginPath
$rulesRaw = Get-Content -Raw -Encoding UTF8 $rulesPath

# Remove comentarios de linha (//...) e de bloco (/*...*/) para inspecao de codigo/strings reais
function Strip-Comments([string]$text) {
    $noBlock = [regex]::Replace($text, '/\*[\s\S]*?\*/', '')
    return [regex]::Replace($noBlock, '(?m)//.*$', '')
}

$locCode = Strip-Comments $locRaw
$ctrlCode = Strip-Comments $ctrlRaw
$patchesCode = Strip-Comments $patchesRaw
$engineCode = Strip-Comments $engineRaw
$pluginCode = Strip-Comments $pluginRaw
$rulesCode = Strip-Comments $rulesRaw
$combinedCtrlCode = $ctrlCode + "`n" + $engineCode

$failures = New-Object System.Collections.Generic.List[string]

function Add-Failure([string]$msg) {
    $failures.Add($msg)
}

# 1. Sem regras amarelas no HUD
if ($ctrlCode -match 'AddAdventureRule\s*\(') {
    Add-Failure 'Chapter1Controller.cs nao pode chamar AddAdventureRule('
}
if ($locCode -match 'CH1_RULE_') {
    Add-Failure 'Chapter1Localization.cs nao pode conter CH1_RULE_'
}

# 2. Sem explicacao de regras basicas ou citacoes de manual
$forbiddenBoilerplate = @(
    'Ação de Exploração',
    'Ação de Interação',
    'mova um herói até um espaço adjacente',
    'Você observa o caminho adiante na peça',
    'RR #',
    'FAQ',
    'regra oficial',
    'errata oficial',
    'prepare a carta imediatamente',
    'limite de 4 preparadas'
)
foreach ($phrase in $forbiddenBoilerplate) {
    if ([regex]::IsMatch($locCode, [regex]::Escape($phrase), [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)) {
        Add-Failure "Chapter1Localization.cs contem texto proibido: '$phrase'"
    }
}

# 3. Extrair strings registradas em Localization.ReplaceKey(...) e verificar glifos/atributos proibidos
# Suporta concatenacao com '+' (ex.: "[i]...[/i] " + GlyphWit + "; 2.")
$replaceMatches = [regex]::Matches($locCode, 'Localization\.ReplaceKey\s*\(\s*"(?<key>[^"]+)"\s*,\s*(?<expr>[\s\S]*?)\s*\)\s*;')
if ($replaceMatches.Count -eq 0) {
    Add-Failure 'Nenhuma chamada Localization.ReplaceKey encontrada em Chapter1Localization.cs'
}

$definedKeys = New-Object System.Collections.Generic.HashSet[string]
$forbiddenWordsPattern = '\b(Astúcia|Astucia|Sabedoria|Espírito|Agilidade|Vigor|Esperteza)\b|de medo|de dano'

foreach ($m in $replaceMatches) {
    $key = $m.Groups['key'].Value
    $expr = $m.Groups['expr'].Value
    [void]$definedKeys.Add($key)

    # Verifica apenas literais de string dentro da expressao
    $strLiterals = [regex]::Matches($expr, '"((?:\\.|[^"\\])*)"')
    $combinedText = ''
    foreach ($sm in $strLiterals) {
        $combinedText += ' ' + $sm.Groups[1].Value
    }

    if ([regex]::IsMatch($combinedText, $forbiddenWordsPattern, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)) {
        $badMatch = [regex]::Match($combinedText, $forbiddenWordsPattern, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase).Value
        Add-Failure "Chave '$key' contem nome escrito proibido ('$badMatch'); use glifo Unicode nativo."
    }
}

# Glifos oficiais obrigatorios definidos e usados em Chapter1Localization.cs
$requiredGlyphs = [ordered]@{
    'Wisdom (Sabedoria)'  = '\uF460'
    'Spirit (Espírito)'   = '\uF461'
    'Agility (Agilidade)' = '\uF462'
    'Might (Vigor)'       = '\uF463'
    'Wit (Esperteza)'     = '\uF472'
    'Fear (Medo)'         = '\uF468'
    'Damage (Dano)'       = '\uF469'
    'Success (Sucesso)'   = '\uF46B'
    'Action (Ação)'       = '\uF475'
}

foreach ($entry in $requiredGlyphs.GetEnumerator()) {
    $escaped = [regex]::Escape($entry.Value)
    $constMatch = [regex]::Match($locCode, 'const\s+string\s+(?<name>\w+)\s*=\s*"' + $escaped + '"', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if (!$constMatch.Success) {
        Add-Failure "Constante para glifo $($entry.Key) ($($entry.Value)) nao declarada em Chapter1Localization.cs"
        continue
    }
    $constName = $constMatch.Groups['name'].Value
    $useMatches = [regex]::Matches($locCode, '\b' + [regex]::Escape($constName) + '\b')
    if ($useMatches.Count -lt 2) {
        Add-Failure "Glifo $($entry.Key) ($constName = $($entry.Value)) declarado mas nao utilizado em Localization.ReplaceKey"
    }
}

# 4. Chaves nativas oficiais obrigatorias em Chapter1Controller.cs + CustomMissionEngine.cs
$requiredNativeKeys = @(
    'UI_CONFIRM_EXPLORE',
    'UI_CONFIRM',
    'UI_CANCEL',
    'UI_PASS',
    'UI_FAIL',
    'UI_SEARCH',
    'UI_SECTION_REVEAL_PLACE_TILE_FORMATTED',
    'UI_TERRAIN_NODES_REVEAL_FORMATTED',
    'UI_EXPLORE_TILE_WITH_INTRO_FORMATTED',
    'UI_DISCARD_EXPLORE_TOKEN',
    'UI_DISCARD_EXPLORE_TOKEN_WITH_INSPIRATION',
    'PLACE_SEARCH',
    'PLACE_PERSON',
    'PLACE_THREAT',
    'UI_AWARD_TITLE_CHOOSE_HERO'
)

foreach ($nk in $requiredNativeKeys) {
    if ($combinedCtrlCode -notmatch ('"' + [regex]::Escape($nk) + '"')) {
        Add-Failure "Chapter1Controller.cs/CustomMissionEngine.cs deve referenciar a chave nativa oficial '$nk'"
    }
}

foreach ($banned in @('UI_PLACE_EXPLORE_TOKEN', 'UI_PLACE_EXPLORE_TOKENS')) {
    if ($combinedCtrlCode -match ('"' + [regex]::Escape($banned) + '"')) {
        Add-Failure "Popup redundante '$banned' nao deve mais ser usado em Chapter1Controller.cs/CustomMissionEngine.cs"
    }
}

# 4.1. Verificacoes estruturais em Chapter1Controller.cs (2 tabuleiros, anchors NGUI, multi-escolha, 2-7 jogadores)
if ($ctrlCode -notmatch 'SetAnchor\s*\(\s*\(Transform\)\s*null\s*\)') {
    Add-Failure 'Chapter1Controller.cs deve limpar anchors NGUI com SetAnchor((Transform)null) ao clonar Button_SwitchView'
}
if ($ctrlCode -notmatch 'ShowMultipleChoiceMessage\s*\(') {
    Add-Failure 'Chapter1Controller.cs deve usar ShowMultipleChoiceMessage para encontros com multiplas escolhas'
}
if ($ctrlCode -match 'ShowNumberedChoiceMessage\s*\(') {
    Add-Failure 'Chapter1Controller.cs nao pode usar ShowNumberedChoiceMessage (trunca em 5 botoes para 6-7 jogadores)'
}
if ($ctrlCode -notmatch 'GetRequiredInteriorTaskCount\s*\(') {
    Add-Failure 'Chapter1Controller.cs deve usar GetRequiredInteriorTaskCount para escalonar Bolsao entre 2-7 jogadores'
}
$townBoardCount = ([regex]::Matches($ctrlCode, 'new\s+BattleboardSettings\s*\{[^}]*BattleboardSkins\.Town')).Count
if ($townBoardCount -lt 2) {
    Add-Failure "Chapter1Controller.cs deve configurar 2 tabuleiros BattleboardSkins.Town para Bolsao (encontrados: $townBoardCount)"
}

# 4.2. Verificacoes anti-flicker de carregamento do BattleBoard_Town
if ($ctrlCode -notmatch 'SceneManager\.sceneLoaded\s*\+=' -or $ctrlCode -notmatch 'SceneManager\.sceneLoaded\s*-=') {
    Add-Failure 'Chapter1Controller.cs deve inscrever e desinscrever SceneManager.sceneLoaded para ocultar BattleBoard_Town antes do primeiro frame'
}
if ($ctrlCode -notmatch 'ShouldHideBattleboardOnSceneLoad\s*\(') {
    Add-Failure 'Chapter1Controller.cs deve chamar Chapter1Rules.ShouldHideBattleboardOnSceneLoad('
}
$startScenarioMatch = [regex]::Match($ctrlCode, 'CoroutineStartScenario\s*\(\s*\)\s*\{(?<body>[\s\S]*?)\r?\n        \}')
if ($startScenarioMatch.Success -and $startScenarioMatch.Groups['body'].Value -match 'LoadSceneAsync') {
    Add-Failure 'CoroutineStartScenario nao deve chamar LoadSceneAsync para BattleBoard_Town (evita flicker no inicio)'
}
if ($patchesCode -notmatch 'InitializeBattleboardEnvironment') {
    Add-Failure 'Chapter1Patches.cs deve interceptar LevelLoader.InitializeBattleboardEnvironment'
}
if ($pluginCode -notmatch 'Chapter1Controller\.RegisterSceneHooks\s*\(\s*\)') {
    Add-Failure 'Plugin.cs deve chamar Chapter1Controller.RegisterSceneHooks()'
}
if ($pluginCode -notmatch 'Chapter1Controller\.UnregisterSceneHooks\s*\(\s*\)') {
    Add-Failure 'Plugin.cs deve chamar Chapter1Controller.UnregisterSceneHooks()'
}

# 5. Integridade de chaves CH1_* usadas em Rules e Controller (exceto CH1_DYNAMIC_*)
$usedKeys = New-Object System.Collections.Generic.HashSet[string]
foreach ($code in @($rulesCode, $ctrlCode)) {
    $km = [regex]::Matches($code, '"(CH1_[A-Z0-9_]+)"')
    foreach ($m in $km) {
        $k = $m.Groups[1].Value
        if (!$k.StartsWith('CH1_DYNAMIC_') -and !$k.EndsWith('_')) {
            [void]$usedKeys.Add($k)
        }
    }
}
[void]$usedKeys.Add('CH1_OBJ_INTERIOR_PROGRESS')

foreach ($uk in ($usedKeys | Sort-Object)) {
    if (!$definedKeys.Contains($uk)) {
        Add-Failure "Chave '$uk' usada em Rules/Controller nao existe em Chapter1Localization.cs"
    }
}

if ($failures.Count -gt 0) {
    Write-Output "Chapter 1 localization: FAIL ($($failures.Count) problemas)"
    foreach ($f in $failures) {
        Write-Output "  - $f"
    }
    exit 1
}

Write-Output "Chapter 1 localization: PASS ($($definedKeys.Count) chaves definidas, $($usedKeys.Count) chaves verificadas)"
