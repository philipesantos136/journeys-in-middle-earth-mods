# Referência: Localização, Glifos Nativos e Fio Narrativo Oficial

## Objetivo
Documentar os glifos Unicode privados, chaves nativas reutilizáveis, convenções de texto PT-BR e o fluxo narrativo oficial de exploração e encontros extraídos de *Journeys in Middle-earth*, servindo de padrão para campanhas customizadas (ex.: Capítulo 1 `9901` em `src/Chapter1Localization.cs` e `src/Chapter1Controller.cs`).

## Arquivos e Pontos de Entrada
- `JiME_Data/StreamingAssets/bundles/manifest.dat` — Mapeia nomes lógicos (`localization/main/pt`, `localization/bonesofarnor/pt`, etc.) para os arquivos de bundle hash em disco.
- `JiME_Data/SavedGames/*/LogA.txt` — Logs de sessões oficiais com a sequência exata de chaves disparadas em partidas reais.
- `decompiled/FFG.JIME/Adventure.cs` — `CoroutineRevealSection` e `CoroutineExploreTile` (sequência oficial de revelação, sépia e exploração).
- `decompiled/FFG.JIME.Actions/ExploreTile.cs` — Montagem de `UI_EXPLORE_TILE_WITH_INTRO_FORMATTED` com `TileModel.DefaultExploreKeys` / `EncounterModel.TileExploreOverrideKey`.
- `src/Chapter1Localization.cs` e `src/Chapter1Controller.cs` — Implementação de referência no mod.
- `tests/test_chapter1_localization.ps1` — Guardrail automatizado contra regras amarelas, termos proibidos e ausência de glifos/chaves nativas.

## Tabela de Glifos Unicode Oficiais (`localization/main/pt` e `main/en`)
A fonte de UI do jogo mapeia os símbolos de atributos, dano, medo e ações em codepoints da área de uso privado (`U+F460` a `U+F47A`, além de `U+00A2`):

| Código | Chave Oficial | Significado (PT-BR / EN) |
| :--- | :--- | :--- |
| `\u00A2` | `GLYPH_JME01` | Ícone do jogo base |
| `\uF460` | `GLYPH_WISDOM` | Sabedoria / Wisdom |
| `\uF461` | `GLYPH_SPIRIT` | Espírito / Spirit |
| `\uF462` | `GLYPH_FOCUS` | Agilidade / Agility |
| `\uF463` | `GLYPH_MIGHT` | Vigor / Might |
| `\uF464` | `GLYPH_MOUNT` | Montaria / Mount |
| `\uF467` | `GLYPH_LORE` | Conhecimento / Lore |
| `\uF468` | `GLYPH_FEAR` | Medo / Fear |
| `\uF469` | `GLYPH_DAMAGE` | Dano / Damage |
| `\uF46A` | `GLYPH_REVEAL_CARD_DRAW` | Revelar carta / Reveal card |
| `\uF46B` | `GLYPH_SUCCESS` | Sucesso / Success |
| `\uF46C` | `GLYPH_PREPARED` | Preparada / Prepared |
| `\uF46D` | `GLYPH_SINGLE_HAND` | Uma mão / One-handed |
| `\uF46E` | `GLYPH_DOUBLE_HAND` | Duas mãos / Two-handed |
| `\uF46F` | `GLYPH_ARMOR` | Armadura / Armor |
| `\uF471` | `GLYPH_RANGED` | À distância / Ranged |
| `\uF472` | `GLYPH_WIT` | Esperteza / Wit (nunca traduzir como "Astúcia") |
| `\uF473` | `GLYPH_TRINKET` | Berloque / Trinket |
| `\uF474` | `GLYPH_FATE` | Destino / Fate |
| `\uF475` | `GLYPH_ACTION` | Ação / Interact |
| `\uF476` | `GLYPH_JME05` | Ícone de *Shadowed Paths* |
| `\uF477` | `GLYPH_CORRUPTION` | Corrupção / Corruption |
| `\uF479` | `GLYPH_WILD` | Curinga / Wild |
| `\uF47A` | `GLYPH_JME08` | Ícone de *Spreading War* |

Observação: **Inspiração** não possui glifo na tabela oficial; os textos oficiais escrevem `"Ganhe 1 inspiração."` / `"Descarte 1 inspiração."`.

