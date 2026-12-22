using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    [DefaultExecutionOrder(-100)]
    public sealed class TestingGroundController : MonoBehaviour
    {
        [SerializeField] private PlayerController playerPrefab;
        [SerializeField] private MapGenerationController map;
        [SerializeField] private LevelConductor conductor;
        [SerializeField] private WeaponCombat combat;

        private enum Page { Playing, Tools, Hand, Weapon, Rarity, RollLevel, StockWeapon, StockRarity, Enemy, Behavior, Count, Stats }
        private static readonly Color[] PlayerColors = { new Color(0.34f, 0.9f, 0.81f), new Color(1f, 0.73f, 0.36f) };
        private static readonly int[] Counts = { 1, 5, 20 };
        private static readonly string[] Rarities = { "Base (unrolled)", "Common", "Uncommon", "Rare", "Epic", "Legendary", "God Like", "Unique", "Random rarity", "Back" };
        private static readonly int[] RollLevels = { 1, 10, 25, 50, 100 };
        private readonly List<PlayerController> players = new List<PlayerController>(2);
        private readonly List<string> weapons = new List<string>();
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly RunMenu menu = new RunMenu();
        private readonly RunStatsPanel stats = new RunStatsPanel();
        private readonly RunHud weaponHud = new RunHud();
        private readonly System.Random rolls = new System.Random(42);
        private Page page;
        private Camera view;
        private int owner, hand;
        private string selectedWeapon;
        private EnemyController selectedEnemy;
        private bool stationary;
        private string status = "Open Testing tools to equip weapons or spawn targets.";
        private bool loading, resumePending, showPerformance;
        private float? savedTimeScale;
        private float measurementSeconds;
        private PerformanceCapture capture;

        private void Awake()
        {
            if (playerPrefab == null || map == null || conductor == null || combat == null)
            {
                Debug.LogError("Testing ground scene references are incomplete.", this);
                enabled = false;
                return;
            }

            view = Camera.main;
            map.GenerateTestingGround();
            combat.Initialize(map, conductor);
            conductor.InitializeTesting(map, players, combat);
            var setup = RunSceneLoader.TakeSetup(gameObject.scene.path);
            if (setup == null) AddPlayer(null, null);
            else foreach (var player in setup.Players) AddPlayer(player.Device, player.StartingWeapon);

            foreach (IWeapon weapon in playerPrefab.StartingWeaponOptions())
                if (!weapons.Contains(weapon.DisplayName)) weapons.Add(weapon.DisplayName);
            foreach (var enemy in conductor.TestingCatalog()) enemies.Add(enemy);
            view.GetComponent<PlayerCamera>().Initialize(map, players);
        }

        private void AddPlayer(Gamepad device, string weapon)
        {
            if (players.Count >= 2) return;
            Vector2 position = map.PlayerStart(players.Count);
            var player = Instantiate(playerPrefab, position, Quaternion.identity, transform);
            player.name = $"Player {players.Count + 1}";
            player.Initialize(map, combat, conductor, view, device, PlayerColors[players.Count], weapon);
            players.Add(player);
        }

        private void Update()
        {
            if (loading) return;
            if (resumePending) { resumePending = false; Resume(); }
            ReadCapture();
            if (TryReconnect()) return;

            if (page != Page.Playing)
            {
                ReadMenu();
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (player.DeviceDisconnected) continue;
                bool open = player.UsesKeyboard
                    ? Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                      Keyboard.current?.f2Key.wasPressedThisFrame == true ||
                      (Mouse.current?.leftButton.wasPressedThisFrame == true &&
                       ToolButton().Contains(RunMenu.ScreenPointer(Mouse.current)))
                    : player.AssignedGamepad.startButton.wasPressedThisFrame;
                if (open)
                {
                    owner = i;
                    Pause();
                    Open(Page.Tools);
                    return;
                }
            }
            measurementSeconds += Time.deltaTime;
        }

        private bool TryReconnect()
        {
            var missing = players.Find(p => p.DeviceDisconnected);
            if (missing == null) return false;
            if (!players.Exists(p => p.UsesKeyboard) && Keyboard.current?.enterKey.wasPressedThisFrame == true)
            {
                missing.Rebind(null);
                return true;
            }
            foreach (var pad in Gamepad.all)
                if (!players.Exists(p => p.Uses(pad)) && pad.startButton.wasPressedThisFrame)
                {
                    missing.Rebind(pad);
                    return true;
                }
            return false;
        }

        private void Pause()
        {
            savedTimeScale ??= Time.timeScale;
            Time.timeScale = 0f;
            conductor.Paused = true;
            foreach (var player in players) player.StopTestWeapons();
        }

        private void Resume()
        {
            if (!savedTimeScale.HasValue) return;
            Time.timeScale = savedTimeScale.Value;
            savedTimeScale = null;
            conductor.Paused = false;
        }

        private void Close()
        {
            page = Page.Playing;
            // Do not dash/fire using the same button press that confirmed the menu.
            resumePending = true;
        }

        private void Open(Page next)
        {
            page = next;
            switch (next)
            {
                case Page.Tools:
                    menu.Show($"Testing tools | P{owner + 1}", $"Set weapon level: {conductor.TestWeaponLevel}", "Spawn weapon",
                        "Equip weapon directly", "Clear ground weapons", "Spawn enemy", "Clear enemies / effects",
                        "Restore team health", $"Invulnerability: {(conductor.TestInvulnerable ? "On" : "Off")}",
                        "Inspect stats", "Reset damage meter", "Reset testing room", "Return to hub", "Resume");
                    break;
                case Page.Hand:
                    menu.Show($"P{owner + 1}: select hand", "Left hand", "Right hand", "Back");
                    break;
                case Page.Weapon:
                    var names = new List<string>(weapons) { "Back" };
                    menu.Show("Select weapon", names.ToArray());
                    break;
                case Page.Rarity:
                    menu.Show("Select base or rolled rarity", Rarities);
                    menu.Footer = $"Rolled weapons use level {conductor.TestWeaponLevel}.";
                    break;
                case Page.RollLevel:
                    menu.Show($"Weapon generation level: {conductor.TestWeaponLevel}", "Level 1", "Level 10", "Level 25", "Level 50", "Level 100",
                        "+1 level", "-1 level", "+10 levels", "-10 levels", "Done");
                    menu.Footer = "Applies to new rolls, not actual team XP.";
                    break;
                case Page.StockWeapon:
                    var stockNames = new List<string>(weapons) { "Back" };
                    menu.Show($"Select weapon to spawn | Lv {conductor.TestWeaponLevel}", stockNames.ToArray());
                    break;
                case Page.StockRarity:
                    menu.Show($"{selectedWeapon} | Lv {conductor.TestWeaponLevel}", "Random rarity", "Common", "Uncommon", "Rare", "Epic", "Legendary", "God Like", "Unique", "Back");
                    menu.Footer = "Replaces all ground weapons.";
                    break;
                case Page.Enemy:
                    var catalog = new List<string>();
                    foreach (var prefab in enemies) catalog.Add(prefab.name);
                    catalog.Add("Back");
                    menu.Show("Select enemy", catalog.ToArray());
                    break;
                case Page.Behavior:
                    menu.Show(selectedEnemy.name, "Stationary target", "Fully active enemy", "Back");
                    break;
                case Page.Count:
                    menu.Show("Spawn quantity", "1 enemy", "5 enemies", "20 enemies", "Back");
                    break;
                case Page.Stats:
                    stats.Capture(players, conductor, map.Seed);
                    menu.Show("Testing stats", "Back");
                    break;
            }
        }

        private void Back()
        {
            switch (page)
            {
                case Page.Tools: Close(); break;
                case Page.Weapon: Open(Page.Hand); break;
                case Page.Rarity: Open(Page.Weapon); break;
                case Page.RollLevel: Open(Page.Tools); break;
                case Page.StockRarity: Open(Page.StockWeapon); break;
                case Page.Behavior: Open(Page.Enemy); break;
                case Page.Count: Open(Page.Behavior); break;
                default: Open(Page.Tools); break;
            }
        }

        private void ReadMenu()
        {
            if (players[owner].DeviceDisconnected)
            {
                int connected = players.FindIndex(p => !p.DeviceDisconnected);
                if (connected < 0) return;
                owner = connected;
                Open(Page.Tools);
                return;
            }

            var pad = players[owner].AssignedGamepad;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                pad?.buttonEast.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
            {
                Back();
                return;
            }
            if (page == Page.Stats) stats.ReadInput(StatsArea());
            int choice = menu.ReadChoice(out _, page == Page.Stats ? StatsMenuArea() : (Rect?)null, device => device == pad);
            if (choice < 0) return;
            switch (page)
            {
                case Page.Tools:
                    switch (choice)
                    {
                        case 0: Open(Page.RollLevel); break;
                        case 1: Open(Page.StockWeapon); break;
                        case 2: Open(Page.Hand); break;
                        case 3:
                            conductor.ClearTestWeapons();
                            status = "Ground weapons cleared.";
                            Close();
                            break;
                        case 4: Open(Page.Enemy); break;
                        case 5:
                            ClearEffects();
                            conductor.ClearTestEnemies();
                            status = "Testing arena cleared.";
                            Close();
                            break;
                        case 6:
                            foreach (var player in players) player.RestoreTestHealth();
                            status = "Team health restored.";
                            Close();
                            break;
                        case 7:
                            conductor.TestInvulnerable = !conductor.TestInvulnerable;
                            Open(Page.Tools);
                            break;
                        case 8: Open(Page.Stats); break;
                        case 9:
                            conductor.ResetTestMeasurements();
                            measurementSeconds = 0f;
                            status = "Damage meter reset.";
                            Close();
                            break;
                        case 10: Load(RunSceneLoader.TestingScene); break;
                        case 11: Load(RunSceneLoader.HubScene); break;
                        default: Close(); break;
                    }
                    break;
                case Page.Hand:
                    if (choice == 2) Back();
                    else { hand = choice; Open(Page.Weapon); }
                    break;
                case Page.Weapon:
                    if (choice >= weapons.Count) Back();
                    else { selectedWeapon = weapons[choice]; Open(Page.Rarity); }
                    break;
                case Page.Rarity:
                    if (choice == Rarities.Length - 1) { Back(); break; }
                    EquipSelected(choice == 0 ? (WeaponRarity?)null :
                        choice == Rarities.Length - 2 ? conductor.RollRarity(rolls) : (WeaponRarity)(choice - 1));
                    break;
                case Page.RollLevel:
                    if (choice < RollLevels.Length)
                    {
                        conductor.SetTestWeaponLevel(RollLevels[choice]);
                        status = $"Weapon generation level set to {conductor.TestWeaponLevel}.";
                        Back();
                        break;
                    }
                    else if (choice == 5) conductor.SetTestWeaponLevel(conductor.TestWeaponLevel + 1);
                    else if (choice == 6) conductor.SetTestWeaponLevel(conductor.TestWeaponLevel - 1);
                    else if (choice == 7) conductor.SetTestWeaponLevel(conductor.TestWeaponLevel + 10);
                    else if (choice == 8) conductor.SetTestWeaponLevel(conductor.TestWeaponLevel - 10);
                    else { Back(); break; }
                    status = $"Weapon generation level set to {conductor.TestWeaponLevel}.";
                    menu.SetTitle($"Weapon generation level: {conductor.TestWeaponLevel}");
                    break;
                case Page.StockWeapon:
                    if (choice >= weapons.Count) { Back(); break; }
                    selectedWeapon = weapons[choice];
                    Open(Page.StockRarity);
                    break;
                case Page.StockRarity:
                    if (choice == 8) { Back(); break; }
                    var spawned = conductor.SpawnTestWeapon(players[owner], selectedWeapon,
                        choice == 0 ? (WeaponRarity?)null : (WeaponRarity)(choice - 1), rolls);
                    status = spawned != null ? $"Spawned {spawned.Label}. Swap: Q/E or LB/RB." : "Weapon unavailable; ground weapons unchanged.";
                    Close();
                    break;
                case Page.Enemy:
                    if (choice >= enemies.Count) Back();
                    else { selectedEnemy = enemies[choice]; Open(Page.Behavior); }
                    break;
                case Page.Behavior:
                    if (choice == 2) Back();
                    else { stationary = choice == 0; Open(Page.Count); }
                    break;
                case Page.Count:
                    if (choice >= Counts.Length) { Back(); break; }
                    int count = conductor.SpawnTestEnemies(selectedEnemy, players[owner].transform.position, stationary, Counts[choice]);
                    status = $"Spawned {count}/{Counts[choice]} {selectedEnemy.name} ({(stationary ? "stationary" : "active")}).";
                    Close();
                    break;
                case Page.Stats: Back(); break;
            }
        }

        private void EquipSelected(WeaponRarity? rarity)
        {
            ClearEffects();
            bool equipped = players[owner].EquipTestWeapon(selectedWeapon, hand, rarity, rolls);
            status = equipped ? $"P{owner + 1} equipped {players[owner].EquippedEntry(hand).Label}." : "Weapon unavailable.";
            Close();
        }

        private void ClearEffects()
        {
            foreach (var player in players) player.StopTestWeapons();
            combat.ClearArenaEffects();
        }

        private void Load(string scene)
        {
            // Only the original hub starting selections and current assigned devices leave here.
            // Equipped experimental weapons, damage meter and test health stay in the test scene.
            var setup = new RunSetup.Player[players.Count];
            for (int i = 0; i < players.Count; i++)
                setup[i] = new RunSetup.Player(players[i].AssignedGamepad, players[i].StartingWeaponName);
            loading = RunSceneLoader.Load(scene, new RunSetup(setup));
            if (!loading) status = $"Could not load {scene}.";
        }

        private void ReadCapture()
        {
            var keyboard = Keyboard.current;
            if (keyboard?.f3Key.wasPressedThisFrame == true) showPerformance = !showPerformance;
            if (keyboard?.f4Key.wasPressedThisFrame == true)
            {
                capture ??= new PerformanceCapture();
                capture.Toggle(gameObject.scene.name);
                return;
            }
            if (capture?.Active == true)
                capture.Record(page == Page.Playing ? PerformanceCapture.Phase.Combat : PerformanceCapture.Phase.Menu,
                    map.Seed, 0, 1, players.Count, conductor.Enemies.Count, combat.ProjectileCount, 0, combat.SlowFieldCount, conductor.DroppedWeaponCount,
                    keyboard?.f8Key.wasPressedThisFrame == true);
        }

        private void OnDisable() => Resume();
        private void OnDestroy() => capture?.Stop();

        private static Rect ToolButton() => new Rect(Screen.width - 166f, 12f, 154f, 32f);
        private static Rect StatsMenuArea() => new Rect(12f, 12f, Mathf.Min(220f, Screen.width - 24f), 0f);
        private static Rect StatsArea() => Screen.width >= 700f
            ? new Rect(244f, 12f, Mathf.Min(850f, Screen.width - 256f), Screen.height - 24f)
            : new Rect(12f, 130f, Screen.width - 24f, Screen.height - 142f);

        private void OnGUI()
        {
            if (view == null) return;
            if (page != Page.Playing)
            {
                if (page == Page.Stats)
                {
                    menu.Draw(StatsMenuArea());
                    stats.Draw(StatsArea());
                }
                else menu.Draw();
                return;
            }

            GUI.Box(ToolButton(), "Testing tools [F2 / Start]");
            float dps = measurementSeconds > 0f ? conductor.TestDamage / measurementSeconds : 0f;
            float width = Mathf.Min(490f, Screen.width - 24f);
            GUI.Box(new Rect(12f, 12f, width, 116f),
                $"TESTING GROUND | No run rewards\nWeapon roll level: {conductor.TestWeaponLevel}  |  Ground weapons: {conductor.DroppedWeaponCount}\nEnemies: {conductor.Enemies.Count}  |  Kills: {conductor.TestKills}  |  Damage: {conductor.TestDamage}  |  Crits: {conductor.TestCriticalHits}\n" +
                $"Average DPS since reset: {dps:0.0}  |  Invulnerability: {(conductor.TestInvulnerable ? "On" : "Off")}\n{status}");

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                float cardWidth = Mathf.Min(440f, (Screen.width - 36f) / players.Count);
                GUI.Box(new Rect(12f + i * (cardWidth + 12f), Screen.height - 70f, cardWidth, 58f),
                    $"P{i + 1}  |  HP {player.Health}/{player.MaxHealth}  |  {player.AimStatus}  |  {player.Condition}\n" +
                    $"L: {player.EquippedEntry(0)?.Label}  |  R: {player.EquippedEntry(1)?.Label}" +
                    (player.DeviceDisconnected ? "\nReconnect: Start / unclaimed Enter" : ""));
            }
            foreach (var enemy in conductor.Enemies)
            {
                Vector3 screen = view.WorldToScreenPoint(enemy.transform.position);
                GUI.Box(new Rect(screen.x - 45f, Screen.height - screen.y - 27f, 90f, 20f), $"{enemy.Health}/{enemy.MaxHealth} HP");
            }
            foreach (var drop in conductor.TestGroundWeapons())
            {
                Vector3 screen = view.WorldToScreenPoint(drop.Position);
                if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height) continue;
                GUI.Box(new Rect(screen.x - 75f, Screen.height - screen.y - 46f, 150f, 38f),
                    $"{drop.Entry.Weapon.DisplayName}\n{drop.Entry.RarityName} | Lv {drop.Entry.Level}");
            }
            conductor.DrawWeaponComparisons(view, weaponHud);
            if (players.Exists(p => p.UsesKeyboard && p.CanFight) && Mouse.current != null)
            {
                Vector2 pointer = RunMenu.ScreenPointer(Mouse.current);
                if (!ToolButton().Contains(pointer))
                {
                    GUI.DrawTexture(new Rect(pointer.x - 10f, pointer.y - 1f, 6f, 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pointer.x + 4f, pointer.y - 1f, 6f, 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pointer.x - 1f, pointer.y - 10f, 2f, 6f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pointer.x - 1f, pointer.y + 4f, 2f, 6f), Texture2D.whiteTexture);
                }
            }
            if (showPerformance)
                GUI.Box(new Rect(Screen.width - 220f, 50f, 208f, 55f),
                    $"Frame: {Time.unscaledDeltaTime * 1000f:0.0} ms\nProjectiles: {combat.ProjectileCount} | Fields: {combat.SlowFieldCount}");
            if (capture != null && !string.IsNullOrEmpty(capture.Status))
                GUI.Box(new Rect(Screen.width - 340f, 111f, 330f, 25f), capture.Status);
        }
    }
}
