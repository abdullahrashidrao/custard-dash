using System;
using UnityEngine;
using UnityEngine.UI;

namespace WobbleRun
{
    /// <summary>Small helpers to build uGUI screens in code, in the game's cartoon style.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // filled again in GameRoot.Awake
    public static class Ui
    {
        public static Font font;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Anchor and pivot at the same point (0..1), then offset in reference pixels (1920x1080).</summary>
        public static RectTransform Place(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(string name, Transform parent, Color fill, bool outline = true)
        {
            var img = Image(name, parent, Art.RoundFill, fill, true);
            img.raycastTarget = true;
            if (outline)
            {
                var o = Image("Outline", img.transform, Art.RoundLine, Art.Brown, true);
                Fill(o.rectTransform);
            }
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = true)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = Art.Brown;
                o.effectDistance = new Vector2(size / 16f + 1f, -(size / 16f + 1f));
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = Art.Brown;
                s.effectDistance = new Vector2(0f, -(size / 10f + 1f));
            }
            return t;
        }

        public static Button Button(string name, Transform parent, string text, Color fill, Action onClick, int fontSize = 56, Sprite icon = null)
        {
            var img = Panel(name, parent, fill);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            b.colors = colors;
            b.onClick.AddListener(() => onClick?.Invoke());
            if (icon != null)
            {
                var ic = Image("Icon", img.transform, icon, Color.white);
                ic.preserveAspect = true;
                var rt = ic.rectTransform;
                if (string.IsNullOrEmpty(text)) { Fill(rt); rt.offsetMin = new Vector2(18, 18); rt.offsetMax = new Vector2(-18, -18); }
                else { rt.anchorMin = new Vector2(0.15f, 0.32f); rt.anchorMax = new Vector2(0.85f, 0.92f); rt.offsetMin = rt.offsetMax = Vector2.zero; }
            }
            if (!string.IsNullOrEmpty(text))
            {
                var l = Label("Text", img.transform, text, fontSize, Color.white);
                Fill(l.rectTransform);
                if (icon != null) { l.rectTransform.anchorMin = new Vector2(0, 0.04f); l.rectTransform.anchorMax = new Vector2(1, 0.32f); }
            }
            return b;
        }

        public static void SetText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }
    }

    /// <summary>Keeps its rectangle inside the phone's safe area (away from the notch).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        Vector2Int lastSize;
        RectTransform rt;

        void Awake() { rt = (RectTransform)transform; Apply(); }
        void Update() { if (Screen.safeArea != last || lastSize.x != Screen.width || lastSize.y != Screen.height) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var min = last.position; var max = last.position + last.size;
            rt.anchorMin = new Vector2(min.x / Screen.width, min.y / Screen.height);
            rt.anchorMax = new Vector2(max.x / Screen.width, max.y / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