## Padrões Oficiais de Formatação (PT-BR)
- Tags suportadas pelo `UILabel` (NGUI): `[i]...[/i]` para narrativa e `[b]...[/b]` para ênfases curtas (ex.: `examina 2`, títulos).
- Testes: `Teste \uF472; 2.` ou `Teste \uF460 ou \uF461; 2.` (nunca escrever o nome do atributo por extenso).
- Dano e medo: `Sofra 2 \uF468 virados para baixo; negado por \uF462.` e `Sofra 1 \uF469 virado para baixo.`
- Ações em botões: prefixar com `\uF475` (ex.: `"\uF475 Interagir"`, `"\uF475 Buscar"`, `"\uF475 Conversar"`).
- Efeitos curtos em frases diretas: `"Aumente o conhecimento em 1."`, `"Aumente a ameaça em 1."`, `"Reduza a ameaça em 2."`, `"Descarte esta ficha de busca/pessoa/ameaça."`.

## Chaves Nativas Reutilizáveis (`localization/main/pt`)
| Chave | Texto PT-BR | Uso |
| :--- | :--- | :--- |
| `UI_CONFIRM_EXPLORE` | `Explorar?` | Confirmação ao clicar em `tile.ExploreNode` |
| `UI_CONFIRM` / `UI_CANCEL` | `Confirmar` / `Cancelar` | Botões padrão de confirmação e fechamento livre |
| `UI_PASS` / `UI_FAIL` | `Passar` / `Falhar` | Resolução de testes |
| `UI_SEARCH` / `UI_INTERACT` | `\uF475 Buscar` / `\uF475 Interagir` | Ação de inspeção de tokens |
| `UI_SECTION_REVEAL_PLACE_TILE_FORMATTED` | `Coloque a peça {0} conforme indicado.` | Posicionamento de peça recém-revelada |
| `UI_PLACE_EXPLORE_TOKEN` | `Coloque uma ficha de exploração.` | Omitida intencionalmente nas missões customizadas (a ficha já surge animada sobre a peça em sépia) |
| `UI_PLACE_EXPLORE_TOKENS` | `Coloque fichas de exploração.` | Omitida intencionalmente nas missões customizadas (a ficha já surge animada sobre a peça em sépia) |
| `UI_EXPLORE_TILE_WITH_INTRO_FORMATTED` | `{0}\n\n{1}` | Texto ambiental + instrução de descarte ao explorar |
| `UI_DISCARD_EXPLORE_TOKEN` | `Descarte a ficha de exploração.` | Dificuldade Hard ou sem inspiração |
| `UI_DISCARD_EXPLORE_TOKEN_WITH_INSPIRATION` | `Descarte a ficha de exploração. Ganhe 1 inspiração.` | Dificuldades Normal / Aventura |
| `UI_JOURNEY_CONTINUES` | `Sua jornada continua...` | Encerramento opcional de `CoroutineExploreTile` |
| `PLACE_SEARCH` | `{0}\n\nColoque uma ficha de busca conforme indicado.` | Revelação de token de busca |
| `PLACE_PERSON` | `{0}\n\nColoque uma ficha de pessoa conforme indicado.` | Revelação de token de pessoa |
| `PLACE_THREAT` | `{0}\n\nColoque uma ficha de ameaça conforme indicado.` | Revelação de token de ameaça |
| `UI_AWARD_TITLE_CHOOSE_HERO` | `Você ganhou o título de [b]{0}[/b]!\n\n Selecione um herói para receber o título.` | Concessão de título oficial |

Terrenos oficiais (`TERRAIN_NODE_INFO_TABLES`, `TERRAIN_NODE_TABLE_TEST`, `TERRAIN_NODE_INFO_BARRELS`, `TERRAIN_NODE_BARRELS_TEST`, `TERRAIN_NODE_INFO_FIRE`, etc.) também estão disponíveis diretamente em `localization/main/pt`.

