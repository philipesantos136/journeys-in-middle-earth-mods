# ADR 004: Escalonamento de Experiência, Progressão e Títulos por Quantidade de Jogadores

## Contexto
O objetivo deste documento é mapear e registrar como a concessão de XP, seleção de papéis (roles), aprendizado de habilidades (skills) e conquista de títulos variam ou são restringidos de acordo com o número de jogadores (`PlayerCount`).

## Decisões e Lógicas Encontradas

### 1. Concessão de XP (`AwardXP.cs`)
* **Lógica**: A ação `AwardXP` adiciona uma quantia de XP para cada jogador na party para o papel que ele está atualmente desempenhando.
* **Escalonamento**: O loop itera dinamicamente até `PlayerCount`, garantindo que todos os heróis ativos recebam o XP concedido de forma paralela:
  ```csharp
  for (int i = 0; i < SingletonBehaviour<GameData>.Instance.PlayerCount; i++)
  {
      int heroRoleId = SingletonBehaviour<GameData>.Instance.GetHeroRoleId(i);
      int num = Mathf.Max(0, SingletonBehaviour<GameData>.Instance.GetAvailableXP(i, heroRoleId));
      SingletonBehaviour<GameData>.Instance.SetAvailableXP(i, heroRoleId, num + XP.Value);
  }
  ```
  Isso já funciona dinamicamente para qualquer número de jogadores sem restrições em nível de código (desde que a estrutura do SaveGame suporte o índice de jogador).

### 2. Restrição de Unicidade de Papéis (Roles) no Acampamento (`UIRestScene.cs`)
* **Lógica**: Heróis não podem escolher um papel/função que já esteja ocupado por outro jogador da party.
* **Mapeamento**: Durante a seleção de papéis no acampamento, o jogo desabilita botões de papéis já selecionados:
  ```csharp
  for (int l = 0; l < SingletonBehaviour<GameData>.Instance.PlayerCount; l++)
  {
      if (SingletonBehaviour<GameData>.Instance.GetHeroRoleId(l) == HeroRoles[j].Model.Id)
      {
          HeroRoles[j].RoleButton.isEnabled = false;
      }
  }
  ```
  * **Comportamento com > 5 jogadores**: O loop roda corretamente de `0` até `PlayerCount`. No entanto, se o número de jogadores for maior que 5, e a quantidade de papéis (roles) disponíveis no jogo for limitada, pode haver escassez de papéis para selecionar, forçando os jogadores a ter todos os papéis principais ocupados.

### 3. Restrição de Unicidade de Habilidades de Papel (`UIRestScene.cs`)
* **Lógica**: Uma habilidade específica de um papel só pode ser aprendida por um único herói na party por vez.
* **Mapeamento**:
  ```csharp
  if (!SkillViews[j].IsLearned)
  {
      for (int k = 0; k < SingletonBehaviour<GameData>.Instance.PlayerCount; k++)
      {
          if (k != _curSelectedHero.Index && SingletonBehaviour<GameData>.Instance.GetSkillIds(k).Contains(skillModel.Id))
          {
              SkillViews[j].IsAvailable = false;
              break;
          }
      }
  }
  ```
  * **Comportamento**: A verificação é dinâmica e escala automaticamente com a quantidade de jogadores.

### 4. Concessão do Título "Word-Wielder" (`UIRestScene.cs`)
* **Lógica**: O título "Word-Wielder" (ID 5) é concedido a um herói se ele desbloquear pelo menos 4 de um conjunto de 5 habilidades específicas.
* **Mapeamento**: O jogo faz a varredura em `PlayerCount` para validar o avanço de cada herói:
  ```csharp
  for (int i = 0; i < SingletonBehaviour<GameData>.Instance.PlayerCount; i++)
  {
      if (SingletonBehaviour<GameData>.Instance.GetUnlockedTitleIds(i).Contains(5))
      {
          // Já desbloqueado por alguém da party
          break;
      }
      List<int> skillIds = SingletonBehaviour<GameData>.Instance.GetSkillIds(i);
      int num = 0;
      if (skillIds.Contains(20)) { num++; }
      if (skillIds.Contains(30)) { num++; }
      if (skillIds.Contains(41)) { num++; }
      if (skillIds.Contains(52)) { num++; }
      if (skillIds.Contains(63)) { num++; }
      if (num >= 4)
      {
          result = i;
      }
  }
  ```
  * **Comportamento**: A validação corre até `PlayerCount` e não possui arrays fixos, escalando perfeitamente.

## Consequências
1. A concessão e validação de XP, papéis, habilidades e títulos já são codificadas de forma a iterar sobre o `PlayerCount` dinâmico.
2. Com 6 ou 7 jogadores ativos, a restrição de papéis únicos exigirá que os jogadores possuam expansões ativas do jogo (DLCs/Produtos registrados) para que haja uma variedade maior de papéis e cartas de habilidades exclusivas disponíveis na biblioteca, evitando bloqueios na tela de seleção de papéis devido a falta de opções.
