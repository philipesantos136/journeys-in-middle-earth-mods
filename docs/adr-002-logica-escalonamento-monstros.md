# ADR 002: Lógica de Escalonamento de Monstros por Quantidade de Jogadores

## Contexto
O objetivo deste documento é mapear e registrar como a lógica dos monstros, geração de ameaça, pontos de inimigos e vida dos chefes escala dinamicamente no jogo baseado no número de jogadores (party size / hero count). 

Esta análise foi feita a partir do código descompilado do jogo em C#.

## Decisão / Arquitetura do Escalonamento

A quantidade de jogadores (`PlayerCount`) atua como o multiplicador primário de dificuldade do jogo, influenciando os seguintes aspectos do comportamento e balanceamento dos monstros:

### 1. Limite e Aceleração de Ameaça (Threat)
A ameaça é o principal cronômetro do jogo, ditando a derrota dos jogadores. O escalonamento de ameaça funciona assim:
* **Limite Máximo de Ameaça (`ThreatMax`)**: 
  * Definido no início de cada aventura em `Adventure.cs`.
  * Se a propriedade `ThreatLimitScaledPerPlayer` da aventura for verdadeira, o limite de ameaça é calculado como `ThreatLimitPerPlayer * PlayerCount`.
  * Caso contrário, utiliza um limite fixo (geralmente `50`).
* **Aumento de Ameaça ao Fim da Rodada (`deltaThreat`)**:
  * Calculado em `GameController.cs:CoroutineEndRound`.
  * A ameaça base gerada a cada rodada é de `2 * PlayerCount` (2 pontos de ameaça por jogador).
  * Adiciona-se `+1` de ameaça para cada Token de Ameaça ativo no mapa.
  * Nas dificuldades **Normal** e **Hard** (em aventuras do tipo mapa normal), adiciona-se `+1` de ameaça para cada seção de bloco visível mas não explorada.

### 2. Pontos de Inimigo (Enemy Points)
O jogo possui um orçamento de pontos (`EnemyPoints`) usado para realizar spawns adicionais e conceder bônus (elites).
* **Geração de Pontos**:
  * Na dificuldade **Hard**, no início da Shadow Phase (fase das sombras), o jogo incrementa a reserva global de pontos com `GameData.GlobalVariables.EnemyPoints += PlayerCount` (1 ponto extra por jogador a cada rodada). Nas dificuldades Normal e Casual (Adventure), isso não ocorre.
* **Limite Máximo Acumulável**:
  * O orçamento de pontos global é limitado a no máximo `5 * PlayerCount`. Isso evita que a IA acumule uma quantidade excessiva de pontos se os jogadores passarem muitas rodadas sem eventos de spawn.

### 3. Balanceamento de Spawn (Tamanho de Grupo e Elites)
Ao gerar monstros (via `SpawnEnemyGroupsFromSpawnPoints.cs` ou `SpawnRandomEnemyGroups.cs`), o jogo calcula pesos probabilísticos para determinar se irá spawnar um novo grupo, adicionar uma figura extra a um grupo existente (aumentar seu tamanho) ou adicionar um bônus (Torná-lo Elite). 

Os cálculos utilizam os seguintes pesos:
* **Base do multiplicador**: `num2 = PlayerCount * PlayerCount` (multiplicador quadrático).
* **Peso para Spawnar Novo Grupo (`num3`)**:
  $$\text{Peso} = \frac{\text{PlayerCount}^2}{\text{Inimigos em Jogo} + \text{Inimigos Pendentes}}$$
  *Garante que, se houver poucos inimigos em jogo, a chance de spawnar novos grupos seja muito alta, escalando quadraticamente com a quantidade de jogadores.*
* **Peso para Conceder Bônus / Elite (`num4`)**:
  $$\text{Peso} = \frac{\text{PlayerCount}^2}{\text{PlayerCount} + \text{Inimigos com Bônus}} \times \text{Model.BonusPref}$$
  *Escala linearmente com a quantidade de jogadores se os bônus forem constantes, aumentando drasticamente a incidência de inimigos Elites em partidas com mais heróis.*
* **Peso para Adicionar Figura / Tamanho do Grupo (`num5`)**:
  $$\text{Peso} = (\text{PlayerCount} + 3) \times \text{Model.FigurePref}$$
  *Escala de forma linear com a quantidade de jogadores.*

#### Consequência do Tamanho do Grupo e Elites:
* **Vida**: Cada figura em um grupo tem sua própria barra de vida completa (baseada em `Model.Health`). Se o grupo tem tamanho 3, os jogadores precisam derrotar 3 figuras separadamente.
* **Dano**: O dano físico e fear infligido no ataque dos monstros é obtido via `EnemyActivationModel.cs:GetDamage(groupSize, dmgType)`. Grupos maiores infligem substancialmente mais dano de acordo com a tabela do modelo de ativação daquele monstro.
* **Bônus (Elite)**: Um inimigo é considerado **Elite** se tiver pelo menos 1 bônus ativo (`IsElite => _activeBonuses.Count > 0`). Os bônus aumentam armor, health, sorcery, dano físico, dano de fear ou adicionam características como Ranged. O máximo de bônus por grupo é 3. O limite de grupos Elite em jogo é `6 - Banners Elites Reservados para a Missão`.

### 4. Escalonamento de Vida de Chefes (Named Enemies)
Para monstros únicos ou chefes configurados pela ação `SetNamedEnemy` do PlayMaker:
* Por padrão (`MultiplyByPlayerCount = true`), a vida extra do chefe é calculada como `ExtraHealth = ExtraHealth.Value * PlayerCount`.
* Portanto, a barra de vida de chefes escala diretamente com o número de jogadores.

### 5. Ativação dos Heróis
O número de ativações que os heróis recebem também é influenciado pela contagem de jogadores:
* Em jogos com **exatamente 2 jogadores**, cada herói recebe `2` ativações iniciais padrão por rodada (`DefaultStartingActivation = 2`).
* Em jogos com 3 ou mais jogadores, os heróis recebem `1` ativação por rodada (`DefaultStartingActivation = 1`).

## Conclusão
O escalonamento de monstros no jogo é extremamente dinâmico e projetado para compensar a superioridade de ação de grupos maiores através de:
1. Progressão de ameaça acelerada.
2. Inimigos que surgem em maior número por grupo (o que aumenta diretamente a vida total do grupo e o dano infligido).
3. Maior probabilidade de monstros surgirem com bônus poderosos (status Elite).
4. Vida de chefes diretamente proporcional à contagem de jogadores.
5. Orçamento de pontos de IA estendido em dificuldades elevadas.
