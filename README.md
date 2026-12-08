# Journeys in Middle-earth — Mods

Modificações modulares para **The Lord of the Rings: Journeys in Middle-earth** (*O Senhor dos Anéis: Jornadas na Terra Média* — Steam / Windows).

## Funcionalidades

- **Radagast, o Castanho**: herói customizado com retrato, ícone, 5 habilidades e 16 itens/melhorias (PT-BR).
- **Suporte para até 7 jogadores**: escalonamento de seleção de heróis, inventário, XP, títulos, ativações e inimigos.
- **Menu Mods** *(em desenvolvimento)*: botão no menu principal para ativar/desativar cada mod individualmente.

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
- `scripts/` — Scripts de instalação, remoção e injeção de assets.
- `tests/` — Testes automatizados.
- `GEMINI.md` — Diretrizes de desenvolvimento do projeto.
