using UnityEngine;
using UnityEngine.UI;

namespace SOTR
{
    // Only initialize geometry and colors on creation. Re-running setup preserves authored layout.
    internal static class ArenaUILayout
    {
        internal static readonly Color Gold = new Color(1f, .81f, .43f);
        internal static readonly Color Ink = new Color(.06f, .07f, .085f, .92f);
        internal static readonly Color Paper = new Color(1f, .97f, .87f);
        private static readonly Vector2 Center = new Vector2(.5f, .5f);

        private static RectTransform Rect(Transform parent, string name, float x, float y,
            float width, float height, Vector2 anchor)
        {
            var existing = parent.Find(name) as RectTransform;
            if (existing) return existing;
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal static GameObject Panel(Transform parent, string name, bool visible)
        {
            var existing = parent.Find(name);
            if (existing) return existing.gameObject;
            var rect = Rect(parent, name, 0, 0, 0, 0, Center);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.gameObject.SetActive(visible);
            return rect.gameObject;
        }

        internal static Image Box(Transform parent, string name, float x, float y, float width,
            float height, Color color, Vector2? anchor = null)
        {
            var rect = Rect(parent, name, x, y, width, height, anchor ?? Center);
            var image = rect.GetComponent<Image>();
            if (image) return image;
            image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Text Label(Transform parent, string name, string value, float x, float y,
            float width, float height, int size, Color color)
        {
            var rect = Rect(parent, name, x, y, width, height, Center);
            var text = rect.GetComponent<Text>();
            if (text)
            {
                // Existing scene labels also need the current language on setup.
                text.text = value;
                return text;
            }
            text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        internal static Button Action(Transform parent, string name, string caption, float y, bool primary = false)
        {
            var box = Box(parent, name, 0, y, 420, 68, primary ? Gold : new Color(.17f, .18f, .20f));
            box.raycastTarget = true;
            var button = ArenaInterface.EnsureComponent<Button>(box.gameObject);
            button.targetGraphic = box;
            Label(box.transform, "Label", caption, 0, 0, 410, 66, 32, primary ? Ink : Paper);
            return button;
        }

        internal static RectTransform ControlHints(Transform panel)
        {
            var group = Rect(panel, "ControlHintsGroup", 313, -232, 554, 182, Vector2.up);
            string[] lines =
            {
                "[WASD] Move  |  [Shift] Sprint",
                "[Shift + Space] Dodge Roll",
                "[Left Click] Attack  |  [Right Click] Aim / Throw",
                "[1 / 2] Switch Weapon",
                "[E] Pick Up  |  [Q] Heal  |  [G] Drop"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                string name = "Hint " + (i + 1);
                if (group.Find(name)) continue;
                var hint = Label(group, name, lines[i], 0, 72 - 36 * i, 554, 36, 22, Paper);
                hint.alignment = TextAnchor.MiddleLeft;
                ArenaInterface.EnsureComponent<Outline>(hint.gameObject);
            }
            return group;
        }

        internal static Image Bar(Transform parent, string name, float y, Color color, out Text label)
        {
            var back = Box(parent, name, 216, y, 360, 40, Ink, Vector2.up);
            var fill = Box(back.transform, "Fill", 0, 0, 0, 0, color);
            if (fill.rectTransform.anchorMin == Center && fill.rectTransform.anchorMax == Center)
            {
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = Vector2.one;
            }
            label = Label(back.transform, "Value", name, 0, 0, 350, 40, 24, Paper);
            return fill;
        }

        internal static Text Counter(Transform parent, string name, float x, float y, Vector2 anchor)
        {
            var box = Box(parent, name, x, y, 310, 54, Ink, anchor);
            return Label(box.transform, "Value", name, 0, 0, 304, 54, 25, Paper);
        }
    }
}
