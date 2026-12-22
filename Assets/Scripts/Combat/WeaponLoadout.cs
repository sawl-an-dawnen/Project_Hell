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
            internal WeaponFireState FireState { get; private set; }
            public int Level { get; private set; } = 1;
            internal int GenerationLevel { get; private set; } = 1;
            internal int Allowance { get; private set; }
            internal int Spent { get; private set; }
            public string Label => $"{Weapon.DisplayName} · {RarityName} · Lv {Level}";

            public Entry(IWeapon weapon)
            {
                Weapon = weapon;
                Profile = (weapon as IWeaponFireProfile)?.FireProfile ?? new WeaponFireProfile();
                FireState = new WeaponFireState(Profile);
            }

            internal void Generate(System.Random random, WeaponGenerationSettings settings,
                WeaponRarity rarity, int level)
            {
                Rarity = rarity;
                GenerationLevel = Level = Mathf.Max(1, level);
                Allowance = settings.Allowance(GenerationLevel, rarity, Profile.ExtraRollAllowance);
                Spent = WeaponGeneration.Spend(Weapon, random, settings, Allowance);
                // The initial magazine/heat state must reflect the generated profile.
                FireState = new WeaponFireState(Profile);
            }

            internal bool Improve(System.Random random, WeaponGenerationSettings settings)
            {
                if (Level == int.MaxValue) return false;
                int allowance = settings.UpgradeAllowance;
                int spent = WeaponGeneration.Spend(Weapon, random, settings, allowance);
                if (spent == 0) return false;
                Allowance += allowance;
                Spent += spent;
                Level++;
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
            int level, WeaponGenerationSettings settings, ISet<string> excludedNames = null)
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
            entry.Generate(random, settings, rarity, level);
            return entry;
        }

        internal Entry CreateTestWeapon(string name, GameObject owner, WeaponRarity? rarity, System.Random random,
            int level = 1, WeaponGenerationSettings settings = null)
        {
            foreach (var source in catalog)
            {
                if (((IWeapon)source).DisplayName != name) continue;
                Entry entry = CreateInstance(source, owner);
                if (rarity.HasValue)
                    entry.Generate(random, settings ?? new WeaponGenerationSettings(), rarity.Value, level);
                return entry;
            }
            return null;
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
