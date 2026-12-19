using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KingKhufu.UI
{
    public static class UiFactory
    {
        public static GameObject Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }
        public static Image Image(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = Panel(parent, name, anchorMin, anchorMax, color);
            return go.GetComponent<Image>();
        }
        public static Text Text(Transform parent, string name, string value, Font font, int size, Vector2 anchorMin, Vector2 anchorMax, Color color, TextAnchor alignment = TextAnchor.UpperRight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = new Vector2(8f, 4f); rect.offsetMax = new Vector2(-8f, -4f);
            Text text = go.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.color = color; text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = ArabicText.Shape(value);
            return text;
        }
        public static Button Button(Transform parent, string label, Font font, Vector2 anchorMin, Vector2 anchorMax, UnityAction onClick)
        {
            GameObject go = Panel(parent, "Button_" + label, anchorMin, anchorMax, new Color(0.08f, 0.16f, 0.34f, 0.96f));
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.08f, 0.16f, 0.34f, 0.96f);
            colors.highlightedColor = new Color(0.12f, 0.38f, 0.55f, 1f);
            colors.pressedColor = new Color(0.75f, 0.52f, 0.10f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            Text(go.transform, "Label", label, font, 21, Vector2.zero, Vector2.one, Color.white, TextAnchor.MiddleCenter);
            return button;
        }
    }
}
