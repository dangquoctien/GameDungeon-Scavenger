#if UNITY_EDITOR
using System.IO;
using DungeonCleaner.Dungeon;
using UnityEditor;
using UnityEngine;

namespace DungeonCleaner.EditorTools
{
    /// <summary>
    /// Bước 1 - THIẾT KẾ: sinh sprite PNG rồi bake 3 prefab hazard của mỏ hầm ngục:
    ///   AcidPool      - hồ axit ăn mòn, bọt sủi, quầng độc;
    ///   TrashMountain - núi rác/kim loại vụn của các ca "Anh hùng" để lại;
    ///   SparkArc      - hai cột phóng điện, tia lửa sẹt ngang phòng lớn.
    /// Prefab nằm ở Assets/Resources/Dungeon/Hazards để đặt vào scene bằng prefab instance thật.
    /// Menu: Tools -> Dungeon -> Hazards -> Build Hazard Prefabs
    /// </summary>
    public static class HazardPrefabBuilder
    {
        public const string SpriteFolder = "Assets/Art/Environments/Hazards";
        public const string PrefabFolder = "Assets/Resources/Dungeon/Hazards";

        private const string AcidPoolPath = PrefabFolder + "/AcidPool.prefab";
        private const string TrashMountainPath = PrefabFolder + "/TrashMountain.prefab";
        private const string SparkArcPath = PrefabFolder + "/SparkArc.prefab";

        private static readonly Color ToxicDeep = new Color(0.06f, 0.22f, 0.11f, 1f);
        private static readonly Color ToxicBright = new Color(0.35f, 0.95f, 0.28f, 1f);
        private static readonly Color RustDark = new Color(0.20f, 0.15f, 0.11f, 1f);
        private static readonly Color RustMid = new Color(0.36f, 0.27f, 0.17f, 1f);

        // Thứ tự vẽ: hazard nằm dưới tường (12) và dưới cửa (20).
        private const int AcidGlowOrder = 1;
        private const int AcidSurfaceOrder = 2;
        private const int AcidRimOrder = 3;
        private const int AcidBubbleOrder = 4;
        private const int TrashOrder = 8;
        private const int TrashGlintOrder = 9;
        private const int TrashGasOrder = 10;
        private const int SparkPylonOrder = 10;
        private const int SparkArcOrder = 11;

        [MenuItem("Tools/Dungeon/Hazards/Build Hazard Prefabs", false, 51)]
        public static void BuildPrefabs()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder(PrefabFolder);
            EnsureFolder("Assets/Art/Environments");
            EnsureFolder(SpriteFolder);

            Sprite acidTile = EnsureSprite("AcidTile", 16, 16, BuildAcidTile(), 16);
            Sprite acidRim = EnsureSprite("AcidRim", 16, 16, BuildAcidRim(), 16);
            Sprite bubble = EnsureSprite("Bubble", 8, 8, BuildBubble(), 16);
            Sprite trashTile = EnsureSprite("TrashTile", 16, 16, BuildTrashTile(), 16);
            Sprite shard = EnsureSprite("TrashShard", 8, 8, BuildShard(), 16);
            Sprite gas = EnsureSprite("GasPuff", 16, 16, BuildGasPuff(), 16);
            Sprite sparkLine = EnsureSprite("SparkLine", 64, 8, BuildSparkLine(), 16);
            Sprite glow = EnsureSprite("SparkGlow", 1, 1, new[] { new Color32(255, 255, 255, 255) }, 1);
            Sprite pylon = EnsureSprite("Pylon", 16, 16, BuildPylon(), 16);

            if (acidTile == null || acidRim == null || bubble == null || trashTile == null || shard == null ||
                gas == null || sparkLine == null || glow == null || pylon == null)
            {
                Debug.LogError("[Hazard] Thiếu sprite, huỷ bake prefab hazard.");
                return;
            }

