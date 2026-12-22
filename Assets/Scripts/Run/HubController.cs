using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    [DefaultExecutionOrder(-100)]
    public sealed class HubController : MonoBehaviour
    {
        [SerializeField] private PlayerController playerPrefab;
        [SerializeField, Min(0.1f)] private float launchHoldSeconds = 2f;
        [SerializeField, Min(0.5f)] private float launchRadius = 1.75f;

        private enum Page { Walking, Party, Join, Loadout, Upgrades, Settings, Online, Exit }
        private readonly struct Station
        {
            internal readonly Page Page;
            internal readonly string Label;
            internal readonly Vector2 Position;
            internal readonly Color Color;
            internal Station(Page page, string label, Vector2 position, Color color)
            { Page = page; Label = label; Position = position; Color = color; }
        }

        private static readonly Station[] Stations =
        {
            new Station(Page.Upgrades, "Permanent upgrades", new Vector2(-7f, 2.8f), new Color(0.94f, 0.73f, 0.32f)),
            new Station(Page.Loadout, "Starting weapon", new Vector2(7f, 2.8f), new Color(0.48f, 0.76f, 1f)),
            new Station(Page.Party, "Local / online party", new Vector2(-7f, -3f), new Color(0.65f, 0.53f, 1f)),
            new Station(Page.Settings, "Settings", new Vector2(7f, -3f), new Color(0.58f, 0.84f, 0.72f))
        };
        private static readonly Vector2 LaunchPosition = new Vector2(0f, 3.5f);
        private static readonly Vector2 TestingPosition = new Vector2(0f, -4f);
        private static readonly Color[] PlayerColors = { new Color(0.34f, 0.9f, 0.81f), new Color(1f, 0.73f, 0.36f) };
        private readonly List<PlayerController> players = new List<PlayerController>(2);
        private readonly List<string> weapons = new List<string>();
        private readonly RunMenu menu = new RunMenu();
        private readonly GameSettingsMenu settings = new GameSettingsMenu();
        private MapGenerationController map;
        private Camera view;
        private TeamReadyGate launch, testing;
        private Page page;
        private int owner;
        private int inside, testingInside;
        private bool loading;
        private int closedFrame = -1;

        private void Awake()
        {
            if (playerPrefab == null)
            {
                Debug.LogError("Hub needs the player prefab.", this);
                enabled = false;
                return;
            }

            view = Camera.main;
            map = gameObject.AddComponent<MapGenerationController>();
            map.GenerateHub();
            launch = new TeamReadyGate(launchHoldSeconds);
            testing = new TeamReadyGate(launchHoldSeconds);
            foreach (IWeapon weapon in playerPrefab.StartingWeaponOptions())
                if (!weapons.Contains(weapon.DisplayName)) weapons.Add(weapon.DisplayName);

            var setup = RunSceneLoader.TakeSetup(gameObject.scene.path);
            if (setup == null) AddPlayer(null, null);
            else foreach (var selection in setup.Players) AddPlayer(selection.Device, selection.StartingWeapon);

            foreach (var station in Stations) MakeRing(station.Label, station.Position, 1.35f, station.Color);
            MakeRing("Standard run gate", LaunchPosition, launchRadius, new Color(0.34f, 0.92f, 0.82f));
            MakeRing("Testing area gate", TestingPosition, launchRadius, new Color(0.9f, 0.51f, 0.48f));
            FitCamera();
        }

        private void FitCamera()
        {
            view.orthographicSize = Mathf.Max(8.5f, 12.2f / Mathf.Max(0.1f, view.aspect));
            view.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void MakeRing(string label, Vector2 center, float radius, Color color)
        {
            const int segments = 48;
            var root = new GameObject(label).transform;
            root.SetParent(transform, false);
            for (int i = 0; i < segments; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / segments;
                Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                SpriteRenderer edge = SquareVisual.Create(root, "Edge", center + outward * radius,
                    new Vector2(radius * 2f * Mathf.PI / segments * 1.1f, 0.065f), color, -1);
                edge.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
            }
        }

        private void AddPlayer(Gamepad device, string weapon)
        {
            if (players.Count >= 2) return;
            players.Add(CreatePlayer(players.Count, device, weapon, new Vector2(players.Count == 0 ? -1f : 1f, -0.6f)));
            ResetGates();
        }

        private PlayerController CreatePlayer(int slot, Gamepad device, string weapon, Vector2 position)
        {
            var player = Instantiate(playerPrefab, position, Quaternion.identity, transform);
            player.name = $"Player {slot + 1}";
            // No conductor, weapons simulation, rewards or run state exist in the hub.
            player.Initialize(map, null, null, view, device, PlayerColors[slot], weapon);
            player.HubInputBlocked = page != Page.Walking;
            return player;
        }

        private void ReplacePlayer(int slot, string weapon)
        {
            var old = players[slot];
            players[slot] = CreatePlayer(slot, old.AssignedGamepad, weapon, old.transform.position);
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }

        private void Update()
        {
            if (loading) return;
            FitCamera();
            ReconnectDevices();
            if (closedFrame == Time.frameCount) return;
            if (page != Page.Walking)
            {
                ReadMenu();
                return;
            }

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                owner = 0;
                Open(Page.Exit);
                return;
            }

            for (int slot = 0; slot < players.Count; slot++)
            {
                var player = players[slot];
                if (player.DeviceDisconnected) continue;
                if (player.AssignedGamepad?.startButton.wasPressedThisFrame == true)
                {
                    owner = slot;
                    Open(Page.Exit);
                    return;
                }
                bool interact = player.UsesKeyboard ? Keyboard.current?.gKey.wasPressedThisFrame == true
                    : player.AssignedGamepad.buttonSouth.wasPressedThisFrame;
                if (!interact) continue;
                foreach (var station in Stations)
                    if (Vector2.Distance(player.transform.position, station.Position) <= 1.5f)
                    {
                        owner = slot;
                        Open(station.Page);
                        return;
                    }
            }
        }

        private void LateUpdate()
        {
            if (loading || page != Page.Walking || closedFrame == Time.frameCount) return;
            inside = CountInside(LaunchPosition);
            testingInside = CountInside(TestingPosition);
            if (launch.Tick(players.Count, inside, Time.deltaTime))
                EnterScene(RunSceneLoader.StandardArena);
            else if (testing.Tick(players.Count, testingInside, Time.deltaTime))
                EnterScene(RunSceneLoader.TestingScene);
        }

        private int CountInside(Vector2 position)
        {
            int count = 0;
            foreach (var player in players)
                if (!player.DeviceDisconnected && Vector2.Distance(player.transform.position, position) <= launchRadius)
                    count++;
            return count;
        }

        private void ResetGates()
        {
            launch?.Reset();
            testing?.Reset();
            inside = testingInside = 0;
        }

        private void EnterScene(string destination)
        {
            var setup = new RunSetup.Player[players.Count];
            for (int i = 0; i < players.Count; i++)
                setup[i] = new RunSetup.Player(players[i].AssignedGamepad, players[i].StartingWeaponName);
            loading = RunSceneLoader.Load(destination, new RunSetup(setup));
            if (!loading) ResetGates();
        }

        private void ReconnectDevices()
        {
            if (!players.Exists(p => p.UsesKeyboard) && Keyboard.current?.enterKey.wasPressedThisFrame == true)
            {
                var disconnected = players.Find(p => p.DeviceDisconnected);
                if (disconnected != null)
                {
                    disconnected.Rebind(null);
                    closedFrame = Time.frameCount;
                    ResetGates();
                    return;
                }
            }
            foreach (var pad in Gamepad.all)
            {
                if (!pad.startButton.wasPressedThisFrame || players.Exists(p => p.Uses(pad))) continue;
                var disconnected = players.Find(p => p.DeviceDisconnected);
                if (disconnected != null)
                {
                    disconnected.Rebind(pad);
                    // Prevent the reconnect press from also opening/confirming a menu.
                    closedFrame = Time.frameCount;
                    ResetGates();
                    return;
                }
            }
        }

        private void Open(Page next)
        {
            page = next;
            ResetGates();
            inside = 0;
            foreach (var player in players) player.HubInputBlocked = true;
            switch (next)
            {
                case Page.Party:
                    menu.Show("Party", players.Count == 1 ? "Join Player 2" : "Remove Player 2", "Online multiplayer", "Back");
                    break;
                case Page.Join:
                    menu.Show("Join Player 2", "Back");
                    menu.Footer = players.Exists(p => p.UsesKeyboard) ? "Press A / Start on an unused gamepad."
                        : "Enter on keyboard or A / Start on another gamepad.";
                    break;
                case Page.Loadout:
                    var choices = new List<string>(weapons) { "Back" };
                    menu.Show($"Player {owner + 1}: {players[owner].StartingWeaponName}", choices.ToArray());
                    break;
                case Page.Upgrades:
                    var upgrades = new List<string>();
                    for (int i = 0; i < GlobalProgression.StatNames.Length; i++)
                    {
                        int rank = GlobalProgression.Rank(i);
                        upgrades.Add($"{GlobalProgression.StatNames[i]} | {rank}/5 | {(rank == 5 ? "Max" : GlobalProgression.Cost(i) + " gold")}");
                    }
                    upgrades.Add("Back");
                    menu.Show($"Permanent upgrades | {GlobalProgression.Gold} gold", upgrades.ToArray());
                    break;
                case Page.Settings:
                    settings.Show();
                    break;
                case Page.Online:
                    menu.Show("Online multiplayer", "Invite friends (coming soon)", "Back");
                    menu.Disable(0);
                    break;
                case Page.Exit:
                    menu.Show("Hub", "Resume", "Return to title");
                    break;
            }
        }

        private void Close()
        {
            page = Page.Walking;
            closedFrame = Time.frameCount;
            ResetGates();
            foreach (var player in players) player.HubInputBlocked = false;
        }

        private bool Accepts(Gamepad device) => players[owner].AssignedGamepad == device;
        private void ReadMenu()
        {
            if (closedFrame == Time.frameCount) return;
            // The initiating player owns the interaction; an assigned connected
            // teammate can recover a menu if the owner disconnects.
            if (players[owner].DeviceDisconnected)
            {
                int available = players.FindIndex(p => !p.DeviceDisconnected);
                if (available < 0) return;
                owner = available;
                Close();
                return;
            }
            if (page == Page.Settings)
            {
                if (settings.ReadBack()) Close();
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                players[owner].AssignedGamepad?.buttonEast.wasPressedThisFrame == true)
            {
                Close();
                return;
            }
            if (page == Page.Join)
            {
                if (!players.Exists(p => p.UsesKeyboard) && Keyboard.current?.enterKey.wasPressedThisFrame == true)
                {
                    AddPlayer(null, null);
                    Close();
                    return;
                }
                foreach (var pad in Gamepad.all)
                    if (!players.Exists(p => p.Uses(pad)) &&
                        (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                    {
                        AddPlayer(pad, null);
                        Close();
                        return;
                    }
            }

            int choice = menu.ReadChoice(out _, acceptsDevice: Accepts);
            if (choice < 0) return;
            switch (page)
            {
                case Page.Party:
                    if (choice == 0 && players.Count == 1) Open(Page.Join);
                    else if (choice == 0)
                    {
                        var removed = players[1];
                        players.RemoveAt(1);
                        removed.gameObject.SetActive(false);
                        Destroy(removed.gameObject);
                        owner = 0;
                        Close();
                    }
                    else if (choice == 1) Open(Page.Online);
                    else Close();
                    break;
                case Page.Loadout:
                    if (choice < weapons.Count) ReplacePlayer(owner, weapons[choice]);
                    Close();
                    break;
                case Page.Upgrades:
                    if (choice == GlobalProgression.StatNames.Length) Close();
                    else
                    {
                        GlobalProgression.Buy(choice);
                        for (int i = 0; i < players.Count; i++) ReplacePlayer(i, players[i].StartingWeaponName);
                        Open(Page.Upgrades);
                    }
                    break;
                case Page.Exit:
                    if (choice == 1) loading = RunSceneLoader.Load(RunSceneLoader.StartScene);
                    else Close();
                    break;
                case Page.Online:
                    if (choice == 1) Open(Page.Party);
                    break;
                default: Close(); break;
            }
        }

        private Rect WorldLabel(Vector2 position, float width, float height)
        {
            Vector3 point = view.WorldToScreenPoint(position);
            return new Rect(point.x - width * 0.5f, Screen.height - point.y - height * 0.5f, width, height);
        }

        private void DrawGate(Vector2 labelPosition, string label, int occupants, TeamReadyGate gateState, Color color)
        {
            Rect gate = WorldLabel(labelPosition, Mathf.Min(220, Screen.width * 0.3f), 51f);
            GUI.Box(gate, $"{label}  |  {occupants}/{players.Count} ready");
            Rect track = new Rect(gate.x + 9f, gate.y + 29f, gate.width - 18f, 12f);
            GUI.Box(track, GUIContent.none);
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(track.x, track.y, track.width * gateState.Progress, track.height), Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void OnGUI()
        {
            if (view == null || launch == null) return;
            if (page == Page.Settings) { settings.Draw(); return; }
            if (page != Page.Walking) { menu.Draw(); return; }

            GUI.Box(new Rect(12, 12, Mathf.Min(470, Screen.width - 24), 79),
                $"HUB   |   {GlobalProgression.Gold} gold   |   {players.Count} local player(s)\nMove: WASD / left stick   |   Interact: G / A\nStand together in either gate   |   Esc / Start: menu");

            float labelWidth = Mathf.Min(186f, Screen.width * 0.25f);
            foreach (var station in Stations)
                GUI.Box(WorldLabel(station.Position + Vector2.up * 1.65f, labelWidth, 24f), station.Label);

            DrawGate(LaunchPosition + Vector2.up * 2.05f, "Standard run", inside, launch, new Color(0.34f, 0.92f, 0.82f));
            DrawGate(TestingPosition + Vector2.down * 2.05f, "Testing area", testingInside, testing, new Color(0.9f, 0.51f, 0.48f));
            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                GUI.Box(WorldLabel((Vector2)player.transform.position + Vector2.down * 0.7f, 42f, 22f), $"P{i + 1}");
                GUI.Label(new Rect(12, 98 + i * 23, 410, 22),
                    $"P{i + 1}: {player.StartingWeaponName}  |  {(player.DeviceDisconnected ? "Reconnect: Start / unclaimed Enter" : player.UsesKeyboard ? "Keyboard/mouse" : "Gamepad")}");
            }
        }
    }
}