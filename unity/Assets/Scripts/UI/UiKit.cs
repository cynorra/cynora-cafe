using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TarlaKafe.UI
{
    /// <summary>Shared look of the interface: palette, fonts, generated shapes and widget builders.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = Hex(0x4A2C1B);
        public static readonly Color InkSoft = Hex(0x8A6A52);
        public static readonly Color Cream = Hex(0xFFF6E3);
        public static readonly Color Paper = Hex(0xF3E2C0);
        public static readonly Color Wood = Hex(0x9A6238);
        public static readonly Color Honey = Hex(0xFFC233);
        public static readonly Color Leaf = Hex(0x6CC24A);
        public static readonly Color Berry = Hex(0xE8544A);
        public static readonly Color Grape = Hex(0x9B6BE0);
        public static readonly Color Sky = Hex(0x4DB4F0);
        public static readonly Color Locked = Hex(0xCDBFA8);

        public const int Caption = 22;
        public const int BodySize = 24;
        public const int Title = 30;
        public const int Number = 34;
        public const int Big = 42;

        private static Font _display, _body;
        public static Font Display => _display != null ? _display : _display = LoadFont("Fonts/BalooExtraBold");
        public static Font Body => _body != null ? _body : _body = LoadFont("Fonts/NunitoExtraBold");

        private static Font LoadFont(string path)
        {
            var font = Resources.Load<Font>(path);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        public static Color Shade(Color c, float factor) => new Color(c.r * factor, c.g * factor, c.b * factor, c.a);

        // ---------- generated sprites ----------

        private const int SpriteSize = 128;
        private const int SpriteRadius = 56;
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        private static Sprite RoundSprite(string key, Func<float, float, float, Color> pixel)
        {
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[SpriteSize * SpriteSize];
            const float half = SpriteSize / 2f;
            for (int y = 0; y < SpriteSize; y++)
            {
                for (int x = 0; x < SpriteSize; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - SpriteRadius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - SpriteRadius);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                              + Mathf.Min(Mathf.Max(qx, qy), 0f) - SpriteRadius;
                    pixels[y * SpriteSize + x] = pixel(d, x / (SpriteSize - 1f), y / (SpriteSize - 1f));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            const float border = SpriteRadius;
            sprite = Sprite.Create(texture, new Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            Sprites[key] = sprite;
            return sprite;
        }

        private static Sprite Solid => RoundSprite("solid", (d, u, v) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));

        /// <summary>Face of a raised button: slightly darker toward the bottom, with a bright upper rim.</summary>
        private static Sprite Glossy => RoundSprite("glossy", (d, u, v) =>
        {
            float shade = Mathf.Lerp(0.9f, 0.98f, v);
            float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 7f) / 4f) * Mathf.Clamp01((v - 0.55f) * 4f);
            shade = Mathf.Lerp(shade, 1.18f, rim);
            return new Color(shade, shade, shade, Mathf.Clamp01(0.5f - d));
        });

        private static Sprite Soft => RoundSprite("soft", (d, u, v) =>
        {
            float a = Mathf.Clamp01(-d / 26f);
            return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
        });

        // ---------- widgets ----------

        public static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Fixed-size rect pinned to a point of the parent. The pivot equals the anchor.</summary>
        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        private static Image Shape(RectTransform rect, Sprite sprite, Color color, float radius)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SpriteRadius / Mathf.Max(1f, radius);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Box(Transform parent, string name, Color color, float radius)
        {
            return Shape(Rect(name, parent), Solid, color, radius);
        }

        /// <summary>Drop shadow that extends past its parent; add it before the parent's visible children.</summary>
        public static void Shadow(Transform parent, float radius, float alpha = 0.32f)
        {
            var rect = Stretch(Rect("Shadow", parent), -10f, -18f, -10f, -2f);
            Shape(rect, Soft, new Color(0.18f, 0.08f, 0.02f, alpha), radius + 12f);
        }

        /// <summary>Bordered card: shadow, wooden/dark rim and a flat face. Returns the face.</summary>
        public static RectTransform Card(RectTransform root, Color face, Color rim, float radius, float rimWidth = 4f)
        {
            Shadow(root, radius);
            var edge = Box(root, "Rim", rim, radius);
            Stretch(edge.rectTransform);
            var inner = Box(root, "Face", face, radius - rimWidth);
            Stretch(inner.rectTransform, rimWidth, rimWidth, rimWidth, rimWidth);
            return inner.rectTransform;
        }

        /// <summary>Chunky raised button that sinks when pressed. Content goes into the returned face.</summary>
        public static RectTransform Button(RectTransform root, Color color, float radius, Action onClick)
        {
            const float lip = 8f;
            Shadow(root, radius);

            var edge = Box(root, "Edge", Shade(color, 0.52f), radius);
            Stretch(edge.rectTransform);
            edge.raycastTarget = true;

            var face = Rect("Face", root);
            Stretch(face, 3f, lip, 3f, 3f);
            Shape(face, Glossy, color, radius - 3f);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            root.gameObject.AddComponent<PressEffect>().Face = face;
            return face;
        }

        public static Text Label(Transform parent, string content, int size, Color color, Font font = null,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rect = Stretch(Rect("Text", parent));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font != null ? font : Display;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = text.font == Display ? 0.82f : 0.95f;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.text = content;
            return text;
        }

        /// <summary>Shrinks the text only when a long translation would not fit its box.</summary>
        public static Text Fit(Text text, int minSize)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = text.fontSize;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        /// <summary>White game lettering with a dark rim, for text on saturated colours.</summary>
        public static Text Outlined(Text text, Color outline, float width = 2.5f)
        {
            var effect = text.gameObject.AddComponent<TextOutline>();
            effect.Color = outline;
            effect.Width = width;
            return text;
        }

        public static Image Icon(Transform parent, Sprite sprite, float size, Vector2 anchor, Vector2 position)
        {
            var rect = Place(Rect("Icon", parent), anchor, position, new Vector2(size, size));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }

    /// <summary>Eight-way outline plus a heavier bottom edge (the built-in Outline leaves gaps).</summary>
    public class TextOutline : BaseMeshEffect
    {
        public Color Color = Color.black;
        public float Width = 2.5f;
        private static readonly List<UIVertex> Source = new List<UIVertex>();
        private static readonly List<UIVertex> Result = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper helper)
        {
            if (!IsActive()) return;
            Source.Clear();
            Result.Clear();
            helper.GetUIVertexStream(Source);
            Add(new Vector2(0f, -Width * 1.9f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Width);
            }
            Result.AddRange(Source);
            helper.Clear();
            helper.AddUIVertexTriangleStream(Result);
        }

        private void Add(Vector2 offset)
        {
            for (int i = 0; i < Source.Count; i++)
            {
                var v = Source[i];
                v.position += (Vector3)offset;
                Color32 c = Color;
                c.a = (byte)(c.a * v.color.a / 255);
                v.color = c;
                Result.Add(v);
            }
        }
    }

    /// <summary>Moves the face down onto its edge while the finger is on the button.</summary>
    public class PressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Face;
        private bool _down;

        public void OnPointerDown(PointerEventData eventData) => Set(true);
        public void OnPointerUp(PointerEventData eventData) => Set(false);
        public void OnPointerExit(PointerEventData eventData) => Set(false);
        private void OnDisable() => Set(false);

        private void Set(bool down)
        {
            if (_down == down || Face == null) return;
            _down = down;
            var shift = new Vector2(0f, down ? -5f : 5f);
            Face.offsetMin += shift;
            Face.offsetMax += shift;
        }
    }
}
