using UnityEngine;

namespace SOTR
{
    public sealed class TridentWeapon : WeaponBase
    {
        public TridentWeapon(WeaponConfigSO config) : base(config) { }

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            owner.Inventory.Thrust(Mathf.Max(0.5f, Config.MeleeRange - 1.4f));
            Melee(owner, direction);
            return true;
        }
    }
}
