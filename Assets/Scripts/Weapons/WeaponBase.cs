using UnityEngine;

namespace SOTR
{
    // Per-slot state. The config asset can be shared by any number of pickups and tributes.
    public abstract class WeaponBase
    {
        protected WeaponBase(WeaponConfigSO config) { Config = config; }

        public WeaponConfigSO Config { get; }
        public int StackCount { get; protected set; } = 1;
        public virtual float SpeedMultiplier => 1f;
        public virtual bool CanAim(TributeInventory inventory) => false;
        public virtual float Cooldown => Config.Cooldown;
        public abstract bool Attack(TributeCharacter owner, Vector3 direction, bool aiming);

        protected void Melee(TributeCharacter owner, Vector3 direction)
        {
            owner.Strike(direction, Config.MeleeRange, Config.MeleeDamage);
        }

        protected void Launch(TributeCharacter owner, Vector3 direction)
        {
            BallisticProjectile.Fire(owner, Config, owner.GetShot(direction, Config));
        }
    }
}
