using System.Collections;
using FFG.Common;
using FFG.JIME;
using FFG.JIME.Builders;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Patches Harmony isolados para o Capitulo 2 (9902 - Assado de Carneiro).
    /// Mapa de Jornada Grande puro (AdventureTypes.Normal), sem Battleboard.
    /// </summary>
    public static class Chapter2Patches
    {
        [HarmonyPatch(typeof(AdventureModel), "GetThreatLimit")]
        public static class GetThreatLimitPatch
        {
            public static bool Prefix(AdventureModel __instance, int numPlayers, ref int __result)
            {
                if (__instance != null && __instance.Id == Chapter2Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    __result = Chapter2Rules.GetThreatLimit(numPlayers);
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
                if (adventureId == Chapter2Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    Chapter2Controller.BuildJourneyMap(__instance, seed, customTiles);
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
                if (savedAdvId != Chapter2Rules.AdventureId && !Chapter2Controller.IsChapter2Active())
                {
                    return true;
                }
                Chapter2Controller.RestoreJourneyMap(__instance, serializedAdventure, customTiles);
                return false;
            }
        }

        [HarmonyPatch(typeof(Adventure), "BeginAdventure")]
        public static class AdventureBeginPatch
        {
            public static void Prefix(Adventure __instance, bool isResuming)
            {
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter2Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }

                if (isResuming)
                {
                    Chapter2Controller.LoadStateFromSave();
                }
                else
                {
                    Chapter2Controller.ResetAndPersistState();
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
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter2Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }
                int limit = Chapter2Rules.GetThreatLimit(SingletonBehaviour<GameData>.Instance != null ? SingletonBehaviour<GameData>.Instance.PlayerCount : Chapter2Rules.MinPlayers);
                __instance.ThreatMax = limit;
                if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
                {
                    SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                }
                if (isResuming)
                {
                    Chapter2Controller.RecreateFromSaveState();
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
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter2Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return true;
                }

                if (eventName == "SCENARIO_BEGIN")
                {
                    __result = Chapter2Controller.CoroutineStartScenario();
                    return false;
                }
                if (eventName == "ROUND_START")
                {
                    __result = Chapter2Controller.CoroutineRoundStart();
                    return false;
                }
                if (eventName == "ADVENTURE_END_FAILURE")
                {
                    __result = Chapter2Controller.CoroutineHandleFailureRedirect();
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
                if (__instance == null || !Chapter2Controller.IsChapter2Active())
                {
                    return true;
                }

                Tile nativeExploreTile;
                if (Chapter2Controller.TryGetNativeExploreTile(__instance, out nativeExploreTile))
                {
                    if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                        !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                        !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                    {
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                        Chapter2Controller.OnNativeExploreNodeClicked(nativeExploreTile);
                        SingletonBehaviour<AudioController>.Instance.PlayTokenClick(Token3DManager.TokenTypes.Circle_Explore);
                    }
                    return false;
                }

                if (__instance.UniqueTokenId < Chapter2Rules.TokenMinId || __instance.UniqueTokenId > Chapter2Rules.TokenMaxId)
                {
                    return true;
                }

                if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                    !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                    !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                {
                    SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                    Chapter2Controller.OnTokenClicked(__instance);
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
                if (__instance == null || !Chapter2Controller.IsChapter2Active())
                {
                    return;
                }
                Chapter2Controller.OnEnemyGroupDefeated(__instance, forceDelete);
            }
        }

        [HarmonyPatch(typeof(GameController), "ResetGameState")]
        public static class GameControllerResetPatch
        {
            public static void Postfix()
            {
                if (Chapter2Controller.IsChapter2Active())
                {
                    Chapter2Controller.ResetAndPersistState();
                }
            }
        }
    }
}
