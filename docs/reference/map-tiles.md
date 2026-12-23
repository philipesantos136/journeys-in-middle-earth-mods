# Referência: Catálogo e Mapeamento de Tiles de Mapa e Cenários (De-Para)

## Status
Aprovado (Mapeamento Técnico da Engine)

## Contexto
No jogo digital complementar de *Journeys in Middle-earth* (JiME), as aventuras narrativas físicas que ocorrem no tabuleiro de mesa precisam ser sincronizadas logicamente com o estado digital do aplicativo. Isso exige que o aplicativo reconheça as peças físicas de papelão (los **Tiles de Mapa**) que os jogadores posicionam na mesa e saiba quais elementos narrativos e de jogabilidade (como vilas, florestas, rios, ruínas) estão presentes em cada ponto.

Este documento formaliza a arquitetura de "de-para" (mapeamento) dos tiles e cenários de aventura, detalhando as classes, atributos, correspondência de enums e o fluxo de dados em runtime.

---

## Mapeamento Técnico de Tiles (De-Para Lógico)

A peça física de papelão do jogo de tabuleiro é mapeada no código através de uma combinação de metadados binários (`TileModel`) e componentes de cena (`TileSpace` e `HexCoordinates`).

```mermaid
classDiagram
    class TileModel {
        +string Id "Ex: 101A, 203B"
        +string OtherSideId "Ex: 101B"
        +TileSet Set
        +RuntimeTexture Image
        +int HashId
    }
    class Tile {
        +TileModel Model
        +TileSpace[] Spaces
        +HexCoordinates[] Hexes
        +Edge[] Edges
        +bool IsExplored
    }
    class TileSpace {
        +Tile Tile
        +SpaceTraits Traits
        +List~TileSpace~ ConnectedSpaces
        +bool HasDarkness
        +bool MeetsRequirements()
    }
    Tile --> TileModel : usa
    Tile --> TileSpace : contém
```

### 1. Identificação Física vs. Digital (IDs de Peças)
Cada peça de mapa física possui uma identificação impressa (um número e uma letra indicando o lado, ex: **101A** e **101B**).
* **ID do Modelo (`TileModel.Id`)**: Uma string que corresponde exatamente ao código impresso na peça física.
* **ID do Lado Oposto (`TileModel.OtherSideId`)**: Aponta para o ID correspondente ao girar a peça (ex: o `OtherSideId` do modelo `101A` é `101B`).
* **Hash (`HashId`/`OtherSideHashId`)**: Gerado a partir do hash string do ID para otimização de busca rápida em dicionários estruturados de salvamento (`s_allTiles`).

### 2. Atributos Globais da Peça (`TileSet`)
O tipo global do terreno representado pelo tile inteiro é configurado na propriedade `TileModel.Set` via flags binárias ([TileSet.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/TileSet.cs)):
* `City` (Valor: `4`): Define que o tile representa total ou parcialmente uma vila, vilarejo ou cidade.
* `Wilderness` (Valor: `0x20`): Áreas selvagens de floresta, planícies ou montanhas.
* `Cave` (Valor: `2`): Cavernas ou passagens subterrâneas.
* `Ruin` (Valor: `8`): Ruínas antigas.
* `WaterEdge` (Valor: `0x10`): Beira-mar ou margens de rios.

### 3. Atributos Locais por Área/Zona (`SpaceTraits`)
Como um único tile cartonado físico pode conter múltiplos tipos de terreno em espaços vizinhos (por exemplo, um rio cortando uma floresta ao lado de uma vila), o jogo mapeia cada zona de clique através de `TileSpace.Traits` usando flags ([SpaceTraits.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/SpaceTraits.cs)):
* `City` (Valor: `0x10`): Identifica a zona específica do espaço como uma **vila / assentamento urbano**.
* `Structure` (Valor: `0x40`): Identifica a presença de um **prédio / casa / estrutura** que pode ser adentrada.
* `Wooded` (Valor: `4`): Área de floresta ou bosque.
* `Water` (Valor: `0x20`): Espaço intransponível de água.
* `Ruin` (Valor: `1`): Presença de destroços ou ruínas arqueológicas.
* `Elevation` (Valor: `0x80`): Colinas e terrenos elevados que impactam a linha de visão.

