# ADR 017: Evitação de Sobreposição na Renderização de Mapas Híbridos e Persistência de Estado

## Status
Aprovado (Implementado)

## Contexto
Durante os testes da funcionalidade de mapa híbrido no Capítulo 1 (`9901`), observou-se que o tabuleiro de batalha urbano (Bolsão/Interior) e o mapa de jornada (Exterior/1 Tile) eram renderizados simultaneamente na mesma posição tridimensional `(0, 0, 0)`. Isso ocorria porque ambas as cenas (`Scene.Tiles` e `Scene.Battleboard_Town`) estavam carregadas de forma aditiva na memória do Unity, e seus elementos tridimensionais (malhas e renderizadores) estavam ativos ao mesmo tempo. 

As câmeras ativa e inativa renderizavam ambos os ambientes sobrepostos, prejudicando a jogabilidade e quebrando a experiência visual de transição de cenários. 

Além disso, precisávamos garantir que:
1. O jogo sempre iniciasse ocultando o interior de Bolsão (tabuleiro de batalha) e exibindo apenas o exterior (tile de jornada).
2. O estado de "teste superado" persistisse corretamente em arquivos de save caso o jogador salvasse o jogo e recarregasse a partida posteriormente.

---

## Decisões Técnicas de Arquitetura

### 1. Ativação e Ocultação Dinâmica de Ambientes (`GameController.cs`)
Para resolver a sobreposição visual, modificamos a classe `GameController` para desativar fisicamente os GameObjects correspondentes ao mapa inativo na tela:
* **Mapa de Jornada (Exterior)**: Ocultamos desativando o GameObject pai do mapa (`GameMap.gameObject.SetActive(!showBattleboard)`). Como o tile de grama gerado e o token de busca são filhos diretos do objeto de mapa, isso oculta o ambiente externo por completo.
* **Mapa de Batalha (Bolsão)**: Ocultamos desativando todos os GameObjects raiz pertencentes à cena `BattleBoard_Town` carregada aditivamente. Criamos o método `SetSceneObjectsActive(string sceneName, bool active)` para buscar a cena carregada pelo nome do Unity e iterar sobre o array retornado por `scene.GetRootGameObjects()`, definindo `SetActive(active)` em cada elemento.

### 2. Alinhamento de Câmera e Ocultação Inicial no Prólogo (`Adventure.cs`)
No início da aventura, o método `BeginAdventure(bool isResuming)` é invocado para inicializar o setup das câmeras:
* Interceptamos esse método para o ID de aventura `9901` para resolver a referência do `GameMap` caso esteja nulo (usando `GameObject.FindGameObjectWithTag("GameMap")` enquanto o objeto está ativo no início).
* Forçamos a chamada inicial a `SwitchHybridView` com base no estado do teste (`CustomHybridMapController.TestPassed`), garantindo que o tabuleiro de batalha interno inicie completamente oculto e apenas o exterior esteja visível.

### 3. Persistência de Estado do Teste em Arquivos de Salvar (`CustomHybridMapController.cs`)
Como o jogo não expõe campos nativos para variáveis customizadas de estado de HUD em arquivos de save, optamos por serializar essa flag usando a propriedade nativa `CurrentAdventureRules` (uma lista de strings contida em `SerializedGame` que é persistida no disco rígido):
* **No Sucesso do Teste**: Adicionamos a tag string `"9901_TEST_PASSED"` ao vetor `GameData.Game.SerializedGame.CurrentAdventureRules`.
* **No Carregamento (Resume)**: Adicionamos o método `LoadStateFromSave()` que verifica se a lista de regras contém `"9901_TEST_PASSED"`. Se sim, restaura em runtime as variáveis estáticas `TestPassed` e `ShowBolsaoButton` como `true`, reconstruindo o HUD de botões através de `ResetForScene(Scene.Game)` em `BeginAdventure`.

---

## Consequências

### Prós:
* **Zero Sobreposição**: Ocultar os GameObjects raiz do Unity garante que os renderizadores e luzes do cenário oculto não consumam processamento nem apareçam na tela do jogador.
* **Persistência Confiável**: A recuperação do estado de testes passados funciona perfeitamente ao salvar o jogo no menu e restaurá-lo, evitando que o jogador tenha que realizar o teste acumulativo novamente.
* **Transições Fluídas**: O clique nos botões do HUD agora remove completamente o cenário oposto instantaneamente de forma limpa.

### Contras:
* A busca por tag de `GameMap` no início do carregamento precisa ser feita enquanto o objeto está ativo (o que é garantido no início do fluxo).
