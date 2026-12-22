using UnityEngine;

namespace ProjectHell
{
    // Pure hold-to-confirm state; callers supply the eligibility/occupancy policy.
    internal sealed class TeamReadyGate
    {
        private readonly float holdSeconds;
        private float elapsed;
        internal float Progress => Mathf.Clamp01(elapsed / holdSeconds);
        internal bool Completed { get; private set; }

        internal TeamReadyGate(float duration) => holdSeconds = Mathf.Max(0.01f, duration);

        // Returns true only on the frame that completes a continuous team hold.
        internal bool Tick(int required, int inside, float deltaTime)
        {
            if (Completed) return false;
            if (required <= 0 || inside != required)
            {
                elapsed = 0f;
                return false;
            }

            elapsed += Mathf.Max(0f, deltaTime);
            if (elapsed < holdSeconds) return false;
            Completed = true;
            return true;
        }

        internal void Reset()
        {
            elapsed = 0f;
            Completed = false;
        }
    }
}