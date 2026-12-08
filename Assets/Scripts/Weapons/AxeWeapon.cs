using UnityEngine;

namespace SOTR
{
    public sealed class AxeWeapon : WeaponBase
    {
        public AxeWeapon(WeaponConfigSO config, int stackCount) : base(config)
        {
            StackCount = Mathf.Max(1,stackCount);
        }

        public override bool CanAim(TributeInventory inventory) => StackCount > 0;

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            if (!aiming)
            {
                owner.Inventory.Thrust(0.55f);
                Melee(owner, direction);
                return true;
            }

            Launch(owner, direction);
            StackCount--;
            if (StackCount == 0) owner.Inventory.ClearSpent(this);
            return true;
        }
    }
}
