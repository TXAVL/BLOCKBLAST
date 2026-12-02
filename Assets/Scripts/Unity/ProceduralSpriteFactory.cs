using System;
using UnityEngine;

namespace BlockBlast.Unity
{
    public sealed class ProceduralSpriteFactory : IDisposable
    {
        public Sprite RoundedPanelSprite { get; }
        public Sprite BlockTileSprite { get; }
        public Sprite GemSprite { get; }

        private readonly Texture2D _panelTexture;
        private readonly Texture2D _tileTexture;
        private readonly Texture2D _gemTexture;
        private bool _disposed;

        public ProceduralSpriteFactory()
        {
            _panelTexture = CreateRoundedTexture(64, 14, false);
            _tileTexture = CreateRoundedTexture(64, 12, true);
            _gemTexture = CreateDiamondGemTexture(64);

            RoundedPanelSprite = Sprite.Create(
                _panelTexture,
                new Rect(0, 0, _panelTexture.width, _panelTexture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(16, 16, 16, 16));

            BlockTileSprite = Sprite.Create(
                _tileTexture,
                new Rect(0, 0, _tileTexture.width, _tileTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);

            GemSprite = Sprite.Create(
                _gemTexture,
                new Rect(0, 0, _gemTexture.width, _gemTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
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

        private static Texture2D CreateRoundedTexture(int size, int cornerRadius, bool withBevel)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[size * size];
            float r = cornerRadius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = ComputeRoundedAlpha(x + 0.5f, y + 0.5f, size, r);
                    float shade = 1f;

                    if (withBevel && alpha > 0.01f)
                    {
                        float ny = (float)y / (size - 1);
                        float nx = (float)x / (size - 1);

                        shade = Mathf.Lerp(0.84f, 1.08f, ny);
                        if (ny > 0.86f || nx < 0.10f)
                        {
                            shade = Mathf.Min(1.18f, shade + 0.10f);
                        }
                        else if (ny < 0.12f || nx > 0.90f)
                        {
                            shade *= 0.85f;
                        }
                    }

                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateDiamondGemTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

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
                        // Bright white-gold core fading to crisp faceted rim
                        float brightness = Mathf.Lerp(1.0f, 0.85f, inner);
                        bool topLeftFacet = (x + 0.5f) < half && (y + 0.5f) > half;
                        if (topLeftFacet && inner < 0.72f)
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
            tex.Apply(false, false);
            return tex;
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
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (RoundedPanelSprite != null) UnityEngine.Object.Destroy(RoundedPanelSprite);
            if (BlockTileSprite != null) UnityEngine.Object.Destroy(BlockTileSprite);
            if (GemSprite != null) UnityEngine.Object.Destroy(GemSprite);
            if (_panelTexture != null) UnityEngine.Object.Destroy(_panelTexture);
            if (_tileTexture != null) UnityEngine.Object.Destroy(_tileTexture);
            if (_gemTexture != null) UnityEngine.Object.Destroy(_gemTexture);
        }
    }
}
