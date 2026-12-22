using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Profiling;

namespace ProjectHell
{
    [DefaultExecutionOrder(-100)]
    public sealed class LevelController : MonoBehaviour
    {
        private const int MaxLocalPlayers = 2;
        private const float ResumeCountdownSeconds = 3f;
        private enum MenuMode { Playing, Paused, Settings, Results }
        private static readonly Color[] PlayerColors =
        {
            new Color(0.34f, 0.9f, 0.81f), new Color(1f, 0.73f, 0.36f)
        };

        [SerializeField] private PlayerController playerPrefab;
        [SerializeField] private MapGenerationController map;
        [SerializeField] private LevelConductor conductor;
        [SerializeField] private WeaponCombat combat;
        [SerializeField] private bool randomSeed;

        private readonly List<PlayerController> players = new List<PlayerController>();
        private readonly RunMenu menu = new RunMenu();
        private readonly GameSettingsMenu settings = new GameSettingsMenu();
        private readonly RunStatsPanel controls = new RunStatsPanel();
        private bool showingControls;
        private readonly RunStatsPanel stats = new RunStatsPanel();
        private readonly RunHud hud = new RunHud();
        private Camera arenaCamera;
        private ExperiencePickups pickups;
        private UpgradeSelection upgrades;
        private int selectedThroughLevel = 1;
        private float? previousTimeScale;
        private bool selectionInProgress;
        private bool keyboardClaimed;
        private bool allowLateJoin;
        private MenuMode menuMode;
        private int menuClosedFrame = -1;
        private float manualPauseStarted;
        private float resumeAt = -1f;
        private bool showPerformance;
        private PerformanceCapture performanceCapture;
        private float performanceSeconds;
        private int performanceFrames;
        private float worstFrame;
        private string performanceText = "Collecting frame samples...";
        private int hudTextFrame = -1;
        private string hudStatus, hudObjective, hudBoss;
        private static readonly ProfilerMarker HudMarker = new ProfilerMarker("ProjectHell.HUD.OnGUI");

        private void Awake()
        {
            arenaCamera = Camera.main;
            arenaCamera.backgroundColor = new Color(0.055f, 0.066f, 0.09f);
            RunSetup setup = RunSceneLoader.TakeSetup(gameObject.scene.path);
            allowLateJoin = setup == null || setup.AllowLateJoin;

            map.Generate(randomSeed ? UnityEngine.Random.Range(0, int.MaxValue) : (int?)null);
            combat.Initialize(map, conductor);
            if (setup == null)
                AddPlayer(null, 0);
            else
                for (int slot = 0; slot < setup.Players.Length; slot++)
                    AddPlayer(setup.Players[slot].Device, slot, setup.Players[slot].StartingWeapon);
            keyboardClaimed = setup != null && players[0].UsesKeyboard;
            pickups = new ExperiencePickups(transform, map);
            upgrades = new UpgradeSelection(map.Seed);
            conductor.Initialize(map, players, pickups, combat);
            arenaCamera.GetComponent<PlayerCamera>().Initialize(map, players);
        }

