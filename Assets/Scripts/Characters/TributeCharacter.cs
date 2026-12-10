using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(CharacterController), typeof(TributeStats))]
    public abstract class TributeCharacter : MonoBehaviour, IDamageable
    {
        [UnityEngine.Serialization.FormerlySerializedAs("medkits")]
        [SerializeField, Min(0)] private int startingMedkits = 2;
        [Header("Dodge roll")]
        [SerializeField, Min(0.01f)] private float rollDuration = 0.38f;
        [SerializeField, Min(0f)] private float rollBurstSpeed = 16.5f, rollEndSpeed = 7.5f;
        private const float Gravity = -24f;
        private CharacterController motor;
        private TributeVisualBridge visuals;
        private float verticalSpeed, rollTime, rollReadyAt, attackReadyAt, medicineTime;
        private Vector3 rollDirection;

        protected virtual float AttackHesitation() => 0f;
        protected float AttackReadyAt => attackReadyAt;
        private float nextStep;
        private bool drawingBow;
        public Vector3 Velocity => motor.velocity;
        public float MedicineDuration => MatchManager.Config?.healSeconds ?? 2f;
        public float MedicineProgress => IsUsingMedicine ? 1f - medicineTime / MedicineDuration : 0f;
        public float LastHitTime { get; private set; } = -10f;
        public event System.Action<int> Hurt;
        public void DealHit(IDamageable target,int amount, bool melee = false)
        {
            if(target==null || !target.IsAlive || (target is TributeCharacter c && c.IsRolling)) return;
            var match = MatchManager.Instance;
            if (amount <= 0 || (match && !match.IsPlaying)) return;
            if (target is TributeCharacter victim && match) match.RecordHit(this, victim, amount);
            target.TakeDamage(amount);
            if (melee && target is Component body) SpatialAudioManager.Play(SoundCue.MeleeHit, body.transform.position);
            LastHitTime=Time.time;
            if(this is PlayerTribute) SpatialAudioManager.Play(SoundCue.HitConfirm,transform.position);
        }
        public TributeStats Stats { get; private set; }
        public bool IsAlive => Stats.IsAlive;
        public bool IsRolling => rollTime > 0f;
        public bool IsUsingMedicine => medicineTime > 0f;
        public TributeInventory Inventory { get; private set; }
        public int Medkits => Inventory.Medkits;

        protected virtual void Awake()
        {
            motor = GetComponent<CharacterController>();
            Stats = GetComponent<TributeStats>();
            visuals = GetComponentInChildren<TributeVisualBridge>();
            Inventory = GetComponent<TributeInventory>();
            if (Inventory == null) Inventory = gameObject.AddComponent<TributeInventory>();
            Inventory.AddMedkits(startingMedkits);
        }

        public virtual void ResetRound(Pose start,int hp,float stamina)
        {
            motor.enabled=false;
            transform.SetPositionAndRotation(start.position,start.rotation);
            motor.enabled=true;
            verticalSpeed=rollTime=rollReadyAt=attackReadyAt=medicineTime=nextStep=0f;
            LastHitTime=-10f;
            drawingBow=false;
            Stats.Initialize(hp,stamina);
            Inventory.ResetRound(startingMedkits);
            visuals?.ResetRound();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive || IsRolling || (MatchManager.Instance && !MatchManager.Instance.IsPlaying)) return;
            Hurt?.Invoke(Mathf.Min(amount,Stats.Health));
            SpatialAudioManager.Play(SoundCue.PlayerHurt,transform.position);
            Stats.Damage(amount);
            if (IsAlive) visuals?.FlashHit();
            else
            {
                medicineTime=rollTime=0f;
                motor.enabled=false;
                visuals?.Die();
                enabled=false;
            }
        }

        protected void TickCharacter(Vector3 move, Vector3 facing, bool sprintHeld, bool jumpPressed,
            bool attackPressed, bool medicinePressed, float dt, bool aiming = false)
        {
            var match = MatchManager.Instance;
            if (!IsAlive || (match && !match.IsPlaying)) return;
            move = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(move, Vector3.up), 1f);
            bool moving = move.sqrMagnitude > 0.001f;
            bool grounded = motor.isGrounded;
            bool rollRequested = jumpPressed && sprintHeld && moving;
            if (!IsRolling && grounded && rollRequested && Time.time >= rollReadyAt && Stats.Spend(MatchManager.Config?.dodgeCost ?? 0f))
            {
                medicineTime = 0f;
                rollTime = rollDuration;
                rollReadyAt = Time.time + rollDuration + 0.3f;
                rollDirection = move.normalized;
                transform.rotation = Quaternion.LookRotation(rollDirection);
                visuals?.BeginRoll();
                SpatialAudioManager.Play(SoundCue.DodgeRoll,transform.position);
            }

            if (attackPressed) medicineTime = 0f;
            if (!IsRolling && !attackPressed && medicinePressed && !IsUsingMedicine &&
                Medkits > 0 && Stats.Health < Stats.HealthLimit)
                { medicineTime = MedicineDuration; SpatialAudioManager.Play(SoundCue.HealTick,transform.position); }

            bool healing = IsUsingMedicine;
            bool rolling = IsRolling;
            bool sprint = moving && sprintHeld && grounded && !healing && !rolling && !Stats.IsExhausted;
            WeaponBase weapon = Inventory.ActiveWeapon;
            float speed = (sprint ? 6.5f : 4f) * weapon.SpeedMultiplier * (healing ? 0.45f : 1f);
            Stats.TickStamina(sprint, dt);

            Vector3 displacement = move * speed * dt;
            float rollProgress = -1f;
            if (rolling)
            {
                float step = Mathf.Min(dt, rollTime);
                // Integrate the linear speed ramp at the midpoint of this time slice.
                float progress = 1f - (rollTime - step * 0.5f) / rollDuration;
                displacement = rollDirection * (Mathf.Lerp(rollBurstSpeed, rollEndSpeed, progress) * step);
                rollTime = Mathf.Max(0f, rollTime - dt);
                rollProgress = 1f - rollTime / rollDuration;
            }
            else if (aiming || attackPressed)
            {
                Vector3 flat = Vector3.ProjectOnPlane(facing, Vector3.up);
                if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
            }
            else if (moving)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(move), 720f * dt);
            }

            if (grounded && verticalSpeed < 0f) verticalSpeed = -2f;
            if (grounded && jumpPressed && !rollRequested && !rolling && !healing)
                { verticalSpeed = Mathf.Sqrt(-2f * Gravity * 1.45f); SpatialAudioManager.Play(SoundCue.Jump,transform.position); }
            verticalSpeed += Gravity * dt;
            if (match)
            {
                displacement += match.ZonePull(transform.position, dt);
                displacement = match.ClampPosition(transform.position + displacement) - transform.position;
            }
            CollisionFlags collision = motor.Move(displacement + Vector3.up * (verticalSpeed * dt));
            // A glancing collision can slide the controller beyond the requested endpoint.
            if (match)
            {
                Vector3 correction = match.ClampPosition(transform.position) - transform.position;
                if (correction.sqrMagnitude > .000001f) motor.Move(correction);
            }
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            if (grounded && moving && !rolling && Time.time >= nextStep) { nextStep=Time.time+(sprint?0.32f:0.48f); SpatialAudioManager.Play(SoundCue.Footsteps,transform.position); }
            bool draw = aiming && !rolling && weapon is BowWeapon;
            if (draw && !drawingBow) SpatialAudioManager.Play(SoundCue.BowDraw, transform.position);
            drawingBow = draw;
            visuals?.SetActionPose(!motor.isGrounded,verticalSpeed,rolling,aiming ? weapon : null,facing,healing);
            visuals?.Pose(grounded && !rolling ? move.magnitude * speed : 0f, rollProgress, dt);
            if (!rolling && attackPressed && Time.time >= attackReadyAt && weapon.Attack(this, facing, aiming))
                {
                visuals?.Attack(weapon,aiming);
                drawingBow = false;
                attackReadyAt = Time.time + weapon.Cooldown + AttackHesitation();
                var cue = weapon is AxeWeapon ? (aiming ? SoundCue.AxeThrow : SoundCue.AxeSwing) :
                    weapon is BowWeapon ? SoundCue.BowShoot : weapon is DaggerWeapon ? SoundCue.DaggerSlash :
                    weapon is TridentWeapon ? SoundCue.TridentThrust : SoundCue.Punch;
                SpatialAudioManager.Play(cue,transform.position);
            }

            if (healing)
            {
                medicineTime = Mathf.Max(0f, medicineTime - dt);
                if (!IsUsingMedicine && Inventory.UseMedkit()) { Stats.Heal(MatchManager.Config?.healAmount ?? 40); SpatialAudioManager.Play(SoundCue.HealComplete,transform.position); }
            }
        }

        public void PlayPunch() => visuals?.Punch();

        /*public virtual BallisticPath GetShot(Vector3 direction, WeaponConfigSO weapon)
        {
            Vector3 launch = (direction.normalized + Vector3.up * 0.24f).normalized;
            Vector3 origin = transform.position + Vector3.up * (motor.height * 0.72f);
            if(weapon.Kind==WeaponKind.Bow && Inventory.TryGetMuzzle(out var muzzle)) origin=muzzle;
            return new BallisticPath(origin, launch * weapon.LaunchSpeed, Physics.gravity);
        }*/
        public virtual BallisticPath GetShot(Vector3 direction, WeaponConfigSO weapon)
        {
            Vector3 launch = (direction.normalized + Vector3.up * 0.24f).normalized;
            Vector3 origin = transform.position + Vector3.up * (motor.height * 0.72f);
            return new BallisticPath(origin, launch * weapon.LaunchSpeed, Physics.gravity);
        }


        protected virtual Collider LockForStrike(float range) => null;

        public void Strike(Vector3 facing, float range, int damage)
        {
            Collider locked=LockForStrike(range);
            if(locked)
            {
                // FindLock has already confirmed this collider in the melee overlap and checked both sight lines.
                DealHit(locked.GetComponentInParent<IDamageable>(),damage,true);
                return;
            }
            facing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            if (facing == Vector3.zero) facing = transform.forward;
            Vector3 chest = transform.position + Vector3.up * (motor.height * 0.58f);
            float width = Mathf.Min(0.45f, range * 0.5f);
            IDamageable nearest = null;
            float best = float.PositiveInfinity;
            foreach (Collider hit in Physics.OverlapCapsule(chest + facing * width, chest + facing * (range - width),
                width, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                IDamageable target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                Vector3 point = hit.ClosestPoint(chest);
                float distance = (point - chest).sqrMagnitude;
                if (distance > range * range || distance >= best) continue;
                if (Physics.Linecast(chest, point, out RaycastHit blocker, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && blocker.collider.GetComponentInParent<IDamageable>() != target) continue;
                best = distance;
                nearest = target;
            }
            DealHit(nearest,damage,true);
        }
    }
}
