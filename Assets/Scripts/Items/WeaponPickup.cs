using UnityEngine;

namespace SOTR
{
    public sealed class WeaponPickup : PickupItemBase
    {
        [SerializeField] private WeaponConfigSO config;
        [SerializeField, Range(1, 2)] private int stackCount = 2;

        public void Configure(WeaponConfigSO weapon, int count)
        {
            config = weapon;
            stackCount = weapon.Kind == WeaponKind.Axe ? Mathf.Max(1,count) : 1;
        }

        public WeaponKind Kind => config.Kind;
        private void Start()
        {
            if (config == null) return;
            Transform first = WeaponVisuals.Make(transform, config);
            if (config.Kind == WeaponKind.Axe && stackCount >= 2)
            {
                first.localPosition += Vector3.left * 0.19f;
                Transform second = WeaponVisuals.Make(transform, config);
                second.localPosition += Vector3.right * 0.19f;
            }
        }

        protected override bool Collect(TributeInventory inventory)
        {
            if (config == null) return false;
            inventory.EquipPickup(config.CreateWeapon(stackCount));
            return true;
        }

        public static void Spawn(WeaponConfigSO config, int count, Vector3 surface)
        {
            var root = new GameObject(config.Kind + " Pickup");
            root.transform.position = surface + Vector3.up * 0.55f;
            var pickup=root.AddComponent<WeaponPickup>();
            pickup.IsRoundLoot=true;
            pickup.Configure(config,count);
        }
    }
}
