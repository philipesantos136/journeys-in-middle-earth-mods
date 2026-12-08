# ADR 014: Customização Dinâmica da Tela de Início da Campanha (Cutscene Prologue)

## Status
Aprovado (Implementado)

## Contexto
Ao iniciar a campanha customizada **"Uma Jornada Inesperada"** clicando no botão "Embarcar", o jogo reproduz a cutscene de prólogo clonada da primeira campanha original ("Bones of Arnor"). Isso resultava na exibição de uma ilustração padrão (Elena, a elfa arqueira) e textos descritivos não relacionados aos desafios do primeiro filme do Hobbit. 

Para oferecer uma experiência de imersão autêntica, precisamos customizar a tela de introdução (prologue) para carregar:
1. A mesma arte de capa horizontal de Bilbo Baggins (`Radagast_Assets/custom_campaign_cover.png`) que foi configurada no menu de seleção.
2. Um resumo de prólogo criativo focado nos desafios da aventura do primeiro filme (trolls, Rei Goblin, Gollum, montadores de Warg e o dragão Smaug).

---

## Decisões Técnicas de Arquitetura

### 1. Desacoplamento da Cutscene Original
Anteriormente, o prólogo da nossa campanha de ID `99` referenciava diretamente a instância de `database.Campaigns[0].CutscenePrologue`. Modificar essa instância afetaria a primeira campanha do jogo base.
* **Decisão**: Instanciamos um novo ScriptableObject do tipo `CutsceneModel` dinamicamente em runtime e o atribuímos a `campaign.CutscenePrologue`.
* **Configuração de ID**: Sobrescrescemos o ID privado da nova cutscene para `99001` via reflexão C#.
* **Reaproveitamento de Áudio**: Clonamos a trilha sonora original (`MusicClip`) do prólogo original para manter a ambientação clássica de Middle-earth.

### 2. Vinculação Dinâmica da Textura Customizada
O motor de cutscenes (`CutsceneController.cs`) carrega a imagem em segundo plano a partir de um objeto `RuntimeTexture`.
* **Decisão**: Extraímos a textura (`Texture2D`) criada a partir do arquivo loose no disco (`Radagast_Assets/custom_campaign_cover.png`) e a injetamos no campo privado `_cachedAsset` de um novo objeto `RuntimeTexture` criado em tempo de execução, associando-o ao campo `Texture` do nosso modelo de cutscene.

### 3. Textos e Enredos Customizados via Localização
Registramos novas traduções no interceptador estático da classe `Localization.cs`:
* **`CAMPAIGN_UNEXPECTED_JOURNEY_DESC`**: Atualizado para descrever criativamente os desafios baseados no roteiro do primeiro filme:
  > *"Deixe para trás o conforto e a paz de Bolsão! Sob a liderança de Thorin Escudo de Carvalho e a orientação de Gandalf, embarque em uma busca épica repleta de perigos inimagináveis. Enfrente trolls famintos, escape do Rei Goblin nas profundezas das Montanhas Sombrias, decifre enigmas na escuridão contra Gollum e fuja dos implacáveis montadores de Warg liderados por Azog. O destino de Erebor e o confronto contra o terrível dragão Smaug aguardam aqueles que ousarem seguir esta jornada inesperada!"*
* **`CAMPAIGN_UNEXPECTED_JOURNEY_PROLOGUE_TEXT`**: Define a introdução detalhada exibida na folha de pergaminho da tela inicial da campanha, integrando os elementos da jornada de Bilbo e sua saída de Bolsão.

---

## Consequências

### Prós:
* **Isolamento de Estado**: Alterações no prólogo e textos da campanha customizada não causam efeitos colaterais nas campanhas originais do jogo base.
* **Aspect Ratio**: A arte de capa landscape (`custom_campaign_cover.png`) ajusta-se perfeitamente ao painel de visualização de cutscenes do jogo.
* **Suporte Multi-idioma**: Garante suporte local nativo em Português e Inglês com base na seleção de idioma do usuário.

### Contras:
* Nenhuma desvantagem técnica identificada.
