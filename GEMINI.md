# Diretrizes do Projeto — Journeys in Middle-earth Mods (`GEMINI.md`)

Este arquivo define as regras e padrões obrigatórios para o desenvolvimento e manutenção deste repositório.

---

## 1. Modularização e Separação da Pasta da Steam
* O repositório deve ser mantido **fora da pasta de instalação da Steam** (ex.: `d:\Projetos\journeys-in-middle-earth-mods`).
* **Nunca** faça commit de arquivos proprietários, binários ou assets originais do jogo (`JiME_Data/`, `*.assets`, `globalgamemanagers`, `Assembly-CSharp.dll` original, `JiME.exe`, etc.).
* Apenas scripts de patch/injeção, assets originais criados para o mod (`assets/`), código-fonte de modificações, testes e documentação devem ser versionados.
* Os recursos dentro de `assets/` devem ser organizados por categoria e mod:
  * `assets/characters/<nome>/` (heróis customizados)
  * `assets/monsters/<nome>/` (inimigos customizados)
  * `assets/campaigns/<nome>/` (campanhas e mapas)

## 2. README Sempre Atualizado e Objetivo
* Toda nova feature, herói, campanha ou melhoria adicionada ao projeto **deve atualizar o `README.md`** com:
  * Descrição resumida na lista de funcionalidades;
  * Instruções de uso ou instalação, se aplicável.
* Mantenha o `README.md` e as documentações **diretos, simples e sem emojis ou texto excessivo**.

## 3. Feature Toggle Obrigatório (Menu Mods)
* Cada nova feature ou mod adicionado ao projeto **deve possuir um Feature Toggle próprio** na janela **Mods** do menu principal (ex.: *Radagast, o Castanho*, *Suporte a 7 Jogadores*).
* O jogador deve conseguir **ligar e desligar** cada mod individualmente sem precisar desinstalar os arquivos manualmente.

## 4. Backup e Segurança na Instalação
* Os scripts de instalação (`scripts/install.ps1`) **sempre** devem criar um backup automático com timestamp dos arquivos originais do jogo antes de aplicar qualquer modificação em `JiME_Data/`.
* O `README.md` deve manter instruções claras de backup manual e de restauração via Steam (*Verificar integridade dos arquivos*).

## 5. Metodologia TDD (Test-Driven Development)
* Toda nova feature deve ser desenvolvida seguindo TDD, com testes automatizados mantidos em `tests/`.
* Antes de concluir qualquer alteração em código ou scripts, execute a suíte de testes para garantir que tudo permaneça verde.

## 6. Arquivos Temporários e Documentação
* Arquivos temporários, logs de depuração ou scripts descartáveis devem ser criados exclusivamente na pasta `tmp/` (ignorada pelo `.gitignore`).
* Decisões técnicas relevantes devem ser registradas em `docs/` como ADRs numeradas sequencialmente (`adr-XXX-titulo.md`).

## 7. Fluxo de Entregas Baseado em Issues
* Toda nova feature, bug fix ou melhoria **deve partir inicialmente de uma Issue** no GitHub (`gh issue create`).
* Uma issue pode referenciar outras issues relacionadas (`#N`) quando houver dependência ou continuação.
* Os commits devem referenciar a issue correspondente (ex.: `feat: ... (#N)`), trabalhando diretamente na branch principal sem necessidade de Pull Requests internos.
* **Commit obrigatório por entrega:** toda alteração concluída e validada pela suíte de testes deve ser imediatamente comitada na branch principal referenciando a issue correspondente (`#N`), mantendo o histórico organizado e sem acumular trabalho pendente na working tree.
* Ao finalizar a entrega, a issue deve ser **fechada com o resumo do que foi implementado e a data de conclusão**.

## 8. Documentação Técnica: Estrutura e Padrões

A pasta `docs/` é dividida por propósito, evitando numeração artificial em documentos vivos:
* `docs/guides/` — **Guias práticos** (como criar/injetar novos conteúdos):
  * `characters.md` — Estrutura de heróis, itens, skills e injeção em assets.
  * `feature-toggles.md` — Padrão do Menu Mods, clonagem de UI nativa e Feature Toggles em runtime.
  * `campaigns.md` — Roteiro completo da campanha (Caps. 1–5), mecânicas assinatura (área isolada, terreno colapsável, ilhas paralelas) e checklist de novos capítulos.
