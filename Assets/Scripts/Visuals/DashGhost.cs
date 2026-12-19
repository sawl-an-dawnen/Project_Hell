using UnityEngine;

namespace ProjectHell
{
    internal sealed class DashGhost : MonoBehaviour
    {
        private SpriteRenderer image;
        private Color tint;
        private float elapsed;
        private float lifetime;

        internal static void Spawn(SpriteRenderer source, Vector2 position, Color color, float lifetime)
        {
            var ghost = new GameObject("Dash Ghost");
            Transform sourceTransform = source.transform;
            Transform owner = sourceTransform.parent;
            Vector3 offset = sourceTransform.position - owner.position;
            ghost.transform.SetPositionAndRotation((Vector3)position + offset, sourceTransform.rotation);
            ghost.transform.localScale = sourceTransform.lossyScale;
            ghost.transform.SetParent(owner.parent, true);

            DashGhost fade = ghost.AddComponent<DashGhost>();
            fade.lifetime = lifetime;
            color.a = 0.48f;
            fade.tint = color;
            fade.image = ghost.AddComponent<SpriteRenderer>();
            fade.image.sprite = source.sprite;
            fade.image.sharedMaterial = source.sharedMaterial;
            fade.image.flipX = source.flipX;
            fade.image.flipY = source.flipY;
            fade.image.sortingLayerID = source.sortingLayerID;
            fade.image.sortingOrder = source.sortingOrder - 1;
            fade.image.color = color;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            Color color = tint;
            color.a *= 1f - Mathf.Clamp01(elapsed / lifetime);
            image.color = color;
            if (elapsed >= lifetime)
                Destroy(gameObject);
        }
    }
}
