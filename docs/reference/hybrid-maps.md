# Referência: Arquitetura de Mapas Híbridos (Jornada + Batalha)

## Objetivo
Documentar como o motor original carrega mapas e processa eventos via PlayMaker FSM, e como o sistema de mapas híbridos permite alternar entre Mapa de Jornada (`AdventureTypes.Normal`) e Mapa de Batalha (`AdventureTypes.Battleboard`) na mesma aventura.

## Arquivos e Pontos de Entrada
- `LevelLoader.cs` — Carregamento aditivo simultâneo de `Scene.Tiles` e `Scene.Battleboard_*`.
- `GameController.cs` — Alternância de câmeras (`CameraWorld` / `CameraBattleboard`), `UICamera.fallThrough` e `SwitchHybridView(bool showBattleboard)`.
- `Adventure.cs` — Interceptação de `BeginAdventure` e `"SCENARIO_BEGIN"` em `CoroutineProcessEvent`.
- `AdventureSerializer.cs` — Proteção de `Save()` para tiles criados em C# sem `Hexes[0].GlobalCoords`.
- `MapBuilder.cs` e `GameNode.cs` — Geração de tiles, tokens 3D e eventos `"NODE CLICKED"`.
- `UI_Game.cs` — Botão de alternância de visão no HUD.

## Arquitetura do Motor Original
1. **Geração de mapa (`MapBuilder.CreateMap`):** usa `LastUsedSeed` e backtracking recursivo para posicionar tiles, calcula vizinhança em `CalculateConnectedSpaces` e empilha encontros em 3 camadas: fixa (`AdventureEncounters`), estruturada (`EncounterGroupModel`) e dinâmica (`UnlockedChainEncounterIds` filtrando `UsedEncounterIds`).
2. **Eventos (`GameNode` + `PlayMakerFSM`):** clicar em um token dispara `OnNodeClicked()` → `"NODE CLICKED"`, acionando ações como `DisplayMessageChallenge`, `DisplayMessageMultipleChoice`, `AddItemToInventory` e `SpawnEnemyGroup`.
3. **Limitação original:** `AdventureModel.Type` é exclusivo (`Normal` ou `Battleboard`), e `LevelLoader` descarrega a cena oposta ao carregar uma aventura. Além disso, o app não rastreia a posição física das miniaturas na mesa — a divisão de heróis entre exterior e interior é narrativa.

## Implementação do Sistema Híbrido
- **Carregamento paralelo (`LevelLoader.cs`):** carrega aditivamente a cena de tiles e a cena de battleboard na mesma sessão sem descarregar a oposta.
- **Alternância de visão e visibilidade (`GameController.cs`):**
  - Atualiza `CurrentCamera` e `UICamera.fallThrough` entre `CameraWorld` e `CameraBattleboard` para evitar raycast no mapa oculto.
  - Oculta os objetos raiz da cena de battleboard (`SetSceneObjectsActive`) quando está no exterior.
  - **Invariante crítica (Tokens 3D):** os tokens 3D (`GameNode`) são filhos diretos de `GameMap`. Desativar `GameMap.gameObject` inteiro faz todos os tokens desaparecerem. O correto é manter `GameMap` ativo e alternar apenas as seções de terreno (`section.gameObject.SetActive(!showBattleboard)`) junto ao filtro individual de visibilidade dos tokens.
- **Autosave e Persistência:**
  - `AdventureSerializer.Save()` possui `try-catch` e fallback para `Vector3Int.zero` quando `tile.Hexes` não estiver populado, evitando `NullReferenceException` que travava a tela de "Salvar..." no fim de `CoroutineRunSetup()`.
  - Flags de progresso híbrido são persistidas na lista nativa `GameData.Game.SerializedGame.CurrentAdventureRules`.
- **Invariante de UI (Popups Consecutivos):**
  - `MessagePopup` ignora novas mensagens (`"Trying to display message while one is already open"`) se o popup anterior ainda estiver em animação de fade-out. Fechar diálogos consecutivos sempre com `Close(tween: false, null)`.
