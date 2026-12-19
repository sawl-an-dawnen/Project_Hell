using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class UpgradeSelection
    {
        internal static readonly (PlayerUpgrade Type, string Label)[] Catalog =
        {
            (PlayerUpgrade.WeaponDamage, "Weapon damage +1"),
            (PlayerUpgrade.FireRate, "Weapon cooldown -10%"),
            (PlayerUpgrade.Movement, "Move speed +10%"),
            (PlayerUpgrade.DashRecovery, "Dash cooldown -10%"),
            (PlayerUpgrade.Health, "Max health +1 and heal 1"),
            (PlayerUpgrade.DashDistance, "Dash distance +10%"),
            (PlayerUpgrade.PickupRange, "Pickup range +1")
        };

        private sealed class Offer
        {
            public PlayerController Player;
            public readonly List<IUpgrade> Choices = new List<IUpgrade>();
            public int Highlight;
            public bool Chosen;
        }

        private readonly System.Random random;
        private readonly List<Offer> offers = new List<Offer>();
        private float deadline;
        private string heading;

        public UpgradeSelection(int seed)
        {
            random = new System.Random(unchecked(seed + 1619));
        }

        public void DelayDeadline(float seconds) => deadline += seconds;

        public void Begin(int newLevel, IReadOnlyList<PlayerController> players, bool weaponReward, bool allowWeaponUpgrades)
        {
            offers.Clear();
            heading = weaponReward ? "Weapon cache reward" : $"Team level {newLevel}";
            deadline = Time.unscaledTime + 15f;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;

                var offer = new Offer { Player = player };
                var eligible = new List<IUpgrade>();
                if (weaponReward)
                {
                    eligible.AddRange(player.AcquisitionOptions());
                    if (eligible.Count > 0 && player.LoadoutFull)
                        offer.Choices.Add(new UpgradeOption("Keep current weapons", () => true, () => { }));
                }
                else
                {
                    foreach (var entry in Catalog)
                        if (player.CanUpgrade(entry.Type))
                            eligible.Add(new UpgradeOption(entry.Label, () => player.CanUpgrade(entry.Type),
                                () => player.ApplyUpgrade(entry.Type)));
                    if (allowWeaponUpgrades)
                    {
                        var weaponOptions = new List<IUpgrade>(player.EquippedUpgrades());
                        AddRandomChoice(offer, eligible);
                        AddRandomChoice(offer, weaponOptions);
                        eligible.AddRange(weaponOptions);
                    }
                }

                while (offer.Choices.Count < 3 && eligible.Count > 0)
                    AddRandomChoice(offer, eligible);
                offer.Chosen = offer.Choices.Count == 0;
                offers.Add(offer);
            }
        }

        private void AddRandomChoice(Offer offer, List<IUpgrade> candidates)
        {
            if (candidates.Count == 0)
                return;
            int index = random.Next(candidates.Count);
            offer.Choices.Add(candidates[index]);
            candidates.RemoveAt(index);
        }

        public bool ProcessChoices()
        {
            bool complete = true;
            for (int index = 0; index < offers.Count; index++)
            {
                Offer offer = offers[index];
                if (offer.Chosen)
                    continue;

                if (Time.unscaledTime >= deadline)
                    Select(offer, 0);
                else
                {
                    ReadInput(offer);
                    ReadMouse(offer, index);
                }

                complete &= offer.Chosen;
            }
            return complete;
        }

        private void ReadMouse(Offer offer, int playerIndex)
        {
            Mouse mouse = Mouse.current;
            if (offer.Chosen || !offer.Player.UsesKeyboard || mouse?.leftButton.wasPressedThisFrame != true)
                return;
            Vector2 pointer = LoadoutMenu.ScreenPointer(mouse);
            Rect panel = Panel();
            for (int i = 0; i < offer.Choices.Count; i++)
                if (ChoiceRect(panel, playerIndex, i).Contains(pointer))
                {
                    Select(offer, i);
                    return;
                }
        }

        private static void ReadInput(Offer offer)
        {
            int choice = offer.Player.ReadUpgradeChoice(ref offer.Highlight, offer.Choices.Count);
            if (choice >= 0)
                Select(offer, choice);
        }

        private static void Select(Offer offer, int index)
        {
            if (offer.Chosen || index < 0 || index >= offer.Choices.Count)
                return;
            offer.Choices[index].Apply();
            offer.Chosen = true;
        }

        public void Draw()
        {
            Rect panel = Panel();
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 10f, panel.y + 5f, panel.width - 20f, 22f),
                $"{heading}   |   {Mathf.CeilToInt(Mathf.Max(0f, deadline - Time.unscaledTime))}s");
            for (int index = 0; index < offers.Count; index++)
            {
                Offer offer = offers[index];
                string controls = offer.Player.UsesKeyboard ? "1–3 or click" : "D-pad up/down, A";
                GUI.Label(new Rect(panel.x + 10f, panel.y + 30f + index * 99f, panel.width - 20f, 22f),
                    $"{offer.Player.name}   |   {(offer.Chosen ? "Ready" : controls)}");
                if (offer.Chosen)
                    continue;

                for (int i = 0; i < offer.Choices.Count; i++)
                {
                    string label = $"{i + 1}. {offer.Choices[i].Label}";
                    if (!offer.Player.UsesKeyboard && i == offer.Highlight)
                        label = $"> {label}";
                    GUI.Box(ChoiceRect(panel, index, i), label);
                }
            }
        }

        private Rect Panel()
        {
            float width = Mathf.Min(520f, Screen.width - 20f);
            float height = 36f + offers.Count * 99f;
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        private static Rect ChoiceRect(Rect panel, int player, int choice) =>
            new Rect(panel.x + 10f, panel.y + 52f + player * 99f + choice * 24f, panel.width - 20f, 22f);
    }
}
