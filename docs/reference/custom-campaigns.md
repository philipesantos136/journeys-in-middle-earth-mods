# Referência: Injeção Dinâmica de Campanhas em Runtime

## Objetivo
Documentar como registrar campanhas, aventuras e cutscenes customizadas em memória durante a inicialização do jogo, sem alterar os bancos de dados proprietários empacotados pela Unity.

## Arquivos e Pontos de Entrada
- `UserCollectionManager.cs` — `Initialize(JIME_Database database)` para criação e registro de `CampaignModel` e `AdventureModel`.
- `ModelBase<int>` — Campo privado `_id` atribuído via Reflection.
- `CutsceneModel` e `CutsceneController.cs` — Prólogo customizado (`CutscenePrologue`) com `RuntimeTexture` (`_cachedAsset`).
- `Localization.cs` — Interceptação de chaves customizadas em `Localization.Get` e `Localization.ReplaceKey`.

## Fluxo de Injeção
1. **Criação dos modelos:** instanciar `CampaignModel` e `AdventureModel` com `ScriptableObject.CreateInstance<T>()` dentro de `UserCollectionManager.Initialize(JIME_Database database)` e anexar ao array `database.Campaigns`.
2. **Atribuição de IDs via Reflection:**
   ```csharp
   typeof(ModelBase<int>)
       .GetField("_id", BindingFlags.Instance | BindingFlags.NonPublic)
       .SetValue(model, customId);
   ```
3. **Reaproveitamento de recursos:** copiar referências de capa/triggers de `database.Campaigns[0]` e clonar um `Prefab` válido de uma aventura existente para evitar `NullReferenceException` nas FSMs do PlayMaker.
4. **Cutscene de prólogo isolada:** instanciar um novo `CutsceneModel` (nunca mutar `database.Campaigns[0].CutscenePrologue` diretamente), copiar o `MusicClip` e injetar a `Texture2D` carregada do disco no campo privado `_cachedAsset` de um `RuntimeTexture`.
5. **Localização:** registrar traduções PT-BR/EN via `Localization.ReplaceKey` ou interceptação direta em `Localization.Get`.

## Armadilhas Conhecidas
- Nunca alterar diretamente objetos compartilhados de `database.Campaigns[0]`; sempre instanciar novos `ScriptableObject`s para não gerar efeitos colaterais nas campanhas oficiais.
- Usar faixas de IDs altas e exclusivas (ex.: campanha `99`, capítulo `9901`, cutscene `99001`) para evitar conflitos com DLCs oficiais e manter compatibilidade com `SerializedGame`.
