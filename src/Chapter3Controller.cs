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
    /// Controlador de runtime do Capitulo 3 (9903 - Passagem Alta / Gigantes de Pedra).
    /// Mapa de Jornada Grande hibrido (JME01 + JME05 + JME08), terreno colapsavel
    /// anti-softlock (HideTile), 16 inimigos oficiais, Titulos 2 e 11, Legendario de Thror
    /// e arco narrativo conectado entre Cap. 1 -> Cap. 2 -> Valfenda -> Cap. 3 -> Cap. 4.
    /// </summary>
    internal static class Chapter3Controller
    {
        public static readonly Chapter3State State = new Chapter3State();

        private static readonly List<Chapter3TilePlan> CurrentPlan = new List<Chapter3TilePlan>(16);
        private static readonly HashSet<int> RevealedTokenIds = new HashSet<int>();
        private static int ChallengeValue;
        private static bool AwaitingChallengeCallback;

        private static readonly FieldInfo MapBuilderMapField = typeof(MapBuilder).GetField("_map", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MessagePopupButtonControllerField = typeof(MessagePopup).GetField("_buttonController", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ButtonControllerSumField = typeof(MessageButtonController).GetField("_sum", BindingFlags.Instance | BindingFlags.NonPublic);

        public static bool IsChapter3Active()
        {
            if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return false;
            }
            GameController gc = SingletonBehaviour<GameController>.Instance;
            return gc != null && gc.CurrentAdventure != null && gc.CurrentAdventure.Model != null && gc.CurrentAdventure.Model.Id == Chapter3Rules.AdventureId;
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
            State.ShelterSectionId = -1;
            State.GoblinCrackSectionId = -1;
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Role == Chapter3TileRole.ShelterMouth)
                {
                    State.ShelterSectionId = CurrentPlan[i].Index;
                }
                else if (CurrentPlan[i].Role == Chapter3TileRole.GoblinCrack)
                {
                    State.GoblinCrackSectionId = CurrentPlan[i].Index;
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
            CurrentPlan.AddRange(Chapter3Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();
            for (int i = 0; i < CurrentPlan.Count && i < gameMap.SectionCount; i++)
            {
                Chapter3TilePlan slot = CurrentPlan[i];
                if (slot.Index == State.CollapsedSectionId)
                {
                    continue;
                }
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
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), revealNow: false);
                }
                if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, revealNow: false);
                }
            }
            Debug.LogWarning("[JimeMods.Ch3] CurrentPlan reconstruido defensivamente para " + CurrentPlan.Count + " secoes.");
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
            Chapter3Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();
            int targetCount = Chapter3Rules.CalculateJourneyTileCount(GetPlayerCount());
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
                Debug.LogError("[JimeMods.Ch3] StandardTiles nao encontrado na cena.");
                return;
            }
            bucket.Reset();

            System.Random rng = new System.Random(seed);
            List<Tile> candidates = CollectCuratedJourneyCandidates(bucket, targetCount);
            if (candidates.Count == 0)
            {
                Debug.LogError("[JimeMods.Ch3] Nenhum tile valido encontrado em StandardTiles.");
                DeactivateTileBucket(bucket);
                return;
            }

            HashSet<int> usedTileHashes = new HashSet<int>();
            int placedCount = 0;
            Tile startCandidate = null;
            Tile deferredShelter = null;
            Tile deferredCrack = null;
            List<Tile> regularPool = new List<Tile>(candidates.Count);

            for (int c = 0; c < candidates.Count; c++)
            {
                Tile candidate = candidates[c];
                if (candidate == null || candidate.Model == null)
                {
                    continue;
                }
                Chapter3TileRole role = Chapter3Rules.GetRoleForTileId(candidate.Model.Id);
                if (role == Chapter3TileRole.Start && startCandidate == null)
                {
                    startCandidate = candidate;
                    continue;
                }
                if (role == Chapter3TileRole.ShelterMouth && deferredShelter == null)
                {
                    deferredShelter = candidate;
                    continue;
                }
                if (role == Chapter3TileRole.GoblinCrack && deferredCrack == null)
                {
                    deferredCrack = candidate;
                    continue;
                }
                regularPool.Add(candidate);
            }

            if (startCandidate == null && regularPool.Count > 0)
            {
                startCandidate = regularPool[0];
                regularPool.RemoveAt(0);
            }

            ShuffleTiles(regularPool, rng);

            if (startCandidate != null && TryAttachCandidateTile(startCandidate, bucket, map, placedCount, usedTileHashes, rng, null))
            {
                placedCount++;
            }

            Dictionary<int, int> sectionBranch = new Dictionary<int, int>();
            List<Vector3> rootCenters = new List<Vector3>(3);
            List<int> rootSectionIds = new List<int>(3);
            int actualBranches = 0;
            int climaxBranch = 0;

            if (map.SectionCount > 0 && map.Sections[0].TileCount > 0)
            {
                Vector3 startCenter = CustomMissionEngine.ComputeLiveTileCenter(map.Sections[0].Tiles[0]);
                int desiredBranches = MapTopologyRules.CalculateBranchCount(targetCount);
                int isolatedBranch = desiredBranches > 1 ? rng.Next(desiredBranches) : -1;
                int maxRegular = targetCount - (deferredShelter != null ? 1 : 0) - (deferredCrack != null ? 1 : 0);

                // Fase 1: Raizes das frentes ligadas a 200A; frente isolada prioriza ponte/crivo.
                for (int b = 0; b < desiredBranches && placedCount < maxRegular; b++)
                {
                    int pickedPoolIdx = -1;
                    Tile rootTile = null;
                    Vector3 rootCenter = Vector3.zero;
                    bool preferDivider = (b == isolatedBranch);
                    for (int pass = preferDivider ? 0 : 1; pass <= 1 && pickedPoolIdx < 0; pass++)
                    {
                        for (int p = 0; p < regularPool.Count; p++)
                        {
                            Tile cand = regularPool[p];
                            if (pass == 0 && (cand == null || cand.Model == null || !MapTopologyRules.IsChokepointOrDividerTileId(cand.Model.Id)))
                            {
                                continue;
                            }
                            if (CustomMissionEngine.TryAttachCompactRootToStart(
                                    cand,
                                    bucket,
                                    map,
                                    placedCount,
                                    usedTileHashes,
                                    rootCenters,
                                    rng,
                                    out rootCenter,
                                    b,
                                    isolatedBranch,
                                    sectionBranch))
                            {
                                pickedPoolIdx = p;
                                rootTile = cand;
                                break;
                            }
                        }
                    }
                    if (pickedPoolIdx < 0 || rootTile == null)
                    {
                        break;
                    }
                    regularPool.RemoveAt(pickedPoolIdx);
                    sectionBranch[placedCount] = b;
                    rootSectionIds.Add(placedCount);
                    rootCenters.Add(rootCenter);
                    placedCount++;
                }

                actualBranches = rootCenters.Count;
                if (actualBranches > 0)
                {
                    climaxBranch = rng.Next(actualBranches);
                    int climaxReserved = (deferredShelter != null ? 1 : 0) + (deferredCrack != null ? 1 : 0);
                    int[] branchPlan = MapTopologyRules.BuildBranchAssignmentPlan(targetCount, actualBranches, climaxReserved, climaxBranch);
                    int crossBranchLinksUsed = 0;

                    // Fase 2A: Garante 1 peca oculta sob nevoa atras de cada raiz, pareando Stream <-> Stream (209A/311A/403A).
                    int phase2AEnd = Math.Min(branchPlan.Length, actualBranches * 2);
                    for (int slotIdx = actualBranches; slotIdx < phase2AEnd && placedCount < maxRegular && regularPool.Count > 0; slotIdx++)
                    {
                        int targetBranch = branchPlan[slotIdx];
                        Section rootSec = map.GetSection(rootSectionIds[targetBranch]);
                        List<Section> rootTargets = new List<Section>(1);
                        if (rootSec != null) rootTargets.Add(rootSec);

                        int pickedIdx;
                        bool usedCross;
                        if (CustomMissionEngine.TryPickAndAttachBestBranchTile(
                                regularPool,
                                bucket,
                                map,
                                placedCount,
                                usedTileHashes,
                                rootTargets,
                                sectionBranch,
                                targetBranch,
                                isolatedBranch,
                                crossBranchLinksUsed < 1,
                                startCenter,
                                rng,
                                out pickedIdx,
                                out usedCross))
                        {
                            regularPool.RemoveAt(pickedIdx);
                            sectionBranch[placedCount] = targetBranch;
                            if (usedCross) crossBranchLinksUsed++;
                            placedCount++;
                        }
                        else
                        {
                            List<Section> fallbackTargets = BuildNonStartFallbackTargets(map);
                            if (CustomMissionEngine.TryPickAndAttachBestBranchTile(
                                    regularPool,
                                    bucket,
                                    map,
                                    placedCount,
                                    usedTileHashes,
                                    fallbackTargets,
                                    sectionBranch,
                                    targetBranch,
                                    isolatedBranch,
                                    crossBranchLinksUsed < 1,
                                    startCenter,
                                    rng,
                                    out pickedIdx,
                                    out usedCross))
                            {
                                int attachedBranch = ResolveBranchOfClosestNeighbor(map, placedCount, sectionBranch, targetBranch);
                                regularPool.RemoveAt(pickedIdx);
                                sectionBranch[placedCount] = attachedBranch;
                                if (usedCross) crossBranchLinksUsed++;
                                placedCount++;
                            }
                        }
                    }

                    // Fase 2B: Topologia hibrida (clusters regionais + 1 frente isolada + max 1 link cruzado).
                    for (int slotIdx = phase2AEnd; slotIdx < branchPlan.Length && placedCount < maxRegular && regularPool.Count > 0; slotIdx++)
                    {
                        int targetBranch = branchPlan[slotIdx];
                        List<Section> branchTargets = BuildBranchFarthestTargets(map, sectionBranch, targetBranch);
                        int pickedIdx;
                        bool usedCross;
                        if (CustomMissionEngine.TryPickAndAttachBestBranchTile(
                                regularPool,
                                bucket,
                                map,
                                placedCount,
                                usedTileHashes,
                                branchTargets,
                                sectionBranch,
                                targetBranch,
                                isolatedBranch,
                                crossBranchLinksUsed < 1,
                                startCenter,
                                rng,
                                out pickedIdx,
                                out usedCross))
                        {
                            regularPool.RemoveAt(pickedIdx);
                            sectionBranch[placedCount] = targetBranch;
                            if (usedCross) crossBranchLinksUsed++;
                            placedCount++;
                        }
                        else
                        {
                            List<Section> fallbackTargets = BuildNonStartFallbackTargets(map);
                            if (CustomMissionEngine.TryPickAndAttachBestBranchTile(
                                    regularPool,
                                    bucket,
                                    map,
                                    placedCount,
                                    usedTileHashes,
                                    fallbackTargets,
                                    sectionBranch,
                                    targetBranch,
                                    isolatedBranch,
                                    crossBranchLinksUsed < 1,
                                    startCenter,
                                    rng,
                                    out pickedIdx,
                                    out usedCross))
                            {
                                int attachedBranch = ResolveBranchOfClosestNeighbor(map, placedCount, sectionBranch, targetBranch);
                                regularPool.RemoveAt(pickedIdx);
                                sectionBranch[placedCount] = attachedBranch;
                                if (usedCross) crossBranchLinksUsed++;
                                placedCount++;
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

                // Fase 3: Encaixa boca do abrigo (214B) por Std <-> Std na periferia da frente do climax.
                int shelterSectionIdx = -1;
                if (deferredShelter != null)
                {
                    bool shelterPlaced = false;
                    bool unusedCross;
                    if (actualBranches > 0)
                    {
                        List<Section> climaxTargets = BuildBranchFarthestTargets(map, sectionBranch, climaxBranch);
                        shelterPlaced = CustomMissionEngine.TryAttachCompactClusterTile(
                            deferredShelter,
                            bucket,
                            map,
                            placedCount,
                            usedTileHashes,
                            climaxTargets,
                            sectionBranch,
                            climaxBranch,
                            isClimax: true,
                            startCenter,
                            idealClimaxDist: 8.5f,
                            rng,
                            isolatedBranch,
                            allowCrossBranchLink: false,
                            out unusedCross);
                    }
                    if (!shelterPlaced)
                    {
                        List<Section> fallbackTargets = BuildNonStartFallbackTargets(map);
                        shelterPlaced = CustomMissionEngine.TryAttachCompactClusterTile(
                            deferredShelter,
                            bucket,
                            map,
                            placedCount,
                            usedTileHashes,
                            fallbackTargets,
                            sectionBranch,
                            climaxBranch,
                            isClimax: true,
                            startCenter,
                            idealClimaxDist: 8.5f,
                            rng,
                            isolatedBranch,
                            allowCrossBranchLink: false,
                            out unusedCross);
                    }
                    if (!shelterPlaced)
                    {
                        List<Section> farthestOrder = BuildFarthestTargetSections(map);
                        shelterPlaced = TryAttachCandidateTile(deferredShelter, bucket, map, placedCount, usedTileHashes, rng, farthestOrder);
                    }
                    if (shelterPlaced)
                    {
                        shelterSectionIdx = placedCount;
                        sectionBranch[shelterSectionIdx] = climaxBranch;
                        placedCount++;
                    }
                }

                // Encaixa rachadura dos goblins (213B) diretamente na boca do abrigo (214B): Passage <-> Passage + Blocked <-> Blocked.
                if (deferredCrack != null)
                {
                    bool crackPlaced = false;
                    bool unusedCross;
                    Section shelterSec = shelterSectionIdx >= 0 ? map.GetSection(shelterSectionIdx) : null;
                    if (shelterSec != null)
                    {
                        List<Section> onlyShelter = new List<Section>(1);
                        onlyShelter.Add(shelterSec);
                        crackPlaced = CustomMissionEngine.TryAttachCompactClusterTile(
                            deferredCrack,
                            bucket,
                            map,
                            placedCount,
                            usedTileHashes,
                            onlyShelter,
                            sectionBranch,
                            climaxBranch,
                            isClimax: true,
                            startCenter,
                            idealClimaxDist: 9.0f,
                            rng,
                            isolatedBranch,
                            allowCrossBranchLink: false,
                            out unusedCross);
                    }
                    if (!crackPlaced)
                    {
                        List<Section> nearShelter = BuildNearShelterTargetSections(map, shelterSectionIdx);
                        crackPlaced = CustomMissionEngine.TryAttachCompactClusterTile(
                            deferredCrack,
                            bucket,
                            map,
                            placedCount,
                            usedTileHashes,
                            nearShelter,
                            sectionBranch,
                            climaxBranch,
                            isClimax: true,
                            startCenter,
                            idealClimaxDist: 9.0f,
                            rng,
                            isolatedBranch,
                            allowCrossBranchLink: false,
                            out unusedCross);
                        if (!crackPlaced)
                        {
                            crackPlaced = TryAttachCandidateTile(deferredCrack, bucket, map, placedCount, usedTileHashes, rng, nearShelter);
                        }
                    }
                    if (crackPlaced)
                    {
                        sectionBranch[placedCount] = climaxBranch;
                        placedCount++;
                    }
                }
            }

            if (map.SectionCount == 0)
            {
                Debug.LogError("[JimeMods.Ch3] Nenhuma secao valida conectada.");
                DeactivateTileBucket(bucket);
                return;
            }

            CalculateConnectedSpaces(map);
            int[] bfsDistances = ComputeSectionBfsDistances(map, 0);
            string[] sectionTileIds = ExtractSectionTileIds(map);
            CurrentPlan.Clear();
            CurrentPlan.AddRange(Chapter3Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();

            for (int i = 0; i < CurrentPlan.Count && i < map.SectionCount; i++)
            {
                Chapter3TilePlan slot = CurrentPlan[i];
                Tile tile = map.Sections[i].Tiles[0];
                CreatePlannedTokensForTile(map, tile, slot, revealNow: false);
            }

            CustomMissionEngine.RefreshAllMapBounds(map);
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
            Debug.Log("[JimeMods.Ch3] Mapa de jornada construido com " + map.SectionCount + " tiles, frentes=" + actualBranches + " (" + DescribeBranchSizes(sectionBranch, actualBranches) + "), climaxBranch=" + climaxBranch + " (Shelter=Section_" + State.ShelterSectionId + ", Crack=Section_" + State.GoblinCrackSectionId + ").");
        }

        public static void RestoreJourneyMap(MapBuilder builder, SerializedAdventure serializedAdventure, TileBucket customTiles)
        {
            Chapter3Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();
            LoadStateFromSave();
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
                Debug.LogError("[JimeMods.Ch3] StandardTiles nao encontrado ao restaurar mapa.");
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
                    bool isCollapsed = st.SectionId == State.CollapsedSectionId;
                    tile.SetVisibility(!isCollapsed && st.Visible, false);
                    tile.SetSepiaTone(!isCollapsed && !st.IsExplored, false);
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
            CurrentPlan.AddRange(Chapter3Rules.AssignSectionRolesByTiles(sectionTileIds, bfsDistances));
            SyncSpecialSectionIdsFromPlan();

            CustomMissionEngine.RefreshAllMapBounds(map);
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
            Chapter3Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();

            int p = GetPlayerCount();
            int limit = Chapter3Rules.GetThreatLimit(p);
            int m1 = Chapter3Rules.GetThreatMilestone1(p);
            int m2 = Chapter3Rules.GetThreatMilestone2(p);
            if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
            {
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m1);
                SingletonBehaviour<UI_Game>.Instance.ThreatMeter.AddMarker(m2);
            }
            RegisterChapter3ThreatEvents();

            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            EnsurePlanLoaded(gameMap);
            Tile startTile = (gameMap != null && gameMap.SectionCount > 0 && gameMap.Sections[0].TileCount > 0)
                ? gameMap.Sections[0].Tiles[0]
                : null;
            if (startTile != null)
            {
                CustomMissionEngine.SnapCameraSafe(startTile.Bounds.center, 0.35f);
            }

            while (LevelLoader.IsLoading)
            {
                yield return null;
            }

            yield return CoroutineShowDialogue("CH3_INTRO_NARRATIVE");
            yield return CoroutineApplyCampaignCarryover();
            yield return CoroutineOpeningMountainStormTest();

            if (startTile != null)
            {
                State.MarkSectionRevealed(0);
                State.MarkSectionExplored(0);
                yield return CustomMissionEngine.CoroutineRevealSingleTile(startTile, false, "CH3_DYNAMIC_PLACE_TILE", State.IsSectionRevealed);
                HideNativeExploreNode(startTile);

                int[] adjIds = Chapter3Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(startTile), State.RevealedSectionMask, State.CollapsedSectionId);
                if (adjIds.Length > 0)
                {
                    yield return CustomMissionEngine.CoroutineRevealUnexploredSections(adjIds, State.MarkSectionRevealed, State.IsSectionRevealed, "CH3_DYNAMIC_PLACE_TILE");
                }

                yield return CoroutineHighlightStartSpaceForHeroes(startTile);
                yield return CoroutineRevealTokensForSection(0);
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        private static void RegisterChapter3ThreatEvents()
        {
            Adventure adv = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.CurrentAdventure
                : null;
            if (adv == null)
            {
                return;
            }
            CustomMissionEngine.ClearCustomThreatEvents(adv);
            int p = GetPlayerCount();
            if (!State.ThreatMilestone1Triggered)
            {
                CustomMissionEngine.RegisterCustomThreatEvent(
                    adv,
                    Chapter3Rules.GetThreatMilestone1(p),
                    "CH3_THREAT_INFO_M1",
                    delegate { return CoroutineExecuteThreatMilestone(1, manageMarkerUi: false); });
            }
            if (!State.ThreatMilestone2Triggered)
            {
                CustomMissionEngine.RegisterCustomThreatEvent(
                    adv,
                    Chapter3Rules.GetThreatMilestone2(p),
                    "CH3_THREAT_INFO_M2",
                    delegate { return CoroutineExecuteThreatMilestone(2, manageMarkerUi: false); });
            }
        }

        private static IEnumerator CoroutineApplyCampaignCarryover()
        {
            SerializedGame serialized = GameData.Game != null ? GameData.Game.SerializedGame : null;
            List<int> chains = serialized != null ? serialized.UnlockedChainEncounterIds : null;
            if (chains == null)
            {
                yield break;
            }

            // Heranca 3 primeiro: aplica +2 Ameaca da fuga no Cap. 2 antes dos bonus subsequentes.
            if (chains.Contains(Chapter3Rules.ChainCh2ThreatFallback) && !State.CarryoverThreatPenalty)
            {
                State.CarryoverThreatPenalty = true;
                ApplyThreatDelta(2);
                bool passed = false;
                yield return CustomMissionEngine.CoroutineAskPassFailRaw(
                    "CH3_DYNAMIC_CARRYOVER_PENALTY",
                    Localization.Get("CH3_CARRYOVER_PENALTY_TEST", true, 0uL),
                    delegate(bool r) { passed = r; });
                if (passed)
                {
                    ApplyThreatDelta(-1);
                    yield return CoroutineShowDialogue("CH3_CARRYOVER_PENALTY_PASS");
                }
                else
                {
                    yield return CoroutineShowDialogue("CH3_CARRYOVER_PENALTY_FAIL");
                    yield return CoroutineSelectHeroForMessage("CH3_CARRYOVER_PENALTY_CHOOSE", null, rawText: false);
                }
            }

            // Heranca 1: Adaga de Gondolin (Cap. 2) — escolha interativa + teste opcional.
            if (chains.Contains(Chapter3Rules.ChainCh2GondolinDagger) && !State.CarryoverGondolin)
            {
                State.CarryoverGondolin = true;
                int chosenIdx = -1;
                yield return CoroutineShowChoiceDialogue(
                    "CH3_CARRYOVER_GONDOLIN_PROMPT",
                    new string[] { "CH3_CARRYOVER_GONDOLIN_BTN_SCOUT", "CH3_CARRYOVER_GONDOLIN_BTN_STEADY" },
                    delegate(int idx) { chosenIdx = idx; });
                if (chosenIdx == 0)
                {
                    bool passed = false;
                    yield return CustomMissionEngine.CoroutineAskPassFailRaw(
                        "CH3_DYNAMIC_CARRYOVER_GONDOLIN",
                        Localization.Get("CH3_CARRYOVER_GONDOLIN_TEST", true, 0uL),
                        delegate(bool r) { passed = r; });
                    if (passed)
                    {
                        if (GameData.GlobalVariables.AdventureThreat > 0)
                        {
                            ApplyThreatDelta(-2);
                            yield return CoroutineShowDialogue("CH3_CARRYOVER_GONDOLIN_PASS");
                        }
                        else
                        {
                            yield return CoroutineShowDialogue("CH3_CARRYOVER_GONDOLIN_PASS_SCOUT");
                        }
                    }
                    else
                    {
                        ApplyThreatDelta(1);
                        yield return CoroutineShowDialogue("CH3_CARRYOVER_GONDOLIN_FAIL");
                    }
                }
                else
                {
                    yield return CoroutineShowDialogue("CH3_CARRYOVER_GONDOLIN_STEADY");
                }
            }

            // Heranca 2: Desfecho dos trolls (Cap. 2).
            if (chains.Contains(Chapter3Rules.ChainCh2TrollsPetrified) && !State.CarryoverTrollsPetrified)
            {
                State.CarryoverTrollsPetrified = true;
                yield return CoroutineShowDialogue("CH3_CARRYOVER_PETRIFIED");
            }
            else if (chains.Contains(Chapter3Rules.ChainCh2TrollsDefeated) && !State.CarryoverTrollsSlain)
            {
                State.CarryoverTrollsSlain = true;
                bool passed = false;
                yield return CustomMissionEngine.CoroutineAskPassFailRaw(
                    "CH3_DYNAMIC_CARRYOVER_SLAIN",
                    Localization.Get("CH3_CARRYOVER_SLAIN_TEST", true, 0uL),
                    delegate(bool r) { passed = r; });
                if (passed)
                {
                    yield return CoroutineShowDialogue("CH3_CARRYOVER_SLAIN_PASS");
                }
                else
                {
                    yield return CoroutineShowDialogue("CH3_CARRYOVER_SLAIN_FAIL");
                    yield return CoroutineSelectHeroForMessage("CH3_CARRYOVER_SLAIN_CHOOSE", null, rawText: false);
                }
            }

            // Heranca 4: Poneis salvos (Cap. 2) ou bau da carroca (Cap. 1).
            if ((chains.Contains(Chapter3Rules.ChainCh2PoniesSaved) || chains.Contains(Chapter3Rules.ChainCh1WagonTitle)) &&
                !State.CarryoverPoniesSaved && !State.CarryoverCh1Wagon)
            {
                State.CarryoverPoniesSaved = chains.Contains(Chapter3Rules.ChainCh2PoniesSaved);
                State.CarryoverCh1Wagon = chains.Contains(Chapter3Rules.ChainCh1WagonTitle);
                yield return CoroutineShowDialogue("CH3_CARRYOVER_SUPPLIES_BONUS");
            }
        }

        private static IEnumerator CoroutineOpeningMountainStormTest()
        {
            int selectedHero = 0;
            yield return CoroutineSelectHeroForMessage(
                "CH3_OPENING_SELECT_HERO",
                delegate(int idx) { selectedHero = idx; },
                rawText: false);

            string heroName = CustomMissionEngine.GetLocalizedHeroName(selectedHero);
            string prompt = string.Format(Localization.Get("CH3_OPENING_CHOICE_PROMPT", true, 0uL), heroName);
            int choice = 0;
            yield return CoroutineShowRawChoiceDialogue(
                "CH3_DYNAMIC_OPENING_CHOICE",
                prompt,
                new string[] { "CH3_OPENING_BTN_BRACE", "CH3_OPENING_BTN_PATH" },
                delegate(int idx) { choice = idx; });

            string testFmt = choice == 1
                ? Localization.Get("CH3_OPENING_TEST_B", true, 0uL)
                : Localization.Get("CH3_OPENING_TEST_A", true, 0uL);
            string testMsg = string.Format(testFmt, heroName);
            bool passed = false;
            yield return CustomMissionEngine.CoroutineAskPassFailRaw("CH3_DYNAMIC_OPENING_TEST", testMsg, delegate(bool r) { passed = r; });

            if (choice == 1)
            {
                if (passed)
                {
                    if (GameData.GlobalVariables.AdventureThreat > 0)
                    {
                        ApplyThreatDelta(-2);
                        yield return CoroutineShowRawDialogue("CH3_DYNAMIC_OPENING_RESULT", string.Format(Localization.Get("CH3_OPENING_PASS_B", true, 0uL), heroName));
                    }
                    else
                    {
                        yield return CoroutineShowRawDialogue("CH3_DYNAMIC_OPENING_RESULT", string.Format(Localization.Get("CH3_OPENING_PASS_B_SCOUT", true, 0uL), heroName));
                    }
                }
                else
                {
                    ApplyThreatDelta(1);
                    yield return CoroutineShowRawDialogue("CH3_DYNAMIC_OPENING_RESULT", string.Format(Localization.Get("CH3_OPENING_FAIL_B", true, 0uL), heroName));
                }
            }
            else
            {
                if (passed)
                {
                    yield return CoroutineShowRawDialogue("CH3_DYNAMIC_OPENING_RESULT", string.Format(Localization.Get("CH3_OPENING_PASS_A", true, 0uL), heroName));
                }
                else
                {
                    ApplyThreatDelta(2);
                    yield return CoroutineShowRawDialogue("CH3_DYNAMIC_OPENING_RESULT", string.Format(Localization.Get("CH3_OPENING_FAIL_A", true, 0uL), heroName));
                }
            }
        }

        public static void OnNativeExploreNodeClicked(Tile tile)
        {
            if (tile == null || tile.Section == null)
            {
                return;
            }
            int secId = tile.Section.Id;
            if (secId == State.CollapsedSectionId || State.IsSectionExplored(secId))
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
            if (secId == State.CollapsedSectionId)
            {
                HideNativeExploreNode(tile);
                yield break;
            }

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
            yield return CoroutineShowRawDialogue("CH3_DYNAMIC_EXPLORE_FLAVOR", combined);

            Chapter3TilePlan slot = GetPlanForSection(secId);
            if (slot != null && slot.Role == Chapter3TileRole.ShelterMouth && State.Act < 2)
            {
                State.Act = 2;
                yield return CoroutineShowDialogue("CH3_ACT2_BANNER");
            }
            else if (slot != null && slot.Role == Chapter3TileRole.GoblinCrack && State.Act < 2)
            {
                State.Act = Math.Max(State.Act, 2);
                yield return CoroutineShowDialogue("CH3_ACT2_BANNER");
            }

            yield return CoroutineRevealTokensForSection(secId);

            int[] newAdjIds = Chapter3Rules.ComputeAdjacentHiddenSections(GetAdjacentSectionIds(tile), State.RevealedSectionMask, State.CollapsedSectionId);
            if (newAdjIds.Length > 0)
            {
                yield return CustomMissionEngine.CoroutineRevealUnexploredSections(newAdjIds, State.MarkSectionRevealed, State.IsSectionRevealed, "CH3_DYNAMIC_PLACE_TILE");
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();
        }

        public static IEnumerator CoroutineRoundStart()
        {
            int round = GameData.GlobalVariables.Round;
            int threat = GameData.GlobalVariables.AdventureThreat;
            int limit = Chapter3Rules.GetThreatLimit(GetPlayerCount());

            if (Chapter3Rules.IsThreatAlternateEnding(threat, limit) && !State.AlternativeEndingTriggered)
            {
                yield return CoroutineFinishAlternativeEnding();
                yield break;
            }

            yield return CoroutineCheckThreatMilestones();

            string eventKey = Chapter3Rules.GetRoundEventKey(round, State);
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
            yield return CoroutineShowDialogue("CH3_ENDING_THREAT_FALLBACK");
            EndChapterToRest(isVictory: false);
        }

        public static void RecreateFromSaveState()
        {
            Chapter3Localization.RegisterAll();
            EnsureTerrainPoolsLoaded();

            Map gameMap = SingletonBehaviour<GameController>.Instance.GameMap;
            EnsurePlanLoaded(gameMap);
            int p = GetPlayerCount();
            int limit = Chapter3Rules.GetThreatLimit(p);
            int m1 = Chapter3Rules.GetThreatMilestone1(p);
            int m2 = Chapter3Rules.GetThreatMilestone2(p);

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
            RegisterChapter3ThreatEvents();

            if (gameMap != null)
            {
                for (int i = 0; i < gameMap.SectionCount; i++)
                {
                    Section sec = gameMap.Sections[i];
                    if (sec.Tiles == null || sec.TileCount == 0) continue;
                    Tile tile = sec.Tiles[0];

                    if (sec.Id == State.CollapsedSectionId)
                    {
                        HideNativeExploreNode(tile);
                        if (SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                            SingletonBehaviour<GameViewHighlightManager>.Instance.TileCloudPairs != null &&
                            SingletonBehaviour<GameViewHighlightManager>.Instance.TileCloudPairs.ContainsKey(tile.gameObject))
                        {
                            GameObject cloud = SingletonBehaviour<GameViewHighlightManager>.Instance.TileCloudPairs[tile.gameObject];
                            SingletonBehaviour<GameViewHighlightManager>.Instance.TileCloudPairs.Remove(tile.gameObject);
                            if (cloud != null)
                            {
                                cloud.SetActive(false);
                            }
                        }
                        if (tile.SharedMaterial != null)
                        {
                            tile.SharedMaterial.renderQueue = -1;
                        }
                        tile.SetVisibility(false, false);
                        continue;
                    }

                    bool revealed = State.IsSectionRevealed(sec.Id);
                    bool explored = State.IsSectionExplored(sec.Id);
                    sec.gameObject.SetActive(true);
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
                        Chapter3TilePlan slot = GetPlanForSection(sec.Id);
                        if (slot != null)
                        {
                            EnsureSavedTokensForSlot(gameMap, tile, slot);
                        }
                    }
                }
                CalculateConnectedSpaces(gameMap);
                UpdateExteriorGlobalBounds(gameMap);
            }

            RestoreForemanNameIfNeeded();
            UpdateHudObjectiveAndRules();
        }

        private static void RestoreForemanNameIfNeeded()
        {
            if (!State.AmbushAlerted || State.IsClimaxResolved())
            {
                return;
            }
            Adventure adv = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.CurrentAdventure : null;
            if (adv == null || adv.EnemiesInPlay == null)
            {
                return;
            }
            for (int i = 0; i < adv.EnemiesInPlay.Count; i++)
            {
                EnemyGroup grp = adv.EnemiesInPlay[i];
                if (grp != null && grp.UniqueNameKey == "CH3_ENEMY_GOBLIN_FOREMAN")
                {
                    return;
                }
            }
            for (int i = 0; i < adv.EnemiesInPlay.Count; i++)
            {
                EnemyGroup grp = adv.EnemiesInPlay[i];
                if (grp != null && grp.Model != null && string.IsNullOrEmpty(grp.UniqueNameKey) &&
                    (grp.Model.Id == Chapter3Rules.EnemyOrcTaskmaster || grp.Model.Id == Chapter3Rules.EnemyOrcMarauder))
                {
                    grp.UniqueNameKey = "CH3_ENEMY_GOBLIN_FOREMAN";
                    break;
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

            if (Chapter3Rules.IsTerrainTokenId(tokenId))
            {
                ShowSimpleInfo(GetTerrainInfoKey(tokenId));
                return;
            }
            if (Chapter3Rules.IsDarknessTokenId(tokenId))
            {
                ShowSimpleInfo("CH3_DARKNESS_REMINDER");
                return;
            }
            if (State.IsTokenDone(tokenId))
            {
                return;
            }

            if (tokenId == Chapter3Rules.TokenGoblinCrackSeal)
            {
                HandleGoblinCrackClicked(node);
                return;
            }
            if (tokenId == Chapter3Rules.TokenShelterCamp)
            {
                ShowSimpleDirectEncounter(node, tokenId);
                return;
            }

            HandleStandardEncounterClicked(node, tokenId);
        }

        private static void HandleGoblinCrackClicked(GameNode node)
        {
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            if (!State.AmbushAlerted)
            {
                MessageChoiceItem[] choices = new MessageChoiceItem[]
                {
                    new MessageChoiceItem
                    {
                        Localization = new LocalizationPacket("CH3_BTN_CRACK_BRACE"),
                        HasDependencies = false,
                        Event = new FsmEvent("CHOICE_BRACE")
                    },
                    new MessageChoiceItem
                    {
                        Localization = new LocalizationPacket("CH3_BTN_CRACK_CHARGE"),
                        HasDependencies = false,
                        Event = new FsmEvent("CHOICE_CHARGE")
                    }
                };
                MessageChoiceItem cancelItem = new MessageChoiceItem
                {
                    Localization = new LocalizationPacket("UI_CANCEL"),
                    HasDependencies = false,
                    Event = new FsmEvent("CANCEL")
                };

                dialog.ShowMultipleChoiceMessage(
                    new LocalizationPacket("CH3_CRACK_INSPECT"),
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
                            ShowEncounterTestPopup(node, Chapter3Rules.TokenGoblinCrackSeal, 0, "CH3_CRACK_BRACE_TEST");
                        }
                        else if (chosen == choices[1])
                        {
                            Chapter3Resolution res = Chapter3Rules.ResolveEncounter(Chapter3Rules.TokenGoblinCrackSeal, 1, 2, State, GetPlayerCount());
                            SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                        }
                    });
                return;
            }

            dialog.ShowConfirmCancelMessage(
                new LocalizationPacket("CH3_BARRICADE_INSPECT"),
                new LocalizationPacket("CH3_BTN_WORK_BARRICADE"),
                new LocalizationPacket("UI_CANCEL"),
                default(PopupOptions),
                delegate(bool confirmed)
                {
                    dialog.Close(false, null);
                    if (confirmed)
                    {
                        int maxCount = Chapter3Rules.GetBarricadeMaxCounter(GetPlayerCount());
                        SingletonBehaviour<GameController>.Instance.StartCoroutine(
                            CoroutineAskCounterValue(Localization.Get("CH3_BARRICADE_PROMPT", true, 0uL), maxCount, delegate(int totalSuccesses)
                            {
                                Chapter3Resolution res = Chapter3Rules.ResolveEncounter(Chapter3Rules.TokenGoblinCrackSeal, 0, totalSuccesses, State, GetPlayerCount());
                                SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                            }));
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
                        Chapter3Resolution res = Chapter3Rules.ResolveEncounter(tokenId, 0, 2, State, GetPlayerCount());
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
                    Chapter3Resolution res = Chapter3Rules.ResolveEncounter(tokenId, choiceIndex, successes, State, GetPlayerCount());
                    SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineApplyResolution(node, res));
                });
        }

        public static void OnEnemyGroupDefeated(EnemyGroup group, bool forceDelete)
        {
            if (group == null || (forceDelete && group.CurrentHealth > 0) || string.IsNullOrEmpty(group.UniqueNameKey))
            {
                return;
            }
            if (!State.AmbushAlerted || State.IsClimaxResolved())
            {
                return;
            }
            Chapter3Resolution res = Chapter3Rules.OnForemanDefeatedInCombat(group.UniqueNameKey, State);
            if (res.EndChapterVictory)
            {
                SaveStateToGame();
                SingletonBehaviour<GameController>.Instance.StartCoroutine(CoroutineOnForemanDefeatedInCombat(res));
            }
        }

        private static IEnumerator CoroutineOnForemanDefeatedInCombat(Chapter3Resolution res)
        {
            if (res.LoreDelta > 0)
            {
                AwardLore(res.LoreDelta);
            }
            DestroyChapterNodeById(Chapter3Rules.TokenGoblinCrackSeal);
            DestroyChapterNodeById(Chapter3Rules.TokenDarknessCrack);
            yield return CoroutineShowDialogue(res.MessageKey);
            if (res.GrantTitleId > 0)
            {
                yield return CoroutineAwardTitle(res.GrantTitleId);
            }
            yield return CoroutineShowDialogue("CH3_ENDING_VICTORY_HOOK");
            EndChapterToRest(isVictory: true);
        }

        private static IEnumerator CoroutineApplyResolution(GameNode node, Chapter3Resolution res)
        {
            if (res == null)
            {
                yield break;
            }

            // Captura origem, espaco e token ANTES de DestroyChapterNode limpar node.Space.
            int tokenId = node != null ? node.UniqueTokenId : -1;
            TileSpace originSpace = node != null ? node.Space : null;
            int originSecId = (originSpace != null && originSpace.Tile != null && originSpace.Tile.Section != null)
                ? originSpace.Tile.Section.Id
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

            if (res.AdvanceToAct2)
            {
                yield return CoroutineShowDialogue("CH3_ACT2_BANNER");
            }
            if (res.AdvanceToAct3)
            {
                yield return CoroutineShowDialogue("CH3_ACT3_BANNER");
            }

            if (tokenId == Chapter3Rules.TokenStatueWatchers && res.Passed)
            {
                DestroyChapterNodeById(Chapter3Rules.TokenDarknessStatues);
            }
            if (res.SealCrack)
            {
                DestroyChapterNodeById(Chapter3Rules.TokenDarknessCrack);
            }

            if (res.TriggerCollapse && !State.CollapseTriggered)
            {
                yield return CoroutineTriggerMountainCollapse();
                if (originSpace != null && originSpace.Tile != null && !originSpace.Tile.IsVisible)
                {
                    originSpace = null;
                }
                int m1Threshold = Chapter3Rules.GetThreatMilestone1(GetPlayerCount());
                if (GameData.GlobalVariables.AdventureThreat >= m1Threshold && !State.ThreatMilestone1Triggered)
                {
                    State.ThreatMilestone1Triggered = true;
                    Adventure adv = SingletonBehaviour<GameController>.Instance != null
                        ? SingletonBehaviour<GameController>.Instance.CurrentAdventure
                        : null;
                    CustomMissionEngine.UnregisterCustomThreatEvent(adv, "CH3_THREAT_INFO_M1");
                    if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
                    {
                        SingletonBehaviour<UI_Game>.Instance.ThreatMeter.RemoveMarker(m1Threshold, tween: true);
                        SingletonBehaviour<UI_Game>.Instance.ThreatMeter.ResetHighlightMarker();
                    }
                }
            }

            if (res.Spawns != null && res.Spawns.Length > 0)
            {
                yield return CoroutineSpawnEnemySpecs(res.Spawns, originSpace);
            }

            if (res.GrantTitleId > 0)
            {
                yield return CoroutineAwardTitle(res.GrantTitleId);
            }

            if (res.GrantLegendarium)
            {
                yield return CoroutineAwardLegendarium();
            }

            SaveStateToGame();
            UpdateHudObjectiveAndRules();

            if (res.EndChapterVictory)
            {
                yield return CoroutineShowDialogue("CH3_ENDING_VICTORY_HOOK");
                EndChapterToRest(isVictory: true);
                yield break;
            }

            yield return CoroutineCheckThreatMilestones();
        }

        private static IEnumerator CoroutineTriggerMountainCollapse()
        {
            if (State.CollapseTriggered)
            {
                yield break;
            }
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            EnsurePlanLoaded(gameMap);
            int p = GetPlayerCount();

            if (gameMap == null || gameMap.SectionCount <= 2)
            {
                State.CollapseTriggered = true;
                SaveStateToGame();
                yield return CoroutineShowDialogue("CH3_COLLAPSE_FALLBACK_SLIDE");
                yield return CoroutineSpawnEnemySpecs(Chapter3Rules.GetCollapseSpawns(p), null);
                yield break;
            }

            CalculateConnectedSpaces(gameMap);
            int[][] adjacency = new int[gameMap.SectionCount][];
            for (int i = 0; i < gameMap.SectionCount; i++)
            {
                Section sec = gameMap.GetSection(i);
                adjacency[i] = (sec != null && sec.TileCount > 0)
                    ? GetAdjacentSectionIds(sec.Tiles[0])
                    : new int[0];
            }

            int[] priorityOrder = BuildCollapsePriorityOrder();
            int collapseSecId = Chapter3Rules.SelectCollapsibleSectionId(
                gameMap.SectionCount,
                adjacency,
                0,
                State.ShelterSectionId,
                State.GoblinCrackSectionId,
                State.RevealedSectionMask,
                priorityOrder);

            if (collapseSecId < 0)
            {
                State.CollapseTriggered = true;
                SaveStateToGame();
                yield return CoroutineShowDialogue("CH3_COLLAPSE_FALLBACK_SLIDE");
                yield return CoroutineSpawnEnemySpecs(Chapter3Rules.GetCollapseSpawns(p), null);
                yield break;
            }

            Section collapseSec = gameMap.GetSection(collapseSecId);
            Tile collapseTile = (collapseSec != null && collapseSec.TileCount > 0) ? collapseSec.Tiles[0] : null;
            if (collapseTile == null)
            {
                State.CollapseTriggered = true;
                SaveStateToGame();
                yield return CoroutineShowDialogue("CH3_COLLAPSE_FALLBACK_SLIDE");
                yield return CoroutineSpawnEnemySpecs(Chapter3Rules.GetCollapseSpawns(p), null);
                yield break;
            }

            State.CollapseTriggered = true;
            State.CollapsedSectionId = collapseSecId;
            SaveStateToGame();

            string tileCode = (collapseTile.Model != null && !string.IsNullOrEmpty(collapseTile.Model.Id))
                ? collapseTile.Model.Id
                : ("Section_" + collapseSecId);

            if (SingletonBehaviour<MapTileManager>.IsInitialized)
            {
                SingletonBehaviour<MapTileManager>.Instance.PerformCloudReveal(collapseTile);
            }
            CustomMissionEngine.FocusCameraSmooth(collapseTile.Bounds.center, 0.55f, 0.45f);
            yield return new WaitForSeconds(0.55f);
            collapseTile.SetHighlight(true);

            string warnMsg = string.Format(Localization.Get("CH3_COLLAPSE_WARNING", true, 0uL), tileCode);
            yield return CoroutineShowRawDialogue("CH3_DYNAMIC_COLLAPSE_WARN", warnMsg);

            string evacMsg = string.Format(Localization.Get("CH3_COLLAPSE_EVACUATE", true, 0uL), tileCode);
            yield return CoroutineShowRawDialogue("CH3_DYNAMIC_COLLAPSE_EVAC", evacMsg);

            collapseTile.SetHighlight(false);
            HideNativeExploreNode(collapseTile);
            DestroyTokensOnSection(collapseSecId);

            // Padrao nativo de HideTile.cs: renderQueue = -1 e SetVisibility(false, true).
            if (collapseTile.SharedMaterial != null)
            {
                collapseTile.SharedMaterial.renderQueue = -1;
            }
            collapseTile.SetVisibility(false, true);
            yield return new WaitForSeconds(0.45f);

            CalculateConnectedSpaces(gameMap);
            UpdateExteriorGlobalBounds(gameMap);

            yield return CoroutineSpawnEnemySpecs(Chapter3Rules.GetCollapseSpawns(p), null);
            UpdateHudObjectiveAndRules();
        }

        private static int[] BuildCollapsePriorityOrder()
        {
            List<int> order = new List<int>(CurrentPlan.Count);
            Chapter3TileRole[] preferredRoles = new Chapter3TileRole[]
            {
                Chapter3TileRole.RuinedBridges,
                Chapter3TileRole.ExtraHighPass,
                Chapter3TileRole.ExtraCastleRuins,
                Chapter3TileRole.ExtraGarrison,
                Chapter3TileRole.ExtraTowerRuins,
                Chapter3TileRole.ExtraMountainLake,
                Chapter3TileRole.SteepCrags,
                Chapter3TileRole.SulphurRocks,
                Chapter3TileRole.RidgeRiver,
                Chapter3TileRole.StoneBridge,
                Chapter3TileRole.StatueRidge,
                Chapter3TileRole.WindSweptRock,
                Chapter3TileRole.RazorSpire
            };
            for (int r = 0; r < preferredRoles.Length; r++)
            {
                for (int i = 0; i < CurrentPlan.Count; i++)
                {
                    int secIdx = CurrentPlan[i].Index;
                    if (CurrentPlan[i].Role == preferredRoles[r] &&
                        State.IsSectionRevealed(secIdx) &&
                        !order.Contains(secIdx))
                    {
                        order.Add(secIdx);
                    }
                }
            }
            return order.ToArray();
        }

        private static void DestroyTokensOnSection(int sectionId)
        {
            GameNode[] nodes = UnityEngine.Object.FindObjectsOfType<GameNode>(true);
            if (nodes == null) return;
            for (int i = 0; i < nodes.Length; i++)
            {
                GameNode n = nodes[i];
                if (n == null || n.UniqueTokenId < Chapter3Rules.TokenMinId || n.UniqueTokenId > Chapter3Rules.TokenMaxId)
                {
                    continue;
                }
                if (n.Space != null && n.Space.Tile != null && n.Space.Tile.Section != null && n.Space.Tile.Section.Id == sectionId)
                {
                    DestroyChapterNode(n);
                }
            }
        }

        private static IEnumerator CoroutineCheckThreatMilestones()
        {
            int p = GetPlayerCount();
            int threat = GameData.GlobalVariables.AdventureThreat;
            int m1 = Chapter3Rules.GetThreatMilestone1(p);
            int m2 = Chapter3Rules.GetThreatMilestone2(p);

            if (!State.ThreatMilestone1Triggered && threat >= m1)
            {
                yield return CoroutineExecuteThreatMilestone(1, manageMarkerUi: true);
            }

            if (!State.ThreatMilestone2Triggered && threat >= m2)
            {
                yield return CoroutineExecuteThreatMilestone(2, manageMarkerUi: true);
            }
        }

        private static IEnumerator CoroutineExecuteThreatMilestone(int milestoneIndex, bool manageMarkerUi)
        {
            int p = GetPlayerCount();
            int markerThreshold = milestoneIndex == 1
                ? Chapter3Rules.GetThreatMilestone1(p)
                : Chapter3Rules.GetThreatMilestone2(p);
            string infoKey = milestoneIndex == 1 ? "CH3_THREAT_INFO_M1" : "CH3_THREAT_INFO_M2";

            if (milestoneIndex == 1)
            {
                if (State.ThreatMilestone1Triggered) yield break;
                State.ThreatMilestone1Triggered = true;
            }
            else
            {
                if (State.ThreatMilestone2Triggered) yield break;
                State.ThreatMilestone2Triggered = true;
            }
            SaveStateToGame();

            Adventure adv = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.CurrentAdventure
                : null;
            UIThreatMeter meter = SingletonBehaviour<UI_Game>.Instance != null
                ? SingletonBehaviour<UI_Game>.Instance.ThreatMeter
                : null;

            if (manageMarkerUi)
            {
                CustomMissionEngine.UnregisterCustomThreatEvent(adv, infoKey);
                if (meter != null)
                {
                    meter.HighlightMarker(markerThreshold, showFX: true);
                }
                if (SingletonBehaviour<AudioController>.Instance != null)
                {
                    SingletonBehaviour<AudioController>.Instance.PlayThreatThresholdReached();
                }
            }

            if (milestoneIndex == 1 && !State.CollapseTriggered)
            {
                yield return CoroutineTriggerMountainCollapse();
            }
            else
            {
                yield return CoroutineSpawnEnemySpecs(Chapter3Rules.GetMilestoneSpawns(milestoneIndex, p), null);
            }

            if (manageMarkerUi && meter != null)
            {
                meter.RemoveMarker(markerThreshold, tween: true);
                meter.ResetHighlightMarker();
            }
        }

        private static IEnumerator CoroutineSpawnEnemySpecs(Chapter3EnemySpawnSpec[] specs, TileSpace preferredSpace)
        {
            Adventure adv = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.CurrentAdventure : null;
            if (adv == null || specs == null || specs.Length == 0)
            {
                yield break;
            }

            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            int preferredSecId = (preferredSpace != null && preferredSpace.Tile != null && preferredSpace.Tile.Section != null)
                ? preferredSpace.Tile.Section.Id
                : -1;
            HashSet<TileSpace> usedSpaces = new HashSet<TileSpace>();
            HashSet<string> announced = new HashSet<string>();
            int p = GetPlayerCount();

            for (int s = 0; s < specs.Length; s++)
            {
                Chapter3EnemySpawnSpec spec = specs[s];
                if (spec == null) continue;

                EnemyModel model = ResolveOwnedEnemyWithFallback(spec.EnemyId, spec.FallbackEnemyId);
                if (model == null) continue;

                int inPlay = adv.GetUnitsInPlayCount(model) + adv.GetUnitsPendingCount(model) + adv.GetUnitsReservedCount(model);
                int maxUnits = model.MaxUnitsInPlay > 0 ? model.MaxUnitsInPlay : 3;
                int avail = maxUnits - inPlay;
                if (avail <= 0 && spec.FallbackEnemyId > 0 && spec.FallbackEnemyId != model.Id)
                {
                    model = ResolveOwnedEnemyWithFallback(spec.FallbackEnemyId, 0);
                    if (model == null) continue;
                    inPlay = adv.GetUnitsInPlayCount(model) + adv.GetUnitsPendingCount(model) + adv.GetUnitsReservedCount(model);
                    maxUnits = model.MaxUnitsInPlay > 0 ? model.MaxUnitsInPlay : 3;
                    avail = maxUnits - inPlay;
                }
                if (avail <= 0) continue;

                int groupCap = Mathf.Min(model.MaxUnitCount > 0 ? model.MaxUnitCount : 1, 3);
                int count = Mathf.Clamp(spec.UnitCount, 1, Mathf.Min(groupCap, avail));

                EnemyGroup grp = adv.SpawnGroup(model, count);
                if (grp == null) continue;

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

                if (!string.IsNullOrEmpty(spec.AnnouncementKey) && announced.Add(spec.AnnouncementKey))
                {
                    yield return CoroutineShowDialogue(spec.AnnouncementKey);
                }

                grp.UniqueTokenId = adv.GetUniqueId(grp.Model, grp.IsElite);
                adv.EnemiesInPlay.Add(grp);

                TileSpace targetSpace = CustomMissionEngine.PickExploredSpawnSpace(gameMap, preferredSpace, preferredSecId, usedSpaces);
                if (targetSpace != null)
                {
                    usedSpaces.Add(targetSpace);
                }
                yield return CustomMissionEngine.CoroutineAnnounceAndPlaceEnemyGroup(grp, targetSpace);
            }
        }

        private static EnemyModel ResolveOwnedEnemyWithFallback(int primaryId, int fallbackId)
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

        private static IEnumerator CoroutineAwardLegendarium()
        {
            ItemModel item = UserCollectionManager.GetItem(Chapter3Rules.ItemLegendariumOfThrorId, ownedOnly: true);
            if (item == null)
            {
                item = UserCollectionManager.GetItem(Chapter3Rules.ItemOldMapFallbackId, ownedOnly: false);
            }
            if (item == null)
            {
                yield break;
            }
            if (!SingletonBehaviour<GameData>.Instance.IsItemInInventory(item))
            {
                SingletonBehaviour<GameData>.Instance.GroupItemIds.Add(item.Id);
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

        private static void CreatePlannedTokensForTile(Map map, Tile tile, Chapter3TilePlan slot, bool revealNow)
        {
            if (slot == null || tile == null)
            {
                return;
            }
            if (slot.PrimaryTokenId > 0 && !State.IsTokenDone(slot.PrimaryTokenId))
            {
                CreateEncounterNode(map, tile, GetFreeSpaceIndex(tile, 0), slot.PrimaryTokenId, revealNow);
            }
            if (slot.SecondaryTokenId > 0 && !State.IsTokenDone(slot.SecondaryTokenId))
            {
                CreateEncounterNode(map, tile, GetFreeSpaceIndex(tile, 1), slot.SecondaryTokenId, revealNow);
            }
            if (slot.TerrainTokenId > 0)
            {
                CreateTerrainOrDarknessNode(map, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), revealNow);
            }
            if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId))
            {
                CreateTerrainOrDarknessNode(map, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, revealNow);
            }
        }

        private static void EnsureSavedTokensForSlot(Map gameMap, Tile tile, Chapter3TilePlan slot)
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
                CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), revealNow: true);
            }
            if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
            {
                CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, revealNow: true);
            }
        }

        private static bool ShouldDarknessBeCleared(int darknessTokenId)
        {
            if (darknessTokenId == Chapter3Rules.TokenDarknessStatues && State.IsCoreTokenDone(Chapter3Rules.TokenStatueWatchers)) return true;
            if (darknessTokenId == Chapter3Rules.TokenDarknessCrack && State.IsClimaxResolved()) return true;
            return false;
        }

        private static void CreateEncounterNode(Map map, Tile tile, int spaceIdx, int tokenId, bool revealNow)
        {
            Token3DManager.TokenTypes tType = GetEncounterTokenType(tokenId);
            if (!Chapter3Rules.IsValidSpawnedCircleToken((int)tType))
            {
                return;
            }
            GameNodeTypes nType = Chapter3Rules.IsThreatTokenId(tokenId) ? GameNodeTypes.Threat : GameNodeTypes.Encounter;
            GameNode node = CreateJourneyTokenNode(map, tile, spaceIdx, "Ch3Token_" + tokenId, tType, tokenId, nType, claimSpaceNode: true);
            if (node == null) return;
            if (revealNow)
            {
                RevealedTokenIds.Add(tokenId);
                node.gameObject.SetActive(true);
                node.Reveal(false, 0f);
                CustomMissionEngine.EnsureFallingNodeSettled(node);
            }
            else
            {
                node.Hide(false);
                node.gameObject.SetActive(false);
            }
        }

        private static void CreateTerrainOrDarknessNode(Map map, Tile tile, int tokenId, GameNodeTypes nType, Token3DManager.TokenTypes tType, bool revealNow)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return;
            }
            GameNode node = CreateJourneyTokenNode(map, tile, 0, "Ch3Node_" + tokenId, tType, tokenId, nType, claimSpaceNode: true);
            if (node == null) return;
            if (revealNow)
            {
                RevealedTokenIds.Add(tokenId);
                node.gameObject.SetActive(true);
                node.Reveal(false, 0f);
                CustomMissionEngine.EnsureFallingNodeSettled(node);
                if (nType == GameNodeTypes.Terrain)
                {
                    CustomMissionEngine.ApplyTerrainVisualMode(node);
                }
            }
            else
            {
                node.Hide(false);
                node.gameObject.SetActive(false);
            }
        }

        private static GameNode CreateJourneyTokenNode(Map map, Tile tile, int spaceIndex, string name, Token3DManager.TokenTypes tokenType, int uniqueId, GameNodeTypes nodeType, bool claimSpaceNode)
        {
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return null;
            }
            TileSpace space;
            Vector3 pos = CustomMissionEngine.ComputeNonOverlappingPosition(
                tile,
                spaceIndex,
                isLargeTerrain: nodeType == GameNodeTypes.Terrain,
                out space,
                excludePrintedDarkness: nodeType == GameNodeTypes.Darkness);
            if (space == null)
            {
                return null;
            }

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
            if (sectionId == State.CollapsedSectionId)
            {
                yield break;
            }
            Map gameMap = SingletonBehaviour<GameController>.Instance != null ? SingletonBehaviour<GameController>.Instance.GameMap : null;
            EnsurePlanLoaded(gameMap);
            Chapter3TilePlan slot = GetPlanForSection(sectionId);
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
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.TerrainTokenId, GameNodeTypes.Terrain, GetTerrainType(slot.TerrainTokenId), revealNow: false);
                }
                if (slot.DarknessTokenId > 0 && !ShouldDarknessBeCleared(slot.DarknessTokenId) && FindNodeById(slot.DarknessTokenId) == null)
                {
                    CreateTerrainOrDarknessNode(gameMap, tile, slot.DarknessTokenId, GameNodeTypes.Darkness, Token3DManager.TokenTypes.Hexagon_Darkness, revealNow: false);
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
            if (tokenId <= 0 || RevealedTokenIds.Contains(tokenId)) yield break;
            GameNode node = FindNodeById(tokenId);
            if (node == null) yield break;
            RevealedTokenIds.Add(tokenId);
            yield return CustomMissionEngine.CoroutineRevealTerrainBatch(new GameNode[] { node }, GetTerrainNameKey, "CH3_DYNAMIC_PLACE_TERRAIN");
        }

        private static IEnumerator CoroutineRevealDarknessNode(int tokenId)
        {
            if (tokenId <= 0 || RevealedTokenIds.Contains(tokenId)) yield break;
            GameNode node = FindNodeById(tokenId);
            if (node == null) yield break;
            RevealedTokenIds.Add(tokenId);
            yield return CustomMissionEngine.CoroutineRevealDarknessNode(node, "CH3_PLACE_DARKNESS");
        }

        private static IEnumerator CoroutineRevealSingleToken(int tokenId)
        {
            if (tokenId <= 0 || State.IsTokenDone(tokenId)) yield break;
            GameNode node = FindNodeById(tokenId);
            if (node == null) yield break;
            RevealedTokenIds.Add(tokenId);
            string msg = FormatPlaceTokenMessage(tokenId);
            yield return CustomMissionEngine.CoroutineRevealAnimatedNode(node, "CH3_DYNAMIC_PLACE_TOKEN", msg, 0.55f);
        }

        private static string FormatPlaceTokenMessage(int tokenId)
        {
            string templateKey = "PLACE_SEARCH";
            if (Chapter3Rules.IsPersonTokenId(tokenId)) templateKey = "PLACE_PERSON";
            else if (Chapter3Rules.IsThreatTokenId(tokenId)) templateKey = "PLACE_THREAT";

            string flavor = Localization.Get(GetPlaceFlavorKey(tokenId), true, 0uL);
            return string.Format(Localization.Get(templateKey, true, 0uL), flavor);
        }

        private static IEnumerator CoroutineHighlightStartSpaceForHeroes(Tile startTile)
        {
            if (startTile == null || startTile.Spaces == null || startTile.Spaces.Length == 0) yield break;
            TileSpace space = startTile.Spaces[0];
            Vector3 center = space.GetCenterPosition();
            GameViewHighlight highlight = CustomMissionEngine.SpawnHighlight(center, space.transform.rotation);
            CustomMissionEngine.FocusCameraSmooth(center, 0.5f, 0.45f);
            yield return new WaitForSeconds(0.5f);
            yield return CoroutineShowDialogue("CH3_PLACE_HEROES_START");
            CustomMissionEngine.ReturnHighlight(highlight);
        }

        private static void UpdateHudObjectiveAndRules()
        {
            UI_Game ui = SingletonBehaviour<UI_Game>.Instance;
            if (ui == null) return;
            if (ui.LabelObjective != null)
            {
                string key = Chapter3Rules.GetObjectiveKey(State);
                if (key == "CH3_OBJ_ACT3_SEAL")
                {
                    string formatted = string.Format(
                        Localization.Get(key, true, 0uL),
                        State.BarricadeProgress,
                        Chapter3Rules.GetBarricadeTarget(GetPlayerCount()));
                    Localization.ReplaceKey("CH3_DYNAMIC_OBJ", formatted);
                    ui.LabelObjective.UpdateLocalization("CH3_DYNAMIC_OBJ");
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

                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter3Rules.ChainCh3CrackSealed, State.CrackSealed);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter3Rules.ChainCh3ForemanSlain, State.ForemanDefeated);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter3Rules.ChainCh3SuppliesSaved, State.SuppliesSaved);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter3Rules.ChainCh3RelicFound, State.RelicAwarded);
                AddUniqueChainId(serialized.UnlockedChainEncounterIds, Chapter3Rules.ChainCh3ThreatFallback, State.AlternativeEndingTriggered || !isVictory);

                if (!serialized.CompletedAdventureIds.Contains(Chapter3Rules.AdventureId))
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
                    serialized.CompletedAdventureIds.Add(Chapter3Rules.AdventureId);
                }

                serialized.CurrentAdventureId = Chapter3Rules.AdventureId;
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

        private static IEnumerator CoroutineShowChoiceDialogue(string promptKey, string[] choiceKeys, Action<int> onChosen)
        {
            yield return CoroutineShowChoicePacket(new LocalizationPacket(promptKey), choiceKeys, onChosen);
        }

        private static IEnumerator CoroutineShowRawChoiceDialogue(string dynKey, string rawPrompt, string[] choiceKeys, Action<int> onChosen)
        {
            Localization.ReplaceKey(dynKey, rawPrompt);
            yield return CoroutineShowChoicePacket(new LocalizationPacket(dynKey), choiceKeys, onChosen);
        }

        private static IEnumerator CoroutineShowChoicePacket(LocalizationPacket promptPacket, string[] choiceKeys, Action<int> onChosen)
        {
            if (choiceKeys == null || choiceKeys.Length == 0)
            {
                if (onChosen != null) onChosen(0);
                yield break;
            }
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage) yield return null;

            MessageChoiceItem[] items = new MessageChoiceItem[choiceKeys.Length];
            for (int i = 0; i < choiceKeys.Length; i++)
            {
                items[i] = new MessageChoiceItem
                {
                    Localization = new LocalizationPacket(choiceKeys[i]),
                    HasDependencies = false,
                    Event = new FsmEvent("OPT_" + i)
                };
            }

            int picked = 0;
            bool done = false;
            dialog.ShowMultipleChoiceMessage(
                promptPacket,
                default(PopupOptions),
                items,
                null,
                delegate(MessageChoiceItem chosen)
                {
                    for (int i = 0; i < items.Length; i++)
                    {
                        if (chosen == items[i])
                        {
                            picked = i;
                            break;
                        }
                    }
                    done = true;
                    dialog.Close(false, null);
                });

            while (!done || dialog.IsShowingMessage) yield return null;
            if (onChosen != null) onChosen(picked);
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

            int selectedIndex = -1;
            bool done = false;
            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage) yield return null;

            LocalizationPacket packet;
            if (rawText)
            {
                const string dynKey = "CH3_DYNAMIC_HERO_SELECT";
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
                delegate { return selectedIndex >= 0; },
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

            const string dynKey = "CH3_DYNAMIC_CHALLENGE";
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
            yield return CustomMissionEngine.CoroutineShowDialogue(locKey);
        }

        private static IEnumerator CoroutineShowRawDialogue(string dynKey, string rawText)
        {
            yield return CustomMissionEngine.CoroutineShowRawDialogue(dynKey, rawText);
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
                string preferred = Chapter3Rules.GetPreferredTileId(slot);
                Tile match = null;
                if (!string.IsNullOrEmpty(preferred))
                {
                    string phys = Chapter3Rules.GetPhysicalTileNumber(preferred);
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
                    string fb = Chapter3Rules.GetFallbackTileIdFor(preferred);
                    if (!string.IsNullOrEmpty(fb))
                    {
                        string fbPhys = Chapter3Rules.GetPhysicalTileNumber(fb);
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

            CustomMissionEngine.MarkSectionBoundsDirty(section);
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
                if (cur == State.CollapsedSectionId) continue;
                Section sec = map.GetSection(cur);
                if (sec == null || sec.TileCount == 0) continue;
                int[] adj = GetAdjacentSectionIds(sec.Tiles[0]);
                for (int i = 0; i < adj.Length; i++)
                {
                    int nb = adj[i];
                    if (nb >= 0 && nb < count && nb != State.CollapsedSectionId && !visited[nb])
                    {
                        visited[nb] = true;
                        parent[nb] = cur;
                        queue.Enqueue(nb);
                    }
                }
            }
            return parent;
        }

        private static IEnumerator CoroutineShowDirectionalLandmarkHintIfApplicable(int originSecId, int tokenId, Chapter3Resolution res)
        {
            if (res == null || !res.Passed || State.ShelterSectionId < 0 || State.IsSectionExplored(State.ShelterSectionId))
            {
                yield break;
            }
            bool isHintEncounter =
                tokenId == Chapter3Rules.TokenStoneBridgeCrossing ||
                tokenId == Chapter3Rules.TokenRazorSpireLookout ||
                tokenId == Chapter3Rules.TokenStatueWatchers ||
                (tokenId == Chapter3Rules.TokenWindSweptGiants && res.ClueDelta > 0);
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
            int nextLandmarkSec = MapTopologyRules.FindNextLandmarkSectionOnPath(parents, originSecId, State.ShelterSectionId);
            if (nextLandmarkSec < 0)
            {
                yield return CoroutineShowDialogue("CH3_HINT_NEAR_OBJECTIVE");
                yield break;
            }

            Section lmSec = gameMap.GetSection(nextLandmarkSec);
            string tileId = (lmSec != null && lmSec.TileCount > 0 && lmSec.Tiles[0] != null && lmSec.Tiles[0].Model != null)
                ? lmSec.Tiles[0].Model.Id
                : string.Empty;
            string phrase = MapTopologyRules.GetLandmarkPhraseForTileId(tileId, Chapter3Rules.AdventureId);
            string formatted = string.Format(Localization.Get("CH3_HINT_LANDMARK_FMT", true, 0uL), phrase);
            yield return CoroutineShowRawDialogue("CH3_DYNAMIC_DIRECTION_HINT", formatted);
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

        private static List<Section> BuildNearShelterTargetSections(Map map, int shelterSectionId)
        {
            List<Section> list = new List<Section>(map.SectionCount);
            Section shelter = shelterSectionId >= 0 ? map.GetSection(shelterSectionId) : null;
            if (shelter != null)
            {
                list.Add(shelter);
                CalculateConnectedSpaces(map);
                if (shelter.TileCount > 0)
                {
                    int[] adj = GetAdjacentSectionIds(shelter.Tiles[0]);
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
                        if (localEdge == null || !localEdge.IsConnectableEdge || !CustomMissionEngine.IsWalkableVisualEdgeConnection(localEdge, targetEdge)) continue;

                        CustomMissionEngine.ResetSectionForSnap(newSection, newTile);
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
                if (!CustomMissionEngine.CanEdgesMatchVisually(edgeA, edgeB)) return false;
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
                if (sec.Id == State.CollapsedSectionId) continue;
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
                            if (hexB == null || hexB.Space == null || hexA.Space == hexB.Space || hexB.Tile == null) continue;
                            if (hexB.Tile.Section != null && hexB.Tile.Section.Id == State.CollapsedSectionId) continue;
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
            if (startSectionId < 0 || startSectionId >= count || startSectionId == State.CollapsedSectionId) return dist;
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
                    if (nb >= 0 && nb < count && nb != State.CollapsedSectionId && dist[nb] < 0)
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
                        if (nbId != ownId && nbId != State.CollapsedSectionId && !result.Contains(nbId)) result.Add(nbId);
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
            CustomMissionEngine.UpdateVisibleMapBounds(map, State.IsSectionRevealed);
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

        private static Chapter3TilePlan GetPlanForSection(int sectionId)
        {
            for (int i = 0; i < CurrentPlan.Count; i++)
            {
                if (CurrentPlan[i].Index == sectionId) return CurrentPlan[i];
            }
            return null;
        }

        private static string GetFlavorKeyForSection(int sectionId)
        {
            Chapter3TilePlan slot = GetPlanForSection(sectionId);
            return slot != null ? slot.FlavorKey : "CH3_TILE_DESC_EXTRA_HIGH_PASS";
        }

        private static Token3DManager.TokenTypes GetEncounterTokenType(int tokenId)
        {
            if (Chapter3Rules.IsThreatTokenId(tokenId)) return Token3DManager.TokenTypes.Circle_Threat;
            if (tokenId == Chapter3Rules.TokenRazorSpireLookout || tokenId == Chapter3Rules.TokenShelterCamp)
                return Token3DManager.TokenTypes.Circle_Human;
            if (tokenId == Chapter3Rules.TokenPonyBaggage)
                return Token3DManager.TokenTypes.Circle_Dwarf;
            return Token3DManager.TokenTypes.Circle_Search;
        }

        private static string GetTerrainNameKey(int tokenId, bool plural)
        {
            if (tokenId == Chapter3Rules.TokenTerrainShelterFire || tokenId == Chapter3Rules.TokenTerrainCrackFire)
                return plural ? "TERRAIN_NODE_FIRE_PLURAL" : "TERRAIN_NODE_FIRE";
            if (tokenId == Chapter3Rules.TokenTerrainBushes)
                return plural ? "TERRAIN_NODE_BUSHES_PLURAL" : "TERRAIN_NODE_BUSHES";
            if (tokenId == Chapter3Rules.TokenTerrainFog)
                return plural ? "TERRAIN_NODE_FOG_PLURAL" : "TERRAIN_NODE_FOG";
            if (tokenId == Chapter3Rules.TokenTerrainPit)
                return plural ? "TERRAIN_NODE_PITS_PLURAL" : "TERRAIN_NODE_PITS";
            if (tokenId == Chapter3Rules.TokenTerrainWeb)
                return plural ? "TERRAIN_NODE_WEB_PLURAL" : "TERRAIN_NODE_WEB";
            if (tokenId == Chapter3Rules.TokenTerrainLog)
                return plural ? "TERRAIN_NODE_LOG_PLURAL" : "TERRAIN_NODE_LOG";
            return plural ? "TERRAIN_NODE_ROCKS_PLURAL" : "TERRAIN_NODE_ROCKS";
        }

        private static Token3DManager.TokenTypes GetTerrainType(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenTerrainShelterFire || tokenId == Chapter3Rules.TokenTerrainCrackFire)
                return Token3DManager.TokenTypes.Terrain_Fire;
            if (tokenId == Chapter3Rules.TokenTerrainBushes) return Token3DManager.TokenTypes.Terrain_Bushes;
            if (tokenId == Chapter3Rules.TokenTerrainFog) return Token3DManager.TokenTypes.Terrain_Fog;
            if (tokenId == Chapter3Rules.TokenTerrainPit) return Token3DManager.TokenTypes.Terrain_Pit;
            if (tokenId == Chapter3Rules.TokenTerrainWeb) return Token3DManager.TokenTypes.Terrain_Web;
            if (tokenId == Chapter3Rules.TokenTerrainLog) return Token3DManager.TokenTypes.Terrain_Log;
            return Token3DManager.TokenTypes.Terrain_Rocks;
        }

        private static string GetTerrainInfoKey(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenTerrainShelterFire || tokenId == Chapter3Rules.TokenTerrainCrackFire)
                return "TERRAIN_NODE_INFO_FIRE";
            if (tokenId == Chapter3Rules.TokenTerrainBushes) return "TERRAIN_NODE_INFO_BUSHES";
            if (tokenId == Chapter3Rules.TokenTerrainFog) return "TERRAIN_NODE_INFO_FOG";
            if (tokenId == Chapter3Rules.TokenTerrainPit) return "TERRAIN_NODE_INFO_PITS";
            if (tokenId == Chapter3Rules.TokenTerrainWeb) return "TERRAIN_NODE_INFO_WEB";
            if (tokenId == Chapter3Rules.TokenTerrainLog) return "TERRAIN_NODE_INFO_LOG";
            return "TERRAIN_NODE_INFO_ROCKS";
        }

        private static string GetPlaceFlavorKey(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenPassCairn) return "CH3_CAIRN_PLACE";
            if (tokenId == Chapter3Rules.TokenStoneBridgeCrossing) return "CH3_STONE_BRIDGE_PLACE";
            if (tokenId == Chapter3Rules.TokenRidgeRiverFord) return "CH3_RIDGE_RIVER_PLACE";
            if (tokenId == Chapter3Rules.TokenRazorSpireLookout) return "CH3_RAZOR_SPIRE_PLACE";
            if (tokenId == Chapter3Rules.TokenDwarfRelic) return "CH3_DWARF_RELIC_PLACE";
            if (tokenId == Chapter3Rules.TokenSteepCragsClimb) return "CH3_STEEP_CRAGS_PLACE";
            if (tokenId == Chapter3Rules.TokenWindSweptGiants) return "CH3_GIANTS_PLACE";
            if (tokenId == Chapter3Rules.TokenRuinedSpan) return "CH3_RUINED_SPAN_PLACE";
            if (tokenId == Chapter3Rules.TokenStatueWatchers) return "CH3_STATUES_PLACE";
            if (tokenId == Chapter3Rules.TokenSulphurCrevice) return "CH3_SULPHUR_PLACE";
            if (tokenId == Chapter3Rules.TokenPonyBaggage) return "CH3_PONY_BAGGAGE_PLACE";
            if (tokenId == Chapter3Rules.TokenShelterCamp) return "CH3_SHELTER_CAMP_PLACE";
            if (tokenId == Chapter3Rules.TokenGoblinCrackSeal) return "CH3_CRACK_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraPassScouts) return "CH3_EXTRA_SCOUTS_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraPassRuins) return "CH3_EXTRA_PASS_RUINS_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraCastleBanner) return "CH3_EXTRA_CASTLE_BANNER_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraCastleUruks) return "CH3_EXTRA_CASTLE_URUKS_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonCache) return "CH3_EXTRA_GARRISON_CACHE_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonWargs) return "CH3_EXTRA_GARRISON_WARGS_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraTowerSignal) return "CH3_EXTRA_TOWER_SIGNAL_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraTowerTaskmaster) return "CH3_EXTRA_TOWER_TASK_PLACE";
            if (tokenId == Chapter3Rules.TokenExtraLakeMist) return "CH3_EXTRA_LAKE_MIST_PLACE";
            return "CH3_EXTRA_LAKE_TROLL_PLACE";
        }

        private static string GetInspectKey(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenPassCairn) return "CH3_CAIRN_INSPECT";
            if (tokenId == Chapter3Rules.TokenStoneBridgeCrossing) return "CH3_STONE_BRIDGE_INSPECT";
            if (tokenId == Chapter3Rules.TokenRidgeRiverFord) return "CH3_RIDGE_RIVER_INSPECT";
            if (tokenId == Chapter3Rules.TokenRazorSpireLookout) return "CH3_RAZOR_SPIRE_INSPECT";
            if (tokenId == Chapter3Rules.TokenDwarfRelic) return "CH3_DWARF_RELIC_INSPECT";
            if (tokenId == Chapter3Rules.TokenSteepCragsClimb) return "CH3_STEEP_CRAGS_INSPECT";
            if (tokenId == Chapter3Rules.TokenWindSweptGiants) return "CH3_GIANTS_INSPECT";
            if (tokenId == Chapter3Rules.TokenRuinedSpan) return "CH3_RUINED_SPAN_INSPECT";
            if (tokenId == Chapter3Rules.TokenStatueWatchers) return "CH3_STATUES_INSPECT";
            if (tokenId == Chapter3Rules.TokenSulphurCrevice) return "CH3_SULPHUR_INSPECT";
            if (tokenId == Chapter3Rules.TokenPonyBaggage) return "CH3_PONY_BAGGAGE_INSPECT";
            if (tokenId == Chapter3Rules.TokenShelterCamp) return "CH3_SHELTER_CAMP_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraPassScouts) return "CH3_EXTRA_SCOUTS_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraPassRuins) return "CH3_EXTRA_PASS_RUINS_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraCastleBanner) return "CH3_EXTRA_CASTLE_BANNER_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraCastleUruks) return "CH3_EXTRA_CASTLE_URUKS_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonCache) return "CH3_EXTRA_GARRISON_CACHE_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonWargs) return "CH3_EXTRA_GARRISON_WARGS_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraTowerSignal) return "CH3_EXTRA_TOWER_SIGNAL_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraTowerTaskmaster) return "CH3_EXTRA_TOWER_TASK_INSPECT";
            if (tokenId == Chapter3Rules.TokenExtraLakeMist) return "CH3_EXTRA_LAKE_MIST_INSPECT";
            return "CH3_EXTRA_LAKE_TROLL_INSPECT";
        }

        private static string[] GetChoiceButtonKeys(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenWindSweptGiants) return new string[] { "CH3_BTN_GIANTS_LISTEN", "CH3_BTN_GIANTS_DODGE" };
            if (tokenId == Chapter3Rules.TokenStatueWatchers) return new string[] { "CH3_BTN_STATUES_DECIPHER", "CH3_BTN_STATUES_PUSH" };
            return null;
        }

        private static string GetTestKey(int tokenId, int choiceIndex)
        {
            if (tokenId == Chapter3Rules.TokenPassCairn) return "CH3_CAIRN_TEST";
            if (tokenId == Chapter3Rules.TokenStoneBridgeCrossing) return "CH3_STONE_BRIDGE_TEST";
            if (tokenId == Chapter3Rules.TokenRidgeRiverFord) return "CH3_RIDGE_RIVER_TEST";
            if (tokenId == Chapter3Rules.TokenRazorSpireLookout) return "CH3_RAZOR_SPIRE_TEST";
            if (tokenId == Chapter3Rules.TokenDwarfRelic) return "CH3_DWARF_RELIC_TEST";
            if (tokenId == Chapter3Rules.TokenSteepCragsClimb) return "CH3_STEEP_CRAGS_TEST";
            if (tokenId == Chapter3Rules.TokenWindSweptGiants) return choiceIndex == 1 ? "CH3_GIANTS_TEST_B" : "CH3_GIANTS_TEST_A";
            if (tokenId == Chapter3Rules.TokenRuinedSpan) return "CH3_RUINED_SPAN_TEST";
            if (tokenId == Chapter3Rules.TokenStatueWatchers) return choiceIndex == 1 ? "CH3_STATUES_TEST_B" : "CH3_STATUES_TEST_A";
            if (tokenId == Chapter3Rules.TokenSulphurCrevice) return "CH3_SULPHUR_TEST";
            if (tokenId == Chapter3Rules.TokenPonyBaggage) return "CH3_PONY_BAGGAGE_TEST";
            if (tokenId == Chapter3Rules.TokenExtraPassScouts) return "CH3_EXTRA_SCOUTS_TEST";
            if (tokenId == Chapter3Rules.TokenExtraPassRuins) return "CH3_EXTRA_PASS_RUINS_TEST";
            if (tokenId == Chapter3Rules.TokenExtraCastleBanner) return "CH3_EXTRA_CASTLE_BANNER_TEST";
            if (tokenId == Chapter3Rules.TokenExtraCastleUruks) return "CH3_EXTRA_CASTLE_URUKS_TEST";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonCache) return "CH3_EXTRA_GARRISON_CACHE_TEST";
            if (tokenId == Chapter3Rules.TokenExtraGarrisonWargs) return "CH3_EXTRA_GARRISON_WARGS_TEST";
            if (tokenId == Chapter3Rules.TokenExtraTowerSignal) return "CH3_EXTRA_TOWER_SIGNAL_TEST";
            if (tokenId == Chapter3Rules.TokenExtraTowerTaskmaster) return "CH3_EXTRA_TOWER_TASK_TEST";
            if (tokenId == Chapter3Rules.TokenExtraLakeMist) return "CH3_EXTRA_LAKE_MIST_TEST";
            return "CH3_EXTRA_LAKE_TROLL_TEST";
        }

        private static string GetActionButtonKey(int tokenId)
        {
            if (tokenId == Chapter3Rules.TokenPassCairn) return "CH3_BTN_CHECK_CAIRN";
            if (tokenId == Chapter3Rules.TokenStoneBridgeCrossing) return "CH3_BTN_CROSS_BRIDGE";
            if (tokenId == Chapter3Rules.TokenRidgeRiverFord) return "CH3_BTN_FORD_RIVER";
            if (tokenId == Chapter3Rules.TokenRazorSpireLookout) return "CH3_BTN_SCOUT_SPIRE";
            if (tokenId == Chapter3Rules.TokenDwarfRelic) return "CH3_BTN_OPEN_RELIC";
            if (tokenId == Chapter3Rules.TokenSteepCragsClimb) return "CH3_BTN_CLIMB_CRAGS";
            if (tokenId == Chapter3Rules.TokenRuinedSpan) return "CH3_BTN_REPAIR_SPAN";
            if (tokenId == Chapter3Rules.TokenSulphurCrevice) return "CH3_BTN_PROBE_SULPHUR";
            if (tokenId == Chapter3Rules.TokenPonyBaggage) return "CH3_BTN_SECURE_BAGGAGE";
            if (tokenId == Chapter3Rules.TokenShelterCamp) return "CH3_BTN_REST_SHELTER";
            if (tokenId == Chapter3Rules.TokenExtraPassScouts ||
                tokenId == Chapter3Rules.TokenExtraCastleUruks ||
                tokenId == Chapter3Rules.TokenExtraGarrisonWargs ||
                tokenId == Chapter3Rules.TokenExtraTowerTaskmaster ||
                tokenId == Chapter3Rules.TokenExtraLakeTroll)
                return "CH3_BTN_CONFRONT";
            return "UI_SEARCH";
        }

        private static void ApplyThreatDelta(int delta)
        {
            int max = Chapter3Rules.GetThreatLimit(GetPlayerCount());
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
                : Chapter3Rules.MinPlayers;
            return Chapter3Rules.ClampPlayerCount(raw);
        }
    }
}
