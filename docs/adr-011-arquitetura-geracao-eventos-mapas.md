# ADR 011: Arquitetura de Geração Procedural de Mapas e Fluxo Híbrido de Eventos

## Status
Aprovado (Mapeamento Técnico da Engine Original)

## Contexto
No jogo *Journeys in Middle-earth* (JiME), a narrativa da campanha e a interação física no tabuleiro são coordenadas por um aplicativo digital complementar. O objetivo desta ADR (Architectural Decision Record) é documentar a arquitetura técnica descoberta ao analisar o código-fonte C# descompilado do jogo, mapeando especificamente como o jogo cria mapas dinâmicos, distribui encontros e gerencia o fluxo híbrido de eventos, diálogos e monstros ao iniciar um capítulo (como o Capítulo 1 da campanha *Caminhos Obscuros*).

---

## Detalhes da Arquitetura e Fluxo de Dados

A arquitetura do jogo opera sob um modelo **híbrido** baseado em estados e componentes, combinando geração procedural com fluxo de controle visual (PlayMaker FSM).

### 1. Geração de Layout e Escalonamento de Tabuleiro (`MapBuilder`)
A construção do mapa do capítulo é orquestrada pela classe `MapBuilder.cs` sob a semente aleatória (`LastUsedSeed`) definida no setup da sessão.

* **Fator de Escalonamento por Jogador**: O mapa aumenta fisicamente conforme o número de jogadores. Em `MapBuilder.CreateMap`, blocos adicionais (tiles) são inseridos no layout segundo a equação:
  $$\text{Tiles Adicionais} = (\text{PlayerCount} - 1) \times 2$$
* **Algoritmo de Posicionamento**: Um algoritmo de backtracking recursivo posiciona e rotaciona as seções físicas tridimensionais com base nas restrições de encaixe de borda. Se o cálculo excede o tempo limite (`timeoutInSeconds`), a construção sofre rollback e reinicia usando a semente incremental `Seed + 1`.
* **Conexão Lógica**: O método `CalculateConnectedSpaces` reconstrói a matriz tridimensional de vizinhança entre os espaços de cada tile, permitindo o cálculo de caminhos para movimentação de heróis e monstros.

### 2. Layering e Distribuição de Encontros (Tokens de Exploração)
Ao preencher as posições livres do mapa com tokens de exploração (Search, Sight, Threat, etc.), o `MapBuilder` empilha os eventos utilizando três camadas lógicas de prioridade:
1. **Camada Fixa / Narrativa (`AdventureEncounters`)**: Pistas essenciais e pontos chaves da trama configurados no prefab da aventura específica.
2. **Camada Estruturada (`EncounterGroupModel`)**: Sorteio de grupos de encontros secundários temáticos que atendem ao critério de tags da aventura (`EncounterTraitsFilter`).
3. **Camada Dinâmica de Campanha (`Random`/`Chain` Encounters)**: Carrega eventos em cadeia desbloqueados na campanha (`UnlockedChainEncounterIds`). O jogo filtra ativamente eventos que já foram concluídos na campanha atual (`UsedEncounterIds`), garantindo que novas histórias secundárias surjam a cada capítulo e evitando a repetição de tramas paralelas.

### 3. Máquina de Estados e Processamento de Eventos (`GameNode`)
Cada token do mapa é uma instância da classe `GameNode.cs`, contendo um componente de inteligência visual chamado `PlayMakerFSM`.

* **Gatilho de Entrada**: A interação do clique do jogador aciona `OnNodeClicked()`, que move a câmera até a coordenada correspondente e envia o evento `"NODE CLICKED"` para o PlayMaker FSM.
* **Tabelas de Tradução/Textos**: Todos os textos e diálogos são fixos na tabela de localização da engine (arquivos CSV carregados pela classe `Localization.cs`). No entanto, o roteiro lógico que decide qual texto mostrar é dinâmico.
* **Ramificações e Testes (Desfechos)**: As ações customizadas do PlayMaker processam a lógica de ramificação:
  * `DisplayMessageChallenge`: Apresenta testes de atributos aos heróis. A quantidade de sucessos obtidos em testes físicos é avaliada em tempo real contra limites estipulados (`ResultPairs`) para disparar eventos de sucesso ou fracasso (redirecionando a máquina de estados para outro nó textual).
  * `DisplayMessageMultipleChoice`: Exibe e processa decisões de múltipla escolha que alteram o fluxo da narrativa local.
  * `AddItemToInventory` / `SpawnEnemyGroup`: Ações de recompensa ou combate que modificam dinamicamente a persistência do inventário e ativam orçamentos de monstros.

### 4. Orçamento de IA e Geração Dinâmica de Monstros
Durante a fase das sombras ou por gatilho de encontros, o surgimento de inimigos consome pontos de IA (`EnemyPoints`).
* **Elite Spawns**: A probabilidade de monstros receberem bônus (Elite status) e o tamanho dos grupos em jogo são calculados dinamicamente com pesos exponenciais baseados no número de jogadores (`PlayerCount * PlayerCount`).
* **Vida de Chefões**: O modificador de chefes aplica vida extra calculada diretamente como $\text{ExtraHealth} \times \text{PlayerCount}$.

---

## Consequências
* **Consistência Documental**: Ter esta arquitetura formalizada em ADR previne suposições incorretas ao estender a lógica ou ferramentas de customização no repositório.
* **Design de Modificação**: Qualquer ferramenta criada para ler ou modificar aventuras originais precisa respeitar o fluxo híbrido: manter a estrutura de caminhos nos prefabs das FSMs, respeitar a lógica de sementes procedurais e operar sob o modelo de saves serializados em JSON (`SerializedGame.cs`).
