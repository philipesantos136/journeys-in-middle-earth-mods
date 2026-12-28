# Journeys in Middle-earth — Mods

Modificações modulares para **The Lord of the Rings: Journeys in Middle-earth** (*O Senhor dos Anéis: Jornadas na Terra Média* — Steam / Windows).

## Funcionalidades

- **Radagast, o Castanho**: herói customizado com retrato, ícone, 5 habilidades e 16 itens/melhorias (PT-BR).
- **Suporte para até 7 jogadores**: escalonamento de seleção de heróis, inventário, XP, títulos, ativações e inimigos.
- **Menu Mods**: botão **Mods** alinhado à direita na tela inicial para ligar e desligar cada mod individualmente (Radagast, Suporte a 7 jogadores, Campanha Customizada e Seletor de Missões).
- **Seletor de Missões (Debug)**: botão **Missões** abaixo de **Mods** no menu principal (controlado pelo toggle `MissionSelector`), abrindo um modal nativo para selecionar qualquer campanha, missão e quantidade de heróis (`2–5`, ou `2–7` com `SevenPlayers`), pulando o prólogo e usando o slot de save de debug (`-1`). Inclui correção Harmony (`MissionLauncherPatches`) para `Adventure.Model` e `PlayMakerFSM` nos prefabs customizados `9901`, `9902` e `9903`.
- **Campanha Customizada — Uma Jornada Inesperada (ID `99`)**: campanha única composta por capítulos sequenciais (`9901 -> RestScene -> 9902 -> RestScene -> 9903`) com herança de decisões via `UnlockedChainEncounterIds`, implementada via patches Harmony em `src/` (roteiro dos Capítulos 1–5 em `docs/guides/campaigns.md`):
  - **Capítulo 1 (`9901`) — Uma Festa Inesperada**: (`Chapter1Rules`, `Chapter1Controller`, `Chapter1Patches`, `Chapter1Localization`) mapa exterior escalável (`Clamp(4 + jogadores, 6, 11)` tiles) com exploração do Condado, entrada imediata na Porta Verde com penalidade de atraso (`2` medos virados para baixo, Agilidade nega), interior híbrido sem combate com testes reais, terrenos oficiais (Mesa RR #98 e Barris FAQ v2.0), missão opcional da Carroça no Exterior concedendo o título **Espertalhão** (ID `29`, com fallback para títulos ativos na coleção), Ato 3 com Thorin/Canção/Contrato e final alternativo pela Ameaça.
  - **Capítulo 2 (`9902`) — Assado de Carneiro**: (`Chapter2Rules`, `Chapter2Controller`, `Chapter2Patches`, `Chapter2Localization`) mapa de jornada grande puro (`AdventureTypes.Normal`, `11` a `16` peças `JME01 + JME05 + JME08` escalando para `2–7` jogadores, sem repetir lados A/B), em 3 Atos (Tempestade nas Terras Solitárias, Clareira dos 3 Trolls com **Tom**/**Bert** como `6_Hill Troll` e **William** como `31_Cave Troll`, e Toca dos Trolls concedendo `8_Gondolin Dagger`). Inclui 14 tipos de inimigos variados, terrenos 3D (`Terrain_Fire`, `Terrain_Bushes`, `Terrain_Fog`, `Terrain_Pit`, `Terrain_Web`, `Terrain_Rocks`, `Terrain_Log`, `Terrain_Chest`), Escuridão (`Hexagon_Darkness`), marcos de Ameaça (`35%` com evento **Pego no Saco dos Trolls** — revelação isolada da Toca `212B` na névoa e reconexão natural — e `75%`) e `Lore` calibrado (`6–8`, zero `Lore` nos extras `3–7p`).
  - **Capítulo 3 (`9903`) — Passagem Alta / Gigantes de Pedra**: (`Chapter3Rules`, `Chapter3Controller`, `Chapter3Patches`, `Chapter3Localization`) mapa de jornada grande híbrido (`AdventureTypes.Normal`, `11` a `16` peças de montanha `JME01 + JME05 + JME08` com pareamento `209A <-> 311A` / `403A` e transição de caverna `214B <-> 213B`), mecânica assinatura de **terreno colapsável** (`SelectCollapsibleSectionId` BFS anti-softlock + `HideTile` nativo), 16 tipos de inimigos oficiais (incluindo `30_Nameless Thing` e `51_Fell Beast`), títulos `2_Stone Talker` e `11_Gale Rock`, item `77_Legendarium of Thror` (fallback `64_Old Map`), evento de abertura com seleção de herói (*O Primeiro Trovão dos Gigantes*) e arco narrativo conectado entre Cap. 1, Cap. 2, Valfenda, Cap. 3 e Cap. 4 (`990301..990305`).

## Backup e Restauração

O instalador cria automaticamente um backup dos arquivos originais em `<Pasta do Jogo>\mod_backups\<data-hora>\` antes de aplicar alterações.

Se preferir um backup manual, copie a pasta `JiME_Data\` antes da primeira instalação.

Para restaurar os arquivos originais a qualquer momento pela Steam:
**Biblioteca → botão direito em Journeys in Middle-earth → Propriedades → Arquivos Instalados → Verificar integridade dos arquivos do jogo**.

## Pré-requisitos

- Windows (PowerShell 5.1+)
- Python 3.10+ no `PATH` com `UnityPy` e `Pillow`:
  ```powershell
  pip install UnityPy Pillow
  ```
- Jogo fechado (`JiME.exe` não pode estar em execução).

## Instalação e Remoção

Clone este repositório fora da pasta da Steam (ex.: `d:\Projetos\journeys-in-middle-earth-mods`) e execute na raiz:

```powershell
# Instalar (detecta a pasta da Steam automaticamente)
.\scripts\install.ps1

# Ou informando um caminho customizado
.\scripts\install.ps1 -GamePath "C:\Caminho\Para\Journeys in Middle-earth"

# Restaurar backup mais recente
.\scripts\uninstall.ps1
```

## Estrutura

- `assets/` — Recursos visuais organizados por categoria (`characters/`, `monsters/`, `campaigns/`).
- `docs/` — Documentação organizada em `guides/`, `reference/` e `adr/`.
- `runtime/` — Código compartilhado de preferências/toggles e regras puras dos mods (`ModPreferences.cs`, `MapTopologyRules.cs`, `CameraDragRules.cs`, `Chapter1Rules.cs`, `Chapter2Rules.cs`, `Chapter3Rules.cs`, `MissionSelectorRules.cs`).
- `scripts/` — Scripts de instalação, remoção, build e injeção de assets.
- `src/` — Plugin BepInEx + Harmony (`JimeMods.dll`).
- `tests/` — Testes automatizados.
- `GEMINI.md` — Diretrizes de desenvolvimento do projeto.
