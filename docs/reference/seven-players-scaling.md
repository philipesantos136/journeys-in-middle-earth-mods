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
