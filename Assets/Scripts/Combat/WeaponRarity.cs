using System;
using UnityEngine;

namespace ProjectHell
{
    internal enum WeaponRarity { Common, Uncommon, Rare, Epic, Legendary, GodLike, Unique }

    [Serializable]
    internal sealed class WeaponRarityWeights
    {
        [SerializeField, Min(0f)] private float common = 49f;
        [SerializeField, Min(0f)] private float uncommon = 27f;
        [SerializeField, Min(0f)] private float rare = 14f;
        [SerializeField, Min(0f)] private float epic = 6f;
        [SerializeField, Min(0f)] private float legendary = 3f;
        [SerializeField, Min(0f)] private float godLike = 0.8f;
        [SerializeField, Min(0f)] private float unique = 0.2f;

        internal WeaponRarity Roll(System.Random random)
        {
            double draw = random.NextDouble() * (common + uncommon + rare + epic + legendary + godLike + unique);
            if ((draw -= common) < 0) return WeaponRarity.Common;
            if ((draw -= uncommon) < 0) return WeaponRarity.Uncommon;
            if ((draw -= rare) < 0) return WeaponRarity.Rare;
            if ((draw -= epic) < 0) return WeaponRarity.Epic;
            if ((draw -= legendary) < 0) return WeaponRarity.Legendary;
            if ((draw -= godLike) < 0) return WeaponRarity.GodLike;
            return unique > 0f ? WeaponRarity.Unique : WeaponRarity.Common;
        }
    }
}