        private void Update()
        {
            UpdatePerformanceCapture();
            UpdatePerformanceOverlay();
            if (menuMode != MenuMode.Playing)
            {
                UpdateMenu();
                return;
            }

            if (conductor.Ended)
            {
                menuMode = MenuMode.Results;
                menu.Show(conductor.Result, "Restart", "Return to hub");
                PauseRun();
                stats.Capture(players, conductor, map.Seed);
                return;
            }

            if (PausePressed())
            {
                menuMode = MenuMode.Paused;
                manualPauseStarted = Time.unscaledTime;
                showingControls = false;
                menu.Show("Paused", "Resume", "Controls", "Settings", "Restart", "Return to hub");
                controls.CaptureControls();
                PauseRun();
                stats.Capture(players, conductor, map.Seed);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (players[0].UsesKeyboard &&
                (keyboard?.anyKey.isPressed == true || mouse?.leftButton.isPressed == true || mouse?.rightButton.isPressed == true))
                keyboardClaimed = true;

            if (allowLateJoin && !conductor.Paused && players.Count < MaxLocalPlayers && !players[0].UsesKeyboard &&
                keyboard?.enterKey.wasPressedThisFrame == true)
                AddPlayer(null, players.Count);

            foreach (Gamepad pad in Gamepad.all)
            {
                if (!pad.startButton.wasPressedThisFrame || players.Exists(player => player.Uses(pad)))
                    continue;

                int disconnected = players.FindIndex(player => player.DeviceDisconnected);
                if (disconnected >= 0)
                    players[disconnected].Rebind(pad);
                else if (allowLateJoin && !conductor.Paused && players[0].UsesKeyboard && !keyboardClaimed)
                    players[0].Rebind(pad);
                else if (allowLateJoin && !conductor.Paused && players.Count < MaxLocalPlayers)
                    AddPlayer(pad, players.Count);
            }

            if (conductor.CanSkipLootBreak)
            {
                if (players.Exists(player => player.CanFight &&
                    (player.UsesKeyboard ? keyboard?.nKey.wasPressedThisFrame == true :
                        player.AssignedGamepad?.selectButton.wasPressedThisFrame == true)))
                    conductor.StartNextWaveEarly();
            }
        }

        private void LateUpdate()
        {
            if (menuMode != MenuMode.Playing || menuClosedFrame == Time.frameCount)
                return;
            if (conductor.Ended || !players.Exists(player => player.CanFight))
            {
                ResumeRun();
                return;
            }

            if (resumeAt >= 0f)
            {
                if (GameSettingsMenu.CountdownEnabled && Time.unscaledTime < resumeAt)
                    return;
                resumeAt = -1f;
                ResumeRun();
                return;
            }

            TeamProgression progression = conductor.Progression;
            bool completedSelection = selectionInProgress;
            if (selectionInProgress)
            {
                PauseRun();
                if (!upgrades.ProcessChoices())
                    return;
                selectionInProgress = false;
                selectedThroughLevel++;
            }
            else
            {
                pickups.Update(players, progression, Time.deltaTime);
            }

            if (selectedThroughLevel >= progression.Level)
            {
                if (completedSelection && GameSettingsMenu.CountdownEnabled)
                    resumeAt = Time.unscaledTime + ResumeCountdownSeconds;
                else
                {
                    if (conductor.UpdatePortals())
                        arenaCamera.GetComponent<PlayerCamera>().Initialize(map, players);
                    ResumeRun();
                }
                return;
            }

            PauseRun();
            selectionInProgress = true;
            int nextLevel = selectedThroughLevel + 1;
            upgrades.Begin(nextLevel, players);
        }

        private bool PausePressed()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                return true;
            foreach (PlayerController player in players)
                if (player.AssignedGamepad?.startButton.wasPressedThisFrame == true)
                    return true;

            Mouse mouse = Mouse.current;
            return mouse?.leftButton.wasPressedThisFrame == true && PauseButton().Contains(RunMenu.ScreenPointer(mouse));
        }

        private void UpdateMenu()
        {
            if (menuMode == MenuMode.Settings)
            {
                if (players.Exists(player => player.AssignedGamepad?.startButton.wasPressedThisFrame == true) ||
                    settings.ReadBack())
                    menuMode = MenuMode.Paused;
                return;
            }

            if (menuMode == MenuMode.Paused && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                CloseMenu();
                return;
            }
            if (menuMode == MenuMode.Paused)
                foreach (PlayerController player in players)
                    if (player.AssignedGamepad?.startButton.wasPressedThisFrame == true)
                    {
                        CloseMenu();
                        return;
                    }

            ActivePanel.ReadInput(StatsArea());
            int choice = menu.ReadChoice(out _, MenuArea());
            if (choice < 0)
                return;

            switch (menuMode)
            {
                case MenuMode.Paused:
                    if (choice == 0)
                        CloseMenu();
                    else if (choice == 1)
                    {
                        showingControls = !showingControls;
                        menu.SetOption(1, showingControls ? "Run stats" : "Controls");
                    }
                    else if (choice == 2)
                    {
                        settings.Show();
                        menuMode = MenuMode.Settings;
                    }
                    else if (choice == 3)
                        Restart();
                    else
                        ReturnToHub();
                    break;
                case MenuMode.Results:
                    if (choice == 0)
                        Restart();
                    else
                        ReturnToHub();
                    break;
            }
        }

        private void CloseMenu()
        {
            if (menuMode == MenuMode.Paused && selectionInProgress)
                upgrades.DelayDeadline(Time.unscaledTime - manualPauseStarted);
            if (menuMode == MenuMode.Paused && resumeAt >= 0f)
                resumeAt += Time.unscaledTime - manualPauseStarted;
            menuMode = MenuMode.Playing;
            menuClosedFrame = Time.frameCount;
        }

        private void ReturnToHub()
        {
            var selections = new RunSetup.Player[players.Count];
            for (int slot = 0; slot < players.Count; slot++)
                selections[slot] = new RunSetup.Player(players[slot].AssignedGamepad, players[slot].StartingWeaponName);
            ResumeRun();
            RunSceneLoader.Load(RunSceneLoader.HubScene, new RunSetup(selections));
        }

