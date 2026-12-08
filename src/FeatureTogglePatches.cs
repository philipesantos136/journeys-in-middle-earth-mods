using System.Collections.Generic;
using FFG.JIME;
using HarmonyLib;

namespace JimeMods
{
    /// <summary>
    /// Aplica os Feature Toggles de ModPreferences em tempo de execucao via Harmony.
    /// </summary>
    public static class FeatureTogglePatches
    {
        private const int RadagastHeroId = 100;
        private const int DefaultMaxPartySize = 5;

        [HarmonyPatch(typeof(UserCollectionManager), "GetHeroes")]
        public static class GetHeroesPatch
        {
            public static void Postfix(ref List<HeroModel> __result)
            {
                if (__result == null || ModPreferences.IsEnabled(Feature.Radagast))
                {
                    return;
                }

                for (int i = __result.Count - 1; i >= 0; i--)
                {
                    if (__result[i] != null && __result[i].Id == RadagastHeroId)
                    {
                        __result.RemoveAt(i);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(HeroSelectController), "Initialize")]
        public static class HeroSelectInitializePatch
        {
            public static void Postfix(HeroSelectController __instance)
            {
                if (__instance == null || ModPreferences.IsEnabled(Feature.SevenPlayers))
                {
                    return;
                }

                if (__instance.PartyHeroes == null || __instance.PartyHeroes.Length <= DefaultMaxPartySize)
                {
                    return;
                }

                for (int i = DefaultMaxPartySize; i < __instance.PartyHeroes.Length; i++)
                {
                    if (__instance.PartyHeroes[i] != null)
                    {
                        __instance.PartyHeroes[i].gameObject.SetActive(false);
                    }
                }
            }
        }
    }
}
