using UnityEngine;

namespace SOTR
{
    public sealed class TridentWeapon : WeaponBase
    {
        public TridentWeapon(WeaponConfigSO config) : base(config) { }

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            Melee(owner,direction);
            owner.Inventory.ThrustForward(owner.transform.forward,Config.ThrustReach);
            return true;
        }
    }
}
