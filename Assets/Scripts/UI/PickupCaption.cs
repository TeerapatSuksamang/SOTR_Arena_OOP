using System.Reflection;

namespace SOTR
{
    internal static class PickupCaption
    {
        // Ground pickup quantities are serialized privately. Resolve them once for the HUD.
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo Stack = typeof(WeaponPickup).GetField("stackCount", Fields);
        private static readonly FieldInfo Quantity = typeof(SupplyPickup).GetField("quantity", Fields);

        internal static string For(PickupItemBase item)
        {
            string name;
            int count = 1;
            if (item is WeaponPickup weapon)
            {
                name = weapon.Kind.ToString();
                if (weapon.Kind == WeaponKind.Axe && Stack?.GetValue(weapon) is int axes) count = axes;
            }
            else if (item is SupplyPickup supply)
            {
                if (Quantity?.GetValue(supply) is int amount) count = amount;
                name = supply.IsArrows ? "Arrows" : count > 1 ? "Medkits" : "Medkit";
            }
            else return "[E] Pick up";

            return count > 1 ? $"[E] Pick up {name} (x{count})" : $"[E] Pick up {name}";
        }
    }
}
