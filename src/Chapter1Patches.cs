using System.Collections;
using System.Reflection;
using FFG.Common;
using FFG.JIME;
using FFG.JIME.Builders;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Patches Harmony que migram o Capitulo 1 (9901 - Uma Festa Inesperada) para JimeMods.dll.
    /// Funciona tanto em cima de Assembly-CSharp.dll original da Steam quanto de uma copia ja
    /// modificada, sem alterar binarios em disco.
    /// </summary>
    public static class Chapter1Patches
    {
        [HarmonyPatch(typeof(LevelLoader), "TitlescreenToGame")]
        public static class LevelLoaderTitlescreenToGamePatch
        {
            public static void Prefix(SerializedGame dataModel, AdventureModel adventureToLoad)
            {
                int advId = adventureToLoad != null ? adventureToLoad.Id : (dataModel != null ? dataModel.CurrentAdventureId : -1);
                Chapter1Controller.SetPendingChapter1Load(advId == Chapter1Rules.AdventureId);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "RestSceneToGame")]
        public static class LevelLoaderRestSceneToGamePatch
        {
            public static void Prefix(AdventureModel adventureToLoad)
            {
                Chapter1Controller.SetPendingChapter1Load(adventureToLoad != null && adventureToLoad.Id == Chapter1Rules.AdventureId);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "CoroutineHotload")]
        public static class LevelLoaderHotloadPatch
        {
            public static void Prefix(SerializedGame dataModel)
            {
                Chapter1Controller.SetPendingChapter1Load(dataModel != null && dataModel.CurrentAdventureId == Chapter1Rules.AdventureId);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "GameToTitlescreen", new System.Type[0])]
        public static class LevelLoaderGameToTitlescreenPatch
        {
            public static void Prefix()
            {
                Chapter1Controller.SetPendingChapter1Load(false);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "GameToRestScene")]
        public static class LevelLoaderGameToRestScenePatch
        {
            public static void Prefix()
            {
                Chapter1Controller.SetPendingChapter1Load(false);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "InitializeBattleboardEnvironment")]
        public static class LevelLoaderInitBattleboardEnvPatch
        {
            public static bool Prefix()
            {
                if (Chapter1Controller.IsChapter1LoadingOrActive())
                {
                    Chapter1Controller.HideBattleboardSceneImmediate();
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UserCollectionManager), "Initialize")]
        public static class UserCollectionInitializePatch
        {
            public static void Postfix(JIME_Database database)
            {
                Chapter1Controller.EnsureCampaignInjected(database);
            }
        }

        [HarmonyPatch(typeof(UserCollectionManager), "LoadUserCollection")]
        public static class UserCollectionLoadPatch
        {
            public static void Postfix()
            {
                Chapter1Controller.EnsureCustomAdventuresRegisteredInCollection();
            }
        }

        [HarmonyPatch(typeof(AdventureModel), "GetThreatLimit")]
        public static class GetThreatLimitPatch
        {
            public static bool Prefix(AdventureModel __instance, int numPlayers, ref int __result)
            {
                if (__instance != null && __instance.Id == Chapter1Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    __result = Chapter1Rules.GetThreatLimit(numPlayers);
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
                if (adventureId == Chapter1Rules.AdventureId && ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    Chapter1Controller.BuildExteriorMap(__instance, seed, customTiles);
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
                bool isCh1 = savedAdvId == Chapter1Rules.AdventureId || Chapter1Controller.IsChapter1Active();
                if (!isCh1)
                {
                    return true;
                }
                Chapter1Controller.RestoreExteriorMap(__instance, serializedAdventure, customTiles);
                return false;
            }
        }

        [HarmonyPatch(typeof(Adventure), "BeginAdventure")]
        public static class AdventureBeginPatch
        {
            public static void Prefix(Adventure __instance, bool isResuming)
            {
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter1Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }

                if (isResuming)
                {
                    Chapter1Controller.LoadStateFromSave();
                }
                else
                {
                    Chapter1Controller.ResetAndPersistState();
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
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter1Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }
                Chapter1Controller.SetPendingChapter1Load(false);
                int limit = Chapter1Rules.GetThreatLimit(SingletonBehaviour<GameData>.Instance != null ? SingletonBehaviour<GameData>.Instance.PlayerCount : Chapter1Rules.MinPlayers);
                __instance.ThreatMax = limit;
                if (SingletonBehaviour<UI_Game>.Instance != null && SingletonBehaviour<UI_Game>.Instance.ThreatMeter != null)
                {
                    SingletonBehaviour<UI_Game>.Instance.ThreatMeter.SetMaxThreat(limit);
                }
                if (isResuming)
                {
                    Chapter1Controller.RecreateFromSaveState();
                    if (Chapter1Controller.State.EnteredBagEnd)
                    {
                        Chapter1Controller.SwitchHybridView(true);
                    }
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
                if (__instance == null || __instance.Model == null || __instance.Model.Id != Chapter1Rules.AdventureId || !ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return true;
                }

                if (eventName == "SCENARIO_BEGIN")
                {
                    __result = Chapter1Controller.CoroutineStartScenario();
                    return false;
                }
                if (eventName == "ROUND_START")
                {
                    __result = Chapter1Controller.CoroutineRoundStart();
                    return false;
                }
                if (eventName == "ADVENTURE_END_FAILURE")
                {
                    __result = Chapter1Controller.CoroutineHandleFailureRedirect();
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
                if (__instance == null || !Chapter1Controller.IsChapter1Active())
                {
                    return true;
                }

                Tile nativeExploreTile;
                if (Chapter1Controller.TryGetNativeExploreTile(__instance, out nativeExploreTile))
                {
                    if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                        !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                        !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                    {
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                        Chapter1Controller.OnNativeExploreNodeClicked(nativeExploreTile);
                        SingletonBehaviour<AudioController>.Instance.PlayTokenClick(Token3DManager.TokenTypes.Circle_Explore);
                    }
                    return false;
                }

                if (__instance.UniqueTokenId < Chapter1Rules.TokenDoor || __instance.UniqueTokenId > 9999)
                {
                    return true;
                }

                if (!SingletonBehaviour<UI_Game>.Instance.IsShowingMessage() &&
                    !(SingletonBehaviour<PersistentGameObject>.Instance.InputDelay > 0f) &&
                    !SingletonBehaviour<GameController>.Instance.IsEndingRound)
                {
                    SingletonBehaviour<GameController>.Instance.CurrentCamera.MoveCameraTo(__instance.transform.position, 0.75f);
                    Chapter1Controller.OnTokenClicked(__instance);
                    SingletonBehaviour<AudioController>.Instance.PlayTokenClick(__instance.Token3DType);
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(GameController), "ResetGameState")]
        public static class GameControllerResetPatch
        {
            public static void Postfix()
            {
                if (Chapter1Controller.IsChapter1Active())
                {
                    Chapter1Controller.ResetAndPersistState();
                }
            }
        }

        [HarmonyPatch(typeof(UI_Game), "ResetForScene")]
        public static class UIGameResetForScenePatch
        {
            public static void Postfix(Scene scene)
            {
                if (scene == Scene.Game && Chapter1Controller.IsChapter1Active() && Chapter1Controller.State.ShowViewButton)
                {
                    Chapter1Controller.EnsureViewToggleButton();
                }
            }
        }

        /// <summary>
        /// Patch opcional: somente aplicado quando Assembly-CSharp.dll ainda contem o metodo legado
        /// GameController.SwitchHybridView (evita erro ao rodar sobre DLL original da Steam).
        /// </summary>
        [HarmonyPatch]
        public static class LegacySwitchHybridViewPatch
        {
            public static bool Prepare()
            {
                return AccessTools.Method(typeof(GameController), "SwitchHybridView") != null;
            }

            public static MethodBase TargetMethod()
            {
                return AccessTools.Method(typeof(GameController), "SwitchHybridView");
            }

            public static bool Prefix(bool showBattleboard)
            {
                if (Chapter1Controller.IsChapter1Active())
                {
                    Chapter1Controller.SwitchHybridView(showBattleboard);
                    return false;
                }
                return true;
            }
        }
    }
}
