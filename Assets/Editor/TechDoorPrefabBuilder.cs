using System.IO;
using DungeonCleaner.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.EditorTools
{
    /// <summary>
    /// Dựng cửa công nghệ thành asset thật: sinh 2 file PNG (tấm kim loại + ô sáng) rồi bake prefab
    /// Assets/Resources/Dungeon/TechDoor.prefab. Cửa trong game chỉ việc Instantiate prefab này.
    /// </summary>
    public static class TechDoorPrefabBuilder
    {
        private const string SpriteFolder = "Assets/Art/Environments/TechDoor";
        private const string PanelPath = SpriteFolder + "/TechDoor_Panel.png";
        private const string GlowPath = SpriteFolder + "/TechDoor_Glow.png";
        private const string PrefabFolder = "Assets/Resources/Dungeon";
        private const string PrefabPath = PrefabFolder + "/TechDoor.prefab";

        private static readonly Color SteelDark = new Color(0.20f, 0.24f, 0.30f, 1f);
        private static readonly Color SteelMid = new Color(0.40f, 0.47f, 0.57f, 1f);

        private const float Length = TechDoor.AuthoredLength;
        private const float Thick = TechDoor.AuthoredThickness;
        private const float Half = Length * 0.5f;
        private const float LeafBase = Half;
        private const float LeafSide = LeafBase * 0.5f; // tâm cánh khi cửa đóng

        [MenuItem("Tools/Dungeon/Tech Door/Build Tech Door Prefab", false, 40)]
        public static void BuildPrefab()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder(PrefabFolder);
            EnsureFolder("Assets/Art/Environments");
            EnsureFolder(SpriteFolder);

            Sprite panel = EnsureSprite(PanelPath, BuildPanelPixels(), 16);
            Sprite glow = EnsureSprite(GlowPath, BuildGlowPixels(), 1);
            if (panel == null || glow == null)
            {
                Debug.LogError("[TechDoor] Không tạo được sprite, huỷ bake prefab.");
                return;
            }

            var root = new GameObject("TechDoor");
            var door = root.AddComponent<TechDoor>();

            door.recess = Part(root.transform, "Recess", glow, TechDoor.RecessColor,
                new Vector2(Thick * 1.35f, Length), new Vector2(0f, 0f), 20);

            door.jambA = Part(root.transform, "Jamb_A", panel, SteelDark,
                new Vector2(Thick * 2.2f, 0.42f), new Vector2(0f, -Half), 22);
            door.jambB = Part(root.transform, "Jamb_B", panel, SteelDark,
                new Vector2(Thick * 2.2f, 0.42f), new Vector2(0f, Half), 22);

            door.jambLightA = Part(root.transform, "JambLight_A", glow, Color.white,
                new Vector2(0.10f, 0.42f), new Vector2(0f, -Half), 23);
            door.jambLightB = Part(root.transform, "JambLight_B", glow, Color.white,
                new Vector2(0.10f, 0.42f), new Vector2(0f, Half), 23);

            door.leafA = Part(root.transform, "Leaf_A", panel, SteelMid,
                new Vector2(Thick * 1.1f, LeafBase), new Vector2(0f, -LeafSide), 24);
            door.leafB = Part(root.transform, "Leaf_B", panel, SteelMid,
                new Vector2(Thick * 1.1f, LeafBase), new Vector2(0f, LeafSide), 24);

            door.seamA = Part(root.transform, "Seam_A", glow, Color.white,
                new Vector2(Thick * 1.25f, 0.10f), new Vector2(0f, 0f), 25);
            door.seamB = Part(root.transform, "Seam_B", glow, Color.white,
                new Vector2(Thick * 1.25f, 0.10f), new Vector2(0f, 0f), 25);

            door.lamp = Part(root.transform, "Lamp", glow, Color.white,
                new Vector2(0.20f, 0.20f), new Vector2(-Thick * 0.35f, 0f), 26);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            if (prefab == null)
            {
                Debug.LogError("[TechDoor] Bake prefab thất bại: " + PrefabPath);
                return;
            }

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("[TechDoor] Đã tạo prefab " + PrefabPath + " (khung + 2 cánh + đèn). " +
                      "Cửa Floor 2 sẽ tự dùng prefab này khi bấm Play.");

            RefreshOpenSceneDoors();
        }

        [MenuItem("Tools/Dungeon/Tech Door/Refresh Doors In Open Scene", false, 42)]
        public static void RefreshOpenSceneDoors()
        {
            var doors = Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < doors.Length; i++)
            {
                if (!doors[i].gameObject.scene.IsValid()) continue;
                doors[i].RebuildDoorVisual();
                count++;
            }

            SceneView.RepaintAll();
            Debug.Log("[TechDoor] Đã dựng lại cửa trong scene đang mở: " + count + " cửa.");
        }

        [MenuItem("Tools/Dungeon/Tech Door/Select Tech Door Prefab", false, 41)]
        public static void SelectPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<TechDoor>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[TechDoor] Chưa có prefab. Chạy Tools > Dungeon > Tech Door > Build Tech Door Prefab trước.");
                return;
            }
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        private static SpriteRenderer Part(Transform parent, string name, Sprite sprite, Color color,
            Vector2 size, Vector2 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(position.x, position.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
            sr.sortingLayerID = 0;
            return sr;
        }

        private static Sprite EnsureSprite(string path, Color32[] pixels, int pixelsPerUnit)
        {
            if (!File.Exists(path))
            {
                int size = Mathf.RoundToInt(Mathf.Sqrt(pixels.Length));
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            ConfigureImporter(path, pixelsPerUnit);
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

        /// <summary>Tấm kim loại 16x16: viền sáng, gờ nổi, đường ghép tấm, đinh tán.</summary>
        private static Color32[] BuildPanelPixels()
        {
            const int size = 16;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float shade = 0.72f;
                    if (x == 0 || y == 0 || x == size - 1 || y == size - 1) shade = 1f;
                    else if (x == 1 || y == 1 || x == size - 2 || y == size - 2) shade = 0.88f;

                    if (y == 7 || y == 8) shade *= 0.85f;
                    if (x % 8 == 3 && y % 8 == 3) shade = 0.45f;
                    if (x % 8 == 3 && y % 8 == 2) shade = 1f;

                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(shade * 255f), 0, 255);
                    px[y * size + x] = new Color32(v, v, v, 255);
                }
            }
            return px;
        }

        private static Color32[] BuildGlowPixels()
        {
            return new[] { new Color32(255, 255, 255, 255) };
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
}
