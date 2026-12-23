using System;
using System.Collections;
using FFG.JIME;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Patches Harmony responsaveis por preparar o carregamento direto de missoes (debug)
    /// e garantir que prefabs clonados de aventuras customizadas (9901, 9902 e 9903) tenham
    /// Adventure.Model e PlayMakerFSM corrigidos mesmo sobre Assembly-CSharp.dll original.
    /// </summary>
    public static class MissionLauncherPatches
    {
        public static int PendingAdventureId = -1;
        public static bool SkipPrologueOnce;

        public static void PrepareDebugLaunch(int adventureId)
        {
            PendingAdventureId = adventureId;
            SkipPrologueOnce = true;
        }

        public static void SetPendingAdventure(int adventureId)
        {
            PendingAdventureId = adventureId;
        }

        public static void ClearPending()
        {
            PendingAdventureId = -1;
            SkipPrologueOnce = false;
        }

        private static int ResolveTargetCustomAdventureId()
        {
            if (MissionSelectorRules.IsCustomManagedAdventureId(PendingAdventureId))
            {
                return PendingAdventureId;
            }
            if (GameData.Game != null && GameData.Game.SerializedGame != null)
            {
                int currentId = GameData.Game.SerializedGame.CurrentAdventureId;
                if (MissionSelectorRules.IsCustomManagedAdventureId(currentId))
                {
                    return currentId;
                }
            }
            return -1;
        }

        private static void EnsureCustomAdventureSetup(Adventure instance)
        {
            if (instance == null || !ModPreferences.IsEnabled(Feature.CustomCampaign))
            {
                return;
            }

            int targetId = ResolveTargetCustomAdventureId();
            if (targetId < 0)
            {
                return;
            }

            Chapter1Controller.EnsureCustomAdventuresRegisteredInCollection();
            AdventureModel model = UserCollectionManager.GetAdventure(targetId, ownedOnly: false);
            if (model != null && (instance.Model == null || instance.Model.Id != targetId))
            {
                instance.Model = model;
            }

            // Desativa os componentes PlayMakerFSM do prefab doador (mantendo a referencia _fsm
            // no Adventure para que o bloco inicial de BeginAdventure continue sendo executado).
            Transform root = instance.transform != null && instance.transform.root != null
                ? instance.transform.root
                : instance.transform;
            if (root != null)
            {
                PlayMakerFSM[] fsms = root.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < fsms.Length; i++)
                {
                    if (fsms[i] != null)
                    {
                        fsms[i].enabled = false;
                    }
                }
            }
            else if (instance.gameObject != null)
            {
                PlayMakerFSM[] localFsms = instance.gameObject.GetComponents<PlayMakerFSM>();
                for (int i = 0; i < localFsms.Length; i++)
                {
                    if (localFsms[i] != null)
                    {
                        localFsms[i].enabled = false;
                    }
                }
            }

            instance.Timers = new PlayMakerFSM[0];
            CustomMissionEngine.ClearCustomThreatEvents(instance);
        }

        private static IEnumerator EmptyCoroutine()
        {
            yield break;
        }

        [HarmonyPatch(typeof(LevelLoader), "TitlescreenToGame")]
        public static class LevelLoaderTitlescreenToGamePatch
        {
            public static void Prefix(SerializedGame dataModel, AdventureModel adventureToLoad)
            {
                int advId = adventureToLoad != null
                    ? adventureToLoad.Id
                    : (dataModel != null ? dataModel.CurrentAdventureId : -1);
                SetPendingAdventure(advId);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "RestSceneToGame")]
        public static class LevelLoaderRestSceneToGamePatch
        {
            public static void Prefix(AdventureModel adventureToLoad)
            {
                SetPendingAdventure(adventureToLoad != null ? adventureToLoad.Id : -1);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "CoroutineHotload")]
        public static class LevelLoaderHotloadPatch
        {
            public static void Prefix(SerializedGame dataModel)
            {
                SetPendingAdventure(dataModel != null ? dataModel.CurrentAdventureId : -1);
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "GameToTitlescreen", new Type[0])]
        public static class LevelLoaderGameToTitlescreenPatch
        {
            public static void Prefix()
            {
                ClearPending();
            }
        }

        [HarmonyPatch(typeof(LevelLoader), "CoroutineTweenCutscene")]
        public static class LevelLoaderSkipProloguePatch
        {
            public static bool Prefix(ref IEnumerator __result)
            {
                if (!SkipPrologueOnce)
                {
                    return true;
                }
                SkipPrologueOnce = false;
                __result = EmptyCoroutine();
                return false;
            }
        }

        [HarmonyPatch(typeof(Adventure), "Awake")]
        public static class AdventureAwakePatch
        {
            public static void Postfix(Adventure __instance)
            {
                EnsureCustomAdventureSetup(__instance);
            }
        }

        [HarmonyPatch(typeof(Adventure), "BeginAdventure")]
        public static class AdventureBeginPatch
        {
            [HarmonyPriority(Priority.First)]
            public static void Prefix(Adventure __instance)
            {
                EnsureCustomAdventureSetup(__instance);
            }

            [HarmonyPriority(Priority.Last)]
            public static void Postfix()
            {
                PendingAdventureId = -1;
            }
        }

        [HarmonyPatch(typeof(Adventure), "GetFSM")]
        public static class AdventureGetFsmPatch
        {
            public static bool Prefix(Adventure __instance, ref PlayMakerFSM __result)
            {
                if (__instance != null && __instance.Model != null &&
                    ModPreferences.IsEnabled(Feature.CustomCampaign) &&
                    MissionSelectorRules.IsCustomManagedAdventureId(__instance.Model.Id))
                {
                    __result = null;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(GameController), "CoroutinePerformThreatEvent")]
        public static class GameControllerPerformThreatEventPatch
        {
            public static bool Prefix(PlayMakerFSM threatEventForRound, ref IEnumerator __result)
            {
                if (!ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return true;
                }
                IEnumerator customRoutine;
                if (CustomMissionEngine.TryDispatchCustomThreatEvent(threatEventForRound, out customRoutine))
                {
                    __result = customRoutine;
                    return false;
                }
                return true;
            }
        }
    }
}
