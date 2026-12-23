// Regras puras de topologia multi-frente e pistas visuais dinamicas (Cap. 1 e Cap. 2).
// Compativel com Add-Type do Windows PowerShell (C# 5) e netstandard2.1 em src/JimeMods.csproj:
// sem dependencia de UnityEngine, sem using no topo e sem sintaxe C# 6+.
namespace JimeMods
{
    public static class MapTopologyRules
    {
        public const int EdgeStandard = 0;
        public const int EdgeProhibited = 100;
        public const int EdgeWater = 200;
        public const int EdgeShoreLeft = 300;
        public const int EdgeShoreRight = 400;
        public const int EdgeStream = 500;
        public const int EdgeRoad = 550;
        public const int EdgePassage = 600;
        public const int EdgeBlocked = 700;

        public static bool CanEdgeTraitsMatchVisually(int traitA, bool isPassageOpenA, int traitB, bool isPassageOpenB)
        {
            if (traitA == EdgeProhibited || traitB == EdgeProhibited ||
                traitA == EdgeWater || traitB == EdgeWater)
            {
                return false;
            }
            if (traitA == EdgeBlocked || traitB == EdgeBlocked)
            {
                return traitA == EdgeBlocked && traitB == EdgeBlocked;
            }
            if (traitA == EdgePassage || traitB == EdgePassage)
            {
                return traitA == EdgePassage && traitB == EdgePassage && isPassageOpenA && isPassageOpenB;
            }
            if (traitA == EdgeShoreLeft)
            {
                return traitB == EdgeShoreRight;
            }
            if (traitA == EdgeShoreRight)
            {
                return traitB == EdgeShoreLeft;
            }
            return traitA == traitB;
        }

        public static bool IsWalkableVisualConnection(int traitA, bool isPassageOpenA, int traitB, bool isPassageOpenB)
        {
            return CanEdgeTraitsMatchVisually(traitA, isPassageOpenA, traitB, isPassageOpenB) &&
                   traitA != EdgeBlocked &&
                   traitB != EdgeBlocked;
        }

        public static bool IsWaterBearingEdgeTrait(int trait)
        {
            return trait == EdgeWater ||
                   trait == EdgeShoreLeft ||
                   trait == EdgeShoreRight ||
                   trait == EdgeStream;
        }

        public static bool IsVisualFeatureEdgeTrait(int trait)
        {
            return trait == EdgeShoreLeft ||
                   trait == EdgeShoreRight ||
                   trait == EdgeStream ||
                   trait == EdgeRoad ||
                   trait == EdgePassage;
        }

        public static bool IsChokepointOrDividerTileId(string tileId)
        {
            return tileId == "403B" ||
                   tileId == "207A" ||
                   tileId == "201B" ||
                   tileId == "306A" ||
                   tileId == "303A" ||
                   tileId == "205B" ||
                   tileId == "202B" ||
                   tileId == "305B" ||
                   tileId == "201A" ||
                   tileId == "311A";
        }

        public static int CalculateBranchCount(int totalTiles)
        {
            if (totalTiles < 4)
            {
                return 1;
            }
            if (totalTiles < 9)
            {
                return 2;
            }
            return 3;
        }

        public static int[] ComputeBranchTargetSizes(int totalTiles, int branchCount, int climaxReservedTiles, int climaxBranchIndex)
        {
            int nonStart = totalTiles - 1;
            if (nonStart <= 0 || branchCount <= 0)
            {
                return new int[0];
            }

            int bCount = branchCount > nonStart ? nonStart : branchCount;
            int climaxIdx = climaxBranchIndex;
            if (climaxIdx < 0) climaxIdx = 0;
            if (climaxIdx >= bCount) climaxIdx = bCount - 1;

            int reserved = climaxReservedTiles;
            if (reserved < 0) reserved = 0;
            if (reserved > nonStart) reserved = nonStart;

            int[] targets = new int[bCount];
            int baseSize = nonStart / bCount;
            int rem = nonStart % bCount;
            for (int b = 0; b < bCount; b++)
            {
                targets[b] = baseSize;
            }
            for (int k = 0; k < rem; k++)
            {
                targets[(climaxIdx + k) % bCount]++;
            }

            int minClimaxSize = 1 + reserved;
            if (minClimaxSize > nonStart)
            {
                minClimaxSize = nonStart;
            }
            int minOtherFloor = nonStart >= bCount * 2 ? 2 : 1;

            while (targets[climaxIdx] < minClimaxSize)
            {
                int donor = -1;
                int donorSize = -1;
                for (int b = 0; b < bCount; b++)
                {
                    if (b == climaxIdx) continue;
                    if (targets[b] > minOtherFloor && targets[b] > donorSize)
                    {
                        donorSize = targets[b];
                        donor = b;
                    }
                }
                if (donor < 0)
                {
                    for (int b = 0; b < bCount; b++)
                    {
                        if (b == climaxIdx) continue;
                        if (targets[b] > 1 && targets[b] > donorSize)
                        {
                            donorSize = targets[b];
                            donor = b;
                        }
                    }
                }
                if (donor < 0)
                {
                    break;
                }
                targets[donor]--;
                targets[climaxIdx]++;
            }

            return targets;
        }

