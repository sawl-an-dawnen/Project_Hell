#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace ProjectHell
{
    public static class DamageRegressionChecks
    {
        [MenuItem("Project Hell/Combat/Run damage regression checks")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Run damage regression checks outside Play Mode.");

            Check(DamageRules.BasePlayerHealth == 100, "Base health scale");
            Check(DamageRules.AfterDamage(100, 10) == 90, "Normal damage");
            Check(DamageRules.AfterDamage(5, 20) == 0, "Overkill clamps health");
            Check(DamageRules.AfterHealing(90, 100, 30) == 100, "Healing clamps to max");
            Check(DamageRules.AfterHealing(30, 100, DamageRules.ShopHeal) == 60, "Shop healing scale");
            Check(DamageRules.AfterHealing(90, 110, DamageRules.HealthPerRank) == 100, "Health upgrade heals increased maximum");

            Check(DamageRules.CanTakeDamage(10, true, false, false, 2f, 2f), "Protection expires at equality");
            Check(!DamageRules.CanTakeDamage(10, true, false, false, 2f, 2.7f), "Second simultaneous hit blocked");
            Check(!DamageRules.CanTakeDamage(10, true, true, false, 3f, 2.7f), "Dash remains protected after hit timer expires");
            Check(!DamageRules.CanTakeDamage(10, true, false, true, 3f, 2.7f), "Testing invulnerability");
            Check(!DamageRules.CanTakeDamage(10, false, false, false, 3f, 2.7f), "Eliminated cannot take damage");
            Check(!DamageRules.CanTakeDamage(0, true, false, false, 3f, 2.7f), "Zero damage does not trigger protection");

            var normal = CriticalProfile.Standard;
            Check(normal.Resolve(10, 0.099, out bool crit) == 20 && crit, "Critical below threshold");
            Check(normal.Resolve(10, 0.101, out crit) == 10 && !crit, "Noncritical above threshold");
            Check(new CriticalProfile(0, 2).Resolve(10, 0, out crit) == 10 && !crit, "Zero chance");
            Check(new CriticalProfile(1, 2).Resolve(10, 0.9999, out crit) == 20 && crit, "Guaranteed critical");
            Check(new CriticalProfile(1, 1.5f).Resolve(5, 0, out crit) == 8 && crit, "Fractional multiplier rounding");
            Check(new CriticalProfile(1, 2).Resolve(int.MaxValue, 0, out crit) == int.MaxValue, "Critical overflow clamp");

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Check(playerPrefab != null, "Player prefab exists");
            var playerFields = new SerializedObject(playerPrefab.GetComponent<PlayerController>());
            Check(playerFields.FindProperty("maxHealth").intValue == 100, "Serialized player HP");
            foreach (var weapon in playerPrefab.GetComponent<PlayerController>().StartingWeaponOptions())
            {
                var fields = new SerializedObject((MonoBehaviour)weapon);
                Check(fields.FindProperty("damage").intValue >= 10, "Scaled weapon damage: " + weapon.DisplayName);
                var profile = fields.FindProperty("critical");
                Check(profile != null && Mathf.Approximately(profile.FindPropertyRelative("chance").floatValue, 0.1f) &&
                    Mathf.Approximately(profile.FindPropertyRelative("multiplier").floatValue, 2f), "Serialized critical profile");
            }

            var root = new GameObject("Damage regression checks");
            try
            {
                var map = root.AddComponent<MapGenerationController>();
                var combat = root.AddComponent<WeaponCombat>();
                var conductor = root.AddComponent<LevelConductor>();
                map.GenerateTestingGround();
                combat.Initialize(map, conductor);
                conductor.InitializeTesting(map, Array.Empty<PlayerController>(), combat);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Brute.prefab").GetComponent<EnemyController>();
                Check(conductor.SpawnTestEnemies(prefab, Vector2.zero, true, 1) == 1, "Test target spawned");
                var enemy = conductor.Enemies[0];
                enemy.transform.position = new Vector2(3, 0);
                combat.UpdateEnemyPosition(enemy);
                Check(enemy.MaxHealth == 160 && enemy.Health == 160, "Scaled enemy HP");
                var forcedCritical = new CriticalProfile(1f, 2f);
                var noCritical = new CriticalProfile(0f, 2f);
                combat.ResolveShot(Vector2.zero, Vector2.right, 6f, 10, out _, critical: forcedCritical);
                Check(enemy.Health == 140 && conductor.TestCriticalHits == 1, "Hitscan and projectile hit resolver critical");
                combat.DamageArea(enemy.transform.position, 1f, 10, forcedCritical);
                Check(enemy.Health == 120 && conductor.TestCriticalHits == 2, "Area critical per victim");
                combat.ChainLightning(Vector2.zero, Vector2.right, 6f, 2f, 0, 10, Color.white, noCritical);
                Check(enemy.Health == 110 && conductor.TestCriticalHits == 2, "Chain noncritical");
                combat.DealEnemyDamage(enemy, 10, forcedCritical);
                Check(enemy.Health == 90 && conductor.TestDamage == 70 && conductor.TestCriticalHits == 3, "Direct seeking hit and applied meter");
                conductor.ResetTestMeasurements();
                Check(conductor.TestDamage == 0 && conductor.TestCriticalHits == 0, "Meter reset");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }

            Debug.Log("Damage regression checks passed: scale, healing, hit protection and dash, critical math/serialized profiles, hitscan/area/chain/direct hits and testing meter.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif