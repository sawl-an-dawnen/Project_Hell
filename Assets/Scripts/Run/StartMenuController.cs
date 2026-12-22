using UnityEngine;

namespace ProjectHell
{
    public sealed class StartMenuController : MonoBehaviour
    {
        private readonly RunMenu menu = new RunMenu();
        private bool loading;

        private void Awake() => menu.Show("HEAVENxHELL", "Start");

        private void Update()
        {
            if (!loading && menu.ReadChoice(out var device) == 0)
                loading = RunSceneLoader.Load(RunSceneLoader.HubScene,
                    new RunSetup(new[] { new RunSetup.Player(device, null) }));
        }

        private void OnGUI() => menu.Draw();
    }
}