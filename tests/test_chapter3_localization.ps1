$ErrorActionPreference = 'Stop'

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$locPath = Join-Path $repoRoot 'src\Chapter3Localization.cs'
$ctrlPath = Join-Path $repoRoot 'src\Chapter3Controller.cs'
$patchesPath = Join-Path $repoRoot 'src\Chapter3Patches.cs'
$enginePath = Join-Path $repoRoot 'src\CustomMissionEngine.cs'
$rulesPath = Join-Path $repoRoot 'runtime\Chapter3Rules.cs'

foreach ($p in @($locPath, $ctrlPath, $patchesPath, $enginePath, $rulesPath)) {
    if (!(Test-Path $p)) { throw "Arquivo ausente: $p" }
}

$locRaw = Get-Content -Raw -Encoding UTF8 $locPath
$ctrlRaw = Get-Content -Raw -Encoding UTF8 $ctrlPath
$patchesRaw = Get-Content -Raw -Encoding UTF8 $patchesPath
$engineRaw = Get-Content -Raw -Encoding UTF8 $enginePath
$rulesRaw = Get-Content -Raw -Encoding UTF8 $rulesPath

function Strip-Comments([string]$text) {
    $noBlock = [regex]::Replace($text, '/\*[\s\S]*?\*/', '')
    return [regex]::Replace($noBlock, '(?m)//.*$', '')
}

$locCode = Strip-Comments $locRaw
$ctrlCode = Strip-Comments $ctrlRaw
$patchesCode = Strip-Comments $patchesRaw
$engineCode = Strip-Comments $engineRaw
$rulesCode = Strip-Comments $rulesRaw
$combinedCtrlCode = $ctrlCode + "`n" + $engineCode

$failures = New-Object System.Collections.Generic.List[string]
function Add-Failure([string]$msg) { $failures.Add($msg) }

# 1. Sem regras amarelas no HUD
if ($ctrlCode -match 'AddAdventureRule\s*\(') {
    Add-Failure 'Chapter3Controller.cs nao pode chamar AddAdventureRule('
}
if ($locCode -match 'CH3_RULE_') {
    Add-Failure 'Chapter3Localization.cs nao pode conter CH3_RULE_'
}

# 2. Sem boilerplate / citacoes de manual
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
        Add-Failure "Chapter3Localization.cs contem texto proibido: '$phrase'"
    }
}

# 3. Verificar glifos e ausencia de nomes escritos de atributos/dano/medo
$replaceMatches = [regex]::Matches($locCode, 'Localization\.ReplaceKey\s*\(\s*"(?<key>[^"]+)"\s*,\s*(?<expr>[\s\S]*?)\s*\)\s*;')
if ($replaceMatches.Count -eq 0) {
    Add-Failure 'Nenhuma chamada Localization.ReplaceKey encontrada em Chapter3Localization.cs'
}

$definedKeys = New-Object System.Collections.Generic.HashSet[string]
$forbiddenWordsPattern = '\b(Astúcia|Astucia|Sabedoria|Espírito|Agilidade|Vigor|Esperteza)\b|de medo|de dano'

foreach ($m in $replaceMatches) {
    $key = $m.Groups['key'].Value
    $expr = $m.Groups['expr'].Value
    [void]$definedKeys.Add($key)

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

if ($locCode -match '[\u4E00-\u9FFF]') {
    Add-Failure 'Chapter3Localization.cs contem caracteres CJK inesperados.'
}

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
        Add-Failure "Constante para glifo $($entry.Key) ($($entry.Value)) nao declarada em Chapter3Localization.cs"
        continue
    }
    $constName = $constMatch.Groups['name'].Value
    $useMatches = [regex]::Matches($locCode, '\b' + [regex]::Escape($constName) + '\b')
    if ($useMatches.Count -lt 2) {
        Add-Failure "Glifo $($entry.Key) ($constName = $($entry.Value)) declarado mas nao utilizado em Localization.ReplaceKey"
    }
}

# 4. Chaves nativas oficiais obrigatorias em Chapter3Controller.cs + CustomMissionEngine.cs
$requiredNativeKeys = @(
    'UI_CONFIRM_EXPLORE',
    'UI_CONFIRM',
    'UI_CANCEL',
    'UI_PASS',
    'UI_FAIL',
    'UI_SEARCH',
    'UI_SECTION_REVEAL_PLACE_TILE_FORMATTED',
    'UI_TERRAIN_NODES_REVEAL_FORMATTED',
    'UI_SPAWN_GROUP_FORMAT',
    'UI_EXPLORE_TILE_WITH_INTRO_FORMATTED',
    'UI_DISCARD_EXPLORE_TOKEN',
    'UI_DISCARD_EXPLORE_TOKEN_WITH_INSPIRATION',
    'PLACE_SEARCH',
    'PLACE_PERSON',
    'PLACE_THREAT',
    'UI_AWARD_TITLE_CHOOSE_HERO',
    'UI_AWARD_ITEM_FORMATTED'
)
foreach ($nk in $requiredNativeKeys) {
    if ($combinedCtrlCode -notmatch ('"' + [regex]::Escape($nk) + '"')) {
        Add-Failure "Chapter3Controller.cs/CustomMissionEngine.cs deve referenciar a chave nativa oficial '$nk'"
    }
}

foreach ($banned in @('UI_PLACE_EXPLORE_TOKEN', 'UI_PLACE_EXPLORE_TOKENS')) {
    if ($combinedCtrlCode -match ('"' + [regex]::Escape($banned) + '"')) {
        Add-Failure "Popup redundante '$banned' nao deve mais ser usado em Chapter3Controller.cs/CustomMissionEngine.cs"
    }
}

if ($ctrlCode -match 'ShowNumberedChoiceMessage\s*\(') {
    Add-Failure 'Chapter3Controller.cs nao pode usar ShowNumberedChoiceMessage'
}
if ($ctrlCode -match 'Circle_Hobbit') {
    Add-Failure 'Chapter3Controller.cs nao deve usar Circle_Hobbit para tokens do Cap. 3'
}

# 5. Integridade de chaves CH3_* usadas em Rules e Controller (exceto CH3_DYNAMIC_*)
$usedKeys = New-Object System.Collections.Generic.HashSet[string]
foreach ($code in @($rulesCode, $ctrlCode)) {
    $km = [regex]::Matches($code, '"(CH3_[A-Z0-9_]+)"')
    foreach ($m in $km) {
        $k = $m.Groups[1].Value
        if (!$k.StartsWith('CH3_DYNAMIC_') -and !$k.EndsWith('_')) {
            [void]$usedKeys.Add($k)
        }
    }
}

foreach ($uk in ($usedKeys | Sort-Object)) {
    if (!$definedKeys.Contains($uk)) {
        Add-Failure "Chave '$uk' usada em Rules/Controller nao existe em Chapter3Localization.cs"
    }
}

if ($failures.Count -gt 0) {
    Write-Output "Chapter 3 localization: FAIL ($($failures.Count) problemas)"
    foreach ($f in $failures) {
        Write-Output "  - $f"
    }
    exit 1
}

Write-Output "Chapter 3 localization: PASS ($($definedKeys.Count) chaves definidas, $($usedKeys.Count) chaves verificadas)"
