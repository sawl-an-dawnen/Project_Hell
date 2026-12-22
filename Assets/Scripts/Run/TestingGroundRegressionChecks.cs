#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectHell
{
    public static class TestingGroundRegressionChecks
    {
        [MenuItem("Project Hell/Testing/Run testing ground regression checks")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Run this check outside Play Mode.");
            Check(SceneUtility.GetBuildIndexByScenePath(RunSceneLoader.TestingScene) >= 0, "Testing ground is in build.");
            var layout = ArenaLayout.TestingGround();
            Check(layout.Width == 41 && layout.Height == 29 && layout.IsFloor(20, 14) &&
                !layout.IsFloor(0, 14), "Testing layout open floor and solid boundary.");

            // Preview scene keeps the user's working scene untouched.
            var scene = EditorSceneManager.OpenPreviewScene(RunSceneLoader.TestingScene);
            try
            {
                TestingGroundController controller = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent(out TestingGroundController found)) controller = found;
                Check(controller != null, "Testing controller exists.");
                var serialized = new SerializedObject(controller);
                var conductor = (LevelConductor)serialized.FindProperty("conductor").objectReferenceValue;
                var playerPrefab = (PlayerController)serialized.FindProperty("playerPrefab").objectReferenceValue;
                var map = (MapGenerationController)serialized.FindProperty("map").objectReferenceValue;
                var combat = (WeaponCombat)serialized.FindProperty("combat").objectReferenceValue;
                Check(conductor != null && playerPrefab != null && map != null && combat != null, "Scene references.");
                Check(controller.GetComponent<LevelController>() == null, "No normal run controller in testing scene.");
                var catalog = new HashSet<EnemyController>(conductor.TestingCatalog());
                int actual = 0;
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (asset != null && asset.TryGetComponent(out EnemyController enemy))
                    { actual++; Check(catalog.Contains(enemy), $"Missing test enemy: {enemy.name}"); }
                }
                Check(catalog.Count == actual && actual > 0, "Every enemy prefab is present once.");

                var player = UnityEngine.Object.Instantiate(playerPrefab, controller.transform);
                var playerFields = new SerializedObject(player);
                var starter = playerFields.FindProperty("startingWeapon").objectReferenceValue as MonoBehaviour;
                var array = playerFields.FindProperty("weaponCatalog");
                var weaponCatalog = new MonoBehaviour[array.arraySize];
                for (int i = 0; i < array.arraySize; i++) weaponCatalog[i] = array.GetArrayElementAtIndex(i).objectReferenceValue as MonoBehaviour;
                var loadout = new WeaponLoadout();
                loadout.Initialize(starter, weaponCatalog);
                var rng = new System.Random(42);
                var names = new HashSet<string>();
                foreach (var weapon in player.StartingWeaponOptions())
                {
                    if (!names.Add(weapon.DisplayName)) continue;
                    var left = loadout.CreateTestWeapon(weapon.DisplayName, player.gameObject, null, rng);
                    var right = loadout.CreateTestWeapon(weapon.DisplayName, player.gameObject, WeaponRarity.Unique, rng);
                    Check(left != null && right != null && !ReferenceEquals(left.Weapon, right.Weapon) &&
                        left.Weapon.DisplayName == weapon.DisplayName && right.Rarity == WeaponRarity.Unique, "Independent test copies.");
                }
                Check(names.Count > 0, "Weapon catalog not empty.");

                int before = GlobalProgression.Gold;
                map.GenerateTestingGround();
                combat.Initialize(map, conductor);
                conductor.InitializeTesting(map, Array.Empty<PlayerController>(), combat);
                foreach (var enemy in catalog)
                    Check(conductor.SpawnTestEnemies(enemy, Vector2.zero, true, 1) == 1, "Spawn " + enemy.name);
                Check(conductor.Enemies.Count == actual && conductor.TestingMode && !conductor.WaveInProgress,
                    "Test spawns registered without starting a normal wave.");
                foreach (var enemy in conductor.Enemies)
                    Check(enemy.isActiveAndEnabled, "Stationary targets must still be combat eligible.");
                var target = conductor.Enemies[0];
                Check(combat.NearestEnemy(target.transform.position) == target, "Stationary target is targetable.");
                foreach (var enemy in conductor.Enemies)
                    if (enemy.Health > 1)
                    {
                        enemy.TakeDamage(1);
                        Check(conductor.TestDamage == 1, "Damage meter records applied damage.");
                        break;
                    }
                Check(GlobalProgression.Gold == before && conductor.TeamLevel == 1 && conductor.DroppedWeaponCount == 0,
                    "Nonlethal test hits do not grant progression.");
                conductor.InitializeTesting(map, new[] { player }, combat);
                player.transform.position = map.PlayerStart(0);
                player.Initialize(map, combat, conductor, null, null, Color.white, null);
                var original = player.EquippedEntry(0);
                var originalRight = player.EquippedEntry(1);
                conductor.SetTestWeaponLevel(25);
                WeaponLoadout.Entry first = null;
                foreach (string name in names)
                {
                    var previous = first?.Weapon as MonoBehaviour;
                    first = conductor.SpawnTestWeapon(player, name, WeaponRarity.Rare, rng);
                    Check(first != null && first.Weapon.DisplayName == name && conductor.DroppedWeaponCount == 1,
                        "Only the selected catalog type was spawned.");
                    Check(previous == null, "Previous ground weapon component removed.");
                    Check(first.GenerationLevel == 25 && first.Rarity == WeaponRarity.Rare && first.Spent > 0,
                        "Room level and rarity applied.");
                    Check(ReferenceEquals(player.EquippedEntry(0), original) &&
                        ReferenceEquals(player.EquippedEntry(1), originalRight), "Both equipped weapons unaffected.");
                }
                Check(first != null, "At least one catalog weapon spawned.");
                Check(conductor.SpawnTestWeapon(player, "Nonexistent weapon", null, rng) == null &&
                    conductor.DroppedWeaponCount == 1, "Failed roll preserves ground stock.");
                foreach (var drop in conductor.TestGroundWeapons())
                {
                    Check(ReferenceEquals(drop.Entry, first), "Last selected weapon is the only drop.");
                    player.transform.position = drop.Position;
                }
                Check(conductor.PickUpWeapon(player, 0) && ReferenceEquals(player.EquippedEntry(0), first),
                    "Testing uses real pickup and swap.");
                Check(conductor.DroppedWeaponCount == 1 && !ReferenceEquals(original, first), "Swap leaves replaced weapon.");
                conductor.SetTestWeaponLevel(50);
                var next = conductor.SpawnTestWeapon(player, first.Weapon.DisplayName, null, rng);
                Check(next != null && conductor.DroppedWeaponCount == 1 &&
                    (original.Weapon as MonoBehaviour) == null, "New roll removes the swapped-out weapon.");
                foreach (var drop in conductor.TestGroundWeapons())
                    Check(ReferenceEquals(drop.Entry, next) && drop.Entry.GenerationLevel == 50, "New roll uses updated level.");
                Check(ReferenceEquals(player.EquippedEntry(0), first) && first.GenerationLevel == 25, "Equipped roll unaffected.");
                conductor.ClearTestWeapons();
                Check(conductor.DroppedWeaponCount == 0 && GlobalProgression.Gold == before && conductor.TeamLevel == 1,
                    "Clear stock without progression.");
                Debug.Log($"Testing ground regression checks passed: {actual} enemy prefabs, {names.Count} weapon types, independent test copies, stationary targeting and scene/layout configuration.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
