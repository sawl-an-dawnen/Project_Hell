using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal static class WeaponSpriteLibrary
    {
        private static readonly Dictionary<string, Sprite> prototypes = new Dictionary<string, Sprite>();

        internal static Sprite Get(IWeapon weapon, Sprite fallback = null)
        {
            if (weapon == null)
                return null;
            Sprite assigned = (weapon as IWeaponVisual)?.HeldSprite;
            if (assigned != null)
                return assigned;
            if (fallback != null)
                return fallback;
            if (prototypes.TryGetValue(weapon.DisplayName, out Sprite sprite))
                return sprite;

            bool orb = weapon is ISustainedWeapon { Passive: true };
            bool emitter = weapon is ChainLightningWeapon || weapon is ISustainedWeapon;
            int colorIndex = 0;
            foreach (char letter in weapon.DisplayName)
                colorIndex = (colorIndex * 31 + letter) % 360;
            Color accent = Color.HSVToRGB(colorIndex / 360f, 0.55f, 1f);
            const int width = 20;
            const int height = 12;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = weapon.DisplayName + " Prototype Art",
                filterMode = FilterMode.Point
            };
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool inside = Shape(x, y, orb, emitter);
                bool edge = !Shape(x - 1, y, orb, emitter) || !Shape(x + 1, y, orb, emitter) ||
                    !Shape(x, y - 1, orb, emitter) || !Shape(x, y + 1, orb, emitter);
                texture.SetPixel(x, y, !inside ? Color.clear : edge ? new Color(0.13f, 0.16f, 0.22f) :
                    (x >= 13 || y == 6 ? accent : new Color(0.61f, 0.66f, 0.74f)));
            }
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.22f, 0.50f), 46f);
            prototypes.Add(weapon.DisplayName, sprite);
            return sprite;
        }

        private static bool Shape(int x, int y, bool orb, bool emitter)
        {
            if (orb)
                return (x - 9) * (x - 9) + (y - 5) * (y - 5) <= 25;
            if (emitter)
                return (x >= 3 && x <= 14 && y >= 4 && y <= 8) ||
                    (x >= 13 && x <= 18 && y >= 3 && y <= 9) || (x >= 5 && x <= 8 && y >= 2 && y <= 5);
            return (x >= 2 && x <= 13 && y >= 4 && y <= 8) ||
                (x >= 12 && x <= 18 && y >= 5 && y <= 7) || (x >= 5 && x <= 8 && y >= 1 && y <= 5);
        }
    }
}
