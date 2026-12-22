using UnityEngine;

namespace ProjectHell
{
    internal static class GlobalProgression
    {
        private const string GoldKey = "ProjectHell.Gold";
        internal const int AimAssistStat = 3;
        internal static readonly string[] StatNames = { $"Max health +{DamageRules.HealthPerRank}", $"Damage +{DamageRules.DamagePerRank}", "Move speed +5%", "Auto aim cone +1 degree" };
        internal static int Gold => PlayerPrefs.GetInt(GoldKey, 0);
        internal static int Rank(int stat) => PlayerPrefs.GetInt($"ProjectHell.PermanentStat{stat}", 0);
        internal static int Cost(int stat) => 10 * (Rank(stat) + 1);
        internal static void Award(int amount)
        {
            PlayerPrefs.SetInt(GoldKey, Gold + amount);
            PlayerPrefs.Save();
        }

        internal static void Buy(int stat)
        {
            int cost = Cost(stat);
            if (Rank(stat) >= 5 || Gold < cost)
                return;
            PlayerPrefs.SetInt(GoldKey, Gold - cost);
            PlayerPrefs.SetInt($"ProjectHell.PermanentStat{stat}", Rank(stat) + 1);
            PlayerPrefs.Save();
        }
    }
}