---

## Mapeamento de Cenários/Mapas de Aventura (De-Para Cenas)

Cada capítulo de campanha é mapeado em um `AdventureModel` ([AdventureModel.cs](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/AdventureModel.cs)), que dita o tipo de tabuleiro e qual cena do Unity será instanciada em paralelo.

### 1. Tipo de Tabuleiro (`AdventureModel.Type`)
O jogo realiza o roteamento da cena com base no tipo:
* `AdventureTypes.Normal`: Mapa de Jornada procedural estruturado com tiles hexagonais 3D. Carrega a cena `Scene.Tiles`.
* `AdventureTypes.Battleboard`: Mapa de Batalha de grid tático retangular fixo. Carrega uma cena de ambiente específica conforme a skin.

### 2. De-Para de Skins de Grid de Batalha (Mapas de Batalha)
Quando o cenário é um mapa de batalha, o aplicativo converte a skin (`BattleboardSkins`) configurada no `AdventureModel` para a cena de ambiente 3D correspondente:
* `BattleboardSkins.Town` $\rightarrow$ **[Scene.Battleboard_Town](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/AdventureModel.cs#L80)**: Representa o interior de casas, ruas de vilarejos ou tabernas.
* `BattleboardSkins.Quarry` $\rightarrow$ **[Scene.Battleboard_Rock](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/AdventureModel.cs#L79)**: Zonas rochosas, minas ou ravinas.
* `BattleboardSkins.Forest` (ou qualquer outro valor default) $\rightarrow$ **[Scene.Battleboard_Forest](file:///d:/SteamLibrary/steamapps/common/Journeys%20in%20Middle-earth/decompiled/FFG.JIME/AdventureModel.cs#L81)**: Bosques externos, pântanos ou clareiras.

---

## Fluxo de Processamento em Runtime

```mermaid
sequenceDiagram
    participant GameStart as PersistentGameObject
    participant DB as JIME_Database
    participant CollMgr as UserCollectionManager
    participant Builder as MapBuilder

    GameStart->>CollMgr: Initialize(_database)
    Note over CollMgr: Registra campanhas nativas e customizadas
    CollMgr->>DB: Lê Products e Campaigns
    loop Para cada Produto
        loop Para cada TileModel
            CollMgr->>CollMgr: Inicializa TileModel e adiciona em s_allTiles
        end
    end
    Note over Builder: Ao gerar o mapa em runtime
    Builder->>CollMgr: Busca TileModel por ID (ex: "101A")
    Builder->>Builder: Instancia o Prefab físico do Tile e monta vizinhança
```

1. Na inicialização do aplicativo (`PersistentGameObject`), as informações serializadas de todas as expansões são consolidadas a partir do `JIME_Database`.
2. O `UserCollectionManager` indexa todos os tiles disponíveis nos dicionários estáticos `s_allTiles` e `s_ownedTiles` com base no seu `HashId`.
3. Ao carregar um capítulo de campanha, a lógica do prefab da aventura (`AdventureModel.Prefab`) instrui o `MapBuilder` sobre quais tiles instanciar.
4. Quando encontros dinâmicos precisam de espaços com elementos específicos (como uma vila), o sistema executa varreduras condicionais:
   ```csharp
   // Validação em TileSpace.MeetsRequirements()
   if (encounter.RequiredTraits == SpaceTraits.City && this.HasAll(SpaceTraits.City)) {
       // Espaço é elegível para spawnar um aldeão ou evento urbano
   }
   ```

## Catálogo Rural / Vila (Core Set `JME01`) e Densidade Oficial
Para capítulos ambientados em vilas pacíficas ou no Condado (ex.: Capítulo 1 `9901`), filtrar uma lista branca de tiles do jogo base evita cavernas, túmulos, forcas e ruínas sombrias e garante correspondência direta entre a arte física da peça e os encontros narrativos (`runtime/Chapter1Rules.cs`):

| Tile | Espaços | Cena / Arte Oficial (`localization/main/pt`) | Uso no Condado (`9901`) |
| :--- | :--- | :--- | :--- |
| `203A` | 2 | Caminho tortuoso de terra pela floresta | Entrada do Condado (`Start` + pista de Gandalf) |
| `300B` | 3 | Casas bem-conservadas e árvores cuidadas (vila) | Praça / Feira + Vizinhos Fofoqueiros |
| `202A` | 2 | Telhado de palha, hortas e cercas-vivas podadas | Chalé / Jardineiro + Cesta de Mantimentos |
| `207A` | 2 | Riacho e ponte na vegetação | Ponte / Anões Barulhentos + Barril Caído |
| `303A` | 3 | Árvores frutíferas e escadaria na encosta | Pomar / Lobélia + Ori Perdido |
| `302A` | 3 | Colina íngreme com trilha tortuosa | Bolsão / Porta Verde + Atalho pela Cerca |
| `205B` | 2 | Celeiro antigo e pequena doca | Extra `3+` jogadores (`TokenDockPonies` + `TokenBarnWatch`) |
| `304B` | 3 | Beira-rio com flores silvestres | Extra `4+` jogadores (`TokenFlowerPicnic` + `TokenStreamFootprints`) |
| `209B` | 2 | Cabana escondida entre árvores | Extra `5+` jogadores (`TokenCabinChimney` + `TokenCabinDog`) |
| `400A` | 4 | Córrego e encosta verde | Extra `6+` jogadores (`TokenCreekDwarf` + `TokenCartRut`) |
| `204A` | 2 | Encostas entre dois lagos calmos | Extra `7` jogadores (`TokenLakesideFisherman` + `TokenLakesideRumor`) |
| `102A` | 1 | Clareira serena de piquenique | Extra reserva |
| `103A` | 1 | Córrego raso sobre pedras | Extra reserva |

* **Referência de densidade medida nos logs oficiais (`JiME_Data/SavedGames/*/LogA.txt`):**
  * **Mapas de jornada (`Normal`):** ~`1,7` a `2,3` fichas por peça revelada (ex.: `5–8` peças somam `10–18` fichas entre buscas, pessoas e ameaças).
  * **Escalonamento dinâmico no Capítulo 1 (`9901`, `2–7` heróis — mínimo oficial do JiME é 2):**
    * `2` heróis: `6` peças, `11` fichas exteriores (`3` Ameaças), `3` tarefas principais no interior.
    * `3` heróis: `7` peças (`+205B`), `13` fichas exteriores (`4` Ameaças), `3` tarefas principais no interior.
    * `4` heróis: `8` peças (`+304B`), `15` fichas exteriores (`4` Ameaças), `4` tarefas principais (`+Óin e Glóin`) + `1` Ameaça extra (`Nori`) no interior.
    * `5` heróis: `9` peças (`+209B`), `17` fichas exteriores (`5` Ameaças), `4` tarefas principais + `1` Ameaça extra no interior.
    * `6` heróis: `10` peças (`+400A`), `19` fichas exteriores (`5` Ameaças), `5` tarefas principais (`+Bombur`) + `2` Ameaças extras (`Nori`, `Caos no Salão`) no interior.
    * `7` heróis: `11` peças (`+204A`), `21` fichas exteriores (`6` Ameaças), `5` tarefas principais + `2` Ameaças extras no interior.
  * **Tabuleiros de batalha duplos (`Battleboard`):** tipicamente `4–8` terrenos 3D + `1–8` fichas interativas distribuídas entre `Board1` e `Board2` (em Bolsão: `4` terrenos 3D + `5` a `9` fichas interativas escalando com `2–7` heróis).

## Catálogo Capa dos Trolls — Capítulo 2 (`9902`, `JME01 + JME05 + JME08`)
Mapa de jornada grande puro (`AdventureTypes.Normal`, `11–16` peças escalando em `9 + jogadores`, zero colisão de número físico `A/B`), definido em `runtime/Chapter2Rules.cs` com fallback exclusivo `JME01` caso alguma expansão esteja desativada:

| Função / Ato | Peça Principal | Origem | Fallback `JME01` | Uso / Terreno |
| :--- | :--- | :--- | :--- | :--- |
| Início (`Start`) | `203A` | `JME01` | `203A` | Estrada do Leste sob chuva |
| Ponte (`HoarwellBridge`) | `403B` | `JME08` | `207A` | Travessia encharcada (`Terrain_Fog`) |
| Lamaçal (`MudPit`) | `314A` | `JME05` | `101A` | Lodaçal junto ao córrego (`Stream: 2`, conecta com `401A`, `Terrain_Pit`) |
| Acampamento (`RainCamp`) | `307A` | `JME01` | `307A` | Saída de Gandalf (`Terrain_Fire`) |
| Mirante (`WatchHill`) | `306A` | `JME01` | `306A` | Colina para avistar a luz vermelha (`Terrain_Rocks`) |
| Ruínas (`Ruins`) | `201B` | `JME01` | `201B` | Emboscada de bandidos/wargs (`Terrain_Log`) |
| Matagal (`BrambleWoods`) | `309A` | `JME05` | `302A` | Aranha Gigante e pônei (`Terrain_Web`) |
| Sombra (`GloomArnor`) | `401A` | `JME05` | `305A` | Zona sombria opcional (`Hexagon_Darkness`) |
| Cabana (`HiddenCabin`) | `209B` | `JME01` | `209B` | Lenhador sobrevivente e suprimentos |
| Clareira (`TrollClearing`) | `311B` | `JME05` | `304A` | Clareira diante da boca da caverna (`19 Std + 4 Passage + 7 Blocked`), fogueira de Tom, Bert e William (`Terrain_Fire`, `Hexagon_Darkness`) |
| Toca (`TrollCave`) | `212B` | `JME05` | `206A` | Interior subterrâneo da toca (`6 Passage + 16 Blocked`), encaixado diretamente em `311B` (`Terrain_Chest`, `Hexagon_Darkness`) |
| Extra `3p` (`ExtraHollow`) | `318A` | `JME08` | `400A` | Dolina com névoa (`Terrain_Bushes`, `0 Lore`) |
| Extra `4p` (`ExtraDeepWoods`) | `211A` | `JME05` | `208A` | Troncos grossos e orcs (`0 Lore`) |
| Extra `5p` (`ExtraRidge`) | `402A` | `JME05` | `200A` | Cumes escorregadios e wargs (`0 Lore`) |
| Extra `6p` (`ExtraGlade`) | `404A` | `JME08` | `308A` | Clareira de flores e emboscada (`0 Lore`) |
| Extra `7p` (`ExtraBattlefield`) | `320A` | `JME08` | `301A` | Campo de batalha antigo e uruks (`0 Lore`) |

## Catálogo Passagem Alta / Gigantes de Pedra — Capítulo 3 (`9903`, `JME01 + JME05 + JME08`)
Mapa de jornada grande híbrido (`AdventureTypes.Normal`, `11–16` peças escalando em `9 + jogadores`, zero colisão de número físico `A/B`), definido em `runtime/Chapter3Rules.cs` com fallback exclusivo `JME01`:

| Função / Ato | Peça Principal | Origem | Fallback `JME01` | Uso / Terreno |
| :--- | :--- | :--- | :--- | :--- |
| Início (`Start`) | `200A` | `JME01` | `200A` | Vereda pedregosa na encosta |
| Ponte (`StoneBridge`) | `202B` | `JME01` | `202B` | Ponte de pedra sobre corredeiras (`Terrain_Fog`, divisor) |
| Arroio (`RidgeRiver`) | `209A` | `JME01` | `209A` | Arroio gelado na crista (`Stream: 2`, `Terrain_Rocks`) |
| Pináculo (`RazorSpire`) | `311A` | `JME05` | `207A` | Pináculo afiado (`Stream: 2`, conecta com `209A`, `Terrain_Fog`) |
| Paredões (`SteepCrags`) | `402A` | `JME05` | `302A` | Paredões íngremes com teias (`Terrain_Web`) |
| Ventania (`WindSweptRock`) | `201A` | `JME01` | `201A` | Rocha dos Gigantes de Pedra (`Terrain_Rocks`, divisor) |
| Pontes (`RuinedBridges`) | `305B` | `JME01` | `305B` | Passarelas arruinadas (`Terrain_Log`, alvo preferencial de colapso) |
| Estátuas (`StatueRidge`) | `227A` | `JME05` | `304A` | Estátuas antigas na crista (`Hexagon_Darkness`) |
| Enxofre (`SulphurRocks`) | `215A` | `JME05` | `306A` | Fendas fumegantes (`Terrain_Pit`) |
| Abrigo (`ShelterMouth`) | `214B` | `JME05` | `206A` | Boca seca da caverna (`13 Std + 4 Passage + 9 Blocked`, `Terrain_Fire`) |
| Rachadura (`GoblinCrack`) | `213B` | `JME05` | `208A` | Fundo escuro da caverna (`16 Blocked + 6 Passage`), encaixado em `214B` (`Terrain_Fire`, `Hexagon_Darkness`) |
| Extra `3p` (`ExtraHighPass`) | `403A` | `JME05` | `103A` | Desfiladeiro alto com nascente (`Stream: 2`, `Terrain_Bushes`, `0 Lore`) |
| Extra `4p` (`ExtraCastleRuins`) | `400B` | `JME01` | `400B` | Ruínas da fortaleza (`0 Lore`) |
| Extra `5p` (`ExtraGarrison`) | `226A` | `JME05` | `307A` | Posto de guarnição abandonado (`0 Lore`) |
| Extra `6p` (`ExtraTowerRuins`) | `103B` | `JME01` | `301A` | Torre partida na neblina (`0 Lore`) |
| Extra `7p` (`ExtraMountainLake`) | `308A` | `JME01` | `308A` | Lago sombrio de altitude (`0 Lore`) |

## Topologia Multi-Frente Híbrida e Continuidade Visual (`runtime/MapTopologyRules.cs` + `src/CustomMissionEngine.cs`)
- **Quantidade de frentes:** `2` frentes para mapas de `6–8` peças (Cap. 1 em `2–4` jogadores) e `3` frentes para `9–16` peças (Cap. 1 em `5–7` jogadores e todo o Cap. 2), com fallback automático para `2` caso a geometria de arestas impeça uma 3ª raiz conectada a `Section_0`.
- **Arquitetura híbrida ("nem Y, nem O"):** cada frente forma um cluster regional compacto em múltiplas arestas montável em mesa física, mas uma das frentes é designada como **rota semi-isolada** (priorizando pontes, ruínas ou colinas como portal de entrada e proibindo atalhos cruzados com as demais frentes) e as demais permitem no máximo `1` ligação cruzada, evitando fechar um anel "O" centralizado ao redor do início.
- **Continuidade visual estrita de arestas (`CanEdgesMatchVisually` + `IsWaterwayCorridorBlocked`):** impede que `Blocked` (paredes negras de caverna) toque floresta (`Standard`) ou água (`Stream`/`Water`/`Shore`), restringe `Passage` a `Passage` (`311B <-> 212B` no Cap. 2 e `214B <-> 213B` no Cap. 3), prioriza pareamentos contínuos de água (`314A <-> 401A`, `209A <-> 311A`, `403A`, `207A <-> 303A`, `205B <-> 304B <-> 400A`) e protege corredores abertos nas bocas de rios/pontes (`403B`, `202B`).
- **Imprevisibilidade e pistas visuais dinâmicas:** a frente do objetivo principal (Bolsão no Cap. 1; Clareira/Toca dos Trolls no Cap. 2; Abrigo/Rachadura no Cap. 3) é sorteada por partida com base na `seed`, mantendo ao menos 1 peça sob névoa atrás de cada raiz no turno 1. Após investigações intermediárias bem-sucedidas, o menor caminho BFS indica dinamicamente o próximo marco visual em sépia na rota real até o objetivo (`MapTopologyRules.FindNextLandmarkSectionOnPath` e `GetLandmarkPhraseForTileId`).

## Consequências
* **Padronização de Conteúdo Customizado**: Facilita a criação de mapas customizados (ADR 013), permitindo que modders configurem novos capítulos apontando para os IDs corretos e reaproveitando os prefabs de tiles originais com a garantia de que as mecânicas de encontro (como buscas urbanas) funcionarão corretamente.
* **Segurança de Referências**: Impede que eventos baseados em traits específicos quebrem em runtime devido a discrepâncias entre as propriedades visuais 3D e a lógica mapeada por código.
