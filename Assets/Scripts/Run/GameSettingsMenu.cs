using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class GameSettingsMenu
    {
        private const string CountdownKey = "ProjectHell.UpgradeResumeCountdown";
        private const string AimAssistKey = "ProjectHell.AimAssistEnabled";
        private readonly RunMenu menu = new RunMenu();

        internal static bool CountdownEnabled => PlayerPrefs.GetInt(CountdownKey, 0) != 0;
        internal static bool AutoAimEnabled => PlayerPrefs.GetInt(AimAssistKey, 1) != 0;

        internal void Show() => menu.Show("Settings", CountdownLabel(), AimAssistLabel(), "Back");

        internal bool ReadBack()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                return true;
            foreach (Gamepad pad in Gamepad.all)
                if (pad.buttonEast.wasPressedThisFrame)
                    return true;

            int choice = menu.ReadChoice(out _);
            if (choice == 2)
                return true;
            if (choice == 0)
            {
                PlayerPrefs.SetInt(CountdownKey, CountdownEnabled ? 0 : 1);
                PlayerPrefs.Save();
                menu.SetOption(0, CountdownLabel());
            }
            else if (choice == 1)
            {
                PlayerPrefs.SetInt(AimAssistKey, AutoAimEnabled ? 0 : 1);
                PlayerPrefs.Save();
                menu.SetOption(1, AimAssistLabel());
            }
            return false;
        }

        internal void Draw() => menu.Draw();

        private static string CountdownLabel() =>
            $"Upgrade resume countdown (3s)  |  {(CountdownEnabled ? "On" : "Off")}";

        private static string AimAssistLabel() => $"Auto aim  |  {(AutoAimEnabled ? "On" : "Off")}";
    }
}