        public static int[] BuildBranchAssignmentPlan(int totalTiles, int branchCount, int climaxReservedTiles, int climaxBranchIndex)
        {
            int[] targets = ComputeBranchTargetSizes(totalTiles, branchCount, climaxReservedTiles, climaxBranchIndex);
            if (targets.Length == 0)
            {
                return new int[0];
            }

            int reserved = climaxReservedTiles;
            if (reserved < 0) reserved = 0;
            if (reserved > totalTiles - 1) reserved = totalTiles - 1;

            int climaxIdx = climaxBranchIndex;
            if (climaxIdx < 0) climaxIdx = 0;
            if (climaxIdx >= targets.Length) climaxIdx = targets.Length - 1;

            int regularTotal = (totalTiles - 1) - reserved;
            if (regularTotal <= 0)
            {
                return new int[0];
            }

            int[] remaining = new int[targets.Length];
            for (int b = 0; b < targets.Length; b++)
            {
                remaining[b] = targets[b] - (b == climaxIdx ? reserved : 0);
                if (remaining[b] < 0)
                {
                    remaining[b] = 0;
                }
            }

            for (int b = 0; b < targets.Length; b++)
            {
                if (remaining[b] < 1)
                {
                    int donor = -1;
                    int donorCount = 1;
                    for (int d = 0; d < targets.Length; d++)
                    {
                        if (d != b && remaining[d] > donorCount)
                        {
                            donorCount = remaining[d];
                            donor = d;
                        }
                    }
                    if (donor >= 0)
                    {
                        remaining[donor]--;
                        remaining[b]++;
                    }
                }
            }

            int[] plan = new int[regularTotal];
            int pos = 0;
            for (int b = 0; b < targets.Length && pos < regularTotal; b++)
            {
                plan[pos] = b;
                if (remaining[b] > 0)
                {
                    remaining[b]--;
                }
                pos++;
            }

            int cursor = 0;
            while (pos < regularTotal)
            {
                int best = -1;
                int bestRem = 0;
                for (int offset = 0; offset < targets.Length; offset++)
                {
                    int b = (cursor + offset) % targets.Length;
                    if (remaining[b] > bestRem)
                    {
                        bestRem = remaining[b];
                        best = b;
                    }
                }
                if (best < 0)
                {
                    best = cursor % targets.Length;
                }
                else
                {
                    remaining[best]--;
                }
                plan[pos] = best;
                pos++;
                cursor = (best + 1) % targets.Length;
            }

            return plan;
        }

        public static int FindNextLandmarkSectionOnPath(int[] bfsParentFromCurrent, int currentSectionId, int targetSectionId)
        {
            if (bfsParentFromCurrent == null || bfsParentFromCurrent.Length == 0)
            {
                return -1;
            }
            if (currentSectionId < 0 || currentSectionId >= bfsParentFromCurrent.Length)
            {
                return -1;
            }
            if (targetSectionId < 0 || targetSectionId >= bfsParentFromCurrent.Length)
            {
                return -1;
            }
            if (currentSectionId == targetSectionId)
            {
                return -1;
            }

            System.Collections.Generic.List<int> reversed = new System.Collections.Generic.List<int>(8);
            int cur = targetSectionId;
            int steps = 0;
            while (cur != currentSectionId && cur >= 0 && cur < bfsParentFromCurrent.Length && steps <= bfsParentFromCurrent.Length)
            {
                reversed.Add(cur);
                cur = bfsParentFromCurrent[cur];
                steps++;
            }
            if (cur != currentSectionId)
            {
                return -1;
            }
            reversed.Add(currentSectionId);
            reversed.Reverse();

            if (reversed.Count <= 2)
            {
                return -1;
            }
            if (reversed[1] == 0 && reversed.Count > 3)
            {
                return reversed[2];
            }
            return reversed[1];
        }

