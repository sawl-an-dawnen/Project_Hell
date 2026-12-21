using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class GameSettingsMenu
    {
        private const string CountdownKey = "ProjectHell.UpgradeResumeCountdown";
        private readonly RunMenu menu = new RunMenu();

        internal static bool CountdownEnabled => PlayerPrefs.GetInt(CountdownKey, 0) != 0;

        internal void Show() => menu.Show("Settings", CountdownLabel(), "Back");

        internal bool ReadBack()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                return true;
            foreach (Gamepad pad in Gamepad.all)
                if (pad.buttonEast.wasPressedThisFrame)
                    return true;

            int choice = menu.ReadChoice(out _);
            if (choice == 1)
                return true;
            if (choice == 0)
            {
                PlayerPrefs.SetInt(CountdownKey, CountdownEnabled ? 0 : 1);
                PlayerPrefs.Save();
                menu.SetOption(0, CountdownLabel());
            }
            return false;
        }

        internal void Draw() => menu.Draw();

        private static string CountdownLabel() =>
            $"Upgrade resume countdown (3s)  |  {(CountdownEnabled ? "On" : "Off")}";
    }
}
