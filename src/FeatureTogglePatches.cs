using System.Collections.Generic;
using System.Reflection;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Aplica os Feature Toggles de ModPreferences em tempo de execucao via Harmony.
    /// </summary>
    public static class FeatureTogglePatches
    {
        private const int RadagastHeroId = 100;
        private const int CustomCampaignId = 99;
        private const int DefaultMaxPartySize = 5;
        private const int DefaultPartyFrameWidth = 474;

        private static bool? lastRadagastState;
        private static bool? lastCustomCampaignState;
        private static int lastControllerInstanceId;
        private static bool isLayoutCompactFor5;

        private static readonly FieldInfo InitializedField = AccessTools.Field(typeof(HeroSelectController), "_initialized");
        private static readonly FieldInfo SlotsField = AccessTools.Field(typeof(HeroSelectController), "HeroSelectionSlots");
        private static readonly FieldInfo CurNumSelectedField = AccessTools.Field(typeof(HeroSelectController), "_curNumSelected");
        private static readonly FieldInfo CampaignInitializedField = AccessTools.Field(typeof(CampaignSelectController), "_initialized");
        private static readonly FieldInfo CampaignSelectionsField = AccessTools.Field(typeof(CampaignSelectController), "CampaignSelections");
        private static readonly MethodInfo CampaignClickedMethod = AccessTools.Method(typeof(CampaignSelectController), "CampaignClicked");

        [HarmonyPatch(typeof(UserCollectionManager), "GetHeroes")]
        public static class GetHeroesPatch
        {
            public static void Postfix(ref List<HeroModel> __result)
            {
                if (__result == null || ModPreferences.IsEnabled(Feature.Radagast))
                {
                    return;
                }

                // Nunca mutar __result in-place: UserCollectionManager pode devolver lista em cache.
                List<HeroModel> filtered = new List<HeroModel>(__result.Count);
                for (int i = 0; i < __result.Count; i++)
                {
                    HeroModel hero = __result[i];
                    if (hero != null && hero.Id != RadagastHeroId)
                    {
                        filtered.Add(hero);
                    }
                }
                __result = filtered;
            }
        }

        [HarmonyPatch(typeof(HeroSelectController), "Initialize")]
        public static class HeroSelectInitializePatch
        {
            public static void Prefix(HeroSelectController __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                int instanceId = __instance.GetInstanceID();
                if (lastControllerInstanceId != instanceId)
                {
                    lastControllerInstanceId = instanceId;
                    isLayoutCompactFor5 = false;
                }

                bool currentRadagast = ModPreferences.IsEnabled(Feature.Radagast);
                if (lastRadagastState.HasValue && lastRadagastState.Value != currentRadagast)
                {
                    List<HeroSelectionSlot> slots = SlotsField != null
                        ? SlotsField.GetValue(__instance) as List<HeroSelectionSlot>
                        : null;
                    if (slots != null)
                    {
                        for (int i = 0; i < slots.Count; i++)
                        {
                            if (slots[i] != null)
                            {
                                Object.Destroy(slots[i].gameObject);
                            }
                        }
                        slots.Clear();
                    }

                    if (InitializedField != null)
                    {
                        InitializedField.SetValue(__instance, false);
                    }
                }
            }

            public static void Postfix(HeroSelectController __instance)
            {
                lastRadagastState = ModPreferences.IsEnabled(Feature.Radagast);

                if (__instance == null || __instance.PartyHeroes == null || __instance.PartyHeroes.Length <= DefaultMaxPartySize)
                {
                    return;
                }

                bool sevenPlayers = ModPreferences.IsEnabled(Feature.SevenPlayers);
                for (int i = DefaultMaxPartySize; i < __instance.PartyHeroes.Length; i++)
                {
                    if (__instance.PartyHeroes[i] != null)
                    {
                        if (!sevenPlayers)
                        {
                            __instance.PartyHeroes[i].Unload();
                        }
                        __instance.PartyHeroes[i].gameObject.SetActive(sevenPlayers);
                    }
                }

                float spacingX = Mathf.Abs(
                    __instance.PartyHeroes[1].transform.localPosition.x -
                    __instance.PartyHeroes[0].transform.localPosition.x);

                Transform partyTransform = __instance.PartyHeroes[0].transform.parent != null
                    ? __instance.PartyHeroes[0].transform.parent.parent
                    : null;
                if (partyTransform != null && partyTransform.name == "Party")
                {
                    UISprite partySprite = partyTransform.GetComponent<UISprite>();
                    if (partySprite != null)
                    {
                        partySprite.keepAspectRatio = UIWidget.AspectRatioSource.Free;
                        partySprite.width = sevenPlayers
                            ? DefaultPartyFrameWidth + (int)(spacingX * 2f)
                            : DefaultPartyFrameWidth;
                    }
                }

                // ExpandPartySlots deslocou os slots em -spacingX para acomodar 7; ao voltar para 5,
                // devolve o deslocamento +spacingX para centralizar os 5 slots na barra original.
                if (!sevenPlayers && !isLayoutCompactFor5)
                {
                    ShiftPartySlots(__instance.PartyHeroes, spacingX);
                    isLayoutCompactFor5 = true;
                }
                else if (sevenPlayers && isLayoutCompactFor5)
                {
                    ShiftPartySlots(__instance.PartyHeroes, -spacingX);
                    isLayoutCompactFor5 = false;
                }
            }
        }

        [HarmonyPatch(typeof(HeroSelectController), "OnSelectionSlotSelected")]
        public static class HeroSelectSlotSelectedPatch
        {
            public static bool Prefix(HeroSelectController __instance, HeroSelectionSlot newHero)
            {
                if (__instance == null || newHero == null || ModPreferences.IsEnabled(Feature.SevenPlayers))
                {
                    return true;
                }

                // Permite desmarcar um heroi ja selecionado.
                if (__instance.PartyHeroes != null)
                {
                    for (int i = 0; i < __instance.PartyHeroes.Length; i++)
                    {
                        if (__instance.PartyHeroes[i] != null && __instance.PartyHeroes[i].Model == newHero.Model)
                        {
                            return true;
                        }
                    }
                }

                if (CurNumSelectedField != null)
                {
                    int curSelected = (int)CurNumSelectedField.GetValue(__instance);
                    if (curSelected >= DefaultMaxPartySize)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(UserCollectionManager), "GetCampaigns")]
        public static class GetCampaignsPatch
        {
            public static void Postfix(ref List<CampaignModel> __result)
            {
                if (__result == null || ModPreferences.IsEnabled(Feature.CustomCampaign))
                {
                    return;
                }

                List<CampaignModel> filtered = new List<CampaignModel>(__result.Count);
                for (int i = 0; i < __result.Count; i++)
                {
                    CampaignModel campaign = __result[i];
                    if (campaign != null && campaign.Id != CustomCampaignId)
                    {
                        filtered.Add(campaign);
                    }
                }
                __result = filtered;
            }
        }

        [HarmonyPatch(typeof(CampaignSelectController), "Show")]
        public static class CampaignSelectShowPatch
        {
            public static void Prefix(CampaignSelectController __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                bool currentState = ModPreferences.IsEnabled(Feature.CustomCampaign);
                if (lastCustomCampaignState.HasValue && lastCustomCampaignState.Value != currentState)
                {
                    CampaignSelection[] selections = CampaignSelectionsField != null
                        ? CampaignSelectionsField.GetValue(__instance) as CampaignSelection[]
                        : null;
                    if (selections != null)
                    {
                        for (int i = 0; i < selections.Length; i++)
                        {
                            CampaignSelection sel = selections[i];
                            if (sel != null)
                            {
                                if (CampaignClickedMethod != null)
                                {
                                    var handler = (CampaignSelection.SelectedDelegate)System.Delegate.CreateDelegate(
                                        typeof(CampaignSelection.SelectedDelegate), __instance, CampaignClickedMethod, false);
                                    if (handler != null)
                                    {
                                        sel.Selected -= handler;
                                    }
                                }
                                sel.transform.SetParent(null, false);
                                Object.Destroy(sel.gameObject);
                            }
                        }
                    }

                    if (__instance.CampaignMasterTable != null)
                    {
                        Transform tableTf = __instance.CampaignMasterTable.transform;
                        for (int i = tableTf.childCount - 1; i >= 0; i--)
                        {
                            GameObject child = tableTf.GetChild(i).gameObject;
                            child.transform.SetParent(null, false);
                            Object.Destroy(child);
                        }
                    }

                    if (CampaignSelectionsField != null)
                    {
                        CampaignSelectionsField.SetValue(__instance, null);
                    }
                    if (CampaignInitializedField != null)
                    {
                        CampaignInitializedField.SetValue(__instance, false);
                    }
                }

                lastCustomCampaignState = currentState;
            }
        }

        private static void ShiftPartySlots(HeroPartySlot[] partyHeroes, float deltaX)
        {
            for (int i = 0; i < partyHeroes.Length; i++)
            {
                if (partyHeroes[i] == null)
                {
                    continue;
                }
                Vector3 pos = partyHeroes[i].transform.localPosition;
                pos.x += deltaX;
                partyHeroes[i].transform.localPosition = pos;
            }
        }
    }
}