        public static string GetLandmarkPhraseForTileId(string tileId, int adventureId)
        {
            if (string.IsNullOrEmpty(tileId))
            {
                return "da trilha enevoada";
            }

            if (adventureId == 9903)
            {
                if (tileId == "200A") return "da vereda pedregosa na encosta";
                if (tileId == "202B") return "da ponte de pedra sobre as corredeiras";
                if (tileId == "209A") return "do arroio gelado na crista";
                if (tileId == "311A" || tileId == "207A") return "do pináculo cortante batido pelo vento";
                if (tileId == "402A" || tileId == "302A") return "dos paredões íngremes";
                if (tileId == "201A") return "da rocha açoitada pela tormenta";
                if (tileId == "305B") return "das pontes arruinadas sobre o abismo";
                if (tileId == "227A" || tileId == "304A") return "das estátuas partidas na cordilheira";
                if (tileId == "215A" || tileId == "306A") return "das rochas fumegantes de enxofre";
                if (tileId == "214B" || tileId == "206A") return "da fenda do abrigo seco";
                if (tileId == "213B" || tileId == "208A") return "da rachadura escura no fundo da caverna";
                if (tileId == "403A" || tileId == "103A") return "do desfiladeiro alto junto à nascente";
                if (tileId == "400B") return "das ruínas da antiga fortaleza";
                if (tileId == "226A" || tileId == "307A") return "do posto de guarnição abandonado";
                if (tileId == "103B" || tileId == "301A") return "da torre partida na neblina";
                if (tileId == "308A") return "do lago sombrio de altitude";
                return "da trilha enevoada";
            }

            if (adventureId == 9902)
            {
                if (tileId == "403B" || tileId == "207A") return "da ponte de madeira sobre o rio";
                if (tileId == "314A" || tileId == "210A" || tileId == "101A") return "do lamaçal fundo";
                if (tileId == "307A") return "do acampamento entre pedras";
                if (tileId == "306A") return "da colina de vigia";
                if (tileId == "201B") return "das ruínas antigas";
                if (tileId == "309A" || tileId == "302A") return "da mata fechada de espinheiros";
                if (tileId == "401A" || tileId == "305A") return "das margens sombrias";
                if (tileId == "209B") return "da cabana isolada";
                if (tileId == "311B" || tileId == "304A") return "da clareira diante da caverna";
                if (tileId == "212B" || tileId == "206A") return "da toca rochosa";
                if (tileId == "318A" || tileId == "400A") return "da dolina envolta em névoa";
                if (tileId == "211A" || tileId == "208A") return "dos troncos largos na mata";
                if (tileId == "402A" || tileId == "200A") return "dos cumes rochosos";
                if (tileId == "404A" || tileId == "308A") return "da campina de flores silvestres";
                if (tileId == "320A" || tileId == "301A") return "do antigo campo de batalha";
                return "da trilha enevoada";
            }

            if (adventureId == 9901)
            {
                if (tileId == "300B") return "da praça da vila";
                if (tileId == "202A") return "do chalé com horta";
                if (tileId == "207A") return "da pequena ponte sobre o riacho";
                if (tileId == "303A") return "da escadaria entre árvores frutíferas";
                if (tileId == "205B") return "da doca e do celeiro";
                if (tileId == "304B") return "do campo de flores à beira-rio";
                if (tileId == "209B") return "da cabana de chaminé";
                if (tileId == "400A") return "do córrego na encosta";
                if (tileId == "204A") return "dos lagos calmos";
                if (tileId == "102A") return "da clareira de piquenique";
                if (tileId == "103A") return "do córrego raso";
                return "da trilha enevoada";
            }

            return "da trilha enevoada";
        }

