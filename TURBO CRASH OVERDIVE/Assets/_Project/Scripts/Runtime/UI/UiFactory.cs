using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TurboCrash
{
    /// <summary>Helpers para construir la UI por código (sin prefabs de UI).</summary>
    public static class UiFactory
    {
        public static readonly Color Cyan = new Color32(0x00, 0xF0, 0xFF, 0xFF);
        public static readonly Color Plasma = new Color32(0x00, 0x77, 0xFF, 0xFF);
        public static readonly Color Alarm = new Color32(0xFF, 0x1E, 0x42, 0xFF);
        public static readonly Color Orange = new Color32(0xFF, 0x7A, 0x00, 0xFF);
        public static readonly Color Magenta = new Color32(0x88, 0x1B, 0x59, 0xFF);
        public static readonly Color Abyss = new Color32(0x02, 0x24, 0x4D, 0xFF);
        public static readonly Color Void = new Color32(0x15, 0x03, 0x37, 0xFF);

        static Font _font;
        public static Font DefaultFont
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent = null, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (ObjectCompat.Find<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Text Label(string name, Transform parent, string text, int size, TextAnchor align, Color color,
                                 Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box)
        {
            var rt = Rect(name, parent, anchor, anchor, pivot, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static Image Panel(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent, anchor, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Stretch(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Barra horizontal: devuelve el relleno (se escala en X con pivot izquierdo).</summary>
        public static RectTransform Bar(string name, Transform parent, Color back, Color fill, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var bg = Panel(name, parent, back, anchor, pivot, pos, size);
            var f = Rect("Fill", bg.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(size.x - 6f, -6f));
            var img = f.gameObject.AddComponent<Image>();
            img.color = fill;
            img.raycastTarget = false;
            return f;
        }
    }

    public static class ObjectCompat
    {
        /// <summary>FindAnyObjectByType en Unity 2023+, FindObjectOfType en versiones anteriores.</summary>
        public static T Find<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
