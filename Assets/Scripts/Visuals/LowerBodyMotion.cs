using System;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class LowerBodyMotion
    {
        [Serializable]
        internal sealed class Leg
        {
            [SerializeField] private SpriteRenderer renderer;
            private Sprite forwardPose;
            private Sprite backPose;
            private Vector3 restPosition;
            private Quaternion restRotation;
            private Sprite restSprite;

            internal void Initialize()
            {
                if (renderer == null)
                    return;
                restPosition = renderer.transform.localPosition;
                restRotation = renderer.transform.localRotation;
                restSprite = renderer.sprite;
            }

            internal bool Pose(Quaternion heading, float stride, bool forward, bool moving)
            {
                if (renderer == null)
                    return false;
                Sprite pose = moving ? (forward ? forwardPose : backPose) : restSprite;
                renderer.sprite = pose ?? restSprite ?? forwardPose ?? backPose;
                renderer.enabled = renderer.sprite != null;
                renderer.transform.localPosition = heading * (restPosition + Vector3.right * stride);
                renderer.transform.localRotation = heading * restRotation;
                return renderer.enabled;
            }

            internal void Hide()
            {
                if (renderer != null)
                    renderer.enabled = false;
            }

            internal SpriteRenderer Renderer => renderer;

            internal void SetPoses(Sprite forward, Sprite back)
            {
                forwardPose = forward;
                backPose = back;
            }
        }

        private readonly Transform root;
        private readonly Leg leftLeg;
        private readonly Leg rightLeg;
        private SpriteRenderer leftFoot;
        private SpriteRenderer rightFoot;
        private float phase;

        internal LowerBodyMotion(Transform root, Leg leftLeg, Leg rightLeg)
        {
            this.root = root;
            this.leftLeg = leftLeg;
            this.rightLeg = rightLeg;
            leftLeg?.Initialize();
            rightLeg?.Initialize();
        }

        internal void Update(Vector2 velocity, bool backwards, Quaternion heading)
        {
            float speed = velocity.magnitude;
            bool moving = speed > 0.05f;
            phase = moving ? Mathf.Repeat(phase + Mathf.Min(speed, 8f) * 0.55f * Time.deltaTime, 1f) : 0f;
            if (leftFoot == null)
            {
                Color bootColor = new Color(0.34f, 0.39f, 0.5f);
                leftFoot = SquareVisual.Create(root, "Left Foot Preview", Vector2.zero, Vector2.one, bootColor, 1);
                rightFoot = SquareVisual.Create(root, "Right Foot Preview", Vector2.zero, Vector2.one, bootColor, 1);
            }

            float angle = phase * Mathf.PI * 2f * (backwards ? -1f : 1f);
            float stride = moving ? Mathf.Sin(angle) * 0.18f : 0f;
            float lift = moving ? Mathf.Cos(angle) : 0f;
            bool leftForward = stride >= 0f;
            PoseLeg(leftLeg, leftFoot, heading, 0.18f, stride, lift, leftForward, moving);
            PoseLeg(rightLeg, rightFoot, heading, -0.18f, -stride, -lift, !leftForward, moving);
        }

        internal void Hide()
        {
            leftLeg?.Hide();
            rightLeg?.Hide();
            if (leftFoot != null)
                leftFoot.enabled = rightFoot.enabled = false;
        }

        internal void SpawnGhosts(Vector2 position, Color start, Color end, float lifetime)
        {
            SpawnLegGhost(leftLeg?.Renderer, leftFoot, position, start, end, lifetime);
            SpawnLegGhost(rightLeg?.Renderer, rightFoot, position, start, end, lifetime);
        }

        private static void SpawnLegGhost(SpriteRenderer artwork, SpriteRenderer preview, Vector2 position,
            Color start, Color end, float lifetime)
        {
            SpriteRenderer source = artwork != null && artwork.enabled ? artwork : preview;
            if (source != null && source.enabled && source.sprite != null)
                DashGhost.Spawn(source, position, start, end, lifetime);
        }

        private void PoseLeg(Leg leg, SpriteRenderer preview, Quaternion heading, float side, float stride,
            float lift, bool forward, bool moving)
        {
            if (leg?.Pose(heading, stride, forward, moving) == true)
                preview.enabled = false;
            else
                PoseFoot(preview, heading, side, stride, Mathf.Max(0f, lift));
        }

        private void PoseFoot(SpriteRenderer foot, Quaternion heading, float side, float stride, float lift)
        {
            foot.enabled = true;
            foot.transform.localPosition = heading * new Vector3(-0.27f + stride, side, 0f);
            foot.transform.localRotation = heading;
            float scale = 1f + lift * 0.16f;
            foot.transform.localScale = new Vector3(0.26f * scale, 0.12f * scale, 1f);
        }
    }
}
