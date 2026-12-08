using System.Reflection;
using BepInEx;
using HarmonyLib;

namespace JimeMods
{
    /// <summary>
    /// Ponto de entrada unico do plugin (ADR 001): carrega com o jogo e aplica os patches
    /// Harmony deste assembly em memoria. A Assembly-CSharp.dll em disco nunca e alterada,
    /// e patches de outros plugins nao sao tocados.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "jime.mods";
        public const string PluginName = "JimeMods";
        public const string PluginVersion = "0.1.0";

        private Harmony harmony;

        private void Awake()
        {
            harmony = new Harmony(PluginGuid);
            // PatchAll percorre somente este assembly: aplicar patches alheios duplicaria os
            // deles. Sem classes [HarmonyPatch] ainda (proximas tarefas), e um no-op seguro.
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Logger.LogInfo(DescribeToggleState());
        }

        private void OnDestroy()
        {
            if (harmony == null)
            {
                return;
            }
            // UnpatchSelf remove so os patches desta instancia (o BepInEx 5 traz HarmonyX, em
            // que Harmony.UnpatchAll(id) e obsoleto e poderia afetar outros plugins).
            harmony.UnpatchSelf();
            harmony = null;
        }

        /// <summary>
        /// Estado dos toggles no carregamento: facilita diagnosticar uma partida em que o
        /// conteudo do mod nao aparece (preferencia desligada ou conteudo ausente na base).
        /// </summary>
        private string DescribeToggleState()
        {
            return PluginName + " " + PluginVersion + " carregado; " +
                "Radagast=" + ModPreferences.IsEnabled(Feature.Radagast) + ", " +
                "SevenPlayers=" + ModPreferences.IsEnabled(Feature.SevenPlayers) + ", " +
                "Hobbit=" + ModPreferences.IsEnabled(Feature.Hobbit);
        }
    }
}
