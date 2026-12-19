using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    [DefaultExecutionOrder(-100)]
    public sealed class LevelController : MonoBehaviour
    {
        private const int MaxLocalPlayers = 2;
        private enum MenuMode { Playing, Paused, Results }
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
        private readonly RunStatsPanel stats = new RunStatsPanel();
        private readonly RunHud hud = new RunHud();
        private Camera arenaCamera;
        private ExperiencePickups pickups;
        private UpgradeSelection upgrades;
        private int selectedThroughLevel = 1;
        private float? previousTimeScale;
        private bool selectionInProgress;
        private bool weaponRewardSelection;
        private bool keyboardClaimed;
        private bool allowLateJoin;
        private MenuMode menuMode;
        private int menuClosedFrame = -1;
        private float manualPauseStarted;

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
            if (menuMode != MenuMode.Playing)
            {
                UpdateMenu();
                return;
            }

            if (conductor.Ended)
            {
                menuMode = MenuMode.Results;
                menu.Show(conductor.Result, "Restart", "Start menu");
                PauseRun();
                stats.Capture(players, conductor, map.Seed);
                return;
            }

            if (PausePressed())
            {
                menuMode = MenuMode.Paused;
                manualPauseStarted = Time.unscaledTime;
                menu.Show("Paused", "Resume", "Restart", "Start menu");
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
            for (int slot = 0; slot < players.Count; slot++)
                players[slot].UpdateLoadoutPointer(LoadoutArea(slot));
        }

        private void LateUpdate()
        {
            if (menuMode != MenuMode.Playing || menuClosedFrame == Time.frameCount)
                return;
            if (conductor.Ended || conductor.RunIsComplete || !players.Exists(player => player.CanFight))
            {
                ResumeRun();
                return;
            }

            TeamProgression progression = conductor.Progression;
            if (selectionInProgress)
            {
                PauseRun();
                if (!upgrades.ProcessChoices())
                    return;
                selectionInProgress = false;
                if (!weaponRewardSelection)
                    selectedThroughLevel++;
            }
            else
            {
                pickups.Update(players, progression, Time.deltaTime);
            }

            weaponRewardSelection = conductor.TakeWeaponReward();
            if (!weaponRewardSelection && selectedThroughLevel >= progression.Level)
            {
                ResumeRun();
                return;
            }

            PauseRun();
            selectionInProgress = true;
            int nextLevel = selectedThroughLevel + 1;
            upgrades.Begin(nextLevel, players, weaponRewardSelection, conductor.CanOfferWeaponUpgrades(nextLevel));
        }

        private bool PausePressed()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                return true;
            foreach (PlayerController player in players)
                if (player.AssignedGamepad?.startButton.wasPressedThisFrame == true)
                    return true;

            Mouse mouse = Mouse.current;
            return mouse?.leftButton.wasPressedThisFrame == true && PauseButton().Contains(LoadoutMenu.ScreenPointer(mouse));
        }

        private void UpdateMenu()
        {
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

            stats.ReadInput(StatsArea());
            int choice = menu.ReadChoice(out _, MenuArea());
            if (choice < 0)
                return;

            switch (menuMode)
            {
                case MenuMode.Paused:
                    if (choice == 0)
                        CloseMenu();
                    else if (choice == 1)
                        Restart();
                    else
                        RunSceneLoader.Load(RunSceneLoader.StartScene);
                    break;
                case MenuMode.Results:
                    if (choice == 0)
                        Restart();
                    else
                        RunSceneLoader.Load(RunSceneLoader.StartScene);
                    break;
            }
        }

        private void CloseMenu()
        {
            if (menuMode == MenuMode.Paused && selectionInProgress)
                upgrades.DelayDeadline(Time.unscaledTime - manualPauseStarted);
            menuMode = MenuMode.Playing;
            menuClosedFrame = Time.frameCount;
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

        private void OnGUI()
        {
            if (menuMode != MenuMode.Playing)
            {
                menu.Draw(MenuArea());
                stats.Draw(StatsArea());
                return;
            }

            GUI.Box(PauseButton(), "Pause");
            GUILayout.BeginArea(new Rect(10, 10, 480, 200), GUI.skin.box);
            GUILayout.Label($"Seed {map.Seed}   |   {conductor.Status}");
            if (allowLateJoin && players.Count < MaxLocalPlayers)
                GUILayout.Label(players[0].UsesKeyboard && !keyboardClaimed
                    ? "Keyboard / mouse or gamepad Start for P1"
                    : players[0].UsesKeyboard ? "Gamepad Start joins P2" : "Gamepad Start or keyboard Enter joins P2");
            if (!string.IsNullOrEmpty(conductor.Objective))
                GUILayout.Label(conductor.Objective);
            if (!string.IsNullOrEmpty(conductor.WeaponObjective))
                GUILayout.Label(conductor.WeaponObjective);
            if (!string.IsNullOrEmpty(conductor.BossStatus))
                GUILayout.Label(conductor.BossStatus);
            GUILayout.EndArea();
            hud.Draw(players, conductor.Progression);
            if (!conductor.Paused)
            {
                bool cacheArrowDrawn = hud.DrawObjectiveArrow(arenaCamera, conductor.WeaponTarget, 0f);
                hud.DrawObjectiveArrow(arenaCamera, conductor.BonusTarget, cacheArrowDrawn ? 52f : 0f);
            }
            if (conductor.Paused)
                upgrades.Draw();
            else
            {
                for (int slot = 0; slot < players.Count; slot++)
                    if (players[slot].LoadoutOpen)
                        players[slot].DrawLoadout(LoadoutArea(slot));
            }
        }

        private static Rect LoadoutArea(int slot)
        {
            float width = Mathf.Min(370f, (Screen.width - 30f) * 0.5f);
            return new Rect(10f + slot * (width + 10f),
                Mathf.Clamp(Screen.height - RunHud.BottomHeight - 206f, 0f, 210f), width, 198f);
        }

        private static Rect PauseButton() => new Rect(Screen.width - 90f, 10f, 80f, 30f);

        private static Rect MenuArea()
        {
            float width = Screen.width < 700 ? Mathf.Min(370f, Screen.width - 24f) : 240f;
            return new Rect(12f, 12f, width, 0f);
        }

        private static Rect StatsArea()
        {
            bool narrow = Screen.width < 700;
            float x = narrow ? 12f : MenuArea().xMax + 12f;
            float y = narrow ? 205f : 12f;
            return new Rect(x, y, Mathf.Min(850f, Screen.width - x - 12f), Screen.height - y - 12f);
        }
    }
}