* `docs/reference/` — **Referência técnica do jogo e sistemas do mod**:
  * `seven-players-scaling.md` — Escalonamento e expansão dinâmica de UI para até 7 jogadores.
  * `hybrid-maps.md` — Arquitetura de mapas híbridos (Jornada + Batalha), eventos FSM e persistência.
  * `custom-campaigns.md` — Injeção dinâmica de campanhas, cutscenes e localização em runtime.
  * `localization-and-narrative.md` — Glifos Unicode privados, chaves nativas PT-BR e fio narrativo oficial de exploração e encontros.
  * `lore-and-progression.md` — Conhecimento (`Lore`), faixas reais de `UpgradeCost` dos itens, XP, títulos (`TitleModel` / `AwardTitle`) e calibração de progresso entre capítulos.
  * `map-tiles.md` — Catálogo e mapeamento de tiles de mapa e cenários.
* `docs/adr/` — **ADRs curtas** apenas para decisões arquiteturais relevantes com trade-offs (`adr-XXX-titulo-curto.md`):
  * `adr-001-bepinex-harmony-patches.md` — Adoção de BepInEx + Harmony em `src/` para patches C# sem distribuir `Assembly-CSharp.dll`.

### Quando Criar, Atualizar ou Não Criar Documentação
* **Atualizar guia ou referência existente:** sempre que mudar um procedimento, classe ou invariante já documentado (ex.: mudança nos scripts de injeção ou novos tiles).
* **Criar novo guia/referência:** ao abrir uma nova categoria ou subsistema reutilizável (ex.: `docs/guides/monsters.md`, `docs/guides/campaigns.md`).
* **Criar nova ADR (`docs/adr/`):** apenas quando houver uma decisão arquitetural importante entre alternativas com trade-offs.
* **Não criar doc:** para bug fixes pontuais ou ajustes simples — nesses casos, basta a Issue e o commit.

### Padrão de Escrita (Otimizado para Desenvolvimento)
* Estruturar documentos com seções curtas e objetivas: **Objetivo**, **Arquivos e Pontos de Entrada**, **Invariantes / Armadilhas Conhecidas** e **Checklist / Passo a passo**.
* Evitar duplicar código longo na documentação; referenciar diretamente os scripts e classes reais.
* Manter o texto direto e sem emojis. Sempre atualizar o índice acima neste `GEMINI.md` ao adicionar um novo documento.

---

