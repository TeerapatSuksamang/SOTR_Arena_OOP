using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(CharacterController), typeof(TributeStats))]
    public abstract class TributeCharacter : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(0)] private int medkits = 2;
        private const float RollDuration = 0.55f;
        private const float RollDistance = 3.3f;
        private const float Gravity = -24f;
        private CharacterController motor;
        private TributeVisualBridge visuals;
        private float verticalSpeed, rollTime, rollReadyAt, punchReadyAt, medicineTime;
        private Vector3 rollDirection;

        public TributeStats Stats { get; private set; }
        public bool IsAlive => Stats.IsAlive;
        public bool IsRolling => rollTime > 0f;
        public bool IsUsingMedicine => medicineTime > 0f;
        public int Medkits => medkits;
        protected virtual bool IsUnarmed => true;

        protected virtual void Awake()
        {
            motor = GetComponent<CharacterController>();
            Stats = GetComponent<TributeStats>();
            visuals = GetComponentInChildren<TributeVisualBridge>();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive || IsRolling) return;
            Stats.Damage(amount);
            visuals?.FlashHit();
            if (!IsAlive) medicineTime = 0f;
        }

        protected void TickCharacter(Vector3 move, Vector3 facing, bool sprintHeld, bool jumpPressed,
            bool punchPressed, bool medicinePressed, float dt)
        {
            if (!IsAlive) return;
            move = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(move, Vector3.up), 1f);
            bool moving = move.sqrMagnitude > 0.001f;
            bool grounded = motor.isGrounded;
            bool rollRequested = jumpPressed && sprintHeld && moving;
            if (!IsRolling && grounded && rollRequested && Time.time >= rollReadyAt)
            {
                medicineTime = 0f;
                rollTime = RollDuration;
                rollReadyAt = Time.time + RollDuration + 0.3f;
                rollDirection = move.normalized;
                transform.rotation = Quaternion.LookRotation(rollDirection);
                visuals?.BeginRoll();
            }

            if (punchPressed) medicineTime = 0f;
            if (!IsRolling && punchPressed && Time.time >= punchReadyAt && IsUnarmed)
                Punch(facing);
            if (!IsRolling && !punchPressed && medicinePressed && !IsUsingMedicine &&
                medkits > 0 && Stats.Health < TributeStats.MaxHealth)
                medicineTime = 2f;

            bool healing = IsUsingMedicine;
            bool rolling = IsRolling;
            bool sprint = moving && sprintHeld && grounded && !healing && !rolling && !Stats.IsExhausted;
            float speed = (sprint ? 6.5f : 4f) * (IsUnarmed ? 1.1f : 1f) * (healing ? 0.45f : 1f);
            Stats.TickStamina(sprint, dt);

            Vector3 displacement = move * speed * dt;
            float rollProgress = -1f;
            if (rolling)
            {
                float step = Mathf.Min(dt, rollTime);
                displacement = rollDirection * (RollDistance / RollDuration * step);
                rollTime = Mathf.Max(0f, rollTime - dt);
                rollProgress = 1f - rollTime / RollDuration;
            }
            else if (moving && !punchPressed)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(move), 720f * dt);
            }

            if (grounded && verticalSpeed < 0f) verticalSpeed = -2f;
            if (grounded && jumpPressed && !rollRequested && !rolling && !healing)
                verticalSpeed = Mathf.Sqrt(-2f * Gravity * 1.45f);
            verticalSpeed += Gravity * dt;
            CollisionFlags collision = motor.Move(displacement + Vector3.up * (verticalSpeed * dt));
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            visuals?.Pose(grounded && !rolling ? move.magnitude * speed : 0f, rollProgress, dt);

            if (healing)
            {
                medicineTime = Mathf.Max(0f, medicineTime - dt);
                if (!IsUsingMedicine)
                {
                    medkits--;
                    Stats.Heal(40);
                }
            }
        }

        private void Punch(Vector3 facing)
        {
            facing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            if (facing == Vector3.zero) facing = transform.forward;
            transform.rotation = Quaternion.LookRotation(facing);
            punchReadyAt = Time.time + 0.35f;
            visuals?.Punch();

            Vector3 chest = transform.position + Vector3.up * (motor.height * 0.58f);
            Vector3 center = chest + facing * 0.85f;
            IDamageable nearest = null;
            float best = float.PositiveInfinity;
            foreach (Collider hit in Physics.OverlapSphere(center, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                IDamageable target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                Vector3 point = hit.ClosestPoint(chest);
                float distance = (point - chest).sqrMagnitude;
                if (distance >= best) continue;
                if (Physics.Linecast(chest, point, out RaycastHit blocker, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && blocker.collider.GetComponentInParent<IDamageable>() != target) continue;
                best = distance;
                nearest = target;
            }
            nearest?.TakeDamage(Random.Range(5, 16));
        }
    }
}
