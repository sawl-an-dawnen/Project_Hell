using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class WeaponLoadout
    {
        private readonly Entry[] equipped = new Entry[2];
        private MonoBehaviour[] catalog = Array.Empty<MonoBehaviour>();

        internal sealed class Entry
        {
            public IWeapon Weapon { get; }
            public WeaponRarity Rarity { get; set; }
            internal string RarityName => Rarity == WeaponRarity.GodLike ? "God Like" : Rarity.ToString();
            internal Color RarityColor => Rarity switch
            {
                WeaponRarity.Uncommon => new Color(0.43f, 0.94f, 0.53f),
                WeaponRarity.Rare => new Color(0.38f, 0.72f, 1f),
                WeaponRarity.Epic => new Color(0.78f, 0.49f, 1f),
                WeaponRarity.Legendary => new Color(1f, 0.66f, 0.28f),
                WeaponRarity.GodLike => new Color(1f, 0.36f, 0.42f),
                WeaponRarity.Unique => new Color(0.38f, 1f, 0.92f),
                _ => new Color(0.86f, 0.88f, 0.92f)
            };
            internal WeaponFireProfile Profile { get; }
            internal WeaponFireState FireState { get; }
            public int Level { get; private set; } = 1;
            public string Label => $"{Weapon.DisplayName} · {RarityName} · Lv {Level}";

            public Entry(IWeapon weapon)
            {
                Weapon = weapon;
                Profile = (weapon as IWeaponFireProfile)?.FireProfile ?? new WeaponFireProfile();
                FireState = new WeaponFireState(Profile);
            }

            internal bool Improve(System.Random random)
            {
                if (!ApplyRandomStat(random))
                    return false;
                Level++;
                return true;
            }

            internal bool ApplyRandomStat(System.Random random)
            {
                if (!(Weapon is IUpgradeableWeapon weapon))
                    return false;
                var options = new List<IUpgrade>();
                foreach (IUpgrade upgrade in weapon.Upgrades)
                    if (upgrade.IsAvailable)
                        options.Add(upgrade);
                if (options.Count == 0)
                    return false;
                options[random.Next(options.Count)].Apply();
                return true;
            }
        }

        internal static IEnumerable<IWeapon> StartingOptions(MonoBehaviour starter, MonoBehaviour[] availableWeapons)
        {
            if (starter is IWeapon defaultWeapon)
                yield return defaultWeapon;
            if (availableWeapons == null)
                yield break;
            foreach (MonoBehaviour candidate in availableWeapons)
                if (candidate != starter && candidate is IWeapon weapon)
                    yield return weapon;
        }

        public void Initialize(MonoBehaviour starter, MonoBehaviour[] availableWeapons, string selectedWeapon = null)
        {
            var options = new List<MonoBehaviour>();
            IWeapon selected = starter as IWeapon;
            foreach (IWeapon weapon in StartingOptions(starter, availableWeapons))
            {
                if (weapon is MonoBehaviour component)
                    options.Add(component);
                if (selected == null || weapon.DisplayName == selectedWeapon)
                    selected = weapon;
            }

            catalog = options.ToArray();
            if (selected == null)
                return;

            // Each hand needs its own cooldown, upgrade state, and sustained visual.
            var source = (MonoBehaviour)selected;
            equipped[0] = CreateInstance(source, source.gameObject);
            equipped[1] = CreateInstance(source, source.gameObject);
        }

        public Entry Equipped(int hand) => equipped[hand];

        internal Entry RollWeapon(System.Random random, GameObject owner, WeaponRarity rarity,
            ISet<string> excludedNames = null)
        {
            if (catalog.Length == 0)
                return null;
            MonoBehaviour source;
            if (excludedNames != null)
            {
                var distinct = new List<MonoBehaviour>();
                foreach (MonoBehaviour candidate in catalog)
                    if (!excludedNames.Contains(((IWeapon)candidate).DisplayName))
                        distinct.Add(candidate);
                source = distinct.Count > 0 ? distinct[random.Next(distinct.Count)] : catalog[random.Next(catalog.Length)];
            }
            else
                source = catalog[random.Next(catalog.Length)];
            Entry entry = CreateInstance(source, owner);
            entry.Rarity = rarity;
            int bonuses = (int)entry.Rarity + 1;
            while (bonuses-- > 0)
                entry.ApplyRandomStat(random);
            return entry;
        }

        private static Entry CreateInstance(MonoBehaviour source, GameObject owner)
        {
            var copy = (MonoBehaviour)owner.AddComponent(source.GetType());
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), copy);
            return new Entry((IWeapon)copy);
        }

        internal Entry Swap(Entry entry, int hand)
        {
            Entry previous = equipped[hand];
            previous?.FireState.CanSustain(false, Time.time);
            if (previous?.Weapon is ISustainedWeapon sustained)
                sustained.StopVisual();
            equipped[hand] = entry;
            return previous;
        }
    }
}
