// Regras puras do Capitulo 2 (9902 - Assado de Carneiro).
// Compativel com Add-Type do Windows PowerShell (C# 5) e com netstandard2.1 em src/JimeMods.csproj:
// sem dependencia de UnityEngine, sem using no topo e sem sintaxe C# 6+.
namespace JimeMods
{
    public enum Chapter2TileRole
    {
        Start = 0,
        HoarwellBridge = 1,
        MudPit = 2,
        RainCamp = 3,
        WatchHill = 4,
        Ruins = 5,
        BrambleWoods = 6,
        GloomArnor = 7,
        HiddenCabin = 8,
        TrollClearing = 9,
        TrollCave = 10,
        ExtraHollow = 11,
        ExtraDeepWoods = 12,
        ExtraRidge = 13,
        ExtraGlade = 14,
        ExtraBattlefield = 15
    }

    public sealed class Chapter2TilePlan
    {
        public int Index;
        public string TileId;
        public Chapter2TileRole Role;
        public int PrimaryTokenId;
        public int SecondaryTokenId;
        public int TerrainTokenId;
        public int DarknessTokenId;
        public string FlavorKey;
    }

    public sealed class Chapter2EnemySpawnSpec
    {
        public int EnemyId;
        public int FallbackEnemyId;
        public int UnitCount;
        public bool MakeElite;
        public int ExtraHealthPerPlayer;
        public string NamedKey;
        public string AnnouncementKey;
    }

    public sealed class Chapter2Resolution
    {
        public bool Passed;
        public bool RemoveToken;
        public int LoreDelta;
        public int ThreatDelta;
        public int InspirationDelta;
        public int FacedownFear;
        public int FacedownDamage;
        public int ClueDelta;
        public int DawnDelta;
        public bool AdvanceToAct2;
        public bool SpawnTrolls;
        public bool PetrifyTrolls;
        public bool SpawnKey;
        public bool UnlockCave;
        public bool GrantGondolinDagger;
        public int GrantTitleId;
        public bool EndChapterVictory;
        public Chapter2EnemySpawnSpec[] Spawns;
        public string MessageKey;
    }

    public sealed class Chapter2State
    {
        public int RevealedSectionMask = 1;
        public int ExploredSectionMask = 1;
        public int ClearingSectionId = -1;
        public int CaveSectionId = -1;
        public int Act = 1;
        public int CluesFound;
        public bool StealthAttempted;
        public bool StealthSucceeded;
        public bool TrollsAlerted;
        public int DawnProgress;
        public bool TomDefeated;
        public bool BertDefeated;
        public bool WilliamDefeated;
        public bool TrollsPetrified;
        public bool TrollsDefeatedInCombat;
        public bool HasCaveKey;
        public bool PoniesSaved;
        public bool GondolinDaggerAwarded;
        public bool CaveGoldTaken;
        public bool ThreatMilestone1Triggered;
        public bool ThreatMilestone2Triggered;
        public bool AlternativeEndingTriggered;
        public int ResolvedCoreTokenMask;
        public int ResolvedExtraTokenMask;
        public int LastRoundEventShown;
        public bool Ch1CarryoverBonus;
        public bool Ch1CarryoverPenalty;
        public bool TrollAbductionTriggered;
        public bool AbductionSackFreed;
        public int AbductedHeroMask;

        public void Reset()
        {
            RevealedSectionMask = 1;
            ExploredSectionMask = 1;
            ClearingSectionId = -1;
            CaveSectionId = -1;
            Act = 1;
            CluesFound = 0;
            StealthAttempted = false;
            StealthSucceeded = false;
            TrollsAlerted = false;
            DawnProgress = 0;
            TomDefeated = false;
            BertDefeated = false;
            WilliamDefeated = false;
            TrollsPetrified = false;
            TrollsDefeatedInCombat = false;
            HasCaveKey = false;
            PoniesSaved = false;
            GondolinDaggerAwarded = false;
            CaveGoldTaken = false;
            ThreatMilestone1Triggered = false;
            ThreatMilestone2Triggered = false;
            AlternativeEndingTriggered = false;
            ResolvedCoreTokenMask = 0;
            ResolvedExtraTokenMask = 0;
            LastRoundEventShown = 0;
            Ch1CarryoverBonus = false;
            Ch1CarryoverPenalty = false;
            TrollAbductionTriggered = false;
            AbductionSackFreed = false;
            AbductedHeroMask = 0;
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
            RevealedSectionMask |= (1 << sectionId);
        }

        public bool IsCoreTokenDone(int tokenId)
        {
            int bit = Chapter2Rules.GetCoreTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return false;
            }
            return (ResolvedCoreTokenMask & (1 << bit)) != 0;
        }

