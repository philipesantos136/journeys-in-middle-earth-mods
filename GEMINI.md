# Diretrizes do Projeto — Journeys in Middle-earth Mods (`GEMINI.md`)

Este arquivo define as regras e padrões obrigatórios para o desenvolvimento e manutenção deste repositório.

---

## 1. Modularização e Separação da Pasta da Steam
* O repositório deve ser mantido **fora da pasta de instalação da Steam** (ex.: `d:\Projetos\journeys-in-middle-earth-mods`).
* **Nunca** faça commit de arquivos proprietários, binários ou assets originais do jogo (`JiME_Data/`, `*.assets`, `globalgamemanagers`, `Assembly-CSharp.dll` original, `JiME.exe`, etc.).
* Apenas scripts de patch/injeção, assets originais criados para o mod (`assets/`), código-fonte de modificações, testes e documentação devem ser versionados.
* Os recursos dentro de `assets/` devem ser organizados por categoria e mod:
  * `assets/characters/<nome>/` (heróis customizados)
  * `assets/monsters/<nome>/` (inimigos customizados)
  * `assets/campaigns/<nome>/` (campanhas e mapas)

## 2. README Sempre Atualizado e Objetivo
* Toda nova feature, herói, campanha ou melhoria adicionada ao projeto **deve atualizar o `README.md`** com:
  * Descrição resumida na lista de funcionalidades;
  * Instruções de uso ou instalação, se aplicável.
* Mantenha o `README.md` e as documentações **diretos, simples e sem emojis ou texto excessivo**.

## 3. Feature Toggle Obrigatório (Menu Mods)
* Cada nova feature ou mod adicionado ao projeto **deve possuir um Feature Toggle próprio** na janela **Mods** do menu principal (ex.: *Radagast, o Castanho*, *Suporte a 7 Jogadores*).
* O jogador deve conseguir **ligar e desligar** cada mod individualmente sem precisar desinstalar os arquivos manualmente.

## 4. Backup e Segurança na Instalação
* Os scripts de instalação (`scripts/install.ps1`) **sempre** devem criar um backup automático com timestamp dos arquivos originais do jogo antes de aplicar qualquer modificação em `JiME_Data/`.
* O `README.md` deve manter instruções claras de backup manual e de restauração via Steam (*Verificar integridade dos arquivos*).

## 5. Metodologia TDD (Test-Driven Development)
* Toda nova feature deve ser desenvolvida seguindo TDD, com testes automatizados mantidos em `tests/`.
* Antes de concluir qualquer alteração em código ou scripts, execute a suíte de testes para garantir que tudo permaneça verde.

## 6. Arquivos Temporários e Documentação
* Arquivos temporários, logs de depuração ou scripts descartáveis devem ser criados exclusivamente na pasta `tmp/` (ignorada pelo `.gitignore`).
* Decisões técnicas relevantes devem ser registradas em `docs/` como ADRs numeradas sequencialmente (`adr-XXX-titulo.md`).

## 7. Fluxo de Entregas Baseado em Issues
* Toda nova feature, bug fix ou melhoria **deve partir inicialmente de uma Issue** no GitHub (`gh issue create`).
* Uma issue pode referenciar outras issues relacionadas (`#N`) quando houver dependência ou continuação.
* Os commits devem referenciar a issue correspondente (ex.: `feat: ... (#N)`), trabalhando diretamente na branch principal sem necessidade de Pull Requests internos.
* Ao finalizar a entrega, a issue deve ser **fechada com o resumo do que foi implementado e a data de conclusão**.

## 8. Documentação Técnica: Estrutura e Padrões

A pasta `docs/` é dividida por propósito, evitando numeração artificial em documentos vivos:
* `docs/guides/` — **Guias práticos** (como criar/injetar novos conteúdos):
  * `characters.md` — Estrutura de heróis, itens, skills e injeção em assets.
  * `feature-toggles.md` — Padrão do Menu Mods, clonagem de UI nativa e Feature Toggles em runtime.
* `docs/reference/` — **Referência técnica do jogo e sistemas do mod**:
  * `seven-players-scaling.md` — Escalonamento e expansão dinâmica de UI para até 7 jogadores.
  * `hybrid-maps.md` — Arquitetura de mapas híbridos (Jornada + Batalha), eventos FSM e persistência.
  * `custom-campaigns.md` — Injeção dinâmica de campanhas, cutscenes e localização em runtime.
  * `map-tiles.md` — Catálogo e mapeamento de tiles de mapa e cenários.
* `docs/adr/` — **ADRs curtas** apenas para decisões arquiteturais relevantes com trade-offs (`adr-XXX-titulo-curto.md`):
  * `adr-001-bepinex-harmony-patches.md` — Adoção de BepInEx + Harmony em `src/` para patches C# sem distribuir `Assembly-CSharp.dll`.

### Quando Criar, Atualizar ou Não Criar Documentação
* **Atualizar guia ou referência existente:** sempre que mudar um procedimento, classe ou invariante já documentado (ex.: mudança nos scripts de injeção ou novos tiles).
* **Criar novo guia/referência:** ao abrir uma nova categoria ou subsistema reutilizável (ex.: `docs/guides/monsters.md`, `docs/guides/campaigns.md`).
* **Criar nova ADR (`docs/adr/`):** apenas quando houver uma decisão arquitetural importante entre alternativas com trade-offs.
* **Não criar doc:** para bug fixes pontuais ou ajustes simples — nesses casos, basta a Issue e o commit.

### Padrão de Escrita (Otimizado para Desenvolvimento)
* Estruturar documentos com seções curtas e objetivas: **Objetivo**, **Arquivos e Pontos de Entrada**, **Invariantes / Armadilhas Conhecidas** e **Checklist / Passo a passo**.
* Evitar duplicar código longo na documentação; referenciar diretamente os scripts e classes reais.
* Manter o texto direto e sem emojis. Sempre atualizar o índice acima neste `GEMINI.md` ao adicionar um novo documento.
