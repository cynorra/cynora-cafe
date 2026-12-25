using System;
using System.Collections.Generic;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.UI
{
    /// <summary>
    /// Draws the game's icons at runtime from signed-distance shapes (100x100 canvas, y up),
    /// so they stay smooth at any size and need no image assets.
    /// </summary>
    public static class IconFactory
    {
        private const int Size = 160;
        private const float Rim = 3.6f;
        private static readonly Color Dark = UiKit.Hex(0x4A2C1B);
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private delegate float Sdf(Vector2 p);

        private struct Layer
        {
            public Sdf Shape;
            public Color Color;
            public bool Outline;
        }

        private class Art
        {
            public readonly List<Layer> Layers = new List<Layer>();
            public void Add(Sdf shape, int rgb, float alpha = 1f)
            {
                var c = UiKit.Hex(rgb);
                c.a = alpha;
                Layers.Add(new Layer { Shape = shape, Color = c, Outline = true });
            }
            public void Flat(Sdf shape, int rgb, float alpha = 1f)
            {
                var c = UiKit.Hex(rgb);
                c.a = alpha;
                Layers.Add(new Layer { Shape = shape, Color = c });
            }
        }

        public static Sprite Crop(CropId id) => Get(id.ToString());
        public static Sprite Recipe(RecipeId id) => Get("R" + id);

        public static Sprite Get(string key)
        {
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var art = new Art();
            Draw(key, art);
            sprite = Rasterize(art);
            Cache[key] = sprite;
            return sprite;
        }

        // ---------- shapes ----------

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static Sdf Circle(float x, float y, float r) => p => (p - V(x, y)).magnitude - r;

        private static Sdf Ellipse(float x, float y, float rx, float ry, float degrees = 0f)
        {
            float a = -degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return p =>
            {
                var q = p - V(x, y);
                q = V(q.x * cos - q.y * sin, q.x * sin + q.y * cos);
                return (V(q.x / rx, q.y / ry).magnitude - 1f) * Mathf.Min(rx, ry);
            };
        }

        private static Sdf Box(float x, float y, float halfW, float halfH, float r = 0f) => p =>
        {
            var q = V(Mathf.Abs(p.x - x) - halfW + r, Mathf.Abs(p.y - y) - halfH + r);
            return V(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        };

        private static Sdf Line(float ax, float ay, float bx, float by, float r) => p =>
        {
            Vector2 a = V(ax, ay), ab = V(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - r;
        };

        private static Sdf Poly(params float[] xy)
        {
            var v = new Vector2[xy.Length / 2];
            for (int i = 0; i < v.Length; i++) v[i] = V(xy[i * 2], xy[i * 2 + 1]);
            return p =>
            {
                float d = (p - v[0]).sqrMagnitude, s = 1f;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
                {
                    Vector2 e = v[j] - v[i], w = p - v[i];
                    Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude);
                    d = Mathf.Min(d, b.sqrMagnitude);
                    bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            };
        }

        private static Sdf Union(params Sdf[] shapes) => p =>
        {
            float d = float.MaxValue;
            foreach (var s in shapes) d = Mathf.Min(d, s(p));
            return d;
        };

        private static Sdf Cut(Sdf from, Sdf remove) => p => Mathf.Max(from(p), -remove(p));
        private static Sdf Both(Sdf a, Sdf b) => p => Mathf.Max(a(p), b(p));
        private static Sdf Ring(Sdf shape, float width) => p => Mathf.Abs(shape(p)) - width;
        private static Sdf Round(Sdf shape, float r) => p => shape(p) - r;

        private static Sdf Star(float x, float y, float outer, float inner)
        {
            var pts = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? outer : inner;
                pts[i * 2] = x + Mathf.Cos(a) * r;
                pts[i * 2 + 1] = y + Mathf.Sin(a) * r;
            }
            return Poly(pts);
        }

        private static Sprite Rasterize(Art art)
        {
            var pixels = new Color[Size * Size];
            float unit = 100f / Size;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = V((x + 0.5f) * unit, (y + 0.5f) * unit);
                    var color = new Color(0f, 0f, 0f, 0f);
                    foreach (var layer in art.Layers)
                    {
                        float d = layer.Shape(p);
                        if (layer.Outline) Over(ref color, Dark, Mathf.Clamp01((Rim - d) / unit + 0.5f) * layer.Color.a);
                        Over(ref color, layer.Color, Mathf.Clamp01(-d / unit + 0.5f) * layer.Color.a);
                    }
                    pixels[y * Size + x] = color;
                }
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels(pixels);
            texture.Apply(true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void Over(ref Color under, Color over, float alpha)
        {
            if (alpha <= 0f) return;
            float a = alpha + under.a * (1f - alpha);
            float k = under.a * (1f - alpha);
            under = new Color((over.r * alpha + under.r * k) / a, (over.g * alpha + under.g * k) / a,
                (over.b * alpha + under.b * k) / a, a);
        }

        // ---------- drawings ----------

        private static void Draw(string key, Art art)
        {
            switch (key)
            {
                case "coin":
                    art.Add(Circle(50, 50, 43), 0xF2A516);
                    art.Flat(Circle(50, 53, 38), 0xFFCB2F);
                    art.Flat(Ring(Circle(50, 51, 28), 3f), 0xE8960C);
                    art.Flat(Star(50, 50, 19, 9), 0xFFF0A8);
                    art.Flat(Ellipse(33, 71, 11, 5, 40), 0xFFFFFF, 0.75f);
                    break;
                case "gem":
                    art.Add(Poly(26, 85, 74, 85, 95, 60, 50, 9, 5, 60), 0x8E5BE8);
                    art.Flat(Poly(26, 85, 74, 85, 66, 60, 34, 60), 0xD9C2FF);
                    art.Flat(Poly(5, 60, 26, 85, 34, 60), 0xB38CF7);
                    art.Flat(Poly(34, 60, 66, 60, 50, 12), 0xA879F5);
                    art.Flat(Poly(95, 60, 66, 60, 50, 12), 0x7343C9);
                    art.Flat(Ellipse(39, 76, 9, 4, 20), 0xFFFFFF, 0.8f);
                    break;
                case "star":
                    art.Add(Round(Star(50, 47, 43, 22), 3), 0xFF9A1F);
                    art.Flat(Star(50, 50, 33, 17), 0xFFC93C);
                    break;
                case "lock":
                    art.Add(Cut(Ring(Circle(50, 62, 20), 6), Box(50, 40, 40, 20)), 0xB9B2A8);
                    art.Add(Box(50, 38, 30, 26, 9), 0xF2B53A);
                    art.Flat(Union(Circle(50, 42, 7), Box(50, 32, 3.5f, 10, 2)), 0x4A2C1B);
                    break;
                case "water":
                    var drop = Union(Circle(50, 38, 28), Poly(50, 92, 26, 52, 74, 52));
                    art.Add(drop, 0x37A9EE);
                    art.Flat(Ellipse(38, 40, 7, 13, -15), 0xC9EEFF);
                    break;
                case "play":
                    art.Add(Round(Poly(30, 20, 30, 80, 80, 50), 6), 0xFFFFFF);
                    break;
                case "home":
                    art.Add(Box(50, 34, 30, 26, 4), 0xFFF3D8);
                    art.Add(Poly(50, 92, 6, 54, 94, 54), 0xE8544A);
                    art.Add(Box(50, 23, 10, 16, 6), 0x9A6238);
                    break;
                case "sprout":
                    art.Add(Ellipse(50, 20, 36, 13), 0x8B5530);
                    art.Add(Line(50, 24, 50, 56, 4), 0x5DAA3B);
                    art.Add(Ellipse(31, 62, 22, 12, -28), 0x7ECB4D);
                    art.Add(Ellipse(69, 70, 22, 12, 32), 0x6CC24A);
                    break;

                case "gear":
                    var cog = Circle(50, 50, 27);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        cog = Union(cog, Line(50, 50, 50 + Mathf.Cos(a) * 36, 50 + Mathf.Sin(a) * 36, 8));
                    }
                    art.Add(Cut(cog, Circle(50, 50, 12)), 0xB9B2A8);
                    break;
                case "book":
                    art.Add(Box(50, 48, 36, 40, 8), 0x9B6BE0);
                    art.Add(Box(55, 50, 28, 33, 4), 0xFFF3D8);
                    art.Flat(Union(Circle(49, 56, 8), Circle(62, 56, 8), Poly(42, 54, 69, 54, 55, 36)), 0xE8544A);
                    break;
                case "up":
                    art.Add(Round(Poly(50, 90, 12, 52, 34, 52, 34, 14, 66, 14, 66, 52, 88, 52), 3), 0x8BE05A);
                    break;
                case "share":
                    art.Add(Union(Line(28, 50, 72, 76, 5), Line(28, 50, 72, 24, 5)), 0xFFFFFF);
                    art.Add(Circle(28, 50, 15), 0xFFFFFF);
                    art.Add(Circle(72, 76, 15), 0xFFFFFF);
                    art.Add(Circle(72, 24, 15), 0xFFFFFF);
                    break;
                case "box":
                    art.Add(Box(50, 42, 38, 30, 5), 0xD98B32);
                    art.Add(Box(50, 74, 43, 10, 4), 0xF2B455);
                    art.Flat(Box(50, 45, 8, 28), 0xFFE0A0);
                    break;
                case "table":
                    art.Add(Box(50, 38, 6, 28, 3), 0x9A6238);
                    art.Add(Box(50, 12, 24, 6, 4), 0x9A6238);
                    art.Add(Ellipse(50, 68, 42, 16), 0xF2B455);
                    break;
                case "pot":
                    art.Add(Ellipse(34, 64, 12, 24, 35), 0x6CC24A);
                    art.Add(Ellipse(66, 64, 12, 24, -35), 0x5DAA3B);
                    art.Add(Ellipse(50, 70, 11, 26), 0x7ECB4D);
                    art.Add(Poly(24, 46, 76, 46, 68, 8, 32, 8), 0xD9673A);
                    break;
                case "bulb":
                    art.Add(Box(50, 22, 14, 14, 4), 0xB9B2A8);
                    art.Add(Circle(50, 60, 30), 0xFFD94A);
                    art.Flat(Ellipse(40, 70, 7, 11, -30), 0xFFFFFF);
                    break;
                case "bench":
                    art.Add(Box(24, 22, 6, 14, 2), 0x9A6238);
                    art.Add(Box(76, 22, 6, 14, 2), 0x9A6238);
                    art.Add(Box(50, 64, 40, 20, 8), 0x4DB4F0);
                    art.Add(Box(50, 40, 44, 11, 6), 0xE8544A);
                    break;

                case "Wheat":
                    art.Add(Line(50, 8, 50, 62, 3), 0xD99A22);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 40 + i * 15;
                        art.Add(Ellipse(37, y, 15, 7.5f, -48), 0xFFC83A);
                        art.Add(Ellipse(63, y, 15, 7.5f, 48), 0xF5B324);
                    }
                    art.Add(Ellipse(50, 84, 8, 14), 0xFFD95C);
                    break;
                case "Tomato":
                    art.Add(Ellipse(50, 43, 40, 36), 0xE84A3A);
                    art.Flat(Ellipse(33, 55, 11, 7, 38), 0xFFB7A5);
                    art.Add(Star(50, 73, 23, 8), 0x4E9E36);
                    art.Add(Line(50, 74, 54, 90, 3.5f), 0x4E9E36);
                    break;
                case "Strawberry":
                    art.Add(Round(Poly(50, 12, 19, 52, 22, 68, 42, 73, 58, 73, 78, 68, 81, 52), 7), 0xEA3F62);
                    foreach (var s in new[] { V(34, 58), V(52, 60), V(68, 57), V(42, 43), V(60, 42), V(50, 27) })
                        art.Flat(Ellipse(s.x, s.y, 2.6f, 4f), 0xFFE08A);
                    art.Add(Union(Ellipse(36, 77, 17, 7, 20), Ellipse(64, 77, 17, 7, -20), Ellipse(50, 80, 8, 11)), 0x5DAA3B);
                    break;
                case "Egg":
                    art.Add(Ellipse(61, 52, 27, 35, -12), 0xF0C998);
                    art.Add(Ellipse(40, 45, 28, 36, 10), 0xFFF3E0);
                    art.Flat(Ellipse(30, 60, 7, 11, -20), 0xFFFFFF);
                    break;
                case "Milk":
                    art.Add(Poly(27, 12, 73, 12, 73, 58, 62, 76, 38, 76, 27, 58), 0xF7FBFF);
                    art.Add(Box(50, 82, 15, 8, 3), 0x4DB4F0);
                    art.Flat(Box(50, 38, 23, 15), 0x4DB4F0);
                    art.Flat(Union(Circle(50, 35, 8), Poly(50, 51, 43, 39, 57, 39)), 0xFFFFFF);
                    break;
                case "Coffee":
                    art.Add(Ellipse(36, 56, 22, 31, 28), 0x8A4F2C);
                    art.Flat(Line(45, 78, 28, 34, 2.8f), 0x4A2412);
                    art.Add(Ellipse(63, 40, 22, 31, -22), 0xA06236);
                    art.Flat(Line(55, 62, 72, 19, 2.8f), 0x4A2412);
                    break;

                case "RBread":
                    art.Add(Union(Box(50, 38, 37, 22, 9), Ellipse(50, 56, 41, 23)), 0xD98B32);
                    art.Flat(Ellipse(50, 60, 32, 14), 0xF2B455);
                    art.Flat(Line(31, 53, 39, 68, 3), 0xFFE0A0);
                    art.Flat(Line(48, 55, 56, 71, 3), 0xFFE0A0);
                    art.Flat(Line(65, 53, 72, 66, 3), 0xFFE0A0);
                    break;
                case "RBlackCoffee":
                    Cup(art, 0xE8544A, 0x4A2412);
                    break;
                case "RLatte":
                    Cup(art, 0x4DB4F0, 0xC98B52);
                    art.Flat(Union(Circle(39, 62, 5), Circle(49, 62, 5), Poly(34, 61, 54, 61, 44, 56)), 0xFFF3DC);
                    break;
                case "RTomatoSoup":
                    art.Add(Both(Ellipse(50, 50, 43, 36), Box(50, 28, 50, 22)), 0xF5EFE6);
                    art.Add(Box(50, 13, 18, 5, 3), 0xD8CBB8);
                    art.Add(Ellipse(50, 50, 43, 13), 0xF5EFE6);
                    art.Flat(Ellipse(50, 50, 36, 9), 0xE2552F);
                    art.Flat(Ellipse(42, 51, 6, 3, 20), 0x5DAA3B);
                    art.Add(Line(38, 70, 43, 82, 2.5f), 0xFFFFFF);
                    art.Add(Line(58, 70, 63, 84, 2.5f), 0xFFFFFF);
                    break;
                case "RGrilledSandwich":
                    art.Add(Round(Poly(12, 22, 88, 22, 50, 80), 6), 0xD98B32);
                    art.Flat(Poly(22, 28, 78, 28, 50, 72), 0xF8C56A);
                    art.Add(Line(18, 36, 80, 36, 4), 0x6CC24A);
                    art.Add(Line(24, 45, 74, 45, 4), 0xE84A3A);
                    art.Add(Round(Poly(30, 55, 70, 55, 50, 82), 4), 0xF2B455);
                    break;
                case "ROmelette":
                    art.Add(Ellipse(50, 36, 46, 26), 0xEAF3F7);
                    art.Flat(Ellipse(50, 37, 36, 19), 0xCFE0E8);
                    art.Add(Both(Ellipse(50, 42, 33, 30), Box(50, 62, 40, 24)), 0xFFC83A);
                    art.Flat(Circle(40, 50, 4), 0xE84A3A);
                    art.Flat(Circle(55, 56, 3.5f), 0x5DAA3B);
                    art.Flat(Circle(63, 47, 3.5f), 0xE84A3A);
                    break;
                case "RStrawberryLemonade":
                    Glass(art, 0xFF6F8E);
                    art.Add(Circle(70, 72, 14), 0xFFE14D);
                    art.Flat(Circle(70, 72, 9), 0xFFF6B0);
                    art.Add(Line(48, 50, 34, 94, 3), 0x5DAA3B);
                    break;
                case "RMilkshake":
                    Glass(art, 0xFFA9C0);
                    art.Add(Union(Circle(37, 71, 11), Circle(55, 76, 13), Circle(64, 69, 9), Box(50, 68, 24, 6, 3)), 0xFFF8EE);
                    art.Add(Circle(54, 89, 7), 0xE8374A);
                    break;
                case "RStrawberryTart":
                    art.Add(Poly(10, 52, 90, 52, 76, 20, 24, 20), 0xE0983C);
                    art.Add(Ellipse(50, 52, 40, 12), 0xFFE6A8);
                    art.Add(Circle(31, 58, 11), 0xEA3F62);
                    art.Add(Circle(69, 58, 11), 0xEA3F62);
                    art.Add(Circle(50, 62, 14), 0xEA3F62);
                    art.Flat(Circle(45, 67, 3), 0xFFB7C5);
                    break;
            }
        }

        private static void Cup(Art art, int body, int drink)
        {
            art.Add(Ellipse(48, 17, 42, 10), 0xF5EFE6);
            art.Add(Ring(Circle(74, 44, 13), 5), body);
            art.Add(Both(Ellipse(44, 62, 32, 46), Box(44, 40, 40, 22)), body);
            art.Add(Ellipse(44, 62, 32, 10), body);
            art.Flat(Ellipse(44, 62, 25, 7), drink);
            art.Add(Line(35, 76, 40, 90, 2.5f), 0xFFFFFF);
            art.Add(Line(52, 76, 57, 91, 2.5f), 0xFFFFFF);
        }

        private static void Glass(Art art, int drink)
        {
            art.Add(Poly(22, 70, 78, 70, 68, 8, 32, 8), 0xE6F7FF);
            art.Flat(Poly(27, 60, 73, 60, 65, 13, 35, 13), drink);
            art.Flat(Line(34, 55, 39, 20, 3), 0xFFFFFF, 0.65f);
        }
    }
}
