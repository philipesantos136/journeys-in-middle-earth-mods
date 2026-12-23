# Guia de Roteiro e Mecânicas de Campanha — *Uma Jornada Inesperada*

## Objetivo
Documentar o roteiro previsto dos Capítulos 1 a 5 da campanha customizada (`CampaignId = 99`), garantindo identidade mecânica distinta por capítulo e padrões reutilizáveis compatíveis com `2–7` jogadores e com o acervo completo de expansões (`JME01`, `JME05`, `JME08` e pacotes de miniaturas).

## Roteiro dos Capítulos (1–5)

| Cap. | ID | Título | Status | Mecânica assinatura |
| :--- | :--- | :--- | :--- | :--- |
| 1 | `9901` | *Uma Festa Inesperada* | Implementado | **Mapa híbrido** (exterior do Condado multi-frente -> interior de Bolsão em duplo Battleboard sem combate). |
| 2 | `9902` | *Assado de Carneiro* | Implementado | **Captura para área isolada** (*Pego no Saco dos Trolls* no marco de Ameaça `35%`, revelando a Toca subterrânea `212B` isolada na névoa com reconexão pelo grafo `HexCube` até a Clareira `311B`). |
| 3 | `9903` | *Passagem Alta / Gigantes de Pedra* | Implementado | **Terreno colapsável** (`SelectCollapsibleSectionId` BFS anti-softlock + `HideTile` nativo `SetVisibility(false, true)`) no marco de Ameaça `35%` ou falha nos Gigantes, com 16 inimigos oficiais e arco conectado via `UnlockedChainEncounterIds`. |
| 4 | `9904` | *Enigmas no Escuro / Cidade dos Goblins* | Planejado | **Ilhas paralelas simultâneas** (`1–2` heróis caem na fenda e despertam no lago subterrâneo isolado de Gollum para o duelo de enigmas/Anel, enquanto o grupo principal enfrenta a Cidade dos Goblins e o Grão-Goblin; reconexão na saída leste). |
| 5 | `9905` | *Da Frigideira para o Fogo* | Planejado | **Cerco de fogo e resgate aéreo** (floresta incendiada por Azog/Wargs e remoção/reposicionamento de heróis pelas Águias até o Carrock). |

### Resumo por Capítulo
- **Cap. 1 (`9901`):** `6–11` peças rurais do Condado (`2–7` jogadores), 2 frentes (`2–4p`) ou 3 frentes (`5–7p`), carroça opcional (`29_Sly Tongue`), entrada imediata na Porta Verde, interior com tarefas dinâmicas, Thorin, Canção e decisão do Contrato. Herança gravada em `UnlockedChainEncounterIds` (`990101..990104`).
- **Cap. 2 (`9902`):** `11–16` peças `JME01 + JME05 + JME08` em 3 frentes equilibradas (topologia híbrida com pareamento de rio `314A <-> 401A` e transição de caverna `311B -> 212B`), 14 inimigos distintos, Tom/Bert (`6_Hill Troll`) e William (`31_Cave Troll`), via furtiva/Aurora ou combate direto, recompensa `8_Gondolin Dagger` e títulos `15`/`20`. No marco de Ameaça 1 (`35%`), caso a Toca ainda não esteja revelada e os trolls não tenham sido resolvidos, `1` herói (`2–3p`) ou `2` heróis distintos (`4–7p`) são capturados e despertam na Toca (`212B`/`206A`) com o encontro `TokenAbductedSack` (`10233`), enxergando a Clareira diante da caverna (`311B`) em sépia logo adiante.
- **Cap. 3 (`9903`):** `11–16` peças de montanha `JME01 + JME05 + JME08` em topologia híbrida (pareamento `209A <-> 311A`/`403A` e transição `214B <-> 213B`), 16 inimigos distintos (incluindo `30_Nameless Thing` e `51_Fell Beast`), títulos `2_Stone Talker` (*Mestre das Pedras*) e `11_Gale Rock` (*Venta-Rocha*), relíquia `77_Legendarium of Thror` (fallback `64_Old Map`), evento de abertura com seleção de herói e duas rotas de vitória no Ato 3 (selar a rachadura ou derrotar o *Capataz da Fenda*). No marco de Ameaça `35%` (ou falha nos Gigantes), uma peça não crítica desmorona preservando a conectividade `Start -> ShelterMouth -> GoblinCrack`. Herança gravada em `UnlockedChainEncounterIds` (`990301..990305`).
- **Cap. 4 (`9904`):** versão expandida da mecânica de áreas isoladas — o grupo opera em duas frentes desconectadas desde a metade da missão (Gollum vs. Grão-Goblin) até convergir na encosta leste.
- **Cap. 5 (`9905`):** confronto contra batedores de Azog sob propagação de `Terrain_Fire`, concluindo a primeira parte da campanha com o resgate das Águias até o Carrock.

## Títulos Temáticos por Capítulo (ver `docs/reference/lore-and-progression.md`)
Regras de unicidade global, preparo imediato, `IsTitleEarned` e `ownedOnly: true` seguem `docs/reference/lore-and-progression.md`. Distribuição planejada (`0–2` títulos possíveis por capítulo):
- **Cap. 1 (`9901`):** `29_Sly Tongue` (*Espertalhão*) na missão opcional da carroça.
- **Cap. 2 (`9902`):** `15_Coney Foot` (*Pé-de-Coelho*) na via furtiva da bolsa + `20_Luckwearer` (*Detentor da Sorte*) no ouro opcional da toca (opcional futuro: `27_Dawn-bringer` / *Arauto da Aurora* para vitória pela Aurora).
- **Cap. 3 (`9903`):** `2_Stone Talker` (*Fala-Pedras*) ou `11_Gale Rock` (*Rocha da Ventania*) / `12_Stormcrow` (*Corvo-Tempestade*).
- **Cap. 4 (`9904`):** `5_Word Wielder` (*Mestre das Palavras*) ou `6_Clue Finder` (*Caça-Pistas*) no duelo com Gollum + `4_Dwarf Friend` (*Amigo-Anão*) na fuga com os anões.
- **Cap. 5 (`9905`):** `19_Guest of Eagles` (*Convidado das Águias*) no resgate no Carrock + `18_Flame Bearer` (*Portador da Chama*) no cerco de fogo.

## Padrões Técnicos Reutilizáveis
- **Área isolada / rapto (padrão `17_The Barrow-Downs`):** a seção remota já nasce posicionada nas coordenadas corretas de `HexCube` do mapa principal. Quando o evento dispara, ela é revelada **já explorada** (`SetVisibility(true, true)`, `SetSepiaTone(false, false)`, `MapTileManager.Instance.PerformCloudReveal`, `HideNativeExploreNode`, `UpdateExteriorGlobalBounds`) e destacada com `PoolLocationHighlights`, enquanto as peças intermediárias permanecem ocultas sob nuvens. Ao explorar os vizinhos em sépia, as duas ilhas se reconectam sem segundo mapa.
- **Remoção física de peça em jogo (padrão `100A`):** instruir evacuar todas as miniaturas para um espaço explorado adjacente, ocultar `Tile`/`Section` (`SetVisibility(false, true)`) e recalcular `ConnectedSpaces` / bounds.
- **Topologia multi-frente híbrida e continuidade visual:** reutilizar `runtime/MapTopologyRules.cs` e `src/CustomMissionEngine.cs` (`TryAttachCompactRootToStart`, `TryPickAndAttachBestBranchTile`, `TryAttachCompactClusterTile`, `CanEdgesMatchVisually`, `IsWaterwayCorridorBlocked`) para `2–3` frentes equilibradas em formato híbrido de mesa (clusters regionais compactos + 1 frente semi-isolada por ponte/rio/ruínas + no máximo 1 ligação cruzada, evitando tanto o "Y" alongado quanto o anel "O" fechado), continuidade estrita de rios, margens e entradas de caverna, posicionamento de tokens/terrenos sem sobreposição (`ComputeNonOverlappingPosition`) e dicas BFS ligadas à arte das peças em sépia.
- **Inimigos e marcos de Ameaça oficiais:** anunciar reforços com `PickExploredSpawnSpace` + `CoroutineAnnounceAndPlaceEnemyGroup` (`UI_SPAWN_GROUP_FORMAT` e destaque dourado no espaço explorado, capturando `originSpace` antes de `DestroyChapterNode`) e registrar marcos de Ameaça via `RegisterCustomThreatEvent` para dispararem imediatamente na Fase da Sombra (antes do Reagrupamento).

