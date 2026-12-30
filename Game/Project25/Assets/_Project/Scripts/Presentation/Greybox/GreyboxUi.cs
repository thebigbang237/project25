using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Presentation.Greybox
{
    /// <summary>
    /// Small uGUI toolkit built from code: a canvas with a safe area, rounded panels and buttons whose
    /// shapes are generated at start-up (no image files), and labels. First pass of the real interface;
    /// the look will be refined with a proper typeface and icons.
    /// </summary>
    public sealed class GreyboxUi
    {
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        public readonly Transform Root;

        /// <summary>Parent for anything that must stay clear of notches, camera cut-outs and rounded corners.</summary>
        public readonly Transform SafeRoot;

        public readonly Font Font;
        /// <summary>The heavier cut, used wherever a label is asked for in bold.</summary>
        public readonly Font BoldFont;
        public readonly Sprite Rounded;
        public readonly Sprite Circle;

        /// <summary>Called whenever any button made by this toolkit is pressed (for the tap sound).</summary>
        public Action Clicked;
        private readonly bool _ownFont;

        public GreyboxUi()
        {
            // Baloo 2 (SIL Open Font License, see Resources/Fonts/Baloo2-LICENSE). Falls back to Unity's built-in font.
            var builtIn = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font = Resources.Load<Font>("Fonts/Baloo2-Medium") ?? builtIn;
            BoldFont = Resources.Load<Font>("Fonts/Baloo2-Bold") ?? Font;
            _ownFont = Font != builtIn;
            Rounded = MakeShape(96, 38);
            Circle = MakeShape(128, 64);

            var canvasGo = new GameObject("GreyboxCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Root = canvasGo.transform;

            var safeGo = new GameObject("Safe Area", typeof(RectTransform));
            var safe = (RectTransform)safeGo.transform;
            safe.SetParent(Root, false);
            var area = Screen.safeArea;
            float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
            safe.anchorMin = new Vector2(area.xMin / w, area.yMin / h);
            safe.anchorMax = new Vector2(area.xMax / w, area.yMax / h);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;
            SafeRoot = safe;

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                var module = es.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }
        }

        /// <summary>A white, anti-aliased rounded square. With radius = size / 2 it is a circle.</summary>
        private static Sprite MakeShape(int size, int radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Distance from the nearest corner centre; inside the straight parts this is zero.
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            int border = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        public RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A flat rectangle.</summary>
        public Image Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = MakeRect(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>A rectangle with rounded corners.</summary>
        public Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = Box(name, parent, anchor, position, size, color);
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            return image;
        }

        public Image FullScreenPanel(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(Root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, Color color, bool bold = false)
        {
            var text = MakeRect(name, parent, anchor, position, size).gameObject.AddComponent<Text>();
            // With our own typeface "bold" is a real heavier cut, not a fattened copy of the regular one.
            text.font = bold ? BoldFont : Font;
            text.fontSize = fontSize;
            text.fontStyle = bold && !_ownFont ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = true;
            return text;
        }

        public Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string label, int fontSize, Color color, Action onClick, out Text text)
        {
            var image = Panel(name, parent, anchor, position, size, color);
            return Wire(image, size, label, fontSize, onClick, out text);
        }

        public Button CircleButton(string name, Transform parent, Vector2 anchor, Vector2 position, float diameter, string label, int fontSize, Color color, Action onClick, out Text text)
        {
            var size = new Vector2(diameter, diameter);
            var image = Box(name, parent, anchor, position, size, color);
            image.sprite = Circle;
            return Wire(image, size, label, fontSize, onClick, out text);
        }

        private Button Wire(Image image, Vector2 size, string label, int fontSize, Action onClick, out Text text)
        {
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // A soft drop shadow and a clear pressed state, so buttons read as things to press.
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.38f);
            shadow.effectDistance = new Vector2(0f, -7f);
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (Clicked != null) Clicked();
                if (onClick != null) onClick();
            });
            text = Label("Text", image.transform, Middle, Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, Color.white, true);
            text.text = label;
            return button;
        }
    }
}
