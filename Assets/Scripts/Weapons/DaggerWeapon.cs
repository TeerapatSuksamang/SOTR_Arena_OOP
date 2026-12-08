using UnityEngine;

namespace SOTR
{
    public sealed class DaggerWeapon : WeaponBase
    {
        public DaggerWeapon(WeaponConfigSO config) : base(config) { }

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            owner.Inventory.Thrust(0.45f);
            Melee(owner, direction);
            return true;
        }
    }
}
