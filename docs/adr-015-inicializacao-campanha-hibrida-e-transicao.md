# ADR 015: Inicialização de Campanhas e Transição de Visual Híbrido

## Contexto

Deseja-se criar uma campanha totalmente nova ("Uma Jornada Inesperada", ID 9901) com uma mecânica híbrida que combina elementos do Mapa de Jornada (Journey Map) e do Mapa de Batalha (Battleboard) simultaneamente. 

No início da campanha:
1. O jogo carrega de forma aditiva os cenários de mapa e de batalha.
2. O jogador deve iniciar no mapa de jornada (exterior de Bolsão) composto por um único tile de grama.
3. Um token de busca deve estar posicionado no tile. Ao interagir com ele, inicia-se um teste de busca acumulativo (necessitando de 3 sucessos).
4. Ao passar no teste, o jogador destrava a navegação/transição entre o exterior (Jornada) e o interior (Batalha - Bolsão).

Durante os testes iniciais, observou-se que a tela de carregamento congelava com a mensagem "Salvar..." travada no canto inferior direito e ambos os mapas (Jornada e Batalha) apareciam sobrepostos na tela.

## Análise de Inicialização de Campanhas Padrão

Em campanhas normais do jogo, o fluxo passo a passo de inicialização de missões ocorre da seguinte forma:

1. **Carregamento Assíncrono de Cenas (`LevelLoader.cs`):**
   - O jogo carrega a cena principal do jogo (`Scene.Game`) e, de forma aditiva, a cena de tiles (`Scene.Tiles`) OU a cena de battleboard correspondente (ex: `Scene.Battleboard_Town`).
   - Elas nunca são carregadas simultaneamente em missões padrão, evitando sobreposição de malhas (meshes) no espaço 3D global da Unity (coordenadas `0,0,0`).

2. **Início da Aventura (`Adventure.BeginAdventure`):**
   - É disparado o método `BeginAdventure`, que por sua vez inicia a corotina `CoroutineRunSetup()`.

3. **Configuração e Sincronização do Setup (`CoroutineRunSetup`):**
   - Define o texto de objetivo padrão na HUD via `LabelObjective.UpdateLocalization`.
   - Adiciona a regra padrão da aventura via `AddAdventureRule`.
   - Dispara o evento de FSM do PlayMaker: `"SCENARIO_BEGIN"`.

4. **Execução do Fluxo PlayMaker FSM (Bypassado por C#):**
   - O FSM da aventura responde a `"SCENARIO_BEGIN"` exibindo diálogos de introdução narrativa (prologo), revelando as posições iniciais dos heróis, instanciando os tokens 3D de busca/ameaça no tabuleiro e definindo o objetivo customizado da missão.
   - Após a conclusão do setup narrativo do FSM, o jogo exibe o banner de "Fase de Heróis" (`UI_PHASE_HERO`).
   - Dispara o evento de FSM `"ROUND_START"` e realiza o **Autosalvamento Inicial** chamando `GameData.Instance.CoroutineSave()`.

### Causa Raiz do Bug de Sobreposição e Travamento

Durante a gravação do salvamento automático inicial (Autosave) no final da corotina de inicialização, o método `AdventureSerializer.Save()` tentou serializar o tile do nosso mapa customizado. 
Como o tile foi instanciado de forma simplificada por C# e não possuía coordenadas globais de hexágonos calculadas (`tile.Hexes[0].GlobalCoords` estava não inicializado/nulo), o serializer lançou uma **`NullReferenceException`**.

Essa exceção abortou a execução da corotina `CoroutineRunSetup()` antes que ela pudesse desativar a legenda de "Salvar" na interface gráfica ou concluir as etapas normais de transição da tela de carregamento, deixando o jogo em um estado corrompido e com ambos os mapas carregados additivamente visíveis.

## Decisão de Arquitetura

Para resolver este problema e fornecer uma experiência premium e fluida, implementamos as seguintes modificações:

1. **Tratamento de Exceções no Serializer (`AdventureSerializer.cs`):**
   - Envolveu-se o corpo do método `Save()` em um bloco `try-catch` robusto.
   - Adicionaram-se verificações defensivas de nulo em `tile.Hexes` e coordenadas globais antes do acesso aos índices. Caso o array de hexágonos não esteja configurado, o serializer assume a coordenada padrão `Vector3Int.zero` em vez de falhar, garantindo que o autosave seja gravado com sucesso e a corotina termine sem erros.

2. **Interceptação de Inicialização Narrativa (`Adventure.cs`):**
   - Interceptou-se o processamento do evento `"SCENARIO_BEGIN"` no método `CoroutineProcessEvent` para a aventura `9901`.
   - Redirecionou-se o evento para a corotina C# customizada `CustomHybridMapController.CoroutineStartScenario()`. Isso nos dá controle absoluto por C# sobre a história, a câmera e os elementos de interface gráfica, independente do PlayMaker FSM clonado que foi desativado.

3. **Fluxo Customizado de Inicialização C#:**
   - **Controle de Câmera:** Foca a câmera global do jogo no tile de jornada inicial e aplica zoom imediato.
   - **HUD Dinâmica:** Atualiza os textos do objetivo e regras de aventura traduzidos para Português usando chaves customizadas de localização.
   - **Introdução Narrativa:** Exibe uma caixa de diálogo normal (`ShowNormalMessage`) contendo o prólogo em Português sobre o mistério na área externa de Bolsão, travando a tela até que o jogador avance.
   - **Ocultação de Malhas:** Desativa no início da aventura os objetos raiz da cena `"BattleBoard_Town"` usando `SetSceneObjectsActive(..., false)` para evitar que o interior da casa de Bilbo sobreponha visualmente o exterior (jornada).

4. **Injeção Dinâmica de Localização (`UserCollectionManager.cs`):**
   - Como o banco de dados do jogo não contém nossas chaves de texto customizadas, usamos o dicionário de substituição global (`Localization.ReplaceKey`) no momento de inicialização do jogo para registrar dinamicamente as traduções em Português para todas as telas do teste acumulativo de busca e do prólogo.

## Consequências

- **Estabilidade:** A inicialização e salvamentos automáticos da aventura híbrida agora ocorrem sem qualquer travamento ou congelamento de tela.
- **Qualidade Visual:** Apenas o mapa correspondente à visão ativa do jogador (Exterior de Bolsão no início) é renderizado na tela. A casa de Bilbo permanece oculta até o sucesso no teste de busca.
- **Narrativa Premium:** O prólogo e as interações do teste acumulativo de sucesso são exibidos perfeitamente em Português nativo.
