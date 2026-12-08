# ADR 005: Interface do Usuário e Seleção de Heróis por Quantidade de Jogadores

## Contexto
O objetivo deste documento é mapear os limites gráficos da interface do usuário (UI) e as telas de seleção de heróis, identificando dependências rígidas do limite de 5 jogadores e riscos de falha por estouro de índice (`IndexOutOfRangeException`) no código C#.

## Decisões e Lógicas Encontradas

### 1. Limite na Tela de Seleção de Heróis (`HeroSelectController.cs`)
* **Lógica**: A tela que gerencia a seleção inicial dos heróis da campanha possui uma constante de limite de tamanho de grupo:
  ```csharp
  private const int MAX_PARTY_SIZE = 5;
  ```
* **Verificação de Entrada**:
  ```csharp
  if (_curNumSelected >= 5) // Hardcoded 5
  {
      return;
  }
  _curNumSelected = Mathf.Min(_curNumSelected + 1, 5); // Hardcoded 5
  ```
* **Array de Objetos da UI**: `public HeroPartySlot[] PartyHeroes` é um array que representa os slots visuais onde os heróis selecionados aparecem na tela de seleção. É serializado no Unity Editor e possui tamanho **5**.
* **Problema com > 5 jogadores**: O script impede a seleção de mais de 5 personagens. Mesmo se a constante for alterada, se o array `PartyHeroes` na cena do Unity não for expandido para 7 elementos, a tentativa de carregar o 6º herói no slot correspondente em `PartyHeroes[j].Load(newHero)` causará um erro catastrófico.

### 2. Tela de Status e Inventário do Herói em Jogo (`UIHeroMenuDialog.cs`)
* **Lógica**: Exibe a lista de ícones dos heróis e inventários pessoais.
* **Riscos Críticos de Crash (Estouro de Índice)**:
  * **Ícones dos Heróis (`HeroIcons`)**:
    ```csharp
    Hero[] players = SingletonBehaviour<GameData>.Instance.Players;
    for (int j = 0; j < players.Length; j++)
    {
        HeroIcons[j].gameObject.SetActive(value: true); // Crash se players.Length > HeroIcons.Length (5)
    }
    ```
  * **Inventário de Acampamento (`Items_HeroInventory`)**:
    ```csharp
    int index = j * 3 + k; // 'j' vai até PlayerCount - 1
    Items_HeroInventory[index].Model = ...; // Crash se index >= Items_HeroInventory.Length (15)
    ```
* **Ignorância de Excedentes**:
  * **Retratos (`HeroPortraits`)**: O loop é limitado ao tamanho do array `HeroPortraits` (5), impedindo a exibição das estatísticas do 6º e 7º jogador.

### 3. Interface do Acampamento (`UIRestScene.cs`)
* **Lógica**: Apresenta os heróis ativos na fase de acampamento para compra de papéis e upgrades.
* **Riscos Críticos de Crash**:
  * **Exibição dos Heróis (`LoadHeroes`)**: O loop roda até o tamanho de `players.Length` (número de jogadores ativos) e acessa diretamente os arrays de componentes visuais `HeroViews` e `HeroIcons` (que têm tamanho fixo 5 no Editor):
    ```csharp
    for (int j = 0; j < players.Length; j++)
    {
        HeroViews[j].Model = hero; // Crash se j >= 5 (tamanho do array no Unity)
        HeroIcons[j].gameObject.SetActive(value: true); // Crash se j >= 5
    }
    ```
  * **Inventário Pessoal (`LoadHeroInventoryItems`)**: Calcula o índice `num = j * 3 + k`. Se `j >= 5`, acessa `Items_HeroInventory[num]`, disparando erro se a quantidade de slots no Unity for 15.

### 4. Tela de Atribuição de Itens Iniciais (`StartingItemController.cs`)
* **Lógica**: Permite selecionar os itens iniciais de cada herói antes de iniciar a campanha.
* **Riscos Críticos de Crash**:
  * No método `LoadPage()`, o jogo itera sobre os heróis selecionados e configura os slots correspondentes em `OverviewItems` (tamanho fixo 5):
    ```csharp
    for (int j = 0; j < SetupController.DataModel.HeroInfo.Length; j++)
    {
        OverviewItems[j].DisplayHero(...); // Crash se houver mais de 5 heróis (j >= 5)
    }
    ```

