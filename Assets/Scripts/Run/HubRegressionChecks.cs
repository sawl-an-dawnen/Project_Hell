#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectHell
{
    public static class HubRegressionChecks
    {
        [MenuItem("Project Hell/Hub/Run hub regression checks")]
        public static void Run()
        {
            var gate = new TeamReadyGate(2f);
            Check(!gate.Tick(2, 1, 4f) && gate.Progress == 0f, "Partial team must never progress.");
            Check(!gate.Tick(2, 2, 1f) && Mathf.Approximately(gate.Progress, 0.5f), "Both players advance.");
            Check(!gate.Tick(2, 1, 0.1f) && gate.Progress == 0f, "Leaving resets progress.");
            Check(!gate.Tick(2, 2, 1f), "Reentry starts a fresh hold.");
            Check(gate.Tick(2, 2, 1f) && gate.Progress == 1f, "Continuous hold completes.");
            Check(!gate.Tick(2, 2, 4f), "Completion fires only once.");
            gate.Reset();
            Check(!gate.Tick(0, 0, 10f), "Empty roster cannot launch.");
            Check(!gate.Tick(1, 1, -1f) && gate.Progress == 0f, "Negative time cannot progress.");
            Check(gate.Tick(1, 1, 2f), "Solo hold completes.");
            gate.Reset();
            Check(!gate.Completed && gate.Progress == 0f, "Reset clears latch and progress.");

            var otherGate = new TeamReadyGate(2f);
            Check(!gate.Tick(2, 1, 2f) && !otherGate.Tick(2, 1, 2f), "Players split across gates must not launch either.");
            Check(SceneUtility.GetBuildIndexByScenePath(RunSceneLoader.TestingScene) >= 0, "Testing ground in build.");

            var layout = ArenaLayout.Hub();
            Check(layout.Width == 23 && layout.Height == 15, "Hub dimensions.");
            for (int x = 0; x < layout.Width; x++)
                for (int y = 0; y < layout.Height; y++)
                    Check(layout.IsFloor(x, y) == (x > 0 && x < layout.Width - 1 && y > 0 && y < layout.Height - 1),
                        "Hub must have open connected floor and solid boundary.");
            Check(SceneUtility.GetBuildIndexByScenePath(RunSceneLoader.StartScene) == 0, "Title first.");
            Check(SceneUtility.GetBuildIndexByScenePath(RunSceneLoader.HubScene) >= 0, "Hub in build.");
            Check(SceneUtility.GetBuildIndexByScenePath(RunSceneLoader.StandardArena) >= 0, "Standard in build.");
            Debug.Log("Hub regression checks passed: team hold, reset, solo, completion latch, floor and build scenes.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif