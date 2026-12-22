# Referência: Escalonamento para 7 Jogadores

## Objetivo
Documentar como os sistemas do jogo base escalam com `PlayerCount` e quais adaptações de código são necessárias para suportar partidas com 6 e 7 jogadores sem falhas de interface ou estouro de arrays.

## Arquivos e Pontos de Entrada
- `HeroSelectController.cs` — Seleção inicial de heróis (`MAX_PARTY_SIZE`, `PartyHeroes`, `AdjustSelectionBoxSize`).
- `StartingItemController.cs` — Equipamentos iniciais (`OverviewItems`, `HerosTable`, `ItemsTable`).
- `UIHeroMenuDialog.cs` e `UIRestScene.cs` — Menu de heróis e acampamento (`HeroIcons`, `HeroPortraits`, `HeroViews`, `Items_HeroInventory`).
- `MessageButtonController.cs` — Popups de escolha de jogador (`_buttonsPlayerChoice`, `ExpandButtonsPlayerChoice`, `InitializePlayerSelect`).
- `AddItemToInventory.cs` — Premiação de títulos (`CheckForAwardTitle`).
- `SaveSlot.cs` — Retratos nos slots de save (`HeroImages`).
- `GameData.cs` e `SerializedGame.cs` — Ativações por rodada (`DefaultStartingActivation`) e persistência (`SerializedHero[] HeroInfo`).
- `Adventure.cs`, `GameController.cs`, `MapBuilder.cs`, `SpawnEnemyGroupsFromSpawnPoints.cs`, `SetNamedEnemy.cs` — Ameaça, tamanho de mapa e spawns.

## Regras de Escalonamento do Motor Original
- **Ativações por rodada (`GameData.DefaultStartingActivation`):** `2` ativações para exatamente 2 jogadores; `1` ativação para 3 ou mais jogadores (inclui 6 e 7).
- **Mapas (`MapBuilder.CreateMap`):** $\text{ExtraSpaces} = (\text{PlayerCount} - 1) \times 2$ (para 7 jogadores, 12 espaços adicionais).
- **Ameaça (`GameController.CoroutineEndRound` / `Adventure`):** $+2 \times \text{PlayerCount}$ de ameaça base por rodada (14 pontos para 7 jogadores) + 1 por token de ameaça / bloco inexplorado.
- **Inimigos (`SpawnEnemyGroupsFromSpawnPoints`):**
  - Orçamento máximo: $5 \times \text{PlayerCount}$ (`EnemyPoints`, +1 por jogador/rodada no modo Hard).
  - Pesos de spawn e elites usam $\text{PlayerCount}^2$ ($49$ para 7 jogadores); tamanho de grupo usa $(\text{PlayerCount} + 3)$ limitado a `MaxUnitCount`; máximo de Elites ativos é $6 - \text{Banners reservados}$.
  - Chefes (`SetNamedEnemy`): $\text{ExtraHealth} \times \text{PlayerCount}$.
- **XP, Papéis, Títulos e Saves:** `AwardXP`, `UIRestScene` (unicidade de papéis/skills) e `SerializedGame.HeroInfo` já iteram dinamicamente sobre `PlayerCount`. *(Com 6–7 jogadores, recomenda-se ter expansões ativas para não faltar papéis disponíveis.)*

## Adaptações de UI e Invariantes
Os prefabs originais do Unity possuem arrays serializados com tamanho fixo **5** (ou **15** para inventário $5 \times 3$ slots). A solução adotada é **expandir e clonar os GameObjects em runtime** via C#:

1. **Clonagem dinâmica:**
   - `HeroSelectController`: expande `PartyHeroes` para 7 slots e alarga `Party/Sprite_BG` (`spacingX * 2f`).
   - `StartingItemController`: expande `OverviewItems` para 7, clona os containers de itens em `ItemsTable` reatribuindo `WidgetItems`/`ItemSelections`, e aplica escala proporcional (`5.0f / total_herois`) antes do `UITable.Reposition()`.
   - `UIHeroMenuDialog` e `UIRestScene`: expandem `HeroIcons`, `HeroPortraits`, `HeroViews` para 7 e `Items_HeroInventory` de 15 para 21 slots ($7 \times 3$).
   - `AddItemToInventory.CheckForAwardTitle()`: aloca `new Texture[PlayerCount]` em vez de `new Texture[5]`.
2. **Cláusulas de guarda defensivas (Armadilha Crítica):**
   - Prefabs genéricos como `MessagePopup` são reutilizados em diálogos simples (Sim/Não) com `_buttonsPlayerChoice.Length == 0`.
   - **Regra obrigatória:** todo método de expansão dinâmica (`ExpandButtonsPlayerChoice`, `StartingItemController`, `SaveSlot`, `UIHeroMenuDialog`, `UIRestScene`) deve validar `array == null || array.Length == 0 || array.Length >= limite` antes de acessar `array[length - 1]`, evitando `IndexOutOfRangeException` silenciosa que trava máquinas PlayMaker FSM.

## Pontos Ainda Não Dinâmicos / Limitações Conhecidas (Auditoria 7 Jogadores)
1. **Expansões centrais de 7 jogadores ainda residem no `Assembly-CSharp.dll` patcheado (não em Harmony):** `src/FeatureTogglePatches.cs` apenas oculta/bloqueia os slots 6 e 7 quando `SevenPlayers` está desligado. Os métodos `HeroSelectController.ExpandPartySlots` (`MAX_PARTY_SIZE = 7`), `StartingItemController.ExpandOverviewSlots`, `UIHeroMenuDialog.Expand*`, `UIRestScene.Expand*`, `SaveSlot.ExpandHeroImages`, `MessageButtonController.ExpandButtonsPlayerChoice`, `DisplayMessagePlayerChoice.s_playerTextures = new Texture[7]` e `AddItemToInventory.CheckForAwardTitle` ainda vivem apenas na DLL modificada; uma verificação de integridade da Steam remove o suporte a 6–7 jogadores mesmo com `JimeMods.dll` instalado.
2. **Escala visual dinâmica ausente em 4 de 5 telas:** apenas `StartingItemController` reduz o tamanho com `scaleFactor = 5f / activeHeroesCount`. `MessageButtonController.ExpandButtonsPlayerChoice`, `UIHeroMenuDialog`, `UIRestScene` (`HeroGrid.transform.localScale = Vector3.one`) e `SaveSlot.ExpandHeroImages` clonam os botões/retratos em escala `1:1`, sem ajuste automático de largura ou escala para 6–7 heróis.
3. **`MessageButtonController.InitializeNumberedChoice` limitado a 5 botões:** `_linkedButtons` possui tamanho fixo `5` (`ButtonMultipleChoice0..4`) sem método de expansão. Qualquer chamada `ShowNumberedChoiceMessage` com mais de 5 opções (ex.: `0..5` para 6 jogadores ou `0..6` para 7 jogadores) descarta silenciosamente as opções excedentes.
4. **Ameaça fixa em aventuras oficiais sem escalonamento:** em `AdventureModel.GetThreatLimit(numPlayers)`, missões com `ThreatLimitScaledPerPlayer == false` retornam um `ThreatLimit` fixo, mesmo com `GameController.CoroutineEndRound` somando `+2 * PlayerCount` (`+12`/`+14` por rodada para 6–7 jogadores), acelerando derrotas por ameaça.
5. **Teto fixo de grupos inimigos ativos (`Adventure.cs`):** `_uniqueNormalEnemyIds` tem 6 IDs (`1,4,5,8,10,11`) e `_uniqueEliteIds` tem 6 IDs (`0,2,3,6,7,9`, `MaxNumberOfElitesInPlay = 6 - reserved`), embora `SpawnRandomEnemyGroups` escale pesos por `PlayerCount^2` (`49` em 7 jogadores).
6. **Exaustão de tiles no `MapBuilder` em 6–7 jogadores:** `ExtraSpaces = (PlayerCount - 1) * 2` adiciona `10` (6p) ou `12` (7p) espaços extras, o que pode esgotar `StandardTiles` se apenas o Core Set (`JME01`) estiver habilitado.
7. **Limites fixos `7` / `21` e oferta do Core Set:** todos os métodos `Expand*` usam limite hardcoded `7` (e `21` slots de inventário $7 \times 3$). Além disso, o Core Set possui apenas 6 heróis e 6 papéis, exigindo ao menos uma expansão (ou herói customizado como Radagast) para 7 jogadores.

## Escalonamento Dinâmico no Capítulo 1 (`9901`)
- `runtime/Chapter1Rules.cs` impõe `MinPlayers = 2` e `MaxPlayers = 7` via `ClampPlayerCount` (removendo suposições impossíveis de 1 jogador).
- **Exterior:** `CalculateExteriorTileCount(p) = 4 + ClampPlayerCount(p)` (`2p=6` até `7p=11` peças curadas do Condado), com `11` a `21` fichas temáticas únicas (`3` a `6` Ameaças) e persistência dos encontros extras em `ResolvedExtraTokenMask` (`9901_EXTRA_MASK_*`).
- **Ameaça:** `GetThreatLimit(p) = 14 + 12 * ClampPlayerCount(p)` (`2p=38` até `7p=98`).
- **Interior de Bolsão:** `GetRequiredInteriorTaskCount(p)` escala em `3` (`2–3p`), `4` (`4–5p`, adiciona `Óin e Glóin` obrigatória e `Nori` ameaça opcional) e `5` (`6–7p`, adiciona `Bombur` obrigatória e `Caos no Salão` ameaça opcional); o objetivo no HUD formata `CH1_OBJ_INTERIOR_PROGRESS` (`{0}/{1}`).
- **Porta Verde e Canção de Thorin:** substituem `ShowNumberedChoiceMessage` (truncado em 5 botões) por `ShowChallengeMessage` com contador travado visual e logicamente via `MessageButtonController._sum` (`0..maxLate` na Porta Verde; `0..max(12, p*3)` na Canção de Thorin).