### 5. Retratos nos Slots de Salvamento (`SaveSlot.cs`)
* **Lógica**: Exibe os retratos dos heróis nos slots de carregamento de jogo no Menu Principal.
* **Comportamento**: Utiliza o array `HeroImages` (tamanho 5). O loop é limitado pelo tamanho do array de imagens, portanto **não quebra**, mas apenas os 5 primeiros personagens salvos serão exibidos visualmente:
  ```csharp
  for (int i = 0; i < HeroImages.Length; i++)
  {
      HeroImages[i].transform.parent.gameObject.SetActive(i < model.HeroInfo.Length);
  }
  ```

## Consequências e Plano de Ação

> [!NOTE]
> **Descoberta e Resolução (Junho/2026)**:
> Inicialmente, acreditava-se que seria estritamente necessário modificar os prefabs/cenas de forma física no Unity Editor para acomodar os novos elementos visuais de 6 e 7 jogadores. No entanto, descobriu-se que é perfeitamente possível e muito mais limpo **instanciar e expandir esses slots de UI de forma 100% dinâmica via código C# no runtime**, clonando os elementos originais existentes nos prefabs.

### Abordagem Implementada (UI Dinâmica/Expandida em Runtime):
1. **Seleção de Heróis (`HeroSelectController.cs`)**:
   - O código intercepta o `Initialize()`, detecta se `PartyHeroes.Length < 7`, e clona o GameObject de slot de retrato (`HeroPartySlot`) em tempo de execução. Ele adiciona os novos componentes instanciados ao array, calcula o espaçamento X e move todos os 7 slots para a esquerda de forma a mantê-los centralizados na tela de seleção.
   - **Ajuste da Caixa de Seleção**: Para que a moldura dourada original envolva todos os 7 slots corretamente sem deformar a barra ou os elementos individuais dos slots, o método `AdjustSelectionBoxSize` localiza especificamente o sprite pai `Party` (a moldura) e seu filho direto `Sprite_BG` (o fundo escuro da moldura), adicionando largura equivalente a 2 slots (`spacingX * 2f`) sem alterar outros elementos da tela como a barra de título ou os fundos individuais dos heróis.
2. **Setup de Itens Iniciais (`StartingItemController.cs`)**:
   - Ao carregar a página, os slots extras são clonados dinamicamente e inseridos no `HerosTable` (que possui componente `UITable`), garantindo posicionamento e redimensionamento nativos do layout do NGUI.
   - **Dimensionamento Dinâmico (Escala)**: Para evitar que os slots externos fiquem cortados lateralmente nas bordas da tela quando há mais de 5 heróis (por exemplo, 7 jogadores), adicionamos um redimensionamento automático proporcional. A escala (`localScale`) de cada slot de herói e de seus respectivos itens é ajustada multiplicando o valor base pelo fator `5.0f / total_de_herois` (ex: `0.714f` para 7 jogadores). O componente `UITable` detecta a nova escala dos bounds de cada elemento e recalcula a distância e alinhamento automaticamente para que caibam sem transbordar.
   - **Clonagem dos Slots de Itens**: Corrigimos um problema onde os itens dos novos heróis não apareciam ou compartilhavam o mesmo contêiner visual. Agora, ao expandir os slots, o script clona dinamicamente os elementos visuais de itens correspondentes sob `ItemsTable` e reatribui as referências internas (`WidgetItems` e o array `ItemSelections` de `ItemMiniView`) do novo slot clonado para apontar para a sua respectiva cópia independente.
3. **Status do Menu e Fase de Acampamento (`UIHeroMenuDialog.cs` e `UIRestScene.cs`)**:
   - São expandidos dinamicamente no início dos menus os arrays de ícones, retratos, visões de repouso e slots de inventário (de 15 para 21 elementos correspondendo a 7 heróis x 3 slots), chamando as funções de reposição de grid e tabela.
4. **Verificações Defensivas**:
   - Adicionamos bounds checks em todos os laços de repetição de UI (ex.: `i < HeroIcons.Length` ou `i < HeroViews.Length`) para evitar qualquer tipo de falha catastrófica (`IndexOutOfRangeException`) mesmo se o processo de clonagem dinâmico falhar ou for interrompido.
5. **Tradução Dinâmica de Elementos Modificados (`Localization.cs`)**:
   - Para suportar heróis e itens adicionados via mod sem alterar os arquivos de tradução originais nos recursos internos (AssetBundles), a lógica de busca de chaves no método `Localization.Get` foi estendida. Chaves contendo a palavra-chave `RADAGAST` (como o nome do herói `HERO_RADAGAST_NAME` e seus itens customizados) são interceptadas em tempo de execução e traduzidas dinamicamente com suporte a múltiplos idiomas (Inglês e Português).
