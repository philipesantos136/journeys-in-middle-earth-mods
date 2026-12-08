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

## Consequências
* **Padronização de Conteúdo Customizado**: Facilita a criação de mapas customizados (ADR 013), permitindo que modders configurem novos capítulos apontando para os IDs corretos e reaproveitando os prefabs de tiles originais com a garantia de que as mecânicas de encontro (como buscas urbanas) funcionarão corretamente.
* **Segurança de Referências**: Impede que eventos baseados em traits específicos quebrem em runtime devido a discrepâncias entre as propriedades visuais 3D e a lógica mapeada por código.
