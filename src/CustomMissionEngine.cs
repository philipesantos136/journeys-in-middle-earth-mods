using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FFG.Common;
using FFG.JIME;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Infraestrutura compartilhada para missoes customizadas (Caps. 1-5+):
    /// invalidacao segura de bounds, enquadramento de camera sem disputa com spring,
    /// revelacao animada de tiles/tokens/terrenos/escuridao (sem popup redundante de
    /// fichas de exploracao), dialogos padronizados e sincronizacao de ActiveEncounters
    /// em mapas hibridos.
    /// </summary>
    internal static class CustomMissionEngine
    {
        private static readonly FieldInfo TileBoundsDirtyField = typeof(Tile).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SectionBoundsDirtyField = typeof(Section).GetField("_boundsDirty", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly Dictionary<string, Func<IEnumerator>> CustomThreatHandlers = new Dictionary<string, Func<IEnumerator>>(StringComparer.Ordinal);

        private struct PlacementTouchMetrics
        {
            public bool Valid;
            public int TotalTouchingEdges;
            public int WalkableTouchingEdges;
            public int DistinctTouchedSections;
            public bool TouchesStartWalkable;
            public bool TouchesTargetBranch;
        }

        private static PlacementTouchMetrics EvaluatePlacementTouches(
            Section candidate,
            Map map,
            Dictionary<int, int> sectionBranch,
            int targetBranch)
        {
            PlacementTouchMetrics metrics = default(PlacementTouchMetrics);
            EdgeData[] localOutsideEdges = candidate != null ? candidate.LocalOutsideEdges : null;
            if (localOutsideEdges == null)
            {
                metrics.Valid = true;
                return metrics;
            }

            List<int> touchedSections = new List<int>(4);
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
                    metrics.Valid = false;
                    return metrics;
                }

                metrics.TotalTouchingEdges++;
                if (hexB.Tile.Section != null)
                {
                    int nbSecId = hexB.Tile.Section.Id;
                    if (!touchedSections.Contains(nbSecId))
                    {
                        touchedSections.Add(nbSecId);
                    }
                    if (Edge.IsConnection(edgeA, edgeB))
                    {
                        metrics.WalkableTouchingEdges++;
                        if (nbSecId == 0)
                        {
                            metrics.TouchesStartWalkable = true;
                        }
                        if (sectionBranch != null && targetBranch >= 0)
                        {
                            int br;
                            if (sectionBranch.TryGetValue(nbSecId, out br) && br == targetBranch)
                            {
                                metrics.TouchesTargetBranch = true;
                            }
                        }
                    }
                }
                else if (Edge.IsConnection(edgeA, edgeB))
                {
                    metrics.WalkableTouchingEdges++;
                }
            }

            metrics.DistinctTouchedSections = touchedSections.Count;
            metrics.Valid = true;
            return metrics;
        }

        private static void ComputeMapHexExtent(Map map, out Vector2 minXY, out Vector2 maxXY, out Vector3 centroid)
        {
            minXY = new Vector2(float.MaxValue, float.MaxValue);
            maxXY = new Vector2(float.MinValue, float.MinValue);
            Vector3 sum = Vector3.zero;
            int count = 0;

            if (map != null && map.Sections != null)
            {
                for (int s = 0; s < map.SectionCount; s++)
                {
                    Section sec = map.Sections[s];
                    if (sec == null || sec.Tiles == null) continue;
                    for (int t = 0; t < sec.TileCount; t++)
                    {
                        Tile tile = sec.Tiles[t];
                        if (tile == null || tile.Hexes == null) continue;
                        for (int h = 0; h < tile.Hexes.Length; h++)
                        {
                            if (tile.Hexes[h] == null) continue;
                            Vector3 p = tile.Hexes[h].transform.position;
                            if (p.x < minXY.x) minXY.x = p.x;
                            if (p.y < minXY.y) minXY.y = p.y;
                            if (p.x > maxXY.x) maxXY.x = p.x;
                            if (p.y > maxXY.y) maxXY.y = p.y;
                            sum += p;
                            count++;
                        }
                    }
                }
            }

            if (count == 0)
            {
                minXY = Vector2.zero;
                maxXY = Vector2.zero;
                centroid = Vector3.zero;
                return;
            }
            centroid = sum / count;
        }

        private static void ComputeProjectedSpanAndArea(
            Vector2 baseMin,
            Vector2 baseMax,
            Tile candidateTile,
            out float maxSpan,
            out float area)
        {
            float minX = baseMin.x;
            float minY = baseMin.y;
            float maxX = baseMax.x;
            float maxY = baseMax.y;
            if (candidateTile != null && candidateTile.Hexes != null)
            {
                for (int h = 0; h < candidateTile.Hexes.Length; h++)
                {
                    if (candidateTile.Hexes[h] == null) continue;
                    Vector3 p = candidateTile.Hexes[h].transform.position;
                    if (p.x < minX) minX = p.x;
                    if (p.y < minY) minY = p.y;
                    if (p.x > maxX) maxX = p.x;
                    if (p.y > maxY) maxY = p.y;
                }
            }
            float w = Mathf.Max(0f, maxX - minX);
            float hSpan = Mathf.Max(0f, maxY - minY);
            maxSpan = Mathf.Max(w, hSpan);
            area = w * hSpan;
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

        public static bool TryAttachCompactRootToStart(
            Tile candidate,
            TileBucket bucket,
            Map map,
            int placedCount,
            HashSet<int> usedTileHashes,
            List<Vector3> existingRootCenters,
            System.Random rng,
            out Vector3 placedCenter,
            Action<Section> onAttached = null)
        {
            placedCenter = Vector3.zero;
            if (candidate == null || candidate.Model == null || map == null || map.SectionCount == 0)
            {
                return false;
            }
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
                        if (OverlapsAnySection(section, map)) continue;

                        PlacementTouchMetrics metrics = EvaluatePlacementTouches(section, map, null, -1);
                        if (!metrics.Valid) continue;

                        Vector3 center = ComputeLiveTileCenter(tile);
                        float minDist = 0f;
                        if (existingRootCenters != null && existingRootCenters.Count > 0)
                        {
                            minDist = float.MaxValue;
                            for (int r = 0; r < existingRootCenters.Count; r++)
                            {
                                float d = Vector3.Distance(center, existingRootCenters[r]);
                                if (d < minDist) minDist = d;
                            }
                            if (minDist == float.MaxValue) minDist = 0f;
                        }

                        float score = MapTopologyRules.ScoreCompactRootPlacement(
                            metrics.TotalTouchingEdges,
                            metrics.WalkableTouchingEdges,
                            minDist,
                            (float)rng.NextDouble() * 0.25f);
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
                if (onAttached != null) onAttached(section);
                return true;
            }

            section.Remove(tile);
            tile.Reset();
            bucket.ResetTransform(tile);
            bucket.Return(hashId);
            UnityEngine.Object.Destroy(sectionGo);
            return false;
        }

        public static bool TryAttachCompactClusterTile(
            Tile candidate,
            TileBucket bucket,
            Map map,
            int placedCount,
            HashSet<int> usedTileHashes,
            List<Section> targets,
            Dictionary<int, int> sectionBranch,
            int targetBranch,
            bool isClimax,
            Vector3 startCenter,
            float idealClimaxDist,
            System.Random rng,
            Action<Section> onAttached = null)
        {
            if (candidate == null || candidate.Model == null || map == null || targets == null || targets.Count == 0)
            {
                return false;
            }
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

            Vector2 baseMin;
            Vector2 baseMax;
            Vector3 centroid;
            ComputeMapHexExtent(map, out baseMin, out baseMax, out centroid);

            bool hasBestClean = false;
            float bestCleanScore = float.NegativeInfinity;
            Section bestCleanTarget = null;
            EdgeData bestCleanTargetEd = default(EdgeData);
            EdgeData bestCleanLocalEd = default(EdgeData);

            bool hasBestFallback = false;
            float bestFallbackScore = float.NegativeInfinity;
            Section bestFallbackTarget = null;
            EdgeData bestFallbackTargetEd = default(EdgeData);
            EdgeData bestFallbackLocalEd = default(EdgeData);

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
                            if (OverlapsAnySection(section, map)) continue;

                            PlacementTouchMetrics metrics = EvaluatePlacementTouches(section, map, sectionBranch, targetBranch);
                            if (!metrics.Valid) continue;

                            Vector3 center = ComputeLiveTileCenter(tile);
                            float projectedMaxSpan;
                            float projectedArea;
                            ComputeProjectedSpanAndArea(baseMin, baseMax, tile, out projectedMaxSpan, out projectedArea);

                            float jitter = (float)rng.NextDouble() * 0.35f;
                            float score = isClimax
                                ? MapTopologyRules.ScoreCompactClimaxPlacement(
                                    metrics.TotalTouchingEdges,
                                    metrics.WalkableTouchingEdges,
                                    metrics.DistinctTouchedSections,
                                    projectedMaxSpan,
                                    Vector3.Distance(center, startCenter),
                                    idealClimaxDist,
                                    metrics.TouchesTargetBranch,
                                    metrics.TouchesStartWalkable,
                                    jitter)
                                : MapTopologyRules.ScoreCompactClusterPlacement(
                                    metrics.TotalTouchingEdges,
                                    metrics.WalkableTouchingEdges,
                                    metrics.DistinctTouchedSections,
                                    projectedMaxSpan,
                                    projectedArea,
                                    Vector3.Distance(center, centroid),
                                    metrics.TouchesTargetBranch,
                                    metrics.TouchesStartWalkable,
                                    jitter);

                            if (!metrics.TouchesStartWalkable)
                            {
                                if (score > bestCleanScore)
                                {
                                    bestCleanScore = score;
                                    bestCleanTarget = target;
                                    bestCleanTargetEd = targetEd;
                                    bestCleanLocalEd = localEd;
                                    hasBestClean = true;
                                }
                            }
                            else if (score > bestFallbackScore)
                            {
                                bestFallbackScore = score;
                                bestFallbackTarget = target;
                                bestFallbackTargetEd = targetEd;
                                bestFallbackLocalEd = localEd;
                                hasBestFallback = true;
                            }
                        }
                    }
                }
            }

            Section winTarget = hasBestClean ? bestCleanTarget : (hasBestFallback ? bestFallbackTarget : null);
            EdgeData winTargetEd = hasBestClean ? bestCleanTargetEd : bestFallbackTargetEd;
            EdgeData winLocalEd = hasBestClean ? bestCleanLocalEd : bestFallbackLocalEd;

            if (winTarget != null)
            {
                HexCoordinates tHex = winTarget.GetHex(winTargetEd.TileId, winTargetEd.Coords, false);
                HexCoordinates lHex = section.GetHex(winLocalEd.TileId, winLocalEd.Coords, false);
                ResetSectionForSnap(section, tile);
                section.SnapTo(lHex, winLocalEd.DirectionIndex, tHex, winTargetEd.DirectionIndex);
                MarkSectionBoundsDirty(section);
                DisablePlayMakerFsm(tile.ExploreNode);
                map.Add(section);
                usedTileHashes.Add(hashId);
                if (otherHashId != 0) usedTileHashes.Add(otherHashId);
                if (onAttached != null) onAttached(section);
                return true;
            }

            section.Remove(tile);
            tile.Reset();
            bucket.ResetTransform(tile);
            bucket.Return(hashId);
            UnityEngine.Object.Destroy(sectionGo);
            return false;
        }

        public static Vector3 ComputeNonOverlappingPosition(
            Tile tile,
            int preferredSpaceIndex,
            bool isLargeTerrain,
            out TileSpace chosenSpace)
        {
            chosenSpace = null;
            if (tile == null || tile.Spaces == null || tile.Spaces.Length == 0)
            {
                return tile != null ? tile.transform.position : Vector3.zero;
            }

            List<Vector2> existingPos = new List<Vector2>(8);
            List<bool> existingIsTerrain = new List<bool>(8);
            Dictionary<TileSpace, int> spaceNodeCounts = new Dictionary<TileSpace, int>();
            Dictionary<TileSpace, bool> spaceHasTerrain = new Dictionary<TileSpace, bool>();

            GameNode[] allNodes = UnityEngine.Object.FindObjectsOfType<GameNode>(true);
            if (allNodes != null)
            {
                for (int i = 0; i < allNodes.Length; i++)
                {
                    GameNode n = allNodes[i];
                    if (n == null || n == tile.ExploreNode || n.Space == null || n.Space.Tile != tile)
                    {
                        continue;
                    }
                    Vector3 np = n.transform.position;
                    existingPos.Add(new Vector2(np.x, np.y));
                    bool isTerr = (n.NodeType == GameNodeTypes.Terrain);
                    existingIsTerrain.Add(isTerr);
                    int cnt;
                    spaceNodeCounts.TryGetValue(n.Space, out cnt);
                    spaceNodeCounts[n.Space] = cnt + 1;
                    if (isTerr)
                    {
                        spaceHasTerrain[n.Space] = true;
                    }
                }
            }

            int spaceLen = tile.Spaces.Length;
            int startIdx = Mathf.Clamp(preferredSpaceIndex, 0, spaceLen - 1);
            for (int offset = 0; offset < spaceLen; offset++)
            {
                int idx = (startIdx + offset) % spaceLen;
                TileSpace sp = tile.Spaces[idx];
                if (sp == null) continue;
                int cnt;
                spaceNodeCounts.TryGetValue(sp, out cnt);
                if (cnt == 0)
                {
                    chosenSpace = sp;
                    Vector3 cleanPos = sp.NodePosition != null ? sp.NodePosition.position : sp.GetCenterPosition();
                    cleanPos.z = -0.05f;
                    return cleanPos;
                }
            }

            // Priority 2: todos os espacos ja tem >=1 no — testa centros de hexes e offsets radiais evitando terrenos 3D grandes.
            float bestScore = float.NegativeInfinity;
            TileSpace bestSpace = tile.Spaces[startIdx];
            Vector3 bestPos = bestSpace != null
                ? (bestSpace.NodePosition != null ? bestSpace.NodePosition.position : bestSpace.GetCenterPosition())
                : tile.transform.position;

            float[] radii = new float[] { 0.95f, 1.25f };
            for (int s = 0; s < spaceLen; s++)
            {
                TileSpace sp = tile.Spaces[s];
                if (sp == null) continue;
                int spCount;
                spaceNodeCounts.TryGetValue(sp, out spCount);
                bool hasTerr;
                spaceHasTerrain.TryGetValue(sp, out hasTerr);

                List<Vector3> anchors = new List<Vector3>(4);
                if (sp.Hexes != null && sp.Hexes.Length > 0)
                {
                    for (int h = 0; h < sp.Hexes.Length; h++)
                    {
                        if (sp.Hexes[h] != null) anchors.Add(sp.Hexes[h].transform.position);
                    }
                }
                if (anchors.Count == 0)
                {
                    anchors.Add(sp.NodePosition != null ? sp.NodePosition.position : sp.GetCenterPosition());
                }

                for (int a = 0; a < anchors.Count; a++)
                {
                    Vector3 anchor = anchors[a];
                    ScoreNonOverlappingCandidate(anchor, sp, spCount, hasTerr, isLargeTerrain, true, existingPos, existingIsTerrain, ref bestScore, ref bestSpace, ref bestPos);
                    for (int r = 0; r < radii.Length; r++)
                    {
                        float rad = radii[r];
                        for (int k = 0; k < 6; k++)
                        {
                            float angle = k * (Mathf.PI / 3f);
                            Vector3 offsetPos = anchor + new Vector3(Mathf.Cos(angle) * rad, Mathf.Sin(angle) * rad, 0f);
                            ScoreNonOverlappingCandidate(offsetPos, sp, spCount, hasTerr, isLargeTerrain, false, existingPos, existingIsTerrain, ref bestScore, ref bestSpace, ref bestPos);
                        }
                    }
                }
            }

            chosenSpace = bestSpace;
            bestPos.z = -0.05f;
            return bestPos;
        }

        private static void ScoreNonOverlappingCandidate(
            Vector3 candidate,
            TileSpace sp,
            int spNodeCount,
            bool spHasTerrain,
            bool candidateIsLargeTerrain,
            bool isHexCenter,
            List<Vector2> existingPos,
            List<bool> existingIsTerrain,
            ref float bestScore,
            ref TileSpace bestSpace,
            ref Vector3 bestPos)
        {
            Vector2 c2 = new Vector2(candidate.x, candidate.y);
            float minDist = float.MaxValue;
            float penalty = 0f;

            for (int i = 0; i < existingPos.Count; i++)
            {
                float d = Vector2.Distance(c2, existingPos[i]);
                if (d < minDist) minDist = d;
                float req = (existingIsTerrain[i] || candidateIsLargeTerrain) ? 1.65f : 1.05f;
                if (d < req)
                {
                    penalty -= 20.0f * (req - d + 0.25f);
                }
            }
            if (minDist == float.MaxValue) minDist = 2.0f;

            float score = penalty
                        + Mathf.Min(minDist, 2.5f) * 2.0f
                        - spNodeCount * 1.5f
                        + (spHasTerrain ? -8.0f : 2.0f)
                        + (isHexCenter ? 1.2f : 0f);
            if (score > bestScore)
            {
                bestScore = score;
                bestSpace = sp;
                bestPos = candidate;
            }
        }

        public static TileSpace PickExploredSpawnSpace(
            Map gameMap,
            TileSpace preferredSpace,
            int preferredSectionId,
            HashSet<TileSpace> avoidSpaces = null)
        {
            if (preferredSpace != null && (avoidSpaces == null || !avoidSpaces.Contains(preferredSpace)))
            {
                return preferredSpace;
            }
            if (preferredSpace != null && preferredSpace.Tile != null && preferredSpace.Tile.Spaces != null)
            {
                for (int i = 0; i < preferredSpace.Tile.Spaces.Length; i++)
                {
                    TileSpace alt = preferredSpace.Tile.Spaces[i];
                    if (alt != null && (avoidSpaces == null || !avoidSpaces.Contains(alt)))
                    {
                        return alt;
                    }
                }
            }
            if (gameMap != null && gameMap.Sections != null)
            {
                if (preferredSectionId >= 0)
                {
                    Section prefSec = gameMap.GetSection(preferredSectionId);
                    if (prefSec != null && prefSec.TileCount > 0 && prefSec.Tiles[0] != null &&
                        prefSec.Tiles[0].IsVisible && prefSec.Tiles[0].IsExplored && prefSec.Tiles[0].Spaces != null)
                    {
                        for (int i = 0; i < prefSec.Tiles[0].Spaces.Length; i++)
                        {
                            TileSpace sp = prefSec.Tiles[0].Spaces[i];
                            if (sp != null && (avoidSpaces == null || !avoidSpaces.Contains(sp)))
                            {
                                return sp;
                            }
                        }
                    }
                }

                List<TileSpace> nonStartExplored = new List<TileSpace>(16);
                List<TileSpace> anyExplored = new List<TileSpace>(16);
                for (int s = 0; s < gameMap.SectionCount; s++)
                {
                    Section sec = gameMap.Sections[s];
                    if (sec == null || sec.Tiles == null) continue;
                    for (int t = 0; t < sec.TileCount; t++)
                    {
                        Tile tile = sec.Tiles[t];
                        if (tile == null || !tile.IsVisible || !tile.IsExplored || tile.Spaces == null) continue;
                        for (int i = 0; i < tile.Spaces.Length; i++)
                        {
                            TileSpace sp = tile.Spaces[i];
                            if (sp == null) continue;
                            anyExplored.Add(sp);
                            if (sec.Id != 0)
                            {
                                nonStartExplored.Add(sp);
                            }
                        }
                    }
                }

                List<TileSpace> pool = nonStartExplored.Count > 0 ? nonStartExplored : anyExplored;
                for (int i = 0; i < pool.Count; i++)
                {
                    if (avoidSpaces == null || !avoidSpaces.Contains(pool[i]))
                    {
                        return pool[i];
                    }
                }
                if (pool.Count > 0)
                {
                    return pool[0];
                }
                if (gameMap.SectionCount > 0 && gameMap.Sections[0].TileCount > 0 &&
                    gameMap.Sections[0].Tiles[0].Spaces != null && gameMap.Sections[0].Tiles[0].Spaces.Length > 0)
                {
                    return gameMap.Sections[0].Tiles[0].Spaces[0];
                }
            }
            return preferredSpace;
        }

        public static IEnumerator CoroutineAnnounceAndPlaceEnemyGroup(EnemyGroup grp, TileSpace spawnSpace)
        {
            if (grp == null)
            {
                yield break;
            }
            Vector3 pos = spawnSpace != null ? spawnSpace.GetCenterPosition() : Vector3.zero;
            grp.SpaceStart = spawnSpace;
            grp.AddToTracker(playSound: true);

            GameViewHighlight hl = null;
            if (spawnSpace != null)
            {
                FocusCameraSmooth(pos, 0.5f, 0.5f);
                yield return new WaitForSeconds(0.5f);
                hl = SpawnHighlight(pos, spawnSpace.transform.rotation);
                if (hl != null)
                {
                    if (hl.Circle != null) hl.Circle.SetActive(true);
                    if (hl.VFX != null) hl.VFX.SetActive(true);
                }
            }

            IA_LocalizationPacket msg = new IA_LocalizationPacket("UI_SPAWN_GROUP_FORMAT", LocalizationFilterType.EnemyGroup);
            IA_LocalizationPacket.PacketInsert insCount = msg.GetInsert(0);
            insCount.Filter = LocalizationFilterType.RawText;
            insCount.RawText = FFGTools.GetNumeralString(grp.UnitStartCount);
            IA_LocalizationPacket.PacketInsert insGroup = msg.GetInsert(1);
            insGroup.Filter = LocalizationFilterType.EnemyGroup;
            insGroup.EnemyGroup = grp;
            insGroup.IsEnemyPlural = grp.UnitStartCount > 1;
            msg.ResolveArguments();

            int spriteId = grp.UniqueTokenId >= 0 ? grp.UniqueTokenId + 1 : -1;
            PopupOptions options = spawnSpace != null
                ? new PopupOptions(true, PopupOptions.PopupCenterOn.Top, pos, spriteId)
                : new PopupOptions(false, PopupOptions.PopupCenterOn.Top, Vector3.zero, spriteId);

            MessagePopup dialog = SingletonBehaviour<UI_Game>.Instance.MessageDialog;
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }
            dialog.ShowNormalMessage(msg, options, fullscreenButtonEnabled: true, delegate { dialog.Close(); });
            while (dialog.IsShowingMessage)
            {
                yield return null;
            }

            ReturnHighlight(hl);
        }

        public static void ClearCustomThreatEvents(Adventure adv)
        {
            CustomThreatHandlers.Clear();
            if (adv == null || adv.ActiveThreatEvents == null)
            {
                return;
            }
            for (int i = adv.ActiveThreatEvents.Count - 1; i >= 0; i--)
            {
                ThreatEvent te = adv.ActiveThreatEvents[i];
                if (te != null && te.gameObject != null && te.gameObject.name.StartsWith("JimeMods_ThreatEvent_"))
                {
                    UnityEngine.Object.Destroy(te.gameObject);
                }
            }
            adv.ActiveThreatEvents.Clear();
        }

        public static void RegisterCustomThreatEvent(Adventure adv, int threshold, string infoKey, Func<IEnumerator> handler)
        {
            if (adv == null || string.IsNullOrEmpty(infoKey) || handler == null)
            {
                return;
            }
            if (adv.ActiveThreatEvents == null)
            {
                adv.ActiveThreatEvents = new List<ThreatEvent>(8);
            }
            CustomThreatHandlers[infoKey] = handler;
            for (int i = 0; i < adv.ActiveThreatEvents.Count; i++)
            {
                ThreatEvent existing = adv.ActiveThreatEvents[i];
                if (existing != null && existing.InfoKey == infoKey)
                {
                    existing.Threshold = threshold;
                    return;
                }
            }

            GameObject go = new GameObject("JimeMods_ThreatEvent_" + infoKey);
            go.transform.SetParent(adv.transform, false);
            ThreatEvent te = go.AddComponent<ThreatEvent>();
            te.Threshold = threshold;
            te.InfoKey = infoKey;
            if (te.FSM != null)
            {
                te.FSM.enabled = false;
            }
            adv.ActiveThreatEvents.Add(te);
        }

        public static void UnregisterCustomThreatEvent(Adventure adv, string infoKey)
        {
            if (string.IsNullOrEmpty(infoKey))
            {
                return;
            }
            CustomThreatHandlers.Remove(infoKey);
            if (adv == null || adv.ActiveThreatEvents == null)
            {
                return;
            }
            for (int i = adv.ActiveThreatEvents.Count - 1; i >= 0; i--)
            {
                ThreatEvent te = adv.ActiveThreatEvents[i];
                if (te != null && te.InfoKey == infoKey)
                {
                    adv.ActiveThreatEvents.RemoveAt(i);
                    UnityEngine.Object.Destroy(te.gameObject);
                }
            }
        }

        public static bool TryDispatchCustomThreatEvent(PlayMakerFSM threatEventFsm, out IEnumerator routine)
        {
            routine = null;
            ThreatEvent te = threatEventFsm != null ? threatEventFsm.GetComponent<ThreatEvent>() : null;
            if (te == null || string.IsNullOrEmpty(te.InfoKey))
            {
                return false;
            }
            Func<IEnumerator> handler;
            if (CustomThreatHandlers.TryGetValue(te.InfoKey, out handler) && handler != null)
            {
                routine = handler();
                return true;
            }
            return false;
        }

        public static void MarkTileBoundsDirty(Tile tile)
        {
            if (tile != null && TileBoundsDirtyField != null)
            {
                TileBoundsDirtyField.SetValue(tile, true);
            }
        }

        public static void MarkSectionBoundsDirty(Section section)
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

        public static Vector3 ComputeLiveTileCenter(Tile tile)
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

        public static void RefreshAllMapBounds(Map map)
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

        public static void ResetSectionForSnap(Section section, Tile tile)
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

        public static void UpdateVisibleMapBounds(Map map, Func<int, bool> isSectionRevealed)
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
                if (isSectionRevealed != null && !isSectionRevealed(sec.Id)) continue;
                for (int t = 0; t < sec.TileCount; t++)
                {
                    if (sec.Tiles[t] != null)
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

        public static void FocusCameraSmooth(Vector3 worldPos, float duration = 0.55f, float zoom = 0.45f)
        {
            CameraController cam = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.CurrentCamera
                : null;
            if (cam == null)
            {
                return;
            }
            cam.SetSpringEnable(false);
            cam.MoveCameraTo(worldPos, duration, zoom);
        }

        public static void SnapCameraSafe(Vector3 worldPos, float zoom)
        {
            CameraController cam = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.CurrentCamera
                : null;
            if (cam == null)
            {
                return;
            }
            cam.SetSpringEnable(false);
            cam.SnapCameraTo(worldPos, zoom);
        }

        public static IEnumerator CoroutineRevealSingleTile(
            Tile tile,
            bool leaveSepiaAndShowExplore,
            string dynamicPlaceKey,
            Func<int, bool> isSectionRevealed)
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
            Map gameMap = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.GameMap
                : null;
            UpdateVisibleMapBounds(gameMap, isSectionRevealed);

            UITileCallout tileCallout = SingletonBehaviour<UI_Game>.Instance != null
                ? SingletonBehaviour<UI_Game>.Instance.TileCallout
                : null;
            tile.SetSepiaTone(false, false);
            if (tile.SharedMaterial != null)
            {
                tile.SharedMaterial.SetFloat("_Alpha", 1f);
            }

            FocusCameraSmooth(tile.Bounds.center, 0.55f, 0.45f);
            yield return new WaitForSeconds(0.55f);

            if (SingletonBehaviour<MapTileManager>.IsInitialized)
            {
                SingletonBehaviour<MapTileManager>.Instance.PerformCloudReveal(tile);
            }
            if (SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayRevealTile();
            }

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

            yield return new WaitForSeconds(0.4f);
            tile.SetHighlight(true);

            string tileName = (tile.Model != null && !string.IsNullOrEmpty(tile.Model.Id)) ? tile.Model.Id : tile.name;
            string placeMsg = string.Format(Localization.Get("UI_SECTION_REVEAL_PLACE_TILE_FORMATTED", true, 0uL), tileName);
            yield return CoroutineShowRawDialogue(dynamicPlaceKey, placeMsg);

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

        public static IEnumerator CoroutineRevealUnexploredSections(
            int[] sectionIds,
            Action<int> markRevealed,
            Func<int, bool> isSectionRevealed,
            string dynamicPlaceKey)
        {
            Map gameMap = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.GameMap
                : null;
            if (gameMap == null || sectionIds == null || sectionIds.Length == 0)
            {
                yield break;
            }

            for (int i = 0; i < sectionIds.Length; i++)
            {
                Section sec = gameMap.GetSection(sectionIds[i]);
                if (sec == null || sec.Tiles == null || sec.TileCount == 0)
                {
                    continue;
                }
                Tile tile = sec.Tiles[0];
                if (markRevealed != null)
                {
                    markRevealed(sec.Id);
                }
                sec.gameObject.SetActive(true);
                yield return CoroutineRevealSingleTile(tile, leaveSepiaAndShowExplore: true, dynamicPlaceKey, isSectionRevealed);
            }

            UpdateVisibleMapBounds(gameMap, isSectionRevealed);
        }

        public static GameViewHighlight SpawnHighlight(Vector3 pos, Quaternion rot)
        {
            if (SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                return SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Spawn<GameViewHighlight>(pos.x, pos.y, -0.01f, rot);
            }
            return null;
        }

        public static void ReturnHighlight(GameViewHighlight hl)
        {
            if (hl != null && SingletonBehaviour<GameViewHighlightManager>.IsInitialized &&
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights != null)
            {
                SingletonBehaviour<GameViewHighlightManager>.Instance.PoolLocationHighlights.Return(hl.gameObject);
            }
        }

        public static void EnsureFallingNodeSettled(GameNode node)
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

        public static void ApplyTerrainVisualMode(GameNode node, bool playPoof = false)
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
            if (playPoof && isFull3D && SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayBoardElementPoof();
            }
        }

        public static IEnumerator CoroutineRevealAnimatedNode(
            GameNode node,
            string dynamicKey,
            string formattedMessage,
            float cameraZoom = 0.55f)
        {
            if (node == null)
            {
                yield break;
            }
            FocusCameraSmooth(node.transform.position, 0.5f, cameraZoom);
            yield return new WaitForSeconds(0.5f);

            GameViewHighlight hl = SpawnHighlight(node.transform.position, node.transform.rotation);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            if (!string.IsNullOrEmpty(formattedMessage))
            {
                yield return CoroutineShowRawDialogue(dynamicKey, formattedMessage);
            }
            ReturnHighlight(hl);
        }

        public static IEnumerator CoroutineRevealTerrainBatch(
            GameNode[] terrainNodes,
            Func<int, bool, string> getTerrainNameKey,
            string dynamicKey)
        {
            if (terrainNodes == null || terrainNodes.Length == 0)
            {
                yield break;
            }
            List<GameNode> valid = new List<GameNode>(terrainNodes.Length);
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < terrainNodes.Length; i++)
            {
                if (terrainNodes[i] != null)
                {
                    valid.Add(terrainNodes[i]);
                    sum += terrainNodes[i].transform.position;
                }
            }
            if (valid.Count == 0)
            {
                yield break;
            }

            Vector3 avgPos = sum / valid.Count;
            FocusCameraSmooth(avgPos, 0.5f, valid.Count > 1 ? 0.35f : 0.55f);
            yield return new WaitForSeconds(0.5f);

            List<GameViewHighlight> highlights = new List<GameViewHighlight>(valid.Count);
            bool anyAnimated = false;
            for (int i = 0; i < valid.Count; i++)
            {
                GameNode node = valid[i];
                highlights.Add(SpawnHighlight(node.transform.position, node.transform.rotation));
                node.gameObject.SetActive(true);
                bool canAnimate = node.gameObject.activeInHierarchy;
                node.Reveal(canAnimate, 0f);
                if (canAnimate)
                {
                    anyAnimated = true;
                }
                if (valid.Count > 1 && i < valid.Count - 1)
                {
                    yield return new WaitForSeconds(0.1f);
                }
            }
            if (anyAnimated)
            {
                yield return new WaitForSeconds(0.65f);
            }
            for (int i = 0; i < valid.Count; i++)
            {
                EnsureFallingNodeSettled(valid[i]);
            }

            List<string> order = new List<string>(valid.Count);
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> sampleIds = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < valid.Count; i++)
            {
                int tid = valid[i].UniqueTokenId;
                string key = getTerrainNameKey != null ? getTerrainNameKey(tid, false) : string.Empty;
                if (string.IsNullOrEmpty(key)) continue;
                if (!counts.ContainsKey(key))
                {
                    order.Add(key);
                    counts[key] = 0;
                    sampleIds[key] = tid;
                }
                counts[key]++;
            }

            List<string> lines = new List<string>(order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                string singularKey = order[i];
                int c = counts[singularKey];
                string displayKey = getTerrainNameKey(sampleIds[singularKey], c > 1);
                lines.Add("\t" + c + " " + Localization.Get(displayKey, true, 0uL));
            }
            string terrainMsg = string.Format(
                Localization.Get("UI_TERRAIN_NODES_REVEAL_FORMATTED", true, 0uL),
                string.Join("\n", lines.ToArray()));
            yield return CoroutineShowRawDialogue(dynamicKey, terrainMsg);

            for (int i = 0; i < valid.Count; i++)
            {
                ApplyTerrainVisualMode(valid[i], playPoof: false);
            }
            if (!FFGPlayerPrefs.GetBool("PREF_BB_CLASSIC") && SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayBoardElementPoof();
            }
            for (int i = 0; i < highlights.Count; i++)
            {
                ReturnHighlight(highlights[i]);
            }
        }

        public static IEnumerator CoroutineRevealEncounterBatch(
            GameNode[] encounterNodes,
            Vector3 focusCenter,
            float cameraZoom,
            string summaryLocKey)
        {
            if (encounterNodes == null || encounterNodes.Length == 0)
            {
                yield break;
            }
            List<GameNode> valid = new List<GameNode>(encounterNodes.Length);
            for (int i = 0; i < encounterNodes.Length; i++)
            {
                if (encounterNodes[i] != null)
                {
                    valid.Add(encounterNodes[i]);
                }
            }
            if (valid.Count == 0)
            {
                yield break;
            }

            FocusCameraSmooth(focusCenter, 0.5f, cameraZoom);
            yield return new WaitForSeconds(0.5f);

            List<GameViewHighlight> highlights = new List<GameViewHighlight>(valid.Count);
            bool anyAnimated = false;
            for (int i = 0; i < valid.Count; i++)
            {
                GameNode node = valid[i];
                highlights.Add(SpawnHighlight(node.transform.position, node.transform.rotation));
                node.gameObject.SetActive(true);
                bool canAnimate = node.gameObject.activeInHierarchy;
                node.Reveal(canAnimate, 0f);
                if (canAnimate)
                {
                    anyAnimated = true;
                }
                if (valid.Count > 1 && i < valid.Count - 1)
                {
                    yield return new WaitForSeconds(0.1f);
                }
            }
            if (anyAnimated)
            {
                yield return new WaitForSeconds(0.65f);
            }
            for (int i = 0; i < valid.Count; i++)
            {
                EnsureFallingNodeSettled(valid[i]);
            }

            if (!string.IsNullOrEmpty(summaryLocKey))
            {
                yield return CoroutineShowDialogue(summaryLocKey);
            }
            for (int i = 0; i < highlights.Count; i++)
            {
                ReturnHighlight(highlights[i]);
            }
        }

        public static IEnumerator CoroutineRevealDarknessNode(GameNode node, string placeMessageKey)
        {
            if (node == null)
            {
                yield break;
            }
            FocusCameraSmooth(node.transform.position, 0.5f, 0.55f);
            yield return new WaitForSeconds(0.5f);

            GameViewHighlight hl = SpawnHighlight(node.transform.position, node.transform.rotation);
            node.gameObject.SetActive(true);
            bool canAnimate = node.gameObject.activeInHierarchy;
            node.Reveal(canAnimate, 0f);
            if (canAnimate)
            {
                yield return new WaitForSeconds(0.65f);
            }
            EnsureFallingNodeSettled(node);

            if (!string.IsNullOrEmpty(placeMessageKey))
            {
                yield return CoroutineShowDialogue(placeMessageKey);
            }
            ReturnHighlight(hl);
        }

        public static IEnumerator CoroutineShowDialogue(string locKey)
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

        public static IEnumerator CoroutineShowRawDialogue(string dynKey, string rawText)
        {
            Localization.ReplaceKey(dynKey, rawText);
            yield return CoroutineShowDialogue(dynKey);
        }

        public static IEnumerator CoroutineAskPassFailRaw(string dynKey, string rawText, Action<bool> onResult)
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

        public static string GetLocalizedHeroName(int heroIndex)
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

        public static void SyncActiveEncountersForNodeVisibility(GameNode node, bool isActiveInCurrentView)
        {
            if (node == null)
            {
                return;
            }
            if (node.NodeType != GameNodeTypes.Encounter && node.NodeType != GameNodeTypes.Threat)
            {
                return;
            }
            Adventure adv = SingletonBehaviour<GameController>.Instance != null
                ? SingletonBehaviour<GameController>.Instance.CurrentAdventure
                : null;
            if (adv == null || adv.ActiveEncounters == null)
            {
                return;
            }
            if (isActiveInCurrentView)
            {
                if (!adv.ActiveEncounters.Contains(node))
                {
                    adv.ActiveEncounters.Add(node);
                }
            }
            else
            {
                adv.ActiveEncounters.Remove(node);
            }
        }
    }
}