            BuildAcidPool(acidTile, acidRim, bubble, gas);
            BuildTrashMountain(trashTile, shard, gas);
            BuildSparkArc(pylon, sparkLine, glow, gas);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Hazard] Đã bake 3 prefab hazard vào " + PrefabFolder +
                      " (AcidPool, TrashMountain, SparkArc). Bước 2: Tools > Dungeon > Hazards > Design Floor 2.");
        }

        [MenuItem("Tools/Dungeon/Hazards/Select Hazard Prefabs", false, 57)]
        public static void SelectPrefabs()
        {
            var acid = AssetDatabase.LoadAssetAtPath<GameObject>(AcidPoolPath);
            if (acid == null)
            {
                Debug.LogWarning("[Hazard] Chưa có prefab. Chạy Tools > Dungeon > Hazards > Build Hazard Prefabs trước.");
                return;
            }

            var selection = new Object[]
            {
                acid,
                AssetDatabase.LoadAssetAtPath<GameObject>(TrashMountainPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(SparkArcPath)
            };
            Selection.objects = selection;
            EditorGUIUtility.PingObject(acid);
        }

        // ------------------------------------------------------------- hồ axit

        private static void BuildAcidPool(Sprite acidTile, Sprite acidRim, Sprite bubble, Sprite gas)
        {
            const float w = HazardAnimator.AcidAuthoredWidth;
            const float h = HazardAnimator.AcidAuthoredHeight;

            var root = new GameObject("AcidPool");
            var animator = root.AddComponent<HazardAnimator>();
            animator.style = HazardStyle.AcidPool;
            animator.acidDeep = ToxicDeep;
            animator.acidBright = ToxicBright;

            animator.glow = Part(root.transform, "ToxicHaze", gas, new Color(0.42f, 1f, 0.42f, 0.30f),
                new Vector2(w * 1.15f, h * 1.2f), Vector2.zero, AcidGlowOrder, SpriteDrawMode.Simple);

            // Lớp đáy tối hơn một chút để miệng hồ có chiều sâu, không phẳng như tấm dán.
            Part(root.transform, "AcidDepth", acidTile, new Color(0.12f, 0.3f, 0.15f, 1f),
                new Vector2(w - 0.18f, h - 0.18f), Vector2.zero, AcidGlowOrder);

            animator.surface = Part(root.transform, "AcidSurface", acidTile, new Color(0.55f, 0.95f, 0.5f, 1f),
                new Vector2(w - 0.5f, h - 0.5f), Vector2.zero, AcidSurfaceOrder);

            // Gờ kim loại bị ăn mòn quanh miệng hồ.
            const float rim = 0.45f;
            Part(root.transform, "Rim_North", acidRim, Color.white, new Vector2(w, rim), new Vector2(0f, h * 0.5f - rim * 0.5f), AcidRimOrder);
            Part(root.transform, "Rim_South", acidRim, Color.white, new Vector2(w, rim), new Vector2(0f, -h * 0.5f + rim * 0.5f), AcidRimOrder);
            Part(root.transform, "Rim_East", acidRim, Color.white, new Vector2(rim, h - rim * 2f), new Vector2(w * 0.5f - rim * 0.5f, 0f), AcidRimOrder);
            Part(root.transform, "Rim_West", acidRim, Color.white, new Vector2(rim, h - rim * 2f), new Vector2(-w * 0.5f + rim * 0.5f, 0f), AcidRimOrder);

            Vector2[] bubbleOffsets =
            {
                new Vector2(-1.9f, -1.5f), new Vector2(0.4f, -1.7f), new Vector2(2.1f, -1.4f),
                new Vector2(-0.8f, -1.9f), new Vector2(1.3f, -1.8f)
            };
            var bubbles = new SpriteRenderer[bubbleOffsets.Length];
            for (int i = 0; i < bubbleOffsets.Length; i++)
            {
                float size = 0.34f + (i % 3) * 0.12f;
                bubbles[i] = Part(root.transform, "Bubble_" + i, bubble, new Color(0.75f, 1f, 0.7f, 0.85f),
                    new Vector2(size, size), bubbleOffsets[i], AcidBubbleOrder, SpriteDrawMode.Simple);
            }
            animator.bubbles = bubbles;

            Save(root, AcidPoolPath);
        }

        // -------------------------------------------------------------- núi rác

        private static void BuildTrashMountain(Sprite trashTile, Sprite shard, Sprite gas)
        {
            const float w = HazardAnimator.TrashAuthoredWidth;
            const float h = HazardAnimator.TrashAuthoredHeight;

            var root = new GameObject("TrashMountain");
            var animator = root.AddComponent<HazardAnimator>();
            animator.style = HazardStyle.TrashMountain;

            // Đống rác xếp thành 4 lớp thu nhỏ dần để bóng đổ có hình núi, không phải cái hộp.
            Part(root.transform, "Heap_Base", trashTile, new Color(0.82f, 0.80f, 0.76f, 1f),
                new Vector2(w, h * 0.62f), new Vector2(0f, h * 0.31f), TrashOrder);
            Part(root.transform, "Heap_Mid", trashTile, new Color(0.74f, 0.72f, 0.68f, 1f),
                new Vector2(w * 0.76f, h * 0.52f), new Vector2(-w * 0.06f, h * 0.62f), TrashOrder);
            Part(root.transform, "Heap_Top", trashTile, new Color(0.66f, 0.65f, 0.61f, 1f),
                new Vector2(w * 0.46f, h * 0.44f), new Vector2(w * 0.08f, h * 0.86f), TrashOrder);
            Part(root.transform, "Heap_Spill", trashTile, new Color(0.60f, 0.58f, 0.54f, 1f),
                new Vector2(w * 0.34f, h * 0.34f), new Vector2(w * 0.52f, h * 0.17f), TrashOrder);

            // Mảnh kim loại/vỏ hộp phản chiếu - nhấp nháy như kim loại lấp lánh.
            Vector2[] shardOffsets =
            {
                new Vector2(-1.4f, 0.6f), new Vector2(-0.2f, 1.3f), new Vector2(0.9f, 0.8f),
                new Vector2(1.7f, 0.35f), new Vector2(-0.9f, 0.25f), new Vector2(0.35f, 0.45f)
            };
            var glints = new SpriteRenderer[shardOffsets.Length];
            for (int i = 0; i < shardOffsets.Length; i++)
            {
                glints[i] = Part(root.transform, "Glint_" + i, shard, new Color(0.95f, 1f, 0.92f, 0.9f),
                    new Vector2(0.3f, 0.12f), shardOffsets[i], TrashGlintOrder, SpriteDrawMode.Simple);
                glints[i].transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
            }
            animator.bubbles = glints;

            Vector2[] gasOffsets = { new Vector2(-0.7f, 1.4f), new Vector2(1.1f, 1.3f) };
            var puffs = new SpriteRenderer[gasOffsets.Length];
            for (int i = 0; i < gasOffsets.Length; i++)
            {
                puffs[i] = Part(root.transform, "Gas_" + i, gas, new Color(0.62f, 1f, 0.42f, 0.32f),
                    new Vector2(1.3f, 1.3f), gasOffsets[i], TrashGasOrder, SpriteDrawMode.Simple);
            }
            animator.puffs = puffs;

            Save(root, TrashMountainPath);
        }

        // ------------------------------------------------------------- tia điện

        private static void BuildSparkArc(Sprite pylon, Sprite sparkLine, Sprite glow, Sprite gas)
        {
            const float length = HazardAnimator.SparkAuthoredLength;

            var root = new GameObject("SparkArc");
            var animator = root.AddComponent<HazardAnimator>();
            animator.style = HazardStyle.SparkArc;

            // Quầng điện mềm (sprite toả tròn) chứ không phải 1x1 kéo giãn thành khối chữ nhật.
            animator.glow = Part(root.transform, "ArcHaze", gas, new Color(0.45f, 0.9f, 1f, 0.22f),
                new Vector2(length * 1.02f, 1.3f), Vector2.zero, SparkPylonOrder, SpriteDrawMode.Simple);

            // Cột phóng điện hai đầu.
            float half = length * 0.5f;
            Part(root.transform, "Pylon_A", pylon, new Color(0.9f, 0.95f, 1f, 1f), new Vector2(0.95f, 1.55f), new Vector2(-half, 0f), SparkPylonOrder, SpriteDrawMode.Simple);
            Part(root.transform, "Pylon_B", pylon, new Color(0.9f, 0.95f, 1f, 1f), new Vector2(0.95f, 1.55f), new Vector2(half, 0f), SparkPylonOrder, SpriteDrawMode.Simple);

            var emitters = new[]
            {
                Part(root.transform, "Emitter_A", glow, new Color(0.7f, 1f, 1f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(-half, 0.5f), SparkArcOrder, SpriteDrawMode.Simple),
                Part(root.transform, "Emitter_B", glow, new Color(0.7f, 1f, 1f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(half, 0.5f), SparkArcOrder, SpriteDrawMode.Simple)
            };
            animator.emitters = emitters;

            // Ba tia sét răng cưa chạy ngang phòng, lệch nhau để dày như hồ quang.
            var arcs = new SpriteRenderer[3];
            float[] arcY = { 0.36f, 0.10f, 0.58f };
            float[] arcHeight = { 0.5f, 0.34f, 0.42f };
            float[] arcInset = { 0f, 0.8f, 1.6f };
            for (int i = 0; i < arcs.Length; i++)
            {
                arcs[i] = Part(root.transform, "Arc_" + i, sparkLine, new Color(0.85f, 1f, 1f, 0.95f),
                    new Vector2(length - 1.2f - arcInset[i], arcHeight[i]), new Vector2(0f, arcY[i]), SparkArcOrder, SpriteDrawMode.Simple);
                arcs[i].flipX = i % 2 == 1;
            }
            animator.arcs = arcs;

            Save(root, SparkArcPath);
        }

        // ------------------------------------------------------------ sinh sprite

        private static SpriteRenderer Part(Transform parent, string name, Sprite sprite, Color color,
            Vector2 size, Vector2 position, int order, SpriteDrawMode mode = SpriteDrawMode.Tiled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(position.x, position.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.drawMode = mode;
            sr.size = size;
            sr.sortingOrder = order;
            sr.sortingLayerID = 0;
            return sr;
        }

        private static void Save(GameObject root, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            if (prefab == null) Debug.LogError("[Hazard] Bake prefab thất bại: " + prefabPath);
        }

        private static Sprite EnsureSprite(string name, int width, int height, Color32[] pixels, int ppu)
        {
            string path = SpriteFolder + "/" + name + ".png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            ConfigureImporter(path, ppu);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ConfigureImporter(string path, int pixelsPerUnit)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        /// <summary>Nhiễu tất định - cùng một sprite mỗi lần bake.</summary>
        private static float Noise(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695040;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        /// <summary>Mặt hồ axit: vân xoáy độc, váng dầu, đốm ăn mòn.</summary>
        private static Color32[] BuildAcidTile()
        {
            const int size = 16;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ripple = 0.5f + 0.5f * Mathf.Sin(x * 0.55f + Mathf.Sin(y * 0.42f) * 1.7f);
                    float n = Noise(x, y, 7);
                    float v = Mathf.Clamp01(ripple * 0.55f + n * 0.45f);
                    Color c = Color.Lerp(ToxicDeep, ToxicBright, Mathf.Pow(v, 1.7f));

                    if (v > 0.88f) c = Color.Lerp(c, new Color(0.80f, 1f, 0.65f), 0.45f);
                    if (Noise(x / 2, y / 2, 3) > 0.9f) c = new Color(0.03f, 0.09f, 0.05f, 1f);
                    if (Noise(x, y, 19) > 0.97f) c = new Color(0.9f, 1f, 0.55f, 1f);

                    px[y * size + x] = c;
                }
            }
            return px;
        }

        /// <summary>Gờ hồ: kim loại gỉ, đinh tán, đốm ăn mòn xanh.</summary>
        private static Color32[] BuildAcidRim()
        {
            const int size = 16;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    float shade = edge == 0 ? 0.35f : edge == 1 ? 0.7f : 1f;

                    Color c = Color.Lerp(RustDark, RustMid, shade);
                    if (Noise(x, y, 11) > 0.86f) c = Color.Lerp(c, new Color(0.32f, 0.62f, 0.22f), 0.75f);
                    if (x % 8 == 3 && y % 8 == 3) c = new Color(0.10f, 0.08f, 0.06f, 1f);
                    if (x % 8 == 4 && y % 8 == 3) c = new Color(0.5f, 0.42f, 0.3f, 1f);

                    px[y * size + x] = c;
                }
            }
            return px;
        }

        private static Color32[] BuildBubble()
        {
            const int size = 8;
            var px = new Color32[size * size];
            var center = new Vector2(3.5f, 3.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / 3.9f;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.72f) * 4.2f);
                    float inner = d < 0.55f ? 0.18f : 0f;
                    float a = Mathf.Clamp01(ring + inner);
                    px[y * size + x] = new Color(0.85f, 1f, 0.78f, a);
                }
            }
            return px;
        }

        /// <summary>Đống rác: khối hộp vụn, cạnh vát, rêu độc, mảnh kim loại sáng.</summary>
        private static Color32[] BuildTrashTile()
        {
            const int size = 16;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int bx = x / 4, by = y / 4;
                    float n = Noise(bx, by, 17);
                    Color c = Color.Lerp(new Color(0.14f, 0.13f, 0.12f), new Color(0.42f, 0.39f, 0.34f), n);

                    int lx = x % 4, ly = y % 4;
                    if (lx == 0 || ly == 0) c *= 0.55f;
                    else if (lx == 3 || ly == 3) c *= 1.3f;

                    if (Noise(bx, by, 23) > 0.84f) c = Color.Lerp(c, new Color(0.36f, 0.52f, 0.16f), 0.55f);
                    if (Noise(x, y, 29) > 0.965f) c = new Color(0.78f, 0.82f, 0.76f, 1f);

                    px[y * size + x] = c;
                }
            }
            return px;
        }

        private static Color32[] BuildShard()
        {
            const int size = 8;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool body = y >= 2 && y <= 4 && x >= 1 && x <= 6;
                    bool tip = x >= 3 && x <= 5 && (y == 1 || y == 5);
                    if (!body && !tip)
                    {
                        px[y * size + x] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }
                    float a = body ? 1f : 0.55f;
                    px[y * size + x] = new Color(1f, 1f, 0.94f, a);
                }
            }
            return px;
        }

        private static Color32[] BuildGasPuff()
        {
            const int size = 16;
            var px = new Color32[size * size];
            var center = new Vector2(7.5f, 7.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / 8f;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (0.75f + 0.45f * Noise(x, y, 31));
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            return px;
        }

        /// <summary>Tia sét răng cưa: lõi trắng 1px, quầng xanh mờ, nền trong suốt hoàn toàn.</summary>
        private static Color32[] BuildSparkLine()
        {
            const int width = 64, height = 8;
            var px = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float center = 3.5f + Mathf.Sin(x * 0.55f) * 2.1f + Mathf.Sin(x * 1.7f) * 0.7f;
                for (int y = 0; y < height; y++)
                {
                    float d = Mathf.Abs(y - center);
                    Color c;
                    if (d < 0.9f) c = new Color(1f, 1f, 1f, 1f);
                    else if (d < 1.8f) c = new Color(0.22f, 0.88f, 1f, 0.8f);
                    else if (d < 2.4f) c = new Color(0.16f, 0.7f, 1f, 0.4f);
                    else c = new Color(0f, 0f, 0f, 0f);
                    px[y * width + x] = c;
                }
            }
            return px;
        }

        /// <summary>Cột phóng điện: trụ kim loại có vòng cuộn, đầu phát sáng xanh.</summary>
        private static Color32[] BuildPylon()
        {
            const int size = 16;
            var px = new Color32[size * size];
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = clear;

                    if (x >= 6 && x <= 9 && y <= 12)
                    {
                        float t = (x - 6) / 3f;
                        c = Color.Lerp(new Color(0.22f, 0.24f, 0.28f), new Color(0.48f, 0.53f, 0.60f), 1f - t * 0.45f);
                        if (y % 4 == 0) c *= 0.6f;
                    }

                    if (y <= 1 && x >= 4 && x <= 11) c = new Color(0.28f, 0.31f, 0.36f, 1f);
                    if (y == 2 && x >= 5 && x <= 10) c = new Color(0.18f, 0.20f, 0.24f, 1f);

                    if (y >= 13 && x >= 5 && x <= 10)
                        c = Color.Lerp(new Color(0.75f, 1f, 1f, 1f), new Color(0.20f, 0.65f, 0.95f, 1f), (x - 5) / 5f);

                    px[y * size + x] = c;
                }
            }
            return px;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }

    /// <summary>Tự bake hazard lần đầu mở project để bước thiết kế có sẵn; việc đặt vào scene vẫn do người dùng quyết định.</summary>
    [InitializeOnLoad]
    internal static class HazardPrefabAutoBuild
    {
        static HazardPrefabAutoBuild()
        {
            EditorApplication.delayCall += TryBuild;
        }

        private static void TryBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HazardPrefabBuilder.PrefabFolder + "/AcidPool.prefab") != null) return;

            HazardPrefabBuilder.BuildPrefabs();
        }
    }
}
#endif
