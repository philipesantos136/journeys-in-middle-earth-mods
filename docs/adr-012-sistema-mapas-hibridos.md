# ADR 012: Arquitetura para Mapas Híbridos (Jornada/Batalha) com Navegação e Divisão de Jogadores

## Status
Proposto (Estudo de Viabilidade Técnica e Design de Interface)

## Contexto
No jogo original *Journeys in Middle-earth* (JiME), as aventuras são estritamente divididas por tipo em `AdventureModel.Type`: ou são mapas de Jornada (`AdventureTypes.Normal`, que geram tiles hexágonos) ou mapas de Batalha (`AdventureTypes.Battleboard`, que utilizam grids retangulares simplificados). 

Como parte da customização avançada de regras do jogo, identificou-se a necessidade de criar cenários **híbridos**. Um exemplo clássico seria uma party de heróis (com suporte a até 7 jogadores, conforme ADR 008) explorando um mapa de jornada externo que contém uma casa (simulada por um token de busca/ação). Ao interagir com este token, alguns heróis entram na casa (sendo "teleportados" para um mapa de batalha interno que simula o interior da casa com eventos específicos), enquanto outros heróis permanecem do lado de fora combatendo ameaças no mapa de jornada.

Este documento analisa a viabilidade técnica no motor de jogo descompilado e propõe a arquitetura de UI, câmera e lógica para botões de navegação que permitam alternar entre as duas visões.

---

## Desafios Técnicos na Engine Original (Unity / NGUI / PlayMaker)

### 1. Limitação Binária de Tipos de Aventura (`AdventureModel`)
Atualmente, as classes `Adventure`, `LevelLoader` e `GameController` operam sob uma lógica mutualmente exclusiva:
```csharp
// Em Adventure.cs
if (Type == AdventureTypes.Normal) {
    // Inicializa trilha de áudio de jornada, ativa CameraWorld
} else {
    // Inicializa trilha de áudio de batalha, ativa CameraBattleboard
}
```
Para suportar o mapa híbrido, a engine original precisa ser modificada para admitir um novo tipo `AdventureTypes.Hybrid`, permitindo que ambos os subsistemas coexistam na mesma sessão.

### 2. Ciclo de Carregamento de Cenas Additivas (`LevelLoader.cs`)
No método `CoroutineHotload` e similares, ao carregar um jogo, a engine descarrega cenas do tipo oposto:
```csharp
UnloadScene(Scene.Tiles); // Descarrega Journey
UnloadScene(Scene.Battleboard_Forest); // Descarrega Battleboard
```
Para o modo híbrido, a cena `Scene.Tiles` e a cena de Battleboard correspondente (ex: `Scene.Battleboard_Town`) precisam ser carregadas e mantidas ativas **em paralelo** na memória do Unity.

### 3. Gerenciamento de Câmeras e Input do Mouse (`GameController.cs` / `UICamera`)
A classe `GameController` expõe `CurrentCamera`, que decide qual câmera controla o zoom e a movimentação:
```csharp
public CameraController CurrentCamera {
    get {
        if (!(_currentAdventure != null) || _currentAdventure.Type != AdventureTypes.Battleboard) {
            return CameraWorld;
        }
        return CameraBattleboard;
    }
}
```
Além disso, em `Adventure.BeginAdventure`:
```csharp
UICamera.fallThrough = ((Type == AdventureTypes.Normal) ? CameraWorld.gameObject : CameraBattleboard.gameObject);
```
Se a tela de UI não for alternada corretamente, os cliques do mouse/toques em tokens de um mapa serão processados pela câmera do outro mapa, gerando bugs de raycast ou enviando eventos de clique incorretamente para tokens ocultos.

### 4. Rastreamento Inexistente de Posição de Heróis no App
Um fator crítico mapeado em `SerializedHero.cs` e `Hero.cs` é que **o aplicativo digital não sabe em qual tile/espaço os heróis estão fisicamente**. A movimentação e posicionamento dos heróis são controlados inteiramente de forma física pelos jogadores sobre a mesa.
* **Implicação**: A "teleportação" de heróis para o mapa interno é um evento puramente narrativo no app (o app diz quais heróis entram e inicializa o mapa interno). Os jogadores movem fisicamente suas miniaturas para o tabuleiro de batalha ao lado. 
* **Necessidade**: Como o app não sabe quem está onde, a interface precisa dar total liberdade para os jogadores visualizarem qualquer um dos mapas a qualquer momento, exigindo botões de navegação claros na interface gráfica (HUD).

---

## Solução Arquitetural Proposta

```mermaid
graph TD
    A[AdventureTypes.Hybrid] --> B[LevelLoader: Carrega Tiles + Battleboard simultaneamente]
    B --> C[GameController: Inicializa CameraWorld + CameraBattleboard]
    C --> D[HUD: PainelGame ativa Botões de Toggle de Visão]
    D -->|Click: Mapa Externo| E[SwitchActiveView JourneyMap]
    D -->|Click: Mapa Interno| F[SwitchActiveView BattleMap]
    E --> G[Ativa CameraWorld / Desativa CameraBattleboard / Redireciona UICamera.fallThrough]
    F --> H[Ativa CameraBattleboard / Desativa CameraWorld / Redireciona UICamera.fallThrough]
```

### 1. Extensão de Estados de Visualização (`GameController.cs`)
Introduziremos um estado na classe `GameController` para controlar a visualização ativa na tela do jogador:

```csharp
public enum ActiveViewType
{
    JourneyMap, // Mapa de Jornada (Externo)
    BattleMap   // Mapa de Batalha/Interior (Interno)
}

public class GameController : SingletonBehaviour<GameController>
{
    // ... campos existentes ...
    
    private ActiveViewType _currentActiveView = ActiveViewType.JourneyMap;
    
    public ActiveViewType CurrentActiveView => _currentActiveView;

    public CameraController CurrentCamera
    {
        get
        {
            if (_currentAdventure != null && _currentAdventure.Type == AdventureTypes.Hybrid)
            {
                return (_currentActiveView == ActiveViewType.BattleMap) ? CameraBattleboard : CameraWorld;
            }
            // Fallback original
            return (!(_currentAdventure != null) || _currentAdventure.Type != AdventureTypes.Battleboard) ? CameraWorld : CameraBattleboard;
        }
    }

    public void SwitchActiveView(ActiveViewType newView)
    {
        if (_currentAdventure == null || _currentAdventure.Type != AdventureTypes.Hybrid) return;
        
        _currentActiveView = newView;

        // Desativa a renderização e o áudio espacial da câmera inativa
        CameraWorld.gameObject.SetActive(newView == ActiveViewType.JourneyMap);
        CameraBattleboard.gameObject.SetActive(newView == ActiveViewType.BattleMap);

        // Atualiza o roteador do NGUI para capturar cliques na tela correta
        UICamera.fallThrough = (newView == ActiveViewType.JourneyMap) ? CameraWorld.gameObject : CameraBattleboard.gameObject;

        // Notifica o HUD de que a visualização mudou
        if (UI_Game.IsValid())
        {
            UI_Game.Instance.OnActiveViewChanged(newView);
        }
    }
}
```

### 2. Implementação dos Botões de Navegação na UI (`UI_Game.cs` / `PanelGame`)
Adicionaremos dois botões no HUD do `PanelGame` (que fica ativo durante a fase de aventura). Esses botões usarão componentes NGUI padrão (`UIButton`) posicionados abaixo ou ao lado do medidor de ameaça (`ThreatMeter`).

* **Botão "Mapa Externo" (`ButtonViewJourney`)**: Alterna para a câmera do mapa de jornada.
* **Botão "Mapa Interno" (`ButtonViewBattle`)**: Alterna para a câmera do mapa de batalha (a casa).

#### Modificações de UI em `UI_Game.cs`:
```csharp
[Header("Hybrid Map Navigation")]
public GameObject NavigationContainer; // Container que agrupa os botões de navegação
public UIButton ButtonViewJourney;
public UIButton ButtonViewBattle;
public UISprite SpriteJourneyNotificationAlert; // Pequeno indicador visual de que há eventos pendentes
public UISprite SpriteBattleNotificationAlert;

public void InitializeHybridNavigation()
{
    if (SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Hybrid)
    {
        NavigationContainer.SetActive(true);
        UpdateButtonStates();
    }
    else
    {
        NavigationContainer.SetActive(false);
    }
}

public void OnViewJourneyClicked()
{
    if (SingletonBehaviour<GameController>.Instance.IsShowingMessage()) return;
    SingletonBehaviour<GameController>.Instance.SwitchActiveView(ActiveViewType.JourneyMap);
}

public void OnViewBattleClicked()
{
    if (SingletonBehaviour<GameController>.Instance.IsShowingMessage()) return;
    SingletonBehaviour<GameController>.Instance.SwitchActiveView(ActiveViewType.ActiveViewType.BattleMap);
}

public void OnActiveViewChanged(ActiveViewType activeView)
{
    UpdateButtonStates();
}

private void UpdateButtonStates()
{
    var currentView = SingletonBehaviour<GameController>.Instance.CurrentActiveView;
    // Destaca visualmente o botão do mapa ativo
    ButtonViewJourney.defaultColor = (currentView == ActiveViewType.JourneyMap) ? Color.yellow : Color.white;
    ButtonViewBattle.defaultColor = (currentView == ActiveViewType.BattleMap) ? Color.yellow : Color.white;
    
    // Atualiza estado do NGUI
    ButtonViewJourney.UpdateColor(true);
    ButtonViewBattle.UpdateColor(true);
}
```

### 3. Lógica de Teletransporte via PlayMaker FSM
Quando o herói interagir com o token de busca (porta da casa) no mapa de jornada:
1. O PlayMaker FSM daquele nó dispara o evento `"NODE CLICKED"`.
2. Um diálogo de múltipla escolha ou confirmação pergunta: *"Deseja que heróis entrem na casa?"*.
3. Um script customizado (PlayMaker Action) `ActionRevealBattleboard` é executado:
   * Carrega a estrutura física do battleboard interno na cena (se já não estiver revelada).
   * Define que o Battleboard ativo para aquela aventura está acessível.
   * Executa `GameController.Instance.SwitchActiveView(ActiveViewType.BattleMap)` para focar a câmera automaticamente na parte interna, sinalizando que a transição ocorreu.
   * Apresenta os eventos internos (diálogos, testes de atributo, spawns de monstros no grid).
4. O app exibe uma mensagem instrutiva: *"Mova as miniaturas dos heróis que entraram para o Tabuleiro de Batalha correspondente."*

### 4. Controle de Fases e Ativações de Inimigos
Durante a Fase das Sombras, o app gerencia a ativação de todos os monstros em jogo (tanto os que estão fora na jornada quanto os que estão dentro da casa no battleboard).
* **Foco Automático de Câmera**: Quando o app ativa um grupo de inimigos (ex: Orcs do lado de fora, ou uma Aranha dentro da casa), ele deve mover a câmera automaticamente para o mapa correspondente.
  * Modificação em `EnemyGroup.Activation` ou similar: antes de exibir a mensagem de ataque do monstro, invocar `GameController.Instance.SwitchActiveView()` passando o tipo de mapa correto com base na propriedade `SpaceStart` (verificando se o espaço pertence ao mapa de jornada ou ao battleboard).
* **Alertas Visuais na UI**: Se um combate ocorre no mapa interno enquanto o jogador está visualizando o mapa externo, o indicador `SpriteBattleNotificationAlert` piscará no HUD, alertando os jogadores de que há atividade pendente do outro lado.

---

## Mitigação de Falhas e Robustez (Regras de UI para 7 Jogadores)
Conforme documentado na **ADR 007**, qualquer modificação dinâmica de interface para acomodar 7 jogadores deve seguir cláusulas de guarda rígidas:
* **Prevenção de IndexOutOfRangeException**: A inicialização dos popups de seleção de heróis que decidem quem entra na casa deve assegurar que o array de botões de escolha (`_buttonsPlayerChoice`) tenha sua validação de tamanho de array ativa (máximo de 7 botões, abortando se for 0).
* **Persistência**: O estado de visualização `CurrentActiveView` não precisa ser serializado no save JSON (`SerializedGame`), pois é apenas um estado visual da sessão. No entanto, as informações de quais monstros e tokens do Battleboard interno estão ativos devem ser salvas normalmente no dicionário de nós (`SavedNode` / `FsmSerializer`).

## Consequências

### Prós:
* **Mecânica Inovadora**: Cria cenários ricos de infiltração, resgate, ou defesa de pontos enquanto o resto do grupo lida com hordas externas.
* **Integridade Visual**: Permite alternar rapidamente as câmeras 3D sem necessidade de recarregar recursos do zero ou travar o fluxo com telas de loading.
* **Navegação Intuitiva**: Os botões na interface dão aos jogadores controle imediato do tabuleiro físico digitalizado.

### Contras / Riscos:
* **Aumento do Espaço de Memória**: Manter as malhas de navegação e prefabs 3D de tiles hexágonos e do battleboard simultaneamente na memória requer mais recursos do sistema (resolvido facilmente em PCs modernos).
* **Volatilidade de Ameaça**: A ameaça por rodada (que escala com os 7 jogadores) continuará subindo no teto global, forçando os heróis internos a agirem rápido.
