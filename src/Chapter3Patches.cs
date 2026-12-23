using System.Collections;
using FFG.Common;
using FFG.JIME;
using FFG.JIME.Builders;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Patches Harmony isolados para o Capitulo 3 (9903 - Passagem Alta / Gigantes de Pedra).
    /// Mapa de Jornada Grande puro (AdventureTypes.Normal) com terreno colapsavel.
    /// </summary>
    public static class Chapter3Patches
    {
        [HarmonyPatch(typeof(AdventureModel), "GetThreatLimit")]
        public static class GetThreatLimitPatch
        {
            public static bool Prefix(AdventureModel __instance, int numPlayers, ref int __result)
            {
                if (__instance != null && __instance.Id == Chapter3Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    __result = Chapter3Rules.GetThreatLimit(numPlayers);
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(MapBuilder), "CreateMap")]
        public static class MapBuilderCreateMapPatch
        {
            public static bool Prefix(MapBuilder __instance, int adventureId, int seed, TileBucket customTiles)
            {
                if (adventureId == Chapter3Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    Chapter3Controller.BuildJourneyMap(__instance, seed, customTiles);
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(MapBuilder), "RestoreMap")]
        public static class MapBuilderRestoreMapPatch
        {
            public static bool Prefix(MapBuilder __instance, SerializedAdventure serializedAdventure, TileBucket customTiles)
            {
                if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return true;
                }
                int savedAdvId = (GameData.Game != null && GameData.Game.SerializedGame != null)
                    ? GameData.Game.SerializedGame.CurrentAdventureId
                    : -1;
                if (savedAdvId != Chapter3Rules.AdventureId && !Chapter3Controller.IsChapter3Active())
                {
                    return true;
                }
                Chapter3Controller.RestoreJourneyMap(__instance, serializedAdventure, customTiles);
                return false;
            }
        }

        [HarmonyPatch(typeof(Adventure), "BeginAdventure")]
        public static class AdventureBeginPatch
        {
            public static void Prefix(Adventure __instance, bool isResuming)
            {
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter3Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }

                if (isResuming)
                {
                    Chapter3Controller.LoadStateFromSave();
                }
                else
                {
                    Chapter3Controller.ResetAndPersistState();
                }

                if (SingletonBehaviour<GameController>.Instance.GameMap == null)
                {
                    GameObject mapObj = GameObject.FindGameObjectWithTag("GameMap");
                    if (mapObj != null)
                    {
                        SingletonBehaviour<GameController>.Instance.GameMap = mapObj.GetComponent<Map>();
                    }
                }
            }

            public static void Postfix(Adventure __instance, bool isResuming)
            {
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter3Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }
                int limit = Chapter3Rules.GetThreatLimit(SingletonBehaviour<GameData>.Instance != null ? SingletonBehaviour<GameData>.Instance.PlayerCount : Chapter3Rules.MinPlayers);
                __instance.ThreatMax = limit;
                if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
                {
                    SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                }
                if (isResuming)
                {
                    Chapter3Controller.RecreateFromSaveState();
                }
            }
        }

        [HarmonyPatch(typeof(Adventure), "CoroutineProcessEvent")]
        public static class AdventureProcessEventPatch
        {
            private static IEnumerator EmptyCoroutine()
            {
                yield break;
            }

            public static bool Prefix(Adventure __instance, string eventName, ref IEnumerator __result)
            {
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter3Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return true;
                }

                if (eventName == "SCENARIO_BEGIN")
                {
                    __result = Chapter3Controller.CoroutineStartScenario();
                    return false;
                }
                if (eventName == "ROUND_START")
                {
                    __result = Chapter3Controller.CoroutineRoundStart();
                    return false;
                }
                if (eventName == "ADVENTURE_END_FAILURE")
                {
                    __result = Chapter3Controller.CoroutineHandleFailureRedirect();
                    return false;
                }
                __result = EmptyCoroutine();
                return false;
            }
        }

        [HarmonyPatch(typeof(GameNode), "OnNodeClicked")]
        public static class GameNodeOnClickedPatch
        {
            public static bool Prefix(GameNode __instance)
            {
                if (__instance == null || !Chapter3Controller.IsChapter3Active())
                {
                    return true;
                }

                Tile nativeExploreTile;
                if (Chapter3Controller.TryGetNativeExploreTile(__instance, out nativeExploreTile))
                {
                    if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                        !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                        !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                    {
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                        Chapter3Controller.OnNativeExploreNodeClicked(nativeExploreTile);
                        SingletonBehaviour<AudioController>.Instance.PlayTokenClick(Token3DManager.TokenTypes.Circle_Explore);
                    }
                    return false;
                }

                if (__instance.UniqueTokenId < Chapter3Rules.TokenMinId || __instance.UniqueTokenId > Chapter3Rules.TokenMaxId)
                {
                    return true;
                }

                if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                    !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                    !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                {
                    SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                    Chapter3Controller.OnTokenClicked(__instance);
                    SingletonBehaviour<AudioController>.Instance.PlayTokenClick(__instance.Token3DType);
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(EnemyGroup), "DefeatGroup")]
        public static class EnemyGroupDefeatPatch
        {
            public static void Postfix(EnemyGroup __instance, bool forceDelete)
            {
                if (__instance == null || !Chapter3Controller.IsChapter3Active())
                {
                    return;
                }
                Chapter3Controller.OnEnemyGroupDefeated(__instance, forceDelete);
            }
        }

        [HarmonyPatch(typeof(GameController), "ResetGameState")]
        public static class GameControllerResetPatch
        {
            public static void Postfix()
            {
                if (Chapter3Controller.IsChapter3Active())
                {
                    Chapter3Controller.ResetAndPersistState();
                }
            }
        }
    }
}
