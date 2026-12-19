using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class WeaponLoadout
    {
        public const int Capacity = 4;
        public const int Stowed = -1;
        private readonly List<Entry> owned = new List<Entry>(Capacity);
        private readonly HashSet<IWeapon> claimed = new HashSet<IWeapon>();
        private readonly int[] equipped = { -1, -1 };
        private MonoBehaviour[] catalog = Array.Empty<MonoBehaviour>();

        internal sealed class Entry
        {
            public IWeapon Weapon { get; }
            public int Hand { get; set; } = Stowed;
            public float ReadyAt { get; set; }

            public Entry(IWeapon weapon) => Weapon = weapon;
        }

        public IReadOnlyList<Entry> Owned => owned;
        public bool IsFull => owned.Count >= Capacity;

        internal static IEnumerable<IWeapon> StartingOptions(MonoBehaviour starter, MonoBehaviour[] availableWeapons)
        {
            if (starter is IWeapon defaultWeapon)
                yield return defaultWeapon;
            if (availableWeapons == null)
                yield break;
            foreach (MonoBehaviour candidate in availableWeapons)
                if (candidate != starter && candidate is IWeapon weapon)
                    yield return weapon;
        }

        public void Initialize(MonoBehaviour starter, MonoBehaviour[] availableWeapons, string selectedWeapon = null)
        {
            var options = new List<MonoBehaviour>();
            IWeapon selected = starter as IWeapon;
            foreach (IWeapon weapon in StartingOptions(starter, availableWeapons))
            {
                if (weapon is MonoBehaviour component)
                    options.Add(component);
                if (selected == null || weapon.DisplayName == selectedWeapon)
                    selected = weapon;
            }

            catalog = options.ToArray();
            if (selected == null)
                return;

            owned.Add(new Entry(selected));
            claimed.Add(selected);
            Assign(0, 1);
        }

        public Entry Equipped(int hand) => equipped[hand] < 0 ? null : owned[equipped[hand]];

        public IEnumerable<IUpgrade> AcquisitionOptions()
        {
            var seen = new HashSet<IWeapon>();
            int replace = IsFull ? FindReplacement() : -1;
            Entry replaced = replace >= 0 ? owned[replace] : null;
            foreach (MonoBehaviour candidate in catalog)
                if (candidate is IWeapon weapon && seen.Add(weapon) && !claimed.Contains(weapon))
                {
                    string label = replace >= 0
                        ? $"{weapon.DisplayName} replaces {owned[replace].Weapon.DisplayName}"
                        : $"Acquire {weapon.DisplayName}";
                    yield return new UpgradeOption(label, () => !claimed.Contains(weapon) &&
                        (replace < 0 ? !IsFull : owned[replace] == replaced &&
                            replace != equipped[0] && replace != equipped[1]), () =>
                    {
                        claimed.Add(weapon);
                        if (replace < 0)
                            owned.Add(new Entry(weapon));
                        else
                        {
                            if (owned[replace].Weapon is ISustainedWeapon sustained)
                                sustained.StopVisual();
                            owned[replace] = new Entry(weapon);
                        }
                    });
                }
        }

        private int FindReplacement()
        {
            int stowed = owned.FindIndex(entry => entry.Hand == Stowed);
            if (stowed >= 0)
                return stowed;
            for (int index = 0; index < owned.Count; index++)
                if (index != equipped[0] && index != equipped[1])
                    return index;
            throw new InvalidOperationException("A full loadout must have an unequipped weapon.");
        }

        public void Assign(int index, int hand)
        {
            if (index < 0 || index >= owned.Count || hand < Stowed || hand > 1)
                return;

            Entry entry = owned[index];
            int previousHand = entry.Hand;
            if (previousHand >= 0 && equipped[previousHand] == index)
                equipped[previousHand] = -1;

            entry.Hand = hand;
            if (previousHand >= 0 && equipped[previousHand] < 0)
                Cycle(previousHand);
            if (hand >= 0)
                equipped[hand] = index;
        }

        public void Cycle(int hand)
        {
            for (int offset = 1; offset <= owned.Count; offset++)
            {
                int index = (equipped[hand] + offset) % owned.Count;
                if (owned[index].Hand == hand)
                {
                    equipped[hand] = index;
                    return;
                }
            }
        }
    }
}
