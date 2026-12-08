# Guia: Adição de Personagens Jogáveis (Heróis, Itens e Habilidades)

## Status
Aprovado

## Contexto
Para adicionar o herói customizado **Radagast, o Castanho** e seus equipamentos e cartas exclusivas ao jogo *Lord of the Rings: Journeys in Middle-earth* (JiME), foi necessário analisar como os dados do jogo são estruturados, carregados e associados, com o objetivo de realizar a injeção diretamente nas bases de dados e assets sem alterar as assemblies compiladas (`Assembly-CSharp.dll`), mitigando o risco de instabilidade.

## Decisões e Descobertas Técnicas

### 1. Modelo de Dados de Heróis, Equipamentos e Habilidades
*   **HeroModel** (`sharedassets0.assets`): Define os parâmetros fundamentais de cada herói.
    *   Não há atributos como *Might*, *Wit*, etc. no modelo do aplicativo; estas estatísticas pertencem puramente ao jogo físico. O app apenas registra o limite de dano e medo, itens iniciais e as cartas que compõem o deck inicial.
*   **SkillModel** (`sharedassets0.assets`): Define as cartas de habilidade exclusivas do personagem.
*   **ItemModel** (`sharedassets0.assets`): Define os equipamentos (cajados, roupagens, bolsas) do nível 1 ao 4. As relações de melhoria são geradas por listas de ponteiros binários (PPtr) que apontam para o próximo tier (upgrades).
*   **ProductModel** (Core Set - PathID `2319` em `sharedassets0.assets`): Funciona como o catálogo mestre de ativação dos assets. Para que o herói, seus itens e habilidades sejam reconhecidos pelo jogo como válidos e pertencentes ao "Core Set", seus respectivos PathIDs precisam ser anexados às listas internas deste modelo.

### 2. Mapeamento de Recursos e Texturas
*   As texturas do retrato (256x512) e do ícone (256x256) do herói são armazenadas no arquivo `resources.assets`.
*   O Unity mapeia strings de caminho de recursos para objetos serializados binários por meio do **ResourceManager** (PathID `13` no arquivo `globalgamemanagers`).
*   Para que o jogo consiga localizar o herói, seus itens, suas habilidades e suas texturas através de chamadas dinâmicas como `Resources.Load()`, é obrigatório registrar cada novo PathID e seu caminho de recurso correspondente no dicionário `m_Container` do `ResourceManager`. 
*   Os caminhos na ResourceManager utilizam formatação em minúsculas e sem prefixos ou extensões (ex: `textures_runtime/heroes/icon/radagast_icon`).

### 3. Localização (PT-BR)
*   A tradução pt-br das strings de exibição (como o nome de Radagast, nomes de itens e habilidades) é integrada no TextAsset `Main_pt` contido no AssetBundle `f62db582f264b444d3cd78af0ef5703e` (em `StreamingAssets/bundles/`).
*   As chaves inseridas devem corresponder exatamente aos campos `name_key` e `key` dos modelos de herói, item e habilidade (ex: `HERO_RADAGAST_NAME` -> `Radagast`, `SKILL_RHOSGOBEL_RABBITS` -> `Coelhos de Rhosgobel`).

### 4. Resolução de Corrupção por Lazy-Loading no UnityPy
*   **Descoberta Crítica**: A biblioteca UnityPy carrega os dados binários dos objetos de forma preguiçosa (*lazy-loading*). Ao tentar salvar um arquivo modificado escrevendo diretamente no mesmo caminho físico de origem utilizando o padrão:
    ```python
    with open(caminho, "wb") as f:
        f.write(assets_file.save())
    ```
    O comando `open(..., "wb")` trunca o arquivo físico em disco para zero bytes *antes* que a serialização `assets_file.save()` seja concluída. À medida que o serializador tenta ler sob demanda o restante dos objetos não modificados do arquivo original, ele encontra um buffer de tamanho zero, fazendo com que todos os objetos subsequentes sejam salvos com tamanho 0 (corrompendo o arquivo).
*   **Solução**: É essencial serializar o arquivo completamente para a memória primeiro, antes de abrir ou truncar o arquivo em disco:
    ```python
    dados_serializados = assets_file.save()
    with open(caminho, "wb") as f:
        f.write(dados_serializados)
    ```

## Guia Passo a Passo para Adicionar Novos Heróis no Futuro

Para integrar um novo herói customizado no futuro, siga o seguinte roteiro metodológico:

