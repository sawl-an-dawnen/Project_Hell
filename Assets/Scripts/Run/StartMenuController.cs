using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    public sealed class StartMenuController : MonoBehaviour
    {
        private enum Page { Mode, Join, Weapon, Online, Settings, PermanentStats }

        [SerializeField] private PlayerController playerPrefab;

        private readonly RunMenu menu = new RunMenu();
        private readonly GameSettingsMenu settings = new GameSettingsMenu();
        private readonly Gamepad[] devices = new Gamepad[2];
        private readonly string[] selectedWeapons = new string[2];
        private readonly List<string> weaponNames = new List<string>();
        private Page page;
        private int playerCount;
        private int weaponPlayer;
        private bool loading;

        private void Awake()
        {
            if (playerPrefab != null)
                foreach (IWeapon weapon in playerPrefab.StartingWeaponOptions())
                    if (!weaponNames.Contains(weapon.DisplayName))
                        weaponNames.Add(weapon.DisplayName);

            if (weaponNames.Count == 0)
            {
                Debug.LogError("Assign a player prefab with a starting weapon to the start menu.", this);
                enabled = false;
                return;
            }

            ShowMode();
        }

        private void Update()
        {
            if (loading)
                return;

            if (page == Page.Settings)
            {
                if (settings.ReadBack())
                    ShowMode();
                return;
            }

            if (page != Page.Mode && BackPressed())
            {
                Back();
                return;
            }

            if (page == Page.Join && TryJoinCouch())
            {
                ShowWeapons(0);
                return;
            }

            int choice = menu.ReadChoice(out Gamepad device, acceptsDevice: AcceptsDevice);
            if (choice < 0)
                return;

            switch (page)
            {
                case Page.Mode:
                    if (choice == 4)
                    {
                        ShowPermanentStats();
                        return;
                    }
                    if (choice == 3)
                    {
                        page = Page.Settings;
                        settings.Show();
                        return;
                    }
                    if (choice == 2)
                    {
                        page = Page.Online;
                        menu.Show("Online multiplayer lobby", "Invite friends (coming soon)", "Back");
                        menu.Disable(0);
                        menu.Footer = "Online play is not connected yet.";
                        return;
                    }

                    devices[0] = device;
                    devices[1] = null;
                    playerCount = choice == 0 ? 1 : 2;
                    if (playerCount == 2)
                        ShowJoin();
                    else
                        ShowWeapons(0);
                    break;
                case Page.PermanentStats:
                    if (choice == GlobalProgression.StatNames.Length)
                        ShowMode();
                    else
                    {
                        GlobalProgression.Buy(choice);
                        ShowPermanentStats();
                    }
                    break;
                case Page.Join:
                case Page.Online:
                    Back();
                    break;
                case Page.Weapon:
                    if (choice == weaponNames.Count)
                    {
                        Back();
                        break;
                    }

                    selectedWeapons[weaponPlayer] = weaponNames[choice];
                    if (weaponPlayer + 1 < playerCount)
                        ShowWeapons(weaponPlayer + 1);
                    else
                        StartRun();
                    break;
            }
        }

        private bool AcceptsDevice(Gamepad device)
        {
            if (page == Page.Mode || page == Page.Online || page == Page.PermanentStats)
                return true;

            int slot = page == Page.Weapon ? weaponPlayer : 0;
            return device == devices[slot];
        }

        private bool BackPressed()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                return true;
            foreach (Gamepad pad in Gamepad.all)
                if (AcceptsDevice(pad) && pad.buttonEast.wasPressedThisFrame)
                    return true;
            return false;
        }

        private bool TryJoinCouch()
        {
            if (devices[0] != null && Keyboard.current?.enterKey.wasPressedThisFrame == true)
            {
                devices[1] = null;
                return true;
            }

            foreach (Gamepad pad in Gamepad.all)
                if (pad != devices[0] && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                {
                    devices[1] = pad;
                    return true;
                }
            return false;
        }

        private void ShowMode()
        {
            page = Page.Mode;
            menu.Show("HEAVEN OR HELL", "Single Player", "Couch Co-op", "Online Multiplayer", "Settings", "Permanent Upgrades");
        }

        private void ShowPermanentStats()
        {
            page = Page.PermanentStats;
            var choices = new List<string>();
            for (int i = 0; i < GlobalProgression.StatNames.Length; i++)
            {
                int rank = GlobalProgression.Rank(i);
                string price = rank >= 5 ? "Max rank" : $"{GlobalProgression.Cost(i)} gold";
                choices.Add($"{GlobalProgression.StatNames[i]} · Rank {rank}/5 · {price}");
            }
            choices.Add("Back");
            menu.Show($"Permanent Upgrades · {GlobalProgression.Gold} gold", choices.ToArray());
        }

        private void ShowJoin()
        {
            page = Page.Join;
            menu.Show("Join Player 2", "Back");
            menu.Footer = devices[0] == null
                ? "Press A or Start on a gamepad to join."
                : "Press Enter or A/Start on another gamepad.";
        }

        private void ShowWeapons(int slot)
        {
            page = Page.Weapon;
            weaponPlayer = slot;
            var options = new List<string>(weaponNames) { "Back" };
            string device = devices[slot] == null ? "Keyboard/mouse" : "Gamepad";
            menu.Show($"Player {slot + 1} starting weapon  |  {device}", options.ToArray());
        }

        private void StartRun()
        {
            var players = new RunSetup.Player[playerCount];
            for (int slot = 0; slot < playerCount; slot++)
                players[slot] = new RunSetup.Player(devices[slot], selectedWeapons[slot]);
            loading = RunSceneLoader.Load(RunSceneLoader.StandardArena, new RunSetup(players));
        }

        private void Back()
        {
            switch (page)
            {
                case Page.Weapon when weaponPlayer > 0:
                    ShowWeapons(weaponPlayer - 1);
                    break;
                case Page.Weapon when playerCount == 2:
                    ShowJoin();
                    break;
                default:
                    ShowMode();
                    break;
            }
        }

        private void OnGUI()
        {
            if (page == Page.Settings)
                settings.Draw();
            else
                menu.Draw();
        }
    }
}
