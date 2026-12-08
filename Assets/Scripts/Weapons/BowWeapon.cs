using UnityEngine;

namespace SOTR
{
    public sealed class BowWeapon : WeaponBase
    {
        public BowWeapon(WeaponConfigSO config) : base(config) { }
        public override bool CanAim(TributeInventory inventory) => inventory.Arrows > 0;

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            if (!aiming || !owner.Inventory.UseArrow()) return false;
            Launch(owner, direction);
            return true;
        }
    }
}
