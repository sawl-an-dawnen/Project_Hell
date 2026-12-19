using UnityEngine;

namespace ProjectHell
{
    internal static class CircleSprite
    {
        private static Sprite circle;

        internal static Sprite Get()
        {
            if (circle != null)
                return circle;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / (size * 0.5f) - Vector2.one;
                    float radius = point.magnitude;
                    byte alpha = radius > 1f ? (byte)0 : radius > 0.88f ? (byte)255 : (byte)115;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            circle = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return circle;
        }
    }
}
