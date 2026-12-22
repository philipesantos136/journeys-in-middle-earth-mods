# Referência: Conhecimento (`Lore`), `UpgradeCost` e Progressão

## Objetivo
Documentar como o motor original do JiME contabiliza Conhecimento (`Lore`), XP e melhorias de itens (`UpgradeCost`), servindo de referência para calibrar campanhas customizadas de forma iterativa.

## Arquivos e Pontos de Entrada
- `AddLore.cs` — Soma um inteiro fixo em `GameData.GlobalVariables.Lore` (`Campaign/Lore`); nenhuma das `719` chamadas em `resources.assets` multiplica por `PlayerCount`.
- `AwardXP.cs` — Distribui `XP.Value` igualmente a cada herói ativo (`0..PlayerCount - 1`).
- `ItemModel.cs` e `UIRestScene.cs` (`OnUpgradeItemConfirmed`, `OnInventoryItemSelected`) — Verifica `item.UpgradeCost <= GameData.GlobalVariables.Lore` sem subtrair `Lore`, e limita `1` item Nível IV por herói (`HeroHasLevel4ItemEquipped`).
- `AddItemToInventory.cs` (`UpgradeItem`) — Itens ganhos durante a campanha já entram promovidos ao nível compatível com o `Lore` atual.
- `GameController.cs` (`SignalEndGame`) — `Skill 232` (*Chronicling*) concede `+2` de `Lore` ao encerrar a aventura.
- `AddItemToInventory.cs` e `SpawnItem.cs` — `Skill 229` (*Collector*) concede `+2` de `Lore` ao obter um item novo (`ItemType.Item`).
- `AwardTitle.cs`, `IsTitleEarned.cs` e `GameController.cs` (`CoroutineAwardTitle`) — Concessão, checagem de unicidade global e registro de `TitleModel` no inventário do herói.

## Regras do Motor Original
1. **Limiar acumulado global:** `Lore` nunca é gasto. Ao atingir o `UpgradeCost` de um item, todos os heróis do grupo (de 2 a 7) evoluem seus equipamentos elegíveis gratuitamente.
2. **Sem fórmula por número de jogadores:** tanto `UpgradeCost` quanto os valores de `AddLore` são fixos nos assets. O único escalonamento indireto é a maior quantidade de ações/espaços em mesas maiores, o que facilita concluir buscas opcionais antes do limite de Ameaça.

## Tabela de `UpgradeCost` (`207` `ItemModel` em `sharedassets0.assets`)
| Evolução | Armas (`Type=0`) | Armaduras (`Type=1`) | Itens / Bugigangas (`Type=2`) |
| :--- | :---: | :---: | :---: |
| **Nível I -> II** | `22–33` | `24–30` | `15–32` |
| **Nível II -> III** | `45–71` | `55–66` | `30–70` |
| **Nível III -> IV** *(máx. 1 por herói)* | `80–105` | `85–99` | `65–99` |

## Ritmo Oficial por Campanha
- **Campanhas longas (14 capítulos, ex.: *Ossos de Arnor*):** predominam ganhos de `+1` (`58` ocorrências em `BonesOfArnor_pt` contra `11` de `+2`, `6` de `+3` e `1` de `+4`); média prática observada `~5,5–7` `Lore`/capítulo.
- **Campanhas médias / expansões com foco em Tier IV (*Sendas Sombrias*, *Coroa de Brasas*, *Espalhando a Guerra*):** maior presença de `+2`, `+3` e `+4`; média prática observada `~8,5–13` `Lore`/capítulo.

## Diretrizes para Campanhas Customizadas
- **Calibração iterativa (enquanto o número de capítulos estiver aberto):**
  - Referência para campanhas longas (`10–14` capítulos): `~6–9` `Lore`/capítulo.
  - Referência para campanhas curtas (`5–7` capítulos): `~12–16` `Lore`/capítulo.
  - Ajustar os valores gradualmente a cada capítulo adicionado/testado.
- **Equilíbrio entre 2 e 7 jogadores:** evitar distribuir excesso de `Lore` nos tokens extras adicionados para `3–7` jogadores. Priorizar Inspiração e redução de Ameaça nos encontros adicionais para que mesas maiores não avancem de Tier muito antes de mesas de `2` jogadores.
- **Checkpoint ao encerrar capítulos:** validar o `Lore` acumulado médio (2p e 6–7p) nos playtests antes de fixar os ganhos finais dos capítulos seguintes.

## Títulos (`TitleModel`, RR §105 e FAQ v2.0)
- **Regras oficiais do motor:**
  - **Unicidade global na campanha:** cada carta física existe em cópia única. `AwardTitle.cs` e `GameController.CoroutineAwardTitle` consultam `GameData.GetAllUnlockedTitles()` e bloqueiam duplicidade (`TITLE_ALREADY_EARNED`).
  - **Escolha do herói no app (`DisplayMessagePlayerChoice`):** em `90/91` usos oficiais, o jogo solicita escolher o retrato (`UI_AWARD_TITLE_CHOOSE_HERO`) para salvar em `UnlockedTitleIds`.
  - **Acúmulo e preparo imediato:** heróis podem acumular vários títulos sem substituição. Ao ganhar um título, a carta física é **preparada imediatamente** (RR §105.1 e FAQ v2.0); efeitos que instruem "remover da aventura" retiram-na apenas até o setup da missão seguinte (RR §105.4).
  - **Filtro pela coleção ativa (`ownedOnly: true`):** usar `UserCollectionManager.GetTitle(id, ownedOnly: true)` sobre os `33` títulos físicos únicos (`1–21` Base, `22–24` *Villains of Eriador*, `25–27` *Shadowed Paths*, `28–30` *Dwellers in Darkness*, `31–33` *Spreading War*).
- **Padrão e cadência nas 6 campanhas oficiais (`resources.assets`):**
  - `91` ocorrências de `AwardTitle`: `48` em eventos/chefes de missão (`2–7` missões por campanha) e `55` prefabs de encontros aleatórios/cadeia.
  - Média prática de `0–1` título ganho por capítulo (`~4–8` ao fim da campanha), sempre premiando feitos opcionais ou escolhas ligadas tematicamente ao nome da carta.
  - Em `63/91` casos, o fluxo verifica `IsTitleEarned` antes para evitar desperdício caso o grupo já possua o título.
