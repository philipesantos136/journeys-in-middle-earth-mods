// Regras puras do Capitulo 3 (9903 - Passagem Alta / Gigantes de Pedra).
// Compativel com Add-Type do Windows PowerShell (C# 5) e com netstandard2.1 em src/JimeMods.csproj:
// sem dependencia de UnityEngine, sem using no topo e sem sintaxe C# 6+.
namespace JimeMods
{
    public enum Chapter3TileRole
    {
        Start = 0,
        StoneBridge = 1,
        RidgeRiver = 2,
        RazorSpire = 3,
        SteepCrags = 4,
        WindSweptRock = 5,
        RuinedBridges = 6,
        StatueRidge = 7,
        SulphurRocks = 8,
        ShelterMouth = 9,
        GoblinCrack = 10,
        ExtraHighPass = 11,
        ExtraCastleRuins = 12,
        ExtraGarrison = 13,
        ExtraTowerRuins = 14,
        ExtraMountainLake = 15
    }

    public sealed class Chapter3TilePlan
    {
        public int Index;
        public string TileId;
        public Chapter3TileRole Role;
        public int PrimaryTokenId;
        public int SecondaryTokenId;
        public int TerrainTokenId;
        public int DarknessTokenId;
        public string FlavorKey;
    }

    public sealed class Chapter3EnemySpawnSpec
    {
        public int EnemyId;
        public int FallbackEnemyId;
        public int UnitCount;
        public bool MakeElite;
        public int ExtraHealthPerPlayer;
        public string NamedKey;
        public string AnnouncementKey;
    }

    public sealed class Chapter3Resolution
    {
        public bool Passed;
        public bool RemoveToken;
        public int LoreDelta;
        public int ThreatDelta;
        public int InspirationDelta;
        public int FacedownFear;
        public int FacedownDamage;
        public int ClueDelta;
        public int BarricadeDelta;
        public bool AdvanceToAct2;
        public bool AdvanceToAct3;
        public bool TriggerCollapse;
        public bool SpawnAmbush;
        public bool SealCrack;
        public bool GrantLegendarium;
        public int GrantTitleId;
        public bool EndChapterVictory;
        public Chapter3EnemySpawnSpec[] Spawns;
        public string MessageKey;
    }

    public sealed class Chapter3State
    {
        public int RevealedSectionMask = 1;
        public int ExploredSectionMask = 1;
        public int ShelterSectionId = -1;
        public int GoblinCrackSectionId = -1;
        public int CollapsedSectionId = -1;
        public bool CollapseTriggered;
        public int Act = 1;
        public int CluesFound;
        public bool AmbushAlerted;
        public int BarricadeProgress;
        public bool ForemanDefeated;
        public bool CrackSealed;
        public bool SuppliesSaved;
        public bool RelicAwarded;
        public bool ThreatMilestone1Triggered;
        public bool ThreatMilestone2Triggered;
        public bool AlternativeEndingTriggered;
        public int ResolvedCoreTokenMask;
        public int ResolvedExtraTokenMask;
        public int LastRoundEventShown;
        public bool CarryoverGondolin;
        public bool CarryoverTrollsPetrified;
        public bool CarryoverTrollsSlain;
        public bool CarryoverPoniesSaved;
        public bool CarryoverThreatPenalty;
        public bool CarryoverCh1Wagon;

        public void Reset()
        {
            RevealedSectionMask = 1;
            ExploredSectionMask = 1;
            ShelterSectionId = -1;
            GoblinCrackSectionId = -1;
            CollapsedSectionId = -1;
            CollapseTriggered = false;
            Act = 1;
            CluesFound = 0;
            AmbushAlerted = false;
            BarricadeProgress = 0;
            ForemanDefeated = false;
            CrackSealed = false;
            SuppliesSaved = false;
            RelicAwarded = false;
            ThreatMilestone1Triggered = false;
            ThreatMilestone2Triggered = false;
            AlternativeEndingTriggered = false;
            ResolvedCoreTokenMask = 0;
            ResolvedExtraTokenMask = 0;
            LastRoundEventShown = 0;
            CarryoverGondolin = false;
            CarryoverTrollsPetrified = false;
            CarryoverTrollsSlain = false;
            CarryoverPoniesSaved = false;
            CarryoverThreatPenalty = false;
            CarryoverCh1Wagon = false;
        }

        public bool IsSectionRevealed(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31 || sectionId == CollapsedSectionId)
            {
                return false;
            }
            return (RevealedSectionMask & (1 << sectionId)) != 0;
        }

