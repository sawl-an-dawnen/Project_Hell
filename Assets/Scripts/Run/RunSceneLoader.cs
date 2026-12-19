using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ProjectHell
{
    internal static class RunSceneLoader
    {
        internal const string StartScene = "Assets/Scenes/StartMenu.unity";
        private static string pendingScene;
        private static RunSetup pendingSetup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            pendingScene = null;
            pendingSetup = null;
        }

        internal static RunSetup TakeSetup(string scene)
        {
            RunSetup setup = pendingScene == scene ? pendingSetup : null;
            Reset();
            return setup;
        }

        internal static bool Load(string path, RunSetup setup = null)
        {
            int buildIndex = SceneUtility.GetBuildIndexByScenePath(path);
            if (buildIndex < 0)
            {
                Debug.LogWarning($"Add {path} to the build scene list before opening it from the menu.");
                return false;
            }

            pendingScene = setup == null ? null : path;
            pendingSetup = setup;
            SceneManager.LoadScene(buildIndex);
            return true;
        }
    }

    internal sealed class RunSetup
    {
        internal readonly struct Player
        {
            public Gamepad Device { get; }
            public string StartingWeapon { get; }

            public Player(Gamepad device, string startingWeapon)
            {
                Device = device;
                StartingWeapon = startingWeapon;
            }
        }

        public Player[] Players { get; }
        public bool AllowLateJoin { get; }

        public RunSetup(Player[] players, bool allowLateJoin = false)
        {
            Players = players;
            AllowLateJoin = allowLateJoin;
        }
    }
}
