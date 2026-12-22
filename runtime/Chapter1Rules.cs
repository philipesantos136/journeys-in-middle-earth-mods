// Regras puras do Capitulo 1 (9901 - Uma Festa Inesperada).
// Compativel com Add-Type do Windows PowerShell (C# 5) e com netstandard2.1 em src/JimeMods.csproj:
// sem dependencia de UnityEngine, sem using no topo e sem sintaxe C# 6+.
namespace JimeMods
{
    public enum ExteriorTileRole
    {
        Start = 0,
        ShirePath = 1,
        BagEndDoor = 2
    }

    public sealed class ExteriorTilePlan
    {
        public int Index;
        public string TileId;
        public ExteriorTileRole Role;
        public int TokenId;
        public int SecondaryTokenId;
        public string FlavorKey;
    }

    public sealed class EncounterResolution
    {
        public bool Passed;
        public bool CompletedTask;
        public bool RemoveToken;
        public bool GrantWagonTitle;
        public bool PromptHeroSelect;
        public bool ShouldSpawnWagon;
        public bool ShouldSpawnThorin;
        public int LoreDelta;
        public int ThreatDelta;
        public int InspirationDelta;
        public int FacedownFear;
        public int FacedownDamage;
        public string MessageKey;
    }

    public sealed class Chapter1State
    {
        public int RevealedTileCount = 1;
        public int RevealedSectionMask = 1;
        public int ExploredSectionMask = 1;
        public int BagEndSectionId = -1;
        public bool EnteredBagEnd;
        public bool ShowViewButton;
        public bool WagonSpawned;
        public bool WagonResolved;
        public bool WagonTitleAwarded;
        public bool HasBasketBonus;
        public bool HasBarrelBonus;
        public bool MarketDone;
        public bool GossipDone;
        public bool BridgeDwarvesDone;
        public bool LostDwarfDone;
        public bool FenceShortcutDone;
        public bool LobeliaDistracted;
        public bool GandalfClueFound;
        public bool GandalfHelped;
        public bool VillagerDone;
        public bool DespensaDone;
        public bool DwalinDone;
        public bool FiliDone;
        public bool OinGloinDone;
        public bool BomburFeastDone;
        public bool NoriCellarDone;
        public bool HallChaosDone;
        public bool BofurDone;
        public bool BilboTeaDone;
        public bool ThorinSpawned;
        public bool ContractSigned;
        public bool ContractFainted;
        public bool AlternativeEndingTriggered;
        public bool SongResolved;
        public int DespensaFails;
        public int DwalinFails;
        public int FiliFails;
        public int OinGloinFails;
        public int BomburFails;
        public int ResolvedExtraTokenMask;
        public int LastRoundEventShown;

        public void Reset()
        {
            RevealedTileCount = 1;
            RevealedSectionMask = 1;
            ExploredSectionMask = 1;
            BagEndSectionId = -1;
            EnteredBagEnd = false;
            ShowViewButton = false;
            WagonSpawned = false;
            WagonResolved = false;
            WagonTitleAwarded = false;
            HasBasketBonus = false;
            HasBarrelBonus = false;
            MarketDone = false;
            GossipDone = false;
            BridgeDwarvesDone = false;
            LostDwarfDone = false;
            FenceShortcutDone = false;
            LobeliaDistracted = false;
            GandalfClueFound = false;
            GandalfHelped = false;
            VillagerDone = false;
            DespensaDone = false;
            DwalinDone = false;
            FiliDone = false;
            OinGloinDone = false;
            BomburFeastDone = false;
            NoriCellarDone = false;
            HallChaosDone = false;
            BofurDone = false;
            BilboTeaDone = false;
            ThorinSpawned = false;
            ContractSigned = false;
            ContractFainted = false;
            AlternativeEndingTriggered = false;
            SongResolved = false;
            DespensaFails = 0;
            DwalinFails = 0;
            FiliFails = 0;
            OinGloinFails = 0;
            BomburFails = 0;
            ResolvedExtraTokenMask = 0;
            LastRoundEventShown = 0;
        }

        public bool IsSectionRevealed(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31)
            {
                return false;
            }
            return (RevealedSectionMask & (1 << sectionId)) != 0;
        }

