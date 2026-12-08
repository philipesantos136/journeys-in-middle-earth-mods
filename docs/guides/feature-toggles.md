# Guia: Menu Mods e Feature Toggles

## Objetivo
Padronizar a criação de Feature Toggles no menu **Mods** da tela inicial para que qualquer nova feature (herói, inimigo, campanha ou regra) possa ser ligada e desligada individualmente em runtime.

## Arquivos e Pontos de Entrada
- `runtime/ModPreferences.cs` — Enum `Feature` e persistência via `FFGPlayerPrefs` (`jime_mods.<Feature>`) com `PlayerPrefs.Save()`.
- `src/ModsMenu.cs` — Patch em `StartUpMenuController.Show`, `ButtonsVisibility` e `SlidingElement.SlidingInAnimation` para clonar o botão nativo (`Button_Rules`) no lado direito da tela.
- `src/ModsModal.cs` — Janela modal NGUI clonada de `UIOptionsPage` (`Options_BG`, `z_Darkening`, `Label_Options`, `Toggle_ShowZoomBar`).
- `src/FeatureTogglePatches.cs` — Patches Harmony que aplicam os toggles em runtime (ex.: `UserCollectionManager.GetHeroes`, `HeroSelectController.Initialize`, `OnSelectionSlotSelected`).
- `src/Plugin.cs` — Registra `ModsModal` e inicializa o Harmony.

## Invariantes e Armadilhas Conhecidas
- **Isolamento de eventos NGUI ao clonar:** sempre atribuir uma **nova** `new List<EventDelegate>()` em `UIButton.onClick` e `UIToggle.onChange`, remover `UIEventListener` herdado e destruir `UILocalize` / `SlidingElement` (no modal) / `Sprite_DLC_Available`.
- **Animação do botão no menu:** manter `SlidingElement` no botão **Mods** clonado, iniciar desativado (`SetActive(false)`), sincronizar `ButtonsVisibility` e disparar `SlidingInAnimation(new Vector3(-300f, 0f, 0f), farther)` junto ao `MenuButtons[0]`.
- **Listas e estado em cache:** nunca mutar listas retornadas por `UserCollectionManager.GetHeroes` *in-place*; reiniciar `HeroSelectController._initialized` e `HeroSelectionSlots` quando um toggle de herói mudar entre aberturas.
- **Restauração visual de 5 vs 7 jogadores:** ao desligar `SevenPlayers`, restaurar `Party` para largura `474px`, devolver o deslocamento `+spacingX` nos slots e bloquear seleção acima de 5 heróis.

## Checklist para Adicionar um Novo Feature Toggle
1. Adicionar o novo item em `enum Feature` no arquivo `runtime/ModPreferences.cs`.
2. Clonar uma nova linha de toggle em `ModsModal.cs` (`CreateToggleRow` + atualização em `RefreshToggles`).
3. Implementar o patch condicional em `src/FeatureTogglePatches.cs` consultando `ModPreferences.IsEnabled(Feature.<Novo>)`.
4. Atualizar os testes em `tests/test_mod_preferences.ps1` e `tests/test_mod_menu.ps1` e rodar a suíte antes de compilar.