        private void Restart()
        {
            var selections = new RunSetup.Player[players.Count];
            for (int slot = 0; slot < players.Count; slot++)
                selections[slot] = new RunSetup.Player(players[slot].AssignedGamepad, players[slot].StartingWeaponName);
            RunSceneLoader.Load(gameObject.scene.path, new RunSetup(selections, allowLateJoin));
        }

        private void PauseRun()
        {
            if (previousTimeScale.HasValue)
                return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            conductor.Paused = true;
        }

        private void OnDisable()
        {
            ResumeRun();
        }

        private void ResumeRun()
        {
            if (!previousTimeScale.HasValue)
                return;
            if (conductor != null)
                conductor.Paused = false;
            Time.timeScale = previousTimeScale.Value;
            previousTimeScale = null;
        }

        private void AddPlayer(Gamepad pad, int slot, string startingWeapon = null)
        {
            PlayerController player = Instantiate(playerPrefab, map.PlayerStart(slot), Quaternion.identity, transform);
            player.name = $"Player {slot + 1}";
            player.Initialize(map, combat, conductor, arenaCamera, pad, PlayerColors[slot], startingWeapon);
            players.Add(player);
        }

        private void UpdatePerformanceOverlay()
        {
            if (Keyboard.current?.f3Key.wasPressedThisFrame == true)
            {
                showPerformance = !showPerformance;
                performanceSeconds = worstFrame = 0f;
                performanceFrames = 0;
                performanceText = "Collecting frame samples...";
            }
            if (!showPerformance)
                return;
            float dt = Time.unscaledDeltaTime;
            performanceSeconds += dt;
            performanceFrames++;
            worstFrame = Mathf.Max(worstFrame, dt);
            if (performanceSeconds < 0.5f)
                return;
            performanceText = $"FPS {performanceFrames / performanceSeconds:0.0} | Frame {1000f * performanceSeconds / performanceFrames:0.00} ms\n" +
                $"Worst {1000f * worstFrame:0.00} ms (sample)\nEnemies {conductor.Enemies.Count} | Projectiles {combat.ProjectileCount}\n" +
                $"Pickups {pickups.Count} | Slow fields {combat.SlowFieldCount}";
            performanceSeconds = worstFrame = 0f;
            performanceFrames = 0;
        }

