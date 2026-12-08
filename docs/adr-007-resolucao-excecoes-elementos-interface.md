# ADR 007: Resolução de Exceções por Limites de Array em Modificações de Interface (7 Jogadores)

## Contexto
Durante a implementação da expansão para 7 jogadores, foram detectados bugs onde certas interações de mapa (como clicar em fichas de busca/tokens no cenário) impediam a abertura das caixas de diálogo e caixas de texto correspondentes. 

Após análise de logs e depuração dos arquivos modificados em comparação com a compilação limpa, identificou-se que alterações introduzidas nos métodos de expansão dinâmica de arrays de UI disparavam exceções silenciosas do tipo `IndexOutOfRangeException`. Essas exceções interrompiam a execução das máquinas de estado (PlayMaker FSM) anexadas aos objetos, quebrando o fluxo de interação com o cenário.

## Análise e Causa Raiz

### 1. Mensagens de Popup e Escolha de Jogador (`MessageButtonController.cs`)
* **Problema**: O método `InitializePlayerSelect` é responsável por configurar diálogos de popup que envolvem a seleção de um jogador da equipe. Nas modificações para 7 jogadores, a expansão do array `_buttonsPlayerChoice` era efetuada duplicando o último botão existente:
  ```csharp
  int currentLength = _buttonsPlayerChoice.Length;
  GameObject templateGo = _buttonsPlayerChoice[currentLength - 1].gameObject;
  ```
* **Causa Raiz**: O prefab genérico `MessagePopup` é reutilizado por diversos tipos de diálogos do jogo, incluindo a confirmação simples de ações (Sim/Não) disparada ao interagir com fichas de busca. Nesses diálogos comuns, o array de botões de escolha de jogador `_buttonsPlayerChoice` é serializado como vazio (comprimento `0`).
* **Consequência**: A tentativa de acessar `_buttonsPlayerChoice[currentLength - 1]` resultava em um acesso ao índice `-1`, causando um crash instantâneo na inicialização do popup e travando a abertura da caixa de texto correspondente.

### 2. Outras Telas de UI com Expansão Dinâmica
A mesma fragilidade de acesso ao índice `-1` (`currentLength - 1` sem validação de array vazio) estava presente em outros métodos de expansão de layout em tempo de execução:
* Retratos dos slots de salvamento em `SaveSlot.cs` (`HeroImages`).
* Slots de visualização geral dos itens iniciais em `StartingItemController.cs` (`OverviewItems`).
* Ícones, retratos e inventários da tela de menu em `UIHeroMenuDialog.cs` (`HeroIcons`, `HeroPortraits`, `Items_HeroInventory`).
* Telas de visualização, ícones e inventários da fase de acampamento em `UIRestScene.cs` (`HeroViews`, `HeroIcons`, `Items_HeroInventory`).

Se em algum momento da campanha um desses componentes estivesse vazio ou inativo por limitações de estado do jogo, a inicialização correspondente falharia silenciosamente com `IndexOutOfRangeException` ou `ArgumentOutOfRangeException`.

## Decisões de Arquitetura e Implementação

Para restabelecer a estabilidade e assegurar a robustez do mod frente a todas as variantes de prefabs do jogo, adotou-se o princípio de **Validação e Guarda Defensiva Extrema** em todos os métodos de mutação de arrays/coleções:

### 1. Correção no Controlador de Diálogos (`MessageButtonController.cs`)
Implementação de cláusula de guarda robusta em `ExpandButtonsPlayerChoice`:
```csharp
private void ExpandButtonsPlayerChoice()
{
    // Aborta com segurança se o array não contiver elementos para clonagem
    if (_buttonsPlayerChoice == null || _buttonsPlayerChoice.Length == 0 || _buttonsPlayerChoice.Length >= 7)
    {
        return;
    }
    ...
}
```
Além disso, no método `InitializePlayerSelect`, o laço de ativação de botões foi ajustado com verificação de limites em relação ao comprimento do array de texturas recebido, prevenindo outros potenciais crashes caso a equipe possua menos que 7 jogadores:
```csharp
for (int i = 0; i < _buttonsPlayerChoice.Length; i++)
{
    bool hasTexture = i < playerTextures.Length && playerTextures[i] != null;
    _buttonsPlayerChoice[i].gameObject.SetActive(hasTexture);
    ...
}
```

### 2. Padronização de Cláusulas de Guarda na Interface
Todas as rotinas que utilizam clonagem de templates visuais via código C# em runtime foram protegidas de forma análoga:
* **`StartingItemController.cs`**:
  ```csharp
  if (OverviewItems == null || OverviewItems.Length == 0 || OverviewItems.Length >= 7) return;
  ```
* **`SaveSlot.cs`**:
  ```csharp
  if (HeroImages == null || HeroImages.Length == 0 || HeroImages.Length >= 7) return;
  ```
* **`UIHeroMenuDialog.cs`**:
  ```csharp
  if (HeroIcons == null || HeroIcons.Length == 0 || HeroIcons.Length >= 7) return;
  if (HeroPortraits == null || HeroPortraits.Length == 0 || HeroPortraits.Length >= 7) return;
  if (Items_HeroInventory == null || Items_HeroInventory.Count == 0 || Items_HeroInventory.Count >= 21) return;
  ```
* **`UIRestScene.cs`**:
  ```csharp
  if (HeroViews == null || HeroViews.Length == 0 || HeroViews.Length >= 7) return;
  if (HeroIcons == null || HeroIcons.Length == 0 || HeroIcons.Length >= 7) return;
  if (Items_HeroInventory == null || Items_HeroInventory.Length == 0 || Items_HeroInventory.Length >= 21) return;
  ```

## Conclusão e Testes de Regressão
Com a proteção defensiva, o comportamento dos popups genéricos e diálogos de confirmação (confirm/cancel) foi normalizado, permitindo que o jogo abra normalmente caixas de diálogo ao clicar em tokens do mapa. A expansão dinâmica continua operante e segura para os cenários onde a UI de escolha de jogador é efetivamente requisitada por equipes de até 7 heróis.
