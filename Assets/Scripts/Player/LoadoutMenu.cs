using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class LoadoutMenu
    {
        private const float RowHeight = 24f;
        private int dragging = -1;
        private int selected;
        private bool stickReady;
        private bool pendingSelection;

        public void BeginHandSelection(WeaponLoadout loadout, int hand)
        {
            pendingSelection = false;
            selected = 0;
            WeaponLoadout.Entry equipped = loadout.Equipped(hand);
            for (int index = 0; index < loadout.Owned.Count; index++)
                if (loadout.Owned[index] == equipped)
                {
                    selected = index;
                    break;
                }
        }

        public void Close()
        {
            dragging = -1;
            stickReady = false;
            pendingSelection = false;
        }

        public void UpdateStick(WeaponLoadout loadout, Vector2 stick)
        {
            if (stick.sqrMagnitude <= 0.35f * 0.35f)
                stickReady = true;
            if (!stickReady || Mathf.Abs(stick.y) < 0.65f || Mathf.Abs(stick.y) < Mathf.Abs(stick.x))
                return;

            stickReady = false;
            Navigate(loadout, stick.y > 0f ? -1 : 1);
        }

        public void Navigate(WeaponLoadout loadout, int step)
        {
            int count = loadout.Owned.Count;
            if (count > 0)
            {
                selected = (selected + step + count) % count;
                pendingSelection = true;
            }
        }

        public void Assign(WeaponLoadout loadout, int hand)
        {
            loadout.Assign(selected, hand);
            pendingSelection = false;
        }

        public void EquipPending(WeaponLoadout loadout, int hand)
        {
            if (pendingSelection)
                Assign(loadout, hand);
        }

        public void UpdateMouse(WeaponLoadout loadout, Rect area)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                Close();
                return;
            }

            Vector2 pointer = ScreenPointer(mouse);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                dragging = -1;
                for (int i = 0; i < loadout.Owned.Count; i++)
                    if (WeaponRow(area, i).Contains(pointer))
                    {
                        dragging = selected = i;
                        break;
                    }
            }

            if (dragging < 0 || !mouse.leftButton.wasReleasedThisFrame)
                return;

            if (HandSlot(area, 0).Contains(pointer))
                loadout.Assign(dragging, 0);
            else if (HandSlot(area, 1).Contains(pointer))
                loadout.Assign(dragging, 1);
            else if (HandSlot(area, 2).Contains(pointer))
                loadout.Assign(dragging, WeaponLoadout.Stowed);
            Close();
        }

        internal static Vector2 ScreenPointer(Mouse mouse)
        {
            Vector2 position = mouse.position.ReadValue();
            return new Vector2(position.x, Screen.height - position.y);
        }

        public void Draw(string playerName, WeaponLoadout loadout, bool mouse, int focusedHand, Rect area)
        {
            GUI.Box(area, GUIContent.none);
            string heading = mouse ? "loadout" : focusedHand == 0 ? "left hand" : "right hand";
            GUI.Label(new Rect(area.x + 8f, area.y + 4f, area.width - 16f, 20f),
                $"{playerName} {heading}   |   {loadout.Owned.Count}/{WeaponLoadout.Capacity}");
            GUI.Label(new Rect(area.x + 8f, area.y + 24f, area.width - 16f, 20f),
                mouse ? "Drag, or use Up / Down, Q / E, and X" : "Right stick selects. Release bumper to equip.");

            for (int i = 0; i < loadout.Owned.Count; i++)
            {
                WeaponLoadout.Entry entry = loadout.Owned[i];
                string hand = entry.Hand == 0 ? "Left" : entry.Hand == 1 ? "Right" : "Stowed";
                string marker = i == selected ? "> " : "";
                GUI.Box(WeaponRow(area, i), $"{marker}{entry.Weapon.DisplayName}  |  {hand}");
            }

            GUI.Box(HandSlot(area, 0), $"Left\n{loadout.Equipped(0)?.Weapon.DisplayName ?? "Empty"}");
            GUI.Box(HandSlot(area, 1), $"Right\n{loadout.Equipped(1)?.Weapon.DisplayName ?? "Empty"}");
            GUI.Box(HandSlot(area, 2), "Stow");
            if (dragging >= 0 && Mouse.current != null)
            {
                Vector2 pointer = ScreenPointer(Mouse.current);
                GUI.Box(new Rect(pointer.x + 10f, pointer.y + 10f, 140f, RowHeight), loadout.Owned[dragging].Weapon.DisplayName);
            }
        }

        private static Rect WeaponRow(Rect area, int index) =>
            new Rect(area.x + 8f, area.y + 46f + index * RowHeight, area.width - 16f, RowHeight - 2f);

        private static Rect HandSlot(Rect area, int index)
        {
            float width = (area.width - 24f) / 3f;
            return new Rect(area.x + 8f + index * (width + 4f), area.y + 150f, width, 42f);
        }
    }
}