        private void UpdatePerformanceCapture()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard?.f4Key.wasPressedThisFrame == true)
            {
                performanceCapture ??= new PerformanceCapture();
                performanceCapture.Toggle(gameObject.scene.name);
                return;
            }
            if (performanceCapture?.Active != true) return;
            var phase = conductor.Ended ? PerformanceCapture.Phase.Results :
                menuMode != MenuMode.Playing ? PerformanceCapture.Phase.Menu :
                selectionInProgress ? PerformanceCapture.Phase.Upgrades :
                resumeAt >= 0f ? PerformanceCapture.Phase.Countdown :
                conductor.InHeavenShop ? PerformanceCapture.Phase.Shop :
                conductor.PortalsReady ? PerformanceCapture.Phase.Portals :
                conductor.BetweenWaves ? PerformanceCapture.Phase.LootBreak :
                conductor.WaveInProgress ? PerformanceCapture.Phase.Combat : PerformanceCapture.Phase.PreWave;
            performanceCapture.Record(phase, map.Seed, conductor.CurrentWave, conductor.TeamLevel, players.Count,
                conductor.Enemies.Count, combat.ProjectileCount, pickups.Count, combat.SlowFieldCount,
                conductor.DroppedWeaponCount, keyboard?.f8Key.wasPressedThisFrame == true);
        }

        private void OnDestroy() => performanceCapture?.Stop();

        private void OnGUI()
        {
            using var sample = HudMarker.Auto();
            bool repaint = Event.current.type == EventType.Repaint;
            if (menuMode != MenuMode.Playing)
            {
                menu.Draw(MenuArea());
                ActivePanel.Draw(StatsArea());
                DrawPerformanceOverlay();
                return;
            }

            GUI.Box(PauseButton(), "Pause");
            if (hudTextFrame != Time.frameCount)
            {
                hudTextFrame = Time.frameCount;
                hudStatus = $"Seed {map.Seed}   |   {conductor.Status}";
                hudObjective = conductor.Objective;
                hudBoss = conductor.BossStatus;
            }
            GUILayout.BeginArea(new Rect(10, 10, 480, 200), GUI.skin.box);
            GUILayout.Label(hudStatus);
            if (conductor.BetweenWaves && !conductor.Paused)
                GUILayout.Label(conductor.InHeavenShop ? "Walk up to an offer and press G / A to buy." :
                    conductor.PortalsReady ? "Enter Heaven to shop or Hell for boosted loot." :
                    "Collect loot and use Q / E or LB / RB to swap nearby weapons.");
            if (allowLateJoin && players.Count < MaxLocalPlayers)
                GUILayout.Label(players[0].UsesKeyboard && !keyboardClaimed
                    ? "Keyboard / mouse or gamepad Start for P1"
                    : players[0].UsesKeyboard ? "Gamepad Start joins P2" : "Gamepad Start or keyboard Enter joins P2");
            if (!conductor.PortalsReady && !conductor.InHeavenShop && !string.IsNullOrEmpty(hudObjective))
                GUILayout.Label(hudObjective);
            if (!string.IsNullOrEmpty(hudBoss))
                GUILayout.Label(hudBoss);
            GUILayout.EndArea();
            hud.Draw(players, conductor.Progression);
            if (!conductor.Paused)
            {
                conductor.DrawWeaponComparisons(arenaCamera, hud);
                if (conductor.PortalsReady)
                {
                    DrawRoutePortal(conductor.HeavenTarget);
                    DrawRoutePortal(conductor.HellTarget, 48f);
                }
                else if (conductor.InHeavenShop)
                    conductor.DrawHeavenShop(arenaCamera, hud);
                else
                    hud.DrawObjectiveArrow(arenaCamera, conductor.BonusTarget, 0f);
            }
            if (selectionInProgress)
                upgrades.Draw();
            else if (resumeAt >= 0f)
                GUI.Box(new Rect((Screen.width - 210f) * 0.5f, (Screen.height - 42f) * 0.5f, 210f, 42f),
                    $"Action resumes in {Mathf.CeilToInt(Mathf.Max(0f, resumeAt - Time.unscaledTime))}");
            else if (!conductor.Paused && repaint)
            {
                for (int slot = 0; slot < players.Count; slot++)
                {
                    PlayerController player = players[slot];
                    if (player.CanFight && player.UsesKeyboard && Mouse.current != null)
                    {
                        Vector2 pointer = RunMenu.ScreenPointer(Mouse.current);
                        if (!PauseButton().Contains(pointer) &&
                            (!conductor.CanSkipLootBreak || !ContinueButton().Contains(pointer)))
                            DrawReticle(pointer);
                    }
                }
            }

            if (conductor.CanSkipLootBreak)
            {
                string action = conductor.FinalLootBreak ? "Finish run" : "Start next round";
                if (GUI.Button(ContinueButton(), $"{action}   [N / View]"))
                    conductor.StartNextWaveEarly();
            }
            DrawPerformanceOverlay();
        }

        private void DrawPerformanceOverlay()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (showPerformance)
                GUI.Box(new Rect(Mathf.Max(10f, Screen.width - 270f), 100f, 260f, 88f), performanceText);
            if (performanceCapture != null && !string.IsNullOrEmpty(performanceCapture.Status))
                GUI.Box(new Rect(Mathf.Max(10f, Screen.width - 340f), showPerformance ? 194f : 100f, 330f, 26f),
                    performanceCapture.Status);
        }

        private RunStatsPanel ActivePanel => menuMode == MenuMode.Paused && showingControls ? controls : stats;

        private void DrawRoutePortal(ObjectiveMarker marker, float inset = 0f)
        {
            if (hud.DrawObjectiveArrow(arenaCamera, marker, inset))
                return;
            Vector3 screen = arenaCamera.WorldToScreenPoint(marker.Position);
            GUI.Box(new Rect(screen.x - 50f, Screen.height - screen.y - 42f, 100f, 24f), marker.Label);
        }

        private static void DrawReticle(Vector2 pointer)
        {
            GUI.DrawTexture(new Rect(pointer.x - 10f, pointer.y - 1f, 6f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pointer.x + 4f, pointer.y - 1f, 6f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pointer.x - 1f, pointer.y - 10f, 2f, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pointer.x - 1f, pointer.y + 4f, 2f, 6f), Texture2D.whiteTexture);
        }

        private static Rect PauseButton() => new Rect(Screen.width - 90f, 10f, 80f, 30f);

        private static Rect ContinueButton()
        {
            float width = Mathf.Min(245f, Screen.width - 20f);
            return new Rect(Screen.width - width - 10f, 48f, width, 32f);
        }

        private static Rect MenuArea()
        {
            float width = Screen.width < 700 ? Mathf.Min(370f, Screen.width - 24f) : 240f;
            return new Rect(12f, 12f, width, 0f);
        }

        private Rect StatsArea()
        {
            bool narrow = Screen.width < 700;
            float x = narrow ? 12f : MenuArea().xMax + 12f;
            float y = narrow ? menu.Bottom(MenuArea()) + 6f : 12f;
            return new Rect(x, y, Mathf.Min(850f, Screen.width - x - 12f), Screen.height - y - 12f);
        }
    }
}
