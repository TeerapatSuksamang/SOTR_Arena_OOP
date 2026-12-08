using UnityEngine;

namespace SOTR
{
    [CreateAssetMenu(menuName = "SOTR/Weapon Config")]
    public sealed class WeaponConfigSO : ScriptableObject
    {
        [SerializeField] private WeaponKind kind;
        [SerializeField, HideInInspector] private WeaponKind defaultsFor;
        [SerializeField, Min(0f)] private float meleeRange = DaggerRange;
        [SerializeField, Min(0)] private int meleeDamage = 15;
        [SerializeField, Min(0.01f)] private float cooldown = 0.3f;
        [SerializeField, Min(0)] private int projectileDamage;
        [SerializeField, Min(0f)] private float launchSpeed;
        [SerializeField] private GameObject visualPrefab = null;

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
