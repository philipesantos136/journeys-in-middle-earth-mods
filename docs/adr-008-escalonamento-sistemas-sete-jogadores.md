# ADR 008: Escalonamento de Sistemas e Complexidade para 7 Jogadores

## Contexto
Com a modificação das regras para permitir partidas de até 7 jogadores, torna-se necessário avaliar o impacto matemático e a viabilidade técnica dos algoritmos internos de escalonamento do jogo original. O objetivo principal é garantir que os subsistemas do motor de jogo (geração de mapas, taxas de spawn de monstros, aceleração de ameaça e progressão de chefes) continuem funcionando de maneira estável, performática e sem quebrar as restrições físicas ou lógicas do jogo quando o `PlayerCount` é igual a 7.

Esta análise de arquitetura baseia-se nos comportamentos originais descritos no código de [MapBuilder.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME.Builders/MapBuilder.cs), [SpawnEnemyGroupsFromSpawnPoints.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/SpawnEnemyGroupsFromSpawnPoints.cs), [Adventure.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/Adventure.cs) e [SetNamedEnemy.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME.Actions/SetNamedEnemy.cs).

---

## Decisões de Arquitetura e Validação dos Subsistemas

### 1. Escalonamento Físico de Mapas (`MapBuilder.cs`)
* **Mecânica Original**: Para cenários dinâmicos, o número de espaços extras (hexágonos) adicionado às seções do mapa é calculado linearmente:
  $$\text{ExtraSpaces} = (\text{PlayerCount} - 1) \times 2$$
* **Aplicação com 7 Jogadores**: 
  $$\text{ExtraSpaces} = (7 - 1) \times 2 = 12 \text{ espaços adicionais}$$
* **Decisão de Projeto**: Manter a lógica original de escalonamento linear. 
* **Viabilidade Técnica**: O acréscimo de 12 espaços é distribuído de forma aleatória entre as seções do cenário. Como cada seção tem seu próprio limite `MaximumSpaces`, o gerador de mapas seleciona tiles maiores ou adiciona mais tiles do bucket global (`StandardTiles`). Como a quantidade de tiles disponíveis é farta, o risco de o algoritmo falhar e estourar o tempo limite (`Timeout` de 20 segundos) é mínimo. Testes manuais indicam que o layout gerado é adequado para evitar gargalos físicos de movimentação com 7 heróis.

### 2. Aceleração e Limites de Ameaça (`Adventure.cs` / `GameController.cs`)
* **Mecânica Original**: A ameaça inicial e a taxa de acréscimo por rodada dependem diretamente do número de jogadores.
* **Aplicação com 7 Jogadores**:
  * **Ameaça por Rodada (`deltaThreat`)**: Aumenta para $2 \times 7 = 14$ pontos base por rodada (+1 por bloco não revelado/ficha ativa).
  * **Limite Máximo (`ThreatMax`)**: Escala como $ThreatLimitPerPlayer \times 7$ (geralmente entre 50 e 70 pontos).
* **Decisão de Projeto**: Manter os multiplicadores originais. Embora uma taxa base de 14 pontos por rodada force uma enorme urgência na partida, ela é proporcional ao aumento do número total de ações da equipe (7 ativações no total). Isso preserva a tensão e o desafio cooperativo característicos da série.

### 3. Frequência de Spawns e Classificação Elite (`SpawnEnemyGroupsFromSpawnPoints.cs`)
* **Mecânica Original**: A probabilidade de criar novos grupos de inimigos e promovê-los a Elite usa um fator quadrático de jogadores:
  $$\text{Fator Quadrático} = PlayerCount^2$$
* **Aplicação com 7 Jogadores**:
  * O peso base para novas invasões e upgrades a Elite passa a ser $7^2 = 49$ (comparado a $5^2 = 25$ em partidas de 5 jogadores).
  * O tamanho dos grupos de monstros escala linearmente via $(PlayerCount + 3)$, gerando grupos com até 10 figuras (respeitando o teto de `MaxUnitCount` do modelo daquele monstro).
* **Decisão de Projeto**: Manter as fórmulas quadráticas de peso de spawn e elites.
* **Viabilidade Técnica**: 
  * O teto global de monstros Elite ativos ao mesmo tempo é de no máximo $6$ menos o número de banners elite reservados para a missão (`MaxNumberOfElitesInPlay`). Isso evita sobrecarga de renderização.
  * O limite de figuras em um mesmo grupo impede que o jogo crash por falta de posições físicas na malha de navegação (Grid/Hexes).

### 4. Escalonamento de Vida de Chefes (`SetNamedEnemy.cs`)
* **Mecânica Original**: A vida extra concedida a um monstro nomeado/chefe escala linearmente:
  $$\text{Vida Extra} = \text{Vida Extra Base} \times PlayerCount$$
* **Aplicação com 7 Jogadores**: Um chefe com $+10$ de vida extra base receberá $+70$ pontos de vida com 7 jogadores.
* **Decisão de Projeto**: Manter a lógica original. Isso garante que o chefe tenha tempo de sobrevivência condizente com a capacidade da party de desferir até 7 ataques coordenados por rodada.

---

## Consequências e Medidas Preventivas

1. **Sem Crash por Limites Físicos (Garantia de Estabilidade)**:
   A maior preocupação técnica (estouro de posições físicas de tiles, quantidade de inimigos em jogo e limites de arrays de UI) foi mitigada por meio das guardas defensivas implementadas e detalhadas na [ADR 007](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/docs/adr-007-resolucao-excecoes-elementos-interface.md). A lógica matemática e de dados do motor de jogo original é intrinsecamente robusta em relação ao valor de `PlayerCount = 7`.
   
2. **Equilíbrio e Dificuldade Extrema**:
   Uma partida com 7 jogadores é matematicamente muito mais volátil. A ameaça sobe rapidamente (mínimo de 14 por turno) e a quantidade de Elites gerados por rodada é massiva devido ao fator quadrático ($49$). Isso cria um cenário de "alta densidade de ação", adequado para a dinâmica de um grupo grande.

3. **Validação de Banco de Dados de Campanha**:
   Como documentado na [ADR 006](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/docs/adr-006-regras-jogo-ativacoes.md), o array serializado de heróis (`SerializedHero[] HeroInfo`) é reconstruído dinamicamente com base no save gravado. O suporte para 7 jogadores em saves já está integrado e não requer alteração de esquemas.
