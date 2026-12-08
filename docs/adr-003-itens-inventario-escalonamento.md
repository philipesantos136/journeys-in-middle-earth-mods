# ADR 003: Escalonamento de Itens e Inventário por Quantidade de Jogadores

## Contexto
O objetivo deste documento é registrar como a aquisição de itens, distribuição de equipamentos iniciais e mapeamento de slots de inventário pessoal escala com a quantidade de jogadores (`PlayerCount`).

## Decisões e Lógicas Encontradas

### 1. Aquisição de Títulos Relacionada a Itens (`AddItemToInventory.cs`)
* **Lógica**: Ao obter um item, o jogo verifica se o número total de itens do grupo (excluindo montarias) excede o número de jogadores. Se for maior, e se o título correspondente não tiver sido desbloqueado, ele inicia um processo para conceder o título "Luckwearer" (ID 20) para um herói.
* **Limitação de 5 Jogadores**: No método `CheckForAwardTitle()`, o diálogo de seleção do herói inicializa um array fixo de texturas para os ícones dos personagens:
  ```csharp
  Texture[] array = new Texture[5]; // Limite físico de 5 texturas
  for (int i = 0; i < array.Length; i++)
  {
      array[i] = ((i < SingletonBehaviour<GameData>.Instance.PlayerCount) ? SingletonBehaviour<GameData>.Instance.Players[i].Model.Icon.Asset : null);
  }
  ```
  * **Problema com > 5 jogadores**: Se houver mais de 5 jogadores, os ícones a partir do 6º jogador não serão carregados no array, o que impedirá sua seleção ou causará inconsistência visual.

### 2. Mapeamento de Inventário Pessoal no Acampamento (`UIRestScene.cs`)
* **Lógica**: Durante a fase de acampamento (Rest Phase), os itens pessoais equipados por cada herói são carregados em um grid de inventário.
* **Slots por Herói**: O código assume rigidamente que cada herói possui exatamente **3 slots de itens**.
* **Cálculo de Índices**: A vinculação e a atualização dos itens no grid utilizam as fórmulas:
  ```csharp
  // Ao carregar os itens no acampamento:
  int num = j * 3 + k; // 'j' é o índice do jogador e 'k' é o slot (0 a 2)
  Items_HeroInventory[num].Model = item;
  
  // Ao confirmar o upgrade de um item:
  for (int i = 0; i < Items_HeroInventory.Length; i++)
  {
      if (_curHeroInventoryItem == Items_HeroInventory[i])
      {
          List<int> heroItems = SingletonBehaviour<GameData>.Instance.GetHeroItems(i / 3);
          if (heroItems != null && heroItems.Count >= i % 3)
          {
              heroItems[i % 3] = _curUpgradeItem.Id;
          }
          break;
      }
  }
  ```
  * **Problema com > 5 jogadores**: O array `Items_HeroInventory` costuma estar dimensionado em tamanho 15 (5 heróis × 3 slots). Se a quantidade de jogadores for maior que 5, o índice `num = j * 3 + k` ultrapassará 14 (por exemplo, 15 para o 6º jogador), resultando em `IndexOutOfRangeException`.

### 3. Seleção de Equipamento Inicial (`StartingItemController.cs` e `ItemSelectionSlot.cs`)
* **Lógica**: Na etapa de preparação de campanha (Setup Phase), cada herói selecionado recebe seus itens iniciais.
* **Mapeamento**: O jogo restringe a visualização do equipamento de cada herói a 3 slots específicos (Armadura no slot 0, Arma Principal no slot 1 e Segunda Arma/Escudo no slot 2):
  ```csharp
  ItemSelections[0].Model = hero.DefaultArmor;
  ItemSelections[1].Model = hero.DefaultWeapon;
  ItemSelections[2].Model = hero.DefaultSecondWeapon;
  ```
  * **Escalonamento**: O loop que processa a atribuição final de itens é dinâmico e adapta-se ao tamanho do array `SetupController.DataModel.HeroInfo` (que possui o número de jogadores selecionados):
    ```csharp
    for (int i = 0; i < SetupController.DataModel.HeroInfo.Length; i++) { ... }
    ```
    No entanto, a cópia de itens lê a partir do array `OverviewItems`, que tem tamanho fixado na interface gráfica da cena de Setup (normalmente 5).

## Consequências e Implementação

As modificações de código necessárias para suportar até 7 jogadores na lógica de itens e inventário foram implementadas com as seguintes abordagens:

1. **Retratos Dinâmicos na Premiação de Títulos (`AddItemToInventory.cs`)**:
   - O array temporário de retratos foi alterado de `Texture[5]` para um array dinâmico (`new Texture[PlayerCount]`), alocando exatamente o número de jogadores ativos e garantindo integridade visual e funcional para além de 5 heróis.
2. **Expansão Dinâmica do Inventário de Acampamento (`Items_HeroInventory`)**:
   - Os slots de inventário foram expandidos dinamicamente de 15 para 21 em tempo de execução via script. O código clona os GameObjects originais, adiciona à lista/array e executa o reposicionamento dos grids.
   - Adicionadas verificações defensivas para evitar que acessos de divisão e resto por 3 extrapolem o tamanho da lista caso os slots físicos de inventário não estejam totalmente instanciados.
3. **Expansão Dinâmica da Preparação de Equipamentos (`StartingItemController.cs`)**:
   - Os slots em `OverviewItems` são expandidos e clonados em tempo de execução para até 7 slots e organizados automaticamente pelo reposicionamento da `HerosTable` (NGUI `UITable`), garantindo suporte total a 6 e 7 jogadores sem estouro de array.
