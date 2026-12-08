using UnityEngine;

namespace SOTR
{
    public readonly struct BallisticPath
    {
        public const float SampleTime = 1f / 30f;
        public readonly Vector3 Start, Velocity, Gravity;

        public BallisticPath(Vector3 start, Vector3 velocity, Vector3 gravity)
        {
            Start = start;
            Velocity = velocity;
            Gravity = gravity;
        }

        public Vector3 Position(float t) => Start + Velocity * t + 0.5f * Gravity * t * t;

        // Preview and flight sweep identical chords, regardless of the rendering frame rate.
        public bool FirstImpact(Vector3 from, Vector3 to, Transform owner, out RaycastHit hit)
        {
            Vector3 step = to - from;
            float length = step.magnitude;
            if (!Physics.Raycast(from, step.normalized, out hit, length, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return false;
            if (owner == null || !hit.transform.IsChildOf(owner)) return true;

            float nearest = float.PositiveInfinity;
            foreach (RaycastHit other in Physics.RaycastAll(from, step.normalized, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (other.transform.IsChildOf(owner) || other.distance >= nearest) continue;
                hit = other;
                nearest = other.distance;
            }
            return nearest < float.PositiveInfinity;
        }
    }
}