### Passo 1: Preparação de Assets de Imagem
1. **Retrato (Portrait) - Proporção 1:2**:
   - Dimensões exatas de **256x512** pixels no formato PNG com canal Alpha (RGBA).
   - Deve mostrar o personagem em alta qualidade (geralmente meio-corpo ou corpo inteiro).
   - **Regra de Corte**: Partindo de uma ilustração original de largura `W` e altura `H`, determine a largura de corte correspondente a `H / 2` (para atingir a proporção 1:2). Centralize o personagem horizontalmente cortando as sobras laterais simetricamente nas bordas esquerda e direita usando a fórmula:
     $$\text{x\_start} = \frac{W - (H / 2)}{2}$$
     Após o corte retangular de $$(H / 2) \times H$$, redimensione a imagem para 256x512 usando amostragem de alta qualidade (ex: Lanczos).
   - *Nota*: Nunca use diretamente partes da ficha de personagem que contenham planilhas ou atributos de jogo na arte do retrato.
2. **Ícone (Icon) - Proporção 1:1**:
   - Dimensões exatas de **256x256** pixels no formato PNG com canal Alpha (RGBA).
   - Deve focar no rosto e na cabeça do personagem.
   - **Regra de Corte**: Faça um corte quadrado (proporção 1:1) focado no rosto. Usando uma imagem de dimensões `W` e `H` (onde a largura `W` é o tamanho do quadrado), corte verticalmente mantendo a cabeça centralizada. O offset vertical padrão pode ser calculado por:
     $$\text{y\_start} = \frac{H - W}{2}$$
     Ajuste o valor de `y_start` levemente para cima se o personagem utilizar chapéus altos (como magos) para evitar que o topo seja cortado. Redimensione o quadrado de $$W \times W$$ para 256x256.


### Passo 2: Planejamento de IDs e PathIDs
Para evitar conflitos com assets existentes ou DLCs futuras:
1. Escolha uma faixa de PathIDs exclusiva e alta (ex: acima de `999200` para o novo herói, suas habilidades e itens).
2. Escolha IDs numéricos inteiros para o herói (ex: `101`), habilidades (ex: `1001` a `1005`) e itens (ex: `9921` a `9936`).

### Passo 3: Criação de Modelos e Injeção de Dados (`sharedassets0.assets`)
1. Carregue o arquivo `sharedassets0.assets` com UnityPy.
2. Obtenha as referências dos templates diretamente via PathID no dicionário do arquivo:
   *   **HeroModel**: Use Aragorn (PathID `2107`) como template.
   *   **SkillModel**: Use Wanderer (PathID `2350`) como template.
   *   **ItemModel**: Use Dueling Sword (PathID `2116`) como template.
3. Clone os templates usando `copy.copy(template)` e leia o `MonoScript` PPtr dinamicamente (`struct.unpack_from("<iq", template_obj.get_raw_data(), 16)`) para evitar quebras caso os `PathID`s internos mudem em atualizações da Steam (ver `scripts/reinject_radagast.py`).
4. Defina o novo `path_id` na cópia clonada.
5. Monte o payload binário usando a classe `BinaryWriter` seguindo a estrutura binária dos campos originais e injete-o chamando `set_raw_data()`.
6. Adicione o objeto modificado de volta ao dicionário `objects` do asset file.

### Passo 4: Registro no Catálogo Mestre (Core Set)
1. Acesse o `ProductModel` do Core Set (PathID `2319`).
2. Leia seus bytes originais usando `get_raw_data()` e parseie-o.
3. Anexe os novos PathIDs criados do herói, itens e habilidades em suas respectivas listas PPtr.
4. Serialize os novos dados binários do Core Set e atualize-o usando `set_raw_data()`.

### Passo 5: Injeção de Texturas (`resources.assets`)
1. Carregue `resources.assets`.
2. Clone `Beorn_Icon` (PathID `101`) e `Beorn_Portrait` (PathID `364`) para novos PathIDs (ex: `999200` e `999201`).
3. Chame `.read()` no objeto de cópia para obter o wrapper Texture2D.
4. Chame `.set_image(Image.open(imagem))` para converter o PNG original em DXT5 em tempo de execução.
5. Atualize o campo `.m_Name` para o nome correspondente.
6. Chame `.save()` no wrapper da textura e registre o objeto clonado modificado no `resources.assets`.

### Passo 6: Registro de Rotas no ResourceManager (`globalgamemanagers`)
1. Carregue o arquivo `globalgamemanagers`.
2. Acesse o `ResourceManager` (PathID `13`) e leia seu typetree.
3. Adicione as novas rotas em minúsculas e sem prefixos no dicionário `m_Container`:
   *   `textures_runtime/heroes/icon/<nome_icon>` -> `{"m_FileID": 7, "m_PathID": <novo_icon_pathid>}`
   *   `textures_runtime/heroes/portrait/<nome_portrait>` -> `{"m_FileID": 7, "m_PathID": <novo_portrait_pathid>}`
   *   `databasemodels/heroes/<nome_heroi>` -> `{"m_FileID": 12, "m_PathID": <novo_heroi_pathid>}`
   *   `databasemodels/skill/<nome_skill>` -> `{"m_FileID": 12, "m_PathID": <novo_skill_pathid>}`
   *   `databasemodels/items/<nome_item>` -> `{"m_FileID": 12, "m_PathID": <novo_item_pathid>}`
4. Salve o typetree modificado de volta no objeto ResourceManager usando `save_typetree()`.

### Passo 7: Injeção de Strings de Localização
1. Abra o bundle de idioma pt-br (`StreamingAssets/bundles/f62db582f264b444d3cd78af0ef5703e`).
2. Localize o TextAsset `Main_pt` e extraia seu `.m_Script`.
3. Adicione as chaves e valores correspondentes (ex: `HERO_NOVO_NAME,Nome do Herói`) nas strings de tradução.
4. Atualize o script do TextAsset e salve o bundle.

### Passo 8: Gravação Segura no Disco (Evitar Truncamento)
Ao salvar cada um dos arquivos (`sharedassets0.assets`, `resources.assets` e `globalgamemanagers`), **nunca** abra o arquivo para escrita direta enquanto executa a serialização `.save()`. Sempre salve para a memória primeiro:
```python
# Correto:
dados_serializados = file_object.save()
with open(caminho, "wb") as f:
    f.write(dados_serializados)
```

---

## Problemas Identificados nos Testes In-Game (Lições Aprendidas)

Durante os testes in-game da injeção de Radagast, identificamos dois problemas cruciais que foram documentados para evitar reincidência em futuros personagens:

### 1. Nomes Exibidos como Chaves Raw (Ex: `HERO_RADAGAST_NAME` e `ITEM_RADAGAST_ROBES_1`)
*   **Problema**: O jogo exibe as chaves brutas de tradução em vez das strings traduzidas ("Radagast", "Roupagem").
*   **Causa**: O parser de localização do Unity lê o arquivo CSV `Main_pt` de forma estrita. Ao encontrar uma linha de comentário usando o caractere `#` (ex: `# RADAGAST CUSTOM MOD`), que não possui vírgulas separadoras nem segue a sintaxe padrão de comentário (`//`), o parser falha e aborta a leitura do arquivo CSV silenciosamente daquele ponto em diante. Consequentemente, todas as chaves customizadas inseridas após a linha com `#` são ignoradas pelo jogo.
*   **Mitigação**: Nunca use `#` para comentários na tabela de tradução do Unity. Sempre use a sintaxe nativa do arquivo: `// <Comentário>` e certifique-se de manter quebras de linha Windows (`\r\n`).

### 2. Retrato do Herói em Tela Preta / Planilha Exibida Incorretamente
*   **Problema**: O retrato de Radagast no menu de seleção e na inicialização apresentava uma área superior preta e a planilha de atributos espremida na parte inferior.
*   **Causa**: O script de corte de imagem (`crop_radagast.py`) cortou o lado direito da ficha original (`radagast_sheet_front.jpg`), presumindo que a arte do herói estaria à direita (padrão de alguns heróis). No entanto, na ficha deste herói, a arte do personagem estava no lado esquerdo, e a planilha de atributos (Might, Wit, etc.) estava no lado direito. Isso resultou na inclusão da planilha de atributos como se fosse o retrato artístico do herói.
*   **Mitigação**: Sempre inspecionar visualmente a orientação da arte na ficha original do herói antes de definir as coordenadas do crop. A arte artística do personagem deve ser a única contida no arquivo final do retrato (sem planilhas de stats).

---

## Consequências
Com estas descobertas e a padronização deste roteiro de integração, a adição de novos personagens e conteúdos customizados pôde ser 100% automatizada por script, sem nenhuma corrupção de arquivos e com suporte completo à tradução nativa do jogo.


