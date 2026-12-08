# ADR 013: Arquitetura de Injeção Dinâmica de Campanhas e Aventuras em Runtime

## Status
Aprovado (Implementado no Código Modificado)

## Contexto
Para testar novos mapas, fluxos híbridos e customizações sem modificar os assets compilados do jogo original (arquivos de dados e serializações proprietárias da Unity), é necessário criar uma forma limpa de registrar campanhas totalmente customizadas no menu principal de seleção. 

Esta ADR documenta o mecanismo projetado e implementado para registrar a campanha customizada **"Uma Jornada Inesperada"** e sua aventura de teste inicial (do tipo Battleboard / Mapa de Batalha).

---

## Decisões Técnicas de Arquitetura

### 1. Injeção Dinâmica na Inicialização (`UserCollectionManager.cs`)
A base de dados de campanhas é gerenciada pela classe singleton `PersistentGameObject` que inicializa o `UserCollectionManager` passando a referência da base de dados original (`JIME_Database`).
Em vez de depender de editores Unity ou modificação de arquivos de dados empacotados, interceptamos o método `UserCollectionManager.Initialize(JIME_Database database)` para injetar nossa nova campanha:
* **Mapeamento**: Instanciamos um novo objeto `CampaignModel` e `AdventureModel` em tempo de execução usando `UnityEngine.ScriptableObject.CreateInstance<T>()`.
* **Redimensionamento da Base de Dados**: Expandimos o array `database.Campaigns` dinamicamente adicionando nosso novo modelo de campanha. Isso garante que todos os outros sistemas internos (como menus de seleção, carregadores de jogo, inventários e persistência) reconheçam e gerenciem a campanha nativamente.

### 2. Atribuição de Identificadores por Reflexão (Reflection C#)
Os identificadores de campanha e de aventura (`Id`) são propriedades de somente leitura (`public T Id => _id`) herdadas da classe abstrata `ModelBase<int>`. O campo subjacente `_id` é privado e serializado pelo Unity.
Para configurar identificadores exclusivos para nossa campanha customizada (ID `99`) e capítulo de teste (ID `9901`) em runtime, utilizamos reflexão para sobrescrever o campo privado `_id`:
```csharp
typeof(ModelBase<int>).GetField("_id", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(campaign, 99);
```

### 3. Reaproveitamento de Recursos Visuais e Prefabs do Jogo Original
Para evitar falhas por ponteiros nulos (`NullReferenceException`) na interface gráfica e na rotina de carregamento de prefabs da aventura:
* **Visual da Campanha**: Copiamos por referência as imagens de capa, miniaturas, triggers de Last Stand e referências de cutscene de uma campanha original existente na base de dados (`database.Campaigns[0]`).
* **Prefab de Eventos do Mapa**: Percorremos a lista de aventuras para encontrar uma aventura original do tipo `AdventureTypes.Battleboard` que possua um prefab de lógica válido (`Prefab` contendo PlayMaker FSM de controle) e o clonamos na nossa aventura customizada.
* **Layout do Grid**: Instanciamos um array `BoardSettings` de tamanho 1 com pele `BattleboardSkins.Town`, simulando o vilarejo/casa de Bag End.

### 4. Tradução Dinâmica (`Localization.cs`)
Adicionamos interceptação direta de chaves no método `Localization.Get` contendo a palavra-chave `"UNEXPECTED_JOURNEY"`. Isso permite que os textos da campanha (Título, Descrição e Diálogos) sejam traduzidos perfeitamente em Português e Inglês com base na preferência do usuário configurada no PlayerPrefs, sem a necessidade de modificar os dicionários CSV nativos do jogo.

---

## Consequências

### Prós:
* **Zero Risco de Corrupção**: Não modifica os arquivos `.unity3d` ou dados de campanha originais do jogo.
* **Ciclo de Testes Rápido**: Permite a recompilação e execução imediata do jogo com a nova campanha ativa.
* **Compatibilidade de Salvamento**: O jogo salva e carrega saves JSON normalmente no slot escolhido usando o ID da campanha injetada (`99`).

### Contras:
* **Dependência de Prefabs Originais**: A aventura inicial herda o prefab de eventos de uma aventura Battleboard existente. Para testes mais avançados e eventos específicos do roteiro da casa de Bilbo, será necessário descompilar o prefab original e injetar ações PlayMaker customizadas dinamicamente via C# ou carregar um AssetBundle de mod externo.
