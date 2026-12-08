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
        private const int DefaultMaxPartySize = 5;

        private static bool? lastRadagastState;
        private static readonly FieldInfo InitializedField = AccessTools.Field(typeof(HeroSelectController), "_initialized");
        private static readonly FieldInfo SlotsField = AccessTools.Field(typeof(HeroSelectController), "HeroSelectionSlots");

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
                        __instance.PartyHeroes[i].gameObject.SetActive(sevenPlayers);
                    }
                }
            }
        }
    }
}
