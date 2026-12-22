using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class RunMenu
    {
        private string title;
        private string[] options;
        private int highlight;
        private int disabled = -1;
        internal string Footer { get; set; }

        public void Show(string heading, params string[] choices)
        {
            title = heading;
            options = choices;
            highlight = 0;
            disabled = -1;
            Footer = "Click or use Up/Down and Enter/A";
        }

        internal void Disable(int index)
        {
            disabled = index;
            if (highlight == disabled)
                Move(1);
        }

        internal void SetOption(int index, string label) => options[index] = label;
        internal void SetTitle(string heading) => title = heading;

        internal static Vector2 ScreenPointer(Mouse mouse)
        {
            Vector2 position = mouse.position.ReadValue();
            return new Vector2(position.x, Screen.height - position.y);
        }

        internal float Bottom(Rect placement) => Panel(placement).yMax;

        public int ReadChoice(out Gamepad device, Rect? placement = null, Func<Gamepad, bool> acceptsDevice = null)
        {
            device = null;
            bool acceptsKeyboard = acceptsDevice == null || acceptsDevice(null);
            Keyboard keyboard = acceptsKeyboard ? Keyboard.current : null;
            if (keyboard?.upArrowKey.wasPressedThisFrame == true || keyboard?.wKey.wasPressedThisFrame == true)
                Move(-1);
            if (keyboard?.downArrowKey.wasPressedThisFrame == true || keyboard?.sKey.wasPressedThisFrame == true)
                Move(1);
            if (keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.spaceKey.wasPressedThisFrame == true)
                return highlight;

            foreach (Gamepad pad in Gamepad.all)
            {
                if (acceptsDevice != null && !acceptsDevice(pad))
                    continue;
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame)
                    Move(-1);
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame)
                    Move(1);
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)
                {
                    device = pad;
                    return highlight;
                }
            }

            Mouse mouse = acceptsKeyboard ? Mouse.current : null;
            if (mouse?.leftButton.wasPressedThisFrame == true)
            {
                Vector2 pointer = RunMenu.ScreenPointer(mouse);
                Rect panel = Panel(placement);
                for (int index = 0; index < options.Length; index++)
                    if (index != disabled && Option(panel, index).Contains(pointer))
                        return index;
            }
            return -1;
        }

        public void Draw(Rect? placement = null)
        {
            Rect panel = Panel(placement);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 13f, panel.width - 32f, 24f), title);
            for (int index = 0; index < options.Length; index++)
            {
                Color previous = GUI.color;
                if (index == disabled)
                    GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * 0.5f);
                GUI.Box(Option(panel, index), index == highlight ? $"> {options[index]}" : options[index]);
                GUI.color = previous;
            }
            GUI.Label(new Rect(panel.x + 16f, panel.yMax - 29f, panel.width - 32f, 22f),
                Footer);
        }

        private void Move(int step)
        {
            highlight = (highlight + options.Length + step) % options.Length;
            if (highlight == disabled && options.Length > 1)
                highlight = (highlight + options.Length + step) % options.Length;
        }

        private float RowHeight => Mathf.Clamp((Screen.height - 97f) / options.Length, 22f, 37f);

        private Rect Panel(Rect? placement)
        {
            float width = Mathf.Min(370f, Screen.width - 20f);
            float height = 77f + options.Length * RowHeight;
            if (placement.HasValue)
                return new Rect(placement.Value.x, placement.Value.y, placement.Value.width, height);
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        private Rect Option(Rect panel, int index) =>
            new Rect(panel.x + 16f, panel.y + 44f + index * RowHeight, panel.width - 32f, RowHeight - 5f);
    }
}
