using System.Collections.Generic;
using UnityEngine;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Dựng hình mỏ quặng bằng code: đá tối có nhiều tinh thể phát sáng, vết nứt khi bị đập
    /// và đống đá vụn sau khi vỡ. Ba cấp xanh/đỏ/vàng dùng chung hình, khác bảng màu.
    /// </summary>
    public static class CrystalOreArt
    {
        const int Size = 48;
        const float PixelsPerUnit = 32f;

        /// <summary>Art pixel vẽ sẵn nằm trong Resources/Art/Ore (sinh bằng Tools/ore_art_gen.mjs).</summary>
        const string ResourceFolder = "Art/Ore/";
        const int OreVariants = 3;
        const int RubbleVariants = 2;

        struct Palette
        {
            public Color Rock, RockLight, RockDark, RockEdge;
            public Color Core, CoreLight, CoreDark, Glow;
        }

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Palette PaletteFor(CrystalTier tier)
        {
            switch (tier)
            {
                case CrystalTier.Red:
                    return new Palette
                    {
                        Rock = new Color32(49, 39, 42, 255),
                        RockLight = new Color32(82, 63, 66, 255),
                        RockDark = new Color32(27, 21, 24, 255),
                        RockEdge = new Color32(112, 82, 80, 255),
                        Core = new Color32(255, 74, 58, 255),
                        CoreLight = new Color32(255, 177, 155, 255),
                        CoreDark = new Color32(122, 20, 16, 255),
                        Glow = new Color32(255, 92, 64, 255)
                    };
                case CrystalTier.Gold:
                    return new Palette
                    {
                        Rock = new Color32(52, 45, 34, 255),
                        RockLight = new Color32(88, 75, 54, 255),
                        RockDark = new Color32(29, 24, 17, 255),
                        RockEdge = new Color32(124, 103, 68, 255),
                        Core = new Color32(255, 201, 60, 255),
                        CoreLight = new Color32(255, 246, 178, 255),
                        CoreDark = new Color32(138, 90, 0, 255),
                        Glow = new Color32(255, 215, 90, 255)
                    };
                default:
                    return new Palette
                    {
                        Rock = new Color32(40, 45, 55, 255),
                        RockLight = new Color32(71, 82, 98, 255),
                        RockDark = new Color32(21, 24, 31, 255),
                        RockEdge = new Color32(106, 121, 141, 255),
                        Core = new Color32(47, 168, 255, 255),
                        CoreLight = new Color32(168, 235, 255, 255),
                        CoreDark = new Color32(11, 74, 122, 255),
                        Glow = new Color32(87, 200, 255, 255)
                    };
            }
        }

        public static Sprite Build(CrystalTier tier, int variant, bool cracked)
        {
            string key = $"ore_{tier}_{variant}_{cracked}";
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

            string file = $"ore_{TierName(tier)}_{Mathf.Abs(variant) % OreVariants}" + (cracked ? "_cracked" : string.Empty);
            var painted = Load(file);
            if (painted != null)
            {
                cache[key] = painted;
                return painted;
            }

            var built = BuildProcedural(tier, variant, cracked);
            cache[key] = built;
            return built;
        }

        static string TierName(CrystalTier tier)
        {
            switch (tier)
            {
                case CrystalTier.Red: return "red";
                case CrystalTier.Gold: return "gold";
                default: return "blue";
            }
        }

        static Sprite Load(string file)
        {
            return Resources.Load<Sprite>(ResourceFolder + file);
        }

        static Sprite BuildProcedural(CrystalTier tier, int variant, bool cracked)
        {
            string key = $"ore_{tier}_{variant}_{cracked}";
            var palette = PaletteFor(tier);
            var texture = NewTexture();
            var random = new System.Random(variant * 977 + (int)tier * 131 + 17);
            float phase1 = (float)random.NextDouble() * 6.283f;
            float phase2 = (float)random.NextDouble() * 6.283f;

            DrawRock(texture, palette, phase1, phase2, variant);

            int cracks = cracked ? 5 : 2;
            for (int i = 0; i < cracks; i++) DrawCrack(texture, palette, random);

            Vector2[] shards =
            {
                new Vector2(-11f, 27f),
                new Vector2(-3f, 22f),
                new Vector2(6f, 24f),
                new Vector2(13f, 28f),
                new Vector2(-6f, 32f),
                new Vector2(2f, 31f)
            };

            int shardCount = cracked ? 3 : 6;
            for (int i = 0; i < shardCount; i++)
            {
                float height = 7f + (float)random.NextDouble() * 5f;
                float width = 3.2f + (float)random.NextDouble() * 2.4f;
                DrawShard(texture, palette, shards[i], width, height, random);
            }

            DrawPebbles(texture, palette, random);
            AddGlowTint(texture, palette, shards, shardCount);
            Outline(texture, palette.RockDark);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.42f),
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            return sprite;
        }

        public static Sprite BuildRubble(CrystalTier tier, int variant)
        {
            string key = $"rubble_{tier}_{variant}";
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

            string file = $"rubble_{TierName(tier)}_{Mathf.Abs(variant) % RubbleVariants}";
            var painted = Load(file);
            if (painted != null)
            {
                cache[key] = painted;
                return painted;
            }

            var built = BuildProceduralRubble(tier, variant);
            cache[key] = built;
            return built;
        }

        static Sprite BuildProceduralRubble(CrystalTier tier, int variant)
        {
            string key = $"rubble_{tier}_{variant}";
            var palette = PaletteFor(tier);
            var texture = NewTexture();
            var random = new System.Random(variant * 613 + (int)tier * 71 + 5);

            DrawRockChunk(texture, palette, 18f, 36f, 9f, 5f, random);
            DrawRockChunk(texture, palette, 29f, 37f, 8f, 4.5f, random);
            DrawRockChunk(texture, palette, 24f, 32f, 6f, 4f, random);
            DrawShard(texture, palette, new Vector2(20f, 35f), 2.6f, 5f, random, true);
            DrawShard(texture, palette, new Vector2(30f, 36f), 2.2f, 4f, random, true);
            Outline(texture, palette.RockDark);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.35f),
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            return sprite;
        }

        public static Sprite BuildGlow(CrystalTier tier)
        {
            string key = $"glow_{tier}";
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var glow = PaletteFor(tier).Glow;
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    var color = Color.Lerp(glow, Color.white, Mathf.Clamp01(1f - distance * 2.4f) * 0.5f);
                    color.a = alpha * 0.62f;
                    texture.SetPixel(x, y, color);
                }
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 48f);
            sprite.name = key;
            cache[key] = sprite;
            return sprite;
        }

        static Texture2D NewTexture()
        {
            return new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        static void DrawRock(Texture2D texture, Palette palette, float phase1, float phase2, int seed)
        {
            const float cx = 24f;
            const float cy = 30f;
            const float rx = 17f;
            const float ry = 12f;

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    float angle = Mathf.Atan2(ny, nx);
                    float wobble = 1f + 0.10f * Mathf.Sin(3f * angle + phase1) + 0.06f * Mathf.Sin(5f * angle + phase2);
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    if (radius > wobble) continue;

                    float noise = Hash(x, y, seed);
                    float t = Mathf.Clamp01((0.95f - ny) * 0.5f + noise * 0.28f);
                    var color = Color.Lerp(palette.RockDark, palette.RockLight, t);
                    if (nx < -0.25f && ny < -0.05f) color = Color.Lerp(color, palette.RockEdge, 0.45f);
                    if (ny > 0.42f) color = Color.Lerp(color, palette.RockDark, 0.5f);
                    texture.SetPixel(x, y, color);
                }
        }

        static void DrawRockChunk(Texture2D texture, Palette palette, float cx, float cy, float rx, float ry, System.Random random)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f) continue;
                    float t = Mathf.Clamp01((1f - ny) * 0.5f + (float)random.NextDouble() * 0.2f);
                    texture.SetPixel(x, y, Color.Lerp(palette.RockDark, palette.RockLight, t));
                }
        }

        static void DrawCrack(Texture2D texture, Palette palette, System.Random random)
        {
            float x = 24f + (float)(random.NextDouble() * 8f - 4f);
            float y = 27f + (float)(random.NextDouble() * 4f - 2f);
            int segments = 3 + random.Next(3);
            for (int s = 0; s < segments; s++)
            {
                x += (float)(random.NextDouble() * 6f - 3f);
                y += (float)(random.NextDouble() * 5f + 1f);
                int px = Mathf.RoundToInt(x);
                int py = Mathf.RoundToInt(y);
                if (px < 0 || py < 0 || px >= Size || py >= Size) break;
                if (texture.GetPixel(px, py).a < 0.5f) break;
                texture.SetPixel(px, py, palette.RockDark);
                if (px + 1 < Size && texture.GetPixel(px + 1, py).a > 0.5f)
                    texture.SetPixel(px + 1, py, Color.Lerp(palette.RockDark, palette.Rock, 0.4f));
            }
        }

        static void DrawShard(Texture2D texture, Palette palette, Vector2 center, float width, float height,
            System.Random random, bool dull = false)
        {
            float halfWidth = width * 0.5f;
            float tipY = center.y - height;
            float baseY = center.y + 1.5f;

            // dark rim
            FillShard(texture, center.x, tipY - 1f, baseY + 1f, halfWidth + 1f, palette.CoreDark);
            // body
            FillShard(texture, center.x, tipY, baseY, halfWidth, dull ? Color.Lerp(palette.CoreDark, palette.Core, 0.45f) : palette.Core);
            // lit left facet
            FillShard(texture, center.x - halfWidth * 0.35f, tipY + 1.5f, baseY - 0.5f, halfWidth * 0.5f,
                dull ? Color.Lerp(palette.Core, palette.CoreLight, 0.25f) : palette.CoreLight);
            // tip sparkle
            int tipX = Mathf.RoundToInt(center.x);
            int tipYInt = Mathf.RoundToInt(tipY);
            if (tipX >= 0 && tipX < Size && tipYInt >= 0 && tipYInt < Size)
                texture.SetPixel(tipX, tipYInt, Color.white);
            if (random.NextDouble() > 0.55)
            {
                int sx = Mathf.Clamp(tipX + random.Next(-1, 2), 0, Size - 1);
                int sy = Mathf.Clamp(tipYInt + random.Next(0, 2), 0, Size - 1);
                texture.SetPixel(sx, sy, Color.white);
            }
        }

        static void FillShard(Texture2D texture, float cx, float tipY, float baseY, float halfWidth, Color color)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float py = y + 0.5f;
                    if (py < tipY || py > baseY) continue;
                    float t = Mathf.InverseLerp(tipY, baseY, py);
                    float half = Mathf.Lerp(0.6f, halfWidth, t);
                    if (Mathf.Abs(x + 0.5f - cx) > half) continue;
                    texture.SetPixel(x, y, color);
                }
        }

        static void DrawPebbles(Texture2D texture, Palette palette, System.Random random)
        {
            for (int i = 0; i < 4; i++)
            {
                float cx = 10f + (float)random.NextDouble() * 28f;
                float cy = 39f + (float)random.NextDouble() * 4f;
                float rx = 1.6f + (float)random.NextDouble() * 2.2f;
                float ry = 1f + (float)random.NextDouble() * 1.4f;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float nx = (x + 0.5f - cx) / rx;
                        float ny = (y + 0.5f - cy) / ry;
                        if (nx * nx + ny * ny > 1f) continue;
                        texture.SetPixel(x, y, Color.Lerp(palette.Rock, palette.RockLight, 0.35f));
                    }
            }
        }

        static void AddGlowTint(Texture2D texture, Palette palette, Vector2[] shards, int count)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var pixel = texture.GetPixel(x, y);
                    if (pixel.a < 0.5f) continue;
                    if (pixel.r > palette.RockLight.r + 0.12f || pixel.g > palette.RockLight.g + 0.12f) continue;

                    float nearest = 999f;
                    for (int i = 0; i < count; i++)
                    {
                        float dx = x + 0.5f - shards[i].x;
                        float dy = y + 0.5f - (shards[i].y - 3f);
                        nearest = Mathf.Min(nearest, Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    if (nearest > 6f) continue;
                    float strength = Mathf.Clamp01(1f - nearest / 6f) * 0.30f;
                    texture.SetPixel(x, y, Color.Lerp(pixel, palette.Glow, strength));
                }
        }

        static void Outline(Texture2D texture, Color outlineColor)
        {
            var copy = texture.GetPixels();
            int width = texture.width;
            int height = texture.height;

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (copy[y * width + x].a > 0.05f) continue;
                    bool near = false;
                    if (x > 0 && copy[y * width + x - 1].a > 0.4f) near = true;
                    if (!near && x < width - 1 && copy[y * width + x + 1].a > 0.4f) near = true;
                    if (!near && y > 0 && copy[(y - 1) * width + x].a > 0.4f) near = true;
                    if (!near && y < height - 1 && copy[(y + 1) * width + x].a > 0.4f) near = true;
                    if (near) texture.SetPixel(x, y, outlineColor);
                }
            texture.Apply();
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int value = x * 374761393 + y * 668265263 + seed * 1274126177;
                value = (value ^ (value >> 13)) * 1274126177;
                value ^= value >> 16;
                return (value & 0x7fffffff) / (float)0x7fffffff;
            }
        }
    }
}
