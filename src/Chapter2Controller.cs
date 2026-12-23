using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FFG.Common;
using FFG.JIME;
using FFG.JIME.Builders;
using HutongGames.PlayMaker;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Controlador de runtime do Capitulo 2 (9902 - Assado de Carneiro).
    /// Mapa de Jornada Grande puro (AdventureTypes.Normal) usando o acervo completo
    /// (JME01 + JME05 + JME08), 3 Atos, inimigos variados (incluindo Tom, Bert e William),
    /// terrenos 3D, escuridao e transicao segura para o acampamento.
    /// </summary>
    internal static class Chapter2Controller
    {
        public static readonly Chapter2State State = new Chapter2State();

        private static readonly List<Chapter2TilePlan> CurrentPlan = new List<Chapter2TilePlan>(16);
        private static readonly HashSet<int> RevealedTokenIds = new HashSet<int>();
        private static int ChallengeValue;
        private static bool AwaitingChallengeCallback;

        private static readonly FieldInfo MapBuilderMapField = typeof(MapBuilder).GetField("_map", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo TileBoundsDirtyField = typeof(Tile).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SectionBoundsDirtyField = typeof(Section).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MessagePopupButtonControllerField = typeof(MessagePopup).GetField("_buttonController", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ButtonControllerSumField = typeof(MessageButtonController).GetField("_sum", BindingFlags.Instance | BindingFlags.NonPublic);

        public static bool IsChapter2Active()
        {
            if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return false;
            }
            GameController gc = SingletonBehaviour<GameController>.Instance;
            return gc != null && gc.CurrentAdventure != null && gc.CurrentAdventure.Model != null && gc.CurrentAdventure.Model.Id == Chapter2Rules.AdventureId;
        }

        public static void ResetAndPersistState()
        {
            State.Reset();
            RevealedTokenIds.Clear();
            SyncSpecialSectionIdsFromPlan();
            SaveStateToGame();
        }

        private static void SyncSpecialSectionIdsFromPlan()
        {
            State.ClearingSectionId = -1;
            State.CaveSectionId = -1;
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Role == Chapter2TileRole.TrollClearing)
                {
                    State.ClearingSectionId = CurrentPlan[i].Index;
                }
                else if (CurrentPlan[i].Role == Chapter2TileRole.TrollCave)
                {
                    State.CaveSectionId = CurrentPlan[i].Index;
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
            CurrentPlan.AddRange(Chapter2Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();
            for (int i = 0; i < CurrentPlan.Count && i < gameMap.SectionCount; i++)
            {
                Chapter2TilePlan slot = CurrentPlan[i];
                Section sec = gameMap.GetSection(slot.Index);
                if (sec == null || sec.TileCount == 0 || State.IsSectionExplored(sec.Id))
                {
                    continue;
                }
                Tile tile = sec.Tiles[0];
                if (slot.PrimaryTokenId > 0 && !State.IsTokenDone(slot.PrimaryTokenId) && FindNodeById(slot.PrimaryTokenId) == null)
                {
                    CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 0), slot.PrimaryTokenId, revealNow: false);
                }
                if (slot.SecondaryTokenId > 0 && !State.IsTokenDone(slot.SecondaryTokenId) && FindNodeById(slot.SecondaryTokenId) == null)
                {
                    CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 1), slot.SecondaryTokenId, revealNow: false);
                }
                if (slot.TerrainTokenId > 0 && FindNodeById(slot.TerrainTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), new Vector3(0.45f, -0.35f, 0f), revealNow: false);
                }
                if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, new Vector3(-0.45f, -0.35f, 0f), revealNow: false);
                }
            }
            Debug.LogWarning("[JimeMods.Ch2] CurrentPlan reconstruido defensivamente para " + CurrentPlan.Count + " secoes.");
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

        public static void BuildJourneyMap(MapBuilder builder, int seed, TileBucket customTiles)
        {
            Chapter2Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();
            int targetCount = Chapter2Rules.CalculateJourneyTileCount(GetPlayerCount());
            CurrentPlan.Clear();
            RevealedTokenIds.Clear();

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
                Debug.LogError("[JimeMods.Ch2] StandardTiles nao encontrado na cena.");
                return;
            }
            bucket.Reset();

            System.Random rng = new System.Random(seed);
            List<Tile> candidates = CollectCuratedJourneyCandidates(bucket, targetCount);
            if (candidates.Count == 0)
            {
                Debug.LogError("[JimeMods.Ch2] Nenhum tile valido encontrado em StandardTiles.");
                DeactivateTileBucket(bucket);
                return;
            }

            HashSet<int> usedTileHashes = new HashSet<int>();
            int placedCount = 0;
            Tile startCandidate = null;
            Tile deferredClearing = null;
            Tile deferredCave = null;
            List<Tile> regularPool = new List<Tile>(candidates.Count);

            for (int c = 0; c < candidates.Count; c++)
            {
                Tile candidate = candidates[c];
                if (candidate == null || candidate.Model == null)
                {
                    continue;
                }
                Chapter2TileRole role = Chapter2Rules.GetRoleForTileId(candidate.Model.Id);
                if (role == Chapter2TileRole.Start && startCandidate == null)
                {
                    startCandidate = candidate;
                    continue;
                }
                if (role == Chapter2TileRole.TrollClearing && deferredClearing == null)
                {
                    deferredClearing = candidate;
                    continue;
                }
                if (role == Chapter2TileRole.TrollCave && deferredCave == null)
                {
                    deferredCave = candidate;
                    continue;
                }
                regularPool.Add(candidate);
            }

            if (startCandidate == null && regularPool.Count > 0)
            {
                startCandidate = regularPool[0];
                regularPool.RemoveAt(0);
            }

            // Embaralha pecas regulares para variar cenarios visiveis em sepia entre as frentes a cada partida.
            ShuffleTiles(regularPool, rng);

            if (startCandidate != null && TryAttachCandidateTile(startCandidate, bucket, map, placedCount, usedTileHashes, rng, null))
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
                int maxRegular = targetCount - (deferredClearing != null ? 1 : 0) - (deferredCave != null ? 1 : 0);

                // Fase 1: Raizes das frentes conectadas diretamente a Section_0 em angulos opostos/tripe.
                for (int b = 0; b < desiredBranches && placedCount < maxRegular; b++)
                {
                    int pickedPoolIdx = -1;
                    Tile rootTile = null;
                    Vector3 rootCenter = Vector3.zero;
                    for (int p = 0; p < regularPool.Count; p++)
                    {
                        Tile cand = regularPool[p];
                        if (TryAttachSpreadToStart(cand, bucket, map, placedCount, usedTileHashes, rootCenters, rng, out rootCenter))
                        {
                            pickedPoolIdx = p;
                            rootTile = cand;
                            break;
                        }
                    }
                    if (pickedPoolIdx < 0 || rootTile == null)
                    {
                        break;
                    }
                    regularPool.RemoveAt(pickedPoolIdx);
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
                    int climaxReserved = (deferredClearing != null ? 1 : 0) + (deferredCave != null ? 1 : 0);
                    int[] branchPlan = MapTopologyRules.BuildBranchAssignmentPlan(targetCount, actualBranches, climaxReserved, climaxBranch);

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
                            // Fallback geometrico: qualquer secao nao-inicial (evita sobrepor ou perder contagem).
                            List<Section> fallbackTargets = BuildNonStartFallbackTargets(map);
                            for (int p = 0; p < regularPool.Count; p++)
                            {
                                if (TryAttachCandidateTile(regularPool[p], bucket, map, placedCount, usedTileHashes, rng, fallbackTargets))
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
                        if (TryAttachCandidateTile(cand, bucket, map, placedCount, usedTileHashes, rng, null))
                        {
                            placedCount++;
                        }
                    }
                }

                // Fase 3: Encaixa Clareira dos Trolls na extremidade mais distante da frente sorteada.
                int clearingSectionIdx = -1;
                if (deferredClearing != null)
                {
                    bool clearingPlaced = false;
                    if (actualBranches > 0)
                    {
                        List<Section> climaxTargets = BuildBranchFarthestTargets(map, sectionBranch, climaxBranch);
                        clearingPlaced = TryAttachScoredToTargets(deferredClearing, bucket, map, placedCount, usedTileHashes, climaxTargets, startCenter, branchAxes[climaxBranch], rootCenters, climaxBranch, rng);
                    }
                    if (!clearingPlaced)
                    {
                        List<Section> farthestOrder = BuildFarthestTargetSections(map);
                        clearingPlaced = TryAttachCandidateTile(deferredClearing, bucket, map, placedCount, usedTileHashes, rng, farthestOrder);
                    }
                    if (clearingPlaced)
                    {
                        clearingSectionIdx = placedCount;
                        sectionBranch[clearingSectionIdx] = climaxBranch;
                        placedCount++;
                    }
                }

                // Encaixa Toca dos Trolls diretamente adjacente a Clareira dos Trolls, afastando da entrada.
                if (deferredCave != null)
                {
                    List<Section> nearClearing = BuildNearClearingTargetSections(map, clearingSectionIdx);
                    Vector3 caveAxis = (actualBranches > 0 && climaxBranch < branchAxes.Count) ? branchAxes[climaxBranch] : Vector3.up;
                    bool cavePlaced = TryAttachScoredToTargets(deferredCave, bucket, map, placedCount, usedTileHashes, nearClearing, startCenter, caveAxis, rootCenters, climaxBranch, rng);
                    if (!cavePlaced)
                    {
                        cavePlaced = TryAttachCandidateTile(deferredCave, bucket, map, placedCount, usedTileHashes, rng, nearClearing);
                    }
                    if (cavePlaced)
                    {
                        sectionBranch[placedCount] = climaxBranch;
                        placedCount++;
                    }
                }
            }

            if (map.SectionCount == 0)
            {
                Debug.LogError("[JimeMods.Ch2] Nenhuma secao valida conectada.");
                DeactivateTileBucket(bucket);
                return;
            }

            CalculateConnectedSpaces(map);
            int[] bfsDistances = ComputeSectionBfsDistances(map, 0);
            string[] sectionTileIds = ExtractSectionTileIds(map);
            CurrentPlan.Clear();
            CurrentPlan.AddRange(Chapter2Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();

            for (int i = 0; i < CurrentPlan.Count && i < map.SectionCount; i++)
            {
                Chapter2TilePlan slot = CurrentPlan[i];
                Tile tile = map.Sections[i].Tiles[0];
                CreatePlannedTokensForTile(map, tile, slot, revealNow: false);
            }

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
            Debug.Log("[JimeMods.Ch2] Mapa de jornada construido com " + map.SectionCount + " tiles, frentes=" + actualBranches + " (" + DescribeBranchSizes(sectionBranch, actualBranches) + "), climaxBranch=" + climaxBranch + " (Clearing=Section_" + State.ClearingSectionId + ", Cave=Section_" + State.CaveSectionId + ").");
        }

        public static void RestoreJourneyMap(MapBuilder builder, SerializedAdventure serializedAdventure, TileBucket customTiles)
        {
            Chapter2Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();
            DeactivateTileBucket(customTiles);

            if (serializedAdventure == null)
            {
                return;
            }

            GameObject mapGo = new GameObject("Map", typeof(Map));
            mapGo.transform.position = builder != null ? builder.transform.position : Vector3.zero;
            mapGo.tag = "GameMap";
            Map map = mapGo.GetComponent<Map>();
            map.Sections = new List<Section>(16);
            SingletonBehaviour<GameController>.Instance.GameMap = map;
            if (builder != null && MapBuilderMapField != null)
            {
                MapBuilderMapField.SetValue(builder, map);
            }

            TileBucket bucket = GetStandardTilesBucket();
            if (bucket == null)
            {
                Debug.LogError("[JimeMods.Ch2] StandardTiles nao encontrado ao restaurar mapa.");
                return;
            }
            bucket.Reset();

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

            map.Sections.Sort(delegate(Section a, Section b) { return a.Id.CompareTo(b.Id); });
            for (int i = 0; i < map.SectionCount; i++)
            {
                map.Sections[i].CalculateLocalOutsideEdges();
            }

            CalculateConnectedSpaces(map);
            int[] bfsDistances = ComputeSectionBfsDistances(map, 0);
            string[] sectionTileIds = ExtractSectionTileIds(map);
            CurrentPlan.Clear();
            CurrentPlan.AddRange(Chapter2Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();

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
            Chapter2Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();

            int p = GetPlayerCount();
            int limit = Chapter2Rules.GetThreatLimit(p);
            int m1 = Chapter2Rules.GetThreatMilestone1(p);
            int m2 = Chapter2Rules.GetThreatMilestone2(p);
            if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
            {
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m1);
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m2);
            }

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

            yield return CoroutineShowDialogue("CH2_INTRO_NARRATIVE");

            // Heranca direta do Capitulo 1 (UnlockedChainEncounterIds)
            yield return CoroutineApplyChapter1Carryover();
            yield return CoroutineChapter2OpeningTest();

            if (startTile != null)
            {
                State.MarkSectionRevealed(0);
                State.MarkSectionExplored(0);
                yield return CoroutineRevealSingleTile(startTile, leaveSepiaAndShowExplore: false);
                HideNativeExploreNode(startTile);

                int[] adjIds = Chapter2Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(startTile), State.RevealedSectionMask);
                if (adjIds.Length > 0)
                {
                    yield return CoroutineRevealUnexploredSections(adjIds, showExploreTokensPrompt: true);
                }

                yield return CoroutineHighlightStartSpaceForHeroes(startTile);
                yield return CoroutineRevealTokensForSection(0);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        private static IEnumerator CoroutineApplyChapter1Carryover()
        {
            SerializedGame serialized = GameData.Game != null ? GameData.Game.SerializedGame : null;
            List<int> chains = serialized != null ? serialized.UnlockedChainEncounterIds : null;
            if (chains == null)
            {
                yield break;
            }
            if (chains.Contains(Chapter2Rules.ChainCh1ContractSigned) && !State.Ch1CarryoverBonus)
            {
                State.Ch1CarryoverBonus = true;
                yield return CoroutineShowDialogue("CH2_CARRYOVER_BONUS");
            }
            else if ((chains.Contains(Chapter2Rules.ChainCh1Fainted) || chains.Contains(Chapter2Rules.ChainCh1ThreatFallback)) && !State.Ch1CarryoverPenalty)
            {
                State.Ch1CarryoverPenalty = true;
                ApplyThreatDelta(2);
                bool passed = false;
                yield return CoroutineAskPassFailRaw("CH2_DYNAMIC_CARRYOVER_PENALTY", Localization.Get("CH2_CARRYOVER_PENALTY", true, 0uL), delegate(bool r) { passed = r; });
                if (passed)
                {
                    yield return CoroutineShowDialogue("CH2_CARRYOVER_PENALTY_PASS");
                }
                else
                {
                    yield return CoroutineShowDialogue("CH2_CARRYOVER_PENALTY_FAIL");
                    yield return CoroutineSelectHeroForMessage("CH2_CARRYOVER_CHOOSE_HERO", null, rawText: false);
                }
            }
            if (chains.Contains(Chapter2Rules.ChainCh1WagonTitle))
            {
                ApplyThreatDelta(-1);
                yield return CoroutineShowDialogue("CH2_CARRYOVER_WAGON_BONUS");
            }
        }

        private static IEnumerator CoroutineChapter2OpeningTest()
        {
            int pCount = GetPlayerCount();
            int heroIdx = new System.Random(DateTime.Now.GetHashCode() ^ 9902).Next(pCount);
            string heroName = GetLocalizedHeroName(heroIdx);
            string testMsg = string.Format(Localization.Get("CH2_OPENING_STORM_TEST", true, 0uL), heroName);
            bool passed = false;
            yield return CoroutineAskPassFailRaw("CH2_DYNAMIC_OPENING_STORM", testMsg, delegate(bool r) { passed = r; });
            if (passed)
            {
                string passMsg = string.Format(Localization.Get("CH2_OPENING_STORM_PASS", true, 0uL), heroName);
                yield return CoroutineShowRawDialogue("CH2_DYNAMIC_OPENING_STORM_RESULT", passMsg);
            }
            else
            {
                ApplyThreatDelta(2);
                string failMsg = string.Format(Localization.Get("CH2_OPENING_STORM_FAIL", true, 0uL), heroName);
                yield return CoroutineShowRawDialogue("CH2_DYNAMIC_OPENING_STORM_RESULT", failMsg);
            }
        }

        private static IEnumerator CoroutineAskPassFailRaw(string dynKey, string rawText, Action<bool> onResult)
        {
            bool passed = false;
            bool done = false;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
            Localization.ReplaceKey(dynKey, rawText);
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
            if (onResult != null)
            {
                onResult(passed);
            }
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
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineExploreTile(tile));
                    }
                });
        }

        private static IEnumerator CoroutineExploreTile(Tile tile)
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
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_EXPLORE_FLAVOR", combined);

            Chapter2TilePlan slot = GetPlanForSection(secId);
            if (slot != null && slot.Role == Chapter2TileRole.TrollClearing && State.Act < 2)
            {
                State.Act = 2;
                yield return CoroutineShowDialogue("CH2_ACT2_BANNER");
            }

            yield return CoroutineRevealTokensForSection(secId);

            int[] newAdjIds = Chapter2Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(tile), State.RevealedSectionMask);
            if (newAdjIds.Length > 0)
            {
                yield return CoroutineRevealUnexploredSections(newAdjIds, showExploreTokensPrompt: true);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        public static IEnumerator CoroutineRoundStart()
        {
            int round = GameData.GlobalVariables.Round;
            int threat = GameData.GlobalVariables.AdventureThreat;
            int limit = Chapter2Rules.GetThreatLimit(GetPlayerCount());

            if (Chapter2Rules.IsThreatAlternateEnding(threat, limit) && !State.AlternativeEndingTriggered)
            {
                yield return CoroutineFinishAlternativeEnding();
                yield break;
            }

            yield return CoroutineCheckThreatMilestones();

            string eventKey = Chapter2Rules.GetRoundEventKey(round, State);
            if (!string.IsNullOrEmpty(eventKey))
            {
                SaveStateToGame();
                yield return CoroutineShowDialogue(eventKey);
            }
        }

        public static IEnumerator CoroutineHandleFailureRedirect()
        {
            if (State.AlternativeEndingTriggered)
            {
                yield break;
            }
            yield return CoroutineFinishAlternativeEnding();
        }

        private static IEnumerator CoroutineFinishAlternativeEnding()
        {
            State.AlternativeEndingTriggered = true;
            SaveStateToGame();
            RemoveActiveTrollsFromTracker();
            yield return CoroutineShowDialogue("CH2_ENDING_THREAT_FALLBACK");
            EndChapterToRest(isVictory: false);
        }

        public static void RecreateFromSaveState()
        {
            Chapter2Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();

            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            EnsurePlanLoaded(gameMap);
            int p = GetPlayerCount();
            int limit = Chapter2Rules.GetThreatLimit(p);
            int m1 = Chapter2Rules.GetThreatMilestone1(p);
            int m2 = Chapter2Rules.GetThreatMilestone2(p);

            if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
            {
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.Reset();
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                if (!State.ThreatMilestone1Triggered)
                {
                    SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m1);
                }
                if (!State.ThreatMilestone2Triggered)
                {
                    SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m2);
                }
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetThreat(GameData.GlobalVariables.AdventureThreat, instant: true);
            }

            if (gameMap != null)
            {
                for (int i = 0; i < gameMap.SectionCount; i++)
                {
                    Section sec = gameMap.Sections[i];
                    bool revealed = State.IsSectionRevealed(sec.Id);
                    bool explored = State.IsSectionExplored(sec.Id);
                    sec.gameObject.SetActive(true);
                    if (sec.Tiles != null && sec.TileCount > 0)
                    {
                        Tile tile = sec.Tiles[0];
                        tile.SetVisibility(revealed, false);
                        tile.SetSepiaTone(revealed && !explored, false);
                        if (revealed && !explored)
                        {
                            if (tile.ExploreNode != null)
                            {
                                tile.ExploreNode.gameObject.SetActive(true);
                                tile.ExploreNode.Reveal(false, 0f);
                            }
                        }
                        else
                        {
                            HideNativeExploreNode(tile);
                        }

                        if (explored)
                        {
                            Chapter2TilePlan slot = GetPlanForSection(sec.Id);
                            if (slot != null)
                            {
                                EnsureSavedTokensForSlot(gameMap, tile, slot);
                            }
                        }
                    }
                }
                UpdateExteriorGlobalBounds(gameMap);
            }

            // Reatribui nomes Tom/Bert/William apos load (AdventureSerializer nao salva UniqueNameKey).
            RestoreTrollNamesIfNeeded();

            // Se os trolls ja foram resolvidos mas a chave ainda nao foi pega, recria o token da chave.
            if (State.AreTrollsResolved() && !State.HasCaveKey && !State.IsCoreTokenDone(Chapter2Rules.TokenTrollKey))
            {
                SpawnTrollKeyNode(revealNow: true);
            }

            if (State.TrollAbductionTriggered && !State.AbductionSackFreed && !State.IsCoreTokenDone(Chapter2Rules.TokenAbductedSack))
            {
                SpawnAbductedSackNode(revealNow: true);
            }

            UpdateHudObjectiveAndRules();
        }

        private static void RestoreTrollNamesIfNeeded()
        {
            if (!State.TrollsAlerted || State.AreTrollsResolved())
            {
                return;
            }
            Adventure adv = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.CurrentAdventure : null;
            if (adv == null || adv.EnemiesInPlay == null)
            {
                return;
            }
            bool tomAssigned = State.TomDefeated;
            bool bertAssigned = State.BertDefeated;
            bool williamAssigned = State.WilliamDefeated;

            for (int i = 0; i < adv.EnemiesInPlay.Count; i++)
            {
                EnemyGroup grp = adv.EnemiesInPlay[i];
                if (grp == null || grp.Model == null) continue;
                if (grp.UniqueNameKey == "CH2_ENEMY_TOM") tomAssigned = true;
                else if (grp.UniqueNameKey == "CH2_ENEMY_BERT") bertAssigned = true;
                else if (grp.UniqueNameKey == "CH2_ENEMY_WILLIAM") williamAssigned = true;
            }

            for (int i = 0; i < adv.EnemiesInPlay.Count; i++)
            {
                EnemyGroup grp = adv.EnemiesInPlay[i];
                if (grp == null || grp.Model == null || !string.IsNullOrEmpty(grp.UniqueNameKey)) continue;
                if (grp.Model.Id == Chapter2Rules.EnemyCaveTroll && !williamAssigned)
                {
                    grp.UniqueNameKey = "CH2_ENEMY_WILLIAM";
                    williamAssigned = true;
                }
                else if (grp.Model.Id == Chapter2Rules.EnemyHillTroll)
                {
                    if (!tomAssigned)
                    {
                        grp.UniqueNameKey = "CH2_ENEMY_TOM";
                        tomAssigned = true;
                    }
                    else if (!bertAssigned)
                    {
                        grp.UniqueNameKey = "CH2_ENEMY_BERT";
                        bertAssigned = true;
                    }
                    else if (!williamAssigned)
                    {
                        grp.UniqueNameKey = "CH2_ENEMY_WILLIAM";
                        williamAssigned = true;
                    }
                }
            }
            if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.EnemyMenu != null)
            {
                SingletonBehaviour<UI_Game>.Instance.EnemyMenu.Refresh();
            }
        }

        public static void OnTokenClicked(GameNode node)
        {
            if (node == null)
            {
                return;
            }
            int tokenId = node.UniqueTokenId;

            if (Chapter2Rules.IsTerrainTokenId(tokenId))
            {
                ShowSimpleInfo(GetTerrainInfoKey(tokenId));
                return;
            }
            if (Chapter2Rules.IsDarknessTokenId(tokenId))
            {
                ShowSimpleInfo("CH2_DARKNESS_REMINDER");
                return;
            }
            if (State.IsTokenDone(tokenId))
            {
                return;
            }

            if (tokenId == Chapter2Rules.TokenTrollCampfire)
            {
                HandleTrollCampfireClicked(node);
                return;
            }

            if (tokenId == Chapter2Rules.TokenCampGandalf ||
                tokenId == Chapter2Rules.TokenGladeFlowers ||
                tokenId == Chapter2Rules.TokenTrollKey)
            {
                ShowSimpleDirectEncounter(node, tokenId);
                return;
            }

            if (tokenId == Chapter2Rules.TokenTrollCaveBlades)
            {
                HandleCaveBladesClicked(node);
                return;
            }

            HandleStandardEncounterClicked(node, tokenId);
        }

        private static void HandleTrollCampfireClicked(GameNode node)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            if (!State.TrollsAlerted)
            {
                MessageChoiceItem[] choices = new MessageChoiceItem[]
                {
                    new MessageChoiceItem
                    {
                        Localization = new LocalizationPacket("CH2_BTN_STEAL_PURSE"),
                        HasDependencies = false,
                        Event = new FsmEvent("CHOICE_STEALTH")
                    },
                    new MessageChoiceItem
                    {
                        Localization = new LocalizationPacket("CH2_BTN_AMBUSH_TROLLS"),
                        HasDependencies = false,
                        Event = new FsmEvent("CHOICE_AMBUSH")
                    }
                };
                MessageChoiceItem cancelItem = new MessageChoiceItem
                {
                    Localization = new LocalizationPacket("UI_CANCEL"),
                    HasDependencies = false,
                    Event = new FsmEvent("CANCEL")
                };

                dialog.ShowMultipleChoiceMessage(
                    new LocalizationPacket("CH2_TROLL_CAMPFIRE_INSPECT"),
                    default(PopupOptions),
                    choices,
                    cancelItem,
                    delegate(MessageChoiceItem chosen)
                    {
                        dialog.Close(false, null);
                        if (chosen == null)
                        {
                            return;
                        }
                        if (chosen == choices[0])
                        {
                            ShowEncounterTestPopup(node, Chapter2Rules.TokenTrollCampfire, 0, "CH2_TROLL_STEALTH_TEST");
                        }
                        else if (chosen == choices[1])
                        {
                            Chapter2Resolution res = Chapter2Rules.ResolveEncounter(Chapter2Rules.TokenTrollCampfire, 1, 2, State, GetPlayerCount());
                            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                        }
                    });
                return;
            }

            // Fase B: trolls ja alertados -> enrolar discutindo receitas ate a Aurora
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("CH2_TROLL_STALL_INSPECT"),
                new LocalizationPacket("CH2_BTN_STALL_DAWN"),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        int maxCount = Chapter2Rules.GetDawnMaxCounter(GetPlayerCount());
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(
                            CoroutineAskCounterValue(Localization.Get("CH2_TROLL_STALL_PROMPT", true, 0uL), maxCount, delegate(int totalSuccesses)
                            {
                                Chapter2Resolution res = Chapter2Rules.ResolveEncounter(Chapter2Rules.TokenTrollCampfire, 0, totalSuccesses, State, GetPlayerCount());
                                SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                            }));
                    }
                });
        }

        private static void HandleCaveBladesClicked(GameNode node)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            if (!State.HasCaveKey)
            {
                ShowSimpleInfo("CH2_CAVE_LOCKED");
                return;
            }
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("CH2_CAVE_BLADES_INSPECT"),
                new LocalizationPacket("CH2_BTN_OPEN_CAVE"),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        Chapter2Resolution res = Chapter2Rules.ResolveEncounter(Chapter2Rules.TokenTrollCaveBlades, 0, 2, State, GetPlayerCount());
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                    }
                });
        }

        private static void ShowSimpleDirectEncounter(GameNode node, int tokenId)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(GetInspectKey(tokenId)),
                new LocalizationPacket(GetActionButtonKey(tokenId)),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        Chapter2Resolution res = Chapter2Rules.ResolveEncounter(tokenId, 0, 2, State, GetPlayerCount());
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                    }
                });
        }

        private static void HandleStandardEncounterClicked(GameNode node, int tokenId)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            string[] choiceKeys = GetChoiceButtonKeys(tokenId);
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
                    new LocalizationPacket(GetInspectKey(tokenId)),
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
                        int idx = -1;
                        for (int i = 0; i < items.Length; i++)
                        {
                            if (chosen == items[i])
                            {
                                idx = i;
                                break;
                            }
                        }
                        if (idx >= 0)
                        {
                            ShowEncounterTestPopup(node, tokenId, idx, GetTestKey(tokenId, idx));
                        }
                    });
                return;
            }

            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(GetInspectKey(tokenId)),
                new LocalizationPacket(GetActionButtonKey(tokenId)),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        ShowEncounterTestPopup(node, tokenId, 0, GetTestKey(tokenId, 0));
                    }
                });
        }

        private static void ShowEncounterTestPopup(GameNode node, int tokenId, int choiceIndex, string testKey)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket(testKey),
                new LocalizationPacket("UI_PASS"),
                new LocalizationPacket("UI_FAIL"),
                default(PopupOptions),
                delegate(bool passed)
                {
                    dialog.Close(false, null);
                    int successes = passed ? 2 : 0;
                    Chapter2Resolution res = Chapter2Rules.ResolveEncounter(tokenId, choiceIndex, successes, State, GetPlayerCount());
                    SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                });
        }

        public static void OnEnemyGroupDefeated(EnemyGroup group, bool forceDelete)
        {
            if (forceDelete || group == null || string.IsNullOrEmpty(group.UniqueNameKey))
            {
                return;
            }
            if (!State.TrollsAlerted || State.AreTrollsResolved())
            {
                return;
            }
            Chapter2Resolution res = Chapter2Rules.OnTrollDefeatedInCombat(group.UniqueNameKey, State);
            if (res.SpawnKey)
            {
                SaveStateToGame();
                SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineOnTrollsDefeatedInCombat(res));
            }
            else
            {
                SaveStateToGame();
            }
        }

        private static IEnumerator CoroutineOnTrollsDefeatedInCombat(Chapter2Resolution res)
        {
            if (res.LoreDelta > 0)
            {
                AwardLore(res.LoreDelta);
            }
            DestroyChapterNodeById(Chapter2Rules.TokenTrollCampfire);
            DestroyChapterNodeById(Chapter2Rules.TokenDarknessClearing);
            yield return CoroutineShowDialogue(res.MessageKey);
            SpawnTrollKeyNode(revealNow: false);
            yield return CoroutineRevealSingleToken(Chapter2Rules.TokenTrollKey);
            UpdateHudObjectiveAndRules();
        }

        private static IEnumerator CoroutineApplyResolution(GameNode node, Chapter2Resolution res)
        {
            if (res == null)
            {
                yield break;
            }

            // Captura origem e token ANTES de DestroyChapterNode limpar node.Space.
            int tokenId = node != null ? node.UniqueTokenId : -1;
            int originSecId = (node != null && node.Space != null && node.Space.Tile != null && node.Space.Tile.Section != null)
                ? node.Space.Tile.Section.Id
                : 0;

            if (res.ThreatDelta != 0)
            {
                ApplyThreatDelta(res.ThreatDelta);
            }
            if (res.LoreDelta > 0)
            {
                AwardLore(res.LoreDelta);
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

            if (res.AdvanceToAct2 && tokenId != Chapter2Rules.TokenTrollCampfire)
            {
                yield return CoroutineShowDialogue("CH2_ACT2_BANNER");
            }

            if (res.PetrifyTrolls)
            {
                RemoveActiveTrollsFromTracker();
                DestroyChapterNodeById(Chapter2Rules.TokenDarknessClearing);
            }

            if (res.UnlockCave)
            {
                DestroyChapterNodeById(Chapter2Rules.TokenDarknessCave);
            }

            if (res.SpawnKey)
            {
                SpawnTrollKeyNode(revealNow: false);
                yield return CoroutineRevealSingleToken(Chapter2Rules.TokenTrollKey);
            }

            if (res.Spawns != null && res.Spawns.Length > 0)
            {
                yield return CoroutineSpawnEnemySpecs(res.Spawns, node != null ? node.Space : null);
            }

            if (res.GrantTitleId > 0)
            {
                yield return CoroutineAwardTitle(res.GrantTitleId);
            }

            if (res.GrantGondolinDagger)
            {
                yield return CoroutineAwardGondolinDagger();
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();

            if (res.EndChapterVictory)
            {
                EndChapterToRest(isVictory: true);
                yield break;
            }

            yield return CoroutineCheckThreatMilestones();
        }

        private static IEnumerator CoroutineCheckThreatMilestones()
        {
            int p = GetPlayerCount();
            int threat = GameData.GlobalVariables.AdventureThreat;
            int m1 = Chapter2Rules.GetThreatMilestone1(p);
            int m2 = Chapter2Rules.GetThreatMilestone2(p);
            UIThreatMeter meter = SingletonBehaviour<UI_Game>.Instance != null ? SingletonBehaviour<UI_Game>.Instance.ThreatMeter : null;

            if (!State.ThreatMilestone1Triggered && threat >= m1)
            {
                State.ThreatMilestone1Triggered = true;
                SaveStateToGame();
                if (meter != null)
                {
                    meter.HighlightMarker(m1, showFX: true);
                }
                if (SingletonBehaviour<AudioController>.Instance != null)
                {
                    SingletonBehaviour<AudioController>.Instance.PlayThreatThresholdReached();
                }
                if (Chapter2Rules.ShouldTriggerTrollAbduction(State))
                {
                    yield return CoroutineTriggerTrollAbduction();
                }
                else
                {
                    yield return CoroutineSpawnEnemySpecs(Chapter2Rules.GetMilestoneSpawns(1, p), null);
                }
                if (meter != null)
                {
                    meter.RemoveMarker(m1, tween: true);
                    meter.ResetHighlightMarker();
                }
            }

            if (!State.ThreatMilestone2Triggered && threat >= m2)
            {
                State.ThreatMilestone2Triggered = true;
                SaveStateToGame();
                if (meter != null)
                {
                    meter.HighlightMarker(m2, showFX: true);
                }
                if (SingletonBehaviour<AudioController>.Instance != null)
                {
                    SingletonBehaviour<AudioController>.Instance.PlayThreatThresholdReached();
                }
                yield return CoroutineSpawnEnemySpecs(Chapter2Rules.GetMilestoneSpawns(2, p), null);
                if (meter != null)
                {
                    meter.RemoveMarker(m2, tween: true);
                    meter.ResetHighlightMarker();
                }
            }
        }

        private static IEnumerator CoroutineSpawnEnemySpecs(Chapter2EnemySpawnSpec[] specs, TileSpace preferredSpace)
        {
            Adventure adv = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.CurrentAdventure : null;
            if (adv == null || specs == null || specs.Length == 0)
            {
                yield break;
            }

            HashSet<string> announced = new HashSet<string>();
            int p = GetPlayerCount();

            for (int s = 0; s < specs.Length; s++)
            {
                Chapter2EnemySpawnSpec spec = specs[s];
                if (spec == null) continue;

                EnemyModel model = ResolveOwnedEnemyWithFallback(adv, spec.EnemyId, spec.FallbackEnemyId);
                if (model == null)
                {
                    continue;
                }

                int inPlay = adv.GetUnitsInPlayCount(model) + adv.GetUnitsPendingCount(model) + adv.GetUnitsReservedCount(model);
                int maxUnits = model.MaxUnitsInPlay > 0 ? model.MaxUnitsInPlay : 3;
                int avail = maxUnits - inPlay;
                if (avail <= 0 && spec.FallbackEnemyId > 0 && spec.FallbackEnemyId != model.Id)
                {
                    model = ResolveOwnedEnemyWithFallback(adv, spec.FallbackEnemyId, 0);
                    if (model == null) continue;
                    inPlay = adv.GetUnitsInPlayCount(model) + adv.GetUnitsPendingCount(model) + adv.GetUnitsReservedCount(model);
                    maxUnits = model.MaxUnitsInPlay > 0 ? model.MaxUnitsInPlay : 3;
                    avail = maxUnits - inPlay;
                }
                if (avail <= 0)
                {
                    continue;
                }

                int groupCap = Mathf.Min(model.MaxUnitCount > 0 ? model.MaxUnitCount : 1, 3);
                int count = Mathf.Clamp(spec.UnitCount, 1, Mathf.Min(groupCap, avail));

                EnemyGroup grp = adv.SpawnGroup(model, count);
                if (grp == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(spec.NamedKey))
                {
                    grp.UniqueNameKey = spec.NamedKey;
                }
                if (spec.ExtraHealthPerPlayer > 0)
                {
                    int extraHp = spec.ExtraHealthPerPlayer * p;
                    grp.ExtraHealth = extraHp;
                    for (int u = 0; u < grp.UnitStartCount; u++)
                    {
                        grp.SetUnitHealth(u, grp.GetUnitHealth(u) + extraHp);
                    }
                }
                if (spec.MakeElite)
                {
                    List<EnemyBonusModel> eligible = new List<EnemyBonusModel>(8);
                    grp.GetEligibleBonuses(100, eligible);
                    if (eligible.Count > 0)
                    {
                        grp.Add(eligible[0], applyBonus: true);
                    }
                }

                grp.UniqueTokenId = adv.GetUniqueId(grp.Model, grp.IsElite);
                grp.SpaceStart = preferredSpace;
                adv.EnemiesInPlay.Add(grp);
                grp.AddToTracker(playSound: true);

                if (!string.IsNullOrEmpty(spec.AnnouncementKey) && announced.Add(spec.AnnouncementKey))
                {
                    if (preferredSpace != null)
                    {
                        Vector3 pos = preferredSpace.GetCenterPosition();
                        GameViewHighlight hl = SpawnHighlight(pos, preferredSpace.transform.rotation);
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(pos, 0.9f, 0.45f);
                        yield return CoroutineShowDialogue(spec.AnnouncementKey);
                        ReturnHighlight(hl);
                    }
                    else
                    {
                        yield return CoroutineShowDialogue(spec.AnnouncementKey);
                    }
                }
            }
        }

        private static EnemyModel ResolveOwnedEnemyWithFallback(Adventure adv, int primaryId, int fallbackId)
        {
            EnemyModel m = primaryId > 0 ? UserCollectionManager.GetEnemy(primaryId, ownedOnly: true) : null;
            if (m != null)
            {
                return m;
            }
            if (fallbackId > 0)
            {
                m = UserCollectionManager.GetEnemy(fallbackId, ownedOnly: true);
            }
            return m;
        }

        private static void RemoveActiveTrollsFromTracker()
        {
            Adventure adv = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.CurrentAdventure : null;
            if (adv == null || adv.EnemiesInPlay == null)
            {
                return;
            }
            for (int i = adv.EnemiesInPlay.Count - 1; i >= 0; i--)
            {
                EnemyGroup grp = adv.EnemiesInPlay[i];
                if (grp == null) continue;
                bool isTroll = grp.UniqueNameKey == "CH2_ENEMY_TOM" ||
                               grp.UniqueNameKey == "CH2_ENEMY_BERT" ||
                               grp.UniqueNameKey == "CH2_ENEMY_WILLIAM";
                if (!isTroll) continue;

                if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.EnemyMenu != null)
                {
                    SingletonBehaviour<UI_Game>.Instance.EnemyMenu.RemoveEnemyView(grp);
                }
                if (grp.UniqueTokenId >= 0)
                {
                    adv.ReturnUniqueId(grp.UniqueTokenId, grp.IsElite);
                }
                adv.EnemiesInPlay.RemoveAt(i);
                UnityEngine.Object.Destroy(grp.gameObject);
            }
        }

        private static IEnumerator CoroutineAwardGondolinDagger()
        {
            ItemModel item = UserCollectionManager.GetItem(Chapter2Rules.ItemGondolinDaggerId, ownedOnly: false);
            if (item == null)
            {
                yield break;
            }
            item = UpgradeItemForLore(item);
            if (!SingletonBehaviour<GameData>.Instance.IsItemInInventory(item))
            {
                SingletonBehaviour<GameData>.Instance.GroupItemIds.Add(item.Id);
                if (item.Type == ItemType.Item && SingletonBehaviour<GameData>.Instance.CheckIfPartyHasSkill(229))
                {
                    AwardLore(2);
                }
                IA_LocalizationPacket msg = new IA_LocalizationPacket("UI_AWARD_ITEM_FORMATTED", LocalizationFilterType.LocalizationKey);
                msg.GetInsert(0).LocalizationKey = new LocalizationPacket(item.NameKey);
                msg.ResolveArguments();
                MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
                while (dialog.IsShowingMessage)
                {
                    yield return null;
                }
                dialog.ShowNormalMessage(msg, default(PopupOptions), fullscreenButtonEnabled: true, delegate { dialog.Close(); });
                while (dialog.IsShowingMessage)
                {
                    yield return null;
                }
            }
        }

        private static ItemModel UpgradeItemForLore(ItemModel item)
        {
            if (item != null && item.IsUpgradeable && GameData.GlobalVariables.Lore >= item.UpgradeCost && item.Upgrades != null && item.Upgrades.Length > 0)
            {
                ItemModel next = item.Upgrades[0];
                if (next != null)
                {
                    return UpgradeItemForLore(next);
                }
            }
            return item;
        }

        private static IEnumerator CoroutineAwardTitle(int titleId)
        {
            TitleModel title = UserCollectionManager.GetTitle(titleId, ownedOnly: true);
            if (title == null)
            {
                yield break;
            }
            for (int i = 0; i < SingletonBehaviour<GameData>.Instance.PlayerCount; i++)
            {
                if (SingletonBehaviour<GameData>.Instance.GetUnlockedTitleIds(i).Contains(titleId))
                {
                    yield break;
                }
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

        private static IEnumerator CoroutineTriggerTrollAbduction()
        {
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            EnsurePlanLoaded(gameMap);
            Section caveSec = (gameMap != null && State.CaveSectionId >= 0) ? gameMap.GetSection(State.CaveSectionId) : null;
            Tile caveTile = (caveSec != null && caveSec.TileCount > 0) ? caveSec.Tiles[0] : null;
            if (caveTile == null)
            {
                yield return CoroutineSpawnEnemySpecs(Chapter2Rules.GetMilestoneSpawns(1, GetPlayerCount()), null);
                yield break;
            }

            int pCount = GetPlayerCount();
            int seed = DateTime.Now.GetHashCode() ^ GameData.GlobalVariables.AdventureThreat;
            int[] victimIndices = Chapter2Rules.SelectAbductedHeroIndices(pCount, seed);
            string name0 = GetLocalizedHeroName(victimIndices[0]);
            string name1 = victimIndices.Length >= 2 ? GetLocalizedHeroName(victimIndices[1]) : string.Empty;

            State.TrollAbductionTriggered = true;
            State.AbductedHeroMask = Chapter2Rules.BuildHeroMask(victimIndices);
            SaveStateToGame();

            string removeMsg = victimIndices.Length >= 2
                ? string.Format(Localization.Get("CH2_ABDUCT_REMOVE_2", true, 0uL), name0, name1)
                : string.Format(Localization.Get("CH2_ABDUCT_REMOVE_1", true, 0uL), name0);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_ABDUCT_REMOVE", removeMsg);

            // Revela a Toca dos Trolls ja explorada como ilha isolada no meio da nevoa (padrao 17_The Barrow-Downs).
            State.MarkSectionRevealed(caveSec.Id);
            State.MarkSectionExplored(caveSec.Id);
            caveSec.gameObject.SetActive(true);
            MarkTileBoundsDirty(caveTile);
            UpdateExteriorGlobalBounds(gameMap);
            caveTile.SetSepiaTone(false, false);
            if (caveTile.SharedMaterial != null)
            {
                caveTile.SharedMaterial.SetFloat("_Alpha", 1f);
                caveTile.SharedMaterial.renderQueue = 2002;
            }
            HideNativeExploreNode(caveTile);

            SingletonBehaviour<GameController>.Instance.CurrentCamera.SetSpringEnable(false);
            SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(caveTile.Bounds.center, 0.55f, 0.45f);
            yield return new WaitForSeconds(0.55f);

            if (SingletonBehaviour<MapTileManager>.IsInitialized)
            {
                SingletonBehaviour<MapTileManager>.Instance.PerformCloudReveal(caveTile);
            }

            if (SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayRevealTile();
            }
            caveTile.SetVisibility(true, true);

            UITileCallout tileCallout = SingletonBehaviour<UI_Game>.Instance != null ? SingletonBehaviour<UI_Game>.Instance.TileCallout : null;
            if (tileCallout != null && caveTile.Model != null)
            {
                tileCallout.Load(caveTile.Model, caveTile.GetCalloutPosition());
                tileCallout.gameObject.SetActive(true);
                tileCallout.Show();
            }

            yield return new WaitForSeconds(0.35f);
            caveTile.SetHighlight(true);

            GameViewHighlight startHl = null;
            if (caveTile.Spaces != null && caveTile.Spaces.Length > 0 && caveTile.Spaces[0] != null)
            {
                TileSpace wakeSpace = caveTile.Spaces[0];
                startHl = SpawnHighlight(wakeSpace.GetCenterPosition(), wakeSpace.transform.rotation);
            }

            string tileCode = (caveTile.Model != null && !string.IsNullOrEmpty(caveTile.Model.Id)) ? caveTile.Model.Id : "311B";
            string wakeMsg = victimIndices.Length >= 2
                ? string.Format(Localization.Get("CH2_ABDUCT_WAKE_2", true, 0uL), name0, name1, tileCode)
                : string.Format(Localization.Get("CH2_ABDUCT_WAKE_1", true, 0uL), name0, tileCode);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_ABDUCT_WAKE", wakeMsg);

            ReturnHighlight(startHl);
            caveTile.SetHighlight(false);
            if (caveTile.SharedMaterial != null)
            {
                caveTile.SharedMaterial.renderQueue = -1;
            }
            if (tileCallout != null)
            {
                tileCallout.Hide();
            }

            // Revela os tokens originais da Toca (a trava da chave continua valendo!).
            yield return CoroutineRevealTokensForSection(caveSec.Id);

            // Cria e revela o encontro para se libertar dos sacos.
            SpawnAbductedSackNode(revealNow: false);
            yield return CoroutineRevealSingleToken(Chapter2Rules.TokenAbductedSack);

            // Revela vizinhos ocultos da Toca em sepia (expondo a Clareira 212B logo adiante).
            int[] adjIds = Chapter2Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(caveTile), State.RevealedSectionMask);
            if (adjIds.Length > 0)
            {
                yield return CoroutineRevealUnexploredSections(adjIds, showExploreTokensPrompt: true);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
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

        private static void SpawnAbductedSackNode(bool revealNow)
        {
            if (State.AbductionSackFreed || State.IsCoreTokenDone(Chapter2Rules.TokenAbductedSack))
            {
                return;
            }
            if (FindNodeById(Chapter2Rules.TokenAbductedSack) != null)
            {
                return;
            }
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            int secId = State.CaveSectionId;
            if (gameMap == null || secId < 0 || secId >= gameMap.SectionCount)
            {
                return;
            }
            Section caveSec = gameMap.GetSection(secId);
            if (caveSec == null || caveSec.TileCount == 0 || caveSec.Tiles[0] == null)
            {
                return;
            }
            Tile caveTile = caveSec.Tiles[0];
            int spaceIdx = GetFreeSpaceIndex(caveTile, 2);
            GameNode sackNode = CreateJourneyTokenNode(
                gameMap,
                caveTile,
                spaceIdx,
                "Ch2Token_Sack",
                Token3DManager.TokenTypes.Circle_Threat,
                Chapter2Rules.TokenAbductedSack,
                GameNodeTypes.Threat,
                Vector3.zero,
                claimSpaceNode: true);
            if (sackNode != null)
            {
                if (revealNow)
                {
                    RevealedTokenIds.Add(Chapter2Rules.TokenAbductedSack);
                    sackNode.gameObject.SetActive(true);
                    sackNode.Reveal(false, 0f);
                    EnsureFallingNodeSettled(sackNode);
                }
                else
                {
                    sackNode.Hide(false);
                    sackNode.gameObject.SetActive(false);
                }
            }
        }

        private static void SpawnTrollKeyNode(bool revealNow)
        {
            if (State.HasCaveKey || State.IsCoreTokenDone(Chapter2Rules.TokenTrollKey))
            {
                return;
            }
            if (FindNodeById(Chapter2Rules.TokenTrollKey) != null)
            {
                return;
            }
            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            int secId = State.ClearingSectionId >= 0 ? State.ClearingSectionId : 0;
            if (gameMap == null || secId >= gameMap.SectionCount || gameMap.Sections[secId].TileCount == 0)
            {
                return;
            }
            Tile tile = gameMap.Sections[secId].Tiles[0];
            int idx = GetFreeSpaceIndex(tile, 1);
            GameNode keyNode = CreateJourneyTokenNode(gameMap, tile, idx, "Ch2Token_Key", Token3DManager.TokenTypes.Circle_Search, Chapter2Rules.TokenTrollKey, GameNodeTypes.Encounter, Vector3.zero, claimSpaceNode: true);
            if (keyNode != null)
            {
                if (revealNow)
                {
                    RevealedTokenIds.Add(Chapter2Rules.TokenTrollKey);
                    keyNode.gameObject.SetActive(true);
                    keyNode.Reveal(false, 0f);
                    EnsureFallingNodeSettled(keyNode);
                }
                else
                {
                    keyNode.Hide(false);
                    keyNode.gameObject.SetActive(false);
                }
            }
        }

        private static void CreatePlannedTokensForTile(Map map, Tile tile, Chapter2TilePlan slot, bool revealNow)
        {
            if (slot == null || tile == null)
            {
                return;
            }
            if (slot.PrimaryTokenId > 0 && !State.IsTokenDone(slot.PrimaryTokenId))
            {
                int idx = GetFreeSpaceIndex(tile, 0);
                CreateEncounterNode(map, tile, idx, slot.PrimaryTokenId, revealNow);
            }
            if (slot.SecondaryTokenId > 0 && !State.IsTokenDone(slot.SecondaryTokenId))
            {
                int idx = GetFreeSpaceIndex(tile, 1);
                CreateEncounterNode(map, tile, idx, slot.SecondaryTokenId, revealNow);
            }
            if (slot.TerrainTokenId > 0)
            {
                CreateTerrainOrDarknessNode(map, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), new Vector3(0.45f, -0.35f, 0f), revealNow);
            }
            if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId))
            {
                CreateTerrainOrDarknessNode(map, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, new Vector3(-0.45f, -0.35f, 0f), revealNow);
            }
        }

        private static void EnsureSavedTokensForSlot(Map gameMap, Tile tile, Chapter2TilePlan slot)
        {
            if (slot.PrimaryTokenId > 0 && !State.IsTokenDone(slot.PrimaryTokenId) && FindNodeById(slot.PrimaryTokenId) == null)
            {
                CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 0), slot.PrimaryTokenId, revealNow: true);
            }
            if (slot.SecondaryTokenId > 0 && !State.IsTokenDone(slot.SecondaryTokenId) && FindNodeById(slot.SecondaryTokenId) == null)
            {
                CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 1), slot.SecondaryTokenId, revealNow: true);
            }
            if (slot.TerrainTokenId > 0 && FindNodeById(slot.TerrainTokenId) == null)
            {
                CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), new Vector3(0.45f, -0.35f, 0f), revealNow: true);
            }
            if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
            {
                CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, new Vector3(-0.45f, -0.35f, 0f), revealNow: true);
            }
        }

        private static bool ShouldDarknessBeCleared(int darknessTokenId)
        {
            if (darknessTokenId == Chapter2Rules.TokenDarknessClearing && State.AreTrollsResolved()) return true;
            if (darknessTokenId == Chapter2Rules.TokenDarknessCave && State.HasCaveKey) return true;
            return false;
        }

        private static void CreateEncounterNode(Map map, Tile tile, int spaceIdx, int tokenId, bool revealNow)
        {
            Token3DManager.TokenTypes tType = GetEncounterTokenType(tokenId);
            if (!Chapter2Rules.IsValidSpawnedCircleToken((int)tType))
            {
                return;
            }
            GameNodeTypes nType = Chapter2Rules.IsThreatTokenId(tokenId) ? GameNodeTypes.Threat : GameNodeTypes.Encounter;
            GameNode node = CreateJourneyTokenNode(map, tile, spaceIdx, "Ch2Token_" + tokenId, tType, tokenId, nType, Vector3.zero, claimSpaceNode: true);
            if (node == null) return;
            if (revealNow)
            {
                RevealedTokenIds.Add(tokenId);
                node.gameObject.SetActive(true);
                node.Reveal(false, 0f);
                EnsureFallingNodeSettled(node);
            }
            else
            {
                node.Hide(false);
                node.gameObject.SetActive(false);
            }
        }

        private static void CreateTerrainOrDarknessNode(Map map, Tile tile, int tokenId, GameNodeTypes nType, Token3DManager.TokenTypes tType, Vector3 fallbackOffset, bool revealNow)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return;
            }
            int freeIdx = -1;
            for (int i = 0; i < tile.Spaces.Length; i++)
            {
                if (tile.Spaces[i] != null && tile.Spaces[i].Node == null)
                {
                    freeIdx = i;
                    break;
                }
            }
            bool claimSpace = freeIdx >= 0;
            int idx = claimSpace ? freeIdx : 0;
            Vector3 offset = claimSpace ? Vector3.zero : fallbackOffset;

            GameNode node = CreateJourneyTokenNode(map, tile, idx, "Ch2Node_" + tokenId, tType, tokenId, nType, offset, claimSpace);
            if (node == null) return;
            if (revealNow)
            {
                RevealedTokenIds.Add(tokenId);
                node.gameObject.SetActive(true);
                node.Reveal(false, 0f);
                EnsureFallingNodeSettled(node);
                if (nType == GameNodeTypes.Terrain)
                {
                    ApplyTerrainVisualMode(node);
                }
            }
            else
            {
                node.Hide(false);
                node.gameObject.SetActive(false);
            }
        }

        private static GameNode CreateJourneyTokenNode(Map map, Tile tile, int spaceIndex, string name, Token3DManager.TokenTypes tokenType, int uniqueId, GameNodeTypes nodeType, Vector3 offset, bool claimSpaceNode)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return null;
            }
            int idx = Mathf.Clamp(spaceIndex, 0, tile.Spaces.Length - 1);
            TileSpace space = tile.Spaces[idx];
            Vector3 pos = (space.NodePosition != null ? space.NodePosition.position : space.GetCenterPosition()) + offset;
            pos.z = -0.05f;

            GameObject go = new GameObject(name);
            go.transform.position = pos;
            go.transform.SetParent(map.transform);

            GameNode node = go.AddComponent<GameNode>();
            node.Space = space;
            node.NodeType = nodeType;
            node.Token3DType = tokenType;
            node.UniqueTokenId = uniqueId;
            if (claimSpaceNode && space.Node == null)
            {
                space.Node = node;
            }
            return node;
        }

        private static IEnumerator CoroutineRevealTokensForSection(int sectionId)
        {
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            EnsurePlanLoaded(gameMap);
            Chapter2TilePlan slot = GetPlanForSection(sectionId);
            if (slot == null)
            {
                yield break;
            }
            Section sec = gameMap != null ? gameMap.GetSection(sectionId) : null;
            Tile tile = (sec != null && sec.TileCount > 0) ? sec.Tiles[0] : null;
            if (tile != null)
            {
                if (slot.TerrainTokenId > 0 && FindNodeById(slot.TerrainTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), new Vector3(0.45f, -0.35f, 0f), revealNow: false);
                }
                if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, new Vector3(-0.45f, -0.35f, 0f), revealNow: false);
                }
                if (slot.PrimaryTokenId > 0 && !State.IsTokenDone(slot.PrimaryTokenId) && FindNodeById(slot.PrimaryTokenId) == null)
                {
                    CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 0), slot.PrimaryTokenId, revealNow: false);
                }
                if (slot.SecondaryTokenId > 0 && !State.IsTokenDone(slot.SecondaryTokenId) && FindNodeById(slot.SecondaryTokenId) == null)
                {
                    CreateEncounterNode(gameMap, tile, GetFreeSpaceIndex(tile, 1), slot.SecondaryTokenId, revealNow: false);
                }
            }
            if (slot.TerrainTokenId > 0)
            {
                yield return CoroutineRevealTerrainNode(slot.TerrainTokenId);
            }
            if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId))
            {
                yield return CoroutineRevealDarknessNode(slot.DarknessTokenId);
            }
            if (slot.PrimaryTokenId > 0)
            {
                yield return CoroutineRevealSingleToken(slot.PrimaryTokenId);
            }
            if (slot.SecondaryTokenId > 0)
            {
                yield return CoroutineRevealSingleToken(slot.SecondaryTokenId);
            }
        }

        private static IEnumerator CoroutineRevealTerrainNode(int tokenId)
        {
            if (tokenId <= 0 || RevealedTokenIds.Contains(tokenId))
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

            GameViewHighlight hl = SpawnHighlight(node.transform.position, node.transform.rotation);
            RevealedTokenIds.Add(tokenId);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            string entry = "\t1 " + Localization.Get(GetTerrainNameKey(tokenId), true, 0uL);
            string terrainMsg = string.Format(Localization.Get("UI_TERRAIN_NODES_REVEAL_FORMATTED", true, 0uL), entry);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_PLACE_TERRAIN", terrainMsg);

            ApplyTerrainVisualMode(node);
            if (!FFGPlayerPrefs.GetBool("PREF_BB_CLASSIC") && SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayBoardElementPoof();
            }
            ReturnHighlight(hl);
        }

        private static IEnumerator CoroutineRevealDarknessNode(int tokenId)
        {
            if (tokenId <= 0 || RevealedTokenIds.Contains(tokenId))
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

            GameViewHighlight hl = SpawnHighlight(node.transform.position, node.transform.rotation);
            RevealedTokenIds.Add(tokenId);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            yield return CoroutineShowDialogue("CH2_PLACE_DARKNESS");
            ReturnHighlight(hl);
        }

        private static IEnumerator CoroutineRevealSingleToken(int tokenId)
        {
            if (tokenId <= 0 || State.IsTokenDone(tokenId))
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

            GameViewHighlight hl = SpawnHighlight(node.transform.position, node.transform.rotation);
            RevealedTokenIds.Add(tokenId);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            yield return CoroutineShowPlaceTokenMessage(tokenId);
            ReturnHighlight(hl);
        }

        private static IEnumerator CoroutineShowPlaceTokenMessage(int tokenId)
        {
            string templateKey = "PLACE_SEARCH";
            if (Chapter2Rules.IsPersonTokenId(tokenId)) templateKey = "PLACE_PERSON";
            else if (Chapter2Rules.IsThreatTokenId(tokenId)) templateKey = "PLACE_THREAT";

            string flavor = Localization.Get(GetPlaceFlavorKey(tokenId), true, 0uL);
            string msg = string.Format(Localization.Get(templateKey, true, 0uL), flavor);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_PLACE_TOKEN", msg);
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
                if (sec == null || sec.Tiles == null || sec.TileCount == 0) continue;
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
                    yield return CoroutineShowDialogue(revealedList.Count > 1 ? "UI_PLACE_EXPLORE_TOKENS" : "UI_PLACE_EXPLORE_TOKEN");
                }
            }
        }

        private static IEnumerator CoroutineRevealSingleTile(Tile tile, bool leaveSepiaAndShowExplore)
        {
            if (tile == null) yield break;
            if (tile.Section != null) tile.Section.gameObject.SetActive(true);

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
            if (tile.SharedMaterial != null) tile.SharedMaterial.renderQueue = 2002;

            if (tileCallout != null && tile.Model != null)
            {
                tileCallout.Load(tile.Model, tile.GetCalloutPosition());
                tileCallout.gameObject.SetActive(true);
                tileCallout.Show();
            }

            yield return new WaitForSeconds(0.4f);
            tile.SetHighlight(true);

            string tileName = (tile.Model != null && !string.IsNullOrEmpty(tile.Model.Id)) ? tile.Model.Id : tile.name;
            string placeMsg = string.Format(Localization.Get("UI_SECTION_REVEAL_PLACE_TILE_FORMATTED", true, 0uL), tileName);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_PLACE_TILE", placeMsg);

            if (tile.SharedMaterial != null) tile.SharedMaterial.renderQueue = -1;
            tile.SetHighlight(false);
            if (tileCallout != null) tileCallout.Hide();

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
            if (startTile == null || startTile.Spaces == null || startTile.Spaces.Length == 0) yield break;
            TileSpace space = startTile.Spaces[0];
            Vector3 center = space.GetCenterPosition();
            GameViewHighlight highlight = SpawnHighlight(center, space.transform.rotation);
            SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(center, 0.8f, 0.45f);
            yield return new WaitForSeconds(0.45f);
            yield return CoroutineShowDialogue("CH2_PLACE_HEROES_START");
            ReturnHighlight(highlight);
        }

        private static void UpdateHudObjectiveAndRules()
        {
            UI_Game ui = SingletonBehaviour<UI_Game>.Instance;
            if (ui == null) return;
            if (ui.LabelObjective != null)
            {
                string key = Chapter2Rules.GetObjectiveKey(State);
                if (key == "CH2_OBJ_ACT2_TROLLS")
                {
                    string formatted = string.Format(
                        Localization.Get(key, true, 0uL),
                        State.DawnProgress,
                        Chapter2Rules.GetDawnTarget(GetPlayerCount()));
                    Localization.ReplaceKey("CH2_DYNAMIC_OBJ", formatted);
                    ui.LabelObjective.UpdateLocalization("CH2_DYNAMIC_OBJ");
                }
                else
                {
                    ui.LabelObjective.UpdateLocalization(key);
                }
            }
            ui.ClearAdventureRules();
        }

        private static void EndChapterToRest(bool isVictory)
        {
            Chapter1Controller.EnsureCustomAdventuresRegisteredInCollection();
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

                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh2TrollsPetrified, State.TrollsPetrified);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh2TrollsDefeated, State.TrollsDefeatedInCombat);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh2PoniesSaved, State.PoniesSaved);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh2GondolinDagger, State.GondolinDaggerAwarded);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter2Rules.ChainCh2ThreatFallback, State.AlternativeEndingTriggered || !isVictory);

                if (!serialized.CompletedAdventureIds.Contains(Chapter2Rules.AdventureId))
                {
                    if (SingletonBehaviour<GameData>.Instance != null)
                    {
                        int xpAward = isVictory ? 4 : 2;
                        int pCount = SingletonBehaviour<GameData>.Instance.PlayerCount;
                        for (int i = 0; i < pCount; i++)
                        {
                            int roleId = SingletonBehaviour<GameData>.Instance.GetHeroRoleId(i);
                            if (roleId >= 0)
                            {
                                int curXp = Mathf.Max(0, SingletonBehaviour<GameData>.Instance.GetAvailableXP(i, roleId));
                                SingletonBehaviour<GameData>.Instance.SetAvailableXP(i, roleId, curXp + xpAward);
                            }
                        }
                    }
                    serialized.CompletedAdventureIds.Add(Chapter2Rules.AdventureId);
                }

                // Mantem CurrentAdventureId valido (9902) para LevelLoader.CoroutineGameToRestScene ate o Cap 3 existir.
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

        private static IEnumerator CoroutineSelectHeroForMessage(string textOrKey, Action<int> onHeroChosen, bool rawText)
        {
            Hero[] players = SingletonBehaviour<GameData>.Instance.Players;
            if (players == null || players.Length == 0) yield break;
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
            while (dialog.IsShowingMessage) yield return null;

            LocalizationPacket packet;
            if (rawText)
            {
                const string dynKey = "CH2_DYNAMIC_HERO_SELECT";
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
                delegate(bool wasSkipped) { done = true; dialog.Close(false, null); },
                delegate(int idx) { selectedIndex = idx; },
                canSkip: false);

            while (!done || dialog.IsShowingMessage) yield return null;

            if (onHeroChosen != null)
            {
                onHeroChosen(Mathf.Clamp(selectedIndex, 0, players.Length - 1));
                yield return null;
                while (dialog.IsShowingMessage) yield return null;
            }
        }

        private static IEnumerator CoroutineAskCounterValue(string rawPrompt, int maxValue, Action<int> onResult)
        {
            int safeMax = maxValue < 1 ? 1 : maxValue;
            ChallengeValue = 0;
            AwaitingChallengeCallback = true;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage) yield return null;

            MessageButtonController buttonController = MessagePopupButtonControllerField != null
                ? MessagePopupButtonControllerField.GetValue(dialog) as MessageButtonController
                : null;

            const string dynKey = "CH2_DYNAMIC_CHALLENGE";
            Localization.ReplaceKey(dynKey, rawPrompt);
            dialog.ShowChallengeMessage(
                new LocalizationPacket(dynKey),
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
                    if (buttonController != null && ButtonControllerSumField != null)
                    {
                        ButtonControllerSumField.SetValue(buttonController, ChallengeValue - delta);
                    }
                });

            while (AwaitingChallengeCallback || dialog.IsShowingMessage) yield return null;
            if (onResult != null) onResult(ChallengeValue);
        }

        private static IEnumerator CoroutineShowDialogue(string locKey)
        {
            if (string.IsNullOrEmpty(locKey)) yield break;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage) yield return null;
            dialog.ShowNormalMessage(
                new LocalizationPacket(locKey),
                default(PopupOptions),
                fullscreenButtonEnabled: true,
                delegate { dialog.Close(); });
            while (dialog.IsShowingMessage) yield return null;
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

        private static void EnsureTerrainPoolsLoaded()
        {
            Token3DManager tm = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.Tokens3DManager
                : null;
            if (tm == null) return;
            if (tm.PoolTerrainSmallCircleTokens == null ||
                tm.PoolTerrainLargeCircleTokens == null ||
                tm.PoolTerrainSmallRectangleTokens == null ||
                tm.PoolPiecesFire == null ||
                tm.PoolPiecesBushes == null ||
                tm.PoolPiecesFog == null ||
                tm.PoolPiecesPits == null ||
                tm.PoolPiecesWebs == null ||
                tm.PoolPiecesRocks == null ||
                tm.PoolPiecesLogs == null ||
                tm.PoolPiecesChests == null)
            {
                tm.LoadTerrainPrefabPools();
            }
        }

        private static void ApplyTerrainVisualMode(GameNode node)
        {
            if (node == null || node.NodeType != GameNodeTypes.Terrain) return;
            bool isFull3D = !FFGPlayerPrefs.GetBool("PREF_BB_CLASSIC");
            if (node.Full3DMesh != null)
            {
                node.Full3DMesh.SetActive(isFull3D);
                if (node.Token3D != null) node.Token3D.SetActive(!isFull3D);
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

        private static GameViewHighlight SpawnHighlight(Vector3 pos, Quaternion rot)
        {
            if (SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                return SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Spawn<GameViewHighlight>(pos.x, pos.y, -0.01f, rot);
            }
            return null;
        }

        private static void ReturnHighlight(GameViewHighlight hl)
        {
            if (hl != null && SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Return(hl.gameObject);
            }
        }

        private static List<Tile> CollectCuratedJourneyCandidates(TileBucket bucket, int targetCount)
        {
            List<Tile> chosen = new List<Tile>(targetCount);
            if (bucket == null || bucket.Tiles == null) return chosen;

            Dictionary<string, Tile> byId = new Dictionary<string, Tile>(StringComparer.Ordinal);
            for (int i = 0; i < bucket.Tiles.Length; i++)
            {
                Tile t = bucket.Tiles[i];
                if (t == null || t.Model == null || string.IsNullOrEmpty(t.Model.Id)) continue;
                if (UserCollectionManager.GetTile(t.Model.Id, ownedOnly: true) == null) continue;
                if (!byId.ContainsKey(t.Model.Id)) byId[t.Model.Id] = t;
            }

            HashSet<string> usedPhys = new HashSet<string>(StringComparer.Ordinal);
            for (int slot = 0; slot < targetCount; slot++)
            {
                string preferred = Chapter2Rules.GetPreferredTileId(slot);
                Tile match = null;
                if (!string.IsNullOrEmpty(preferred))
                {
                    string phys = Chapter2Rules.GetPhysicalTileNumber(preferred);
                    if (!usedPhys.Contains(phys) && byId.TryGetValue(preferred, out match))
                    {
                        usedPhys.Add(phys);
                    }
                    else
                    {
                        match = null;
                    }
                }
                if (match == null)
                {
                    string fb = Chapter2Rules.GetFallbackTileIdFor(preferred);
                    if (!string.IsNullOrEmpty(fb))
                    {
                        string fbPhys = Chapter2Rules.GetPhysicalTileNumber(fb);
                        if (!usedPhys.Contains(fbPhys) && byId.TryGetValue(fb, out match))
                        {
                            usedPhys.Add(fbPhys);
                        }
                        else
                        {
                            match = null;
                        }
                    }
                }
                if (match != null && !chosen.Contains(match))
                {
                    chosen.Add(match);
                }
            }
            return chosen;
        }

        private static bool TryAttachCandidateTile(Tile candidate, TileBucket bucket, Map map, int placedCount, HashSet<int> usedTileHashes, System.Random rng, List<Section> preferredTargets)
        {
            int hashId = candidate.Model.HashId;
            int otherHashId = candidate.Model.OtherSideHashId;
            if (usedTileHashes.Contains(hashId) || (otherHashId != 0 && usedTileHashes.Contains(otherHashId)))
            {
                return false;
            }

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
                List<Section> targets = (preferredTargets != null && preferredTargets.Count > 0)
                    ? preferredTargets
                    : BuildBranchingTargetSections(map, placedCount);
                attached = TrySnapSectionToMap(section, tile, map, targets, rng);
                if (!attached && preferredTargets != null)
                {
                    attached = TrySnapSectionToMap(section, tile, map, BuildBranchingTargetSections(map, placedCount), rng);
                }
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
            usedTileHashes.Add(hashId);
            if (otherHashId != 0) usedTileHashes.Add(otherHashId);
            return true;
        }

        private static List<Section> BuildBranchingTargetSections(Map map, int placedCount)
        {
            List<Section> targets = new List<Section>(map.SectionCount);
            if (placedCount <= 2)
            {
                Section startSec = map.GetSection(0);
                if (startSec != null) targets.Add(startSec);
                for (int i = map.SectionCount - 1; i >= 1; i--) targets.Add(map.Sections[i]);
            }
            else
            {
                for (int i = map.SectionCount - 1; i >= 0; i--) targets.Add(map.Sections[i]);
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

        private static IEnumerator CoroutineShowDirectionalLandmarkHintIfApplicable(int originSecId, int tokenId, Chapter2Resolution res)
        {
            if (res == null || !res.Passed || State.ClearingSectionId < 0 || State.IsSectionExplored(State.ClearingSectionId))
            {
                yield break;
            }
            bool isHintEncounter =
                tokenId == Chapter2Rules.TokenWatchHillLookout ||
                tokenId == Chapter2Rules.TokenCampDwarves ||
                tokenId == Chapter2Rules.TokenCabinSurvivor ||
                tokenId == Chapter2Rules.TokenHollowTracks ||
                tokenId == Chapter2Rules.TokenRidgeVantage ||
                (tokenId == Chapter2Rules.TokenRuinsAmbush && res.ClueDelta > 0);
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
            int nextLandmarkSec = MapTopologyRules.FindNextLandmarkSectionOnPath(parents, originSecId, State.ClearingSectionId);
            if (nextLandmarkSec < 0)
            {
                yield return CoroutineShowDialogue("CH2_HINT_NEAR_OBJECTIVE");
                yield break;
            }

            Section lmSec = gameMap.GetSection(nextLandmarkSec);
            string tileId = (lmSec != null && lmSec.TileCount > 0 && lmSec.Tiles[0] != null && lmSec.Tiles[0].Model != null)
                ? lmSec.Tiles[0].Model.Id
                : string.Empty;
            string phrase = MapTopologyRules.GetLandmarkPhraseForTileId(tileId, Chapter2Rules.AdventureId);
            string formatted = string.Format(Localization.Get("CH2_HINT_LANDMARK_FMT", true, 0uL), phrase);
            yield return CoroutineShowRawDialogue("CH2_DYNAMIC_DIRECTION_HINT", formatted);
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

        private static List<Section> BuildNearClearingTargetSections(Map map, int clearingSectionId)
        {
            List<Section> list = new List<Section>(map.SectionCount);
            Section clearing = clearingSectionId >= 0 ? map.GetSection(clearingSectionId) : null;
            if (clearing != null)
            {
                list.Add(clearing);
                CalculateConnectedSpaces(map);
                if (clearing.TileCount > 0)
                {
                    int[] adj = GetAdjacentSectionIds(clearing.Tiles[0]);
                    for (int i = 0; i < adj.Length; i++)
                    {
                        Section nb = map.GetSection(adj[i]);
                        if (nb != null && !list.Contains(nb)) list.Add(nb);
                    }
                }
            }
            for (int i = map.SectionCount - 1; i >= 0; i--)
            {
                if (map.Sections[i] != null && !list.Contains(map.Sections[i])) list.Add(map.Sections[i]);
            }
            return list;
        }

        private static bool TrySnapSectionToMap(Section newSection, Tile newTile, Map map, List<Section> preferredTargets, System.Random rng)
        {
            EdgeData[] localEdges = newSection.LocalOutsideEdges;
            if (localEdges == null || localEdges.Length == 0 || newTile == null) return false;

            for (int t = 0; t < preferredTargets.Count; t++)
            {
                Section target = preferredTargets[t];
                if (target == null || target.LocalOutsideEdges == null || target.LocalOutsideEdges.Length == 0) continue;

                int startTarget = rng.Next(target.LocalOutsideEdges.Length);
                for (int te = 0; te < target.LocalOutsideEdges.Length; te++)
                {
                    EdgeData targetEdgeData = target.LocalOutsideEdges[(startTarget + te) % target.LocalOutsideEdges.Length];
                    HexCoordinates targetHex = target.GetHex(targetEdgeData.TileId, targetEdgeData.Coords, false);
                    if (targetHex == null || targetHex.Tile == null) continue;
                    Edge targetEdge = targetHex.Tile.GetEdge(targetEdgeData.Coords, targetEdgeData.DirectionIndex, false);
                    if (targetEdge == null || !targetEdge.IsConnectableEdge) continue;

                    int startLocal = rng.Next(localEdges.Length);
                    for (int le = 0; le < localEdges.Length; le++)
                    {
                        EdgeData localEdgeData = localEdges[(startLocal + le) % localEdges.Length];
                        HexCoordinates localHex = newSection.GetHex(localEdgeData.TileId, localEdgeData.Coords, false);
                        if (localHex == null || localHex.Tile == null) continue;
                        Edge localEdge = localHex.Tile.GetEdge(localEdgeData.Coords, localEdgeData.DirectionIndex, false);
                        if (localEdge == null || !localEdge.IsConnectableEdge || !Edge.IsConnection(localEdge, targetEdge)) continue;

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
            if (localOutsideEdges == null) return true;
            for (int i = 0; i < localOutsideEdges.Length; i++)
            {
                EdgeData ed = localOutsideEdges[i];
                HexCoordinates hexA = candidate.GetHex(ed.TileId, ed.Coords, false);
                if (hexA == null || hexA.Tile == null) continue;
                int rotA = hexA.Tile.GetRotationIntervals(false);
                int globalDirA = HexMath.RotateDirection(ed.DirectionIndex, rotA);
                HexCube neighborCube = HexMath.GetCubeNeighbor(hexA.GlobalCoords, globalDirA);
                HexCoordinates hexB = map.GetHex(neighborCube, true);
                if (hexB == null || hexB.Tile == null) continue;
                int globalDirB = HexMath.FlipDirection(globalDirA);
                Edge edgeA = hexA.Tile.GetEdge(hexA.GlobalCoords, globalDirA, true);
                Edge edgeB = hexB.Tile.GetEdge(hexB.GlobalCoords, globalDirB, true);
                if (!Edge.CanMatch(edgeA, edgeB)) return false;
            }
            return true;
        }

        private static bool OverlapsAnySection(Section candidate, Map map)
        {
            for (int i = 0; i < map.SectionCount; i++)
            {
                if (candidate.Overlaps(map.Sections[i])) return true;
            }
            return false;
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
                        if (tile.Spaces[s].ConnectedSpaces == null) tile.Spaces[s].ConnectedSpaces = new List<TileSpace>(8);
                        else tile.Spaces[s].ConnectedSpaces.Clear();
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
                            if (hexB == null || hexB.Space == null || hexA.Space == hexB.Space) continue;
                            Edge edgeA = tile.GetEdge(hexA.GlobalCoords, dir, true);
                            Edge edgeB = hexB.Tile.GetEdge(hexB.GlobalCoords, HexMath.FlipDirection(dir), true);
                            if (Edge.IsConnection(edgeA, edgeB))
                            {
                                if (!hexA.Space.ConnectedSpaces.Contains(hexB.Space)) hexA.Space.ConnectedSpaces.Add(hexB.Space);
                                if (!hexB.Space.ConnectedSpaces.Contains(hexA.Space)) hexB.Space.ConnectedSpaces.Add(hexA.Space);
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
            for (int i = 0; i < count; i++) dist[i] = -1;
            if (startSectionId < 0 || startSectionId >= count) return dist;
            Queue<int> queue = new Queue<int>();
            dist[startSectionId] = 0;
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
            if (tile == null || tile.Spaces == null || tile.Section == null) return result.ToArray();
            int ownId = tile.Section.Id;
            for (int i = 0; i < tile.Spaces.Length; i++)
            {
                TileSpace sp = tile.Spaces[i];
                if (sp == null || sp.ConnectedSpaces == null) continue;
                for (int k = 0; k < sp.ConnectedSpaces.Count; k++)
                {
                    TileSpace nb = sp.ConnectedSpaces[k];
                    if (nb != null && nb.Tile != null && nb.Tile.Section != null)
                    {
                        int nbId = nb.Tile.Section.Id;
                        if (nbId != ownId && !result.Contains(nbId)) result.Add(nbId);
                    }
                }
            }
            return result.ToArray();
        }

        private static string[] ExtractSectionTileIds(Map map)
        {
            string[] ids = new string[map.SectionCount];
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                ids[i] = (sec != null && sec.TileCount > 0 && sec.Tiles[0] != null && sec.Tiles[0].Model != null)
                    ? sec.Tiles[0].Model.Id
                    : string.Empty;
            }
            return ids;
        }

        private static void UpdateExteriorGlobalBounds(Map map)
        {
            if (map == null || !SingletonBehaviour<MapTileManager>.IsInitialized) return;
            List<Tile> visibleTiles = new List<Tile>(map.SectionCount);
            for (int i = 0; i < map.SectionCount; i++)
            {
                Section sec = map.Sections[i];
                if (sec == null || sec.Tiles == null) continue;
                for (int t = 0; t < sec.TileCount; t++)
                {
                    if (sec.Tiles[t] != null && State.IsSectionRevealed(sec.Id)) visibleTiles.Add(sec.Tiles[t]);
                }
            }
            if (visibleTiles.Count > 0)
            {
                Bounds b = MapTileManager.CalculateBounds(visibleTiles);
                SingletonBehaviour<MapTileManager>.Instance.SetGlobalBounds(b);
                SingletonBehaviour<MapTileManager>.Instance.SetVisibleBounds(b);
            }
        }

        private static int GetFreeSpaceIndex(Tile tile, int preferredIndex)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0) return 0;
            int idx = Mathf.Clamp(preferredIndex, 0, tile.Spaces.Length - 1);
            if (tile.Spaces[idx] != null && tile.Spaces[idx].Node == null) return idx;
            for (int i = 0; i < tile.Spaces.Length; i++)
            {
                if (tile.Spaces[i] != null && tile.Spaces[i].Node == null) return i;
            }
            return idx;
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
            if (comp == null) return;
            Behaviour[] behaviours = comp.GetComponentsInChildren<Behaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Name == "PlayMakerFSM")
                {
                    behaviours[i].enabled = false;
                }
            }
        }

        private static void DeactivateTileBucket(TileBucket bucket)
        {
            if (bucket == null) return;
            bucket.gameObject.SetActive(false);
            if (bucket.Tiles != null)
            {
                for (int i = 0; i < bucket.Tiles.Length; i++)
                {
                    if (bucket.Tiles[i] != null) bucket.Tiles[i].gameObject.SetActive(false);
                }
            }
        }

        private static TileBucket GetStandardTilesBucket()
        {
            GameObject go = GameObject.FindGameObjectWithTag("StandardTiles");
            return go != null ? go.GetComponent<TileBucket>() : null;
        }

        private static Chapter2TilePlan GetPlanForSection(int sectionId)
        {
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Index == sectionId) return CurrentPlan[i];
            }
            return null;
        }

        private static string GetFlavorKeyForSection(int sectionId)
        {
            Chapter2TilePlan slot = GetPlanForSection(sectionId);
            return slot != null ? slot.FlavorKey : "CH2_TILE_DESC_EXTRA_HOLLOW";
        }

        private static Token3DManager.TokenTypes GetEncounterTokenType(int tokenId)
        {
            if (Chapter2Rules.IsThreatTokenId(tokenId)) return Token3DManager.TokenTypes.Circle_Threat;
            if (tokenId == Chapter2Rules.TokenCampGandalf || tokenId == Chapter2Rules.TokenWatchHillLookout || tokenId == Chapter2Rules.TokenCabinSurvivor)
                return Token3DManager.TokenTypes.Circle_Human;
            if (tokenId == Chapter2Rules.TokenCampDwarves || tokenId == Chapter2Rules.TokenCapturedPonies)
                return Token3DManager.TokenTypes.Circle_Dwarf;
            return Token3DManager.TokenTypes.Circle_Search;
        }

        private static string GetTerrainNameKey(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenTerrainCampFire || tokenId == Chapter2Rules.TokenTerrainTrollFire)
                return "TERRAIN_NODE_FIRE";
            if (tokenId == Chapter2Rules.TokenTerrainBushes) return "TERRAIN_NODE_BUSHES";
            if (tokenId == Chapter2Rules.TokenTerrainFog) return "TERRAIN_NODE_FOG";
            if (tokenId == Chapter2Rules.TokenTerrainPit) return "TERRAIN_NODE_PITS";
            if (tokenId == Chapter2Rules.TokenTerrainWeb) return "TERRAIN_NODE_WEB";
            if (tokenId == Chapter2Rules.TokenTerrainRocks) return "TERRAIN_NODE_ROCKS";
            if (tokenId == Chapter2Rules.TokenTerrainLog) return "TERRAIN_NODE_LOG";
            return "TERRAIN_NODE_CHEST";
        }

        private static Token3DManager.TokenTypes GetTerrainType(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenTerrainCampFire || tokenId == Chapter2Rules.TokenTerrainTrollFire)
                return Token3DManager.TokenTypes.Terrain_Fire;
            if (tokenId == Chapter2Rules.TokenTerrainBushes) return Token3DManager.TokenTypes.Terrain_Bushes;
            if (tokenId == Chapter2Rules.TokenTerrainFog) return Token3DManager.TokenTypes.Terrain_Fog;
            if (tokenId == Chapter2Rules.TokenTerrainPit) return Token3DManager.TokenTypes.Terrain_Pit;
            if (tokenId == Chapter2Rules.TokenTerrainWeb) return Token3DManager.TokenTypes.Terrain_Web;
            if (tokenId == Chapter2Rules.TokenTerrainRocks) return Token3DManager.TokenTypes.Terrain_Rocks;
            if (tokenId == Chapter2Rules.TokenTerrainLog) return Token3DManager.TokenTypes.Terrain_Log;
            if (tokenId == Chapter2Rules.TokenTerrainChest) return Token3DManager.TokenTypes.Terrain_Chest;
            return Token3DManager.TokenTypes.Terrain_Rocks;
        }

        private static string GetTerrainInfoKey(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenTerrainCampFire || tokenId == Chapter2Rules.TokenTerrainTrollFire)
                return "TERRAIN_NODE_INFO_FIRE";
            if (tokenId == Chapter2Rules.TokenTerrainBushes) return "TERRAIN_NODE_INFO_BUSHES";
            if (tokenId == Chapter2Rules.TokenTerrainFog) return "TERRAIN_NODE_INFO_FOG";
            if (tokenId == Chapter2Rules.TokenTerrainPit) return "TERRAIN_NODE_INFO_PITS";
            if (tokenId == Chapter2Rules.TokenTerrainWeb) return "TERRAIN_NODE_INFO_WEB";
            if (tokenId == Chapter2Rules.TokenTerrainRocks) return "TERRAIN_NODE_INFO_ROCKS";
            if (tokenId == Chapter2Rules.TokenTerrainLog) return "TERRAIN_NODE_INFO_LOG";
            return "CH2_TERRAIN_CHEST";
        }

        private static string GetPlaceFlavorKey(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenEastRoadTracks) return "CH2_EAST_ROAD_PLACE";
            if (tokenId == Chapter2Rules.TokenHoarwellBridge) return "CH2_BRIDGE_PLACE";
            if (tokenId == Chapter2Rules.TokenMudPitTrap) return "CH2_MUD_PLACE";
            if (tokenId == Chapter2Rules.TokenCampGandalf) return "CH2_CAMP_GANDALF_PLACE";
            if (tokenId == Chapter2Rules.TokenCampDwarves) return "CH2_CAMP_DWARVES_PLACE";
            if (tokenId == Chapter2Rules.TokenWatchHillLookout) return "CH2_WATCH_HILL_PLACE";
            if (tokenId == Chapter2Rules.TokenRuinsAmbush) return "CH2_RUINS_PLACE";
            if (tokenId == Chapter2Rules.TokenBrambleSpider) return "CH2_SPIDER_PLACE";
            if (tokenId == Chapter2Rules.TokenBramblePony) return "CH2_BRAMBLE_PONY_PLACE";
            if (tokenId == Chapter2Rules.TokenGloomShadow) return "CH2_GLOOM_PLACE";
            if (tokenId == Chapter2Rules.TokenCabinSurvivor) return "CH2_CABIN_SURVIVOR_PLACE";
            if (tokenId == Chapter2Rules.TokenCabinSupplies) return "CH2_CABIN_SUPPLIES_PLACE";
            if (tokenId == Chapter2Rules.TokenTrollCampfire) return "CH2_TROLL_CAMPFIRE_PLACE";
            if (tokenId == Chapter2Rules.TokenCapturedPonies) return "CH2_CAPTURED_PONIES_PLACE";
            if (tokenId == Chapter2Rules.TokenTrollKey) return "CH2_TROLL_KEY_PLACE";
            if (tokenId == Chapter2Rules.TokenTrollCaveBlades) return "CH2_CAVE_BLADES_PLACE";
            if (tokenId == Chapter2Rules.TokenTrollCaveGold) return "CH2_CAVE_GOLD_PLACE";
            if (tokenId == Chapter2Rules.TokenAbductedSack) return "CH2_ABDUCT_SACK_PLACE";
            if (tokenId == Chapter2Rules.TokenHollowGoblins) return "CH2_HOLLOW_GOBLINS_PLACE";
            if (tokenId == Chapter2Rules.TokenHollowTracks) return "CH2_HOLLOW_TRACKS_PLACE";
            if (tokenId == Chapter2Rules.TokenDeepWoodsCache) return "CH2_DEEP_WOODS_CACHE_PLACE";
            if (tokenId == Chapter2Rules.TokenDeepWoodsOrcs) return "CH2_DEEP_WOODS_ORCS_PLACE";
            if (tokenId == Chapter2Rules.TokenRidgeWargs) return "CH2_RIDGE_WARGS_PLACE";
            if (tokenId == Chapter2Rules.TokenRidgeVantage) return "CH2_RIDGE_VANTAGE_PLACE";
            if (tokenId == Chapter2Rules.TokenGladeFlowers) return "CH2_GLADE_FLOWERS_PLACE";
            if (tokenId == Chapter2Rules.TokenGladeAmbush) return "CH2_GLADE_AMBUSH_PLACE";
            if (tokenId == Chapter2Rules.TokenBattlefieldRelic) return "CH2_BATTLEFIELD_RELIC_PLACE";
            return "CH2_BATTLEFIELD_URUK_PLACE";
        }

        private static string GetInspectKey(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenEastRoadTracks) return "CH2_EAST_ROAD_INSPECT";
            if (tokenId == Chapter2Rules.TokenHoarwellBridge) return "CH2_BRIDGE_INSPECT";
            if (tokenId == Chapter2Rules.TokenMudPitTrap) return "CH2_MUD_INSPECT";
            if (tokenId == Chapter2Rules.TokenCampGandalf) return "CH2_CAMP_GANDALF_INSPECT";
            if (tokenId == Chapter2Rules.TokenCampDwarves) return "CH2_CAMP_DWARVES_INSPECT";
            if (tokenId == Chapter2Rules.TokenWatchHillLookout) return "CH2_WATCH_HILL_INSPECT";
            if (tokenId == Chapter2Rules.TokenRuinsAmbush) return "CH2_RUINS_INSPECT";
            if (tokenId == Chapter2Rules.TokenBrambleSpider) return "CH2_SPIDER_INSPECT";
            if (tokenId == Chapter2Rules.TokenBramblePony) return "CH2_BRAMBLE_PONY_INSPECT";
            if (tokenId == Chapter2Rules.TokenGloomShadow) return "CH2_GLOOM_INSPECT";
            if (tokenId == Chapter2Rules.TokenCabinSurvivor) return "CH2_CABIN_SURVIVOR_INSPECT";
            if (tokenId == Chapter2Rules.TokenCabinSupplies) return "CH2_CABIN_SUPPLIES_INSPECT";
            if (tokenId == Chapter2Rules.TokenCapturedPonies) return "CH2_CAPTURED_PONIES_INSPECT";
            if (tokenId == Chapter2Rules.TokenTrollKey) return "CH2_TROLL_KEY_INSPECT";
            if (tokenId == Chapter2Rules.TokenTrollCaveGold) return "CH2_CAVE_GOLD_INSPECT";
            if (tokenId == Chapter2Rules.TokenAbductedSack) return "CH2_ABDUCT_SACK_INSPECT";
            if (tokenId == Chapter2Rules.TokenHollowGoblins) return "CH2_HOLLOW_GOBLINS_INSPECT";
            if (tokenId == Chapter2Rules.TokenHollowTracks) return "CH2_HOLLOW_TRACKS_INSPECT";
            if (tokenId == Chapter2Rules.TokenDeepWoodsCache) return "CH2_DEEP_WOODS_CACHE_INSPECT";
            if (tokenId == Chapter2Rules.TokenDeepWoodsOrcs) return "CH2_DEEP_WOODS_ORCS_INSPECT";
            if (tokenId == Chapter2Rules.TokenRidgeWargs) return "CH2_RIDGE_WARGS_INSPECT";
            if (tokenId == Chapter2Rules.TokenRidgeVantage) return "CH2_RIDGE_VANTAGE_INSPECT";
            if (tokenId == Chapter2Rules.TokenGladeFlowers) return "CH2_GLADE_FLOWERS_INSPECT";
            if (tokenId == Chapter2Rules.TokenGladeAmbush) return "CH2_GLADE_AMBUSH_INSPECT";
            if (tokenId == Chapter2Rules.TokenBattlefieldRelic) return "CH2_BATTLEFIELD_RELIC_INSPECT";
            return "CH2_BATTLEFIELD_URUK_INSPECT";
        }

        private static string[] GetChoiceButtonKeys(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenRuinsAmbush) return new string[] { "CH2_BTN_RUINS_SNEAK", "CH2_BTN_RUINS_CHARGE" };
            if (tokenId == Chapter2Rules.TokenGloomShadow) return new string[] { "CH2_BTN_GLOOM_SHADOW", "CH2_BTN_GLOOM_BARROW" };
            if (tokenId == Chapter2Rules.TokenAbductedSack) return new string[] { "CH2_BTN_SACK_CUT", "CH2_BTN_SACK_DISTRACT" };
            return null;
        }

        private static string GetTestKey(int tokenId, int choiceIndex)
        {
            if (tokenId == Chapter2Rules.TokenEastRoadTracks) return "CH2_EAST_ROAD_TEST";
            if (tokenId == Chapter2Rules.TokenHoarwellBridge) return "CH2_BRIDGE_TEST";
            if (tokenId == Chapter2Rules.TokenMudPitTrap) return "CH2_MUD_TEST";
            if (tokenId == Chapter2Rules.TokenCampDwarves) return "CH2_CAMP_DWARVES_TEST";
            if (tokenId == Chapter2Rules.TokenWatchHillLookout) return "CH2_WATCH_HILL_TEST";
            if (tokenId == Chapter2Rules.TokenRuinsAmbush) return choiceIndex == 1 ? "CH2_RUINS_TEST_B" : "CH2_RUINS_TEST_A";
            if (tokenId == Chapter2Rules.TokenBrambleSpider) return "CH2_SPIDER_TEST";
            if (tokenId == Chapter2Rules.TokenBramblePony) return "CH2_BRAMBLE_PONY_TEST";
            if (tokenId == Chapter2Rules.TokenGloomShadow) return choiceIndex == 1 ? "CH2_GLOOM_TEST_B" : "CH2_GLOOM_TEST_A";
            if (tokenId == Chapter2Rules.TokenCabinSurvivor) return "CH2_CABIN_SURVIVOR_TEST";
            if (tokenId == Chapter2Rules.TokenCabinSupplies) return "CH2_CABIN_SUPPLIES_TEST";
            if (tokenId == Chapter2Rules.TokenCapturedPonies) return "CH2_CAPTURED_PONIES_TEST";
            if (tokenId == Chapter2Rules.TokenTrollCaveGold) return "CH2_CAVE_GOLD_TEST";
            if (tokenId == Chapter2Rules.TokenAbductedSack) return choiceIndex == 1 ? "CH2_ABDUCT_SACK_TEST_B" : "CH2_ABDUCT_SACK_TEST_A";
            if (tokenId == Chapter2Rules.TokenHollowGoblins) return "CH2_HOLLOW_GOBLINS_TEST";
            if (tokenId == Chapter2Rules.TokenHollowTracks) return "CH2_HOLLOW_TRACKS_TEST";
            if (tokenId == Chapter2Rules.TokenDeepWoodsCache) return "CH2_DEEP_WOODS_CACHE_TEST";
            if (tokenId == Chapter2Rules.TokenDeepWoodsOrcs) return "CH2_DEEP_WOODS_ORCS_TEST";
            if (tokenId == Chapter2Rules.TokenRidgeWargs) return "CH2_RIDGE_WARGS_TEST";
            if (tokenId == Chapter2Rules.TokenRidgeVantage) return "CH2_RIDGE_VANTAGE_TEST";
            if (tokenId == Chapter2Rules.TokenGladeAmbush) return "CH2_GLADE_AMBUSH_TEST";
            if (tokenId == Chapter2Rules.TokenBattlefieldRelic) return "CH2_BATTLEFIELD_RELIC_TEST";
            return "CH2_BATTLEFIELD_URUK_TEST";
        }

        private static string GetActionButtonKey(int tokenId)
        {
            if (tokenId == Chapter2Rules.TokenEastRoadTracks) return "CH2_BTN_EXAMINE_TRACKS";
            if (tokenId == Chapter2Rules.TokenHoarwellBridge) return "CH2_BTN_CROSS_BRIDGE";
            if (tokenId == Chapter2Rules.TokenMudPitTrap) return "CH2_BTN_CLEAR_MUD";
            if (tokenId == Chapter2Rules.TokenCampGandalf) return "CH2_BTN_SPEAK_GANDALF";
            if (tokenId == Chapter2Rules.TokenCampDwarves) return "CH2_BTN_CALM_DWARVES";
            if (tokenId == Chapter2Rules.TokenWatchHillLookout) return "CH2_BTN_SCOUT_LIGHT";
            if (tokenId == Chapter2Rules.TokenBrambleSpider) return "CH2_BTN_CUT_WEBS";
            if (tokenId == Chapter2Rules.TokenBramblePony) return "CH2_BTN_FREE_PONY";
            if (tokenId == Chapter2Rules.TokenCabinSurvivor) return "CH2_BTN_CHECK_SURVIVOR";
            if (tokenId == Chapter2Rules.TokenCabinSupplies) return "CH2_BTN_SEARCH_CABIN";
            if (tokenId == Chapter2Rules.TokenCapturedPonies) return "CH2_BTN_UNTIE_PONIES";
            if (tokenId == Chapter2Rules.TokenTrollKey) return "CH2_BTN_TAKE_KEY";
            if (tokenId == Chapter2Rules.TokenTrollCaveGold) return "CH2_BTN_SEARCH_GOLD";
            if (tokenId == Chapter2Rules.TokenHollowGoblins) return "CH2_BTN_CONFRONT";
            if (tokenId == Chapter2Rules.TokenDeepWoodsOrcs) return "CH2_BTN_CONFRONT";
            if (tokenId == Chapter2Rules.TokenRidgeWargs) return "CH2_BTN_CONFRONT";
            if (tokenId == Chapter2Rules.TokenGladeAmbush) return "CH2_BTN_CONFRONT";
            if (tokenId == Chapter2Rules.TokenBattlefieldUruk) return "CH2_BTN_CONFRONT";
            return "UI_SEARCH";
        }

        private static void ApplyThreatDelta(int delta)
        {
            int max = Chapter2Rules.GetThreatLimit(GetPlayerCount());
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

        private static GameNode FindNodeById(int uniqueId)
        {
            GameNode[] nodes = UnityEngine.Object.FindObjectsOfType<GameNode>(true);
            if (nodes == null) return null;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].UniqueTokenId == uniqueId) return nodes[i];
            }
            return null;
        }

        private static void DestroyChapterNodeById(int uniqueId)
        {
            GameNode node = FindNodeById(uniqueId);
            if (node != null) DestroyChapterNode(node);
        }

        private static void DestroyChapterNode(GameNode node)
        {
            if (node == null) return;
            RevealedTokenIds.Remove(node.UniqueTokenId);
            if (node.Space != null && node.Space.Node == node) node.Space.Node = null;
            if (SingletonBehaviour<GameController>.Instance != null &&
                SingletonBehaviour<GameController>.Instance.CurrentAdventure != null)
            {
                Adventure adv = SingletonBehaviour<GameController>.Instance.CurrentAdventure;
                if (adv.ActiveEncounters != null) adv.ActiveEncounters.Remove(node);
                if (adv.ActiveDarknessTokens != null) adv.ActiveDarknessTokens.Remove(node);
            }
            UnityEngine.Object.Destroy(node.gameObject);
        }

        private static int GetPlayerCount()
        {
            int raw = SingletonBehaviour<GameData>.Instance != null
                ? SingletonBehaviour<GameData>.Instance.PlayerCount
                : Chapter2Rules.MinPlayers;
            return Chapter2Rules.ClampPlayerCount(raw);
        }
    }
}
