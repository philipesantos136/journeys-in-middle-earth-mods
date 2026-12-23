// Regras puras do Seletor de Missoes (Debug).
// Compilado pelo Add-Type do Windows PowerShell (C# 5): sem using no topo e sem
// sintaxe de C# 6+ (interpolacao, expressoes lambda, membros expression-bodied).
namespace JimeMods
{
    public static class MissionSelectorRules
    {
        public const int MinHeroes = 2;
        public const int MaxHeroesWithoutMod = 5;
        public const int MaxHeroesWithMod = 7;
        public const int DebugSaveSlotIndex = -1;
        public const int PreferredCampaignId = 99;
        public const int CustomChapter1AdventureId = 9901;
        public const int CustomChapter2AdventureId = 9902;
        public const int CustomChapter3AdventureId = 9903;
        public const int PreferredCustomAdventureId = 9903;

        public static int ClampHeroCount(int count, bool sevenPlayersEnabled)
        {
            int max = sevenPlayersEnabled ? MaxHeroesWithMod : MaxHeroesWithoutMod;
            if (count < MinHeroes)
            {
                return MinHeroes;
            }
            if (count > max)
            {
                return max;
            }
            return count;
        }

        public static int WrapIndex(int current, int delta, int length)
        {
            if (length <= 0)
            {
                return 0;
            }
            int value = (current + delta) % length;
            if (value < 0)
            {
                value += length;
            }
            return value;
        }

        public static int FindPreferredCampaignIndex(int[] campaignIds, int preferredCampaignId)
        {
            if (campaignIds == null || campaignIds.Length == 0)
            {
                return 0;
            }
            for (int i = 0; i < campaignIds.Length; i++)
            {
                if (campaignIds[i] == preferredCampaignId)
                {
                    return i;
                }
            }
            return 0;
        }

        public static int FindInitialMissionIndex(int campaignId, int[] adventureIds)
        {
            if (adventureIds == null || adventureIds.Length == 0)
            {
                return 0;
            }
            if (campaignId == PreferredCampaignId)
            {
                for (int i = 0; i < adventureIds.Length; i++)
                {
                    if (adventureIds[i] == PreferredCustomAdventureId)
                    {
                        return i;
                    }
                }
            }
            return 0;
        }

        public static int[] GetPriorCompletedAdventureIds(int[] allAdventureIds, int selectedIndex)
        {
            if (allAdventureIds == null || allAdventureIds.Length == 0 || selectedIndex <= 0)
            {
                return new int[0];
            }
            int count = selectedIndex < allAdventureIds.Length ? selectedIndex : allAdventureIds.Length;
            int[] result = new int[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = allAdventureIds[i];
            }
            return result;
        }

        public static string BuildMissionTitleLine(int chapterNumber, string missionName, int adventureId)
        {
            string safeName = string.IsNullOrEmpty(missionName)
                ? ("Missão " + adventureId.ToString())
                : missionName;
            return "Cap. " + chapterNumber.ToString() + ": " + safeName + " (#" + adventureId.ToString() + ")";
        }

        public static bool IsCustomManagedAdventureId(int adventureId)
        {
            return adventureId == CustomChapter1AdventureId ||
                   adventureId == CustomChapter2AdventureId ||
                   adventureId == CustomChapter3AdventureId;
        }
    }
}
