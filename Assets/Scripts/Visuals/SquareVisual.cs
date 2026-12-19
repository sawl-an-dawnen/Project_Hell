using UnityEngine;

namespace ProjectHell
{
    internal static class SquareVisual
    {
        private static Sprite sprite;

        public static SpriteRenderer Create(Transform parent, string label, Vector2 position, Vector2 size, Color color, int order)
        {
            if (sprite == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), texture.width);
            }

            var visual = new GameObject(label);
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = size;
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = color;
            return renderer;
        }
    }
}