        public void MarkSectionRevealed(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31)
            {
                return;
            }
            RevealedSectionMask |= (1 << sectionId);
            int count = CountBits(RevealedSectionMask);
            if (count > RevealedTileCount)
            {
                RevealedTileCount = count;
            }
        }

        public bool IsSectionExplored(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31)
            {
                return false;
            }
            return (ExploredSectionMask & (1 << sectionId)) != 0;
        }

        public void MarkSectionExplored(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31)
            {
                return;
            }
            ExploredSectionMask |= (1 << sectionId);
            MarkSectionRevealed(sectionId);
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            int value = mask;
            while (value != 0)
            {
                count += (value & 1);
                value = (int)(((uint)value) >> 1);
            }
            return count;
        }

        public bool IsExtraTokenDone(int tokenId)
        {
            int bit = Chapter1Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return false;
            }
            return (ResolvedExtraTokenMask & (1 << bit)) != 0;
        }

        public void MarkExtraTokenDone(int tokenId)
        {
            int bit = Chapter1Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return;
            }
            ResolvedExtraTokenMask |= (1 << bit);
        }

        public int CompletedInteriorTaskCount()
        {
            return CompletedInteriorTaskCount(Chapter1Rules.MinPlayers);
        }

        public int CompletedInteriorTaskCount(int playerCount)
        {
            int required = Chapter1Rules.GetRequiredInteriorTaskCount(playerCount);
            int count = 0;
            if (DespensaDone) count++;
            if (DwalinDone) count++;
            if (FiliDone) count++;
            if (required >= 4 && OinGloinDone) count++;
            if (required >= 5 && BomburFeastDone) count++;
            return count;
        }

        public void SaveToRules(System.Collections.Generic.List<string> rules)
        {
            if (rules == null)
            {
                return;
            }
            Chapter1Rules.ClearRuleTags(rules);

            AddFlag(rules, Chapter1Rules.TagRevealedTiles + RevealedTileCount);
            AddFlag(rules, Chapter1Rules.TagRevealedMask + RevealedSectionMask);
            AddFlag(rules, Chapter1Rules.TagExploredMask + ExploredSectionMask);
            if (BagEndSectionId >= 0) AddFlag(rules, Chapter1Rules.TagBagEndSection + BagEndSectionId);
            if (EnteredBagEnd)
            {
                AddFlag(rules, Chapter1Rules.TagEnteredBagEnd);
                // Mantem compatibilidade com a tag legada de persistencia da ADR 017.
                AddFlag(rules, Chapter1Rules.TagLegacyTestPassed);
            }
            if (ShowViewButton) AddFlag(rules, Chapter1Rules.TagShowViewButton);
            if (WagonSpawned) AddFlag(rules, Chapter1Rules.TagWagonSpawned);
            if (WagonResolved) AddFlag(rules, Chapter1Rules.TagWagonResolved);
            if (WagonTitleAwarded) AddFlag(rules, Chapter1Rules.TagWagonTitleAwarded);
            if (HasBasketBonus) AddFlag(rules, Chapter1Rules.TagHasBasketBonus);
            if (HasBarrelBonus) AddFlag(rules, Chapter1Rules.TagHasBarrelBonus);
            if (MarketDone) AddFlag(rules, Chapter1Rules.TagMarketDone);
            if (GossipDone) AddFlag(rules, Chapter1Rules.TagGossipDone);
            if (BridgeDwarvesDone) AddFlag(rules, Chapter1Rules.TagBridgeDwarvesDone);
            if (LostDwarfDone) AddFlag(rules, Chapter1Rules.TagLostDwarfDone);
            if (FenceShortcutDone) AddFlag(rules, Chapter1Rules.TagFenceShortcutDone);
            if (LobeliaDistracted) AddFlag(rules, Chapter1Rules.TagLobeliaDistracted);
            if (GandalfClueFound) AddFlag(rules, Chapter1Rules.TagGandalfClueFound);
            if (GandalfHelped) AddFlag(rules, Chapter1Rules.TagGandalfHelped);
            if (VillagerDone) AddFlag(rules, Chapter1Rules.TagVillagerDone);
            if (DespensaDone) AddFlag(rules, Chapter1Rules.TagDespensaDone);
            if (DwalinDone) AddFlag(rules, Chapter1Rules.TagDwalinDone);
            if (FiliDone) AddFlag(rules, Chapter1Rules.TagFiliDone);
            if (OinGloinDone) AddFlag(rules, Chapter1Rules.TagOinGloinDone);
            if (BomburFeastDone) AddFlag(rules, Chapter1Rules.TagBomburFeastDone);
            if (NoriCellarDone) AddFlag(rules, Chapter1Rules.TagNoriCellarDone);
            if (HallChaosDone) AddFlag(rules, Chapter1Rules.TagHallChaosDone);
            if (BofurDone) AddFlag(rules, Chapter1Rules.TagBofurDone);
            if (BilboTeaDone) AddFlag(rules, Chapter1Rules.TagBilboTeaDone);
            if (ThorinSpawned) AddFlag(rules, Chapter1Rules.TagThorinSpawned);
            if (ContractSigned)
            {
                AddFlag(rules, Chapter1Rules.TagContractSigned);
                AddFlag(rules, Chapter1Rules.TagCap2BonusInspiration);
            }
            if (ContractFainted)
            {
                AddFlag(rules, Chapter1Rules.TagContractFainted);
                AddFlag(rules, Chapter1Rules.TagCap2PenaltyFear);
            }
            if (AlternativeEndingTriggered) AddFlag(rules, Chapter1Rules.TagAlternativeEnding);
            if (SongResolved) AddFlag(rules, Chapter1Rules.TagSongResolved);
            if (DespensaFails > 0) AddFlag(rules, Chapter1Rules.TagDespensaFails + DespensaFails);
            if (DwalinFails > 0) AddFlag(rules, Chapter1Rules.TagDwalinFails + DwalinFails);
            if (FiliFails > 0) AddFlag(rules, Chapter1Rules.TagFiliFails + FiliFails);
            if (OinGloinFails > 0) AddFlag(rules, Chapter1Rules.TagOinGloinFails + OinGloinFails);
            if (BomburFails > 0) AddFlag(rules, Chapter1Rules.TagBomburFails + BomburFails);
            if (ResolvedExtraTokenMask != 0) AddFlag(rules, Chapter1Rules.TagResolvedExtraMask + ResolvedExtraTokenMask);
            if (LastRoundEventShown > 0) AddFlag(rules, Chapter1Rules.TagLastRoundEvent + LastRoundEventShown);
        }

        public void LoadFromRules(System.Collections.Generic.List<string> rules)
        {
            Reset();
            if (rules == null)
            {
                return;
            }
            bool hasRevMask = false;
            bool hasExpMask = false;
            for (int i = 0; i < rules.Count; i++)
            {
                string tag = rules[i];
                if (string.IsNullOrEmpty(tag))
                {
                    continue;
                }
                if (tag == Chapter1Rules.TagEnteredBagEnd || tag == Chapter1Rules.TagLegacyTestPassed)
                {
                    EnteredBagEnd = true;
                }
                else if (tag == Chapter1Rules.TagShowViewButton) ShowViewButton = true;
                else if (tag == Chapter1Rules.TagWagonSpawned) WagonSpawned = true;
                else if (tag == Chapter1Rules.TagWagonResolved) WagonResolved = true;
                else if (tag == Chapter1Rules.TagWagonTitleAwarded) WagonTitleAwarded = true;
                else if (tag == Chapter1Rules.TagHasBasketBonus) HasBasketBonus = true;
                else if (tag == Chapter1Rules.TagHasBarrelBonus) HasBarrelBonus = true;
                else if (tag == Chapter1Rules.TagMarketDone) MarketDone = true;
                else if (tag == Chapter1Rules.TagGossipDone) GossipDone = true;
                else if (tag == Chapter1Rules.TagBridgeDwarvesDone) BridgeDwarvesDone = true;
                else if (tag == Chapter1Rules.TagLostDwarfDone) LostDwarfDone = true;
                else if (tag == Chapter1Rules.TagFenceShortcutDone) FenceShortcutDone = true;
                else if (tag == Chapter1Rules.TagLobeliaDistracted) LobeliaDistracted = true;
                else if (tag == Chapter1Rules.TagGandalfClueFound) GandalfClueFound = true;
                else if (tag == Chapter1Rules.TagGandalfHelped) GandalfHelped = true;
                else if (tag == Chapter1Rules.TagVillagerDone) VillagerDone = true;
                else if (tag == Chapter1Rules.TagDespensaDone) DespensaDone = true;
                else if (tag == Chapter1Rules.TagDwalinDone) DwalinDone = true;
                else if (tag == Chapter1Rules.TagFiliDone) FiliDone = true;
                else if (tag == Chapter1Rules.TagOinGloinDone) OinGloinDone = true;
                else if (tag == Chapter1Rules.TagBomburFeastDone) BomburFeastDone = true;
                else if (tag == Chapter1Rules.TagNoriCellarDone) NoriCellarDone = true;
                else if (tag == Chapter1Rules.TagHallChaosDone) HallChaosDone = true;
                else if (tag == Chapter1Rules.TagBofurDone) BofurDone = true;
                else if (tag == Chapter1Rules.TagBilboTeaDone) BilboTeaDone = true;
                else if (tag == Chapter1Rules.TagThorinSpawned) ThorinSpawned = true;
                else if (tag == Chapter1Rules.TagContractSigned) ContractSigned = true;
                else if (tag == Chapter1Rules.TagContractFainted) ContractFainted = true;
                else if (tag == Chapter1Rules.TagAlternativeEnding) AlternativeEndingTriggered = true;
                else if (tag == Chapter1Rules.TagSongResolved) SongResolved = true;
                else if (tag.StartsWith(Chapter1Rules.TagRevealedTiles))
                {
                    RevealedTileCount = ParseTrailingInt(tag, Chapter1Rules.TagRevealedTiles, 1);
                }
                else if (tag.StartsWith(Chapter1Rules.TagRevealedMask))
                {
                    RevealedSectionMask = ParseTrailingInt(tag, Chapter1Rules.TagRevealedMask, 1);
                    hasRevMask = true;
                }
                else if (tag.StartsWith(Chapter1Rules.TagExploredMask))
                {
                    ExploredSectionMask = ParseTrailingInt(tag, Chapter1Rules.TagExploredMask, 1);
                    hasExpMask = true;
                }
                else if (tag.StartsWith(Chapter1Rules.TagBagEndSection))
                {
                    BagEndSectionId = ParseTrailingInt(tag, Chapter1Rules.TagBagEndSection, -1);
                }
                else if (tag.StartsWith(Chapter1Rules.TagDespensaFails))
                {
                    DespensaFails = ParseTrailingInt(tag, Chapter1Rules.TagDespensaFails, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagDwalinFails))
                {
                    DwalinFails = ParseTrailingInt(tag, Chapter1Rules.TagDwalinFails, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagFiliFails))
                {
                    FiliFails = ParseTrailingInt(tag, Chapter1Rules.TagFiliFails, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagOinGloinFails))
                {
                    OinGloinFails = ParseTrailingInt(tag, Chapter1Rules.TagOinGloinFails, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagBomburFails))
                {
                    BomburFails = ParseTrailingInt(tag, Chapter1Rules.TagBomburFails, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagResolvedExtraMask))
                {
                    ResolvedExtraTokenMask = ParseTrailingInt(tag, Chapter1Rules.TagResolvedExtraMask, 0);
                }
                else if (tag.StartsWith(Chapter1Rules.TagLastRoundEvent))
                {
                    LastRoundEventShown = ParseTrailingInt(tag, Chapter1Rules.TagLastRoundEvent, 0);
                }
            }
            // Compatibilidade com saves legados que so possuem 9901_TILES_REVELADOS_.
            if (!hasRevMask && RevealedTileCount > 1)
            {
                int mask = 0;
                int limit = RevealedTileCount > 30 ? 30 : RevealedTileCount;
                for (int b = 0; b < limit; b++)
                {
                    mask |= (1 << b);
                }
                RevealedSectionMask = mask;
            }
            if (!hasExpMask)
            {
                ExploredSectionMask = RevealedSectionMask;
            }
            if (EnteredBagEnd)
            {
                ShowViewButton = true;
            }
        }

        private static void AddFlag(System.Collections.Generic.List<string> rules, string tag)
        {
            if (!rules.Contains(tag))
            {
                rules.Add(tag);
            }
        }

        private static int ParseTrailingInt(string tag, string prefix, int fallback)
        {
            int parsed;
            if (int.TryParse(tag.Substring(prefix.Length), out parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }

    public static class Chapter1Rules
    {
        public const int CampaignId = 99;
        public const int AdventureId = 9901;
        public const int PrologueCutsceneId = 99001;

        // Titulo oficial 29_Sly Tongue ("Espertalhao") validado em sharedassets0.assets.
        public const int TitleSlyTongueId = 29;
        public const string TitleSlyTongueNameKey = "TITLE_SLY_TONGUE";
        public const int WagonTileIndex = 0;

        // JiME exige minimo de 2 herois; mod SevenPlayers expande ate 7.
        public const int MinPlayers = 2;
        public const int MaxPlayers = 7;

        public const int MinExteriorTiles = 6;
        public const int MaxExteriorTiles = 11;
        public const int BaseThreatLimit = 14;
        public const int ThreatPerPlayer = 12;
        public const int MaxFailsBeforeAutoAdvance = 2;

        // Catalogo curado de tiles rurais/vila do Core Set (JME01) sem cavernas, tumulos ou ruinas sombrias.
        public static readonly string[] ShireCoreTileIds = new string[] { "203A", "300B", "202A", "207A", "303A", "302A" };
        public static readonly string[] ShireExtraTileIds = new string[] { "205B", "304B", "209B", "400A", "204A", "102A", "103A" };

        // Tokens da faixa exclusiva 9901..9999 (sem colidir com IDs nativos).
        // Nao existe TokenExploreBase: o pool PoolTokens3D_Generic_Circle nao possui material para
        // Circle_Explore (1); o jogo oficial usa sempre tile.ExploreNode nativo em cada peca.
        public const int TokenDoor = 9901;
        public const int TokenMarket = 9910;
        public const int TokenGossipNeighbors = 9911;
        public const int TokenBridgeDwarves = 9912;
        public const int TokenFallenBarrel = 9913;
        public const int TokenLostDwarf = 9914;
        public const int TokenFenceShortcut = 9915;
        public const int TokenVillager = 9920;
        public const int TokenGandalfClue = 9921;
        public const int TokenLobelia = 9922;
        public const int TokenBasket = 9923;
        public const int TokenWagon = 9924;
        public const int TokenExtraSearchBase = 9925;
        public const int TokenDespensa = 9930;
        public const int TokenDwalin = 9931;
        public const int TokenFili = 9932;
        public const int TokenGandalf = 9933;
        public const int TokenBofur = 9934;
        public const int TokenBilboTea = 9935;
        public const int TokenOinGloin = 9936;
        public const int TokenBomburFeast = 9937;
        public const int TokenNoriCellar = 9938;
        public const int TokenHallChaos = 9939;
        public const int TokenThorin = 9940;
        public const int TokenTerrainTable = 9950;
        public const int TokenTerrainBarrel = 9951;
        public const int TokenTerrainFire = 9952;
        public const int TokenTerrainTable2 = 9953;
        // Encontros exteriores extras (3..7 jogadores), fora da faixa interior 9930..9960.
        public const int TokenDockPonies = 9961;
        public const int TokenBarnWatch = 9962;
        public const int TokenFlowerPicnic = 9963;
        public const int TokenStreamFootprints = 9964;
        public const int TokenCabinChimney = 9965;
        public const int TokenCabinDog = 9966;
        public const int TokenCreekDwarf = 9967;
        public const int TokenCartRut = 9968;
        public const int TokenLakesideFisherman = 9969;
        public const int TokenLakesideRumor = 9970;

        // Prefixo das flags persistidas em SerializedGame.CurrentAdventureRules.
        public const string RulePrefix = "9901_";
        public const string TagLegacyTestPassed = "9901_TEST_PASSED";
        public const string TagEnteredBagEnd = "9901_ENTROU_BOLSAO";
        public const string TagShowViewButton = "9901_SHOW_VIEW_BTN";
        public const string TagWagonSpawned = "9901_CARROCA_SPAWN";
        public const string TagWagonResolved = "9901_CARROCA_RESOLVIDA";
        public const string TagWagonTitleAwarded = "9901_TITULO_ESPERTALHAO";
        public const string TagHasBasketBonus = "9901_BONUS_CESTA";
        public const string TagHasBarrelBonus = "9901_BONUS_BARRIL";
        public const string TagMarketDone = "9901_MERCADO_OK";
        public const string TagGossipDone = "9901_VIZINHOS_OK";
        public const string TagBridgeDwarvesDone = "9901_PONTE_ANOES_OK";
        public const string TagLostDwarfDone = "9901_ORI_OK";
        public const string TagFenceShortcutDone = "9901_ATALHO_CERCA_OK";
        public const string TagLobeliaDistracted = "9901_LOBELIA_DESPISTADA";
        public const string TagGandalfClueFound = "9901_PISTA_GANDALF";
        public const string TagGandalfHelped = "9901_GANDALF_AJUDOU";
        public const string TagVillagerDone = "9901_ALDEAO_OK";
        public const string TagDespensaDone = "9901_DESPENSA_PRONTA";
        public const string TagDwalinDone = "9901_ANOES_SERVIDOS_1";
        public const string TagFiliDone = "9901_ANOES_SERVIDOS_2";
        public const string TagOinGloinDone = "9901_OIN_OK";
        public const string TagBomburFeastDone = "9901_BOMBUR_OK";
        public const string TagNoriCellarDone = "9901_NORI_OK";
        public const string TagHallChaosDone = "9901_HALL_OK";
        public const string TagBofurDone = "9901_BOFUR_OK";
        public const string TagBilboTeaDone = "9901_BAIXELA_OK";
        public const string TagThorinSpawned = "9901_THORIN_CHEGOU";
        public const string TagContractSigned = "9901_CONTRATO_ASSINADO";
        public const string TagContractFainted = "9901_CONTRATO_DESMAIO";
        public const string TagAlternativeEnding = "9901_FINAL_ALTERNATIVO";
        public const string TagSongResolved = "9901_CANCAO_OK";
        public const string TagCap2BonusInspiration = "9901_BONUS_CAP2_INSPIRACAO";
        public const string TagCap2PenaltyFear = "9901_PENALIDADE_CAP2_MEDO";
        public const string TagRevealedTiles = "9901_TILES_REVELADOS_";
        public const string TagRevealedMask = "9901_REV_MASK_";
        public const string TagExploredMask = "9901_EXP_MASK_";
        public const string TagBagEndSection = "9901_BAGEND_SEC_";
        public const string TagDespensaFails = "9901_FALHAS_DESPENSA_";
        public const string TagDwalinFails = "9901_FALHAS_DWALIN_";
        public const string TagFiliFails = "9901_FALHAS_FILI_";
        public const string TagOinGloinFails = "9901_FALHAS_OIN_";
        public const string TagBomburFails = "9901_FALHAS_BOMBUR_";
        public const string TagResolvedExtraMask = "9901_EXTRA_MASK_";
        public const string TagLastRoundEvent = "9901_ROUND_EVT_";

        public static int ClampPlayerCount(int playerCount)
        {
            if (playerCount < MinPlayers) return MinPlayers;
            if (playerCount > MaxPlayers) return MaxPlayers;
            return playerCount;
        }

        public static int CalculateExteriorTileCount(int playerCount)
        {
            int total = 4 + ClampPlayerCount(playerCount);
            if (total < MinExteriorTiles) return MinExteriorTiles;
            if (total > MaxExteriorTiles) return MaxExteriorTiles;
            return total;
        }

        public static int GetThreatLimit(int playerCount)
        {
            return BaseThreatLimit + ThreatPerPlayer * ClampPlayerCount(playerCount);
        }

        public static int GetRequiredInteriorTaskCount(int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            if (p >= 6) return 5;
            if (p >= 4) return 4;
            return 3;
        }

        public static int GetSongMaxCounter(int playerCount)
        {
            int scaled = ClampPlayerCount(playerCount) * 3;
            return scaled < 12 ? 12 : scaled;
        }

        public static bool IsInteriorTokenId(int tokenId)
        {
            return tokenId >= TokenDespensa && tokenId <= 9960;
        }

        public static bool IsExtraExteriorTokenId(int tokenId)
        {
            return (tokenId >= TokenExtraSearchBase && tokenId < TokenDespensa) ||
                   (tokenId >= TokenDockPonies && tokenId <= TokenLakesideRumor);
        }

        public static bool IsExteriorThreatTokenId(int tokenId)
        {
            return tokenId == TokenLobelia ||
                   tokenId == TokenGossipNeighbors ||
                   tokenId == TokenBridgeDwarves ||
                   tokenId == TokenBarnWatch ||
                   tokenId == TokenCabinDog ||
                   tokenId == TokenLakesideRumor;
        }

        public static int GetExtraTokenBitIndex(int tokenId)
        {
            if (tokenId >= TokenDockPonies && tokenId <= TokenLakesideRumor)
            {
                return tokenId - TokenDockPonies;
            }
            if (tokenId >= TokenExtraSearchBase && tokenId < TokenDespensa)
            {
                return 10 + (tokenId - TokenExtraSearchBase);
            }
            return -1;
        }

        public static bool IsThreatAlternateEnding(int currentThreat, int threatLimit)
        {
            return threatLimit > 1 && currentThreat >= threatLimit - 1;
        }

        public static bool ShouldHideBattleboardOnSceneLoad(bool isChapter1LoadingOrActive, bool isLevelLoading, bool enteredBagEnd, bool isBattleboardViewActive)
        {
            if (!isChapter1LoadingOrActive)
            {
                return false;
            }
            if (isLevelLoading)
            {
                return true;
            }
            return !enteredBagEnd || !isBattleboardViewActive;
        }

        public static void ClearRuleTags(System.Collections.Generic.List<string> rules)
        {
            if (rules == null)
            {
                return;
            }
            for (int i = rules.Count - 1; i >= 0; i--)
            {
                if (rules[i] != null && rules[i].StartsWith(RulePrefix))
                {
                    rules.RemoveAt(i);
                }
            }
        }

        // PoolTokens3D_Generic_Circle contem materiais apenas para Search(2), Threat(3),
        // Dwarf(4), Elf(5), Hobbit(6) e Human(7). Circle_Explore(1) gera disco magenta.
        public static bool IsValidSpawnedCircleToken(int tokenType)
        {
            return tokenType >= 2 && tokenType <= 7;
        }

        public static int[] ComputeAdjacentHiddenSections(int[] neighborSectionIds, int revealedMask)
        {
            if (neighborSectionIds == null || neighborSectionIds.Length == 0)
            {
                return new int[0];
            }
            System.Collections.Generic.List<int> result = new System.Collections.Generic.List<int>(neighborSectionIds.Length);
            for (int i = 0; i < neighborSectionIds.Length; i++)
            {
                int id = neighborSectionIds[i];
                if (id < 0 || id >= 31)
                {
                    continue;
                }
                if ((revealedMask & (1 << id)) != 0)
                {
                    continue;
                }
                if (!result.Contains(id))
                {
                    result.Add(id);
                }
            }
            return result.ToArray();
        }

        public static System.Collections.Generic.List<ExteriorTilePlan> BuildExteriorPlan(int playerCount)
        {
            int total = CalculateExteriorTileCount(playerCount);
            int[] linearDistances = new int[total];
            for (int i = 0; i < total; i++)
            {
                linearDistances[i] = i;
            }
            return AssignSectionRoles(total, linearDistances);
        }

        public static System.Collections.Generic.List<ExteriorTilePlan> AssignSectionRoles(int sectionCount, int[] bfsDistancesFromStart)
        {
            int total = sectionCount < 1 ? 1 : sectionCount;
            System.Collections.Generic.List<ExteriorTilePlan> plan = new System.Collections.Generic.List<ExteriorTilePlan>(total);

            for (int i = 0; i < total; i++)
            {
                ExteriorTilePlan slot = new ExteriorTilePlan();
                slot.Index = i;
                slot.Role = (i == 0) ? ExteriorTileRole.Start : ExteriorTileRole.ShirePath;
                slot.TokenId = 0;
                slot.FlavorKey = (i == 0) ? "CH1_TILE_DESC_START" : "CH1_TILE_DESC_EXTRA";
                plan.Add(slot);
            }

            if (total == 1)
            {
                plan[0].Role = ExteriorTileRole.BagEndDoor;
                plan[0].TokenId = TokenDoor;
                plan[0].FlavorKey = "CH1_TILE_DESC_BAG_END";
                return plan;
            }

            // Seleciona a secao mais distante de Section 0 por BFS como Colina de Bolsao.
            int bagEndIndex = total - 1;
            int maxDist = -1;
            for (int i = 1; i < total; i++)
            {
                int dist = (bfsDistancesFromStart != null && i < bfsDistancesFromStart.Length) ? bfsDistancesFromStart[i] : i;
                if (dist > maxDist || (dist == maxDist && i > bagEndIndex))
                {
                    maxDist = dist;
                    bagEndIndex = i;
                }
            }

            plan[bagEndIndex].Role = ExteriorTileRole.BagEndDoor;
            plan[bagEndIndex].TokenId = TokenDoor;
            plan[bagEndIndex].FlavorKey = "CH1_TILE_DESC_BAG_END";

            // Ordena secoes intermediarias por distancia BFS crescente (Lobelia fica por ultimo, perto de Bolsao).
            System.Collections.Generic.List<int> middle = new System.Collections.Generic.List<int>(total - 2);
            for (int i = 1; i < total; i++)
            {
                if (i != bagEndIndex)
                {
                    middle.Add(i);
                }
            }
            for (int a = 0; a < middle.Count; a++)
            {
                for (int b = a + 1; b < middle.Count; b++)
                {
                    int idxA = middle[a];
                    int idxB = middle[b];
                    int distA = (bfsDistancesFromStart != null && idxA < bfsDistancesFromStart.Length) ? bfsDistancesFromStart[idxA] : idxA;
                    int distB = (bfsDistancesFromStart != null && idxB < bfsDistancesFromStart.Length) ? bfsDistancesFromStart[idxB] : idxB;
                    if (distB < distA || (distB == distA && idxB < idxA))
                    {
                        middle[a] = idxB;
                        middle[b] = idxA;
                    }
                }
            }

            int extraCounter = 0;
            if (middle.Count <= 3)
            {
                // Solo (5 secoes -> 3 intermediarias): Cesta fica no Start (0) garantindo os 4 encontros core.
                plan[0].TokenId = TokenBasket;
                plan[0].FlavorKey = "CH1_TILE_DESC_START_BASKET";

                int[] soloTokens = new int[] { TokenVillager, TokenGandalfClue, TokenLobelia };
                string[] soloFlavors = new string[]
                {
                    "CH1_TILE_DESC_VILLAGER",
                    "CH1_TILE_DESC_GANDALF_CLUE",
                    "CH1_TILE_DESC_LOBELIA"
                };
                for (int m = 0; m < middle.Count; m++)
                {
                    int secIdx = middle[m];
                    plan[secIdx].TokenId = soloTokens[m];
                    plan[secIdx].FlavorKey = soloFlavors[m];
                }
            }
            else
            {
                // 6..10 secoes: todos os 4 core ficam em secoes intermediarias, com Lobelia perto de Bolsao.
                int lastMidIdx = middle[middle.Count - 1];
                plan[lastMidIdx].TokenId = TokenLobelia;
                plan[lastMidIdx].FlavorKey = "CH1_TILE_DESC_LOBELIA";

                int[] earlyTokens = new int[] { TokenVillager, TokenGandalfClue, TokenBasket };
                string[] earlyFlavors = new string[]
                {
                    "CH1_TILE_DESC_VILLAGER",
                    "CH1_TILE_DESC_GANDALF_CLUE",
                    "CH1_TILE_DESC_BASKET"
                };

                for (int m = 0; m < middle.Count - 1; m++)
                {
                    int secIdx = middle[m];
                    if (m < earlyTokens.Length)
                    {
                        plan[secIdx].TokenId = earlyTokens[m];
                        plan[secIdx].FlavorKey = earlyFlavors[m];
                    }
                    else
                    {
                        plan[secIdx].TokenId = TokenExtraSearchBase + extraCounter;
                        plan[secIdx].FlavorKey = "CH1_TILE_DESC_EXTRA";
                        extraCounter++;
                    }
                }
            }

            return plan;
        }

        public static bool IsShireSafeTileId(string tileId)
        {
            if (string.IsNullOrEmpty(tileId))
            {
                return false;
            }
            for (int i = 0; i < ShireCoreTileIds.Length; i++)
            {
                if (ShireCoreTileIds[i] == tileId) return true;
            }
            for (int i = 0; i < ShireExtraTileIds.Length; i++)
            {
                if (ShireExtraTileIds[i] == tileId) return true;
            }
            return false;
        }

        public static System.Collections.Generic.List<ExteriorTilePlan> AssignSectionRolesByTiles(string[] sectionTileIds, int[] bfsDistancesFromStart)
        {
            int total = (sectionTileIds != null && sectionTileIds.Length > 0) ? sectionTileIds.Length : 1;
            System.Collections.Generic.List<ExteriorTilePlan> plan = new System.Collections.Generic.List<ExteriorTilePlan>(total);

            for (int i = 0; i < total; i++)
            {
                string tid = (sectionTileIds != null && i < sectionTileIds.Length && !string.IsNullOrEmpty(sectionTileIds[i]))
                    ? sectionTileIds[i]
                    : string.Empty;
                ExteriorTilePlan slot = new ExteriorTilePlan();
                slot.Index = i;
                slot.TileId = tid;
                slot.Role = (i == 0) ? ExteriorTileRole.Start : ExteriorTileRole.ShirePath;
                slot.TokenId = 0;
                slot.SecondaryTokenId = 0;
                slot.FlavorKey = (i == 0) ? "CH1_TILE_DESC_203A" : GetExtraFlavorKeyForTile(tid);
                plan.Add(slot);
            }

            if (total == 1)
            {
                plan[0].Role = ExteriorTileRole.BagEndDoor;
                plan[0].TokenId = TokenDoor;
                plan[0].FlavorKey = "CH1_TILE_DESC_302A";
                return plan;
            }

            // Secao inicial (0): trilha de entrada com pista de Gandalf imediata na Rodada 1.
            plan[0].Role = ExteriorTileRole.Start;
            plan[0].TokenId = TokenGandalfClue;
            plan[0].SecondaryTokenId = 0;
            plan[0].FlavorKey = plan[0].TileId == "203A" ? "CH1_TILE_DESC_203A" : GetExtraFlavorKeyForTile(plan[0].TileId);
            if (plan[0].FlavorKey == "CH1_TILE_DESC_EXTRA")
            {
                plan[0].FlavorKey = "CH1_TILE_DESC_203A";
            }

            // Bolsao: prefere 302A (Colina ingreme); fallback para secao mais distante por BFS.
            int bagEndIndex = -1;
            for (int i = 1; i < total; i++)
            {
                if (plan[i].TileId == "302A")
                {
                    bagEndIndex = i;
                    break;
                }
            }
            if (bagEndIndex < 0)
            {
                bagEndIndex = total - 1;
                int maxDist = -1;
                for (int i = 1; i < total; i++)
                {
                    int dist = (bfsDistancesFromStart != null && i < bfsDistancesFromStart.Length) ? bfsDistancesFromStart[i] : i;
                    if (dist > maxDist || (dist == maxDist && i > bagEndIndex))
                    {
                        maxDist = dist;
                        bagEndIndex = i;
                    }
                }
            }

            plan[bagEndIndex].Role = ExteriorTileRole.BagEndDoor;
            plan[bagEndIndex].TokenId = TokenDoor;
            plan[bagEndIndex].SecondaryTokenId = TokenFenceShortcut;
            plan[bagEndIndex].FlavorKey = "CH1_TILE_DESC_302A";

            // Mapeia encontros diretamente para a arte fisica de cada peca curada.
            System.Collections.Generic.List<int> assigned = new System.Collections.Generic.List<int>();
            assigned.Add(TokenGandalfClue);
            assigned.Add(TokenDoor);
            assigned.Add(TokenFenceShortcut);

            int extraCounter = 0;
            for (int i = 1; i < total; i++)
            {
                if (i == bagEndIndex) continue;
                string tid = plan[i].TileId;
                if (tid == "300B")
                {
                    plan[i].TokenId = TokenMarket;
                    plan[i].SecondaryTokenId = TokenGossipNeighbors;
                    plan[i].FlavorKey = "CH1_TILE_DESC_300B";
                    assigned.Add(TokenMarket);
                    assigned.Add(TokenGossipNeighbors);
                }
                else if (tid == "202A")
                {
                    plan[i].TokenId = TokenVillager;
                    plan[i].SecondaryTokenId = TokenBasket;
                    plan[i].FlavorKey = "CH1_TILE_DESC_202A";
                    assigned.Add(TokenVillager);
                    assigned.Add(TokenBasket);
                }
                else if (tid == "207A")
                {
                    plan[i].TokenId = TokenBridgeDwarves;
                    plan[i].SecondaryTokenId = TokenFallenBarrel;
                    plan[i].FlavorKey = "CH1_TILE_DESC_207A";
                    assigned.Add(TokenBridgeDwarves);
                    assigned.Add(TokenFallenBarrel);
                }
                else if (tid == "303A")
                {
                    plan[i].TokenId = TokenLobelia;
                    plan[i].SecondaryTokenId = TokenLostDwarf;
                    plan[i].FlavorKey = "CH1_TILE_DESC_303A";
                    assigned.Add(TokenLobelia);
                    assigned.Add(TokenLostDwarf);
                }
                else if (tid == "205B")
                {
                    plan[i].TokenId = TokenDockPonies;
                    plan[i].SecondaryTokenId = TokenBarnWatch;
                    plan[i].FlavorKey = "CH1_TILE_DESC_205B";
                    assigned.Add(TokenDockPonies);
                    assigned.Add(TokenBarnWatch);
                }
                else if (tid == "304B")
                {
                    plan[i].TokenId = TokenFlowerPicnic;
                    plan[i].SecondaryTokenId = TokenStreamFootprints;
                    plan[i].FlavorKey = "CH1_TILE_DESC_304B";
                    assigned.Add(TokenFlowerPicnic);
                    assigned.Add(TokenStreamFootprints);
                }
                else if (tid == "209B")
                {
                    plan[i].TokenId = TokenCabinChimney;
                    plan[i].SecondaryTokenId = TokenCabinDog;
                    plan[i].FlavorKey = "CH1_TILE_DESC_209B";
                    assigned.Add(TokenCabinChimney);
                    assigned.Add(TokenCabinDog);
                }
                else if (tid == "400A")
                {
                    plan[i].TokenId = TokenCreekDwarf;
                    plan[i].SecondaryTokenId = TokenCartRut;
                    plan[i].FlavorKey = "CH1_TILE_DESC_400A";
                    assigned.Add(TokenCreekDwarf);
                    assigned.Add(TokenCartRut);
                }
                else if (tid == "204A")
                {
                    plan[i].TokenId = TokenLakesideFisherman;
                    plan[i].SecondaryTokenId = TokenLakesideRumor;
                    plan[i].FlavorKey = "CH1_TILE_DESC_204A";
                    assigned.Add(TokenLakesideFisherman);
                    assigned.Add(TokenLakesideRumor);
                }
                else
                {
                    plan[i].FlavorKey = GetExtraFlavorKeyForTile(tid);
                }
            }

            // Fallback / extras: garante zero tiles vazios mesmo fora da sequencia padrao.
            int[] fallbackPool = new int[] { TokenMarket, TokenVillager, TokenLobelia, TokenBasket, TokenGossipNeighbors, TokenBridgeDwarves, TokenFallenBarrel, TokenLostDwarf };
            int fbIdx = 0;
            for (int i = 1; i < total; i++)
            {
                if (i == bagEndIndex || plan[i].TokenId > 0) continue;
                while (fbIdx < fallbackPool.Length && assigned.Contains(fallbackPool[fbIdx]))
                {
                    fbIdx++;
                }
                if (fbIdx < fallbackPool.Length)
                {
                    plan[i].TokenId = fallbackPool[fbIdx];
                    assigned.Add(fallbackPool[fbIdx]);
                    fbIdx++;
                }
                else
                {
                    plan[i].TokenId = TokenExtraSearchBase + extraCounter;
                    extraCounter++;
                }
            }

            return plan;
        }

        private static string GetExtraFlavorKeyForTile(string tileId)
        {
            if (tileId == "203A") return "CH1_TILE_DESC_203A";
            if (tileId == "300B") return "CH1_TILE_DESC_300B";
            if (tileId == "202A") return "CH1_TILE_DESC_202A";
            if (tileId == "207A") return "CH1_TILE_DESC_207A";
            if (tileId == "303A") return "CH1_TILE_DESC_303A";
            if (tileId == "302A") return "CH1_TILE_DESC_302A";
            if (tileId == "205B") return "CH1_TILE_DESC_205B";
            if (tileId == "304B") return "CH1_TILE_DESC_304B";
            if (tileId == "209B") return "CH1_TILE_DESC_209B";
            if (tileId == "400A") return "CH1_TILE_DESC_400A";
            if (tileId == "204A") return "CH1_TILE_DESC_204A";
            if (tileId == "102A") return "CH1_TILE_DESC_102A";
            if (tileId == "103A") return "CH1_TILE_DESC_103A";
            return "CH1_TILE_DESC_EXTRA";
        }

        public static int GetWagonDifficulty(Chapter1State state)
        {
            return (state != null && state.LobeliaDistracted) ? 2 : 3;
        }

        public static int GetDespensaDifficulty(Chapter1State state)
        {
            return (state != null && state.HasBasketBonus) ? 1 : 2;
        }

        public static int GetDwalinDifficulty(Chapter1State state)
        {
            return (state != null && state.HasBarrelBonus) ? 1 : 2;
        }

        public static EncounterResolution EnterBagEnd(Chapter1State state, int lateHeroCount)
        {
            EncounterResolution res = new EncounterResolution();
            if (state == null)
            {
                return res;
            }
            state.EnteredBagEnd = true;
            state.ShowViewButton = true;
            res.Passed = true;
            res.CompletedTask = true;
            res.RemoveToken = false;

            if (!state.WagonSpawned)
            {
                state.WagonSpawned = true;
                res.ShouldSpawnWagon = true;
            }

            if (lateHeroCount <= 0)
            {
                res.LoreDelta = 1;
                res.MessageKey = "CH1_DOOR_ENTER_ALL_TOGETHER";
            }
            else
            {
                res.MessageKey = "CH1_DOOR_ENTER_WITH_LATE";
            }
            return res;
        }

        public static EncounterResolution ResolveDoorLateHero(int successes)
        {
            EncounterResolution res = new EncounterResolution();
            int clamped = successes < 0 ? 0 : successes;
            // RR #22.9-22.11: cada sucesso nega 1 medo virado para baixo (2 medos base).
            int fear = 2 - clamped;
            if (fear < 0) fear = 0;

            res.FacedownFear = fear;
            res.Passed = (fear == 0);
            res.ThreatDelta = fear > 0 ? 1 : 0;
            res.MessageKey = fear == 0 ? "CH1_DOOR_LATE_PASS" : (fear == 1 ? "CH1_DOOR_LATE_PARTIAL" : "CH1_DOOR_LATE_FAIL");
            return res;
        }

        public static EncounterResolution ResolveExteriorEncounter(int tokenId, int successes, Chapter1State state)
        {
            return ResolveExteriorEncounter(tokenId, successes, state, 0);
        }

        public static EncounterResolution ResolveExteriorEncounter(int tokenId, int successes, Chapter1State state, int choiceIndex)
        {
            EncounterResolution res = new EncounterResolution();
            if (tokenId == TokenMarket)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    if (state != null) state.MarketDone = true;
                    if (choiceIndex == 1)
                    {
                        res.InspirationDelta = 1;
                        if (state != null) state.HasBasketBonus = true;
                        res.MessageKey = "CH1_MARKET_PASS_FOOD";
                    }
                    else
                    {
                        res.LoreDelta = 1;
                        res.MessageKey = "CH1_MARKET_PASS_LORE";
                    }
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_MARKET_FAIL";
                }
            }
            else if (tokenId == TokenGossipNeighbors)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_GOSSIP_PASS";
                    if (state != null) state.GossipDone = true;
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_GOSSIP_FAIL";
                }
            }
            else if (tokenId == TokenBridgeDwarves)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -1;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_BRIDGE_DWARVES_PASS";
                    if (state != null) state.BridgeDwarvesDone = true;
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_BRIDGE_DWARVES_FAIL";
                }
            }
            else if (tokenId == TokenFallenBarrel)
            {
                res.RemoveToken = true;
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_BARREL_PASS";
                    if (state != null) state.HasBarrelBonus = true;
                }
                else
                {
                    res.FacedownDamage = 1;
                    res.MessageKey = "CH1_BARREL_FAIL";
                }
            }
            else if (tokenId == TokenLostDwarf)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_LOST_DWARF_PASS";
                    if (state != null) state.LostDwarfDone = true;
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_LOST_DWARF_FAIL";
                }
            }
            else if (tokenId == TokenFenceShortcut)
            {
                res.RemoveToken = true;
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_FENCE_SHORTCUT_PASS";
                    if (state != null) state.FenceShortcutDone = true;
                }
                else
                {
                    res.FacedownFear = 1;
                    res.MessageKey = "CH1_FENCE_SHORTCUT_FAIL";
                }
            }
            else if (tokenId == TokenVillager)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    if (state != null) state.VillagerDone = true;
                    if (choiceIndex == 1)
                    {
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH1_VILLAGER_PASS_HELP";
                    }
                    else
                    {
                        res.LoreDelta = 1;
                        res.MessageKey = "CH1_VILLAGER_PASS";
                    }
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_VILLAGER_FAIL";
                }
            }
            else if (tokenId == TokenGandalfClue)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_GANDALF_CLUE_PASS";
                    if (state != null) state.GandalfClueFound = true;
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_GANDALF_CLUE_FAIL";
                }
            }
            else if (tokenId == TokenLobelia)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.MessageKey = "CH1_LOBELIA_PASS";
                    if (state != null) state.LobeliaDistracted = true;
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_LOBELIA_FAIL";
                }
            }
            else if (tokenId == TokenBasket)
            {
                res.RemoveToken = true;
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_BASKET_PASS";
                    if (state != null) state.HasBasketBonus = true;
                }
                else
                {
                    res.FacedownFear = 1;
                    res.MessageKey = "CH1_BASKET_FAIL";
                }
            }
            else if (tokenId == TokenWagon)
            {
                int difficulty = GetWagonDifficulty(state);
                if (successes >= difficulty)
                {
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.GrantWagonTitle = true;
                    res.PromptHeroSelect = true;
                    res.LoreDelta = 2;
                    res.MessageKey = "CH1_WAGON_PASS";
                    if (state != null)
                    {
                        state.WagonResolved = true;
                        state.WagonTitleAwarded = true;
                    }
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.FacedownFear = 1;
                    res.MessageKey = "CH1_WAGON_FAIL";
                }
            }
            else if (tokenId == TokenDockPonies)
            {
                res.RemoveToken = true;
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_DOCK_PONIES_PASS";
                }
                else
                {
                    res.FacedownFear = 1;
                    res.MessageKey = "CH1_DOCK_PONIES_FAIL";
                }
            }
            else if (tokenId == TokenBarnWatch)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_BARN_WATCH_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_BARN_WATCH_FAIL";
                }
            }
            else if (tokenId == TokenFlowerPicnic)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_FLOWER_PICNIC_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_FLOWER_PICNIC_FAIL";
                }
            }
            else if (tokenId == TokenStreamFootprints)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.InspirationDelta = 1;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_STREAM_FOOTPRINTS_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_STREAM_FOOTPRINTS_FAIL";
                }
            }
            else if (tokenId == TokenCabinChimney)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_CABIN_CHIMNEY_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_CABIN_CHIMNEY_FAIL";
                }
            }
            else if (tokenId == TokenCabinDog)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.MessageKey = "CH1_CABIN_DOG_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_CABIN_DOG_FAIL";
                }
            }
            else if (tokenId == TokenCreekDwarf)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_CREEK_DWARF_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_CREEK_DWARF_FAIL";
                }
            }
            else if (tokenId == TokenCartRut)
            {
                res.RemoveToken = true;
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_CART_RUT_PASS";
                }
                else
                {
                    res.FacedownDamage = 1;
                    res.MessageKey = "CH1_CART_RUT_FAIL";
                }
            }
            else if (tokenId == TokenLakesideFisherman)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_LAKESIDE_FISHERMAN_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_LAKESIDE_FISHERMAN_FAIL";
                }
            }
            else if (tokenId == TokenLakesideRumor)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.MessageKey = "CH1_LAKESIDE_RUMOR_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_LAKESIDE_RUMOR_FAIL";
                }
            }
            else if (tokenId >= TokenExtraSearchBase && tokenId < TokenDespensa)
            {
                if (successes >= 2)
                {
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_EXTRA_SEARCH_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_EXTRA_SEARCH_FAIL";
                }
            }
            if (res.RemoveToken && state != null && IsExtraExteriorTokenId(tokenId))
            {
                state.MarkExtraTokenDone(tokenId);
            }
            return res;
        }

        public static EncounterResolution ResolveInteriorTask(int tokenId, int successes, Chapter1State state)
        {
            return ResolveInteriorTask(tokenId, successes, state, MinPlayers);
        }

        public static EncounterResolution ResolveInteriorTask(int tokenId, int successes, Chapter1State state, int playerCount)
        {
            EncounterResolution res = new EncounterResolution();
            if (state == null)
            {
                return res;
            }

            if (tokenId == TokenDespensa)
            {
                int diff = GetDespensaDifficulty(state);
                if (successes >= diff)
                {
                    state.DespensaDone = true;
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_DESPENSA_PASS";
                }
                else
                {
                    state.DespensaFails++;
                    res.ThreatDelta = 2;
                    if (state.DespensaFails >= MaxFailsBeforeAutoAdvance)
                    {
                        state.DespensaDone = true;
                        res.CompletedTask = true;
                        res.RemoveToken = true;
                        res.MessageKey = "CH1_DESPENSA_FORCE_DONE";
                    }
                    else
                    {
                        res.MessageKey = "CH1_DESPENSA_FAIL";
                    }
                }
            }
            else if (tokenId == TokenDwalin)
            {
                int diff = GetDwalinDifficulty(state);
                if (successes >= diff)
                {
                    state.DwalinDone = true;
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_DWALIN_PASS";
                }
                else
                {
                    state.DwalinFails++;
                    if (state.DwalinFails >= MaxFailsBeforeAutoAdvance)
                    {
                        state.DwalinDone = true;
                        res.CompletedTask = true;
                        res.RemoveToken = true;
                        res.ThreatDelta = 2;
                        res.MessageKey = "CH1_DWALIN_FORCE_DONE";
                    }
                    else
                    {
                        res.FacedownDamage = 1;
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH1_DWALIN_FAIL";
                    }
                }
            }
            else if (tokenId == TokenBofur)
            {
                if (successes >= 2)
                {
                    state.BofurDone = true;
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_BOFUR_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_BOFUR_FAIL";
                }
            }
            else if (tokenId == TokenBilboTea)
            {
                if (successes >= 2)
                {
                    state.BilboTeaDone = true;
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_BILBO_TEA_PASS";
                }
                else
                {
                    res.ThreatDelta = 1;
                    res.MessageKey = "CH1_BILBO_TEA_FAIL";
                }
            }
            else if (tokenId == TokenFili)
            {
                if (successes >= 2)
                {
                    state.FiliDone = true;
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_FILI_PASS";
                }
                else
                {
                    state.FiliFails++;
                    res.ThreatDelta = 2;
                    if (state.FiliFails >= MaxFailsBeforeAutoAdvance)
                    {
                        state.FiliDone = true;
                        res.CompletedTask = true;
                        res.RemoveToken = true;
                        res.MessageKey = "CH1_FILI_FORCE_DONE";
                    }
                    else
                    {
                        res.MessageKey = "CH1_FILI_FAIL";
                    }
                }
            }
            else if (tokenId == TokenOinGloin)
            {
                if (successes >= 2)
                {
                    state.OinGloinDone = true;
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_OIN_GLOIN_PASS";
                }
                else
                {
                    state.OinGloinFails++;
                    if (state.OinGloinFails >= MaxFailsBeforeAutoAdvance)
                    {
                        state.OinGloinDone = true;
                        res.CompletedTask = true;
                        res.RemoveToken = true;
                        res.ThreatDelta = 2;
                        res.MessageKey = "CH1_OIN_GLOIN_FORCE_DONE";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.FacedownFear = 1;
                        res.MessageKey = "CH1_OIN_GLOIN_FAIL";
                    }
                }
            }
            else if (tokenId == TokenBomburFeast)
            {
                if (successes >= 2)
                {
                    state.BomburFeastDone = true;
                    res.Passed = true;
                    res.CompletedTask = true;
                    res.RemoveToken = true;
                    res.InspirationDelta = 1;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH1_BOMBUR_FEAST_PASS";
                }
                else
                {
                    state.BomburFails++;
                    res.ThreatDelta = 2;
                    if (state.BomburFails >= MaxFailsBeforeAutoAdvance)
                    {
                        state.BomburFeastDone = true;
                        res.CompletedTask = true;
                        res.RemoveToken = true;
                        res.MessageKey = "CH1_BOMBUR_FEAST_FORCE_DONE";
                    }
                    else
                    {
                        res.MessageKey = "CH1_BOMBUR_FEAST_FAIL";
                    }
                }
            }
            else if (tokenId == TokenNoriCellar)
            {
                if (successes >= 2)
                {
                    state.NoriCellarDone = true;
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.InspirationDelta = 1;
                    res.MessageKey = "CH1_NORI_CELLAR_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_NORI_CELLAR_FAIL";
                }
            }
            else if (tokenId == TokenHallChaos)
            {
                if (successes >= 2)
                {
                    state.HallChaosDone = true;
                    res.Passed = true;
                    res.RemoveToken = true;
                    res.ThreatDelta = -2;
                    res.LoreDelta = 1;
                    res.MessageKey = "CH1_HALL_CHAOS_PASS";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH1_HALL_CHAOS_FAIL";
                }
            }

            if (res.CompletedTask && !state.ThorinSpawned && state.CompletedInteriorTaskCount(playerCount) >= GetRequiredInteriorTaskCount(playerCount))
            {
                state.ThorinSpawned = true;
                res.ShouldSpawnThorin = true;
            }
            return res;
        }

        public static EncounterResolution ResolveGandalfSupport(Chapter1State state)
        {
            EncounterResolution res = new EncounterResolution();
            if (state == null || state.GandalfHelped)
            {
                return res;
            }
            state.GandalfHelped = true;
            res.Passed = true;
            res.RemoveToken = true;
            res.InspirationDelta = 1;
            res.PromptHeroSelect = true;
            res.MessageKey = "CH1_GANDALF_SUPPORT";
            return res;
        }

        public static EncounterResolution ResolveContractDecision(bool signed, int currentThreat, int threatLimit, Chapter1State state)
        {
            EncounterResolution res = new EncounterResolution();
            if (state == null)
            {
                return res;
            }
            if (IsThreatAlternateEnding(currentThreat, threatLimit))
            {
                state.AlternativeEndingTriggered = true;
                state.ContractFainted = true;
                res.Passed = false;
                res.CompletedTask = true;
                res.MessageKey = "CH1_ENDING_MORNING_AFTER_THREAT";
                return res;
            }
            if (signed)
            {
                state.ContractSigned = true;
                res.Passed = true;
                res.CompletedTask = true;
                res.LoreDelta = 2;
                res.MessageKey = "CH1_CONTRACT_ACCEPT";
            }
            else
            {
                state.ContractFainted = true;
                res.Passed = false;
                res.CompletedTask = true;
                res.MessageKey = "CH1_CONTRACT_DECLINE";
            }
            return res;
        }

        public static string GetRoundEventKey(int round, Chapter1State state)
        {
            if (state == null || round <= 1 || state.LastRoundEventShown == round)
            {
                return string.Empty;
            }
            state.LastRoundEventShown = round;
            if (!state.EnteredBagEnd)
            {
                int slot = (round % 3);
                if (slot == 0) return "CH1_ROUND_EXT_GOSSIP";
                if (slot == 1) return "CH1_ROUND_EXT_DUSK";
                return "CH1_ROUND_EXT_DWARVES";
            }
            else
            {
                int slot = (round % 3);
                if (slot == 0) return "CH1_ROUND_INT_BOMBUR";
                if (slot == 1) return "CH1_ROUND_INT_PLATES";
                return "CH1_ROUND_INT_WAGON";
            }
        }

        public static string GetObjectiveKey(Chapter1State state)
        {
            if (state == null || !state.EnteredBagEnd)
            {
                return "CH1_OBJ_FIND_BAG_END";
            }
            if (state.ThorinSpawned)
            {
                return "CH1_OBJ_THORIN_CONTRACT";
            }
            return "CH1_OBJ_INTERIOR_PROGRESS";
        }
    }
}
