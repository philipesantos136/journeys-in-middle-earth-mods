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
        private bool isQuitting;

        private void Awake()
        {
            ModsModal.Register();
            MissionSelectorModal.Register();
            Chapter1Controller.RegisterSceneHooks();
            harmony = new Harmony(PluginGuid);
            // PatchAll percorre somente este assembly: aplicar patches alheios duplicaria os
            // deles.
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Logger.LogInfo(DescribeToggleState());
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnDestroy()
        {
            Chapter1Controller.UnregisterSceneHooks();
            MissionSelectorModal.Unregister();
            ModsModal.Unregister();
            if (harmony == null)
            {
                return;
            }
            // Durante o encerramento do UnityPlayer, chamar UnpatchSelf() pode disparar access
            // violation nativo ao restaurar metodos enquanto o runtime Mono esta sendo desmontado.
            if (!isQuitting)
            {
                harmony.UnpatchSelf();
            }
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
                "CustomCampaign=" + ModPreferences.IsEnabled(Feature.CustomCampaign) + ", " +
                "MissionSelector=" + ModPreferences.IsEnabled(Feature.MissionSelector);
        }
    }
}
