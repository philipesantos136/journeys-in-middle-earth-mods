# ADR 006: Regras Principais de Jogo e Ativações por Quantidade de Jogadores

## Contexto
O objetivo deste documento é documentar como as mecânicas principais de rodada (fases de jogo, turnos, ações), a serialização de dados e os cálculos matemáticos internos se comportam e escalam com a quantidade de jogadores (`PlayerCount`).

## Decisões e Lógicas Encontradas

### 1. Ativações Padrão por Turno (`GameData.cs`)
* **Regra de Jogo**: A quantidade de ativações (tokens ou ações de turno de herói) concedidas aos personagens no início da fase de Hero depende diretamente da contagem de heróis da party.
* **Mapeamento**:
  ```csharp
  public int DefaultStartingActivation
  {
      get
      {
          if (GlobalVariables.PlayerCount != 2)
          {
              return 1; // 3 ou mais heróis recebem 1 ativação por turno
          }
          return 2; // Partidas com exatamente 2 heróis recebem 2 ativações por turno
      }
  }
  ```
  * **Comportamento com > 5 jogadores**: A lógica continua correta. Partidas com 6 ou 7 jogadores cairão na condição `PlayerCount != 2` e receberão `1` ativação por turno, respeitando as regras físicas oficiais do jogo.

### 2. Multiplicação de Valores em Mensagens (`IA_LocalizationPacket.cs`)
* **Lógica**: Mensagens de texto exibidas no jogo (como recompensas de Lore ou XP) podem conter argumentos que se ajustam automaticamente de acordo com o número de jogadores.
* **Mapeamento**:
  ```csharp
  case LocalizationFilterType.GoldAmount:
  {
      int num2 = ((insert.GoldAmount != null) ? insert.GoldAmount.Value : 0);
      if (insert.MultiplyByPlayerCount)
      {
          num2 *= GameData.GlobalVariables.PlayerCount;
      }
      insert.CompressedIntData = num2;
      ...
  }
  ```
  * **Comportamento**: A multiplicação é dinâmica e continuará escalando de forma correta para 6 ou 7 jogadores.

### 3. Serialização e Persistência do Jogo (`SerializedGame.cs` e `GameData.cs`)
* **Lógica**: O salvamento e carregamento de progresso da campanha gerencia os dados individuais dos heróis por meio de um array dinâmico em `SerializedGame.cs`:
  ```csharp
  public SerializedHero[] HeroInfo;
  ```
* **Carregamento**: Durante o carregamento em `GameData.cs`, o array de heróis em memória ativa é dimensionado com base no comprimento do array salvo no arquivo:
  ```csharp
  _heroes = new Hero[data.HeroInfo.Length];
  for (int i = 0; i < _heroes.Length; i++)
  {
      HeroModel hero = UserCollectionManager.GetHero(data.HeroInfo[i].Id, ownedOnly: false);
      _heroes[i] = new Hero(hero, i);
  }
  ```
  * **Comportamento**: A estrutura de serialização e desserialização de dados de campanha e save slots é totalmente dinâmica, suportando automaticamente parties de 6 ou 7 heróis gravados no disco, sem limites rígidos de array no código de persistência.

### 4. Bloqueio de Habilidades em Mini Visualizações (`SkillMiniView.cs`)
* **Lógica**: Ao inspecionar cartas de habilidade na UI, a visualização valida se a carta está disponível ou se já está equipada por outro jogador.
* **Mapeamento**:
  ```csharp
  for (int i = 0; i < SingletonBehaviour<GameData>.Instance.PlayerCount; i++)
  {
      List<int> skillIds = SingletonBehaviour<GameData>.Instance.GetSkillIds(i);
      for (int j = 0; j < skillIds.Count; j++)
      {
          ...
      }
  }
  ```
  * **Comportamento**: O laço de repetição mapeia dinamicamente todos os jogadores ativos na party de `0` a `PlayerCount - 1`.

## Consequências
1. As regras de ativação por turno, multiplicação de lore/recompensas e salvamento de dados já possuem estruturas adequadas para suportar dinamicamente 6 ou 7 jogadores.
2. Não são necessárias alterações na lógica de banco de dados e serialização de saves, visto que o carregamento reconstrói os heróis baseado no tamanho real do array persistido.