        public void MarkSectionRevealed(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31 || sectionId == CollapsedSectionId)
            {
                return;
            }
            RevealedSectionMask |= (1 << sectionId);
        }

        public bool IsSectionExplored(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31 || sectionId == CollapsedSectionId)
            {
                return false;
            }
            return (ExploredSectionMask & (1 << sectionId)) != 0;
        }

        public void MarkSectionExplored(int sectionId)
        {
            if (sectionId < 0 || sectionId >= 31 || sectionId == CollapsedSectionId)
            {
                return;
            }
            ExploredSectionMask |= (1 << sectionId);
            RevealedSectionMask |= (1 << sectionId);
        }

        public bool IsCoreTokenDone(int tokenId)
        {
            int bit = Chapter3Rules.GetCoreTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return false;
            }
            return (ResolvedCoreTokenMask & (1 << bit)) != 0;
        }

        public void MarkCoreTokenDone(int tokenId)
        {
            int bit = Chapter3Rules.GetCoreTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return;
            }
            ResolvedCoreTokenMask |= (1 << bit);
        }

        public bool IsExtraTokenDone(int tokenId)
        {
            int bit = Chapter3Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return false;
            }
            return (ResolvedExtraTokenMask & (1 << bit)) != 0;
        }

        public void MarkExtraTokenDone(int tokenId)
        {
            int bit = Chapter3Rules.GetExtraTokenBitIndex(tokenId);
            if (bit < 0 || bit >= 31)
            {
                return;
            }
            ResolvedExtraTokenMask |= (1 << bit);
        }

        public bool IsTokenDone(int tokenId)
        {
            if (Chapter3Rules.IsExtraTokenId(tokenId))
            {
                return IsExtraTokenDone(tokenId);
            }
            return IsCoreTokenDone(tokenId);
        }

        public bool IsClimaxResolved()
        {
            return CrackSealed || ForemanDefeated;
        }

        public void SaveToRules(System.Collections.Generic.List<string> rules)
        {
            if (rules == null)
            {
                return;
            }
            Chapter3Rules.ClearRuleTags(rules);

            AddFlag(rules, Chapter3Rules.TagRevealedMask + RevealedSectionMask);
            AddFlag(rules, Chapter3Rules.TagExploredMask + ExploredSectionMask);
            if (ShelterSectionId >= 0) AddFlag(rules, Chapter3Rules.TagShelterSection + ShelterSectionId);
            if (GoblinCrackSectionId >= 0) AddFlag(rules, Chapter3Rules.TagCrackSection + GoblinCrackSectionId);
            if (CollapsedSectionId >= 0) AddFlag(rules, Chapter3Rules.TagCollapsedSection + CollapsedSectionId);
            if (CollapseTriggered) AddFlag(rules, Chapter3Rules.TagCollapseTriggered);
            AddFlag(rules, Chapter3Rules.TagAct + Act);
            if (CluesFound > 0) AddFlag(rules, Chapter3Rules.TagClues + CluesFound);
            if (AmbushAlerted) AddFlag(rules, Chapter3Rules.TagAmbushAlerted);
            if (BarricadeProgress > 0) AddFlag(rules, Chapter3Rules.TagBarricadeProgress + BarricadeProgress);
            if (ForemanDefeated) AddFlag(rules, Chapter3Rules.TagForemanDefeated);
            if (CrackSealed) AddFlag(rules, Chapter3Rules.TagCrackSealed);
            if (SuppliesSaved) AddFlag(rules, Chapter3Rules.TagSuppliesSaved);
            if (RelicAwarded) AddFlag(rules, Chapter3Rules.TagRelicAwarded);
            if (ThreatMilestone1Triggered) AddFlag(rules, Chapter3Rules.TagMilestone1);
            if (ThreatMilestone2Triggered) AddFlag(rules, Chapter3Rules.TagMilestone2);
            if (AlternativeEndingTriggered) AddFlag(rules, Chapter3Rules.TagAlternativeEnding);
            if (ResolvedCoreTokenMask != 0) AddFlag(rules, Chapter3Rules.TagCoreMask + ResolvedCoreTokenMask);
            if (ResolvedExtraTokenMask != 0) AddFlag(rules, Chapter3Rules.TagExtraMask + ResolvedExtraTokenMask);
            if (LastRoundEventShown > 0) AddFlag(rules, Chapter3Rules.TagLastRoundEvent + LastRoundEventShown);
            if (CarryoverGondolin) AddFlag(rules, Chapter3Rules.TagCarryoverGondolin);
            if (CarryoverTrollsPetrified) AddFlag(rules, Chapter3Rules.TagCarryoverPetrified);
            if (CarryoverTrollsSlain) AddFlag(rules, Chapter3Rules.TagCarryoverSlain);
            if (CarryoverPoniesSaved) AddFlag(rules, Chapter3Rules.TagCarryoverPonies);
            if (CarryoverThreatPenalty) AddFlag(rules, Chapter3Rules.TagCarryoverPenalty);
            if (CarryoverCh1Wagon) AddFlag(rules, Chapter3Rules.TagCarryoverWagon);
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
                if (string.IsNullOrEmpty(tag) || !tag.StartsWith(Chapter3Rules.RulePrefix))
                {
                    continue;
                }
                if (tag == Chapter3Rules.TagCollapseTriggered) CollapseTriggered = true;
                else if (tag == Chapter3Rules.TagAmbushAlerted) AmbushAlerted = true;
                else if (tag == Chapter3Rules.TagForemanDefeated) ForemanDefeated = true;
                else if (tag == Chapter3Rules.TagCrackSealed) CrackSealed = true;
                else if (tag == Chapter3Rules.TagSuppliesSaved) SuppliesSaved = true;
                else if (tag == Chapter3Rules.TagRelicAwarded) RelicAwarded = true;
                else if (tag == Chapter3Rules.TagMilestone1) ThreatMilestone1Triggered = true;
                else if (tag == Chapter3Rules.TagMilestone2) ThreatMilestone2Triggered = true;
                else if (tag == Chapter3Rules.TagAlternativeEnding) AlternativeEndingTriggered = true;
                else if (tag == Chapter3Rules.TagCarryoverGondolin) CarryoverGondolin = true;
                else if (tag == Chapter3Rules.TagCarryoverPetrified) CarryoverTrollsPetrified = true;
                else if (tag == Chapter3Rules.TagCarryoverSlain) CarryoverTrollsSlain = true;
                else if (tag == Chapter3Rules.TagCarryoverPonies) CarryoverPoniesSaved = true;
                else if (tag == Chapter3Rules.TagCarryoverPenalty) CarryoverThreatPenalty = true;
                else if (tag == Chapter3Rules.TagCarryoverWagon) CarryoverCh1Wagon = true;
                else if (tag.StartsWith(Chapter3Rules.TagRevealedMask)) RevealedSectionMask = ParseTrailingInt(tag, Chapter3Rules.TagRevealedMask, 1);
                else if (tag.StartsWith(Chapter3Rules.TagExploredMask)) ExploredSectionMask = ParseTrailingInt(tag, Chapter3Rules.TagExploredMask, 1);
                else if (tag.StartsWith(Chapter3Rules.TagShelterSection)) ShelterSectionId = ParseTrailingInt(tag, Chapter3Rules.TagShelterSection, -1);
                else if (tag.StartsWith(Chapter3Rules.TagCrackSection)) GoblinCrackSectionId = ParseTrailingInt(tag, Chapter3Rules.TagCrackSection, -1);
                else if (tag.StartsWith(Chapter3Rules.TagCollapsedSection)) CollapsedSectionId = ParseTrailingInt(tag, Chapter3Rules.TagCollapsedSection, -1);
                else if (tag.StartsWith(Chapter3Rules.TagAct)) Act = ParseTrailingInt(tag, Chapter3Rules.TagAct, 1);
                else if (tag.StartsWith(Chapter3Rules.TagClues)) CluesFound = ParseTrailingInt(tag, Chapter3Rules.TagClues, 0);
                else if (tag.StartsWith(Chapter3Rules.TagBarricadeProgress)) BarricadeProgress = ParseTrailingInt(tag, Chapter3Rules.TagBarricadeProgress, 0);
                else if (tag.StartsWith(Chapter3Rules.TagCoreMask)) ResolvedCoreTokenMask = ParseTrailingInt(tag, Chapter3Rules.TagCoreMask, 0);
                else if (tag.StartsWith(Chapter3Rules.TagExtraMask)) ResolvedExtraTokenMask = ParseTrailingInt(tag, Chapter3Rules.TagExtraMask, 0);
                else if (tag.StartsWith(Chapter3Rules.TagLastRoundEvent)) LastRoundEventShown = ParseTrailingInt(tag, Chapter3Rules.TagLastRoundEvent, 0);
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

    public static class Chapter3Rules
    {
        public const int CampaignId = 99;
        public const int AdventureId = 9903;

        public const int MinPlayers = 2;
        public const int MaxPlayers = 7;

        public const int MinJourneyTiles = 11;
        public const int MaxJourneyTiles = 16;
        public const int BaseThreatLimit = 24;
        public const int ThreatPerPlayer = 16;
        public const int CluesRequiredForAct2 = 2;

        // 16 IDs oficiais verificados em sharedassets0.assets (JME01 + JME05 + JME08 + packs).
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
        public const int EnemyNamelessThing = 30;
        public const int EnemyCaveTroll = 31;
        public const int EnemyFellBeast = 51;
        public const int EnemyWargRider = 52;
        public const int EnemyUrukWarrior = 57;

        public const int ItemLegendariumOfThrorId = 77;
        public const int ItemOldMapFallbackId = 64;
        public const int TitleStoneTalkerId = 2;
        public const int TitleGaleRockId = 11;

        // Flags de entrada (Caps. 1 e 2) em SerializedGame.UnlockedChainEncounterIds.
        public const int ChainCh1WagonTitle = 990104;
        public const int ChainCh2TrollsPetrified = 990201;
        public const int ChainCh2TrollsDefeated = 990202;
        public const int ChainCh2PoniesSaved = 990203;
        public const int ChainCh2GondolinDagger = 990204;
        public const int ChainCh2ThreatFallback = 990205;

        // Flags de saida (Cap. 3 -> Cap. 4).
        public const int ChainCh3CrackSealed = 990301;
        public const int ChainCh3ForemanSlain = 990302;
        public const int ChainCh3SuppliesSaved = 990303;
        public const int ChainCh3RelicFound = 990304;
        public const int ChainCh3ThreatFallback = 990305;

        // Catalogo curado de 16 pecas de montanha (JME01 + JME05 + JME08), zero colisao A/B.
        public static readonly string[] CoreTileIds = new string[]
        {
            "200A", "202B", "209A", "311A", "402A", "201A",
            "305B", "227A", "215A", "214B", "213B"
        };

        public static readonly string[] ExtraTileIds = new string[]
        {
            "403A", "400B", "226A", "103B", "308A"
        };

        // 16 equivalentes exclusivos do Core Set (JME01) para fallback seguro.
        public static readonly string[] FallbackCoreTileIds = new string[]
        {
            "200A", "202B", "209A", "207A", "302A", "201A",
            "305B", "304A", "306A", "206A", "208A",
            "103A", "400B", "307A", "301A", "308A"
        };

        // Faixa exclusiva de tokens do Capitulo 3 (10300..10399).
        public const int TokenMinId = 10300;
        public const int TokenMaxId = 10399;

        // Ato 1 - Nucleo (Max Lore = 9 contando Ato 3 +2)
        public const int TokenPassCairn = 10301;
        public const int TokenStoneBridgeCrossing = 10302;
        public const int TokenRidgeRiverFord = 10303;
        public const int TokenRazorSpireLookout = 10304; // +1 Lore
        public const int TokenDwarfRelic = 10305; // +1 Lore + Legendario de Thror
        public const int TokenSteepCragsClimb = 10306;
        public const int TokenWindSweptGiants = 10307; // +1 Lore + Titulo 2_Stone Talker
        public const int TokenRuinedSpan = 10308;
        public const int TokenStatueWatchers = 10309; // +2 Lore
        public const int TokenSulphurCrevice = 10310; // +1 Lore
        public const int TokenPonyBaggage = 10311; // +1 Lore + SuppliesSaved

        // Ato 2 / 3 - Abrigo e Rachadura dos Orcs
        public const int TokenShelterCamp = 10320;
        public const int TokenGoblinCrackSeal = 10330; // +2 Lore + Titulo 11_Gale Rock

        // Extras 3-7 jogadores (ESTRITAMENTE 0 Lore em todos)
        public const int TokenExtraPassScouts = 10340;
        public const int TokenExtraPassRuins = 10341;
        public const int TokenExtraCastleBanner = 10342;
        public const int TokenExtraCastleUruks = 10343;
        public const int TokenExtraGarrisonCache = 10344;
        public const int TokenExtraGarrisonWargs = 10345;
        public const int TokenExtraTowerSignal = 10346;
        public const int TokenExtraTowerTaskmaster = 10347;
        public const int TokenExtraLakeMist = 10348;
        public const int TokenExtraLakeTroll = 10349;

        // Terrenos 3D e Escuridao
        public const int TokenTerrainFog = 10360;
        public const int TokenTerrainRocks = 10361;
        public const int TokenTerrainPit = 10362;
        public const int TokenTerrainLog = 10363;
        public const int TokenTerrainWeb = 10364;
        public const int TokenTerrainBushes = 10365;
        public const int TokenTerrainShelterFire = 10366;
        public const int TokenTerrainCrackFire = 10367;
        public const int TokenDarknessStatues = 10370;
        public const int TokenDarknessCrack = 10371;

        // Prefixo e tags de persistencia
        public const string RulePrefix = "9903_";
        public const string TagRevealedMask = "9903_REV_MASK_";
        public const string TagExploredMask = "9903_EXP_MASK_";
        public const string TagShelterSection = "9903_SHELTER_SEC_";
        public const string TagCrackSection = "9903_CRACK_SEC_";
        public const string TagCollapsedSection = "9903_COLLAPSED_SEC_";
        public const string TagCollapseTriggered = "9903_COLLAPSE_OK";
        public const string TagAct = "9903_ACT_";
        public const string TagClues = "9903_CLUES_";
        public const string TagAmbushAlerted = "9903_AMBUSH_ALERT";
        public const string TagBarricadeProgress = "9903_BARRICADE_";
        public const string TagForemanDefeated = "9903_FOREMAN_DEAD";
        public const string TagCrackSealed = "9903_CRACK_SEALED";
        public const string TagSuppliesSaved = "9903_SUPPLIES_OK";
        public const string TagRelicAwarded = "9903_RELIC_OK";
        public const string TagMilestone1 = "9903_M1_OK";
        public const string TagMilestone2 = "9903_M2_OK";
        public const string TagAlternativeEnding = "9903_ALT_END";
        public const string TagCoreMask = "9903_CORE_MASK_";
        public const string TagExtraMask = "9903_EXTRA_MASK_";
        public const string TagLastRoundEvent = "9903_ROUND_EVT_";
        public const string TagCarryoverGondolin = "9903_C_GONDOLIN";
        public const string TagCarryoverPetrified = "9903_C_STONE";
        public const string TagCarryoverSlain = "9903_C_SLAIN";
        public const int MaxAct = 3;
        public const string TagCarryoverPonies = "9903_C_PONIES";
        public const string TagCarryoverPenalty = "9903_C_PENALTY";
        public const string TagCarryoverWagon = "9903_C_WAGON";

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

        public static int GetBarricadeTarget(int playerCount)
        {
            return ClampPlayerCount(playerCount) + 1;
        }

        public static int GetBarricadeMaxCounter(int playerCount)
        {
            int scaled = ClampPlayerCount(playerCount) * 2;
            return scaled < 6 ? 6 : scaled;
        }

        public static bool IsThreatAlternateEnding(int currentThreat, int threatLimit)
        {
            return threatLimit > 1 && currentThreat >= threatLimit - 1;
        }

        public static bool IsValidSpawnedCircleToken(int tokenType)
        {
            return tokenType >= 2 && tokenType <= 7;
        }

        public static bool IsExtraTokenId(int tokenId)
        {
            return tokenId >= TokenExtraPassScouts && tokenId <= TokenExtraLakeTroll;
        }

        public static bool IsTerrainTokenId(int tokenId)
        {
            return tokenId >= TokenTerrainFog && tokenId <= TokenTerrainCrackFire;
        }

        public static bool IsDarknessTokenId(int tokenId)
        {
            return tokenId >= TokenDarknessStatues && tokenId <= TokenDarknessCrack;
        }

        public static bool IsThreatTokenId(int tokenId)
        {
            return tokenId == TokenRidgeRiverFord ||
                   tokenId == TokenSteepCragsClimb ||
                   tokenId == TokenWindSweptGiants ||
                   tokenId == TokenRuinedSpan ||
                   tokenId == TokenSulphurCrevice ||
                   tokenId == TokenGoblinCrackSeal ||
                   tokenId == TokenExtraPassScouts ||
                   tokenId == TokenExtraCastleUruks ||
                   tokenId == TokenExtraGarrisonWargs ||
                   tokenId == TokenExtraTowerTaskmaster ||
                   tokenId == TokenExtraLakeTroll;
        }

        public static bool IsPersonTokenId(int tokenId)
        {
            return tokenId == TokenRazorSpireLookout ||
                   tokenId == TokenPonyBaggage ||
                   tokenId == TokenShelterCamp;
        }

        public static int GetCoreTokenBitIndex(int tokenId)
        {
            if (tokenId == TokenPassCairn) return 0;
            if (tokenId == TokenStoneBridgeCrossing) return 1;
            if (tokenId == TokenRidgeRiverFord) return 2;
            if (tokenId == TokenRazorSpireLookout) return 3;
            if (tokenId == TokenDwarfRelic) return 4;
            if (tokenId == TokenSteepCragsClimb) return 5;
            if (tokenId == TokenWindSweptGiants) return 6;
            if (tokenId == TokenRuinedSpan) return 7;
            if (tokenId == TokenStatueWatchers) return 8;
            if (tokenId == TokenSulphurCrevice) return 9;
            if (tokenId == TokenPonyBaggage) return 10;
            if (tokenId == TokenShelterCamp) return 11;
            if (tokenId == TokenGoblinCrackSeal) return 12;
            return -1;
        }

        public static int GetExtraTokenBitIndex(int tokenId)
        {
            if (tokenId >= TokenExtraPassScouts && tokenId <= TokenExtraLakeTroll)
            {
                return tokenId - TokenExtraPassScouts;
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

        public static int[] ComputeAdjacentHiddenSections(int[] neighborSectionIds, int revealedMask, int collapsedSectionId)
        {
            if (neighborSectionIds == null || neighborSectionIds.Length == 0)
            {
                return new int[0];
            }
            System.Collections.Generic.List<int> result = new System.Collections.Generic.List<int>(neighborSectionIds.Length);
            for (int i = 0; i < neighborSectionIds.Length; i++)
            {
                int id = neighborSectionIds[i];
                if (id < 0 || id >= 31 || id == collapsedSectionId)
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

        // Seleciona de forma deterministica uma secao revelada e segura para desmoronar sem
        // desconectar Start -> ShelterMouth, Start -> GoblinCrack ou qualquer outra secao revelada.
        public static int SelectCollapsibleSectionId(
            int sectionCount,
            int[][] adjacency,
            int startSectionId,
            int shelterSectionId,
            int crackSectionId,
            int revealedSectionMask,
            int[] priorityOrder)
        {
            if (sectionCount <= 2 || adjacency == null || startSectionId < 0 || startSectionId >= sectionCount)
            {
                return -1;
            }
            if (priorityOrder != null)
            {
                for (int i = 0; i < priorityOrder.Length; i++)
                {
                    int cand = priorityOrder[i];
                    if (IsSafeToCollapse(sectionCount, adjacency, startSectionId, shelterSectionId, crackSectionId, revealedSectionMask, cand))
                    {
                        return cand;
                    }
                }
            }
            for (int cand = sectionCount - 1; cand >= 0; cand--)
            {
                if (IsSafeToCollapse(sectionCount, adjacency, startSectionId, shelterSectionId, crackSectionId, revealedSectionMask, cand))
                {
                    return cand;
                }
            }
            return -1;
        }

        private static bool IsSafeToCollapse(
            int sectionCount,
            int[][] adjacency,
            int startSectionId,
            int shelterSectionId,
            int crackSectionId,
            int revealedSectionMask,
            int candidateId)
        {
            if (candidateId < 0 || candidateId >= sectionCount || candidateId >= 31)
            {
                return false;
            }
            if (candidateId == startSectionId || candidateId == shelterSectionId || candidateId == crackSectionId)
            {
                return false;
            }
            if ((revealedSectionMask & (1 << candidateId)) == 0)
            {
                return false;
            }
            if (shelterSectionId >= 0 && shelterSectionId < sectionCount)
            {
                if (!IsReachableWithout(sectionCount, adjacency, startSectionId, shelterSectionId, candidateId))
                {
                    return false;
                }
            }
            if (crackSectionId >= 0 && crackSectionId < sectionCount)
            {
                if (!IsReachableWithout(sectionCount, adjacency, startSectionId, crackSectionId, candidateId))
                {
                    return false;
                }
            }
            for (int s = 0; s < sectionCount && s < 31; s++)
            {
                if (s == candidateId || s == startSectionId)
                {
                    continue;
                }
                if ((revealedSectionMask & (1 << s)) != 0 &&
                    !IsReachableWithout(sectionCount, adjacency, startSectionId, s, candidateId))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsReachableWithout(
            int sectionCount,
            int[][] adjacency,
            int startSectionId,
            int targetSectionId,
            int blockedSectionId)
        {
            if (startSectionId == targetSectionId)
            {
                return true;
            }
            if (startSectionId == blockedSectionId || targetSectionId == blockedSectionId)
            {
                return false;
            }
            bool[] visited = new bool[sectionCount];
            System.Collections.Generic.Queue<int> queue = new System.Collections.Generic.Queue<int>();
            visited[startSectionId] = true;
            queue.Enqueue(startSectionId);

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur < 0 || cur >= adjacency.Length || adjacency[cur] == null)
                {
                    continue;
                }
                int[] neighbors = adjacency[cur];
                for (int i = 0; i < neighbors.Length; i++)
                {
                    int nb = neighbors[i];
                    if (nb < 0 || nb >= sectionCount || nb == blockedSectionId || visited[nb])
                    {
                        continue;
                    }
                    if (nb == targetSectionId)
                    {
                        return true;
                    }
                    visited[nb] = true;
                    queue.Enqueue(nb);
                }
            }
            return false;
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

        public static Chapter3TileRole GetRoleForTileId(string tileId)
        {
            if (tileId == "200A") return Chapter3TileRole.Start;
            if (tileId == "202B") return Chapter3TileRole.StoneBridge;
            if (tileId == "209A") return Chapter3TileRole.RidgeRiver;
            if (tileId == "311A" || tileId == "207A") return Chapter3TileRole.RazorSpire;
            if (tileId == "402A" || tileId == "302A") return Chapter3TileRole.SteepCrags;
            if (tileId == "201A") return Chapter3TileRole.WindSweptRock;
            if (tileId == "305B") return Chapter3TileRole.RuinedBridges;
            if (tileId == "227A" || tileId == "304A") return Chapter3TileRole.StatueRidge;
            if (tileId == "215A" || tileId == "306A") return Chapter3TileRole.SulphurRocks;
            if (tileId == "214B" || tileId == "206A") return Chapter3TileRole.ShelterMouth;
            if (tileId == "213B" || tileId == "208A") return Chapter3TileRole.GoblinCrack;
            if (tileId == "403A" || tileId == "103A") return Chapter3TileRole.ExtraHighPass;
            if (tileId == "400B") return Chapter3TileRole.ExtraCastleRuins;
            if (tileId == "226A" || tileId == "307A") return Chapter3TileRole.ExtraGarrison;
            if (tileId == "103B" || tileId == "301A") return Chapter3TileRole.ExtraTowerRuins;
            if (tileId == "308A") return Chapter3TileRole.ExtraMountainLake;
            return Chapter3TileRole.ExtraHighPass;
        }

        public static System.Collections.Generic.List<Chapter3TilePlan> AssignSectionRolesByTiles(string[] sectionTileIds, int[] bfsDistancesFromStart)
        {
            int count = sectionTileIds != null ? sectionTileIds.Length : 0;
            System.Collections.Generic.List<Chapter3TilePlan> plan = new System.Collections.Generic.List<Chapter3TilePlan>(count);
            bool[] usedRoles = new bool[16];
            int shelterIdx = -1;
            int crackIdx = -1;

            for (int i = 0; i < count; i++)
            {
                string tid = sectionTileIds[i] ?? string.Empty;
                Chapter3TileRole role = GetRoleForTileId(tid);
                if (i == 0)
                {
                    role = Chapter3TileRole.Start;
                }
                else if (usedRoles[(int)role])
                {
                    role = FindNextUnusedRole(usedRoles);
                }
                usedRoles[(int)role] = true;

                Chapter3TilePlan slot = new Chapter3TilePlan();
                slot.Index = i;
                slot.TileId = tid;
                slot.Role = role;
                PopulateSlotByRole(slot);
                plan.Add(slot);

                if (role == Chapter3TileRole.ShelterMouth) shelterIdx = i;
                if (role == Chapter3TileRole.GoblinCrack) crackIdx = i;
            }

            if (count >= 2 && shelterIdx < 0)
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
                plan[farthest].Role = Chapter3TileRole.ShelterMouth;
                PopulateSlotByRole(plan[farthest]);
                shelterIdx = farthest;
            }
            if (count >= 3 && crackIdx < 0)
            {
                int second = -1;
                for (int i = count - 1; i >= 1; i--)
                {
                    if (i != shelterIdx)
                    {
                        second = i;
                        break;
                    }
                }
                if (second > 0)
                {
                    plan[second].Role = Chapter3TileRole.GoblinCrack;
                    PopulateSlotByRole(plan[second]);
                }
            }

            return plan;
        }

        private static Chapter3TileRole FindNextUnusedRole(bool[] usedRoles)
        {
            for (int r = 1; r < usedRoles.Length; r++)
            {
                if (!usedRoles[r])
                {
                    return (Chapter3TileRole)r;
                }
            }
            return Chapter3TileRole.ExtraHighPass;
        }

        private static void PopulateSlotByRole(Chapter3TilePlan slot)
        {
            slot.PrimaryTokenId = 0;
            slot.SecondaryTokenId = 0;
            slot.TerrainTokenId = 0;
            slot.DarknessTokenId = 0;

            switch (slot.Role)
            {
                case Chapter3TileRole.Start:
                    slot.PrimaryTokenId = TokenPassCairn;
                    slot.FlavorKey = "CH3_TILE_DESC_START";
                    break;
                case Chapter3TileRole.StoneBridge:
                    slot.PrimaryTokenId = TokenStoneBridgeCrossing;
                    slot.TerrainTokenId = TokenTerrainFog;
                    slot.FlavorKey = "CH3_TILE_DESC_STONE_BRIDGE";
                    break;
                case Chapter3TileRole.RidgeRiver:
                    slot.PrimaryTokenId = TokenRidgeRiverFord;
                    slot.TerrainTokenId = TokenTerrainRocks;
                    slot.FlavorKey = "CH3_TILE_DESC_RIDGE_RIVER";
                    break;
                case Chapter3TileRole.RazorSpire:
                    slot.PrimaryTokenId = TokenRazorSpireLookout;
                    slot.SecondaryTokenId = TokenDwarfRelic;
                    slot.TerrainTokenId = TokenTerrainFog;
                    slot.FlavorKey = "CH3_TILE_DESC_RAZOR_SPIRE";
                    break;
                case Chapter3TileRole.SteepCrags:
                    slot.PrimaryTokenId = TokenSteepCragsClimb;
                    slot.TerrainTokenId = TokenTerrainWeb;
                    slot.FlavorKey = "CH3_TILE_DESC_STEEP_CRAGS";
                    break;
                case Chapter3TileRole.WindSweptRock:
                    slot.PrimaryTokenId = TokenWindSweptGiants;
                    slot.TerrainTokenId = TokenTerrainRocks;
                    slot.FlavorKey = "CH3_TILE_DESC_WINDSWEPT";
                    break;
                case Chapter3TileRole.RuinedBridges:
                    slot.PrimaryTokenId = TokenRuinedSpan;
                    slot.TerrainTokenId = TokenTerrainLog;
                    slot.FlavorKey = "CH3_TILE_DESC_RUINED_BRIDGES";
                    break;
                case Chapter3TileRole.StatueRidge:
                    slot.PrimaryTokenId = TokenStatueWatchers;
                    slot.DarknessTokenId = TokenDarknessStatues;
                    slot.FlavorKey = "CH3_TILE_DESC_STATUE_RIDGE";
                    break;
                case Chapter3TileRole.SulphurRocks:
                    slot.PrimaryTokenId = TokenSulphurCrevice;
                    slot.TerrainTokenId = TokenTerrainPit;
                    slot.FlavorKey = "CH3_TILE_DESC_SULPHUR_ROCKS";
                    break;
                case Chapter3TileRole.ShelterMouth:
                    slot.PrimaryTokenId = TokenShelterCamp;
                    slot.SecondaryTokenId = TokenPonyBaggage;
                    slot.TerrainTokenId = TokenTerrainShelterFire;
                    slot.FlavorKey = "CH3_TILE_DESC_SHELTER_MOUTH";
                    break;
                case Chapter3TileRole.GoblinCrack:
                    slot.PrimaryTokenId = TokenGoblinCrackSeal;
                    slot.TerrainTokenId = TokenTerrainCrackFire;
                    slot.DarknessTokenId = TokenDarknessCrack;
                    slot.FlavorKey = "CH3_TILE_DESC_GOBLIN_CRACK";
                    break;
                case Chapter3TileRole.ExtraHighPass:
                    slot.PrimaryTokenId = TokenExtraPassScouts;
                    slot.SecondaryTokenId = TokenExtraPassRuins;
                    slot.TerrainTokenId = TokenTerrainBushes;
                    slot.FlavorKey = "CH3_TILE_DESC_EXTRA_HIGH_PASS";
                    break;
                case Chapter3TileRole.ExtraCastleRuins:
                    slot.PrimaryTokenId = TokenExtraCastleBanner;
                    slot.SecondaryTokenId = TokenExtraCastleUruks;
                    slot.FlavorKey = "CH3_TILE_DESC_EXTRA_CASTLE";
                    break;
                case Chapter3TileRole.ExtraGarrison:
                    slot.PrimaryTokenId = TokenExtraGarrisonCache;
                    slot.SecondaryTokenId = TokenExtraGarrisonWargs;
                    slot.FlavorKey = "CH3_TILE_DESC_EXTRA_GARRISON";
                    break;
                case Chapter3TileRole.ExtraTowerRuins:
                    slot.PrimaryTokenId = TokenExtraTowerSignal;
                    slot.SecondaryTokenId = TokenExtraTowerTaskmaster;
                    slot.FlavorKey = "CH3_TILE_DESC_EXTRA_TOWER";
                    break;
                case Chapter3TileRole.ExtraMountainLake:
                    slot.PrimaryTokenId = TokenExtraLakeMist;
                    slot.SecondaryTokenId = TokenExtraLakeTroll;
                    slot.FlavorKey = "CH3_TILE_DESC_EXTRA_LAKE";
                    break;
            }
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
                EnemyNamelessThing,
                EnemyCaveTroll,
                EnemyFellBeast,
                EnemyWargRider,
                EnemyUrukWarrior
            };
        }

        public static Chapter3EnemySpawnSpec[] GetCollapseSpawns(int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            System.Collections.Generic.List<Chapter3EnemySpawnSpec> list = new System.Collections.Generic.List<Chapter3EnemySpawnSpec>(2);
            list.Add(MakeSpec(EnemyPitGoblin, EnemyGoblinScout, p >= 5 ? 3 : 2, p >= 6, "CH3_SPAWN_COLLAPSE_GOBLINS"));
            if (p >= 4)
            {
                list.Add(MakeSpec(EnemyCaveTroll, EnemyHillTroll, 1, p >= 7, "CH3_SPAWN_CAVE_TROLL"));
            }
            return list.ToArray();
        }

        public static Chapter3EnemySpawnSpec[] GetAmbushClimaxSpawns(int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            int extraHp = p >= 5 ? 2 : (p >= 4 ? 1 : 0);
            System.Collections.Generic.List<Chapter3EnemySpawnSpec> list = new System.Collections.Generic.List<Chapter3EnemySpawnSpec>(4);

            Chapter3EnemySpawnSpec foreman = MakeSpec(EnemyOrcTaskmaster, EnemyOrcMarauder, 1, p >= 4, "CH3_SPAWN_AMBUSH_FOREMAN");
            foreman.NamedKey = "CH3_ENEMY_GOBLIN_FOREMAN";
            foreman.ExtraHealthPerPlayer = extraHp;
            list.Add(foreman);

            list.Add(MakeSpec(EnemyPitGoblin, EnemyGoblinScout, p >= 6 ? 3 : 2, false, "CH3_SPAWN_AMBUSH_GOBLINS"));
            if (p >= 4)
            {
                list.Add(MakeSpec(EnemyUrukWarrior, EnemyOrcMarauder, p >= 6 ? 2 : 1, false, "CH3_SPAWN_URUKS"));
            }
            return list.ToArray();
        }

        public static Chapter3EnemySpawnSpec[] GetMilestoneSpawns(int milestoneIndex, int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            if (milestoneIndex == 1)
            {
                return new Chapter3EnemySpawnSpec[]
                {
                    MakeSpec(EnemyWargRider, EnemyHungryWarg, p >= 6 ? 3 : (p >= 4 ? 2 : 1), p >= 7, "CH3_THREAT_M1_SPAWN")
                };
            }
            return new Chapter3EnemySpawnSpec[]
            {
                MakeSpec(EnemyNamelessThing, EnemyCaveTroll, 1, p >= 6, "CH3_THREAT_M2_SPAWN")
            };
        }

        public static Chapter3Resolution OnForemanDefeatedInCombat(string namedKey, Chapter3State state)
        {
            Chapter3Resolution res = new Chapter3Resolution();
            if (state == null || namedKey != "CH3_ENEMY_GOBLIN_FOREMAN" || state.IsClimaxResolved())
            {
                return res;
            }
            state.ForemanDefeated = true;
            state.Act = 3;
            res.Passed = true;
            res.LoreDelta = 2;
            res.SealCrack = true;
            res.GrantTitleId = TitleGaleRockId;
            res.EndChapterVictory = true;
            res.MessageKey = "CH3_FOREMAN_DEFEATED_COMBAT";
            return res;
        }

        public static Chapter3Resolution ResolveEncounter(int tokenId, int choiceIndex, int successes, Chapter3State state, int playerCount)
        {
            int p = ClampPlayerCount(playerCount);
            Chapter3Resolution res = new Chapter3Resolution();
            bool passed = successes >= 2;

            switch (tokenId)
            {
                case TokenPassCairn:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        res.InspirationDelta = 1;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH3_CAIRN_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH3_CAIRN_FAIL";
                    }
                    break;

                case TokenStoneBridgeCrossing:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.ClueDelta = 1;
                        state.CluesFound++;
                        CheckAct2Transition(state, res);
                        res.MessageKey = "CH3_STONE_BRIDGE_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcMarauder, EnemyGoblinScout, p >= 5 ? 3 : 2, false, "CH3_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH3_STONE_BRIDGE_FAIL";
                    }
                    break;

                case TokenRidgeRiverFord:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_RIDGE_RIVER_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcHunter, EnemyOrcMarauder, p >= 5 ? 2 : 1, false, "CH3_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH3_RIDGE_RIVER_FAIL";
                    }
                    break;

                case TokenRazorSpireLookout:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.LoreDelta = 1;
                        res.ClueDelta = 1;
                        state.CluesFound++;
                        CheckAct2Transition(state, res);
                        res.MessageKey = "CH3_RAZOR_SPIRE_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyFellBeast, EnemyHungryWarg, 1, p >= 6, "CH3_SPAWN_FELL_BEAST")
                        };
                        res.MessageKey = "CH3_RAZOR_SPIRE_FAIL";
                    }
                    break;

                case TokenDwarfRelic:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        state.RelicAwarded = true;
                        res.LoreDelta = 1;
                        res.GrantLegendarium = true;
                        res.MessageKey = "CH3_DWARF_RELIC_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH3_DWARF_RELIC_FAIL";
                    }
                    break;

                case TokenSteepCragsClimb:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 1;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH3_STEEP_CRAGS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyGiantSpider, EnemyHungryWarg, p >= 5 ? 2 : 1, false, "CH3_SPAWN_SPIDER")
                        };
                        res.MessageKey = "CH3_STEEP_CRAGS_FAIL";
                    }
                    break;

                case TokenWindSweptGiants:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (choiceIndex == 1)
                    {
                        if (passed)
                        {
                            res.LoreDelta = 1;
                            res.GrantTitleId = TitleStoneTalkerId;
                            res.ClueDelta = 1;
                            state.CluesFound++;
                            CheckAct2Transition(state, res);
                            res.MessageKey = "CH3_GIANTS_PASS_B";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownDamage = 1;
                            res.TriggerCollapse = !state.CollapseTriggered;
                            res.Spawns = new Chapter3EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyHillTroll, EnemyOrcMarauder, 1, p >= 5, "CH3_SPAWN_HILL_TROLL")
                            };
                            res.MessageKey = "CH3_GIANTS_FAIL_B";
                        }
                    }
                    else
                    {
                        if (passed)
                        {
                            res.LoreDelta = 1;
                            res.GrantTitleId = TitleStoneTalkerId;
                            res.ThreatDelta = -2;
                            res.MessageKey = "CH3_GIANTS_PASS_A";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownFear = 1;
                            res.TriggerCollapse = !state.CollapseTriggered;
                            res.MessageKey = "CH3_GIANTS_FAIL_A";
                        }
                    }
                    break;

                case TokenRuinedSpan:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_RUINED_SPAN_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownDamage = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyWargRider, EnemyHungryWarg, p >= 5 ? 2 : 1, false, "CH3_THREAT_M1_SPAWN")
                        };
                        res.MessageKey = "CH3_RUINED_SPAN_FAIL";
                    }
                    break;

                case TokenStatueWatchers:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (choiceIndex == 1)
                    {
                        if (passed)
                        {
                            res.LoreDelta = 2;
                            res.InspirationDelta = 1;
                            res.MessageKey = "CH3_STATUES_PASS_B";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownFear = 2;
                            res.Spawns = new Chapter3EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyWight, EnemyOrcMarauder, p >= 5 ? 2 : 1, p >= 6, "CH3_SPAWN_WIGHT")
                            };
                            res.MessageKey = "CH3_STATUES_FAIL_B";
                        }
                    }
                    else
                    {
                        if (passed)
                        {
                            res.LoreDelta = 2;
                            res.ThreatDelta = -1;
                            res.ClueDelta = 1;
                            state.CluesFound++;
                            CheckAct2Transition(state, res);
                            res.MessageKey = "CH3_STATUES_PASS_A";
                        }
                        else
                        {
                            res.ThreatDelta = 2;
                            res.FacedownFear = 1;
                            res.Spawns = new Chapter3EnemySpawnSpec[]
                            {
                                MakeSpec(EnemyWight, EnemyOrcMarauder, 1, false, "CH3_SPAWN_WIGHT")
                            };
                            res.MessageKey = "CH3_STATUES_FAIL_A";
                        }
                    }
                    break;

                case TokenSulphurCrevice:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    if (passed)
                    {
                        res.LoreDelta = 1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_SULPHUR_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyShadowman, EnemyWight, p >= 5 ? 2 : 1, false, "CH3_SPAWN_SHADOWMAN")
                        };
                        res.MessageKey = "CH3_SULPHUR_FAIL";
                    }
                    break;

                case TokenPonyBaggage:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = passed;
                    if (passed)
                    {
                        state.MarkCoreTokenDone(tokenId);
                        state.SuppliesSaved = true;
                        res.LoreDelta = 1;
                        res.ThreatDelta = -2;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_PONY_BAGGAGE_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.MessageKey = "CH3_PONY_BAGGAGE_FAIL";
                    }
                    break;

                case TokenShelterCamp:
                    res.Passed = true;
                    res.RemoveToken = true;
                    state.MarkCoreTokenDone(tokenId);
                    res.InspirationDelta = 1;
                    if (state.Act < 2)
                    {
                        state.Act = 2;
                        res.AdvanceToAct2 = true;
                    }
                    res.MessageKey = "CH3_SHELTER_CAMP_PASS";
                    break;

                case TokenGoblinCrackSeal:
                    return ResolveGoblinCrack(choiceIndex, successes, state, p);

                // Extras 3-7 jogadores: ZERO Lore em todos.
                case TokenExtraPassScouts:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_EXTRA_SCOUTS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyGoblinScout, EnemyGoblinScout, p >= 5 ? 3 : 2, false, "CH3_SPAWN_GOBLINS")
                        };
                        res.MessageKey = "CH3_EXTRA_SCOUTS_FAIL";
                    }
                    break;

                case TokenExtraPassRuins:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 2;
                        res.MessageKey = "CH3_EXTRA_PASS_RUINS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyFellBeast, EnemyHungryWarg, 1, false, "CH3_SPAWN_FELL_BEAST")
                        };
                        res.MessageKey = "CH3_EXTRA_PASS_RUINS_FAIL";
                    }
                    break;

                case TokenExtraCastleBanner:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_EXTRA_CASTLE_BANNER_PASS";
                    }
                    else
                    {
                        res.FacedownFear = 1;
                        res.MessageKey = "CH3_EXTRA_CASTLE_BANNER_FAIL";
                    }
                    break;

                case TokenExtraCastleUruks:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH3_EXTRA_CASTLE_URUKS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyUrukWarrior, EnemyOrcMarauder, p >= 6 ? 2 : 1, p >= 7, "CH3_SPAWN_URUKS")
                        };
                        res.MessageKey = "CH3_EXTRA_CASTLE_URUKS_FAIL";
                    }
                    break;

                case TokenExtraGarrisonCache:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 2;
                        res.MessageKey = "CH3_EXTRA_GARRISON_CACHE_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyRuffian, EnemyGoblinScout, p >= 5 ? 2 : 1, false, "CH3_SPAWN_RUFFIANS")
                        };
                        res.MessageKey = "CH3_EXTRA_GARRISON_CACHE_FAIL";
                    }
                    break;

                case TokenExtraGarrisonWargs:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH3_EXTRA_GARRISON_WARGS_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyHungryWarg, EnemyHungryWarg, p >= 6 ? 3 : 2, false, "CH3_SPAWN_WARGS")
                        };
                        res.MessageKey = "CH3_EXTRA_GARRISON_WARGS_FAIL";
                    }
                    break;

                case TokenExtraTowerSignal:
                    passed = successes >= 1;
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -1;
                        res.InspirationDelta = 1;
                        res.MessageKey = "CH3_EXTRA_TOWER_SIGNAL_PASS";
                    }
                    else
                    {
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyShadowman, EnemyWight, 1, false, "CH3_SPAWN_SHADOWMAN")
                        };
                        res.MessageKey = "CH3_EXTRA_TOWER_SIGNAL_FAIL";
                    }
                    break;

                case TokenExtraTowerTaskmaster:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH3_EXTRA_TOWER_TASK_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyOrcTaskmaster, EnemyOrcMarauder, 1, false, "CH3_SPAWN_ORCS")
                        };
                        res.MessageKey = "CH3_EXTRA_TOWER_TASK_FAIL";
                    }
                    break;

                case TokenExtraLakeMist:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.InspirationDelta = 1;
                        res.ThreatDelta = -1;
                        res.MessageKey = "CH3_EXTRA_LAKE_MIST_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.FacedownFear = 1;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyNamelessThing, EnemyCaveTroll, 1, false, "CH3_THREAT_M2_SPAWN")
                        };
                        res.MessageKey = "CH3_EXTRA_LAKE_MIST_FAIL";
                    }
                    break;

                case TokenExtraLakeTroll:
                    res.Passed = passed;
                    res.RemoveToken = true;
                    state.MarkExtraTokenDone(tokenId);
                    if (passed)
                    {
                        res.ThreatDelta = -2;
                        res.MessageKey = "CH3_EXTRA_LAKE_TROLL_PASS";
                    }
                    else
                    {
                        res.ThreatDelta = 2;
                        res.Spawns = new Chapter3EnemySpawnSpec[]
                        {
                            MakeSpec(EnemyCaveTroll, EnemyHillTroll, 1, p >= 7, "CH3_SPAWN_CAVE_TROLL")
                        };
                        res.MessageKey = "CH3_EXTRA_LAKE_TROLL_FAIL";
                    }
                    break;
            }

            return res;
        }

        private static void CheckAct2Transition(Chapter3State state, Chapter3Resolution res)
        {
            if (state.CluesFound >= CluesRequiredForAct2 && state.Act < 2)
            {
                state.Act = 2;
                res.AdvanceToAct2 = true;
            }
        }

        private static Chapter3Resolution ResolveGoblinCrack(int choiceIndex, int successes, Chapter3State state, int playerCount)
        {
            Chapter3Resolution res = new Chapter3Resolution();
            if (state.IsClimaxResolved())
            {
                res.Passed = true;
                res.RemoveToken = true;
                res.MessageKey = "CH3_BARRICADE_COMPLETE";
                return res;
            }

            if (!state.AmbushAlerted)
            {
                state.Act = 3;
                state.AmbushAlerted = true;
                res.Passed = choiceIndex == 0 ? (successes >= 2) : true;
                res.AdvanceToAct3 = true;
                res.SpawnAmbush = true;
                res.Spawns = GetAmbushClimaxSpawns(playerCount);
                if (choiceIndex == 0 && successes >= 2)
                {
                    res.InspirationDelta = 1;
                    res.ThreatDelta = -1;
                    res.MessageKey = "CH3_CRACK_AMBUSH_BRACE";
                }
                else
                {
                    res.ThreatDelta = 2;
                    res.MessageKey = "CH3_CRACK_AMBUSH_START";
                }
                return res;
            }

            int clampedGain = successes < 0 ? 0 : successes;
            res.BarricadeDelta = clampedGain;
            state.BarricadeProgress += clampedGain;
            int target = GetBarricadeTarget(playerCount);

            if (state.BarricadeProgress >= target)
            {
                state.CrackSealed = true;
                state.Act = 3;
                state.MarkCoreTokenDone(TokenGoblinCrackSeal);
                res.Passed = true;
                res.RemoveToken = true;
                res.SealCrack = true;
                res.LoreDelta = 2;
                res.GrantTitleId = TitleGaleRockId;
                res.EndChapterVictory = true;
                res.MessageKey = "CH3_BARRICADE_COMPLETE";
            }
            else if (clampedGain > 0)
            {
                res.Passed = true;
                res.ThreatDelta = -1;
                res.MessageKey = "CH3_BARRICADE_PROGRESS_PASS";
            }
            else
            {
                res.Passed = false;
                res.ThreatDelta = 2;
                res.FacedownDamage = 1;
                res.MessageKey = "CH3_BARRICADE_PROGRESS_FAIL";
            }
            return res;
        }

        private static Chapter3EnemySpawnSpec MakeSpec(int enemyId, int fallbackId, int count, bool elite, string announcementKey)
        {
            Chapter3EnemySpawnSpec spec = new Chapter3EnemySpawnSpec();
            spec.EnemyId = enemyId;
            spec.FallbackEnemyId = fallbackId;
            spec.UnitCount = count < 1 ? 1 : count;
            spec.MakeElite = elite;
            spec.AnnouncementKey = announcementKey;
            return spec;
        }

        public static string GetObjectiveKey(Chapter3State state)
        {
            if (state == null)
            {
                return "CH3_OBJ_ACT1_SEARCH";
            }
            if (state.AmbushAlerted)
            {
                return "CH3_OBJ_ACT3_SEAL";
            }
            if (state.Act >= 2)
            {
                return "CH3_OBJ_ACT2_SHELTER";
            }
            return "CH3_OBJ_ACT1_SEARCH";
        }

        public static string GetRoundEventKey(int round, Chapter3State state)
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
                    return "CH3_ROUND_DISTANT_THUNDER";
                }
                if (round == 4)
                {
                    state.LastRoundEventShown = round;
                    return "CH3_ROUND_STONES_FALLING";
                }
            }
            else if (state.Act == 2)
            {
                if (state.LastRoundEventShown < 100)
                {
                    state.LastRoundEventShown = 100;
                    return "CH3_ROUND_NIGHT_SHELTER";
                }
            }
            else if (state.Act >= 3 && state.LastRoundEventShown < 200)
            {
                state.LastRoundEventShown = 200;
                return "CH3_ROUND_DRUMS_BELOW";
            }
            return string.Empty;
        }
    }
}
