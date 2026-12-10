using UnityEngine;

namespace SOTR
{
    [CreateAssetMenu(menuName = "SOTR/Weapon Config")]
    public sealed class WeaponConfigSO : ScriptableObject
    {
        [SerializeField] private WeaponKind kind;
        [SerializeField, HideInInspector] private WeaponKind defaultsFor;
        [Header("Combat tuning")]
        [SerializeField, Min(0f)] private float meleeRange = DaggerRange;
        [SerializeField, Min(0)] private int meleeDamage = 15;
        [SerializeField, Min(0.01f)] private float cooldown = 0.3f;
        [SerializeField, Min(0)] private int projectileDamage;
        [SerializeField, Min(0f)] private float launchSpeed;
        [SerializeField] private GameObject visualPrefab = null;

        [Header("Hand grip (socket-local)")]
        [SerializeField] private Vector3 gripPositionOffset = Vector3.zero, gripRotationOffset = Vector3.zero;
        [SerializeField] private Vector3 gripScale = Vector3.one;
        [SerializeField] private bool useLeftHandSocket;
        [Header("Weapon-specific grip corrections")]
        [SerializeField] private Vector3 bowGripEuler=new Vector3(0,180,0);
        [SerializeField] private Vector3 tridentGripEuler=new Vector3(80,0,0);
        [SerializeField] private Vector3 tridentGripTranslation=new Vector3(0,-0.04f,0.12f);
        [SerializeField, Min(0)] private float thrustReach=0.60f;
        [Header("Bow aim and draw")]
        [SerializeField] private Vector3 muzzleLocalOffset=new Vector3(0,0,0.32f);
        [SerializeField, Range(-90,90)] private float bowAimTorsoYawOffset=65f;
        [SerializeField, Range(0.05f,0.95f)] private float bowHoldNormalizedTime=0.65f;
        [SerializeField, Min(0.05f)] private float bowCycleSeconds=1f, drawSpeed=1f, reverseSpeed=1.2f, releaseSpeed=1.4f;
        [SerializeField] private AnimationClip bowModelClip=null;
        public Vector3 MuzzleOffset => muzzleLocalOffset;
        public float TorsoYaw => bowAimTorsoYawOffset;
        public float HoldTime => bowHoldNormalizedTime;
        public float DrawRate => drawSpeed/bowCycleSeconds;
        public float CancelRate => reverseSpeed/bowCycleSeconds;
        public float ReleaseRate => releaseSpeed/bowCycleSeconds;
        public AnimationClip BowModelClip => bowModelClip;
        [Tooltip("Longitudinal shaft axis in the trident model's local space.")]
        [SerializeField] private Vector3 tridentShaftAxis=Vector3.up;
        public Vector3 ShaftAxis => VisualPrefab ? tridentShaftAxis.normalized : Vector3.forward;
        public float ThrustReach => thrustReach;
        public bool LeftHanded => useLeftHandSocket;
        public void AssignModel(GameObject model)
        {
            visualPrefab=model;
            useLeftHandSocket=kind==WeaponKind.Bow;
        }
        public void ApplyGrip(Transform model)
        {
            model.localPosition=gripPositionOffset+(kind==WeaponKind.Trident?tridentGripTranslation:Vector3.zero);
            model.localRotation=Quaternion.Euler(gripRotationOffset)*Quaternion.Euler(kind==WeaponKind.Bow?bowGripEuler:kind==WeaponKind.Trident && VisualPrefab?tridentGripEuler:Vector3.zero)*model.localRotation;
            model.localScale=Vector3.Scale(model.localScale,gripScale);
        }

        private const float DaggerRange = 2.25f;
        public WeaponKind Kind => kind;
        public float MeleeRange => meleeRange;
        public int MeleeDamage => meleeDamage;
        public float Cooldown => cooldown;
        public int ProjectileDamage => projectileDamage;
        public float LaunchSpeed => launchSpeed;
        public GameObject VisualPrefab => MatchManager.Config?.Model(kind) ?? visualPrefab;

        public void SetDefaults(WeaponKind type)
        {
            kind = defaultsFor = type;
            useLeftHandSocket=type==WeaponKind.Bow;
            meleeRange = DaggerRange;
            launchSpeed = 0f;
            projectileDamage = 0;
            switch (type)
            {
                case WeaponKind.Dagger:
                    cooldown = 0.3f;
                    meleeDamage = 15;
                    break;
                case WeaponKind.Trident:
                    meleeRange = 4f * DaggerRange;
                    cooldown = 0.6f;
                    meleeDamage = 25;
                    break;
                case WeaponKind.Axe:
                    cooldown = 0.8f;
                    meleeDamage = 30;
                    projectileDamage = 40;
                    launchSpeed = 15f;
                    break;
                case WeaponKind.Bow:
                    meleeRange = 0f;
                    meleeDamage = 0;
                    cooldown = 0.6f;
                    projectileDamage = 30;
                    launchSpeed = 29f;
                    break;
            }
        }

        private void OnValidate()
        {
            if (kind != defaultsFor) SetDefaults(kind);
        }

        public WeaponBase CreateWeapon(int count)
        {
            switch (kind)
            {
                case WeaponKind.Dagger: return new DaggerWeapon(this);
                case WeaponKind.Trident: return new TridentWeapon(this);
                case WeaponKind.Axe: return new AxeWeapon(this, count);
                case WeaponKind.Bow: return new BowWeapon(this);
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
