using UnityEngine;
using UnityEngine.UI;
using static SOTR.ArenaUILayout;

namespace SOTR
{
    [DisallowMultipleComponent]
    public sealed class InventoryIconSlot : MonoBehaviour
    {
        [SerializeField] private Image border, icon, ivoryBacking;
        [SerializeField] private Text count, fallback;
        private static readonly Color Inactive = new Color(.27f, .28f, .29f, .95f);

        internal static InventoryIconSlot Build(Transform panel, string name, float x, string key, bool weapon)
        {
            float width = weapon ? 176 : 154;
            float height = weapon ? 104 : 82;
            var root = Box(panel, name, x, 84, width, height, Inactive, new Vector2(.5f, 0));
            var slot = root.GetComponent<InventoryIconSlot>();
            if (slot) return slot;

            // Migrate the old text counter in place, keeping its scene object and references.
            slot = root.gameObject.AddComponent<InventoryIconSlot>();
            slot.border = root;
            var rect = root.rectTransform;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, 84);
            var face = Box(rect, "Face", 0, 0, -6, -6, Ink);
            face.rectTransform.anchorMin = Vector2.zero;
            face.rectTransform.anchorMax = Vector2.one;
            float iconX = weapon ? 0 : key.Length > 0 ? -8 : -26;
            float iconSize = weapon ? 78 : 52;
            if (weapon)
                slot.ivoryBacking = Box(rect, "Fist Backing", 0, 0, 84, 84, Paper);
            slot.icon = Box(rect, "Icon", iconX, 0, iconSize, iconSize, Color.white);
            if (slot.icon) slot.icon.preserveAspect = true;
            slot.fallback = Label(rect, "Missing Icon Label", "", iconX, 0, 86, 36, 17, Paper);
            if (key.Length > 0)
            {
                var badge = Box(rect, "Key Badge", -width / 2 + 24, height / 2 - 22, 36, 30, Gold);
                Label(badge.transform, "Key", key, 0, 0, 36, 30, 18, Ink);
            }

            slot.count = Label(rect, "Value", "", 0, 0, 54, 32, 22, Paper);
            if (slot.count)
            {
                var value = slot.count.rectTransform;
                value.SetAsLastSibling();
                value.anchoredPosition = new Vector2(width / 2 - 32, weapon ? -30 : 0);
                value.sizeDelta = new Vector2(54, 32);
                slot.count.fontSize = 22;
                slot.count.color = Paper;
                ArenaInterface.EnsureComponent<Outline>(value.gameObject);
            }
            return slot;
        }

        internal void Display(Sprite sprite, string missingLabel, string amount, bool fist, Color? highlight)
        {
            if (border) border.color = highlight ?? Inactive;
            if (ivoryBacking) ivoryBacking.enabled = fist && sprite;
            if (icon)
            {
                icon.sprite = sprite;
                icon.color = Color.white;
                icon.enabled = sprite;
            }
            if (fallback) fallback.text = sprite && icon ? "" : missingLabel;
            if (count) count.text = amount;
        }
    }
}
