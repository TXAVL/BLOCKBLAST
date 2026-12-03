using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast.Unity
{
    public sealed class ProceduralSpriteFactory : IDisposable
    {
        public Sprite RoundedPanelSprite { get; }
        public Sprite BlockTileSprite { get; }
        public Sprite GemSprite { get; }
        public Sprite CellSprite { get; }
        public Sprite CrownSprite { get; }

        public Sprite IconReroll { get; }
        public Sprite IconBomb { get; }
        public Sprite IconLaser { get; }
        public Sprite IconShop { get; }
        public Sprite IconLevels { get; }
        public Sprite IconSettings { get; }
        public Sprite IconRestart { get; }

        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly List<Sprite> _sprites = new List<Sprite>();
        private bool _disposed;

        public ProceduralSpriteFactory()
        {
            RoundedPanelSprite = CreateManagedSprite(CreateRoundedTexture(64, 14), new Vector4(16, 16, 16, 16));
            BlockTileSprite = CreateManagedSprite(CreateBevelBlockTexture(64, 11), Vector4.zero);
            CellSprite = CreateManagedSprite(CreateRoundedTexture(64, 7), Vector4.zero);
            CrownSprite = CreateManagedSprite(CreateCrownIconTexture(96), Vector4.zero);
            GemSprite = CreateManagedSprite(CreateDiamondGemTexture(64), Vector4.zero);

            IconReroll = CreateManagedSprite(CreateRerollIconTexture(96), Vector4.zero);
            IconBomb = CreateManagedSprite(CreateBombIconTexture(96), Vector4.zero);
            IconLaser = CreateManagedSprite(CreateLaserIconTexture(96), Vector4.zero);
            IconShop = CreateManagedSprite(CreateShopIconTexture(96), Vector4.zero);
            IconLevels = CreateManagedSprite(CreateLevelsIconTexture(96), Vector4.zero);
            IconSettings = CreateManagedSprite(CreateSettingsIconTexture(96), Vector4.zero);
            IconRestart = CreateManagedSprite(CreateRestartIconTexture(96), Vector4.zero);
        }

        public static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                return font;
            }

            return Font.CreateDynamicFontFromOSFont("Arial", 32);
        }

        private Sprite CreateManagedSprite(Texture2D tex, Vector4 border)
        {
            _textures.Add(tex);
            Sprite sp = border == Vector4.zero
                ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f)
                : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            _sprites.Add(sp);
            return sp;
        }

        private static Texture2D CreateBlankTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            return tex;
        }

        private static Texture2D CreateRoundedTexture(int size, int cornerRadius)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = ComputeRoundedAlpha(x + 0.5f, y + 0.5f, size, cornerRadius);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Four lit facets around a flat face. Tinting multiplies, so the face stays below 1.0
        // to leave headroom for the brighter top edge.
        private static Texture2D CreateBevelBlockTexture(int size, int bevel)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float left = x + 0.5f;
                    float right = size - left;
                    float bottom = y + 0.5f;
                    float top = size - bottom;
                    float edge = Mathf.Min(Mathf.Min(left, right), Mathf.Min(top, bottom));

                    float shade = 0.84f;
                    if (edge < bevel)
                    {
                        if (edge == top) shade = 1f;
                        else if (edge == left) shade = 0.92f;
                        else if (edge == right) shade = 0.68f;
                        else shade = 0.55f;
                    }

                    float alpha = ComputeRoundedAlpha(left, bottom, size, 6f);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateCrownIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float s = size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;

                    bool band = Mathf.Abs(px) <= s * 0.36f && py >= -s * 0.30f && py <= -s * 0.18f;
                    float alpha = band ? 1f : 0f;
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(-s * 0.36f, -s * 0.12f), new Vector2(-s * 0.40f, s * 0.24f), new Vector2(0f, -s * 0.12f)));
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(-s * 0.24f, -s * 0.12f), new Vector2(0f, s * 0.34f), new Vector2(s * 0.24f, -s * 0.12f)));
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(0f, -s * 0.12f), new Vector2(s * 0.40f, s * 0.24f), new Vector2(s * 0.36f, -s * 0.12f)));

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateDiamondGemTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float radius = size * 0.42f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - half);
                    float dy = Mathf.Abs((y + 0.5f) - half);
                    float manhattan = dx + dy;

                    if (manhattan <= radius)
                    {
                        float edgeAlpha = Mathf.Clamp01((radius - manhattan) * 0.85f + 0.5f);
                        float inner = manhattan / radius;
                        float brightness = Mathf.Lerp(1.0f, 0.85f, inner);
                        if ((x + 0.5f) < half && (y + 0.5f) > half && inner < 0.72f)
                        {
                            brightness = 1.0f;
                        }

                        pixels[y * size + x] = new Color(brightness, brightness, 1f, edgeAlpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Circular twin refresh arrows icon
        private static Texture2D CreateRerollIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rOuter = size * 0.36f;
            float rInner = size * 0.23f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(px * px + py * py);
                    float ang = Mathf.Atan2(py, px) * Mathf.Rad2Deg; // -180..180

                    float alpha = 0f;
                    // Two opposite arcs
                    bool inArc1 = ang >= 20f && ang <= 165f;
                    bool inArc2 = ang <= -15f && ang >= -160f;
                    if (inArc1 || inArc2)
                    {
                        float dRing = Mathf.Max(dist - rOuter, rInner - dist);
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(1.2f - dRing));
                    }

                    // Two arrow heads
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(size * 0.29f, size * 0.14f),
                        new Vector2(size * 0.14f, size * 0.10f),
                        new Vector2(size * 0.26f, -size * 0.02f)));
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(-size * 0.29f, -size * 0.14f),
                        new Vector2(-size * 0.14f, -size * 0.10f),
                        new Vector2(-size * 0.26f, size * 0.02f)));

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Classic Bomb with fuse & bright spark
        private static Texture2D CreateBombIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            Vector2 bodyCenter = new Vector2(-size * 0.04f, -size * 0.07f);
            float bodyR = size * 0.29f;
            Vector2 capCenter = new Vector2(size * 0.13f, size * 0.14f);
            Vector2 sparkCenter = new Vector2(size * 0.26f, size * 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    Vector2 p = new Vector2(px, py);

                    float alpha = 0f;
                    float bodyDist = Vector2.Distance(p, bodyCenter);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(bodyR - bodyDist + 1f));

                    // Bomb cap
                    float capDist = Vector2.Distance(p, capCenter);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(size * 0.08f - capDist + 1f));

                    // Fuse line
                    float fuseDist = SegmentDistance(p, capCenter, sparkCenter);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(size * 0.032f - fuseDist + 0.8f));

                    // Star spark at fuse tip
                    float sdx = Mathf.Abs(px - sparkCenter.x);
                    float sdy = Mathf.Abs(py - sparkCenter.y);
                    float sparkDiamond = sdx + sdy;
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(size * 0.10f - sparkDiamond + 1f));

                    // Subtle glossy highlight on upper-left of bomb sphere
                    float shade = 1f;
                    float hlDist = Vector2.Distance(p, bodyCenter + new Vector2(-bodyR * 0.35f, bodyR * 0.35f));
                    if (bodyDist < bodyR && hlDist < bodyR * 0.22f)
                    {
                        shade = 1.25f;
                    }

                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Sharp Neon Lightning Bolt (Laser Blast)
        private static Texture2D CreateLaserIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            Vector2 a = new Vector2(size * 0.06f, size * 0.38f);
            Vector2 b = new Vector2(-size * 0.22f, -size * 0.02f);
            Vector2 c = new Vector2(size * 0.03f, -size * 0.02f);

            Vector2 d = new Vector2(-size * 0.06f, -size * 0.38f);
            Vector2 e = new Vector2(size * 0.22f, size * 0.02f);
            Vector2 f = new Vector2(-size * 0.03f, size * 0.02f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;

                    float alpha = Mathf.Max(
                        TriangleAlpha(px, py, a, b, c),
                        TriangleAlpha(px, py, d, e, f));

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Shopping Bag icon (VIP Shop)
        private static Texture2D CreateShopIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;

                    float alpha = 0f;
                    // Bag body rectangle
                    float bx = Mathf.Abs(px) - size * 0.27f;
                    float by = Mathf.Abs(py + size * 0.08f) - size * 0.23f;
                    float bagSdf = Mathf.Max(bx, by);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(1.2f - bagSdf));

                    // Handle arch on top
                    Vector2 hCenter = new Vector2(0f, size * 0.14f);
                    float hDist = Vector2.Distance(new Vector2(px, py), hCenter);
                    if (py >= size * 0.12f)
                    {
                        float dArch = Mathf.Max(hDist - size * 0.17f, size * 0.105f - hDist);
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(1.2f - dArch));
                    }

                    // Small cutout star/diamond in center of bag for detail
                    float cx = Mathf.Abs(px);
                    float cy = Mathf.Abs(py + size * 0.08f);
                    if (cx + cy < size * 0.09f)
                    {
                        alpha *= 0.25f;
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // 2x2 Grid icon (Levels / Modes)
        private static Texture2D CreateLevelsIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float offset = size * 0.18f;
            float sqHalf = size * 0.125f;

            Vector2[] centers =
            {
                new Vector2(-offset, offset),
                new Vector2(offset, offset),
                new Vector2(-offset, -offset),
                new Vector2(offset, -offset)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float alpha = 0f;

                    for (int i = 0; i < centers.Length; i++)
                    {
                        float dx = Mathf.Abs(px - centers[i].x) - sqHalf;
                        float dy = Mathf.Abs(py - centers[i].y) - sqHalf;
                        float d = Mathf.Max(dx, dy);
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(1.2f - d));
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // 8-tooth Gear Cog icon (Settings)
        private static Texture2D CreateSettingsIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rBase = size * 0.27f;
            float rTooth = size * 0.085f;
            float rHole = size * 0.125f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(px * px + py * py);
                    float ang = Mathf.Atan2(py, px);

                    float wave = Mathf.Cos(ang * 8f);
                    float outer = rBase + (wave > 0.15f ? rTooth : 0f);

                    float dGear = Mathf.Max(dist - outer, rHole - dist);
                    float alpha = Mathf.Clamp01(1.3f - dGear);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Single circular Restart Arrow icon
        private static Texture2D CreateRestartIconTexture(int size)
        {
            var tex = CreateBlankTexture(size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rOuter = size * 0.34f;
            float rInner = size * 0.22f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(px * px + py * py);
                    float ang = Mathf.Atan2(py, px) * Mathf.Rad2Deg;

                    float alpha = 0f;
                    // 280-degree open ring
                    if (ang < 40f || ang > 115f)
                    {
                        float dRing = Mathf.Max(dist - rOuter, rInner - dist);
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(1.2f - dRing));
                    }

                    // Arrow head pointing clockwise at top-right
                    alpha = Mathf.Max(alpha, TriangleAlpha(px, py,
                        new Vector2(size * 0.26f, size * 0.25f),
                        new Vector2(size * 0.05f, size * 0.29f),
                        new Vector2(size * 0.22f, size * 0.08f)));

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static float TriangleAlpha(float px, float py, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 p = new Vector2(px, py);
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);

            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos) ? 1f : 0f;
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static float ComputeRoundedAlpha(float x, float y, float size, float radius)
        {
            float dx = 0f;
            float dy = 0f;

            if (x < radius) dx = radius - x;
            else if (x > size - radius) dx = x - (size - radius);

            if (y < radius) dy = radius - y;
            else if (y > size - radius) dy = y - (size - radius);

            if (dx <= 0f || dy <= 0f)
            {
                return 1f;
            }

            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(radius - dist + 0.75f);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i] != null) UnityEngine.Object.Destroy(_sprites[i]);
            }
            for (int i = 0; i < _textures.Count; i++)
            {
                if (_textures[i] != null) UnityEngine.Object.Destroy(_textures[i]);
            }
            _sprites.Clear();
            _textures.Clear();
        }
    }
}