        public void MarkCoreTokenDone(int tokenId)
        {
            int bit = Chapter2Rules.GetCoreTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return;
            }
            ResolvedCoreTokenMask |= (1 << bit);
        }

        public bool IsExtraTokenDone(int tokenId)
        {
            int bit = Chapter2Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return false;
            }
            return (ResolvedExtraTokenMask & (1 << bit)) != 0;
        }

        public void MarkExtraTokenDone(int tokenId)
        {
            int bit = Chapter2Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return;
            }
            ResolvedExtraTokenMask |= (1 << bit);
        }

        public bool IsTokenDone(int tokenId)
        {
            if (Chapter2Rules.IsExtraTokenId(tokenId))
            {
                return IsExtraTokenDone(tokenId);
            }
            return IsCoreTokenDone(tokenId);
        }

        public bool AreTrollsResolved()
        {
            return TrollsPetrified || TrollsDefeatedInCombat;
        }

        public void SaveToRules(System.Collections.Generic.List<string> rules)
        {
            if (rules == null)
            {
                return;
            }
            Chapter2Rules.ClearRuleTags(rules);

            AddFlag(rules, Chapter2Rules.TagRevealedMask + RevealedSectionMask);
            AddFlag(rules, Chapter2Rules.TagExploredMask + ExploredSectionMask);
            if (ClearingSectionId >= 0) AddFlag(rules, Chapter2Rules.TagClearingSection + ClearingSectionId);
            if (CaveSectionId >= 0) AddFlag(rules, Chapter2Rules.TagCaveSection + CaveSectionId);
            AddFlag(rules, Chapter2Rules.TagAct + Act);
            if (CluesFound > 0) AddFlag(rules, Chapter2Rules.TagClues + CluesFound);
            if (StealthAttempted) AddFlag(rules, Chapter2Rules.TagStealthAttempted);
            if (StealthSucceeded) AddFlag(rules, Chapter2Rules.TagStealthSucceeded);
            if (TrollsAlerted) AddFlag(rules, Chapter2Rules.TagTrollsAlerted);
            if (DawnProgress > 0) AddFlag(rules, Chapter2Rules.TagDawnProgress + DawnProgress);
            if (TomDefeated) AddFlag(rules, Chapter2Rules.TagTomDefeated);
            if (BertDefeated) AddFlag(rules, Chapter2Rules.TagBertDefeated);
            if (WilliamDefeated) AddFlag(rules, Chapter2Rules.TagWilliamDefeated);
            if (TrollsPetrified) AddFlag(rules, Chapter2Rules.TagTrollsPetrified);
            if (TrollsDefeatedInCombat) AddFlag(rules, Chapter2Rules.TagTrollsDefeated);
            if (HasCaveKey) AddFlag(rules, Chapter2Rules.TagHasCaveKey);
            if (PoniesSaved) AddFlag(rules, Chapter2Rules.TagPoniesSaved);
            if (GondolinDaggerAwarded) AddFlag(rules, Chapter2Rules.TagGondolinDagger);
            if (CaveGoldTaken) AddFlag(rules, Chapter2Rules.TagCaveGoldTaken);
            if (ThreatMilestone1Triggered) AddFlag(rules, Chapter2Rules.TagMilestone1);
            if (ThreatMilestone2Triggered) AddFlag(rules, Chapter2Rules.TagMilestone2);
            if (AlternativeEndingTriggered) AddFlag(rules, Chapter2Rules.TagAlternativeEnding);
            if (ResolvedCoreTokenMask != 0) AddFlag(rules, Chapter2Rules.TagCoreMask + ResolvedCoreTokenMask);
            if (ResolvedExtraTokenMask != 0) AddFlag(rules, Chapter2Rules.TagExtraMask + ResolvedExtraTokenMask);
            if (LastRoundEventShown > 0) AddFlag(rules, Chapter2Rules.TagLastRoundEvent + LastRoundEventShown);
            if (Ch1CarryoverBonus) AddFlag(rules, Chapter2Rules.TagCarryoverBonus);
            if (Ch1CarryoverPenalty) AddFlag(rules, Chapter2Rules.TagCarryoverPenalty);
            if (TrollAbductionTriggered) AddFlag(rules, Chapter2Rules.TagAbductionTriggered);
            if (AbductionSackFreed) AddFlag(rules, Chapter2Rules.TagAbductionSackFreed);
            if (AbductedHeroMask != 0) AddFlag(rules, Chapter2Rules.TagAbductedHeroMask + AbductedHeroMask);
        }

        public void LoadFromRules(System.Collections.Generic.List<string> rules)
        {
            Reset();
            if (rules == null)
            {
                return;
            }
            for (int i = 0; i < rules.Count; i++)
            {
                string tag = rules[i];
                if (string.IsNullOrEmpty(tag) || !tag.StartsWith(Chapter2Rules.RulePrefix))
                {
                    continue;
                }
                if (tag == Chapter2Rules.TagStealthAttempted) StealthAttempted = true;
                else if (tag == Chapter2Rules.TagStealthSucceeded) StealthSucceeded = true;
                else if (tag == Chapter2Rules.TagTrollsAlerted) TrollsAlerted = true;
                else if (tag == Chapter2Rules.TagTomDefeated) TomDefeated = true;
                else if (tag == Chapter2Rules.TagBertDefeated) BertDefeated = true;
                else if (tag == Chapter2Rules.TagWilliamDefeated) WilliamDefeated = true;
                else if (tag == Chapter2Rules.TagTrollsPetrified) TrollsPetrified = true;
                else if (tag == Chapter2Rules.TagTrollsDefeated) TrollsDefeatedInCombat = true;
                else if (tag == Chapter2Rules.TagHasCaveKey) HasCaveKey = true;
                else if (tag == Chapter2Rules.TagPoniesSaved) PoniesSaved = true;
                else if (tag == Chapter2Rules.TagGondolinDagger) GondolinDaggerAwarded = true;
                else if (tag == Chapter2Rules.TagCaveGoldTaken) CaveGoldTaken = true;
                else if (tag == Chapter2Rules.TagMilestone1) ThreatMilestone1Triggered = true;
                else if (tag == Chapter2Rules.TagMilestone2) ThreatMilestone2Triggered = true;
                else if (tag == Chapter2Rules.TagAlternativeEnding) AlternativeEndingTriggered = true;
                else if (tag == Chapter2Rules.TagCarryoverBonus) Ch1CarryoverBonus = true;
                else if (tag == Chapter2Rules.TagCarryoverPenalty) Ch1CarryoverPenalty = true;
                else if (tag == Chapter2Rules.TagAbductionTriggered) TrollAbductionTriggered = true;
                else if (tag == Chapter2Rules.TagAbductionSackFreed) AbductionSackFreed = true;
                else if (tag.StartsWith(Chapter2Rules.TagAbductedHeroMask)) AbductedHeroMask = ParseTrailingInt(tag, Chapter2Rules.TagAbductedHeroMask, 0);
                else if (tag.StartsWith(Chapter2Rules.TagRevealedMask)) RevealedSectionMask = ParseTrailingInt(tag, Chapter2Rules.TagRevealedMask, 1);
                else if (tag.StartsWith(Chapter2Rules.TagExploredMask)) ExploredSectionMask = ParseTrailingInt(tag, Chapter2Rules.TagExploredMask, 1);
                else if (tag.StartsWith(Chapter2Rules.TagClearingSection)) ClearingSectionId = ParseTrailingInt(tag, Chapter2Rules.TagClearingSection, -1);
                else if (tag.StartsWith(Chapter2Rules.TagCaveSection)) CaveSectionId = ParseTrailingInt(tag, Chapter2Rules.TagCaveSection, -1);
                else if (tag.StartsWith(Chapter2Rules.TagAct)) Act = ParseTrailingInt(tag, Chapter2Rules.TagAct, 1);
                else if (tag.StartsWith(Chapter2Rules.TagClues)) CluesFound = ParseTrailingInt(tag, Chapter2Rules.TagClues, 0);
                else if (tag.StartsWith(Chapter2Rules.TagDawnProgress)) DawnProgress = ParseTrailingInt(tag, Chapter2Rules.TagDawnProgress, 0);
                else if (tag.StartsWith(Chapter2Rules.TagCoreMask)) ResolvedCoreTokenMask = ParseTrailingInt(tag, Chapter2Rules.TagCoreMask, 0);
                else if (tag.StartsWith(Chapter2Rules.TagExtraMask)) ResolvedExtraTokenMask = ParseTrailingInt(tag, Chapter2Rules.TagExtraMask, 0);
                else if (tag.StartsWith(Chapter2Rules.TagLastRoundEvent)) LastRoundEventShown = ParseTrailingInt(tag, Chapter2Rules.TagLastRoundEvent, 0);
            }
            if (Act < 1)
            {
                Act = 1;
            }
            if (Act > 3)
            {
                Act = 3;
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

    public static class Chapter2Rules
    {
        public const int CampaignId = 99;
        public const int AdventureId = 9902;

        // JiME exige minimo de 2 herois; mod SevenPlayers expande ate 7.
        public const int MinPlayers = 2;
        public const int MaxPlayers = 7;

        public const int MinJourneyTiles = 11;
        public const int MaxJourneyTiles = 16;
        public const int BaseThreatLimit = 22;
        public const int ThreatPerPlayer = 16;
        public const int CluesRequiredForAct2 = 2;

        // IDs oficiais verificados em sharedassets0.assets.
        public const int EnemyGoblinScout = 1;
        public const int EnemyRuffian = 2;
        public const int EnemyOrcMarauder = 3;
        public const int EnemyOrcHunter = 4;
        public const int EnemyHungryWarg = 5;
        public const int EnemyHillTroll = 6;
        public const int EnemyWight = 7;
        public const int EnemyGiantSpider = 26;
        public const int EnemyPitGoblin = 27;
        public const int EnemyOrcTaskmaster = 28;
        public const int EnemyShadowman = 29;
        public const int EnemyCaveTroll = 31;
        public const int EnemyWargRider = 52;
        public const int EnemyUrukWarrior = 57;

        public const int ItemGondolinDaggerId = 8;
        public const int TitleConeyFootId = 15;
        public const int TitleLuckwearerId = 20;

        // Flags persistidas entre capitulos em SerializedGame.UnlockedChainEncounterIds.
        public const int ChainCh1ContractSigned = 990101;
        public const int ChainCh1Fainted = 990102;
        public const int ChainCh1ThreatFallback = 990103;
        public const int ChainCh1WagonTitle = 990104;

        public const int ChainCh2TrollsPetrified = 990201;
        public const int ChainCh2TrollsDefeated = 990202;
        public const int ChainCh2PoniesSaved = 990203;
        public const int ChainCh2GondolinDagger = 990204;
        public const int ChainCh2ThreatFallback = 990205;

        // Catalogo curado de 16 pecas (JME01 + JME05 + JME08), sem colisao de lados A/B.
        public static readonly string[] CoreTileIds = new string[]
        {
            "203A", "403B", "210A", "307A", "306A", "201B",
            "309A", "401A", "209B", "212B", "311B"
        };

        public static readonly string[] ExtraTileIds = new string[]
        {
            "318A", "211A", "402A", "404A", "320A"
        };

        // 16 equivalentes exclusivos do Core Set (JME01) usados apenas se alguma expansao estiver desativada.
        public static readonly string[] FallbackCoreTileIds = new string[]
        {
            "203A", "207A", "101A", "307A", "306A", "201B",
            "302A", "305A", "209B", "304A", "206A",
            "400A", "208A", "200A", "308A", "301A"
        };

        // Faixa exclusiva de tokens do Capitulo 2 (10200..10299), sem colidir com Cap 1 (9901..9999).
        public const int TokenMinId = 10200;
        public const int TokenMaxId = 10299;

        // Ato 1 - Nucleo
        public const int TokenEastRoadTracks = 10201;
        public const int TokenHoarwellBridge = 10202;
        public const int TokenMudPitTrap = 10203;
        public const int TokenCampGandalf = 10204;
        public const int TokenCampDwarves = 10205;
        public const int TokenWatchHillLookout = 10206;
        public const int TokenRuinsAmbush = 10207;
        public const int TokenBrambleSpider = 10208;
        public const int TokenBramblePony = 10209;
        public const int TokenGloomShadow = 10210;
        public const int TokenCabinSurvivor = 10211;
        public const int TokenCabinSupplies = 10212;

        // Ato 2 - Clareira dos Trolls
        public const int TokenTrollCampfire = 10220;
        public const int TokenCapturedPonies = 10221;

        // Ato 3 - Chave e Toca dos Trolls
        public const int TokenTrollKey = 10230;
        public const int TokenTrollCaveBlades = 10231;
        public const int TokenTrollCaveGold = 10232;
        public const int TokenAbductedSack = 10233;

        // Extras 3-7 jogadores (0 Lore para nao inflar progressao em mesas maiores)
        public const int TokenHollowGoblins = 10240;
        public const int TokenHollowTracks = 10241;
        public const int TokenDeepWoodsCache = 10242;
        public const int TokenDeepWoodsOrcs = 10243;
        public const int TokenRidgeWargs = 10244;
        public const int TokenRidgeVantage = 10245;
        public const int TokenGladeFlowers = 10246;
        public const int TokenGladeAmbush = 10247;
        public const int TokenBattlefieldRelic = 10248;
        public const int TokenBattlefieldUruk = 10249;

        // Terrenos 3D nativos e Escuridao
        public const int TokenTerrainCampFire = 10260;
        public const int TokenTerrainTrollFire = 10261;
        public const int TokenTerrainBushes = 10262;
        public const int TokenTerrainFog = 10263;
        public const int TokenTerrainPit = 10264;
        public const int TokenTerrainWeb = 10265;
        public const int TokenTerrainRocks = 10266;
        public const int TokenTerrainLog = 10267;
        public const int TokenTerrainChest = 10268;
        public const int TokenDarknessGloom = 10270;
        public const int TokenDarknessClearing = 10271;
        public const int TokenDarknessCave = 10272;

        // Prefixo das flags em SerializedGame.CurrentAdventureRules.
        public const string RulePrefix = "9902_";
        public const string TagRevealedMask = "9902_REV_MASK_";
        public const string TagExploredMask = "9902_EXP_MASK_";
        public const string TagClearingSection = "9902_CLEARING_SEC_";
        public const string TagCaveSection = "9902_CAVE_SEC_";
        public const string TagAct = "9902_ACT_";
        public const string TagClues = "9902_CLUES_";
        public const string TagStealthAttempted = "9902_STEALTH_TRY";
        public const string TagStealthSucceeded = "9902_STEALTH_OK";
        public const string TagTrollsAlerted = "9902_TROLLS_ALERT";
        public const string TagDawnProgress = "9902_DAWN_";
        public const string TagTomDefeated = "9902_TOM_DEAD";
        public const string TagBertDefeated = "9902_BERT_DEAD";
        public const string TagWilliamDefeated = "9902_WILLIAM_DEAD";
        public const string TagTrollsPetrified = "9902_TROLLS_STONE";
        public const string TagTrollsDefeated = "9902_TROLLS_SLAIN";
        public const string TagHasCaveKey = "9902_HAS_KEY";
        public const string TagPoniesSaved = "9902_PONIES_OK";
        public const string TagGondolinDagger = "9902_GONDOLIN_DAGGER";
        public const string TagCaveGoldTaken = "9902_CAVE_GOLD";
        public const string TagMilestone1 = "9902_M1_OK";
        public const string TagMilestone2 = "9902_M2_OK";
        public const string TagAlternativeEnding = "9902_ALT_END";
        public const string TagCoreMask = "9902_CORE_MASK_";
        public const string TagExtraMask = "9902_EXTRA_MASK_";
        public const string TagLastRoundEvent = "9902_ROUND_EVT_";
        public const string TagCarryoverBonus = "9902_CH1_BONUS";
        public const string TagCarryoverPenalty = "9902_CH1_PENALTY";
        public const string TagAbductionTriggered = "9902_ABDUCT_TRIG";
        public const string TagAbductionSackFreed = "9902_SACK_FREE";
        public const string TagAbductedHeroMask = "9902_ABDUCT_MASK_";

        public static int ClampPlayerCount(int playerCount)
        {
            if (playerCount < MinPlayers) return MinPlayers;
            if (playerCount > MaxPlayers) return MaxPlayers;
            return playerCount;
        }

        public static int CalculateJourneyTileCount(int playerCount)
        {
            int total = 9 + ClampPlayerCount(playerCount);
            if (total < MinJourneyTiles) return MinJourneyTiles;
            if (total > MaxJourneyTiles) return MaxJourneyTiles;
            return total;
        }

        public static int GetThreatLimit(int playerCount)
        {
            return BaseThreatLimit + ThreatPerPlayer * ClampPlayerCount(playerCount);
        }

        public static int GetThreatMilestone1(int playerCount)
        {
            return (GetThreatLimit(playerCount) * 35) / 100;
        }

        public static int GetThreatMilestone2(int playerCount)
        {
            return (GetThreatLimit(playerCount) * 75) / 100;
        }

        public static int GetDawnTarget(int playerCount)
        {
            return ClampPlayerCount(playerCount) + 1;
        }

        public static int GetDawnMaxCounter(int playerCount)
        {
            int scaled = ClampPlayerCount(playerCount) * 2;
            return scaled < 6 ? 6 : scaled;
        }

        public static bool IsThreatAlternateEnding(int currentThreat, int threatLimit)
        {
            return threatLimit > 1 && currentThreat >= threatLimit - 1;
        }

        public static int GetAbductedHeroCount(int playerCount)
        {
            return ClampPlayerCount(playerCount) >= 4 ? 2 : 1;
        }

        public static int[] SelectAbductedHeroIndices(int playerCount, int seed)
        {
            int p = ClampPlayerCount(playerCount);
            int count = GetAbductedHeroCount(p);
            int first = (seed & 0x7FFFFFFF) % p;
            if (count == 1)
            {
                return new int[] { first };
            }
            int step = 1 + (((seed >> 8) & 0x7FFFFFFF) % (p - 1));
            int second = (first + step) % p;
            return new int[] { first, second };
        }

        public static int BuildHeroMask(int[] indices)
        {
            int mask = 0;
            if (indices == null)
            {
                return 0;
            }
            for (int i = 0; i < indices.Length; i++)
            {
                int idx = indices[i];
                if (idx >= 0 && idx < 31)
                {
                    mask |= (1 << idx);
                }
            }
            return mask;
        }

        public static bool ShouldTriggerTrollAbduction(Chapter2State state)
        {
            return state != null &&
                   !state.TrollAbductionTriggered &&
                   !state.AreTrollsResolved() &&
                   state.CaveSectionId >= 0 &&
                   !state.IsSectionRevealed(state.CaveSectionId);
        }

        public static bool IsValidSpawnedCircleToken(int tokenType)
        {
            return tokenType >= 2 && tokenType <= 7;
        }

        public static bool IsExtraTokenId(int tokenId)
        {
            return tokenId >= TokenHollowGoblins && tokenId <= TokenBattlefieldUruk;
        }

        public static bool IsTerrainTokenId(int tokenId)
        {
            return tokenId >= TokenTerrainCampFire && tokenId <= TokenTerrainChest;
        }

        public static bool IsDarknessTokenId(int tokenId)
        {
            return tokenId >= TokenDarknessGloom && tokenId <= TokenDarknessCave;
        }

        public static bool IsThreatTokenId(int tokenId)
        {
            return tokenId == TokenMudPitTrap ||
                   tokenId == TokenRuinsAmbush ||
                   tokenId == TokenBrambleSpider ||
                   tokenId == TokenGloomShadow ||
                   tokenId == TokenTrollCampfire ||
                   tokenId == TokenAbductedSack ||
                   tokenId == TokenHollowGoblins ||
                   tokenId == TokenDeepWoodsOrcs ||
                   tokenId == TokenRidgeWargs ||
                   tokenId == TokenGladeAmbush ||
                   tokenId == TokenBattlefieldUruk;
        }

        public static bool IsPersonTokenId(int tokenId)
        {
            return tokenId == TokenCampGandalf ||
                   tokenId == TokenCampDwarves ||
                   tokenId == TokenWatchHillLookout ||
                   tokenId == TokenBramblePony ||
                   tokenId == TokenCabinSurvivor ||
                   tokenId == TokenCapturedPonies;
        }

        public static int GetCoreTokenBitIndex(int tokenId)
        {
            if (tokenId == TokenEastRoadTracks) return 0;
            if (tokenId == TokenHoarwellBridge) return 1;
            if (tokenId == TokenMudPitTrap) return 2;
            if (tokenId == TokenCampGandalf) return 3;
            if (tokenId == TokenCampDwarves) return 4;
            if (tokenId == TokenWatchHillLookout) return 5;
            if (tokenId == TokenRuinsAmbush) return 6;
            if (tokenId == TokenBrambleSpider) return 7;
            if (tokenId == TokenBramblePony) return 8;
            if (tokenId == TokenGloomShadow) return 9;
            if (tokenId == TokenCabinSurvivor) return 10;
            if (tokenId == TokenCabinSupplies) return 11;
            if (tokenId == TokenTrollCampfire) return 12;
            if (tokenId == TokenCapturedPonies) return 13;
            if (tokenId == TokenTrollKey) return 14;
            if (tokenId == TokenTrollCaveBlades) return 15;
            if (tokenId == TokenTrollCaveGold) return 16;
            if (tokenId == TokenAbductedSack) return 17;
            return -1;
        }

        public static int GetExtraTokenBitIndex(int tokenId)
        {
            if (tokenId >= TokenHollowGoblins && tokenId <= TokenBattlefieldUruk)
            {
                return tokenId - TokenHollowGoblins;
            }
            return -1;
        }

        public static string GetPhysicalTileNumber(string tileId)
        {
            if (string.IsNullOrEmpty(tileId))
            {
                return string.Empty;
            }
            string trimmed = tileId.Trim();
            int len = trimmed.Length;
            if (len > 1)
            {
                char last = trimmed[len - 1];
                if (last == 'A' || last == 'B' || last == 'a' || last == 'b')
                {
                    return trimmed.Substring(0, len - 1);
                }
            }
            return trimmed;
        }

        public static bool HasDuplicatePhysicalTileNumbers(string[] tileIds)
        {
            if (tileIds == null || tileIds.Length <= 1)
            {
                return false;
            }
            System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < tileIds.Length; i++)
            {
                string num = GetPhysicalTileNumber(tileIds[i]);
                if (string.IsNullOrEmpty(num))
                {
                    continue;
                }
                if (!seen.Add(num))
                {
                    return true;
                }
            }
            return false;
        }

        public static string GetPreferredTileId(int slotIndex)
        {
            if (slotIndex < 0)
            {
                return string.Empty;
            }
            if (slotIndex < CoreTileIds.Length)
            {
                return CoreTileIds[slotIndex];
            }
            int extraIdx = slotIndex - CoreTileIds.Length;
            if (extraIdx < ExtraTileIds.Length)
            {
                return ExtraTileIds[extraIdx];
            }
            return string.Empty;
        }

        public static string GetFallbackTileIdFor(string preferredTileId)
        {
            for (int i = 0; i < CoreTileIds.Length; i++)
            {
                if (CoreTileIds[i] == preferredTileId && i < FallbackCoreTileIds.Length)
                {
                    return FallbackCoreTileIds[i];
                }
            }
            for (int i = 0; i < ExtraTileIds.Length; i++)
            {
                int fbIdx = CoreTileIds.Length + i;
                if (ExtraTileIds[i] == preferredTileId && fbIdx < FallbackCoreTileIds.Length)
                {
                    return FallbackCoreTileIds[fbIdx];
                }
            }
            return string.Empty;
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

        public static Chapter2TileRole GetRoleForTileId(string tileId)
        {
            if (tileId == "203A") return Chapter2TileRole.Start;
            if (tileId == "403B" || tileId == "207A") return Chapter2TileRole.HoarwellBridge;
            if (tileId == "210A" || tileId == "101A") return Chapter2TileRole.MudPit;
            if (tileId == "307A") return Chapter2TileRole.RainCamp;
            if (tileId == "306A") return Chapter2TileRole.WatchHill;
            if (tileId == "201B") return Chapter2TileRole.Ruins;
            if (tileId == "309A" || tileId == "302A") return Chapter2TileRole.BrambleWoods;
            if (tileId == "401A" || tileId == "305A") return Chapter2TileRole.GloomArnor;
            if (tileId == "209B") return Chapter2TileRole.HiddenCabin;
            if (tileId == "212B" || tileId == "304A") return Chapter2TileRole.TrollClearing;
            if (tileId == "311B" || tileId == "206A") return Chapter2TileRole.TrollCave;
            if (tileId == "318A" || tileId == "400A") return Chapter2TileRole.ExtraHollow;
            if (tileId == "211A" || tileId == "208A") return Chapter2TileRole.ExtraDeepWoods;
            if (tileId == "402A" || tileId == "200A") return Chapter2TileRole.ExtraRidge;
            if (tileId == "404A" || tileId == "308A") return Chapter2TileRole.ExtraGlade;
            if (tileId == "320A" || tileId == "301A") return Chapter2TileRole.ExtraBattlefield;
            return Chapter2TileRole.ExtraHollow;
        }

        public static System.Collections.Generic.List<Chapter2TilePlan> AssignSectionRolesByTiles(string[] sectionTileIds, int[] bfsDistancesFromStart)
        {
            int count = sectionTileIds != null ? sectionTileIds.Length : 0;
            System.Collections.Generic.List<Chapter2TilePlan> plan = new System.Collections.Generic.List<Chapter2TilePlan>(count);
            bool[] usedRoles = new bool[16];
            int clearingIdx = -1;
            int caveIdx = -1;

            for (int i = 0; i < count; i++)
            {
                string tid = sectionTileIds[i] ?? string.Empty;
                Chapter2TileRole role = GetRoleForTileId(tid);
                if (i == 0)
                {
                    role = Chapter2TileRole.Start;
                }
                else if (usedRoles[(int)role])
                {
                    role = FindNextUnusedRole(usedRoles);
                }
                usedRoles[(int)role] = true;

                Chapter2TilePlan slot = new Chapter2TilePlan();
                slot.Index = i;
                slot.TileId = tid;
                slot.Role = role;
                PopulateSlotByRole(slot);
                plan.Add(slot);

                if (role == Chapter2TileRole.TrollClearing) clearingIdx = i;
                if (role == Chapter2TileRole.TrollCave) caveIdx = i;
            }

            // Salvaguarda caso a lista recebida nao contenha pecas explicitas de clareira/toca.
            if (count >= 2 && clearingIdx < 0)
            {
                int farthest = 1;
                int bestDist = -1;
                for (int i = 1; i < count; i++)
                {
                    int d = (bfsDistancesFromStart != null && i < bfsDistancesFromStart.Length) ? bfsDistancesFromStart[i] : i;
                    if (d >= bestDist)
                    {
                        bestDist = d;
                        farthest = i;
                    }
                }
                plan[farthest].Role = Chapter2TileRole.TrollClearing;
                PopulateSlotByRole(plan[farthest]);
                clearingIdx = farthest;
            }
            if (count >= 3 && caveIdx < 0)
            {
                int second = -1;
                for (int i = count - 1; i >= 1; i--)
                {
                    if (i != clearingIdx)
                    {
                        second = i;
                        break;
                    }
                }
                if (second > 0)
                {
                    plan[second].Role = Chapter2TileRole.TrollCave;
                    PopulateSlotByRole(plan[second]);
                }
            }

            return plan;
        }

        private static Chapter2TileRole FindNextUnusedRole(bool[] usedRoles)
        {
            for (int r = 1; r < usedRoles.Length; r++)
            {
                if (!usedRoles[r])
                {
                    return (Chapter2TileRole)r;
                }
            }
            return Chapter2TileRole.ExtraHollow;
        }

        private static void PopulateSlotByRole(Chapter2TilePlan slot)
        {
            slot.PrimaryTokenId = 0;
            slot.SecondaryTokenId = 0;
            slot.TerrainTokenId = 0;
            slot.DarknessTokenId = 0;

            switch (slot.Role)
            {
                case Chapter2TileRole.Start:
                    slot.PrimaryTokenId = TokenEastRoadTracks;
                    slot.FlavorKey = "CH2_TILE_DESC_START";
                    break;
                case Chapter2TileRole.HoarwellBridge:
                    slot.PrimaryTokenId = TokenHoarwellBridge;
                    slot.TerrainTokenId = TokenTerrainFog;
                    slot.FlavorKey = "CH2_TILE_DESC_BRIDGE";
                    break;
                case Chapter2TileRole.MudPit:
                    slot.PrimaryTokenId = TokenMudPitTrap;
                    slot.TerrainTokenId = TokenTerrainPit;
                    slot.FlavorKey = "CH2_TILE_DESC_MUD";
                    break;
                case Chapter2TileRole.RainCamp:
                    slot.PrimaryTokenId = TokenCampGandalf;
                    slot.SecondaryTokenId = TokenCampDwarves;
                    slot.TerrainTokenId = TokenTerrainCampFire;
                    slot.FlavorKey = "CH2_TILE_DESC_CAMP";
                    break;
                case Chapter2TileRole.WatchHill:
                    slot.PrimaryTokenId = TokenWatchHillLookout;
                    slot.TerrainTokenId = TokenTerrainRocks;
                    slot.FlavorKey = "CH2_TILE_DESC_WATCH_HILL";
                    break;
                case Chapter2TileRole.Ruins:
                    slot.PrimaryTokenId = TokenRuinsAmbush;
                    slot.TerrainTokenId = TokenTerrainLog;
                    slot.FlavorKey = "CH2_TILE_DESC_RUINS";
                    break;
                case Chapter2TileRole.BrambleWoods:
                    slot.PrimaryTokenId = TokenBrambleSpider;
                    slot.SecondaryTokenId = TokenBramblePony;
                    slot.TerrainTokenId = TokenTerrainWeb;
                    slot.FlavorKey = "CH2_TILE_DESC_BRAMBLE";
                    break;
                case Chapter2TileRole.GloomArnor:
                    slot.PrimaryTokenId = TokenGloomShadow;
                    slot.DarknessTokenId = TokenDarknessGloom;
                    slot.FlavorKey = "CH2_TILE_DESC_GLOOM";
                    break;
                case Chapter2TileRole.HiddenCabin:
                    slot.PrimaryTokenId = TokenCabinSurvivor;
                    slot.SecondaryTokenId = TokenCabinSupplies;
                    slot.FlavorKey = "CH2_TILE_DESC_CABIN";
                    break;
                case Chapter2TileRole.TrollClearing:
                    slot.PrimaryTokenId = TokenTrollCampfire;
                    slot.SecondaryTokenId = TokenCapturedPonies;
                    slot.TerrainTokenId = TokenTerrainTrollFire;
                    slot.DarknessTokenId = TokenDarknessClearing;
                    slot.FlavorKey = "CH2_TILE_DESC_CLEARING";
                    break;
                case Chapter2TileRole.TrollCave:
                    slot.PrimaryTokenId = TokenTrollCaveBlades;
                    slot.SecondaryTokenId = TokenTrollCaveGold;
                    slot.TerrainTokenId = TokenTerrainChest;
                    slot.DarknessTokenId = TokenDarknessCave;
                    slot.FlavorKey = "CH2_TILE_DESC_CAVE";
                    break;
                case Chapter2TileRole.ExtraHollow:
                    slot.PrimaryTokenId = TokenHollowGoblins;
                    slot.SecondaryTokenId = TokenHollowTracks;
                    slot.TerrainTokenId = TokenTerrainBushes;
                    slot.FlavorKey = "CH2_TILE_DESC_EXTRA_HOLLOW";
                    break;
                case Chapter2TileRole.ExtraDeepWoods:
                    slot.PrimaryTokenId = TokenDeepWoodsCache;
                    slot.SecondaryTokenId = TokenDeepWoodsOrcs;
                    slot.FlavorKey = "CH2_TILE_DESC_EXTRA_WOODS";
                    break;
                case Chapter2TileRole.ExtraRidge:
                    slot.PrimaryTokenId = TokenRidgeWargs;
                    slot.SecondaryTokenId = TokenRidgeVantage;
                    slot.FlavorKey = "CH2_TILE_DESC_EXTRA_RIDGE";
                    break;
                case Chapter2TileRole.ExtraGlade:
                    slot.PrimaryTokenId = TokenGladeFlowers;
                    slot.SecondaryTokenId = TokenGladeAmbush;
                    slot.FlavorKey = "CH2_TILE_DESC_EXTRA_GLADE";
                    break;
                case Chapter2TileRole.ExtraBattlefield:
                    slot.PrimaryTokenId = TokenBattlefieldRelic;
                    slot.SecondaryTokenId = TokenBattlefieldUruk;
                    slot.FlavorKey = "CH2_TILE_DESC_EXTRA_BATTLEFIELD";
                    break;
            }
        }

        public static Chapter2EnemySpawnSpec[] GetTrollClimaxSpawns(int playerCount, bool weakenedByStealth)
        {
            int p = ClampPlayerCount(playerCount);
            int extraHp = 0;
            if (p >= 5)
            {
                extraHp = weakenedByStealth ? 1 : 2;
            }
            else if (p >= 4 && !weakenedByStealth)
            {
                extraHp = 1;
            }

            System.Collections.Generic.List<Chapter2EnemySpawnSpec> list = new System.Collections.Generic.List<Chapter2EnemySpawnSpec>(4);

            Chapter2EnemySpawnSpec tom = new Chapter2EnemySpawnSpec();
            tom.EnemyId = EnemyHillTroll;
            tom.FallbackEnemyId = EnemyHillTroll;
            tom.UnitCount = 1;
            tom.MakeElite = false;
            tom.ExtraHealthPerPlayer = extraHp;
            tom.NamedKey = "CH2_ENEMY_TOM";
            tom.AnnouncementKey = "CH2_SPAWN_TROLLS";
            list.Add(tom);

            Chapter2EnemySpawnSpec bert = new Chapter2EnemySpawnSpec();
            bert.EnemyId = EnemyHillTroll;
            bert.FallbackEnemyId = EnemyHillTroll;
            bert.UnitCount = 1;
            bert.MakeElite = false;
            bert.ExtraHealthPerPlayer = extraHp;
            bert.NamedKey = "CH2_ENEMY_BERT";
            bert.AnnouncementKey = "CH2_SPAWN_TROLLS";
            list.Add(bert);

            Chapter2EnemySpawnSpec william = new Chapter2EnemySpawnSpec();
            william.EnemyId = EnemyCaveTroll;
            william.FallbackEnemyId = EnemyHillTroll;
            william.UnitCount = 1;
            william.MakeElite = (p >= 4 && !weakenedByStealth);
            william.ExtraHealthPerPlayer = weakenedByStealth ? extraHp : extraHp + 1;
            william.NamedKey = "CH2_ENEMY_WILLIAM";
            william.AnnouncementKey = "CH2_SPAWN_TROLLS";
            list.Add(william);

            if (p >= 5)
            {
                Chapter2EnemySpawnSpec flank = new Chapter2EnemySpawnSpec();
                flank.EnemyId = (p >= 6) ? EnemyWargRider : EnemyHungryWarg;
                flank.FallbackEnemyId = EnemyHungryWarg;
                flank.UnitCount = (p >= 7) ? 2 : 1;
                flank.MakeElite = false;
                flank.AnnouncementKey = "CH2_SPAWN_FLANK_WARGS";
                list.Add(flank);
            }

            return list.ToArray();
        }

        public static Chapter2EnemySpawnSpec[] GetMilestoneSpawns(int milestoneIndex, int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            Chapter2EnemySpawnSpec spec = new Chapter2EnemySpawnSpec();
            if (milestoneIndex == 1)
            {
                spec.EnemyId = EnemyWargRider;
                spec.FallbackEnemyId = EnemyHungryWarg;
                spec.UnitCount = (p >= 6) ? 3 : (p >= 4 ? 2 : 1);
                spec.MakeElite = (p >= 7);
                spec.AnnouncementKey = "CH2_THREAT_M1_SPAWN";
            }
            else
            {
                spec.EnemyId = EnemyUrukWarrior;
                spec.FallbackEnemyId = EnemyOrcMarauder;
                spec.UnitCount = (p >= 5) ? 3 : 2;
                spec.MakeElite = (p >= 5);
                spec.AnnouncementKey = "CH2_THREAT_M2_SPAWN";
            }
            return new Chapter2EnemySpawnSpec[] { spec };
        }

        public static int[] GetAllConfiguredEnemyIds()
        {
            return new int[]
            {
                EnemyGoblinScout,
                EnemyRuffian,
                EnemyOrcMarauder,
                EnemyOrcHunter,
                EnemyHungryWarg,
                EnemyHillTroll,
                EnemyWight,
                EnemyGiantSpider,
                EnemyPitGoblin,
                EnemyOrcTaskmaster,
                EnemyShadowman,
                EnemyCaveTroll,
                EnemyWargRider,
                EnemyUrukWarrior
            };
        }

        public static Chapter2Resolution OnTrollDefeatedInCombat(string namedKey, Chapter2State state)
        {
            Chapter2Resolution res = new Chapter2Resolution();
            if (state == null)
            {
                return res;
            }
            if (namedKey == "CH2_ENEMY_TOM")
            {
                state.TomDefeated = true;
            }
            else if (namedKey == "CH2_ENEMY_BERT")
            {
                state.BertDefeated = true;
            }
            else if (namedKey == "CH2_ENEMY_WILLIAM")
            {
                state.WilliamDefeated = true;
            }

            if (!state.AreTrollsResolved() && state.TomDefeated && state.BertDefeated && state.WilliamDefeated)
            {
                state.TrollsDefeatedInCombat = true;
                state.Act = 3;
                res.Passed = true;
                res.LoreDelta = 1;
                res.SpawnKey = true;
                res.MessageKey = "CH2_TROLLS_DEFEATED_COMBAT";
            }
            return res;
        }

        public static Chapter2Resolution ResolveEncounter(int tokenId, int choiceIndex, int successes, Chapter2State state, int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            Chapter2Resolution res = new Chapter2Resolution();
            bool passed = successes >= 2;

            switch (tokenId)
            {
                case TokenEastRoadTracks:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_EAST_ROAD_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH2_EAST_ROAD_FAIL";
                    }
                    break;

                case TokenHoarwellBridge:
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_BRIDGE_PASS";
                    }
                    else
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.RemoveToken = true;
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyGoblinScout, EnemyGoblinScout, p >= 5 ? 3 : 2, false, "CH2_SPAWN_GOBLINS")
                        };
                        res.MessageKey = "CH2_BRIDGE_FAIL";
                    }
                    break;

                case TokenMudPitTrap:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH2_MUD_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyPitGoblin, EnemyGoblinScout, p >= 4 ? 3 : 2, p >= 6, "CH2_SPAWN_PIT_GOBLINS")
                        };
                        res.MessageKey = "CH2_MUD_FAIL";
                    }
                    break;

                case TokenCampGandalf:
                    res.Passed = true;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    res.InspirationDelta = 1;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH2_CAMP_GANDALF_PASS";
                    break;

                case TokenCampDwarves:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ClueDelta = 1;
                        state.CluesFound++;
                        res.InspirationDelta = 1;
                        if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
                        {
                            state.Act = 2;
                            res.AdvanceToAct2 = true;
                        }
                        res.MessageKey = "CH2_CAMP_DWARVES_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyHungryWarg, EnemyHungryWarg, p >= 5 ? 3 : 2, false, "CH2_SPAWN_WARGS")
                        };
                        res.MessageKey = "CH2_CAMP_DWARVES_FAIL";
                    }
                    break;

                case TokenWatchHillLookout:
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.LoreDelta = 1;
                        res.ClueDelta = 1;
                        state.CluesFound++;
                        if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
                        {
                            state.Act = 2;
                            res.AdvanceToAct2 = true;
                        }
                        res.MessageKey = "CH2_WATCH_HILL_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.FacedownFear = 1;
                        res.MessageKey = "CH2_WATCH_HILL_FAIL";
                    }
                    break;

                case TokenRuinsAmbush:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (choiceIndex == 1)
                    {
                        res.ThreatDelta = passed ? -2 : 2;
                        res.InspirationDelta = passed ? 1 : 0;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyRuffian, EnemyRuffian, p >= 4 ? 3 : 2, p >= 6, "CH2_SPAWN_RUFFIANS"),
                            MakeSpec(EnemyHungryWarg, EnemyHungryWarg, p >= 5 ? 2 : 1, false, "CH2_SPAWN_WARGS")
                        };
                        res.MessageKey = passed ? "CH2_RUINS_PASS_B" : "CH2_RUINS_FAIL_B";
                    }
                    else
                    {
                        if (passed)
                        {
                            res.ThreatDelta = -2;
                            res.ClueDelta = 1;
                            state.CluesFound++;
                            if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
                            {
                                state.Act = 2;
                                res.AdvanceToAct2 = true;
                            }
                            res.MessageKey = "CH2_RUINS_PASS_A";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownDamage = 1;
                            res.Spawns = new Chapter2EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyRuffian, EnemyRuffian, p >= 4 ? 3 : 2, false, "CH2_SPAWN_RUFFIANS")
                            };
                            res.MessageKey = "CH2_RUINS_FAIL_A";
                        }
                    }
                    break;

                case TokenBrambleSpider:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.LoreDelta = 1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_SPIDER_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.FacedownFear = 1;
                        res.MessageKey = "CH2_SPIDER_FAIL";
                    }
                    // A Aranha Gigante embosca a mata em ambas as situacoes se falhar ou em 4+ jogadores.
                    if (!passed || p >= 4)
                    {
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyGiantSpider, EnemyHungryWarg, p >= 5 ? 2 : 1, !passed && p >= 5, "CH2_SPAWN_SPIDER")
                        };
                    }
                    break;

                case TokenBramblePony:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.InspirationDelta = 1;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH2_BRAMBLE_PONY_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH2_BRAMBLE_PONY_FAIL";
                    }
                    break;

                case TokenGloomShadow:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (choiceIndex == 1)
                    {
                        if (passed)
                        {
                            res.LoreDelta = 2;
                            res.FacedownFear = 1;
                            res.MessageKey = "CH2_GLOOM_PASS_B";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownFear = 2;
                            res.Spawns = new Chapter2EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyWight, EnemyOrcMarauder, p >= 5 ? 2 : 1, p >= 6, "CH2_SPAWN_WIGHT")
                            };
                            res.MessageKey = "CH2_GLOOM_FAIL_B";
                        }
                    }
                    else
                    {
                        if (passed)
                        {
                            res.LoreDelta = 2;
                            res.ThreatDelta = -1;
                            res.MessageKey = "CH2_GLOOM_PASS_A";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownFear = 1;
                            res.Spawns = new Chapter2EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyShadowman, EnemyWight, p >= 5 ? 2 : 1, false, "CH2_SPAWN_SHADOWMAN")
                            };
                            res.MessageKey = "CH2_GLOOM_FAIL_A";
                        }
                    }
                    break;

                case TokenCabinSurvivor:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ClueDelta = 1;
                        state.CluesFound++;
                        res.InspirationDelta = 1;
                        if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
                        {
                            state.Act = 2;
                            res.AdvanceToAct2 = true;
                        }
                        res.MessageKey = "CH2_CABIN_SURVIVOR_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH2_CABIN_SURVIVOR_FAIL";
                    }
                    break;

                case TokenCabinSupplies:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 2;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH2_CABIN_SUPPLIES_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcHunter, EnemyOrcMarauder, p >= 5 ? 2 : 1, false, "CH2_SPAWN_ORCS"),
                            MakeSpec(EnemyOrcTaskmaster, EnemyOrcMarauder, 1, p >= 6, "CH2_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH2_CABIN_SUPPLIES_FAIL";
                    }
                    break;

                case TokenTrollCampfire:
                    return ResolveTrollCampfire(choiceIndex, successes, state, p);

                case TokenCapturedPonies:
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        state.PoniesSaved = true;
                        res.ThreatDelta = -3;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_CAPTURED_PONIES_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.MessageKey = "CH2_CAPTURED_PONIES_FAIL";
                    }
                    break;

                case TokenTrollKey:
                    res.Passed = true;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    state.HasCaveKey = true;
                    res.UnlockCave = true;
                    state.Act = 3;
                    res.MessageKey = "CH2_TROLL_KEY_PASS";
                    break;

                case TokenTrollCaveBlades:
                    if (!state.HasCaveKey)
                    {
                        res.Passed = false;
                        res.RemoveToken = false;
                        res.MessageKey = "CH2_CAVE_LOCKED";
                        break;
                    }
                    res.Passed = true;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    state.GondolinDaggerAwarded = true;
                    res.LoreDelta = 2;
                    res.GrantGondolinDagger = true;
                    res.EndChapterVictory = true;
                    res.MessageKey = "CH2_CAVE_BLADES_PASS";
                    break;

                case TokenTrollCaveGold:
                    if (!state.HasCaveKey)
                    {
                        res.Passed = false;
                        res.RemoveToken = false;
                        res.MessageKey = "CH2_CAVE_LOCKED";
                        break;
                    }
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        state.CaveGoldTaken = true;
                        res.LoreDelta = 1;
                        res.GrantTitleId = TitleLuckwearerId;
                        res.MessageKey = "CH2_CAVE_GOLD_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.MessageKey = "CH2_CAVE_GOLD_FAIL";
                    }
                    break;

                // Extras 3-7 jogadores: ZERO Lore (apenas Inspiracao, Ameaca e combate variado).
                case TokenHollowGoblins:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_HOLLOW_GOBLINS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyPitGoblin, EnemyGoblinScout, p >= 5 ? 2 : 1, false, "CH2_SPAWN_PIT_GOBLINS"),
                            MakeSpec(EnemyGoblinScout, EnemyGoblinScout, 1, false, "CH2_SPAWN_GOBLINS")
                        };
                        res.MessageKey = "CH2_HOLLOW_GOBLINS_FAIL";
                    }
                    break;

                case TokenHollowTracks:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkExtraTokenDone(tokenId);
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_HOLLOW_TRACKS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH2_HOLLOW_TRACKS_FAIL";
                    }
                    break;

                case TokenDeepWoodsCache:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 2;
                        res.MessageKey = "CH2_DEEP_WOODS_CACHE_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH2_DEEP_WOODS_CACHE_FAIL";
                    }
                    break;

                case TokenDeepWoodsOrcs:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH2_DEEP_WOODS_ORCS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcTaskmaster, EnemyOrcMarauder, 1, false, "CH2_SPAWN_ORCS"),
                            MakeSpec(EnemyOrcMarauder, EnemyOrcMarauder, p >= 6 ? 2 : 1, false, "CH2_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH2_DEEP_WOODS_ORCS_FAIL";
                    }
                    break;

                case TokenRidgeWargs:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_RIDGE_WARGS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyWargRider, EnemyHungryWarg, p >= 6 ? 2 : 1, false, "CH2_THREAT_M1_SPAWN")
                        };
                        res.MessageKey = "CH2_RIDGE_WARGS_FAIL";
                    }
                    break;

                case TokenRidgeVantage:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 1;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH2_RIDGE_VANTAGE_PASS";
                    }
                    else
                    {
                        res.FacedownFear = 1;
                        res.MessageKey = "CH2_RIDGE_VANTAGE_FAIL";
                    }
                    break;

                case TokenGladeFlowers:
                    res.Passed = true;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    res.InspirationDelta = 1;
                    res.ThreatDelta = -2;
                    res.MessageKey = "CH2_GLADE_FLOWERS_PASS";
                    break;

                case TokenGladeAmbush:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH2_GLADE_AMBUSH_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcHunter, EnemyRuffian, 2, false, "CH2_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH2_GLADE_AMBUSH_FAIL";
                    }
                    break;

                case TokenBattlefieldRelic:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 2;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH2_BATTLEFIELD_RELIC_PASS";
                    }
                    else
                    {
                        res.FacedownFear = 1;
                        res.MessageKey = "CH2_BATTLEFIELD_RELIC_FAIL";
                    }
                    break;

                case TokenBattlefieldUruk:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH2_BATTLEFIELD_URUK_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter2EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyUrukWarrior, EnemyWight, 2, p >= 7, "CH2_THREAT_M2_SPAWN")
                        };
                        res.MessageKey = "CH2_BATTLEFIELD_URUK_FAIL";
                    }
                    break;

                case TokenAbductedSack:
                    res.Passed = passed;
                    if (choiceIndex == 1)
                    {
                        if (passed)
                        {
                            state.AbductionSackFreed = true;
                            state.MarkCoreTokenDone(tokenId);
                            res.RemoveToken = true;
                            res.ThreatDelta = -1;
                            res.InspirationDelta = 1;
                            res.ClueDelta = 1;
                            state.CluesFound++;
                            if (state.TrollsAlerted)
                            {
                                res.DawnDelta = 1;
                                state.DawnProgress++;
                            }
                            else if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
                            {
                                state.Act = 2;
                                res.AdvanceToAct2 = true;
                            }
                            res.MessageKey = "CH2_ABDUCT_SACK_PASS_B";
                        }
                        else
                        {
                            res.RemoveToken = false;
                            res.ThreatDelta = 2;
                            res.FacedownFear = 1;
                            res.MessageKey = "CH2_ABDUCT_SACK_FAIL_B";
                        }
                    }
                    else
                    {
                        if (passed)
                        {
                            state.AbductionSackFreed = true;
                            state.MarkCoreTokenDone(tokenId);
                            res.RemoveToken = true;
                            res.ThreatDelta = -2;
                            res.InspirationDelta = 1;
                            res.MessageKey = "CH2_ABDUCT_SACK_PASS_A";
                        }
                        else
                        {
                            res.RemoveToken = false;
                            res.ThreatDelta = 1;
                            res.FacedownDamage = 1;
                            res.MessageKey = "CH2_ABDUCT_SACK_FAIL_A";
                        }
                    }
                    break;
            }

            return res;
        }

        private static Chapter2Resolution ResolveTrollCampfire(int choiceIndex, int successes, Chapter2State state, int playerCount)
        {
            Chapter2Resolution res = new Chapter2Resolution();
            if (state.AreTrollsResolved())
            {
                res.Passed = true;
                res.RemoveToken = true;
                res.MessageKey = "CH2_DAWN_PETRIFY";
                return res;
            }

            // Fase A: antes dos trolls serem alertados -> furtar a bolsa ou atacar de surpresa.
            if (!state.TrollsAlerted)
            {
                state.Act = 2;
                state.StealthAttempted = true;
                if (choiceIndex == 0)
                {
                    if (successes >= 2)
                    {
                        state.StealthSucceeded = true;
                        state.TrollsAlerted = true;
                        res.Passed = true;
                        res.AdvanceToAct2 = true;
                        res.GrantTitleId = TitleConeyFootId;
                        res.SpawnTrolls = true;
                        res.Spawns = GetTrollClimaxSpawns(playerCount, true);
                        res.MessageKey = "CH2_TROLL_STEALTH_PASS";
                    }
                    else
                    {
                        state.TrollsAlerted = true;
                        res.Passed = false;
                        res.AdvanceToAct2 = true;
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.SpawnTrolls = true;
                        res.Spawns = GetTrollClimaxSpawns(playerCount, false);
                        res.MessageKey = "CH2_TROLL_STEALTH_FAIL";
                    }
                }
                else
                {
                    state.TrollsAlerted = true;
                    res.Passed = true;
                    res.AdvanceToAct2 = true;
                    res.InspirationDelta = 1;
                    res.SpawnTrolls = true;
                    res.Spawns = GetTrollClimaxSpawns(playerCount, false);
                    res.MessageKey = "CH2_TROLL_AMBUSH_START";
                }
                return res;
            }

            // Fase B: trolls alertados -> enrolar discutindo receitas ate a Aurora.
            int clampedGain = successes < 0 ? 0 : successes;
            res.DawnDelta = clampedGain;
            state.DawnProgress += clampedGain;
            int target = GetDawnTarget(playerCount);

            if (state.DawnProgress >= target)
            {
                state.TrollsPetrified = true;
                state.Act = 3;
                state.MarkCoreTokenDone(TokenTrollCampfire);
                res.Passed = true;
                res.RemoveToken = true;
                res.PetrifyTrolls = true;
                res.SpawnKey = true;
                res.LoreDelta = 1;
                res.MessageKey = "CH2_DAWN_PETRIFY";
            }
            else if (clampedGain > 0)
            {
                res.Passed = true;
                res.ThreatDelta = -1;
                res.MessageKey = "CH2_DAWN_STALL_PASS";
            }
            else
            {
                res.Passed = false;
                res.ThreatDelta = 2;
                res.FacedownFear = 1;
                res.MessageKey = "CH2_DAWN_STALL_FAIL";
            }
            return res;
        }

        private static Chapter2EnemySpawnSpec MakeSpec(int enemyId, int fallbackId, int count, bool elite, string announcementKey)
        {
            Chapter2EnemySpawnSpec spec = new Chapter2EnemySpawnSpec();
            spec.EnemyId = enemyId;
            spec.FallbackEnemyId = fallbackId;
            spec.UnitCount = count < 1 ? 1 : count;
            spec.MakeElite = elite;
            spec.AnnouncementKey = announcementKey;
            return spec;
        }

        public static string GetObjectiveKey(Chapter2State state)
        {
            if (state == null)
            {
                return "CH2_OBJ_ACT1_SEARCH";
            }
            if (state.Act >= 3 || state.AreTrollsResolved())
            {
                return state.HasCaveKey ? "CH2_OBJ_ACT3_CAVE" : "CH2_OBJ_ACT3_KEY";
            }
            if (state.Act == 2 || state.TrollsAlerted)
            {
                return "CH2_OBJ_ACT2_TROLLS";
            }
            return "CH2_OBJ_ACT1_SEARCH";
        }

        public static string GetRoundEventKey(int round, Chapter2State state)
        {
            if (state == null || round <= 1 || round <= state.LastRoundEventShown)
            {
                return string.Empty;
            }
            if (state.Act == 1)
            {
                if (round == 2)
                {
                    state.LastRoundEventShown = round;
                    return "CH2_ROUND_RAIN";
                }
                if (round == 4)
                {
                    state.LastRoundEventShown = round;
                    return "CH2_ROUND_DISTANT_FIRE";
                }
            }
            else if (state.Act == 2)
            {
                if (state.LastRoundEventShown < 100)
                {
                    state.LastRoundEventShown = 100;
                    return "CH2_ROUND_DAWN_SKY";
                }
            }
            else if (state.Act >= 3 && state.LastRoundEventShown < 200)
            {
                state.LastRoundEventShown = 200;
                return "CH2_ROUND_CAVE_MORNING";
            }
            return string.Empty;
        }
    }
}
