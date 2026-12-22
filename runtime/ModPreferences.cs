// Preferências dos mods: um toggle persistente e independente por feature.
// Compilado pelo Add-Type do Windows PowerShell (C# 5): sem using no topo e sem
// sintaxe de C# 6+ (interpolação, expressões lambda, membros expression-bodied).
namespace JimeMods
{
    public enum Feature
    {
        Radagast = 0,
        SevenPlayers = 1,
        CustomCampaign = 2,
        MissionSelector = 3
    }

    public static class ModPreferences
    {
        // Prefixo próprio para não colidir com as chaves nativas do jogo.
        private const string KeyPrefix = "jime_mods.";

        // Padrão ligado: preserva instalações já modificadas antes desta versão.
        public static bool IsEnabled(Feature feature)
        {
            return FFGPlayerPrefs.GetBool(KeyFor(feature), true);
        }

        public static void SetEnabled(Feature feature, bool enabled)
        {
            FFGPlayerPrefs.SetBool(KeyFor(feature), enabled);
            // FFGPlayerPrefs não faz flush; sem Save o toggle não sobrevive ao restart.
            UnityEngine.PlayerPrefs.Save();
        }

        private static string KeyFor(Feature feature)
        {
            return KeyPrefix + feature.ToString();
        }
    }
}
