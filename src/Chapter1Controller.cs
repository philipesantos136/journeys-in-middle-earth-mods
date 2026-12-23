using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FFG.Common;
using FFG.JIME;
using FFG.JIME.Battleboard;
using FFG.JIME.Builders;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JimeMods
{
    /// <summary>
    /// Controlador de runtime do Capitulo 1 (9901 - Uma Festa Inesperada).
    /// Segue o fluxo oficial do JiME: tiles reais de StandardTiles encaixados por arestas,
    /// tile inicial explorado com destaque de herois, tiles adjacentes revelados em sepia com
    /// tile.ExploreNode nativo, e transicao hibrida segura para o interior de Bolsao.
    /// </summary>
    internal static class Chapter1Controller
    {
        public static readonly Chapter1State State = new Chapter1State();

        private static readonly List<Section> ExteriorSections = new List<Section>(11);
        private static readonly List<ExteriorTilePlan> CurrentPlan = new List<ExteriorTilePlan>(11);
        private static readonly List<GameNode> InteriorNodes = new List<GameNode>(20);
        private static readonly HashSet<int> RevealedTokenIds = new HashSet<int>();
        private static bool BattleboardInitialized;
        private static bool PendingChapter1Load;
        private static bool SceneHooksRegistered;
        private static bool LoadingBattleboardLazy;
        private static int ChallengeValue;
        private static bool AwaitingChallengeCallback;

        private static CampaignModel CachedCampaign;
        private static AdventureModel CachedCh1Adventure;
        private static AdventureModel CachedCh2Adventure;
        private static readonly FieldInfo AllCampaignsField = typeof(UserCollectionManager).GetField("s_allCampaigns", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo OwnedCampaignsField = typeof(UserCollectionManager).GetField("s_ownedCampaigns", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo AllStoryQuestsField = typeof(UserCollectionManager).GetField("s_allStoryQuests", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo OwnedStoryQuestsField = typeof(UserCollectionManager).GetField("s_ownedStoryQuests", BindingFlags.Static | BindingFlags.NonPublic);

        private static readonly FieldInfo ModelIdField = typeof(ModelBase<int>).GetField("_id", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ThreatLimitField = typeof(AdventureModel).GetField("ThreatLimit", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MapBuilderMapField = typeof(MapBuilder).GetField("_map", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo TileBoundsDirtyField = typeof(Tile).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SectionBoundsDirtyField = typeof(Section).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo CachedAssetSpriteField = typeof(RuntimeAsset<Sprite>).GetField("_cachedAsset", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo CachedAssetTexField = typeof(RuntimeAsset<Texture>).GetField("_cachedAsset", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MessagePopupButtonControllerField = typeof(MessagePopup).GetField("_buttonController", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ButtonControllerSumField = typeof(MessageButtonController).GetField("_sum", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void RegisterSceneHooks()
        {
            if (SceneHooksRegistered)
            {
                return;
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneHooksRegistered = true;
        }

        public static void UnregisterSceneHooks()
        {
            if (!SceneHooksRegistered)
            {
                return;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneHooksRegistered = false;
        }

        public static void SetPendingChapter1Load(bool isChapter1)
        {
            PendingChapter1Load = isChapter1 && ModPreferences.IsEnabled(Feature.CustomCampaign);
        }

        public static bool IsChapter1LoadingOrActive()
        {
            if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return false;
            }
            if (IsChapter1Active() || PendingChapter1Load)
            {
                return true;
            }
            return LevelLoader.IsLoading &&
                   GameData.Game != null &&
                   GameData.Game.SerializedGame != null &&
                   GameData.Game.SerializedGame.CurrentAdventureId == Chapter1Rules.AdventureId;
        }

        public static void HideBattleboardSceneImmediate()
        {
            SetSceneObjectsActive("BattleBoard_Town", false);
            if (SingletonBehaviour<GameController>.IsInitialized &&
                SingletonBehaviour<GameController>.Instance != null &&
                SingletonBehaviour<GameController>.Instance.CameraBattleboard != null)
            {
                SingletonBehaviour<GameController>.Instance.CameraBattleboard.gameObject.SetActive(false);
            }
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
        {
            try
            {
                bool isCh1 = IsChapter1LoadingOrActive();
                bool isBbView = SingletonBehaviour<GameController>.IsInitialized &&
                                SingletonBehaviour<GameController>.Instance != null &&
                                SingletonBehaviour<GameController>.Instance.CurrentAdventure != null &&
                                SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;

                if (!Chapter1Rules.ShouldHideBattleboardOnSceneLoad(isCh1, LevelLoader.IsLoading, State.EnteredBagEnd, isBbView))
                {
                    return;
                }

                if (scene.name.Equals("BattleBoard_Town", StringComparison.OrdinalIgnoreCase))
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        if (roots[i] != null)
                        {
                            roots[i].SetActive(false);
                        }
                    }
                    if (SingletonBehaviour<GameController>.IsInitialized &&
                        SingletonBehaviour<GameController>.Instance != null &&
                        SingletonBehaviour<GameController>.Instance.CameraBattleboard != null)
                    {
                        SingletonBehaviour<GameController>.Instance.CameraBattleboard.gameObject.SetActive(false);
                    }
                }
                else if (scene.name.Equals("Game", StringComparison.OrdinalIgnoreCase))
                {
                    HideBattleboardSceneImmediate();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[JimeMods.Ch1] Erro em OnSceneLoaded: " + ex.Message);
            }
        }

        public static bool IsChapter1Active()
        {
            if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return false;
            }
            GameController gc = SingletonBehaviour<GameController>.Instance;
            return gc != null && gc.CurrentAdventure != null && gc.CurrentAdventure.Model != null && gc.CurrentAdventure.Model.Id == Chapter1Rules.AdventureId;
        }

        public static void EnsureCampaignInjected(JIME_Database database)
        {
            if (database == null)
            {
                return;
            }

            Chapter1Localization.RegisterAll();
            Chapter2Localization.RegisterAll();

            CampaignModel existing = FindCampaign(database, Chapter1Rules.CampaignId);
            if (existing != null && existing.Adventures != null && existing.Adventures.Length > 0 && existing.Adventures[0] != null)
            {
                AdventureModel existingAdv = existing.Adventures[0];
                if (existingAdv.Id == Chapter1Rules.AdventureId)
                {
                    existingAdv.NameKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_NAME";
                    existingAdv.LocationKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_LOC";
                    existingAdv.RestStoryKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_REST";
                    existingAdv.ThreatLimitScaledPerPlayer = false;
                    existingAdv.BoardSettings = CreateBagEndBoardSettings();
                    if (ThreatLimitField != null)
                    {
                        ThreatLimitField.SetValue(existingAdv, Chapter1Rules.GetThreatLimit(2));
                    }
                    AdventureModel ch2Existing = EnsureChapter2Adventure(database, existing);
                    CachedCampaign = existing;
                    CachedCh1Adventure = existingAdv;
                    CachedCh2Adventure = ch2Existing;
                    EnsureCustomAdventuresRegisteredInCollection();
                    return;
                }
            }

            // Fallback limpo caso Assembly-CSharp.dll seja original da Steam (sem campanha 99).
            try
            {
                CampaignModel campaign = ScriptableObject.CreateInstance<CampaignModel>();
                campaign.name = "99_An_Unexpected_Journey";
                campaign.TitleKey = "CAMPAIGN_UNEXPECTED_JOURNEY_TITLE";
                campaign.DescriptionKey = "CAMPAIGN_UNEXPECTED_JOURNEY_DESC";
                campaign.ContentsKey = "CAMPAIGN_UNEXPECTED_JOURNEY_CONTENTS";
                campaign.AssetBundleCode = "Main";
                campaign.HasTutorial = false;

                if (database.Campaigns != null && database.Campaigns.Length > 0 && database.Campaigns[0] != null)
                {
                    CampaignModel template = database.Campaigns[0];
                    campaign.LastStands = template.LastStands;
                    campaign.CutsceneVictory = template.CutsceneVictory;
                    campaign.CutsceneDefeat = template.CutsceneDefeat;
                    campaign.CutsceneExtras = template.CutsceneExtras;

                    CutsceneModel prologue = ScriptableObject.CreateInstance<CutsceneModel>();
                    prologue.TextKey = "CAMPAIGN_UNEXPECTED_JOURNEY_PROLOGUE_TEXT";
                    prologue.MusicClip = template.CutscenePrologue != null ? template.CutscenePrologue.MusicClip : null;
                    prologue.NarrationClip = "UnexpectedJourney_Prologue";
                    if (ModelIdField != null)
                    {
                        ModelIdField.SetValue(prologue, Chapter1Rules.PrologueCutsceneId);
                    }

                    Sprite cover = TryLoadCoverSprite("Radagast_Assets/custom_campaign_cover.png");
                    if (cover != null && CachedAssetSpriteField != null && CachedAssetTexField != null)
                    {
                        RuntimeSprite imgAsset = new RuntimeSprite { Path = "custom_campaign_cover" };
                        CachedAssetSpriteField.SetValue(imgAsset, cover);
                        campaign.Image = imgAsset;
                        campaign.ThumbnailImage = imgAsset;

                        RuntimeTexture texAsset = new RuntimeTexture { Path = "custom_campaign_prologue_texture" };
                        CachedAssetTexField.SetValue(texAsset, cover.texture);
                        prologue.Texture = texAsset;
                    }
                    else
                    {
                        campaign.Image = template.Image;
                        campaign.ThumbnailImage = template.ThumbnailImage;
                        prologue.Texture = template.CutscenePrologue != null ? template.CutscenePrologue.Texture : null;
                    }
                    campaign.CutscenePrologue = prologue;
                }
                else
                {
                    campaign.LastStands = new LastStandModel[0];
                    campaign.CutsceneExtras = new CutsceneModel[0];
                }

                if (ModelIdField != null)
                {
                    ModelIdField.SetValue(campaign, Chapter1Rules.CampaignId);
                }

                AdventureModel adv = ScriptableObject.CreateInstance<AdventureModel>();
                adv.name = "9901_An_Unexpected_Journey_Chapter_1";
                if (ModelIdField != null)
                {
                    ModelIdField.SetValue(adv, Chapter1Rules.AdventureId);
                }
                adv.Type = AdventureTypes.Normal;
                adv.NameKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_NAME";
                adv.LocationKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_LOC";
                adv.RestStoryKey = "ADVENTURE_UNEXPECTED_JOURNEY_1_REST";
                adv.RestAreaType = RestAreaTypes.Forest;
                adv.ThreatLimitScaledPerPlayer = false;
                if (ThreatLimitField != null)
                {
                    ThreatLimitField.SetValue(adv, Chapter1Rules.GetThreatLimit(2));
                }
                adv.CanFail = true;
                adv.IsFinale = false;
                adv.IsPreGenerated = false;
                adv.StartingEnemyReserveList = new EnemyQuantity[0];
                adv.RequiredProducts = new ProductModel[0];

                AdventureModel normalRef = FindFirstAdventureWithPrefab(database, AdventureTypes.Normal) ?? FindFirstAdventureWithPrefab(database, AdventureTypes.Battleboard);
                if (normalRef != null)
                {
                    adv.Prefab = normalRef.Prefab;
                    adv.LocationArt = normalRef.LocationArt;
                    adv.EncounterTraitsFilter = normalRef.EncounterTraitsFilter;
                    adv.GlobalEnemyFilter = normalRef.GlobalEnemyFilter;
                }

                adv.BoardSettings = CreateBagEndBoardSettings();
                AdventureModel adv2 = CreateChapter2AdventureModel(database);
                campaign.Adventures = adv2 != null
                    ? new AdventureModel[] { adv, adv2 }
                    : new AdventureModel[] { adv };

                CampaignModel[] expanded = new CampaignModel[database.Campaigns.Length + 1];
                Array.Copy(database.Campaigns, expanded, database.Campaigns.Length);
                expanded[expanded.Length - 1] = campaign;
                database.Campaigns = expanded;

                CachedCampaign = campaign;
                CachedCh1Adventure = adv;
                CachedCh2Adventure = adv2;
                EnsureCustomAdventuresRegisteredInCollection();
                Debug.Log("[JimeMods.Ch1] Campanha 99 (9901 + 9902) injetada via Harmony.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[JimeMods.Ch1] Erro ao injetar campanha 99: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        private static AdventureModel EnsureChapter2Adventure(JIME_Database database, CampaignModel campaign)
        {
            if (campaign == null)
            {
                return null;
            }
            if (campaign.Adventures != null)
            {
                for (int i = 0; i < campaign.Adventures.Length; i++)
                {
                    AdventureModel a = campaign.Adventures[i];
                    if (a != null && a.Id == Chapter2Rules.AdventureId)
                    {
                        ConfigureChapter2AdventureModel(database, a);
                        return a;
                    }
                }
            }
            AdventureModel adv2 = CreateChapter2AdventureModel(database);
            if (adv2 == null)
            {
                return null;
            }
            int oldLen = campaign.Adventures != null ? campaign.Adventures.Length : 0;
            AdventureModel[] expanded = new AdventureModel[oldLen + 1];
            if (oldLen > 0)
            {
                Array.Copy(campaign.Adventures, expanded, oldLen);
            }
            expanded[oldLen] = adv2;
            campaign.Adventures = expanded;
            return adv2;
        }

        private static AdventureModel CreateChapter2AdventureModel(JIME_Database database)
        {
            AdventureModel adv2 = ScriptableObject.CreateInstance<AdventureModel>();
            adv2.name = "9902_An_Unexpected_Journey_Chapter_2";
            if (ModelIdField != null)
            {
                ModelIdField.SetValue(adv2, Chapter2Rules.AdventureId);
            }
            ConfigureChapter2AdventureModel(database, adv2);
            return adv2;
        }

        private static void ConfigureChapter2AdventureModel(JIME_Database database, AdventureModel adv2)
        {
            if (adv2 == null)
            {
                return;
            }
            adv2.Type = AdventureTypes.Normal;
            adv2.NameKey = "ADVENTURE_UNEXPECTED_JOURNEY_2_NAME";
            adv2.LocationKey = "ADVENTURE_UNEXPECTED_JOURNEY_2_LOC";
            adv2.RestStoryKey = "ADVENTURE_UNEXPECTED_JOURNEY_2_REST";
            adv2.RestAreaType = RestAreaTypes.Forest;
            adv2.ThreatLimitScaledPerPlayer = false;
            if (ThreatLimitField != null)
            {
                ThreatLimitField.SetValue(adv2, Chapter2Rules.GetThreatLimit(2));
            }
            adv2.CanFail = true;
            adv2.IsFinale = false;
            adv2.IsPreGenerated = false;
            adv2.DisableDarkness = false;
            adv2.StartingEnemyReserveList = new EnemyQuantity[0];
            adv2.RequiredProducts = new ProductModel[0];
            adv2.BoardSettings = new BattleboardSettings[0];

            AdventureModel normalRef = FindFirstAdventureWithPrefab(database, AdventureTypes.Normal);
            if (normalRef != null)
            {
                adv2.Prefab = normalRef.Prefab;
                adv2.LocationArt = normalRef.LocationArt;
                adv2.EncounterTraitsFilter = normalRef.EncounterTraitsFilter;
                adv2.GlobalEnemyFilter = normalRef.GlobalEnemyFilter;
            }
        }

        public static void EnsureCustomAdventuresRegisteredInCollection()
        {
            if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return;
            }
            RegisterUniqueInStaticList(AllCampaignsField, CachedCampaign);
            RegisterUniqueInStaticList(OwnedCampaignsField, CachedCampaign);
            RegisterUniqueInStaticList(AllStoryQuestsField, CachedCh1Adventure);
            RegisterUniqueInStaticList(OwnedStoryQuestsField, CachedCh1Adventure);
            RegisterUniqueInStaticList(AllStoryQuestsField, CachedCh2Adventure);
            RegisterUniqueInStaticList(OwnedStoryQuestsField, CachedCh2Adventure);
        }

        private static void RegisterUniqueInStaticList<T>(FieldInfo field, T item) where T : class
        {
            if (field == null || item == null)
            {
                return;
            }
            List<T> list = field.GetValue(null) as List<T>;
            if (list != null && !list.Contains(item))
            {
                list.Add(item);
            }
        }

        public static void ResetAndPersistState()
        {
            State.Reset();
            RevealedTokenIds.Clear();
            BattleboardInitialized = false;
            LoadingBattleboardLazy = false;
            SyncBagEndSectionIdFromPlan();
            SaveStateToGame();
        }

        private static void SyncBagEndSectionIdFromPlan()
        {
            State.BagEndSectionId = -1;
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Role == ExteriorTileRole.BagEndDoor)
                {
                    State.BagEndSectionId = i;
                    break;
                }
            }
        }

        private static void EnsurePlanLoaded(Map gameMap)
        {
            if (CurrentPlan.Count > 0 || gameMap == null || gameMap.SectionCount == 0)
            {
                return;
            }
            CalculateConnectedSpaces(gameMap);
            int[] bfsDistances = ComputeSectionBfsDistances(gameMap, 0);
            string[] sectionTileIds = ExtractSectionTileIds(gameMap);
            CurrentPlan.AddRange(Chapter1Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncBagEndSectionIdFromPlan();
            for (int i = 0; i < CurrentPlan.Count && i < gameMap.SectionCount; i++)
            {
                ExteriorTilePlan slot = CurrentPlan[i];
                Section sec = gameMap.GetSection(slot.Index);
                if (sec == null || sec.TileCount == 0 || State.IsSectionExplored(sec.Id))
                {
                    continue;
                }
                Tile tile = sec.Tiles[0];
                if (slot.TokenId > 0 && !IsExteriorTokenAlreadyDone(slot.TokenId) && FindNodeById(slot.TokenId) == null)
                {
                    CreatePlannedExteriorToken(gameMap, tile, slot.TokenId, slot.Role == ExteriorTileRole.Start ? 1 : 0);
                }
                if (slot.SecondaryTokenId > 0 && !IsExteriorTokenAlreadyDone(slot.SecondaryTokenId) && FindNodeById(slot.SecondaryTokenId) == null)
                {
                    CreatePlannedExteriorToken(gameMap, tile, slot.SecondaryTokenId, slot.Role == ExteriorTileRole.Start ? 2 : 1);
                }
            }
            Debug.LogWarning("[JimeMods.Ch1] CurrentPlan reconstruido defensivamente para " + CurrentPlan.Count + " secoes.");
        }

        public static void LoadStateFromSave()
        {
            if (GameData.Game != null && GameData.Game.SerializedGame != null)
            {
                State.LoadFromRules(GameData.Game.SerializedGame.CurrentAdventureRules);
            }
            else
            {
                State.Reset();
            }
        }

        public static void SaveStateToGame()
        {
            if (GameData.Game != null && GameData.Game.SerializedGame != null)
            {
                State.SaveToRules(GameData.Game.SerializedGame.CurrentAdventureRules);
            }
        }

        public static void BuildExteriorMap(MapBuilder builder, int seed, TileBucket customTiles)
        {
            Chapter1Localization.RegisterAll();
            int targetCount = Chapter1Rules.CalculateExteriorTileCount(GetPlayerCount());
            ExteriorSections.Clear();
            CurrentPlan.Clear();
            InteriorNodes.Clear();
            RevealedTokenIds.Clear();
            BattleboardInitialized = false;

            // Correcao do tile branco: o prefab oficial clonado inclui CustomTiles com textura nao carregada.
            DeactivateTileBucket(customTiles);

            GameObject mapGo = new GameObject("Map", typeof(Map));
            mapGo.transform.position = builder != null ? builder.transform.position : Vector3.zero;
            mapGo.tag = "GameMap";
            Map map = mapGo.GetComponent<Map>();
            map.Sections = new List<Section>(targetCount);
            SingletonBehaviour<GameController>.Instance.GameMap = map;
            if (builder != null && MapBuilderMapField != null)
            {
                MapBuilderMapField.SetValue(builder, map);
            }

            TileBucket bucket = GetStandardTilesBucket();
            if (bucket == null)
            {
                Debug.LogError("[JimeMods.Ch1] StandardTiles nao encontrado na cena.");
                return;
            }
            bucket.Reset();

            System.Random rng = new System.Random(seed);
            List<Tile> candidates = CollectOwnedShireCandidates(bucket, targetCount);
            if (candidates.Count == 0)
            {
                Debug.LogError("[JimeMods.Ch1] Nenhum tile curado do Condado disponivel em StandardTiles.");
                DeactivateTileBucket(bucket);
                return;
            }

            HashSet<int> usedTileHashes = new HashSet<int>();
            int placedCount = 0;
            Tile startCandidate = null;
            Tile deferredBagEndTile = null;
            List<Tile> regularPool = new List<Tile>(candidates.Count);

            for (int c = 0; c < candidates.Count; c++)
            {
                Tile candidate = candidates[c];
                if (candidate == null || candidate.Model == null)
                {
                    continue;
                }
                if (candidate.Model.Id == "203A" && startCandidate == null)
                {
                    startCandidate = candidate;
                    continue;
                }
                if (candidate.Model.Id == "302A" && deferredBagEndTile == null)
                {
                    deferredBagEndTile = candidate;
                    continue;
                }
                regularPool.Add(candidate);
            }

            if (startCandidate == null && regularPool.Count > 0)
            {
                startCandidate = regularPool[0];
                regularPool.RemoveAt(0);
            }

            // Embaralha pecas rurais para variar cenarios visiveis em sepia entre as frentes a cada partida.
            ShuffleTiles(regularPool, rng);

            if (startCandidate != null && TryAttachCandidateTile(startCandidate, bucket, map, placedCount, targetCount, usedTileHashes, rng))
            {
                placedCount++;
            }

            Dictionary<int, int> sectionBranch = new Dictionary<int, int>();
            List<Vector3> rootCenters = new List<Vector3>(3);
            List<Vector3> branchAxes = new List<Vector3>(3);
            int actualBranches = 0;
            int climaxBranch = 0;

            if (map.SectionCount > 0 && map.Sections[0].TileCount > 0)
            {
                Vector3 startCenter = ComputeLiveTileCenter(map.Sections[0].Tiles[0]);
                int desiredBranches = MapTopologyRules.CalculateBranchCount(targetCount);
                int reserved = deferredBagEndTile != null ? 1 : 0;
                int maxRegular = targetCount - reserved;

                // Fase 1: Raizes das frentes conectadas diretamente a Section_0 em angulos opostos/tripe.
                for (int b = 0; b < desiredBranches && placedCount < maxRegular; b++)
                {
                    int pickedIdx = -1;
                    Vector3 rootCenter = Vector3.zero;
                    for (int p = 0; p < regularPool.Count; p++)
                    {
                        if (TryAttachSpreadToStart(regularPool[p], bucket, map, placedCount, usedTileHashes, rootCenters, rng, out rootCenter))
                        {
                            pickedIdx = p;
                            break;
                        }
                    }
                    if (pickedIdx < 0)
                    {
                        break;
                    }
                    regularPool.RemoveAt(pickedIdx);
                    sectionBranch[placedCount] = b;
                    rootCenters.Add(rootCenter);
                    Vector3 axis = rootCenter - startCenter;
                    if (axis.sqrMagnitude < 0.001f)
                    {
                        axis = Vector3.right;
                    }
                    branchAxes.Add(axis.normalized);
                    placedCount++;
                }

                actualBranches = rootCenters.Count;
                if (actualBranches > 0)
                {
                    climaxBranch = rng.Next(actualBranches);
                    int[] branchPlan = MapTopologyRules.BuildBranchAssignmentPlan(targetCount, actualBranches, reserved, climaxBranch);

                    // Fase 2: Expansao equilibrada entre as frentes garantindo nevoa em todas elas no turno 1.
                    for (int slotIdx = actualBranches; slotIdx < branchPlan.Length && placedCount < maxRegular && regularPool.Count > 0; slotIdx++)
                    {
                        int targetBranch = branchPlan[slotIdx];
                        List<Section> branchTargets = BuildBranchFarthestTargets(map, sectionBranch, targetBranch);
                        Vector3 axis = branchAxes[targetBranch];
                        bool placed = false;

                        for (int p = 0; p < regularPool.Count; p++)
                        {
                            if (TryAttachScoredToTargets(regularPool[p], bucket, map, placedCount, usedTileHashes, branchTargets, startCenter, axis, rootCenters, targetBranch, rng))
                            {
                                regularPool.RemoveAt(p);
                                sectionBranch[placedCount] = targetBranch;
                                placedCount++;
                                placed = true;
                                break;
                            }
                        }

                        if (!placed)
                        {
                            List<Section> fallbackTargets = BuildNonStartFallbackTargets(map);
                            for (int p = 0; p < regularPool.Count; p++)
                            {
                                if (TryAttachScoredToTargets(regularPool[p], bucket, map, placedCount, usedTileHashes, fallbackTargets, startCenter, axis, rootCenters, targetBranch, rng))
                                {
                                    int fallbackBranch = ResolveBranchOfClosestNeighbor(map, placedCount, sectionBranch, targetBranch);
                                    regularPool.RemoveAt(p);
                                    sectionBranch[placedCount] = fallbackBranch;
                                    placedCount++;
                                    break;
                                }
                            }
                        }
                    }
                }
                else
                {
                    while (regularPool.Count > 0 && placedCount < maxRegular)
                    {
                        Tile cand = regularPool[0];
                        regularPool.RemoveAt(0);
                        if (TryAttachCandidateTile(cand, bucket, map, placedCount, targetCount, usedTileHashes, rng))
                        {
                            placedCount++;
                        }
                    }
                }

                // Fase 3: Encaixa Bolsao (302A) na extremidade mais distante da frente sorteada.
                if (deferredBagEndTile != null && placedCount < targetCount)
                {
                    bool bagEndPlaced = false;
                    if (actualBranches > 0)
                    {
                        List<Section> climaxTargets = BuildBranchFarthestTargets(map, sectionBranch, climaxBranch);
                        bagEndPlaced = TryAttachScoredToTargets(deferredBagEndTile, bucket, map, placedCount, usedTileHashes, climaxTargets, startCenter, branchAxes[climaxBranch], rootCenters, climaxBranch, rng);
                    }
                    if (!bagEndPlaced)
                    {
                        List<Section> farthestTargets = BuildFarthestTargetSections(map);
                        bagEndPlaced = TryAttachScoredToTargets(deferredBagEndTile, bucket, map, placedCount, usedTileHashes, farthestTargets, startCenter, Vector3.up, rootCenters, climaxBranch, rng);
                    }
                    if (!bagEndPlaced)
                    {
                        bagEndPlaced = TryAttachCandidateTile(deferredBagEndTile, bucket, map, placedCount, targetCount, usedTileHashes, rng);
                    }
                    if (bagEndPlaced)
                    {
                        sectionBranch[placedCount] = climaxBranch;
                        placedCount++;
                    }
                }
            }

            if (map.SectionCount == 0)
            {
                Debug.LogError("[JimeMods.Ch1] Nenhuma secao valida pode ser conectada.");
                DeactivateTileBucket(bucket);
                return;
            }

            CalculateConnectedSpaces(map);
            int[] bfsDistances = ComputeSectionBfsDistances(map, 0);
            string[] sectionTileIds = ExtractSectionTileIds(map);
            List<ExteriorTilePlan> plan = Chapter1Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances);
            CurrentPlan.Clear();
            CurrentPlan.AddRange(plan);
            SyncBagEndSectionIdFromPlan();

            // Cria encontros primario e secundario APOS as posicoes finais estarem travadas (sem Circle_Explore!).
            for (int i = 0; i < plan.Count && i < map.SectionCount; i++)
            {
                ExteriorTilePlan slot = plan[i];
                Tile tile = map.Sections[i].Tiles[0];
                CreatePlannedExteriorToken(map, tile, slot.TokenId, slot.Role == ExteriorTileRole.Start ? 1 : 0);
                CreatePlannedExteriorToken(map, tile, slot.SecondaryTokenId, slot.Role == ExteriorTileRole.Start ? 2 : 1);
            }

            // Finaliza exatamente como MapBuilder.FinishBuild: carrega texturas, extrusoes, oculta Tiles e mantem Sections ativas.
            RefreshAllMapBounds(map);
            map.LoadTextures();
            map.CreateExtrusions();
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                sec.gameObject.SetActive(true);
                for (int t = 0; t < sec.TileCount; t++)
                {
                    Tile tile = sec.Tiles[t];
                    if (tile != null)
                    {
                        if (tile.ExploreNode != null)
                        {
                            tile.ExploreNode.Hide(false);
                        }
                        tile.SetVisibility(false, false);
                    }
                }
            }

            DeactivateTileBucket(bucket);
            Debug.Log("[JimeMods.Ch1] Mapa exterior construido com " + map.SectionCount + " tiles reais, frentes=" + actualBranches + " (" + DescribeBranchSizes(sectionBranch, actualBranches) + "), climaxBranch=" + climaxBranch + " (BagEnd=Section_" + State.BagEndSectionId + ").");
        }

        public static void RestoreExteriorMap(MapBuilder builder, SerializedAdventure serializedAdventure, TileBucket customTiles)
        {
            Chapter1Localization.RegisterAll();
            DeactivateTileBucket(customTiles);

            if (serializedAdventure == null)
            {
                return;
            }

            GameObject mapGo = new GameObject("Map", typeof(Map));
            mapGo.transform.position = builder != null ? builder.transform.position : Vector3.zero;
            mapGo.tag = "GameMap";
            Map map = mapGo.GetComponent<Map>();
            map.Sections = new List<Section>(11);
            SingletonBehaviour<GameController>.Instance.GameMap = map;
            if (builder != null && MapBuilderMapField != null)
            {
                MapBuilderMapField.SetValue(builder, map);
            }

            TileBucket bucket = GetStandardTilesBucket();
            if (bucket == null)
            {
                Debug.LogError("[JimeMods.Ch1] StandardTiles nao encontrado ao restaurar mapa.");
                return;
            }
            bucket.Reset();

            ExteriorSections.Clear();
            Dictionary<int, Section> sectionMap = new Dictionary<int, Section>();

            if (serializedAdventure.Sections != null)
            {
                for (int i = 0; i < serializedAdventure.Sections.Count; i++)
                {
                    SerializedAdventure.SerializedSection ss = serializedAdventure.Sections[i];
                    GameObject sectionGo = new GameObject("Section_" + ss.Id);
                    sectionGo.transform.SetParent(map.transform, false);
                    sectionGo.transform.position = ss.Position;
                    sectionGo.transform.localRotation = Quaternion.Euler(0f, 0f, 360 - ss.LocalRotations * 60);
                    Section sec = sectionGo.AddComponent<Section>();
                    sec.Id = ss.Id;
                    sec.LocalRotations = ss.LocalRotations;
                    sec.Tiles = new List<Tile>(1);
                    map.Add(sec);
                    sectionMap[ss.Id] = sec;
                }
            }

            if (serializedAdventure.Tiles != null)
            {
                for (int i = 0; i < serializedAdventure.Tiles.Count; i++)
                {
                    SerializedAdventure.SerializedTile st = serializedAdventure.Tiles[i];
                    Tile tile = bucket.RemoveTile(st.Id);
                    if (tile == null)
                    {
                        continue;
                    }
                    tile.Reset();
                    Section sec;
                    if (!sectionMap.TryGetValue(st.SectionId, out sec))
                    {
                        continue;
                    }
                    tile.transform.SetParent(sec.transform);
                    sec.Add(tile);
                    tile.LocalRotations = st.LocalRotations;
                    tile.transform.localRotation = Quaternion.Euler(0f, 0f, 360 - tile.LocalRotations * 60);
                    tile.transform.position = st.Position;

                    HexCube baseGlobal = new HexCube((short)st.StartHexGlobalCoord.x, (short)st.StartHexGlobalCoord.y, (short)st.StartHexGlobalCoord.z);
                    if (tile.Hexes != null && tile.Hexes.Length > 0)
                    {
                        HexCube local0 = tile.Hexes[0].TileCoords;
                        for (int h = 0; h < tile.Hexes.Length; h++)
                        {
                            tile.Hexes[h].GlobalCoords = baseGlobal + HexCube.RotateCoords(tile.Hexes[h].TileCoords - local0, (sbyte)(tile.LocalRotations + sec.LocalRotations));
                        }
                    }

                    DisablePlayMakerFsm(tile.ExploreNode);
                    tile.CalculateLocalOutsideEdges();
                    tile.SetVisibility(st.Visible, false);
                    tile.SetSepiaTone(!st.IsExplored, false);
                }
            }

            // Ordena ExteriorSections por Id para alinhar indices com CurrentPlan.
            map.Sections.Sort(delegate(Section a, Section b) { return a.Id.CompareTo(b.Id); });
            for (int i = 0; i < map.SectionCount; i++)
            {
                map.Sections[i].CalculateLocalOutsideEdges();
                ExteriorSections.Add(map.Sections[i]);
            }

            CalculateConnectedSpaces(map);
            int[] bfsDistances = ComputeSectionBfsDistances(map, 0);
            string[] sectionTileIds = ExtractSectionTileIds(map);
            CurrentPlan.Clear();
            CurrentPlan.AddRange(Chapter1Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncBagEndSectionIdFromPlan();

            RefreshAllMapBounds(map);
            map.LoadTextures();
            map.CreateExtrusions();
            DeactivateTileBucket(bucket);
        }

        public static bool TryGetNativeExploreTile(GameNode node, out Tile exploreTile)
        {
            exploreTile = null;
            if (node == null)
            {
                return false;
            }
            Map map = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            if (map == null || map.Sections == null)
            {
                return false;
            }
            for (int s = 0; s < map.SectionCount; s++)
            {
                Section sec = map.Sections[s];
                if (sec == null || sec.Tiles == null)
                {
                    continue;
                }
                for (int t = 0; t < sec.TileCount; t++)
                {
                    Tile tile = sec.Tiles[t];
                    if (tile != null && tile.ExploreNode == node)
                    {
                        exploreTile = tile;
                        return true;
                    }
                }
            }
            return false;
        }

        public static IEnumerator CoroutineStartScenario()
        {
            Chapter1Localization.RegisterAll();
            PendingChapter1Load = false;
            SwitchHybridView(false);

            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            EnsurePlanLoaded(gameMap);
            Tile startTile = (gameMap != null && gameMap.SectionCount > 0 && gameMap.Sections[0].TileCount > 0)
                ? gameMap.Sections[0].Tiles[0]
                : null;
            if (startTile != null)
            {
                SingletonBehaviour<GameController>.Instance.CurrentCamera.SnapCameraTo(startTile.Bounds.center, 0.35f);
            }

            while (LevelLoader.IsLoading)
            {
                yield return null;
            }

            yield return CoroutineShowDialogue("CH1_INTRO_NARRATIVE");
            yield return CoroutineChapter1OpeningTest();

            // 1. Revela o tile inicial (Section 0) JA EXPLORADO, sem ExploreNode.
            if (startTile != null)
            {
                State.MarkSectionRevealed(0);
                State.MarkSectionExplored(0);
                yield return CoroutineRevealSingleTile(startTile, leaveSepiaAndShowExplore: false);
                HideNativeExploreNode(startTile);

                // 2. Revela imediatamente os tiles adjacentes a Section 0 em SEPIA com ExploreNode nativo!
                int[] adjIds = Chapter1Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(startTile), State.RevealedSectionMask);
                if (adjIds.Length > 0)
                {
                    yield return CoroutineRevealUnexploredSections(adjIds, showExploreTokensPrompt: true);
                }

                // 3. Destaca o espaco inicial dos herois usando PoolLocationHighlights oficial.
                yield return CoroutineHighlightStartSpaceForHeroes(startTile);

                // 4. Se Section 0 tiver encontro inicial, revela com PLACE_*.
                yield return CoroutineRevealEncounterForSection(0);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        public static void OnNativeExploreNodeClicked(Tile tile)
        {
            if (tile == null || tile.Section == null)
            {
                return;
            }
            int secId = tile.Section.Id;
            if (State.IsSectionExplored(secId))
            {
                HideNativeExploreNode(tile);
                return;
            }

            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("UI_CONFIRM_EXPLORE"),
                new LocalizationPacket("UI_CONFIRM"),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineExploreShireTile(tile));
                    }
                });
        }

        private static IEnumerator CoroutineExploreShireTile(Tile tile)
        {
            EnsurePlanLoaded(SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null);
            int secId = tile.Section.Id;
            if (tile.ExploreNode != null)
            {
                tile.ExploreNode.Hide(true);
            }
            tile.SetSepiaTone(false, true);
            SingletonBehaviour<AudioController>.Instance.PlayRevealTile();
            State.MarkSectionExplored(secId);

            yield return new WaitForSeconds(0.35f);

            string flavorText = Localization.Get(GetFlavorKeyForSection(secId), true, 0uL);
            bool isHard = SingletonBehaviour<GameData>.Instance != null && SingletonBehaviour<GameData>.Instance.GetDifficulty() == GameDifficulty.Hard;
            string discardText = Localization.Get(isHard ? "UI_DISCARD_EXPLORE_TOKEN" : "UI_DISCARD_EXPLORE_TOKEN_WITH_INSPIRATION", true, 0uL);
            string combined = string.Format(Localization.Get("UI_EXPLORE_TILE_WITH_INTRO_FORMATTED", true, 0uL), flavorText, discardText);
            yield return CoroutineShowRawDialogue("CH1_DYNAMIC_EXPLORE_FLAVOR", combined);

            // Revela o token de encontro deste tile (se houver e nao concluido) usando PLACE_*.
            yield return CoroutineRevealEncounterForSection(secId);

            // Revela novos vizinhos ainda ocultos sob nuvens (em sepia + ExploreNode nativo).
            int[] newAdjIds = Chapter1Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(tile), State.RevealedSectionMask);
            if (newAdjIds.Length > 0)
            {
                yield return CoroutineRevealUnexploredSections(newAdjIds, showExploreTokensPrompt: true);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        private static IEnumerator CoroutineRevealUnexploredSections(int[] sectionIds, bool showExploreTokensPrompt)
        {
            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            if (gameMap == null || sectionIds == null || sectionIds.Length == 0)
            {
                yield break;
            }

            List<Tile> revealedList = new List<Tile>(sectionIds.Length);
            for (int i = 0; i < sectionIds.Length; i++)
            {
                Section sec = gameMap.GetSection(sectionIds[i]);
                if (sec == null || sec.Tiles == null || sec.TileCount == 0)
                {
                    continue;
                }
                Tile tile = sec.Tiles[0];
                State.MarkSectionRevealed(sec.Id);
                sec.gameObject.SetActive(true);
                yield return CoroutineRevealSingleTile(tile, leaveSepiaAndShowExplore: true);
                revealedList.Add(tile);
            }

            if (revealedList.Count > 0)
            {
                UpdateExteriorGlobalBounds(gameMap);
                if (showExploreTokensPrompt)
                {
                    Vector3 avgPos = Vector3.zero;
                    int count = 0;
                    for (int i = 0; i < revealedList.Count; i++)
                    {
                        if (revealedList[i].ExploreNode != null)
                        {
                            avgPos += revealedList[i].ExploreNode.transform.position;
                            count++;
                        }
                    }
                    if (count > 0)
                    {
                        avgPos /= count;
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.SetSpringEnable(false);
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(avgPos, 0.55f, 0.45f);
                        yield return new WaitForSeconds(0.55f);
                    }
                    string exploreTokensKey = revealedList.Count > 1 ? "UI_PLACE_EXPLORE_TOKENS" : "UI_PLACE_EXPLORE_TOKEN";
                    yield return CoroutineShowDialogue(exploreTokensKey);
                }
            }
        }

        private static IEnumerator CoroutineRevealSingleTile(Tile tile, bool leaveSepiaAndShowExplore)
        {
            if (tile == null)
            {
                yield break;
            }
            if (tile.Section != null)
            {
                tile.Section.gameObject.SetActive(true);
            }

            MarkTileBoundsDirty(tile);
            UpdateExteriorGlobalBounds(SingletonBehaviour<GameController>.Instance.GameMap);

            UITileCallout tileCallout = SingletonBehaviour<UI_Game>.Instance.TileCallout;
            tile.SetSepiaTone(false, false);
            if (tile.SharedMaterial != null)
            {
                tile.SharedMaterial.SetFloat("_Alpha", 1f);
            }

            SingletonBehaviour<GameController>.Instance.CurrentCamera.SetSpringEnable(false);
            SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(tile.Bounds.center, 0.55f, 0.45f);
            yield return new WaitForSeconds(0.55f);

            if (SingletonBehaviour<MapTileManager>.IsInitialized)
            {
                SingletonBehaviour<MapTileManager>.Instance.PerformCloudReveal(tile);
            }

            SingletonBehaviour<AudioController>.Instance.PlayRevealTile();
            tile.SetVisibility(true, true);
            if (tile.SharedMaterial != null)
            {
                tile.SharedMaterial.renderQueue = 2002;
            }

            if (tileCallout != null && tile.Model != null)
            {
                tileCallout.Load(tile.Model, tile.GetCalloutPosition());
                tileCallout.gameObject.SetActive(true);
                tileCallout.Show();
            }

            yield return new WaitForSeconds(0.45f);
            tile.SetHighlight(true);

            string tileName = (tile.Model != null && !string.IsNullOrEmpty(tile.Model.Id)) ? tile.Model.Id : tile.name;
            string placeMsg = string.Format(Localization.Get("UI_SECTION_REVEAL_PLACE_TILE_FORMATTED", true, 0uL), tileName);
            yield return CoroutineShowRawDialogue("CH1_DYNAMIC_PLACE_TILE", placeMsg);

            if (tile.SharedMaterial != null)
            {
                tile.SharedMaterial.renderQueue = -1;
            }
            tile.SetHighlight(false);
            if (tileCallout != null)
            {
                tileCallout.Hide();
            }

            if (leaveSepiaAndShowExplore)
            {
                tile.SetSepiaTone(true, true);
                if (tile.ExploreNode != null)
                {
                    tile.ExploreNode.gameObject.SetActive(true);
                    tile.ExploreNode.Reveal(true, 0f);
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        private static IEnumerator CoroutineHighlightStartSpaceForHeroes(Tile startTile)
        {
            if (startTile == null || startTile.Spaces == null || startTile.Spaces.Length == 0)
            {
                yield break;
            }
            TileSpace space = startTile.Spaces[0];
            Vector3 center = space.GetCenterPosition();
            GameViewHighlight highlight = null;
            if (SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                highlight = SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Spawn<GameViewHighlight>(
                    center.x, center.y, -0.01f, space.transform.rotation);
            }

            SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(center, 0.8f, 0.5f);
            yield return new WaitForSeconds(0.5f);
            yield return CoroutineShowDialogue("CH1_PLACE_HEROES_START");

            if (highlight != null && SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Return(highlight.gameObject);
            }
        }

        public static IEnumerator CoroutineRoundStart()
        {
            int round = GameData.GlobalVariables.Round;
            int threat = GameData.GlobalVariables.AdventureThreat;
            int limit = Chapter1Rules.GetThreatLimit(GetPlayerCount());

            if (Chapter1Rules.IsThreatAlternateEnding(threat, limit) && !State.ContractSigned && !State.ContractFainted)
            {
                yield return CoroutineFinishAlternativeEnding();
                yield break;
            }

            string eventKey = Chapter1Rules.GetRoundEventKey(round, State);
            if (!string.IsNullOrEmpty(eventKey))
            {
                SaveStateToGame();
                yield return CoroutineShowDialogue(eventKey);
            }
        }

        public static IEnumerator CoroutineHandleFailureRedirect()
        {
            if (State.ContractSigned || State.ContractFainted)
            {
                yield break;
            }
            yield return CoroutineFinishAlternativeEnding();
        }

        private static IEnumerator CoroutineFinishAlternativeEnding()
        {
            EncounterResolution res = Chapter1Rules.ResolveContractDecision(
                false,
                Chapter1Rules.GetThreatLimit(GetPlayerCount()),
                Chapter1Rules.GetThreatLimit(GetPlayerCount()),
                State);
            SaveStateToGame();
            yield return CoroutineShowDialogue(res.MessageKey);
            EndChapterToRest();
        }

        public static void RecreateFromSaveState()
        {
            Chapter1Localization.RegisterAll();
            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            EnsurePlanLoaded(gameMap);
            if (gameMap != null)
            {
                ExteriorSections.Clear();
                for (int i = 0; i < gameMap.SectionCount; i++)
                {
                    Section sec = gameMap.Sections[i];
                    ExteriorSections.Add(sec);
                    bool revealed = State.IsSectionRevealed(sec.Id);
                    bool explored = State.IsSectionExplored(sec.Id);
                    sec.gameObject.SetActive(true);
                    if (sec.Tiles != null && sec.TileCount > 0)
                    {
                        Tile tile = sec.Tiles[0];
                        tile.SetVisibility(revealed, false);
                        tile.SetSepiaTone(revealed && !explored, false);
                        if (tile.ExploreNode != null)
                        {
                            if (revealed && !explored)
                            {
                                tile.ExploreNode.gameObject.SetActive(true);
                                tile.ExploreNode.Reveal(false, 0f);
                            }
                            else
                            {
                                HideNativeExploreNode(tile);
                            }
                        }
                    }
                }

                // Recria encontros nao concluidos (primario e secundario) de secoes ja exploradas.
                for (int i = 0; i < CurrentPlan.Count && i < gameMap.SectionCount; i++)
                {
                    ExteriorTilePlan slot = CurrentPlan[i];
                    Section sec = gameMap.GetSection(slot.Index);
                    if (sec == null || sec.TileCount == 0 || !State.IsSectionExplored(sec.Id))
                    {
                        continue;
                    }
                    Tile tile = sec.Tiles[0];
                    EnsureSavedExteriorToken(gameMap, tile, slot.TokenId, slot.Role == ExteriorTileRole.Start ? 1 : 0);
                    EnsureSavedExteriorToken(gameMap, tile, slot.SecondaryTokenId, slot.Role == ExteriorTileRole.Start ? 2 : 1);
                }
            }

            if (State.EnteredBagEnd)
            {
                RemoveNodeById(Chapter1Rules.TokenDoor);
                if (State.WagonSpawned && !State.WagonResolved)
                {
                    SpawnWagonTokenIfNeeded();
                }
                if (SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard)
                {
                    EnsureInteriorTokensFromState();
                }
            }

            UpdateHudObjectiveAndRules();
            EnsureViewToggleButton();
        }

        public static void SwitchHybridView(bool showBattleboard)
        {
            GameController gc = SingletonBehaviour<GameController>.Instance;
            if (gc == null || gc.CurrentAdventure == null || gc.CurrentAdventure.Model.Id != Chapter1Rules.AdventureId)
            {
                return;
            }

            gc.CurrentAdventure.Type = showBattleboard ? AdventureTypes.Battleboard : AdventureTypes.Normal;
            if (gc.CameraWorld != null) gc.CameraWorld.gameObject.SetActive(!showBattleboard);
            if (gc.CameraBattleboard != null) gc.CameraBattleboard.gameObject.SetActive(showBattleboard);
            UICamera.fallThrough = showBattleboard
                ? (gc.CameraBattleboard != null ? gc.CameraBattleboard.gameObject : null)
                : (gc.CameraWorld != null ? gc.CameraWorld.gameObject : null);

            if (gc.CurrentCamera != null)
            {
                gc.CurrentCamera.ForceZoom(0.5f);
            }

            if (gc.GameMap == null)
            {
                GameObject mapObj = GameObject.FindGameObjectWithTag("GameMap");
                if (mapObj != null)
                {
                    gc.GameMap = mapObj.GetComponent<Map>();
                }
            }

            // Mantem GameMap ativo para nao ocultar os tokens GameNode filhos diretos.
            // No Exterior, TODAS as secoes ficam ativas e apenas Tile.gameObject controla o que ja foi revelado.
            // No Interior, desativamos Section.gameObject para ocultar tiles e seus ExploreNodes filhos.
            if (gc.GameMap != null)
            {
                gc.GameMap.gameObject.SetActive(true);
                if (gc.GameMap.Sections != null)
                {
                    for (int i = 0; i < gc.GameMap.Sections.Count; i++)
                    {
                        Section sec = gc.GameMap.Sections[i];
                        if (sec == null)
                        {
                            continue;
                        }
                        if (showBattleboard)
                        {
                            sec.gameObject.SetActive(false);
                        }
                        else
                        {
                            sec.gameObject.SetActive(true);
                            bool revealed = State.IsSectionRevealed(sec.Id);
                            bool explored = State.IsSectionExplored(sec.Id);
                            if (sec.Tiles != null)
                            {
                                for (int t = 0; t < sec.TileCount; t++)
                                {
                                    Tile tile = sec.Tiles[t];
                                    if (tile == null)
                                    {
                                        continue;
                                    }
                                    tile.gameObject.SetActive(revealed);
                                    if (revealed)
                                    {
                                        tile.SetSepiaTone(!explored, false);
                                        if (tile.ExploreNode != null)
                                        {
                                            if (explored)
                                            {
                                                HideNativeExploreNode(tile);
                                            }
                                            else
                                            {
                                                tile.ExploreNode.gameObject.SetActive(true);
                                                tile.ExploreNode.Reveal(false, 0f);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            if (showBattleboard && !IsSceneLoadedByName("BattleBoard_Town"))
            {
                if (!LoadingBattleboardLazy)
                {
                    LoadingBattleboardLazy = true;
                    gc.StartCoroutine(CoroutineLoadBattleboardAndSwitch());
                }
                return;
            }

            SetSceneObjectsActive("BattleBoard_Town", showBattleboard);
            if (showBattleboard)
            {
                InitializeBattleboardOnce();
                if (State.EnteredBagEnd)
                {
                    EnsureInteriorTokensFromState();
                }
                if (gc.CurrentCamera != null)
                {
                    // Igual a Adventure.cs linha 310 para 2 tabuleiros (Board1 em 0,0 e Board2 em +10,0).
                    Bounds b = new Bounds(new Vector3(5f, 0f, 0f), new Vector3(30f, 30f, 0f));
                    SingletonBehaviour<MapTileManager>.Instance.SetGlobalBounds(b);
                    SingletonBehaviour<MapTileManager>.Instance.SetVisibleBounds(b);
                    gc.CurrentCamera.SnapCameraTo(new Vector3(5f, 0f, 0f), 0.35f);
                }
            }
            else if (gc.GameMap != null)
            {
                UpdateExteriorGlobalBounds(gc.GameMap);
                if (gc.CurrentCamera != null)
                {
                    int focusSecId = (State.EnteredBagEnd && State.BagEndSectionId >= 0) ? State.BagEndSectionId : 0;
                    Section focusSec = gc.GameMap.GetSection(focusSecId) ?? (gc.GameMap.SectionCount > 0 ? gc.GameMap.Sections[0] : null);
                    if (focusSec != null && focusSec.TileCount > 0)
                    {
                        gc.CurrentCamera.SnapCameraTo(focusSec.Tiles[0].Bounds.center, 0.45f);
                    }
                }
            }

            UpdateTokensVisibility(showBattleboard);
            if (State.ShowViewButton)
            {
                EnsureViewToggleButton();
            }
            UpdateViewToggleButtonStyle(showBattleboard);
        }

        private static IEnumerator CoroutineLoadBattleboardAndSwitch()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("BattleBoard_Town", LoadSceneMode.Additive);
            if (op != null)
            {
                while (!op.isDone)
                {
                    yield return null;
                }
            }
            LoadingBattleboardLazy = false;
            if (IsChapter1Active())
            {
                SwitchHybridView(true);
            }
        }

        public static void UpdateTokensVisibility(bool showBattleboard)
        {
            // includeInactive: true e critico para reativar tokens ocultos ao alternar de volta!
            GameNode[] nodes = UnityEngine.Object.FindObjectsOfType<GameNode>(true);
            if (nodes == null)
            {
                return;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                GameNode node = nodes[i];
                if (node == null || node.UniqueTokenId < Chapter1Rules.TokenDoor || node.UniqueTokenId > 9999)
                {
                    continue;
                }
                bool isInterior = Chapter1Rules.IsInteriorTokenId(node.UniqueTokenId);
                bool active = isInterior
                    ? showBattleboard
                    : (!showBattleboard && RevealedTokenIds.Contains(node.UniqueTokenId));
                node.gameObject.SetActive(active);
                if (active)
                {
                    // Protecao contra animacao FallingNode interrompida deixando o disco em z = -100f.
                    if (node.Token3D != null && node.Token3D.transform.localPosition.z < -1f)
                    {
                        node.Token3D.transform.localPosition = Vector3.zero;
                    }
                    if (node.NodeType == GameNodeTypes.Terrain)
                    {
                        ApplyInteriorTerrainVisualMode(node);
                    }
                }
            }
        }

        public static void OnTokenClicked(GameNode node)
        {
            if (node == null)
            {
                return;
            }
            int id = node.UniqueTokenId;
            if (id == Chapter1Rules.TokenDoor)
            {
                HandleDoorClicked();
            }
            else if (id == Chapter1Rules.TokenMarket || id == Chapter1Rules.TokenGossipNeighbors ||
                     id == Chapter1Rules.TokenBridgeDwarves || id == Chapter1Rules.TokenFallenBarrel ||
                     id == Chapter1Rules.TokenLostDwarf || id == Chapter1Rules.TokenFenceShortcut ||
                     id == Chapter1Rules.TokenVillager || id == Chapter1Rules.TokenGandalfClue ||
                     id == Chapter1Rules.TokenLobelia || id == Chapter1Rules.TokenBasket ||
                     id == Chapter1Rules.TokenWagon || Chapter1Rules.IsExtraExteriorTokenId(id))
            {
                HandleExteriorEncounterClicked(node);
            }
            else if (id == Chapter1Rules.TokenDespensa || id == Chapter1Rules.TokenDwalin ||
                     id == Chapter1Rules.TokenFili || id == Chapter1Rules.TokenOinGloin ||
                     id == Chapter1Rules.TokenBomburFeast || id == Chapter1Rules.TokenNoriCellar ||
                     id == Chapter1Rules.TokenHallChaos || id == Chapter1Rules.TokenBofur ||
                     id == Chapter1Rules.TokenBilboTea)
            {
                HandleInteriorTaskClicked(node);
            }
            else if (id == Chapter1Rules.TokenGandalf)
            {
                HandleGandalfClicked(node);
            }
            else if (id == Chapter1Rules.TokenThorin)
            {
                HandleThorinClicked();
            }
            else if (id == Chapter1Rules.TokenTerrainTable || id == Chapter1Rules.TokenTerrainTable2)
            {
                ShowSimpleInfo("CH1_TERRAIN_TABLE");
            }
            else if (id == Chapter1Rules.TokenTerrainBarrel)
            {
                ShowSimpleInfo("CH1_TERRAIN_BARREL");
            }
            else if (id == Chapter1Rules.TokenTerrainFire)
            {
                ShowSimpleInfo("CH1_TERRAIN_FIRE");
            }
        }

        private static void HandleDoorClicked()
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            if (State.EnteredBagEnd)
            {
                SwitchHybridView(true);
                return;
            }

            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("CH1_DOOR_PROMPT"),
                new LocalizationPacket("CH1_BTN_ENTER_NOW"),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (!confirmed)
                    {
                        return;
                    }
                    int maxLate = Math.Max(1, GetPlayerCount() - 1);
                    SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutinePromptLateHeroesAndEnter(maxLate));
                });
        }

        private static IEnumerator CoroutinePromptLateHeroesAndEnter(int maxLate)
        {
            int lateCount = 0;
            yield return CoroutineAskCounterValue(
                Localization.Get("CH1_DOOR_LATE_COUNT_PROMPT", true, 0uL),
                maxLate,
                delegate(int val) { lateCount = val; });
            FinishBagEndEntry(lateCount);
        }

        private static void FinishBagEndEntry(int lateCount)
        {
            EncounterResolution entry = Chapter1Rules.EnterBagEnd(State, lateCount);
            SaveStateToGame();
            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineProcessBagEndEntry(entry, lateCount));
        }

        private static IEnumerator CoroutineProcessBagEndEntry(EncounterResolution entry, int lateCount)
        {
            if (entry.LoreDelta > 0)
            {
                AwardLore(entry.LoreDelta);
            }
            yield return CoroutineShowDialogue(entry.MessageKey);

            // Cobra teste imediato de Agilidade (RR #22.9-22.11) de cada heroi atrasado.
            for (int i = 1; i <= lateCount; i++)
            {
                int successes = 0;
                yield return CoroutineAskCounterValue(
                    string.Format(Localization.Get("CH1_DOOR_LATE_TEST_PROMPT", true, 0uL), i, lateCount),
                    12,
                    delegate(int val) { successes = val; });

                EncounterResolution lateRes = Chapter1Rules.ResolveDoorLateHero(successes);
                if (lateRes.ThreatDelta != 0)
                {
                    ApplyThreatDelta(lateRes.ThreatDelta);
                }
                yield return CoroutineShowDialogue(lateRes.MessageKey);
            }

            // Spawna a carroca no Exterior e ativa os 2 tabuleiros ANTES de criar os tokens do Interior.
            if (entry.ShouldSpawnWagon)
            {
                SpawnWagonTokenIfNeeded();
            }

            SwitchHybridView(true);
            EnsureViewToggleButton();
            UpdateHudObjectiveAndRules();

            yield return CoroutineShowDialogue("CH1_INTERIOR_INTRO");
        }

        private static void HandleExteriorEncounterClicked(GameNode node)
        {
            int tokenId = node.UniqueTokenId;
            string inspectKey = GetExteriorInspectKey(tokenId);
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;

            // Encontros com multiplas escolhas usam ShowMultipleChoiceMessage nativo (com Cancelar).
            string[] choiceKeys = GetExteriorChoiceButtonKeys(tokenId);
            if (choiceKeys != null && choiceKeys.Length >= 2)
            {
                MessageChoiceItem[] items = new MessageChoiceItem[choiceKeys.Length];
                for (int i = 0; i < choiceKeys.Length; i++)
                {
                    items[i] = new MessageChoiceItem
                    {
                        Localization = new LocalizationPacket(choiceKeys[i]),
                        HasDependencies = false,
                        Event = new FsmEvent("CHOICE_" + i)
                    };
                }
                MessageChoiceItem cancelItem = new MessageChoiceItem
                {
                    Localization = new LocalizationPacket("UI_CANCEL"),
                    HasDependencies = false,
                    Event = new FsmEvent("CANCEL")
                };
                dialog.ShowMultipleChoiceMessage(
                    new LocalizationPacket(inspectKey),
                    default(PopupOptions),
                    items,
                    cancelItem,
                    delegate(MessageChoiceItem chosen)
                    {
                        dialog.Close(false, null);
                        if (chosen == null)
                        {
                            return;
                        }
                        int choiceIndex = 0;
                        for (int i = 0; i < items.Length; i++)
                        {
                            if (items[i] == chosen)
                            {
                                choiceIndex = i;
                                break;
                            }
                        }
                        ShowExteriorTestPopup(node, choiceIndex);
                    });
                return;
            }

            string actionBtnKey = GetEncounterActionButtonKey(tokenId);
            // Inspecionar e livre; UI_CANCEL fecha sem gastar acao.
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(inspectKey),
                new LocalizationPacket(actionBtnKey),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool doTest)
                {
                    dialog.Close(false, null);
                    if (!doTest)
                    {
                        return;
                    }
                    ShowExteriorTestPopup(node, 0);
                });
        }

        private static void ShowExteriorTestPopup(GameNode node, int choiceIndex)
        {
            int tokenId = node.UniqueTokenId;
            string testKey = GetExteriorTestKey(tokenId, choiceIndex);
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(testKey),
                new LocalizationPacket("UI_PASS"),
                new LocalizationPacket("UI_FAIL"),
                default(PopupOptions),
                delegate(bool passed)
                {
                    dialog.Close(false, null);
                    int successes = passed ? GetExteriorRequiredSuccesses(tokenId) : 0;
                    EncounterResolution res = Chapter1Rules.ResolveExteriorEncounter(tokenId, successes, State, choiceIndex);
                    SaveStateToGame();
                    SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                });
        }

        private static void HandleInteriorTaskClicked(GameNode node)
        {
            int tokenId = node.UniqueTokenId;
            string inspectKey = GetInteriorInspectKey(tokenId);
            string actionBtnKey = GetEncounterActionButtonKey(tokenId);
            string testKey = GetInteriorTestKey(tokenId);
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(inspectKey),
                new LocalizationPacket(actionBtnKey),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool doTest)
                {
                    dialog.Close(false, null);
                    if (!doTest)
                    {
                        return;
                    }
                    dialog.ShowConfirmCancelMessage(
                        new LocalizationPacket(testKey),
                        new LocalizationPacket("UI_PASS"),
                        new LocalizationPacket("UI_FAIL"),
                        default(PopupOptions),
                        delegate(bool passed)
                        {
                            dialog.Close(false, null);
                            int successes = passed ? GetInteriorRequiredSuccesses(tokenId) : 0;
                            EncounterResolution res = Chapter1Rules.ResolveInteriorTask(tokenId, successes, State, GetPlayerCount());
                            SaveStateToGame();
                            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                        });
                });
        }

        private static void HandleGandalfClicked(GameNode node)
        {
            EncounterResolution res = Chapter1Rules.ResolveGandalfSupport(State);
            if (!res.Passed)
            {
                return;
            }
            SaveStateToGame();
            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
        }

        private static void HandleThorinClicked()
        {
            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineThorinSequence());
        }

        private static IEnumerator CoroutineThorinSequence()
        {
            yield return CoroutineShowDialogue("CH1_THORIN_INTRO");

            if (!State.SongResolved)
            {
                int successes = 0;
                yield return CoroutineAskCounterValue(
                    Localization.Get("CH1_THORIN_SONG", true, 0uL),
                    Chapter1Rules.GetSongMaxCounter(GetPlayerCount()),
                    delegate(int val) { successes = val; });

                State.SongResolved = true;
                SaveStateToGame();
                if (successes >= GetPlayerCount())
                {
                    ApplyThreatDelta(-2);
                    yield return CoroutineShowDialogue("CH1_THORIN_SONG_PASS");
                }
                else
                {
                    yield return CoroutineShowDialogue("CH1_THORIN_SONG_FAIL");
                }
            }

            bool decisionMade = false;
            bool signed = false;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("CH1_CONTRACT_PROMPT"),
                new LocalizationPacket("CH1_BTN_SIGN"),
                new LocalizationPacket("CH1_BTN_HESITATE"),
                default(PopupOptions),
                delegate(bool confirm)
                {
                    signed = confirm;
                    decisionMade = true;
                    dialog.Close(false, null);
                });
            while (!decisionMade || dialog.IsShowingMessage)
            {
                yield return null;
            }

            int currentThreat = GameData.GlobalVariables.AdventureThreat;
            int threatLimit = Chapter1Rules.GetThreatLimit(GetPlayerCount());
            EncounterResolution res = Chapter1Rules.ResolveContractDecision(signed, currentThreat, threatLimit, State);
            SaveStateToGame();

            if (res.LoreDelta > 0)
            {
                AwardLore(res.LoreDelta);
            }
            yield return CoroutineShowDialogue(res.MessageKey);
            EndChapterToRest();
        }

        private static IEnumerator CoroutineApplyResolution(GameNode node, EncounterResolution res)
        {
            // Captura origem e token ANTES de DestroyChapterNode limpar node.Space.
            int tokenId = node != null ? node.UniqueTokenId : -1;
            int originSecId = (node != null && node.Space != null && node.Space.Tile != null && node.Space.Tile.Section != null)
                ? node.Space.Tile.Section.Id
                : 0;

            if (res.LoreDelta > 0)
            {
                AwardLore(res.LoreDelta);
            }
            if (res.ThreatDelta != 0)
            {
                ApplyThreatDelta(res.ThreatDelta);
            }
            if (res.RemoveToken && node != null)
            {
                DestroyChapterNode(node);
            }

            if (!string.IsNullOrEmpty(res.MessageKey))
            {
                yield return CoroutineShowDialogue(res.MessageKey);
            }

            yield return CoroutineShowDirectionalLandmarkHintIfApplicable(originSecId, tokenId, res);

            if (res.GrantWagonTitle)
            {
                yield return CoroutineAwardWagonTitle();
            }
            else if (res.PromptHeroSelect && res.InspirationDelta > 0)
            {
                yield return CoroutineSelectHeroForMessage("CH1_GANDALF_CHOOSE_HERO", null);
            }

            if (res.ShouldSpawnThorin)
            {
                yield return CoroutineShowDialogue("CH1_THORIN_ARRIVAL");
                EnsureInteriorTokensFromState();
            }

            UpdateHudObjectiveAndRules();

            if (Chapter1Rules.IsThreatAlternateEnding(GameData.GlobalVariables.AdventureThreat, Chapter1Rules.GetThreatLimit(GetPlayerCount())) &&
                !State.ContractSigned && !State.ContractFainted)
            {
                yield return CoroutineFinishAlternativeEnding();
            }
        }

        private static IEnumerator CoroutineAwardWagonTitle()
        {
            TitleModel title = ResolveWagonTitleModel();
            if (title == null)
            {
                AwardLore(1);
                yield return CoroutineShowDialogue("CH1_WAGON_NO_TITLE_FALLBACK");
                yield break;
            }

            string formatted = string.Format(
                Localization.Get("UI_AWARD_TITLE_CHOOSE_HERO", true, 0uL),
                Localization.Get(title.NameKey, true, 0uL));

            yield return CoroutineSelectHeroForMessage(formatted, delegate(int playerIndex)
            {
                MessagePopup popup = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
                SingletonBehaviour<GameController>.Instance.StartCoroutine(
                    SingletonBehaviour<GameController>.Instance.CoroutineAwardTitle(title.Id, playerIndex, popup, delegate
                    {
                        popup.Close();
                    }));
            }, rawText: true);
        }

        private static TitleModel ResolveWagonTitleModel()
        {
            TitleModel sly = UserCollectionManager.GetTitle(Chapter1Rules.TitleSlyTongueId, true);
            if (sly != null)
            {
                return sly;
            }
            List<TitleModel> owned = UserCollectionManager.GetTitles(true);
            if (owned == null)
            {
                return null;
            }
            string[] fallbacks = new string[] { "TITLE_LUCKWEARER", "TITLE_CLUE_FINDER", "TITLE_DWARF_FRIEND" };
            for (int f = 0; f < fallbacks.Length; f++)
            {
                for (int i = 0; i < owned.Count; i++)
                {
                    if (owned[i] != null && owned[i].NameKey == fallbacks[f])
                    {
                        return owned[i];
                    }
                }
            }
            return null;
        }

        private static IEnumerator CoroutineSelectHeroForMessage(string textOrKey, Action<int> onHeroChosen, bool rawText = false)
        {
            Hero[] players = SingletonBehaviour<GameData>.Instance.Players;
            if (players == null || players.Length == 0)
            {
                yield break;
            }
            Texture[] portraits = new Texture[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].Model != null && players[i].Model.Icon != null)
                {
                    portraits[i] = players[i].Model.Icon.Asset;
                }
            }

            int selectedIndex = 0;
            bool done = false;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }

            LocalizationPacket packet;
            if (rawText)
            {
                const string dynKey = "CH1_DYNAMIC_HERO_SELECT";
                Localization.ReplaceKey(dynKey, textOrKey);
                packet = new LocalizationPacket(dynKey);
            }
            else
            {
                packet = new LocalizationPacket(textOrKey);
            }

            dialog.ShowPlayerSelectMessage(
                packet,
                default(PopupOptions),
                portraits,
                delegate { return true; },
                delegate(bool wasSkipped)
                {
                    done = true;
                    dialog.Close(false, null);
                },
                delegate(int idx)
                {
                    selectedIndex = idx;
                },
                canSkip: false);

            while (!done || dialog.IsShowingMessage)
            {
                yield return null;
            }

            if (onHeroChosen != null)
            {
                onHeroChosen(Mathf.Clamp(selectedIndex, 0, players.Length - 1));
                yield return null;
                while (dialog.IsShowingMessage)
                {
                    yield return null;
                }
            }
        }

        private static IEnumerator CoroutineAskCounterValue(string rawPrompt, int maxValue, Action<int> onResult)
        {
            int safeMax = maxValue < 1 ? 1 : maxValue;
            ChallengeValue = 0;
            AwaitingChallengeCallback = true;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }

            MessageButtonController buttonController = MessagePopupButtonControllerField != null
                ? MessagePopupButtonControllerField.GetValue(dialog) as MessageButtonController
                : null;

            const string dynKey = "CH1_DYNAMIC_CHALLENGE";
            Localization.ReplaceKey(dynKey, rawPrompt);
            LocalizationPacket packet = new LocalizationPacket(dynKey);
            dialog.ShowChallengeMessage(
                packet,
                default(PopupOptions),
                canCancel: false,
                delegate(bool confirmed)
                {
                    AwaitingChallengeCallback = false;
                    dialog.Close(false, null);
                },
                delegate(int delta)
                {
                    ChallengeValue = Mathf.Clamp(ChallengeValue + delta, 0, safeMax);
                    // Sincroniza _sum antes de OnIncreaseClicked/OnDecreaseClicked somar delta e redesenhar o label.
                    if (buttonController != null && ButtonControllerSumField != null)
                    {
                        ButtonControllerSumField.SetValue(buttonController, ChallengeValue - delta);
                    }
                });

            while (AwaitingChallengeCallback || dialog.IsShowingMessage)
            {
                yield return null;
            }
            if (onResult != null)
            {
                onResult(ChallengeValue);
            }
        }

        private static IEnumerator CoroutineShowDialogue(string locKey)
        {
            if (string.IsNullOrEmpty(locKey))
            {
                yield break;
            }
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
            dialog.ShowNormalMessage(
                new LocalizationPacket(locKey),
                default(PopupOptions),
                fullscreenButtonEnabled: true,
                delegate { dialog.Close(); });
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
        }

        private static IEnumerator CoroutineShowRawDialogue(string dynKey, string rawText)
        {
            Localization.ReplaceKey(dynKey, rawText);
            yield return CoroutineShowDialogue(dynKey);
        }

        private static void ShowSimpleInfo(string locKey)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowNormalMessage(
                new LocalizationPacket(locKey),
                default(PopupOptions),
                fullscreenButtonEnabled: true,
                delegate { dialog.Close(); });
        }

        public static void EnsureViewToggleButton()
        {
            if (!IsChapter1Active() || !State.ShowViewButton)
            {
                return;
            }
            try
            {
                UI_Game ui = SingletonBehaviour<UI_Game>.Instance;
                Transform panelGame = (ui != null && ui.PanelGame != null) ? ui.PanelGame.transform : null;
                if (panelGame == null)
                {
                    GameObject uiGameGo = GameObject.Find("UI Root/UI_SharedGameWorldmap/UI_Game");
                    panelGame = uiGameGo != null ? uiGameGo.transform : null;
                }
                if (panelGame == null)
                {
                    Debug.LogError("[JimeMods.Ch1] PanelGame nao encontrado para Button_SwitchView.");
                    return;
                }

                Transform endRoundTf = panelGame.Find("Button_EndRound");
                if (endRoundTf == null)
                {
                    Debug.LogError("[JimeMods.Ch1] Button_EndRound nao encontrado em PanelGame.");
                    return;
                }

                Transform existing = panelGame.Find("Button_SwitchView");
                if (existing != null)
                {
                    bool showNow = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;
                    existing.gameObject.SetActive(true);
                    UpdateViewToggleButtonStyle(showNow);
                    return;
                }

                Transform templateTf = panelGame.Find("MessagePopup/Buttons/Button_Confirm") ?? panelGame.Find("Sprite_Options");
                if (templateTf == null)
                {
                    Debug.LogError("[JimeMods.Ch1] Template de botao nao encontrado em PanelGame.");
                    return;
                }

                GameObject btnGo = UnityEngine.Object.Instantiate(templateTf.gameObject, panelGame, false);
                btnGo.name = "Button_SwitchView";
                btnGo.layer = endRoundTf.gameObject.layer;

                ClearAnchors(btnGo);
                StripLocalizers(btnGo);

                UIEventListener oldListener = btnGo.GetComponent<UIEventListener>();
                if (oldListener != null)
                {
                    UnityEngine.Object.Destroy(oldListener);
                }

                btnGo.transform.localScale = Vector3.one;
                btnGo.transform.localPosition = endRoundTf.localPosition + new Vector3(-28f, 92f, 0f);

                UISprite sprite = btnGo.GetComponent<UISprite>();
                if (sprite != null)
                {
                    sprite.width = 168;
                    sprite.height = 52;
                    sprite.depth = 25;
                    sprite.rightAnchor.Set(endRoundTf, 1f, 0);
                    sprite.leftAnchor.Set(endRoundTf, 1f, -168);
                    sprite.bottomAnchor.Set(endRoundTf, 1f, 14);
                    sprite.topAnchor.Set(endRoundTf, 1f, 66);
                    sprite.ResetAndUpdateAnchors();
                }

                BoxCollider col = btnGo.GetComponent<BoxCollider>();
                if (col == null)
                {
                    col = btnGo.AddComponent<BoxCollider>();
                }
                col.size = new Vector3(168f, 52f, 0f);
                col.center = Vector3.zero;
                col.enabled = true;

                UILabel lbl = btnGo.GetComponentInChildren<UILabel>(true);
                if (lbl == null)
                {
                    UILabel templateLbl = endRoundTf.GetComponentInChildren<UILabel>(true);
                    if (templateLbl != null)
                    {
                        GameObject lblGo = UnityEngine.Object.Instantiate(templateLbl.gameObject, btnGo.transform, false);
                        lblGo.transform.localPosition = Vector3.zero;
                        StripLocalizers(lblGo);
                        ClearAnchors(lblGo);
                        lbl = lblGo.GetComponent<UILabel>();
                    }
                }
                if (lbl != null)
                {
                    lbl.depth = 27;
                    lbl.fontSize = 22;
                    lbl.overflowMethod = UILabel.Overflow.ShrinkContent;
                    lbl.width = 152;
                    lbl.height = 40;
                    lbl.alignment = NGUIText.Alignment.Center;
                    lbl.text = Localization.Get("CH1_BTN_VIEW_INT", true, 0uL);
                }

                UIButton btn = btnGo.GetComponent<UIButton>();
                if (btn == null)
                {
                    btn = btnGo.AddComponent<UIButton>();
                }
                btn.tweenTarget = btnGo;
                btn.onClick = new List<EventDelegate>();
                btn.onClick.Add(new EventDelegate(delegate
                {
                    bool currentlyInterior = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;
                    SwitchHybridView(!currentlyInterior);
                }));
                btn.isEnabled = true;

                btnGo.SetActive(true);
                bool showBattle = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;
                UpdateViewToggleButtonStyle(showBattle);
                Debug.Log("[JimeMods.Ch1] Button_SwitchView criado e ancorado acima de Button_EndRound.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[JimeMods.Ch1] Erro ao criar botao de alternancia: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        private static void UpdateViewToggleButtonStyle(bool showBattleboard)
        {
            UI_Game ui = SingletonBehaviour<UI_Game>.Instance;
            Transform panelGame = (ui != null && ui.PanelGame != null) ? ui.PanelGame.transform : null;
            if (panelGame == null)
            {
                GameObject uiGameGo = GameObject.Find("UI Root/UI_SharedGameWorldmap/UI_Game");
                panelGame = uiGameGo != null ? uiGameGo.transform : null;
            }
            if (panelGame == null)
            {
                return;
            }
            Transform btnTf = panelGame.Find("Button_SwitchView");
            if (btnTf == null)
            {
                return;
            }
            btnTf.gameObject.SetActive(State.ShowViewButton);
            UIButton btn = btnTf.GetComponent<UIButton>();
            if (btn != null)
            {
                btn.defaultColor = showBattleboard ? new Color(1f, 0.92f, 0.55f, 1f) : Color.white;
                btn.UpdateColor(true);
            }
            UILabel lbl = btnTf.GetComponentInChildren<UILabel>(true);
            if (lbl != null)
            {
                lbl.text = Localization.Get(showBattleboard ? "CH1_BTN_VIEW_EXT" : "CH1_BTN_VIEW_INT", true, 0uL);
            }
        }

        private static void ClearAnchors(GameObject go)
        {
            UIRect[] rects = go.GetComponentsInChildren<UIRect>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                rects[i].SetAnchor((Transform)null);
            }
        }

        private static void StripLocalizers(GameObject go)
        {
            UILocalize[] locs = go.GetComponentsInChildren<UILocalize>(true);
            for (int i = 0; i < locs.Length; i++)
            {
                UnityEngine.Object.Destroy(locs[i]);
            }
            UILocalizationPacket[] packets = go.GetComponentsInChildren<UILocalizationPacket>(true);
            for (int i = 0; i < packets.Length; i++)
            {
                UnityEngine.Object.Destroy(packets[i]);
            }
        }

        private static void UpdateHudObjectiveAndRules()
        {
            UI_Game ui = SingletonBehaviour<UI_Game>.Instance;
            if (ui == null)
            {
                return;
            }
            if (ui.LabelObjective != null)
            {
                string objKey = Chapter1Rules.GetObjectiveKey(State);
                if (objKey == "CH1_OBJ_INTERIOR_PROGRESS")
                {
                    int p = GetPlayerCount();
                    string formatted = string.Format(
                        Localization.Get(objKey, true, 0uL),
                        State.CompletedInteriorTaskCount(p),
                        Chapter1Rules.GetRequiredInteriorTaskCount(p));
                    const string dynKey = "CH1_DYNAMIC_OBJECTIVE";
                    Localization.ReplaceKey(dynKey, formatted);
                    ui.LabelObjective.UpdateLocalization(dynKey);
                }
                else
                {
                    ui.LabelObjective.UpdateLocalization(objKey);
                }
            }
            // Campanhas oficiais mantem a area de regras amarelas vazia em missoes normais.
            ui.ClearAdventureRules();
        }

        private static void EnsureTerrainPoolsLoaded()
        {
            Token3DManager tm = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.Tokens3DManager
                : null;
            if (tm == null)
            {
                return;
            }
            if (tm.PoolTerrainSmallCircleTokens == null ||
                tm.PoolTerrainSmallRectangleTokens == null ||
                tm.PoolPiecesTables == null ||
                tm.PoolPiecesBarrels == null ||
                tm.PoolPiecesFire == null)
            {
                tm.LoadTerrainPrefabPools();
            }
        }

        private static void EnsureInteriorTokensFromState()
        {
            InitializeBattleboardOnce();
            EnsureTerrainPoolsLoaded();

            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            if (gameMap == null)
            {
                return;
            }

            int requiredTasks = Chapter1Rules.GetRequiredInteriorTaskCount(GetPlayerCount());

            // Tabuleiro 0: Salao Principal de Bolsao
            if (!State.FiliDone && FindNodeById(Chapter1Rules.TokenFili) == null)
            {
                CreateInteriorNode(gameMap, 0, 3, "Ch1_FiliKili", Token3DManager.TokenTypes.Circle_Dwarf, Chapter1Rules.TokenFili, GameNodeTypes.Encounter);
            }
            if (requiredTasks >= 4 && !State.OinGloinDone && FindNodeById(Chapter1Rules.TokenOinGloin) == null)
            {
                CreateInteriorNode(gameMap, 0, 2, "Ch1_OinGloin", Token3DManager.TokenTypes.Circle_Dwarf, Chapter1Rules.TokenOinGloin, GameNodeTypes.Encounter);
            }
            if (!State.BofurDone && FindNodeById(Chapter1Rules.TokenBofur) == null)
            {
                CreateInteriorNode(gameMap, 0, 6, "Ch1_BofurBifur", Token3DManager.TokenTypes.Circle_Threat, Chapter1Rules.TokenBofur, GameNodeTypes.Threat);
            }
            if (requiredTasks >= 5 && !State.HallChaosDone && FindNodeById(Chapter1Rules.TokenHallChaos) == null)
            {
                CreateInteriorNode(gameMap, 0, 8, "Ch1_HallChaos", Token3DManager.TokenTypes.Circle_Threat, Chapter1Rules.TokenHallChaos, GameNodeTypes.Threat);
            }
            if (!State.GandalfHelped && !State.ThorinSpawned && FindNodeById(Chapter1Rules.TokenGandalf) == null)
            {
                CreateInteriorNode(gameMap, 0, 5, "Ch1_Gandalf", Token3DManager.TokenTypes.Circle_Human, Chapter1Rules.TokenGandalf, GameNodeTypes.Encounter);
            }
            if (State.ThorinSpawned && !State.ContractSigned && !State.ContractFainted && FindNodeById(Chapter1Rules.TokenThorin) == null)
            {
                RemoveNodeById(Chapter1Rules.TokenGandalf);
                CreateInteriorNode(gameMap, 0, 5, "Ch1_Thorin", Token3DManager.TokenTypes.Circle_Dwarf, Chapter1Rules.TokenThorin, GameNodeTypes.Encounter);
            }
            if (FindNodeById(Chapter1Rules.TokenTerrainFire) == null)
            {
                CreateInteriorNode(gameMap, 0, 1, "Ch1_Terrain_Fire", Token3DManager.TokenTypes.Terrain_Fire, Chapter1Rules.TokenTerrainFire, GameNodeTypes.Terrain);
            }
            if (FindNodeById(Chapter1Rules.TokenTerrainTable) == null)
            {
                CreateInteriorNode(gameMap, 0, 4, "Ch1_Terrain_Table_Hall", Token3DManager.TokenTypes.Terrain_Table, Chapter1Rules.TokenTerrainTable, GameNodeTypes.Terrain);
            }

            // Tabuleiro 1: Cozinha, Despensa e Adega de Bolsao
            if (requiredTasks >= 5 && !State.BomburFeastDone && FindNodeById(Chapter1Rules.TokenBomburFeast) == null)
            {
                CreateInteriorNode(gameMap, 1, 0, "Ch1_BomburFeast", Token3DManager.TokenTypes.Circle_Dwarf, Chapter1Rules.TokenBomburFeast, GameNodeTypes.Encounter);
            }
            if (!State.DespensaDone && FindNodeById(Chapter1Rules.TokenDespensa) == null)
            {
                CreateInteriorNode(gameMap, 1, 4, "Ch1_Despensa", Token3DManager.TokenTypes.Circle_Search, Chapter1Rules.TokenDespensa, GameNodeTypes.Encounter);
            }
            if (!State.DwalinDone && FindNodeById(Chapter1Rules.TokenDwalin) == null)
            {
                CreateInteriorNode(gameMap, 1, 5, "Ch1_DwalinBalin", Token3DManager.TokenTypes.Circle_Dwarf, Chapter1Rules.TokenDwalin, GameNodeTypes.Encounter);
            }
            if (!State.BilboTeaDone && FindNodeById(Chapter1Rules.TokenBilboTea) == null)
            {
                CreateInteriorNode(gameMap, 1, 7, "Ch1_BilboTea", Token3DManager.TokenTypes.Circle_Search, Chapter1Rules.TokenBilboTea, GameNodeTypes.Encounter);
            }
            if (requiredTasks >= 4 && !State.NoriCellarDone && FindNodeById(Chapter1Rules.TokenNoriCellar) == null)
            {
                CreateInteriorNode(gameMap, 1, 8, "Ch1_NoriCellar", Token3DManager.TokenTypes.Circle_Threat, Chapter1Rules.TokenNoriCellar, GameNodeTypes.Threat);
            }
            if (FindNodeById(Chapter1Rules.TokenTerrainTable2) == null)
            {
                CreateInteriorNode(gameMap, 1, 1, "Ch1_Terrain_Table_Kitchen", Token3DManager.TokenTypes.Terrain_Table, Chapter1Rules.TokenTerrainTable2, GameNodeTypes.Terrain);
            }
            if (FindNodeById(Chapter1Rules.TokenTerrainBarrel) == null)
            {
                CreateInteriorNode(gameMap, 1, 2, "Ch1_Terrain_Barrel", Token3DManager.TokenTypes.Terrain_Barrel, Chapter1Rules.TokenTerrainBarrel, GameNodeTypes.Terrain);
            }
        }

        private static void SpawnWagonTokenIfNeeded()
        {
            if (FindNodeById(Chapter1Rules.TokenWagon) != null || State.WagonResolved)
            {
                return;
            }
            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            if (gameMap == null || gameMap.SectionCount == 0)
            {
                return;
            }
            Section startSec = gameMap.GetSection(Chapter1Rules.WagonTileIndex) ?? gameMap.Sections[0];
            if (startSec == null || startSec.TileCount == 0)
            {
                return;
            }
            Tile startTile = startSec.Tiles[0];
            int idx = GetFreeSpaceIndex(startTile, 2);
            GameNode wagon = CreateNodeOnTile(gameMap, startTile, idx, "Ch1Token_Wagon", Token3DManager.TokenTypes.Circle_Search, Chapter1Rules.TokenWagon);
            if (wagon != null)
            {
                RevealedTokenIds.Add(Chapter1Rules.TokenWagon);
                bool showBattle = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;
                wagon.Reveal(true, 0f);
                wagon.gameObject.SetActive(!showBattle);
            }
        }

        private static IEnumerator CoroutineRevealEncounterForSection(int sectionId)
        {
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            EnsurePlanLoaded(gameMap);
            ExteriorTilePlan slot = GetPlanForSection(sectionId);
            if (slot == null)
            {
                yield break;
            }
            Section sec = gameMap != null ? gameMap.GetSection(sectionId) : null;
            Tile tile = (sec != null && sec.TileCount > 0) ? sec.Tiles[0] : null;
            if (tile != null)
            {
                if (slot.TokenId > 0 && !IsExteriorTokenAlreadyDone(slot.TokenId) && FindNodeById(slot.TokenId) == null)
                {
                    CreatePlannedExteriorToken(gameMap, tile, slot.TokenId, slot.Role == ExteriorTileRole.Start ? 1 : 0);
                }
                if (slot.SecondaryTokenId > 0 && !IsExteriorTokenAlreadyDone(slot.SecondaryTokenId) && FindNodeById(slot.SecondaryTokenId) == null)
                {
                    CreatePlannedExteriorToken(gameMap, tile, slot.SecondaryTokenId, slot.Role == ExteriorTileRole.Start ? 2 : 1);
                }
            }
            if (slot.TokenId > 0)
            {
                yield return CoroutineRevealSingleToken(slot.TokenId);
            }
            if (slot.SecondaryTokenId > 0)
            {
                yield return CoroutineRevealSingleToken(slot.SecondaryTokenId);
            }
        }

        private static IEnumerator CoroutineRevealSingleToken(int tokenId)
        {
            if (tokenId <= 0 || IsExteriorTokenAlreadyDone(tokenId))
            {
                yield break;
            }
            GameNode node = FindNodeById(tokenId);
            if (node == null)
            {
                yield break;
            }
            SingletonBehaviour<GameController>.Instance.CurrentCamera.SetSpringEnable(false);
            SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(node.transform.position, 0.5f, 0.55f);
            yield return new WaitForSeconds(0.5f);

            GameViewHighlight highlight = null;
            if (SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                highlight = SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Spawn<GameViewHighlight>(
                    node.transform.position.x, node.transform.position.y, -0.01f, node.transform.rotation);
            }

            RevealedTokenIds.Add(tokenId);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            string placeTemplateKey = GetExteriorPlaceTemplateKey(tokenId);
            string placeFlavor = Localization.Get(GetExteriorPlaceFlavorKey(tokenId), true, 0uL);
            string placeText = string.Format(Localization.Get(placeTemplateKey, true, 0uL), placeFlavor);
            yield return CoroutineShowRawDialogue("CH1_DYNAMIC_PLACE_TOKEN", placeText);

            if (highlight != null && SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Return(highlight.gameObject);
            }
        }

        private static void EnsureFallingNodeSettled(GameNode node)
        {
            if (node == null || node.Token3D == null)
            {
                return;
            }
            Component anim = node.Token3D.GetComponent("Animation");
            if (anim != null)
            {
                PropertyInfo isPlayingProp = anim.GetType().GetProperty("isPlaying", BindingFlags.Instance | BindingFlags.Public);
                if (isPlayingProp != null && (bool)isPlayingProp.GetValue(anim, null))
                {
                    return;
                }
            }
            if (node.Token3D.transform.localPosition.z < -1f)
            {
                node.Token3D.transform.localPosition = Vector3.zero;
            }
        }

        private static string GetLocalizedHeroName(int heroIndex)
        {
            GameData gd = SingletonBehaviour<GameData>.Instance;
            if (gd != null && gd.Players != null && heroIndex >= 0 && heroIndex < gd.Players.Length)
            {
                Hero hero = gd.Players[heroIndex];
                if (hero != null && hero.Model != null && !string.IsNullOrEmpty(hero.Model.NameKey))
                {
                    string localized = Localization.Get(hero.Model.NameKey, true, 0uL);
                    if (!string.IsNullOrEmpty(localized))
                    {
                        return localized;
                    }
                }
            }
            return "Herói " + (heroIndex + 1).ToString();
        }

        private static IEnumerator CoroutineChapter1OpeningTest()
        {
            int pCount = GetPlayerCount();
            int heroIdx = new System.Random(DateTime.Now.GetHashCode() ^ 9901).Next(pCount);
            string heroName = GetLocalizedHeroName(heroIdx);
            string testMsg = string.Format(Localization.Get("CH1_OPENING_ARRIVAL_TEST", true, 0uL), heroName);

            bool passed = false;
            bool done = false;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
            const string dynKey = "CH1_DYNAMIC_OPENING_TEST";
            Localization.ReplaceKey(dynKey, testMsg);
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(dynKey),
                new LocalizationPacket("UI_PASS"),
                new LocalizationPacket("UI_FAIL"),
                default(PopupOptions),
                delegate(bool result)
                {
                    passed = result;
                    done = true;
                    dialog.Close(false, null);
                });
            while (!done || dialog.IsShowingMessage)
            {
                yield return null;
            }

            if (passed)
            {
                string passMsg = string.Format(Localization.Get("CH1_OPENING_ARRIVAL_PASS", true, 0uL), heroName);
                yield return CoroutineShowRawDialogue("CH1_DYNAMIC_OPENING_RESULT", passMsg);
            }
            else
            {
                ApplyThreatDelta(1);
                yield return CoroutineShowDialogue("CH1_OPENING_ARRIVAL_FAIL");
            }
        }

        private static void HideNativeExploreNode(Tile tile)
        {
            if (tile != null && tile.ExploreNode != null)
            {
                tile.ExploreNode.Hide(false);
                tile.ExploreNode.gameObject.SetActive(false);
            }
        }

        private static void DisablePlayMakerFsm(Component comp)
        {
            if (comp == null)
            {
                return;
            }
            Behaviour[] behaviours = comp.GetComponentsInChildren<Behaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Name == "PlayMakerFSM")
                {
                    behaviours[i].enabled = false;
                }
            }
        }

        private static bool IsExteriorTokenAlreadyDone(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenDoor) return State.EnteredBagEnd;
            if (tokenId == Chapter1Rules.TokenMarket) return State.MarketDone;
            if (tokenId == Chapter1Rules.TokenGossipNeighbors) return State.GossipDone;
            if (tokenId == Chapter1Rules.TokenBridgeDwarves) return State.BridgeDwarvesDone;
            if (tokenId == Chapter1Rules.TokenFallenBarrel) return State.HasBarrelBonus;
            if (tokenId == Chapter1Rules.TokenLostDwarf) return State.LostDwarfDone;
            if (tokenId == Chapter1Rules.TokenFenceShortcut) return State.FenceShortcutDone;
            if (tokenId == Chapter1Rules.TokenVillager) return State.VillagerDone;
            if (tokenId == Chapter1Rules.TokenGandalfClue) return State.GandalfClueFound;
            if (tokenId == Chapter1Rules.TokenLobelia) return State.LobeliaDistracted;
            if (tokenId == Chapter1Rules.TokenBasket) return State.HasBasketBonus;
            if (Chapter1Rules.IsExtraExteriorTokenId(tokenId)) return State.IsExtraTokenDone(tokenId);
            return false;
        }

        private static ExteriorTilePlan GetPlanForSection(int sectionId)
        {
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Index == sectionId)
                {
                    return CurrentPlan[i];
                }
            }
            return null;
        }

        private static string GetFlavorKeyForSection(int sectionId)
        {
            ExteriorTilePlan slot = GetPlanForSection(sectionId);
            return slot != null ? slot.FlavorKey : "CH1_TILE_DESC_EXTRA";
        }

        private static void CreateInteriorNode(Map gameMap, int boardIndex, int squareIndex, string nodeName, Token3DManager.TokenTypes tokenType, int uniqueId, GameNodeTypes nodeType)
        {
            if (nodeType != GameNodeTypes.Terrain && !Chapter1Rules.IsValidSpawnedCircleToken((int)tokenType))
            {
                Debug.LogError("[JimeMods.Ch1] Tipo de token circular invalido bloqueado: " + tokenType);
                return;
            }
            Vector3 pos = GetInteriorSquarePosition(boardIndex, squareIndex);
            GameObject go = new GameObject(nodeName);
            go.transform.position = pos;
            go.transform.SetParent(gameMap.transform);

            GameNode node = go.AddComponent<GameNode>();
            node.NodeType = nodeType;
            node.Token3DType = tokenType;
            node.UniqueTokenId = uniqueId;
            InteriorNodes.Add(node);

            bool showBattle = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Type == AdventureTypes.Battleboard;
            go.SetActive(showBattle);
            // dropIn = false impede que o token fique congelado em z = -100f caso a cena/animacao oscile.
            node.Reveal(false, 0f);
            if (node.Token3D != null && node.Token3D.transform.localPosition.z < -1f)
            {
                node.Token3D.transform.localPosition = Vector3.zero;
            }
            if (nodeType == GameNodeTypes.Terrain)
            {
                ApplyInteriorTerrainVisualMode(node);
            }
        }

        private static void ApplyInteriorTerrainVisualMode(GameNode node)
        {
            if (node == null || node.NodeType != GameNodeTypes.Terrain)
            {
                return;
            }
            bool isFull3D = !FFGPlayerPrefs.GetBool("PREF_BB_CLASSIC");
            if (node.Full3DMesh != null)
            {
                node.Full3DMesh.SetActive(isFull3D);
                if (node.Token3D != null)
                {
                    node.Token3D.SetActive(!isFull3D);
                }
                if (isFull3D)
                {
                    Collider existingCol = node.Full3DMesh.GetComponentInChildren<Collider>(true);
                    if (existingCol == null)
                    {
                        BoxCollider bc = node.Full3DMesh.AddComponent<BoxCollider>();
                        bc.size = new Vector3(1.5f, 1.5f, 1.5f);
                    }
                    else
                    {
                        existingCol.enabled = true;
                    }
                }
            }
            else if (node.Token3D != null)
            {
                node.Token3D.SetActive(true);
            }
        }

        private static BBManager FindActiveBattleboardManager()
        {
            GameObject bbObj = GameObject.FindGameObjectWithTag("Battleboard");
            if (bbObj != null)
            {
                BBManager bb = bbObj.GetComponent<BBManager>();
                if (bb != null)
                {
                    return bb;
                }
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                UnityEngine.SceneManagement.Scene s = SceneManager.GetSceneAt(i);
                if (s.name.Equals("BattleBoard_Town", StringComparison.OrdinalIgnoreCase) && s.isLoaded)
                {
                    GameObject[] roots = s.GetRootGameObjects();
                    for (int j = 0; j < roots.Length; j++)
                    {
                        if (roots[j] == null) continue;
                        BBManager found = roots[j].GetComponentInChildren<BBManager>(true);
                        if (found != null)
                        {
                            return found;
                        }
                    }
                }
            }
            return null;
        }

        private static Vector3 GetInteriorSquarePosition(int boardIndex, int squareIndex)
        {
            BBManager bb = FindActiveBattleboardManager();
            if (bb != null)
            {
                BBBoard board = bb.GetBoard(boardIndex);
                if (board != null && board.GroundFlat != null && board.GroundFlat.Length > 0)
                {
                    int idx = Mathf.Clamp(squareIndex, 0, board.GroundFlat.Length - 1);
                    if (board.GroundFlat[idx] != null)
                    {
                        Vector3 p = board.GroundFlat[idx].transform.position;
                        p.z = -0.05f;
                        return p;
                    }
                }
            }
            // Fallback exato baseado nas coordenadas reais de level7 (Board1=0,0 e Board2=+10,0).
            int row = squareIndex / 3;
            int col = squareIndex % 3;
            return new Vector3((col - 1) * 3.33f + 0.01f + boardIndex * 10f, (1 - row) * 3.33f - 0.01f, -0.05f);
        }

        private static BattleboardSettings[] CreateBagEndBoardSettings()
        {
            return new BattleboardSettings[]
            {
                new BattleboardSettings { Skin = BattleboardSkins.Town, RiverCornerFlags = new bool[16] },
                new BattleboardSettings { Skin = BattleboardSkins.Town, RiverCornerFlags = new bool[16] }
            };
        }

        private static void InitializeBattleboardOnce()
        {
            if (BattleboardInitialized)
            {
                return;
            }
            BBManager bb = FindActiveBattleboardManager();
            if (bb == null)
            {
                return;
            }
            AdventureModel advModel = SingletonBehaviour<GameController>.Instance.CurrentAdventure.Model;
            BattleboardSettings[] settings = advModel.BoardSettings;
            if (settings == null || settings.Length < 2)
            {
                settings = CreateBagEndBoardSettings();
                advModel.BoardSettings = settings;
            }
            if (bb.Visuals != null)
            {
                if (bb.Visuals.RightEdge != null && bb.Visuals.RightEdge.Length > 0 && bb.Visuals.RightEdge[0] != null)
                {
                    bb.Visuals.RightEdge[0].SetActive(false);
                }
                if (bb.Visuals.CommonEdges != null && bb.Visuals.CommonEdges.Length > 1 && bb.Visuals.CommonEdges[1] != null)
                {
                    bb.Visuals.CommonEdges[1].SetActive(true);
                }
                if (bb.Visuals.Modular != null && bb.Visuals.Modular.Length > 1 && bb.Visuals.Modular[1] != null)
                {
                    bb.Visuals.Modular[1].SetActive(true);
                }
                if (bb.Visuals.BoardVisualsParent != null && bb.Visuals.BoardVisualsParent.Length > 1 && bb.Visuals.BoardVisualsParent[1] != null)
                {
                    bb.Visuals.BoardVisualsParent[1].SetActive(true);
                }
            }
            bb.Initialize(settings);
            for (int i = 0; i < settings.Length; i++)
            {
                bb.SetBoardSkin(i, settings[i].Skin);
            }
            bb.SetRiverVisibility(false);
            BattleboardInitialized = true;
        }

        private static GameNode CreateNodeOnTile(Map map, Tile tile, int spaceIndex, string name, Token3DManager.TokenTypes tokenType, int uniqueId)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return null;
            }
            if (!Chapter1Rules.IsValidSpawnedCircleToken((int)tokenType))
            {
                Debug.LogError("[JimeMods.Ch1] Tipo de token circular invalido bloqueado no exterior: " + tokenType);
                return null;
            }

            int idx = Mathf.Clamp(spaceIndex, 0, tile.Spaces.Length - 1);
            TileSpace space = tile.Spaces[idx];
            Vector3 pos = space.NodePosition != null ? space.NodePosition.position : space.GetCenterPosition();
            pos.z = -0.05f;

            GameObject go = new GameObject(name);
            go.transform.position = pos;
            go.transform.SetParent(map.transform);

            GameNode node = go.AddComponent<GameNode>();
            node.Space = space;
            bool isThreat = Chapter1Rules.IsExteriorThreatTokenId(uniqueId);
            node.NodeType = isThreat ? GameNodeTypes.Threat : GameNodeTypes.Encounter;
            node.Token3DType = tokenType;
            node.UniqueTokenId = uniqueId;
            if (space.Node == null)
            {
                space.Node = node;
            }
            return node;
        }

        private static bool TryAttachCandidateTile(Tile candidate, TileBucket bucket, Map map, int placedCount, int targetCount, HashSet<int> usedTileHashes, System.Random rng)
        {
            int hashId = candidate.Model.HashId;
            int otherHashId = candidate.Model.OtherSideHashId;
            if (usedTileHashes.Contains(hashId) || (otherHashId != 0 && usedTileHashes.Contains(otherHashId)))
            {
                return false;
            }

            Tile tile = bucket.RemoveTile(hashId);
            if (tile == null)
            {
                return false;
            }

            tile.Reset();
            tile.CalculateLocalOutsideEdges();

            // Invariante critica (docs/reference/hybrid-maps.md): Section em GameObject pai separado do Tile.
            GameObject sectionGo = new GameObject("Section_" + placedCount);
            sectionGo.transform.SetParent(map.transform, false);
            sectionGo.transform.localPosition = Vector3.zero;
            sectionGo.transform.localRotation = Quaternion.identity;
            Section section = sectionGo.AddComponent<Section>();
            section.Id = placedCount;
            section.LocalRotations = 0;
            section.Tiles = new List<Tile>(1);

            bool attached = false;
            tile.transform.SetParent(sectionGo.transform, false);
            tile.transform.localPosition = Vector3.zero;
            tile.transform.localRotation = Quaternion.identity;
            if (placedCount == 0)
            {
                HexCoordinates zeroHex = tile.GetHex(HexCube.zero, false) ?? (tile.Hexes != null && tile.Hexes.Length > 0 ? tile.Hexes[0] : null);
                if (zeroHex != null)
                {
                    tile.transform.localPosition = -tile.transform.InverseTransformPoint(zeroHex.transform.position);
                }
                section.Add(tile);
                section.CalculateLocalOutsideEdges();
                attached = true;
            }
            else
            {
                section.Add(tile);
                section.CalculateLocalOutsideEdges();
                List<Section> preferredTargets = BuildPreferredTargetSections(map, placedCount);
                attached = TrySnapSectionToMap(section, tile, map, preferredTargets, rng);
            }

            if (!attached)
            {
                section.Remove(tile);
                tile.Reset();
                bucket.ResetTransform(tile);
                bucket.Return(hashId);
                UnityEngine.Object.Destroy(sectionGo);
                return false;
            }

            MarkSectionBoundsDirty(section);
            DisablePlayMakerFsm(tile.ExploreNode);
            map.Add(section);
            ExteriorSections.Add(section);
            usedTileHashes.Add(hashId);
            if (otherHashId != 0)
            {
                usedTileHashes.Add(otherHashId);
            }
            return true;
        }

        private static string[] ExtractSectionTileIds(Map map)
        {
            string[] ids = new string[map.SectionCount];
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                if (sec != null && sec.TileCount > 0 && sec.Tiles[0] != null && sec.Tiles[0].Model != null)
                {
                    ids[i] = sec.Tiles[0].Model.Id;
                }
                else
                {
                    ids[i] = string.Empty;
                }
            }
            return ids;
        }

        private static void CreatePlannedExteriorToken(Map map, Tile tile, int tokenId, int preferredSpace)
        {
            if (tokenId <= 0)
            {
                return;
            }
            int spaceIdx = GetFreeSpaceIndex(tile, preferredSpace);
            Token3DManager.TokenTypes tType = GetExteriorTokenType(tokenId);
            if (!Chapter1Rules.IsValidSpawnedCircleToken((int)tType))
            {
                return;
            }
            GameNode encNode = CreateNodeOnTile(map, tile, spaceIdx, "Ch1Token_" + tokenId, tType, tokenId);
            if (encNode != null)
            {
                encNode.Hide(false);
                encNode.gameObject.SetActive(false);
            }
        }

        private static void EnsureSavedExteriorToken(Map gameMap, Tile tile, int tokenId, int preferredSpace)
        {
            if (tokenId <= 0 || IsExteriorTokenAlreadyDone(tokenId))
            {
                return;
            }
            if (FindNodeById(tokenId) == null)
            {
                int spaceIdx = GetFreeSpaceIndex(tile, preferredSpace);
                Token3DManager.TokenTypes tType = GetExteriorTokenType(tokenId);
                if (Chapter1Rules.IsValidSpawnedCircleToken((int)tType))
                {
                    GameNode node = CreateNodeOnTile(gameMap, tile, spaceIdx, "Ch1Token_" + tokenId, tType, tokenId);
                    if (node != null)
                    {
                        RevealedTokenIds.Add(tokenId);
                        node.gameObject.SetActive(true);
                        node.Reveal(false, 0f);
                    }
                }
            }
            else
            {
                RevealedTokenIds.Add(tokenId);
            }
        }

        private static List<Section> BuildPreferredTargetSections(Map map, int placedCount)
        {
            List<Section> targets = new List<Section>(map.SectionCount);
            if (placedCount <= 2)
            {
                // Primeiros 2 tiles vizinhos conectam direto em Section_0 (igual campanhas oficiais).
                Section startSec = map.GetSection(0);
                if (startSec != null)
                {
                    targets.Add(startSec);
                }
                for (int i = map.SectionCount - 1; i >= 1; i--)
                {
                    targets.Add(map.Sections[i]);
                }
            }
            else
            {
                // Demais tiles se expandem a partir dos mais recentes/distantes ate Bolsao.
                for (int i = map.SectionCount - 1; i >= 0; i--)
                {
                    targets.Add(map.Sections[i]);
                }
            }
            return targets;
        }

        private static void ShuffleTiles(List<Tile> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Tile tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static bool TryAttachSpreadToStart(Tile candidate, TileBucket bucket, Map map, int placedCount, HashSet<int> usedTileHashes, List<Vector3> existingRootCenters, System.Random rng, out Vector3 placedCenter)
        {
            placedCenter = Vector3.zero;
            if (candidate == null || candidate.Model == null || map.SectionCount == 0) return false;
            int hashId = candidate.Model.HashId;
            int otherHashId = candidate.Model.OtherSideHashId;
            if (usedTileHashes.Contains(hashId) || (otherHashId != 0 && usedTileHashes.Contains(otherHashId))) return false;

            Tile tile = bucket.RemoveTile(hashId);
            if (tile == null) return false;
            tile.Reset();
            tile.CalculateLocalOutsideEdges();

            GameObject sectionGo = new GameObject("Section_" + placedCount);
            sectionGo.transform.SetParent(map.transform, false);
            sectionGo.transform.localPosition = Vector3.zero;
            sectionGo.transform.localRotation = Quaternion.identity;
            Section section = sectionGo.AddComponent<Section>();
            section.Id = placedCount;
            section.LocalRotations = 0;
            section.Tiles = new List<Tile>(1);
            tile.transform.SetParent(sectionGo.transform, false);
            tile.transform.localPosition = Vector3.zero;
            tile.transform.localRotation = Quaternion.identity;
            section.Add(tile);
            section.CalculateLocalOutsideEdges();

            Section startSec = map.GetSection(0);
            bool hasBest = false;
            float bestScore = float.NegativeInfinity;
            EdgeData bestTargetEd = default(EdgeData);
            EdgeData bestLocalEd = default(EdgeData);

            EdgeData[] localEdges = section.LocalOutsideEdges;
            if (startSec != null && startSec.LocalOutsideEdges != null && localEdges != null)
            {
                for (int te = 0; te < startSec.LocalOutsideEdges.Length; te++)
                {
                    EdgeData targetEd = startSec.LocalOutsideEdges[te];
                    HexCoordinates targetHex = startSec.GetHex(targetEd.TileId, targetEd.Coords, false);
                    if (targetHex == null || targetHex.Tile == null) continue;
                    Edge targetEdge = targetHex.Tile.GetEdge(targetEd.Coords, targetEd.DirectionIndex, false);
                    if (targetEdge == null || !targetEdge.IsConnectableEdge) continue;

                    for (int le = 0; le < localEdges.Length; le++)
                    {
                        EdgeData localEd = localEdges[le];
                        HexCoordinates localHex = section.GetHex(localEd.TileId, localEd.Coords, false);
                        if (localHex == null || localHex.Tile == null) continue;
                        Edge localEdge = localHex.Tile.GetEdge(localEd.Coords, localEd.DirectionIndex, false);
                        if (localEdge == null || !localEdge.IsConnectableEdge || !Edge.IsConnection(localEdge, targetEdge)) continue;

                        ResetSectionForSnap(section, tile);
                        section.SnapTo(localHex, localEd.DirectionIndex, targetHex, targetEd.DirectionIndex);
                        if (OverlapsAnySection(section, map) || !AllTouchingEdgesCanMatch(section, map)) continue;

                        Vector3 center = ComputeLiveTileCenter(tile);
                        float score;
                        if (existingRootCenters == null || existingRootCenters.Count == 0)
                        {
                            score = (float)rng.NextDouble();
                        }
                        else
                        {
                            float minDist = float.MaxValue;
                            for (int r = 0; r < existingRootCenters.Count; r++)
                            {
                                float d = Vector3.Distance(center, existingRootCenters[r]);
                                if (d < minDist) minDist = d;
                            }
                            score = minDist + (float)rng.NextDouble() * 0.25f;
                        }
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestTargetEd = targetEd;
                            bestLocalEd = localEd;
                            hasBest = true;
                        }
                    }
                }
            }

            if (hasBest)
            {
                HexCoordinates tHex = startSec.GetHex(bestTargetEd.TileId, bestTargetEd.Coords, false);
                HexCoordinates lHex = section.GetHex(bestLocalEd.TileId, bestLocalEd.Coords, false);
                ResetSectionForSnap(section, tile);
                section.SnapTo(lHex, bestLocalEd.DirectionIndex, tHex, bestTargetEd.DirectionIndex);
                MarkSectionBoundsDirty(section);
                placedCenter = ComputeLiveTileCenter(tile);
                DisablePlayMakerFsm(tile.ExploreNode);
                map.Add(section);
                ExteriorSections.Add(section);
                usedTileHashes.Add(hashId);
                if (otherHashId != 0) usedTileHashes.Add(otherHashId);
                return true;
            }

            section.Remove(tile);
            tile.Reset();
            bucket.ResetTransform(tile);
            bucket.Return(hashId);
            UnityEngine.Object.Destroy(sectionGo);
            return false;
        }

        private static bool TryAttachScoredToTargets(Tile candidate, TileBucket bucket, Map map, int placedCount, HashSet<int> usedTileHashes, List<Section> targets, Vector3 startCenter, Vector3 branchAxis, List<Vector3> rootCenters, int targetBranch, System.Random rng)
        {
            if (candidate == null || candidate.Model == null || targets == null || targets.Count == 0) return false;
            int hashId = candidate.Model.HashId;
            int otherHashId = candidate.Model.OtherSideHashId;
            if (usedTileHashes.Contains(hashId) || (otherHashId != 0 && usedTileHashes.Contains(otherHashId))) return false;

            Tile tile = bucket.RemoveTile(hashId);
            if (tile == null) return false;
            tile.Reset();
            tile.CalculateLocalOutsideEdges();

            GameObject sectionGo = new GameObject("Section_" + placedCount);
            sectionGo.transform.SetParent(map.transform, false);
            sectionGo.transform.localPosition = Vector3.zero;
            sectionGo.transform.localRotation = Quaternion.identity;
            Section section = sectionGo.AddComponent<Section>();
            section.Id = placedCount;
            section.LocalRotations = 0;
            section.Tiles = new List<Tile>(1);
            tile.transform.SetParent(sectionGo.transform, false);
            tile.transform.localPosition = Vector3.zero;
            tile.transform.localRotation = Quaternion.identity;
            section.Add(tile);
            section.CalculateLocalOutsideEdges();

            bool hasBest = false;
            float bestScore = float.NegativeInfinity;
            Section bestTarget = null;
            EdgeData bestTargetEd = default(EdgeData);
            EdgeData bestLocalEd = default(EdgeData);

            EdgeData[] localEdges = section.LocalOutsideEdges;
            if (localEdges != null && localEdges.Length > 0)
            {
                for (int t = 0; t < targets.Count; t++)
                {
                    Section target = targets[t];
                    if (target == null || target.LocalOutsideEdges == null || target.LocalOutsideEdges.Length == 0) continue;

                    for (int te = 0; te < target.LocalOutsideEdges.Length; te++)
                    {
                        EdgeData targetEd = target.LocalOutsideEdges[te];
                        HexCoordinates targetHex = target.GetHex(targetEd.TileId, targetEd.Coords, false);
                        if (targetHex == null || targetHex.Tile == null) continue;
                        Edge targetEdge = targetHex.Tile.GetEdge(targetEd.Coords, targetEd.DirectionIndex, false);
                        if (targetEdge == null || !targetEdge.IsConnectableEdge) continue;

                        for (int le = 0; le < localEdges.Length; le++)
                        {
                            EdgeData localEd = localEdges[le];
                            HexCoordinates localHex = section.GetHex(localEd.TileId, localEd.Coords, false);
                            if (localHex == null || localHex.Tile == null) continue;
                            Edge localEdge = localHex.Tile.GetEdge(localEd.Coords, localEd.DirectionIndex, false);
                            if (localEdge == null || !localEdge.IsConnectableEdge || !Edge.IsConnection(localEdge, targetEdge)) continue;

                            ResetSectionForSnap(section, tile);
                            section.SnapTo(localHex, localEd.DirectionIndex, targetHex, targetEd.DirectionIndex);
                            if (OverlapsAnySection(section, map) || !AllTouchingEdgesCanMatch(section, map)) continue;

                            Vector3 center = ComputeLiveTileCenter(tile);
                            Vector3 delta = center - startCenter;
                            float distFromStart = delta.magnitude;
                            Vector3 dirFromStart = distFromStart > 0.001f ? delta / distFromStart : branchAxis;
                            float minDistOther = 0f;
                            if (rootCenters != null && rootCenters.Count > 1)
                            {
                                minDistOther = float.MaxValue;
                                for (int r = 0; r < rootCenters.Count; r++)
                                {
                                    if (r == targetBranch) continue;
                                    float d = Vector3.Distance(center, rootCenters[r]);
                                    if (d < minDistOther) minDistOther = d;
                                }
                                if (minDistOther == float.MaxValue) minDistOther = 0f;
                            }
                            float score = Vector3.Dot(dirFromStart, branchAxis) * 3.0f
                                        + distFromStart * 0.35f
                                        + minDistOther * 0.25f
                                        + (float)rng.NextDouble() * 0.45f;
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestTarget = target;
                                bestTargetEd = targetEd;
                                bestLocalEd = localEd;
                                hasBest = true;
                            }
                        }
                    }
                }
            }

            if (hasBest && bestTarget != null)
            {
                HexCoordinates tHex = bestTarget.GetHex(bestTargetEd.TileId, bestTargetEd.Coords, false);
                HexCoordinates lHex = section.GetHex(bestLocalEd.TileId, bestLocalEd.Coords, false);
                ResetSectionForSnap(section, tile);
                section.SnapTo(lHex, bestLocalEd.DirectionIndex, tHex, bestTargetEd.DirectionIndex);
                MarkSectionBoundsDirty(section);
                DisablePlayMakerFsm(tile.ExploreNode);
                map.Add(section);
                ExteriorSections.Add(section);
                usedTileHashes.Add(hashId);
                if (otherHashId != 0) usedTileHashes.Add(otherHashId);
                return true;
            }

            section.Remove(tile);
            tile.Reset();
            bucket.ResetTransform(tile);
            bucket.Return(hashId);
            UnityEngine.Object.Destroy(sectionGo);
            return false;
        }

        private static List<Section> BuildBranchFarthestTargets(Map map, Dictionary<int, int> sectionBranch, int branchIndex)
        {
            CalculateConnectedSpaces(map);
            int[] dists = ComputeSectionBfsDistances(map, 0);
            List<Section> list = new List<Section>(map.SectionCount);
            for (int i = 1; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                int br;
                if (sec != null && sectionBranch.TryGetValue(sec.Id, out br) && br == branchIndex)
                {
                    list.Add(sec);
                }
            }
            list.Sort(delegate(Section a, Section b)
            {
                int da = (a != null && a.Id >= 0 && a.Id < dists.Length) ? dists[a.Id] : -1;
                int db = (b != null && b.Id >= 0 && b.Id < dists.Length) ? dists[b.Id] : -1;
                return db.CompareTo(da);
            });
            return list;
        }

        private static List<Section> BuildFarthestTargetSections(Map map)
        {
            CalculateConnectedSpaces(map);
            int[] dists = ComputeSectionBfsDistances(map, 0);
            List<Section> list = new List<Section>(map.Sections);
            list.Sort(delegate(Section a, Section b)
            {
                int da = (a != null && a.Id >= 0 && a.Id < dists.Length) ? dists[a.Id] : -1;
                int db = (b != null && b.Id >= 0 && b.Id < dists.Length) ? dists[b.Id] : -1;
                return db.CompareTo(da);
            });
            return list;
        }

        private static List<Section> BuildNonStartFallbackTargets(Map map)
        {
            CalculateConnectedSpaces(map);
            int[] dists = ComputeSectionBfsDistances(map, 0);
            List<Section> list = new List<Section>(map.SectionCount);
            for (int i = 1; i < map.SectionCount; i++)
            {
                if (map.Sections[i] != null) list.Add(map.Sections[i]);
            }
            list.Sort(delegate(Section a, Section b)
            {
                int da = (a != null && a.Id >= 0 && a.Id < dists.Length) ? dists[a.Id] : -1;
                int db = (b != null && b.Id >= 0 && b.Id < dists.Length) ? dists[b.Id] : -1;
                return db.CompareTo(da);
            });
            return list;
        }

        private static int ResolveBranchOfClosestNeighbor(Map map, int sectionId, Dictionary<int, int> sectionBranch, int fallbackBranch)
        {
            CalculateConnectedSpaces(map);
            Section sec = map.GetSection(sectionId);
            if (sec != null && sec.TileCount > 0)
            {
                int[] adj = GetAdjacentSectionIds(sec.Tiles[0]);
                for (int i = 0; i < adj.Length; i++)
                {
                    int br;
                    if (sectionBranch.TryGetValue(adj[i], out br))
                    {
                        return br;
                    }
                }
            }
            return fallbackBranch;
        }

        private static string DescribeBranchSizes(Dictionary<int, int> sectionBranch, int branchCount)
        {
            if (branchCount <= 0) return "0";
            int[] counts = new int[branchCount];
            foreach (KeyValuePair<int, int> kv in sectionBranch)
            {
                if (kv.Value >= 0 && kv.Value < branchCount)
                {
                    counts[kv.Value]++;
                }
            }
            string[] parts = new string[branchCount];
            for (int i = 0; i < branchCount; i++)
            {
                parts[i] = counts[i].ToString();
            }
            return string.Join("/", parts);
        }

        private static int[] ComputeSectionBfsParents(Map map, int startSectionId)
        {
            int count = map != null ? map.SectionCount : 0;
            int[] parent = new int[count];
            bool[] visited = new bool[count];
            for (int i = 0; i < count; i++) parent[i] = -1;
            if (map == null || startSectionId < 0 || startSectionId >= count) return parent;
            Queue<int> queue = new Queue<int>();
            visited[startSectionId] = true;
            queue.Enqueue(startSectionId);
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                Section sec = map.GetSection(cur);
                if (sec == null || sec.TileCount == 0) continue;
                int[] adj = GetAdjacentSectionIds(sec.Tiles[0]);
                for (int i = 0; i < adj.Length; i++)
                {
                    int nb = adj[i];
                    if (nb >= 0 && nb < count && !visited[nb])
                    {
                        visited[nb] = true;
                        parent[nb] = cur;
                        queue.Enqueue(nb);
                    }
                }
            }
            return parent;
        }

        private static IEnumerator CoroutineShowDirectionalLandmarkHintIfApplicable(int originSecId, int tokenId, EncounterResolution res)
        {
            if (res == null || !res.Passed || State.EnteredBagEnd || State.BagEndSectionId < 0 || State.IsSectionExplored(State.BagEndSectionId))
            {
                yield break;
            }
            bool isHintEncounter =
                (tokenId == Chapter1Rules.TokenMarket && res.LoreDelta > 0) ||
                (tokenId == Chapter1Rules.TokenVillager && res.LoreDelta > 0) ||
                tokenId == Chapter1Rules.TokenLostDwarf ||
                tokenId == Chapter1Rules.TokenStreamFootprints ||
                tokenId == Chapter1Rules.TokenLakesideFisherman;
            if (!isHintEncounter)
            {
                yield break;
            }

            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            if (gameMap == null)
            {
                yield break;
            }
            CalculateConnectedSpaces(gameMap);
            int[] parents = ComputeSectionBfsParents(gameMap, originSecId);
            int nextLandmarkSec = MapTopologyRules.FindNextLandmarkSectionOnPath(parents, originSecId, State.BagEndSectionId);
            if (nextLandmarkSec < 0)
            {
                yield return CoroutineShowDialogue("CH1_HINT_NEAR_BAG_END");
                yield break;
            }

            Section lmSec = gameMap.GetSection(nextLandmarkSec);
            string tileId = (lmSec != null && lmSec.TileCount > 0 && lmSec.Tiles[0] != null && lmSec.Tiles[0].Model != null)
                ? lmSec.Tiles[0].Model.Id
                : string.Empty;
            string phrase = MapTopologyRules.GetLandmarkPhraseForTileId(tileId, Chapter1Rules.AdventureId);
            string formatted = string.Format(Localization.Get("CH1_HINT_LANDMARK_FMT", true, 0uL), phrase);
            yield return CoroutineShowRawDialogue("CH1_DYNAMIC_DIRECTION_HINT", formatted);
        }

        private static bool TrySnapSectionToMap(Section newSection, Tile newTile, Map map, List<Section> preferredTargets, System.Random rng)
        {
            EdgeData[] localEdges = newSection.LocalOutsideEdges;
            if (localEdges == null || localEdges.Length == 0 || newTile == null)
            {
                return false;
            }

            for (int t = 0; t < preferredTargets.Count; t++)
            {
                Section target = preferredTargets[t];
                if (target == null || target.LocalOutsideEdges == null || target.LocalOutsideEdges.Length == 0)
                {
                    continue;
                }

                int startTarget = rng.Next(target.LocalOutsideEdges.Length);
                for (int te = 0; te < target.LocalOutsideEdges.Length; te++)
                {
                    EdgeData targetEdgeData = target.LocalOutsideEdges[(startTarget + te) % target.LocalOutsideEdges.Length];
                    HexCoordinates targetHex = target.GetHex(targetEdgeData.TileId, targetEdgeData.Coords, false);
                    if (targetHex == null || targetHex.Tile == null)
                    {
                        continue;
                    }
                    Edge targetEdge = targetHex.Tile.GetEdge(targetEdgeData.Coords, targetEdgeData.DirectionIndex, false);
                    if (targetEdge == null || !targetEdge.IsConnectableEdge)
                    {
                        continue;
                    }

                    int startLocal = rng.Next(localEdges.Length);
                    for (int le = 0; le < localEdges.Length; le++)
                    {
                        EdgeData localEdgeData = localEdges[(startLocal + le) % localEdges.Length];
                        HexCoordinates localHex = newSection.GetHex(localEdgeData.TileId, localEdgeData.Coords, false);
                        if (localHex == null || localHex.Tile == null)
                        {
                            continue;
                        }
                        Edge localEdge = localHex.Tile.GetEdge(localEdgeData.Coords, localEdgeData.DirectionIndex, false);
                        if (localEdge == null || !localEdge.IsConnectableEdge || !Edge.IsConnection(localEdge, targetEdge))
                        {
                            continue;
                        }

                        // Reseta transform e GlobalCoords ANTES de cada tentativa para evitar deriva acumulada.
                        ResetSectionForSnap(newSection, newTile);
                        newSection.SnapTo(localHex, localEdgeData.DirectionIndex, targetHex, targetEdgeData.DirectionIndex);

                        if (!OverlapsAnySection(newSection, map) && AllTouchingEdgesCanMatch(newSection, map))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private static void MarkTileBoundsDirty(Tile tile)
        {
            if (tile != null && TileBoundsDirtyField != null)
            {
                TileBoundsDirtyField.SetValue(tile, true);
            }
        }

        private static void MarkSectionBoundsDirty(Section section)
        {
            if (section == null)
            {
                return;
            }
            if (SectionBoundsDirtyField != null)
            {
                SectionBoundsDirtyField.SetValue(section, true);
            }
            if (section.Tiles != null)
            {
                for (int i = 0; i < section.Tiles.Count; i++)
                {
                    MarkTileBoundsDirty(section.Tiles[i]);
                }
            }
        }

        private static Vector3 ComputeLiveTileCenter(Tile tile)
        {
            if (tile == null)
            {
                return Vector3.zero;
            }
            if (tile.Hexes != null && tile.Hexes.Length > 0)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < tile.Hexes.Length; i++)
                {
                    if (tile.Hexes[i] != null)
                    {
                        sum += tile.Hexes[i].transform.position;
                        count++;
                    }
                }
                if (count > 0)
                {
                    return sum / count;
                }
            }
            return tile.transform.position;
        }

        private static void RefreshAllMapBounds(Map map)
        {
            if (map == null || map.Sections == null)
            {
                return;
            }
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                if (sec == null) continue;
                MarkSectionBoundsDirty(sec);
                if (sec.Tiles != null)
                {
                    for (int t = 0; t < sec.TileCount; t++)
                    {
                        Tile tile = sec.Tiles[t];
                        if (tile != null)
                        {
                            Bounds _ = tile.Bounds;
                        }
                    }
                }
            }
        }

        private static void ResetSectionForSnap(Section section, Tile tile)
        {
            section.LocalRotations = 0;
            section.transform.localPosition = Vector3.zero;
            section.transform.localRotation = Quaternion.identity;
            tile.LocalRotations = 0;
            tile.transform.localRotation = Quaternion.identity;
            if (tile.Hexes != null)
            {
                for (int h = 0; h < tile.Hexes.Length; h++)
                {
                    if (tile.Hexes[h] != null)
                    {
                        tile.Hexes[h].GlobalCoords = tile.Hexes[h].TileCoords;
                    }
                }
            }
            MarkSectionBoundsDirty(section);
        }

        private static bool AllTouchingEdgesCanMatch(Section candidate, Map map)
        {
            EdgeData[] localOutsideEdges = candidate.LocalOutsideEdges;
            if (localOutsideEdges == null)
            {
                return true;
            }
            for (int i = 0; i < localOutsideEdges.Length; i++)
            {
                EdgeData ed = localOutsideEdges[i];
                HexCoordinates hexA = candidate.GetHex(ed.TileId, ed.Coords, false);
                if (hexA == null || hexA.Tile == null)
                {
                    continue;
                }
                int rotA = hexA.Tile.GetRotationIntervals(false);
                int globalDirA = HexMath.RotateDirection(ed.DirectionIndex, rotA);
                HexCube neighborCube = HexMath.GetCubeNeighbor(hexA.GlobalCoords, globalDirA);
                HexCoordinates hexB = map.GetHex(neighborCube, true);
                if (hexB == null || hexB.Tile == null)
                {
                    continue;
                }
                int globalDirB = HexMath.FlipDirection(globalDirA);
                Edge edgeA = hexA.Tile.GetEdge(hexA.GlobalCoords, globalDirA, true);
                Edge edgeB = hexB.Tile.GetEdge(hexB.GlobalCoords, globalDirB, true);
                if (!Edge.CanMatch(edgeA, edgeB))
                {
                    return false;
                }
            }
            return true;
        }

        private static void CalculateConnectedSpaces(Map map)
        {
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                for (int j = 0; j < sec.TileCount; j++)
                {
                    Tile tile = sec.Tiles[j];
                    if (tile.Spaces == null) continue;
                    for (int s = 0; s < tile.Spaces.Length; s++)
                    {
                        if (tile.Spaces[s] == null) continue;
                        if (tile.Spaces[s].ConnectedSpaces == null)
                        {
                            tile.Spaces[s].ConnectedSpaces = new List<TileSpace>(8);
                        }
                        else
                        {
                            tile.Spaces[s].ConnectedSpaces.Clear();
                        }
                    }
                }
            }

            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                for (int j = 0; j < sec.TileCount; j++)
                {
                    Tile tile = sec.Tiles[j];
                    if (tile.Hexes == null) continue;
                    for (int k = 0; k < tile.Hexes.Length; k++)
                    {
                        HexCoordinates hexA = tile.Hexes[k];
                        if (hexA == null || hexA.Space == null) continue;
                        for (int dir = 0; dir < 6; dir++)
                        {
                            HexCube cubeNeighbor = HexMath.GetCubeNeighbor(hexA.GlobalCoords, dir);
                            HexCoordinates hexB = map.GetHex(cubeNeighbor, true);
                            if (hexB == null || hexB.Space == null || hexA.Space == hexB.Space)
                            {
                                continue;
                            }
                            Edge edgeA = tile.GetEdge(hexA.GlobalCoords, dir, true);
                            Edge edgeB = hexB.Tile.GetEdge(hexB.GlobalCoords, HexMath.FlipDirection(dir), true);
                            if (Edge.IsConnection(edgeA, edgeB))
                            {
                                if (!hexA.Space.ConnectedSpaces.Contains(hexB.Space))
                                {
                                    hexA.Space.ConnectedSpaces.Add(hexB.Space);
                                }
                                if (!hexB.Space.ConnectedSpaces.Contains(hexA.Space))
                                {
                                    hexB.Space.ConnectedSpaces.Add(hexA.Space);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static int[] ComputeSectionBfsDistances(Map map, int startSectionId)
        {
            int count = map.SectionCount;
            int[] dist = new int[count];
            for (int i = 0; i < count; i++)
            {
                dist[i] = -1;
            }
            if (startSectionId < 0 || startSectionId >= count)
            {
                return dist;
            }
            Queue<int> queue = new Queue<int>();
            dist[startSectionId] = 0;
            queue.Enqueue(startSectionId);
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                Section sec = map.GetSection(cur);
                if (sec == null || sec.TileCount == 0)
                {
                    continue;
                }
                int[] adj = GetAdjacentSectionIds(sec.Tiles[0]);
                for (int i = 0; i < adj.Length; i++)
                {
                    int nb = adj[i];
                    if (nb >= 0 && nb < count && dist[nb] < 0)
                    {
                        dist[nb] = dist[cur] + 1;
                        queue.Enqueue(nb);
                    }
                }
            }
            return dist;
        }

        private static int[] GetAdjacentSectionIds(Tile tile)
        {
            List<int> result = new List<int>(6);
            if (tile == null || tile.Spaces == null || tile.Section == null)
            {
                return result.ToArray();
            }
            int ownId = tile.Section.Id;
            for (int i = 0; i < tile.Spaces.Length; i++)
            {
                TileSpace sp = tile.Spaces[i];
                if (sp == null || sp.ConnectedSpaces == null)
                {
                    continue;
                }
                for (int k = 0; k < sp.ConnectedSpaces.Count; k++)
                {
                    TileSpace nb = sp.ConnectedSpaces[k];
                    if (nb != null && nb.Tile != null && nb.Tile.Section != null)
                    {
                        int nbId = nb.Tile.Section.Id;
                        if (nbId != ownId && !result.Contains(nbId))
                        {
                            result.Add(nbId);
                        }
                    }
                }
            }
            return result.ToArray();
        }

        private static void UpdateExteriorGlobalBounds(Map map)
        {
            if (map == null || !SingletonBehaviour<MapTileManager>.IsInitialized)
            {
                return;
            }
            List<Tile> visibleTiles = new List<Tile>(map.SectionCount);
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                if (sec == null || sec.Tiles == null) continue;
                for (int t = 0; t < sec.TileCount; t++)
                {
                    if (sec.Tiles[t] != null && State.IsSectionRevealed(sec.Id))
                    {
                        visibleTiles.Add(sec.Tiles[t]);
                    }
                }
            }
            if (visibleTiles.Count > 0)
            {
                Bounds b = MapTileManager.CalculateBounds(visibleTiles);
                SingletonBehaviour<MapTileManager>.Instance.SetGlobalBounds(b);
                SingletonBehaviour<MapTileManager>.Instance.SetVisibleBounds(b);
            }
        }

        private static bool OverlapsAnySection(Section candidate, Map map)
        {
            for (int i = 0; i < map.SectionCount; i++)
            {
                if (candidate.Overlaps(map.Sections[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static TileBucket GetStandardTilesBucket()
        {
            GameObject go = GameObject.FindGameObjectWithTag("StandardTiles");
            return go != null ? go.GetComponent<TileBucket>() : null;
        }

        private static List<Tile> CollectOwnedShireCandidates(TileBucket bucket, int targetCount)
        {
            List<Tile> chosen = new List<Tile>();
            if (bucket == null || bucket.Tiles == null)
            {
                return chosen;
            }

            Dictionary<string, Tile> byId = new Dictionary<string, Tile>(StringComparer.Ordinal);
            for (int i = 0; i < bucket.Tiles.Length; i++)
            {
                Tile t = bucket.Tiles[i];
                if (t == null || t.Model == null || string.IsNullOrEmpty(t.Model.Id))
                {
                    continue;
                }
                if (!Chapter1Rules.IsShireSafeTileId(t.Model.Id))
                {
                    continue;
                }
                if (UserCollectionManager.GetTile(t.Model.Id, ownedOnly: true) == null)
                {
                    continue;
                }
                if (!byId.ContainsKey(t.Model.Id))
                {
                    byId[t.Model.Id] = t;
                }
            }

            string[] coreIds = Chapter1Rules.ShireCoreTileIds;
            for (int i = 0; i < coreIds.Length; i++)
            {
                Tile match;
                if (byId.TryGetValue(coreIds[i], out match) && !chosen.Contains(match))
                {
                    chosen.Add(match);
                }
            }

            // Para 7..11 tiles (3..7 jogadores), adiciona apenas extras rurais da lista branca.
            string[] extraIds = Chapter1Rules.ShireExtraTileIds;
            for (int i = 0; i < extraIds.Length; i++)
            {
                Tile match;
                if (byId.TryGetValue(extraIds[i], out match) && !chosen.Contains(match))
                {
                    chosen.Add(match);
                }
            }

            return chosen;
        }

        private static int GetFreeSpaceIndex(Tile tile, int preferredIndex)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return 0;
            }
            int idx = Mathf.Clamp(preferredIndex, 0, tile.Spaces.Length - 1);
            if (tile.Spaces[idx] != null && tile.Spaces[idx].Node == null)
            {
                return idx;
            }
            for (int i = 0; i < tile.Spaces.Length; i++)
            {
                if (tile.Spaces[i] != null && tile.Spaces[i].Node == null)
                {
                    return i;
                }
            }
            return idx;
        }

        private static Token3DManager.TokenTypes GetExteriorTokenType(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenVillager ||
                tokenId == Chapter1Rules.TokenMarket ||
                tokenId == Chapter1Rules.TokenFlowerPicnic ||
                tokenId == Chapter1Rules.TokenCabinChimney ||
                tokenId == Chapter1Rules.TokenLakesideFisherman) return Token3DManager.TokenTypes.Circle_Hobbit;
            if (tokenId == Chapter1Rules.TokenLostDwarf || tokenId == Chapter1Rules.TokenCreekDwarf) return Token3DManager.TokenTypes.Circle_Dwarf;
            if (Chapter1Rules.IsExteriorThreatTokenId(tokenId)) return Token3DManager.TokenTypes.Circle_Threat;
            return Token3DManager.TokenTypes.Circle_Search;
        }

        private static string GetExteriorPlaceTemplateKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenVillager ||
                tokenId == Chapter1Rules.TokenMarket ||
                tokenId == Chapter1Rules.TokenLostDwarf ||
                tokenId == Chapter1Rules.TokenFlowerPicnic ||
                tokenId == Chapter1Rules.TokenCabinChimney ||
                tokenId == Chapter1Rules.TokenCreekDwarf ||
                tokenId == Chapter1Rules.TokenLakesideFisherman) return "PLACE_PERSON";
            if (Chapter1Rules.IsExteriorThreatTokenId(tokenId)) return "PLACE_THREAT";
            return "PLACE_SEARCH";
        }

        private static string GetExteriorPlaceFlavorKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenMarket) return "CH1_MARKET_PLACE";
            if (tokenId == Chapter1Rules.TokenGossipNeighbors) return "CH1_GOSSIP_PLACE";
            if (tokenId == Chapter1Rules.TokenBridgeDwarves) return "CH1_BRIDGE_DWARVES_PLACE";
            if (tokenId == Chapter1Rules.TokenFallenBarrel) return "CH1_BARREL_PLACE";
            if (tokenId == Chapter1Rules.TokenLostDwarf) return "CH1_LOST_DWARF_PLACE";
            if (tokenId == Chapter1Rules.TokenFenceShortcut) return "CH1_FENCE_SHORTCUT_PLACE";
            if (tokenId == Chapter1Rules.TokenVillager) return "CH1_VILLAGER_PLACE";
            if (tokenId == Chapter1Rules.TokenGandalfClue) return "CH1_GANDALF_CLUE_PLACE";
            if (tokenId == Chapter1Rules.TokenLobelia) return "CH1_LOBELIA_PLACE";
            if (tokenId == Chapter1Rules.TokenBasket) return "CH1_BASKET_PLACE";
            if (tokenId == Chapter1Rules.TokenDockPonies) return "CH1_DOCK_PONIES_PLACE";
            if (tokenId == Chapter1Rules.TokenBarnWatch) return "CH1_BARN_WATCH_PLACE";
            if (tokenId == Chapter1Rules.TokenFlowerPicnic) return "CH1_FLOWER_PICNIC_PLACE";
            if (tokenId == Chapter1Rules.TokenStreamFootprints) return "CH1_STREAM_FOOTPRINTS_PLACE";
            if (tokenId == Chapter1Rules.TokenCabinChimney) return "CH1_CABIN_CHIMNEY_PLACE";
            if (tokenId == Chapter1Rules.TokenCabinDog) return "CH1_CABIN_DOG_PLACE";
            if (tokenId == Chapter1Rules.TokenCreekDwarf) return "CH1_CREEK_DWARF_PLACE";
            if (tokenId == Chapter1Rules.TokenCartRut) return "CH1_CART_RUT_PLACE";
            if (tokenId == Chapter1Rules.TokenLakesideFisherman) return "CH1_LAKESIDE_FISHERMAN_PLACE";
            if (tokenId == Chapter1Rules.TokenLakesideRumor) return "CH1_LAKESIDE_RUMOR_PLACE";
            if (tokenId == Chapter1Rules.TokenDoor) return "CH1_DOOR_PLACE";
            return "CH1_EXTRA_SEARCH_PLACE";
        }

        private static string GetExteriorInspectKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenMarket) return "CH1_MARKET_INSPECT";
            if (tokenId == Chapter1Rules.TokenGossipNeighbors) return "CH1_GOSSIP_INSPECT";
            if (tokenId == Chapter1Rules.TokenBridgeDwarves) return "CH1_BRIDGE_DWARVES_INSPECT";
            if (tokenId == Chapter1Rules.TokenFallenBarrel) return "CH1_BARREL_INSPECT";
            if (tokenId == Chapter1Rules.TokenLostDwarf) return "CH1_LOST_DWARF_INSPECT";
            if (tokenId == Chapter1Rules.TokenFenceShortcut) return "CH1_FENCE_SHORTCUT_INSPECT";
            if (tokenId == Chapter1Rules.TokenVillager) return "CH1_VILLAGER_INSPECT";
            if (tokenId == Chapter1Rules.TokenGandalfClue) return "CH1_GANDALF_CLUE_INSPECT";
            if (tokenId == Chapter1Rules.TokenLobelia) return "CH1_LOBELIA_INSPECT";
            if (tokenId == Chapter1Rules.TokenBasket) return "CH1_BASKET_INSPECT";
            if (tokenId == Chapter1Rules.TokenDockPonies) return "CH1_DOCK_PONIES_INSPECT";
            if (tokenId == Chapter1Rules.TokenBarnWatch) return "CH1_BARN_WATCH_INSPECT";
            if (tokenId == Chapter1Rules.TokenFlowerPicnic) return "CH1_FLOWER_PICNIC_INSPECT";
            if (tokenId == Chapter1Rules.TokenStreamFootprints) return "CH1_STREAM_FOOTPRINTS_INSPECT";
            if (tokenId == Chapter1Rules.TokenCabinChimney) return "CH1_CABIN_CHIMNEY_INSPECT";
            if (tokenId == Chapter1Rules.TokenCabinDog) return "CH1_CABIN_DOG_INSPECT";
            if (tokenId == Chapter1Rules.TokenCreekDwarf) return "CH1_CREEK_DWARF_INSPECT";
            if (tokenId == Chapter1Rules.TokenCartRut) return "CH1_CART_RUT_INSPECT";
            if (tokenId == Chapter1Rules.TokenLakesideFisherman) return "CH1_LAKESIDE_FISHERMAN_INSPECT";
            if (tokenId == Chapter1Rules.TokenLakesideRumor) return "CH1_LAKESIDE_RUMOR_INSPECT";
            if (tokenId == Chapter1Rules.TokenWagon) return "CH1_WAGON_INSPECT";
            return "CH1_EXTRA_SEARCH_INSPECT";
        }

        private static string[] GetExteriorChoiceButtonKeys(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenMarket) return new string[] { "CH1_BTN_MARKET_ASK", "CH1_BTN_MARKET_TRADE" };
            if (tokenId == Chapter1Rules.TokenGossipNeighbors) return new string[] { "CH1_BTN_GOSSIP_GARDEN", "CH1_BTN_GOSSIP_RUMOR" };
            if (tokenId == Chapter1Rules.TokenVillager) return new string[] { "CH1_BTN_TALK", "CH1_BTN_HELP_GARDEN" };
            return null;
        }

        private static string GetExteriorTestKey(int tokenId, int choiceIndex)
        {
            if (tokenId == Chapter1Rules.TokenMarket) return choiceIndex == 1 ? "CH1_MARKET_TEST_B" : "CH1_MARKET_TEST_A";
            if (tokenId == Chapter1Rules.TokenGossipNeighbors) return choiceIndex == 1 ? "CH1_GOSSIP_TEST_B" : "CH1_GOSSIP_TEST_A";
            if (tokenId == Chapter1Rules.TokenVillager) return choiceIndex == 1 ? "CH1_VILLAGER_TEST_B" : "CH1_VILLAGER_TEST_A";
            if (tokenId == Chapter1Rules.TokenBridgeDwarves) return "CH1_BRIDGE_DWARVES_TEST";
            if (tokenId == Chapter1Rules.TokenFallenBarrel) return "CH1_BARREL_TEST";
            if (tokenId == Chapter1Rules.TokenLostDwarf) return "CH1_LOST_DWARF_TEST";
            if (tokenId == Chapter1Rules.TokenFenceShortcut) return "CH1_FENCE_SHORTCUT_TEST";
            if (tokenId == Chapter1Rules.TokenGandalfClue) return "CH1_GANDALF_CLUE_TEST";
            if (tokenId == Chapter1Rules.TokenLobelia) return "CH1_LOBELIA_TEST";
            if (tokenId == Chapter1Rules.TokenBasket) return "CH1_BASKET_TEST";
            if (tokenId == Chapter1Rules.TokenDockPonies) return "CH1_DOCK_PONIES_TEST";
            if (tokenId == Chapter1Rules.TokenBarnWatch) return "CH1_BARN_WATCH_TEST";
            if (tokenId == Chapter1Rules.TokenFlowerPicnic) return "CH1_FLOWER_PICNIC_TEST";
            if (tokenId == Chapter1Rules.TokenStreamFootprints) return "CH1_STREAM_FOOTPRINTS_TEST";
            if (tokenId == Chapter1Rules.TokenCabinChimney) return "CH1_CABIN_CHIMNEY_TEST";
            if (tokenId == Chapter1Rules.TokenCabinDog) return "CH1_CABIN_DOG_TEST";
            if (tokenId == Chapter1Rules.TokenCreekDwarf) return "CH1_CREEK_DWARF_TEST";
            if (tokenId == Chapter1Rules.TokenCartRut) return "CH1_CART_RUT_TEST";
            if (tokenId == Chapter1Rules.TokenLakesideFisherman) return "CH1_LAKESIDE_FISHERMAN_TEST";
            if (tokenId == Chapter1Rules.TokenLakesideRumor) return "CH1_LAKESIDE_RUMOR_TEST";
            if (tokenId == Chapter1Rules.TokenWagon)
            {
                return Chapter1Rules.GetWagonDifficulty(State) <= 2 ? "CH1_WAGON_TEST_2" : "CH1_WAGON_TEST_3";
            }
            return "CH1_EXTRA_SEARCH_TEST";
        }

        private static string GetEncounterActionButtonKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenVillager) return "CH1_BTN_TALK";
            if (tokenId == Chapter1Rules.TokenBridgeDwarves) return "CH1_BTN_QUIET_DWARVES";
            if (tokenId == Chapter1Rules.TokenFallenBarrel) return "CH1_BTN_LIFT_BARREL";
            if (tokenId == Chapter1Rules.TokenLostDwarf) return "CH1_BTN_GUIDE_ORI";
            if (tokenId == Chapter1Rules.TokenFenceShortcut) return "CH1_BTN_SNEAK_FENCE";
            if (tokenId == Chapter1Rules.TokenLobelia) return "CH1_BTN_DISTRACT";
            if (tokenId == Chapter1Rules.TokenBasket) return "CH1_BTN_GATHER";
            if (tokenId == Chapter1Rules.TokenDockPonies) return "CH1_BTN_CHECK_PONIES";
            if (tokenId == Chapter1Rules.TokenBarnWatch) return "CH1_BTN_CALM_WATCH";
            if (tokenId == Chapter1Rules.TokenFlowerPicnic) return "CH1_BTN_CHAT_PICNIC";
            if (tokenId == Chapter1Rules.TokenStreamFootprints) return "CH1_BTN_FOLLOW_TRACKS";
            if (tokenId == Chapter1Rules.TokenCabinChimney) return "CH1_BTN_ASK_CABIN";
            if (tokenId == Chapter1Rules.TokenCabinDog) return "CH1_BTN_CALM_DOG";
            if (tokenId == Chapter1Rules.TokenCreekDwarf) return "CH1_BTN_HELP_DORI";
            if (tokenId == Chapter1Rules.TokenCartRut) return "CH1_BTN_CHECK_RUT";
            if (tokenId == Chapter1Rules.TokenLakesideFisherman) return "CH1_BTN_ASK_FISHERMAN";
            if (tokenId == Chapter1Rules.TokenLakesideRumor) return "CH1_BTN_DISPEL_RUMOR";
            if (tokenId == Chapter1Rules.TokenWagon) return "CH1_BTN_FETCH_WAGON";
            if (tokenId == Chapter1Rules.TokenDespensa) return "CH1_BTN_ORGANIZE";
            if (tokenId == Chapter1Rules.TokenDwalin) return "CH1_BTN_SERVE_BARRELS";
            if (tokenId == Chapter1Rules.TokenFili) return "CH1_BTN_CATCH_PLATES";
            if (tokenId == Chapter1Rules.TokenOinGloin) return "CH1_BTN_TEND_FIRE";
            if (tokenId == Chapter1Rules.TokenBomburFeast) return "CH1_BTN_GUARD_PANTRY";
            if (tokenId == Chapter1Rules.TokenNoriCellar) return "CH1_BTN_STOP_NORI";
            if (tokenId == Chapter1Rules.TokenHallChaos) return "CH1_BTN_CLEAR_HALL";
            if (tokenId == Chapter1Rules.TokenBofur) return "CH1_BTN_CALM_BOFUR";
            if (tokenId == Chapter1Rules.TokenBilboTea) return "CH1_BTN_SAVE_SILVER";
            return "UI_SEARCH";
        }

        private static int GetExteriorRequiredSuccesses(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenWagon)
            {
                return Chapter1Rules.GetWagonDifficulty(State);
            }
            return 2;
        }

        private static string GetInteriorInspectKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenDespensa) return "CH1_DESPENSA_INSPECT";
            if (tokenId == Chapter1Rules.TokenDwalin) return "CH1_DWALIN_INSPECT";
            if (tokenId == Chapter1Rules.TokenOinGloin) return "CH1_OIN_GLOIN_INSPECT";
            if (tokenId == Chapter1Rules.TokenBomburFeast) return "CH1_BOMBUR_FEAST_INSPECT";
            if (tokenId == Chapter1Rules.TokenNoriCellar) return "CH1_NORI_CELLAR_INSPECT";
            if (tokenId == Chapter1Rules.TokenHallChaos) return "CH1_HALL_CHAOS_INSPECT";
            if (tokenId == Chapter1Rules.TokenBofur) return "CH1_BOFUR_INSPECT";
            if (tokenId == Chapter1Rules.TokenBilboTea) return "CH1_BILBO_TEA_INSPECT";
            return "CH1_FILI_INSPECT";
        }

        private static string GetInteriorTestKey(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenDespensa)
            {
                return Chapter1Rules.GetDespensaDifficulty(State) <= 1 ? "CH1_DESPENSA_TEST_1" : "CH1_DESPENSA_TEST_2";
            }
            if (tokenId == Chapter1Rules.TokenDwalin)
            {
                return Chapter1Rules.GetDwalinDifficulty(State) <= 1 ? "CH1_DWALIN_TEST_1" : "CH1_DWALIN_TEST_2";
            }
            if (tokenId == Chapter1Rules.TokenOinGloin) return "CH1_OIN_GLOIN_TEST";
            if (tokenId == Chapter1Rules.TokenBomburFeast) return "CH1_BOMBUR_FEAST_TEST";
            if (tokenId == Chapter1Rules.TokenNoriCellar) return "CH1_NORI_CELLAR_TEST";
            if (tokenId == Chapter1Rules.TokenHallChaos) return "CH1_HALL_CHAOS_TEST";
            if (tokenId == Chapter1Rules.TokenBofur) return "CH1_BOFUR_TEST";
            if (tokenId == Chapter1Rules.TokenBilboTea) return "CH1_BILBO_TEA_TEST";
            return "CH1_FILI_TEST";
        }

        private static int GetInteriorRequiredSuccesses(int tokenId)
        {
            if (tokenId == Chapter1Rules.TokenDespensa)
            {
                return Chapter1Rules.GetDespensaDifficulty(State);
            }
            if (tokenId == Chapter1Rules.TokenDwalin)
            {
                return Chapter1Rules.GetDwalinDifficulty(State);
            }
            return 2;
        }

        private static void ApplyThreatDelta(int delta)
        {
            int max = Chapter1Rules.GetThreatLimit(GetPlayerCount());
            int next = Mathf.Clamp(GameData.GlobalVariables.AdventureThreat + delta, 0, max);
            GameData.GlobalVariables.AdventureThreat = next;
            if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
            {
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetThreat(next);
            }
        }

        private static void AwardLore(int amount)
        {
            GameData.GlobalVariables.Lore += amount;
            if (SingletonBehaviour<UI_Game>.Instance != null)
            {
                SingletonBehaviour<UI_Game>.Instance.AnimateLoreGain(amount, "UI_LORE_CHRONICLING");
            }
            if (SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayGainLore();
            }
        }

        private static void EndChapterToRest()
        {
            EnsureCustomAdventuresRegisteredInCollection();
            Chapter2Localization.RegisterAll();

            AdventureModel finishedAdv = (SingletonBehaviour<GameController>.Instance != null &&
                                          SingletonBehaviour<GameController>.Instance.CurrentAdventure != null)
                ? SingletonBehaviour<GameController>.Instance.CurrentAdventure.Model
                : null;

            SerializedGame serialized = GameData.Game != null ? GameData.Game.SerializedGame : null;
            if (serialized != null)
            {
                if (serialized.UnlockedChainEncounterIds == null)
                {
                    serialized.UnlockedChainEncounterIds = new List<int>(8);
                }
                if (serialized.CompletedAdventureIds == null)
                {
                    serialized.CompletedAdventureIds = new List<int>(16);
                }

                // Persiste decisoes do Cap 1 para heranca direta no Cap 2.
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh1ContractSigned, State.ContractSigned);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh1Fainted, State.ContractFainted);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh1ThreatFallback, State.AlternativeEndingTriggered);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh1WagonTitle, State.WagonTitleAwarded);

                if (!serialized.CompletedAdventureIds.Contains(Chapter1Rules.AdventureId))
                {
                    // Concede +3 XP por heroi ativo ao concluir o Cap 1 (espelhando AwardXP.cs).
                    if (SingletonBehaviour<GameData>.Instance != null)
                    {
                        int pCount = SingletonBehaviour<GameData>.Instance.PlayerCount;
                        for (int i = 0; i < pCount; i++)
                        {
                            int roleId = SingletonBehaviour<GameData>.Instance.GetHeroRoleId(i);
                            if (roleId >= 0)
                            {
                                int curXp = Mathf.Max(0, SingletonBehaviour<GameData>.Instance.GetAvailableXP(i, roleId));
                                SingletonBehaviour<GameData>.Instance.SetAvailableXP(i, roleId, curXp + 3);
                            }
                        }
                    }
                    serialized.CompletedAdventureIds.Add(Chapter1Rules.AdventureId);
                }

                serialized.CurrentAdventureId = Chapter2Rules.AdventureId;
                serialized.RestTextOverride = null;
            }

            if (SingletonBehaviour<GameController>.Instance != null)
            {
                SingletonBehaviour<GameController>.Instance.ResetGameState();
            }
            if (SingletonBehaviour<LevelLoader>.Instance != null)
            {
                SingletonBehaviour<LevelLoader>.Instance.GameToRestScene(finishedAdv);
            }
        }

        private static void AddUniqueChainId(List<int> list, int id, bool condition)
        {
            if (condition && list != null && !list.Contains(id))
            {
                list.Add(id);
            }
        }

        private static GameNode FindNodeById(int uniqueId)
        {
            GameNode[] nodes = UnityEngine.Object.FindObjectsOfType<GameNode>(true);
            if (nodes == null)
            {
                return null;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].UniqueTokenId == uniqueId)
                {
                    return nodes[i];
                }
            }
            return null;
        }

        private static void DestroyChapterNode(GameNode node)
        {
            if (node == null)
            {
                return;
            }
            RevealedTokenIds.Remove(node.UniqueTokenId);
            if (node.Space != null && node.Space.Node == node)
            {
                node.Space.Node = null;
            }
            if (SingletonBehaviour<GameController>.Instance != null &&
                SingletonBehaviour<GameController>.Instance.CurrentAdventure != null &&
                SingletonBehaviour<GameController>.Instance.CurrentAdventure.ActiveEncounters != null)
            {
                SingletonBehaviour<GameController>.Instance.CurrentAdventure.ActiveEncounters.Remove(node);
            }
            UnityEngine.Object.Destroy(node.gameObject);
        }

        private static void RemoveNodeById(int uniqueId)
        {
            GameNode node = FindNodeById(uniqueId);
            if (node != null)
            {
                DestroyChapterNode(node);
            }
        }

        private static void DeactivateTileBucket(TileBucket bucket)
        {
            if (bucket == null)
            {
                return;
            }
            bucket.gameObject.SetActive(false);
            if (bucket.Tiles != null)
            {
                for (int i = 0; i < bucket.Tiles.Length; i++)
                {
                    if (bucket.Tiles[i] != null)
                    {
                        bucket.Tiles[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        private static bool IsSceneLoadedByName(string sceneName)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                UnityEngine.SceneManagement.Scene s = SceneManager.GetSceneAt(i);
                if (s.name.Equals(sceneName, StringComparison.OrdinalIgnoreCase) && s.isLoaded)
                {
                    return true;
                }
            }
            return false;
        }

        private static void SetSceneObjectsActive(string sceneName, bool active)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                UnityEngine.SceneManagement.Scene s = SceneManager.GetSceneAt(i);
                if (s.name.Equals(sceneName, StringComparison.OrdinalIgnoreCase) && s.isLoaded)
                {
                    GameObject[] roots = s.GetRootGameObjects();
                    for (int j = 0; j < roots.Length; j++)
                    {
                        if (roots[j] != null)
                        {
                            roots[j].SetActive(active);
                        }
                    }
                }
            }
        }

        private static int GetPlayerCount()
        {
            int raw = SingletonBehaviour<GameData>.Instance != null
                ? SingletonBehaviour<GameData>.Instance.PlayerCount
                : Chapter1Rules.MinPlayers;
            return Chapter1Rules.ClampPlayerCount(raw);
        }

        private static CampaignModel FindCampaign(JIME_Database database, int id)
        {
            if (database.Campaigns == null)
            {
                return null;
            }
            for (int i = 0; i < database.Campaigns.Length; i++)
            {
                if (database.Campaigns[i] != null && database.Campaigns[i].Id == id)
                {
                    return database.Campaigns[i];
                }
            }
            return null;
        }

        private static AdventureModel FindFirstAdventureWithPrefab(JIME_Database database, AdventureTypes type)
        {
            if (database.Campaigns == null)
            {
                return null;
            }
            for (int i = 0; i < database.Campaigns.Length; i++)
            {
                CampaignModel camp = database.Campaigns[i];
                if (camp == null || camp.Adventures == null)
                {
                    continue;
                }
                for (int j = 0; j < camp.Adventures.Length; j++)
                {
                    AdventureModel adv = camp.Adventures[j];
                    if (adv != null && adv.Type == type && adv.Prefab != null)
                    {
                        return adv;
                    }
                }
            }
            return null;
        }

        private static Sprite TryLoadCoverSprite(string relativePath)
        {
            try
            {
                string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
                if (!System.IO.File.Exists(fullPath))
                {
                    fullPath = System.IO.Path.Combine(Application.dataPath, "../" + relativePath);
                }
                if (!System.IO.File.Exists(fullPath))
                {
                    return null;
                }
                byte[] data = System.IO.File.ReadAllBytes(fullPath);
                Texture2D tex = new Texture2D(2, 2);
                Type imageConv = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
                MethodInfo loadImg = imageConv != null ? imageConv.GetMethod("LoadImage", new Type[] { typeof(Texture2D), typeof(byte[]) }) : null;
                if (loadImg == null)
                {
                    return null;
                }
                loadImg.Invoke(null, new object[] { tex, data });
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (Exception ex)
            {
                Debug.LogError("[JimeMods.Ch1] Erro carregando capa customizada: " + ex.Message);
                return null;
            }
        }
    }
}