## Arquivos e Pontos de Entrada
- `runtime/MapTopologyRules.cs` — cálculo de frentes, distribuição equilibrada, pontuação de clusterização compacta e frases de marcos visuais.
- `src/CustomMissionEngine.cs` — motor compartilhado de bounds, câmera, clusterização compacta, tokens sem sobreposição, revelações animadas (sem popup redundante `UI_PLACE_EXPLORE_TOKEN(S)`), spawn oficial de inimigos e `ThreatEvent`s customizados.
- `tests/test_custom_mission_engine.ps1` — guardrail automatizado varrendo todos os `Chapter*Controller.cs` e `Chapter*Patches.cs` (atuais e futuros).
- `runtime/Chapter1Rules.cs`, `src/Chapter1Controller.cs`, `src/Chapter1Patches.cs`, `src/Chapter1Localization.cs` — Capítulo 1 (`9901`).
- `runtime/Chapter2Rules.cs`, `src/Chapter2Controller.cs`, `src/Chapter2Patches.cs`, `src/Chapter2Localization.cs` — Capítulo 2 (`9902`).
- `runtime/Chapter3Rules.cs`, `src/Chapter3Controller.cs`, `src/Chapter3Patches.cs`, `src/Chapter3Localization.cs` — Capítulo 3 (`9903`).
- `src/MissionLauncherPatches.cs` e `src/MissionSelectorModal.cs` — lançamento direto de debug (slot `-1`, pulando prólogo), `Adventure.GetFSM`, `GameController.CoroutinePerformThreatEvent` e correção de `Adventure.Model` / `PlayMakerFSM`.
- `docs/reference/map-tiles.md`, `docs/reference/lore-and-progression.md`, `docs/reference/seven-players-scaling.md` — referências de peças, `Lore` e escalonamento `2–7p`.

## Invariantes e Armadilhas Conhecidas
- **Remoção narrativa de herói:** nunca marcar `HeroStatus.Defeated` em eventos de captura ou realocação; usar instruções de retirada/reposicionamento e nomes reais via `GameData.Instance.Players[idx].Model.NameKey`.
- **Fallback em marcos:** se a peça isolada já estiver revelada quando o marco disparar, acionar um evento alternativo (ex.: spawn de `Warg Rider` no Cap. 2) para evitar duplicidade ou travamento.
- **Preservação de `CurrentPlan`:** `ResetAndPersistState()` nunca deve limpar `CurrentPlan` após `MapBuilder.CreateMap`; sempre ressincronizar IDs de seções especiais e criar tokens faltantes sob demanda.
- **Calibração de `Lore`:** encontros extras (`3–7p`) e eventos de captura de marco devem conceder `0 Lore` para manter o núcleo em `6–9 Lore` por capítulo.
- **Persistência:** gravar flags de evento em `SerializedGame.CurrentAdventureRules` com prefixo exclusivo (`9902_*`) e recriar nós pendentes em `RecreateFromSaveState()`.

## Checklist para Novo Capítulo
1. Abrir issue no GitHub e definir a mecânica assinatura sem repetir o capítulo anterior.
2. Curar peças de `JME01 + JME05 + JME08` (sem colisão A/B) com fallback `JME01` e inimigos variados em `runtime/ChapterNRules.cs` (C# 5 puro).
3. Usar `MapTopologyRules` + `CustomMissionEngine` (`TryAttachCompactRootToStart`, `TryAttachCompactClusterTile`, `ComputeNonOverlappingPosition`, `CoroutineReveal*`, `CoroutineAnnounceAndPlaceEnemyGroup` e `RegisterCustomThreatEvent`) para `2–3` frentes compactas intertravadas, tokens sem sobreposição, spawn oficial de inimigos e marcos imediatos na Fase da Sombra.
4. Criar `ChapterNLocalization.cs` com glifos nativos (`\uF460`–`\uF47A`), zero regras amarelas (`AddAdventureRule`), sem popup `UI_PLACE_EXPLORE_TOKEN(S)`, e testes de localização/regras em `tests/`.
5. Selecionar `0–2` títulos temáticos (`1–33`, `ownedOnly: true`, sem duplicidade global), seguindo `docs/reference/lore-and-progression.md`.
6. Conectar herança em `UnlockedChainEncounterIds`, registrar no `MissionSelector` / `Chapter1Controller.EnsureCustomAdventuresRegisteredInCollection()`, compilar com `scripts/build_runtime.ps1` e validar a suíte completa (incluindo `tests/test_custom_mission_engine.ps1`).
