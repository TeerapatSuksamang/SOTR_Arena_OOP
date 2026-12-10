using UnityEngine;

namespace SOTR
{
    public sealed class TrainingLoadoutDisplay : MonoBehaviour
    {
        private TributeInventory inventory;
        private void Start() => inventory = GetComponent<TributeInventory>();

        private void OnGUI()
        {
            if (MatchManager.Instance || inventory == null) return;
            GUILayout.BeginArea(new Rect(12f, 12f, 440f, 105f), GUI.skin.box);
            GUILayout.Label(Slot(0) + "     " + Slot(1));
            GUILayout.Label($"Arrows  {inventory.Arrows}     Medkits  {inventory.Medkits}");
            GUILayout.Label("E  Pick up / swap     G  Drop     1 / 2 or wheel  Select");
            GUILayout.Label("Hold RMB to aim     LMB to attack     Q to heal");
            GUILayout.EndArea();
        }

        private string Slot(int index)
        {
            WeaponBase weapon = inventory.InSlot(index);
            string name = weapon == null ? "Unarmed" : weapon.Config.Kind.ToString();
            if (weapon is AxeWeapon) name += $" x{weapon.StackCount}";
            return $"{(index == inventory.ActiveSlot ? "► " : "")}{index + 1}   {name}";
        }
    }
}