## Fio Narrativo Oficial de Exploração e Encontros
1. **Setup:** introdução curta em `[i]...[/i]` → posicionamento da peça inicial (`UI_SECTION_REVEAL_PLACE_TILE_FORMATTED`, já explorada e sem `ExploreNode`) → revelação das peças adjacentes em sépia com `ExploreNode` animado automaticamente (sem exibir o popup redundante `UI_PLACE_EXPLORE_TOKEN` / `UI_PLACE_EXPLORE_TOKENS` em missões customizadas) → destaque do espaço inicial dos heróis (`PoolLocationHighlights`, padrão `A1_M1_S1_INTRO_2`: `"Coloque os heróis conforme indicado. Cada herói [b]examina 2[/b]."`).
2. **Clique em `ExploreNode`:** exibe apenas `UI_CONFIRM_EXPLORE` (`"Explorar?"`) com `UI_CONFIRM` / `UI_CANCEL`. Nunca citar código da peça (`204A`) em gancho narrativo nem explicar como funciona adjacência.
3. **Exploração da peça:** retira sépia, toca `PlayRevealTile()` e exibe `UI_EXPLORE_TILE_WITH_INTRO_FORMATTED` combinando descrição ambiental (`TILE_*` / `CH1_TILE_DESC_*`) + `UI_DISCARD_EXPLORE_TOKEN_WITH_INSPIRATION` (ou `UI_DISCARD_EXPLORE_TOKEN` em Hard).
4. **Revelação de token na peça:** move câmera, revela o `GameNode` e exibe `PLACE_PERSON`, `PLACE_SEARCH` ou `PLACE_THREAT` com uma frase ambiental curta (`*_PLACE`).
5. **Encontros em 3 etapas:**
   - Inspeção livre (`*_INSPECT` apenas narrativo) com botão `\uF475 ...` e `UI_CANCEL`.
   - Teste (`*_TEST` com glifos Unicode) com botões `UI_PASS` / `UI_FAIL`.
   - Resolução (`*_PASS` / `*_FAIL`) com texto narrativo + efeito objetivo e descarte da ficha quando aplicável.
6. **HUD limpo:** em missões padrão, manter `UI_Game.ClearAdventureRules()` sem adicionar textos amarelos via `AddAdventureRule`, exibindo apenas o objetivo branco à esquerda (`LabelObjective`).

## Invariantes / Armadilhas Conhecidas
- Nunca repetir regras básicas do manual (`Rules Reference` / `Learn to Play`) nos popups (ex.: adjacência, "Ação de Exploração:", "Ação de Interação:", limite de cartas preparadas) nem citar identificadores como `RR #` ou `FAQ`.
- Em PT-BR, o atributo `Wit` (`\uF472`) traduz-se como **Esperteza** (não "Astúcia"), mas nos prompts deve-se exibir diretamente o glifo `\uF472`.
- Como `manifest.dat` guarda bundles `TextAsset` em CSV, use Python (`UnityPy` + `csv.reader`) em scripts read-only sob `tmp/` para consultar chaves oficiais sem modificar os arquivos do jogo:
  - Ler `JiME_Data/StreamingAssets/bundles/manifest.dat` (`bundleInfos`).
  - Localizar o `filename` correspondente a `localization/main/pt` (ou da campanha desejada, como `localization/bonesofarnor/pt`).
  - Carregar o bundle com `UnityPy.load`, extrair `TextAsset.m_Script` e ler pares `(chave, valor)` via `csv.reader`.

## Checklist para Novas Campanhas
- Declarar constantes para os glifos `\uF4xx` e evitar nomes escritos de atributos, dano ou medo.
- Reutilizar `UI_CONFIRM_EXPLORE`, `UI_EXPLORE_TILE_WITH_INTRO_FORMATTED`, `UI_DISCARD_EXPLORE_TOKEN*`, `UI_SPAWN_GROUP_FORMAT`, `PLACE_*`, `UI_PASS`/`UI_FAIL` e `UI_AWARD_TITLE_CHOOSE_HERO` (omitindo `UI_PLACE_EXPLORE_TOKEN(S)`, já que `tile.ExploreNode.Reveal(true, 0f)` anima a ficha diretamente no tabuleiro).
- Separar `*_PLACE`, `*_INSPECT`, `*_TEST`, `*_PASS` e `*_FAIL` seguindo o tom narrativo curto das campanhas oficiais.
- Manter `UI_Game.ClearAdventureRules()` vazio em missões normais.
- Criar teste automatizado em `tests/` (espelhando `tests/test_chapter1_localization.ps1`) validando chaves, glifos e ausência de texto proibido.