## 9. Diretrizes de Design e Balanceamento de Campanhas Customizadas
* **Escalonamento dinâmico obrigatório (`2` a `7` jogadores):** o JiME exige no mínimo 2 heróis (`HeroSelectController`); nunca criar lógica ou fallbacks para 1 jogador. Peças de mapa, limite de ameaça, objetivos/tarefas e contadores devem escalonar dinamicamente para `2–7` jogadores (ver `docs/reference/seven-players-scaling.md`).
* **Compatibilidade de UI com 6–7 jogadores:** não usar `MessagePopup.ShowNumberedChoiceMessage` quando puder haver mais de 5 opções (`_linkedButtons` fixo em 5). Usar `ShowChallengeMessage` com sincronização de `MessageButtonController._sum` (ou `ShowPlayerSelectMessage` para seleção de heróis).
* **Conhecimento (`Lore`) e melhoria de itens (calibração iterativa):** `Lore` é limiar acumulado global (nunca consumido ao melhorar itens) e `UpgradeCost` é fixo por item (`I->II: 15–33`, `II->III: 30–71`, `III->IV: 65–105`). Como o total de capítulos pode evoluir durante o desenvolvimento, ajustar os ganhos de `Lore` progressivamente (`~6–9`/cap em campanhas longas; `~12–16`/cap em campanhas curtas), evitando que tokens extras de `3–7` jogadores inflem o `Lore` frente a mesas de `2` jogadores (ver `docs/reference/lore-and-progression.md`).
* **Narrativa, HUD e glifos oficiais:** não exibir regras amarelas (`AddAdventureRule`) em missões padrão, não repetir regras básicas do manual em popups, usar glifos Unicode nativos (`\uF460`–`\uF47A`) no lugar de nomes escritos de atributos/dano/medo e alinhar descrições e encontros diretamente à arte dos tiles físicos curados (ver `docs/reference/localization-and-narrative.md` e `docs/reference/map-tiles.md`).
* **Mapas híbridos sem flicker:** manter `BattleBoard_*` oculto antes do primeiro frame via `SceneManager.sceneLoaded`, interceptar `LevelLoader.InitializeBattleboardEnvironment` para impedir setup de 1 tabuleiro e `IndexOutOfRangeException`, carregar sob demanda caso falte a cena e inicializar `BBVisuals` para 2 tabuleiros ao entrar no interior (ver `docs/reference/hybrid-maps.md`).
* **Coleção completa (todas as expansões) e variedade de inimigos/conteúdo:** o ambiente alvo possui o jogo base (`JME01`) e todas as expansões e pacotes de miniaturas (`Villains of Eriador`, `Shadowed Paths` / `JME05`, `Dwellers in Darkness`, `Spreading War` / `JME08` e `Scourges of the Wastes`). As campanhas customizadas devem aproveitar amplamente esse acervo completo — variando bastante tipos de inimigos (ex.: `Hill Troll`, `Cave Troll`, `Warg Rider`, `Hungry Warg`, `Giant Spider`, `Pit Goblin`, `Orc Taskmaster`, `Orc Hunter`, `Orc Marauder`, `Ruffian`, `Shadowman`, `Wight`, `Uruk Warrior`, `Soldier`, chefes nomeados etc.), peças de mapa (`JME01`, `JME05` e `JME08`), terrenos 3D, itens e títulos — mantendo coerência temática com a cena e fallback defensivo apenas caso alguma expansão seja desativada na coleção.
* **Exploração multi-frente, névoa equilibrada e pistas ambientais sem spoilers:** mapas de jornada devem ramificar-se em 2 a 3 frentes equilibradas a partir da peça inicial (`Section_0`), garantindo ao menos 1 ou mais peças ocultas sob névoa atrás de cada peça sépia adjacente ao início (sem becos sem saída sem névoa no turno 1) e randomizando a frente do objetivo principal por partida. Peças exploradas devem sempre entregar encontros/terrenos planejados (evitando peças vazias inexplicáveis), e pistas narrativas obtidas em investigações intermediárias devem referenciar dinamicamente marcos visuais reais das peças em sépia na rota do objetivo (ver `runtime/MapTopologyRules.cs` e `docs/reference/map-tiles.md`).
* **Infraestrutura obrigatória (`src/CustomMissionEngine.cs` + `tests/test_custom_mission_engine.ps1`):** todo capítulo customizado (`Chapter*Controller.cs` / `Chapter*Patches.cs`) deve reutilizar `CustomMissionEngine` para invalidação de `_boundsDirty`, câmera (`FocusCameraSmooth` / `SnapCameraSafe`), revelação animada de peças/tokens/terrenos/escuridão, sincronização de `ActiveEncounters` em mapas híbridos e posicionamento de nós sem sobreposição (`ComputeNonOverlappingPosition`). Os mapas de jornada devem seguir **topologia híbrida de mesa** (nem "Y" alongado, nem anel "O" fechado): clusters regionais compactos por frente (`TryAttachCompactRootToStart` + `TryPickAndAttachBestBranchTile` + `TryAttachCompactClusterTile`), ao menos uma frente semi-isolada com divisor natural (ponte/rio/ruínas) e no máximo 1 ligação cruzada entre as demais frentes, combinados com **continuidade visual estrita de arestas** (`CanEdgesMatchVisually` e `IsWaterwayCorridorBlocked` — proibindo paredes `Blocked` contra floresta/rio e `Passage` contra `Standard`, conectando `Stream<->Stream`, `ShoreL<->ShoreR` e `Passage<->Passage`). Também é obrigatório exibir a colocação oficial de inimigos (`PickExploredSpawnSpace` + `CoroutineAnnounceAndPlaceEnemyGroup` com `UI_SPAWN_GROUP_FORMAT`), disparar eventos de marco de Ameaça **imediatamente na Fase da Sombra** (`RegisterCustomThreatEvent` + `GameController.CoroutinePerformThreatEvent`), e **omitir** o popup redundante `"Coloque fichas de exploração."` (`UI_PLACE_EXPLORE_TOKEN` / `UI_PLACE_EXPLORE_TOKENS`), pois `tile.ExploreNode` já surge animado sobre a peça em sépia.
