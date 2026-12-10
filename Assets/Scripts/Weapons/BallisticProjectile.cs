using UnityEngine;

namespace SOTR
{
    public sealed class BallisticProjectile : MonoBehaviour
    {
        public static readonly System.Collections.Generic.HashSet<BallisticProjectile> Flying = new System.Collections.Generic.HashSet<BallisticProjectile>();
        private void OnEnable() => Flying.Add(this);
        private void OnDisable() => Flying.Remove(this);

        public bool Threatens(TributeCharacter target)
        {
            if (owner == target) return false;
            Vector3 center = target.transform.position + Vector3.up;
            for (int i = 1; i <= 6; i++)
                if ((path.Position(age + i * 0.07f) - center).sqrMagnitude < 1.4f) return true;
            return false;
        }

        private TributeCharacter owner;
        private WeaponConfigSO config;
        private BallisticPath path;
        private float age;
        private int segment;

        public static void Fire(TributeCharacter source, WeaponConfigSO weapon, BallisticPath shot)
        {
            var root = new GameObject(weapon.Kind == WeaponKind.Axe ? "Thrown Axe" : "Arrow");
            root.transform.SetPositionAndRotation(shot.Start, Quaternion.LookRotation(shot.Velocity));
            var projectile = root.AddComponent<BallisticProjectile>();
            projectile.owner = source;
            projectile.path = shot;
            projectile.config = weapon;
            if (weapon.Kind == WeaponKind.Axe) WeaponVisuals.Make(root.transform, weapon);
            else WeaponVisuals.Arrow(root.transform);

            var spawner = MatchManager.Instance ? MatchManager.Instance.GetComponent<ArenaLootSpawner>() : null;
            float projScale = weapon.Kind == WeaponKind.Axe
                ? (spawner ? spawner.ThrownAxeScale : 1.25f)
                : (spawner ? spawner.ShotArrowScale : 1.75f);
            root.transform.localScale = Vector3.one * projScale;
        }

        private void Update()
        {
            if (MatchManager.Instance && !MatchManager.Instance.IsPlaying) return;
            float until = age + Time.deltaTime;
            while (age < until)
            {
                float t = segment * BallisticPath.SampleTime;
                float end = (segment + 1) * BallisticPath.SampleTime;
                Vector3 from = path.Position(t);
                Vector3 to = path.Position(end);
                float next = Mathf.Min(until, end);
                Vector3 a = Vector3.Lerp(from, to, (age - t) / (end - t));
                Vector3 b = Vector3.Lerp(from, to, (next - t) / (end - t));
                if (path.FirstImpact(a, b, owner != null ? owner.transform : null, out RaycastHit impact))
                {
                    ResolveImpact(impact);
                    return;
                }
                age = next;
                if (age >= end) segment++;
            }
            transform.SetPositionAndRotation(path.Position(age), Quaternion.LookRotation(path.Velocity + path.Gravity * age));
            if (transform.position.y < path.Start.y - 500f) Destroy(gameObject);
        }

        private void ResolveImpact(RaycastHit hit)
        {
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                // TributeCharacter owns its i-frames. Contact still spends the projectile.
                if (owner != null) owner.DealHit(target, config.ProjectileDamage);
                else target.TakeDamage(config.ProjectileDamage);
            }
            else if (config.Kind == WeaponKind.Axe)
            {
                Vector3 surface = hit.point;
                if (hit.normal.y < 0.65f && Physics.Raycast(hit.point + hit.normal * 0.12f, Vector3.down,
                    out RaycastHit floor, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    surface = floor.point;
                WeaponPickup.Spawn(config, 1, surface);
            }
            Destroy(gameObject);
        }
    }
}