        public static float ScoreCompactRootPlacement(
            int touchingEdges,
            int walkableConnections,
            float minDistOtherRoots,
            float jitter)
        {
            return touchingEdges * 2.5f + walkableConnections * 1.0f + minDistOtherRoots * 0.9f + jitter;
        }

        public static float ScoreCompactClusterPlacement(
            int touchingEdges,
            int walkableConnections,
            int distinctTouchedSections,
            float projectedMaxSpan,
            float projectedArea,
            float distToCentroid,
            bool touchesTargetBranch,
            bool touchesStartWalkable,
            float jitter)
        {
            float score = touchingEdges * 4.0f
                        + walkableConnections * 1.2f
                        + (distinctTouchedSections >= 2 ? 3.5f : 0f)
                        - projectedMaxSpan * 1.1f
                        - projectedArea * 0.025f
                        - distToCentroid * 0.45f
                        + (touchesTargetBranch ? 1.2f : 0f)
                        + jitter;
            if (touchesStartWalkable)
            {
                score -= 50.0f;
            }
            return score;
        }

        public static float ScoreCompactClimaxPlacement(
            int touchingEdges,
            int walkableConnections,
            int distinctTouchedSections,
            float projectedMaxSpan,
            float distFromStart,
            float targetIdealDistFromStart,
            bool touchesPreferredBranch,
            bool touchesStartWalkable,
            float jitter)
        {
            float distDiff = distFromStart - targetIdealDistFromStart;
            if (distDiff < 0f) distDiff = -distDiff;
            float score = touchingEdges * 3.5f
                        + walkableConnections * 1.0f
                        + (distinctTouchedSections >= 2 ? 2.5f : 0f)
                        - projectedMaxSpan * 0.85f
                        - distDiff * 0.35f
                        + (distFromStart >= 4.0f ? 1.5f : 0f)
                        + (touchesPreferredBranch ? 2.5f : 0f)
                        + jitter;
            if (touchesStartWalkable)
            {
                score -= 100.0f;
            }
            return score;
        }

        public static float ScoreHybridRootPlacement(
            int touchingEdges,
            int featureEdgeMatches,
            float minDistOtherRoots,
            bool isIsolatedBranch,
            bool touchesOtherRoot,
            float jitter)
        {
            float baseScore = isIsolatedBranch
                ? (minDistOtherRoots * 1.6f)
                : (minDistOtherRoots * 1.1f + touchingEdges * 1.2f);
            float score = baseScore + featureEdgeMatches * 12.0f + jitter;
            if (touchesOtherRoot)
            {
                score -= 4.0f;
            }
            return score;
        }

        public static float ScoreHybridBranchPlacement(
            int sameBranchTouchingEdges,
            int sameBranchTouchedSections,
            int featureEdgeMatches,
            float projectedMaxSpan,
            float distFromStart,
            bool isIsolatedBranch,
            bool usesAllowedCrossLink,
            bool touchesStart,
            bool violatesBranchIsolation,
            float jitter)
        {
            float clampedDist = distFromStart < 10.0f ? distFromStart : 10.0f;
            float score = sameBranchTouchingEdges * 3.2f
                        + (sameBranchTouchedSections >= 2 ? 3.0f : 0f)
                        + featureEdgeMatches * 18.0f
                        - projectedMaxSpan * 0.40f
                        + (isIsolatedBranch ? clampedDist * 0.40f : -distFromStart * 0.12f)
                        + (usesAllowedCrossLink ? 1.5f : 0f)
                        + jitter;
            if (touchesStart)
            {
                score -= 60.0f;
            }
            if (violatesBranchIsolation)
            {
                score -= 80.0f;
            }
            return score;
        }

        public static float ScoreHybridClimaxPlacement(
            int touchingEdges,
            int caveOrFeatureMatches,
            float projectedMaxSpan,
            float distFromStart,
            bool touchesStart,
            bool touchesForeignBranch,
            float jitter)
        {
            float clampedDist = distFromStart < 12.0f ? distFromStart : 12.0f;
            float score = touchingEdges * 3.0f
                        + caveOrFeatureMatches * 8.0f
                        + clampedDist * 0.80f
                        - projectedMaxSpan * 0.42f
                        + jitter;
            if (touchesStart)
            {
                score -= 100.0f;
            }
            if (touchesForeignBranch)
            {
                score -= 80.0f;
            }
            return score;
        }
    }
}
