using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class UpgradeSelection
    {
        internal static readonly (PlayerUpgrade Type, string Label)[] Catalog =
        {
            (PlayerUpgrade.WeaponDamage, $"Weapon damage +{DamageRules.DamagePerRank}"),
            (PlayerUpgrade.FireRate, "Weapon cooldown -10%"),
            (PlayerUpgrade.Movement, "Move speed +10%"),
            (PlayerUpgrade.DashRecovery, "Dash cooldown -10%"),
            (PlayerUpgrade.Health, $"Max health +{DamageRules.HealthPerRank} and heal {DamageRules.HealthPerRank}"),
            (PlayerUpgrade.DashDistance, "Dash distance +10%"),
            (PlayerUpgrade.PickupRange, "Pickup range +1")
        };

        private sealed class Offer
        {
            public PlayerController Player;
            public readonly List<IUpgrade> Choices = new List<IUpgrade>();
            public int Highlight;
            public bool Chosen;
            public float Deadline;
        }

        private readonly System.Random random;
        private readonly List<Offer> offers = new List<Offer>();
        private string heading;

        public UpgradeSelection(int seed)
        {
            random = new System.Random(unchecked(seed + 1619));
        }

        public void DelayDeadline(float seconds)
        {
            foreach (Offer offer in offers)
                offer.Deadline += seconds;
        }

        public void Begin(int newLevel, IReadOnlyList<PlayerController> players)
        {
            offers.Clear();
            heading = $"Team level {newLevel}";
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;

                var offer = new Offer { Player = player, Deadline = Time.unscaledTime + 15f };
                var eligible = new List<IUpgrade>();
                foreach (var entry in Catalog)
                    if (player.CanUpgrade(entry.Type))
                        eligible.Add(new UpgradeOption(entry.Label, () => player.CanUpgrade(entry.Type),
                            () => player.ApplyUpgrade(entry.Type)));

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

                if (Time.unscaledTime >= offer.Deadline)
                    Select(offer, 0);
                else if (!ReadInput(offer))
                    ReadMouse(offer, index);

                complete &= offer.Chosen;
            }
            return complete;
        }

        private void ReadMouse(Offer offer, int playerIndex)
        {
            Mouse mouse = Mouse.current;
            if (offer.Chosen || !offer.Player.UsesKeyboard || mouse?.leftButton.wasPressedThisFrame != true)
                return;
            Vector2 pointer = RunMenu.ScreenPointer(mouse);
            Rect panel = Panel();
            for (int i = 0; i < offer.Choices.Count; i++)
                if (ChoiceRect(panel, playerIndex, i).Contains(pointer))
                {
                    Select(offer, i);
                    return;
                }
        }

        private static bool ReadInput(Offer offer)
        {
            int choice = offer.Player.ReadUpgradeChoice(ref offer.Highlight, offer.Choices.Count);
            if (choice < 0 || choice >= offer.Choices.Count)
                return false;
            Select(offer, choice);
            return true;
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
                heading);
            for (int index = 0; index < offers.Count; index++)
            {
                Offer offer = offers[index];
                string controls = offer.Player.UsesKeyboard ? $"1-{offer.Choices.Count} or click" : "D-pad up/down, A";
                string status = offer.Chosen ? "Ready" : $"{controls}  |  {Mathf.CeilToInt(Mathf.Max(0f, offer.Deadline - Time.unscaledTime))}s";
                GUI.Label(new Rect(panel.x + 10f, panel.y + 30f + OfferOffset(index), panel.width - 20f, 22f),
                    $"{offer.Player.name}   |   {status}");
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
            float height = 36f + OfferOffset(offers.Count);
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        private float OfferOffset(int index)
        {
            float offset = 0f;
            for (int i = 0; i < index; i++)
                offset += 27f + offers[i].Choices.Count * 24f;
            return offset;
        }

        private Rect ChoiceRect(Rect panel, int player, int choice) =>
            new Rect(panel.x + 10f, panel.y + 52f + OfferOffset(player) + choice * 24f, panel.width - 20f, 22f);
    }
}
