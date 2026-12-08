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

## 8. Documentação Técnica (ADRs): Índice e Padrões

### Índice das ADRs Existentes
* **Heróis e Personagens:**
  * `adr-001` — Estrutura de dados de personagens jogáveis, itens, skills e injeção em assets.
* **Escalonamento para 7 Jogadores:**
  * `adr-002` — Escalonamento de monstros.
  * `adr-003` — Escalonamento de itens e inventário.
  * `adr-004` — Escalonamento de XP, progressão e títulos.
  * `adr-005` — Interface do usuário e seleção de heróis.
  * `adr-006` — Regras principais de jogo e ativações.
  * `adr-007` — Resolução de exceções de limite de array em UI.
  * `adr-008` — Escalonamento de sistemas e complexidade para 7 jogadores.
* **Campanhas Customizadas e Mapas Híbridos:**
  * `adr-011` — Geração procedural de mapas e fluxo híbrido de eventos.
  * `adr-012` — Arquitetura para mapas híbridos (Jornada/Batalha) e divisão de jogadores.
  * `adr-013` — Injeção dinâmica de campanhas e aventuras em runtime.
  * `adr-014` — Customização dinâmica da tela de início da campanha (Cutscene Prologue).
  * `adr-015` — Inicialização de campanhas e transição de visual híbrido.
  * `adr-017` — Catálogo e mapeamento de tiles de mapa e cenários.
  * `adr-018` — Evitação de sobreposição na renderização de mapas híbridos e persistência de estado.

### Quando Criar, Atualizar ou Não Criar uma ADR
* **Criar nova ADR:** apenas para decisões arquiteturais relevantes, novos subsistemas ou padrões reutilizáveis (ex.: customização de inimigos, novos heróis, novas campanhas, novo padrão de UI).
* **Atualizar ADR existente:** quando uma alteração mudar uma decisão ou procedimento já documentado (ex.: mudança para leitura dinâmica de `PathID`s na `adr-001`).
* **Não criar ADR:** para bug fixes pontuais ou ajustes simples — nesses casos, basta a Issue e o commit.

### Formato Padrão
* Arquivo em `docs/adr-XXX-titulo-curto.md` com numeração sequencial.
* Seções diretas: `Status`, `Contexto`, `Decisão`, `Consequências` (sem emojis ou texto excessivo).
* Sempre adicionar a nova ADR ao índice acima neste `GEMINI.md`.
