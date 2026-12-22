#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectHell
{
    public static class WeaponGenerationRegressionChecks
    {
        [MenuItem("Project Hell/Combat/Run weapon generation regression checks")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Run this check outside Play Mode.");
            const string configPath = "Assets/WeaponGenerationConfig.asset";
            Check(AssetDatabase.LoadAssetAtPath<WeaponGenerationConfig>(configPath) != null, "Shared generation config exists");
            foreach (string scene in new[] { "Standard", "TestAndDebug", "TestingGround" })
                Check(Array.IndexOf(AssetDatabase.GetDependencies("Assets/Scenes/" + scene + ".unity"), configPath) >= 0,
                    "Shared config used by " + scene);
            var settings = new WeaponGenerationSettings();
            var weights = new WeaponRarityWeights();
            var rarityRandom = new System.Random(113);
            var counts = new int[7];
            for (int i = 0; i < 100000; i++) counts[(int)weights.Roll(rarityRandom)]++;
            double[] expected = { .49, .27, .14, .06, .03, .008, .002 };
            for (int i = 0; i < counts.Length; i++)
            {
                Check(counts[i] > 0 && Math.Abs(counts[i] / 100000d - expected[i]) < .01, "Rarity distribution " + i);
                Check(settings.Allowance(25, (WeaponRarity)i) > settings.Allowance(1, (WeaponRarity)i), "Team scaling " + i);
                if (i > 0)
                    Check(settings.Allowance(1, (WeaponRarity)i) > settings.Allowance(1, (WeaponRarity)(i - 1)), "Rarity allowance " + i);
            }
            Check(settings.Allowance(int.MaxValue, WeaponRarity.Unique) == 120, "Bounded high-level budget");
            Check(settings.Allowance(1, WeaponRarity.Common, 2) == 5, "Weapon-specific base allowance");
            int one = 0, three = 0;
            var options = new WeaponRollOptions();
            options.Int(WeaponRollStat.Count, 3, () => three, v => three = v, 1, 1);
            options.Int(WeaponRollStat.Damage, 1, () => one, v => one = v, 1, 1);
            int spent = options.Spend(new System.Random(1), settings, 6);
            Check(spent == 4 && one == 1 && three == 1, "No spending past caps and exact costs");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Check(prefab != null, "Player prefab");
            var root = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var player = root.GetComponent<PlayerController>();
                var fields = new SerializedObject(player);
                var starter = (MonoBehaviour)fields.FindProperty("startingWeapon").objectReferenceValue;
                var catalogProperty = fields.FindProperty("weaponCatalog");
                var catalog = new MonoBehaviour[catalogProperty.arraySize];
                for (int i = 0; i < catalog.Length; i++)
                    catalog[i] = (MonoBehaviour)catalogProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                var loadout = new WeaponLoadout();
                loadout.Initialize(starter, catalog);
                var names = new HashSet<string>();
                foreach (var weapon in WeaponLoadout.StartingOptions(starter, catalog))
                {
                    if (!names.Add(weapon.DisplayName)) continue;
                    var baseEntry = loadout.CreateTestWeapon(weapon.DisplayName, root, null, new System.Random(5));
                    string baseline = Snapshot(baseEntry);
                    Check(baseEntry.Spent == 0 && baseEntry.Allowance == 0 && baseEntry.Level == 1, "Unrolled base");
                    var outcomes = new HashSet<string>();
                    for (int seed = 0; seed < 7; seed++)
                    {
                        var rarity = (WeaponRarity)seed;
                        var rolled = loadout.CreateTestWeapon(weapon.DisplayName, root, rarity, new System.Random(42), 25, settings);
                        var repeat = loadout.CreateTestWeapon(weapon.DisplayName, root, rarity, new System.Random(42), 25, settings);
                        string snapshot = Snapshot(rolled);
                        Check(snapshot == Snapshot(repeat), "Seed reproducibility " + weapon.DisplayName);
                        Check(!ReferenceEquals(rolled.Weapon, repeat.Weapon) && !ReferenceEquals(rolled.Profile, repeat.Profile), "Independent copies");
                        Check(rolled.GenerationLevel == 25 && rolled.Level == 25 && rolled.Rarity == rarity, "Stored metadata");
                        Check(rolled.Spent > 0 && rolled.Spent <= rolled.Allowance, "Budget accounting " + weapon.DisplayName);
                        Check(rolled.Profile.Mode == baseEntry.Profile.Mode && rolled.Weapon.Cooldown >= 0.08f, "Compatible fire profile");
                        CheckInactiveProfile(baseEntry.Profile, rolled.Profile);
                        if (rolled.Weapon is SeekingWeapon seeker) Check(seeker.Range == ((IRangedWeapon)baseEntry.Weapon).Range, "No seeker range roll");
                        outcomes.Add(snapshot);
                        var original = loadout.Swap(rolled, 0);
                        Check(ReferenceEquals(loadout.Swap(original, 0), rolled) && Snapshot(rolled) == snapshot, "Swap preserves stats");
                        int initialLevel = rolled.Level, initialSpent = rolled.Spent;
                        if (rolled.Improve(new System.Random(99), settings))
                            Check(rolled.Level == initialLevel + 1 && rolled.Spent > initialSpent &&
                                rolled.Spent <= rolled.Allowance, "Paid level upgrade");
                        Check(Snapshot(repeat) == snapshot, "Upgrade does not mutate other hand");
                        UnityEngine.Object.DestroyImmediate((MonoBehaviour)rolled.Weapon);
                        UnityEngine.Object.DestroyImmediate((MonoBehaviour)repeat.Weapon);
                    }
                    Check(outcomes.Count > 1 && Snapshot(baseEntry) == baseline, "Distinct builds; base unchanged");
                    var distinctSeeds = new HashSet<string>();
                    for (int seed = 0; seed < 8; seed++)
                    {
                        var roll = loadout.CreateTestWeapon(weapon.DisplayName, root, WeaponRarity.Epic, new System.Random(seed), 25, settings);
                        distinctSeeds.Add(Snapshot(roll));
                        UnityEngine.Object.DestroyImmediate((MonoBehaviour)roll.Weapon);
                    }
                    Check(distinctSeeds.Count > 1, "Same level/rarity different seeds " + weapon.DisplayName);
                    var high = loadout.CreateTestWeapon(weapon.DisplayName, root, WeaponRarity.Unique, new System.Random(77), 100, settings);
                    Check(high.Allowance == 120 && high.Spent <= high.Allowance, "High level generation cap");
                    CheckStatCaps(high);
                    UnityEngine.Object.DestroyImmediate((MonoBehaviour)high.Weapon);
                    UnityEngine.Object.DestroyImmediate((MonoBehaviour)baseEntry.Weapon);
                }
                Check(names.Count == 10, "All ten catalog weapons");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("Weapon generation regression checks passed: rarity frequencies, allowance and caps, all ten weapon types, seed reproducibility, variety, fire profiles, independent instances, swaps and upgrades.");
        }

        private static string Snapshot(WeaponLoadout.Entry entry) =>
            JsonUtility.ToJson((MonoBehaviour)entry.Weapon) + "|" + entry.Level + "|" + entry.GenerationLevel + "|" + entry.Spent + "|" + entry.Allowance;

        private static void CheckInactiveProfile(WeaponFireProfile original, WeaponFireProfile rolled)
        {
            if (original.Mode != WeaponFireProfile.Kind.Magazine)
                Check(original.MagazineSize == rolled.MagazineSize && original.ReloadSeconds == rolled.ReloadSeconds, "Unused magazine stats");
            if (original.Mode != WeaponFireProfile.Kind.Overheat)
                Check(original.SecondsToOverheat == rolled.SecondsToOverheat && original.OverheatLockout == rolled.OverheatLockout &&
                    original.PassiveCoolingSeconds == rolled.PassiveCoolingSeconds, "Unused heat stats");
        }

        private static void CheckStatCaps(WeaponLoadout.Entry entry)
        {
            var fields = new SerializedObject((MonoBehaviour)entry.Weapon);
            Check(fields.FindProperty("damage").intValue <= 500, "Damage cap");
            Check(entry.Weapon.Cooldown >= 0.08f, "Interval floor");
            Check(fields.FindProperty("critical.chance").floatValue <= 0.75001f &&
                fields.FindProperty("critical.multiplier").floatValue <= 5.00001f, "Critical caps");
            Check(entry.Profile.MagazineSize <= 60 && entry.Profile.SecondsToOverheat <= 12f &&
                entry.Profile.ReloadSeconds >= 0.2f && entry.Profile.OverheatLockout >= 0.2f &&
                entry.Profile.PassiveCoolingSeconds >= 0.2f, "Profile bounds");
            if (entry.Weapon is ProjectileWeapon)
                Check(fields.FindProperty("projectileCount").intValue <= 5 &&
                    fields.FindProperty("splitProjectiles").intValue <= 8, "Projectile counts");
            if (entry.Weapon is TracerWeapon)
                Check(fields.FindProperty("rays").intValue <= 7, "Ray count");
            if (entry.Weapon is ChainLightningWeapon)
                Check(fields.FindProperty("jumps").intValue <= 10 &&
                    fields.FindProperty("jumpRadius").floatValue <= 8f, "Lightning jump caps");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
