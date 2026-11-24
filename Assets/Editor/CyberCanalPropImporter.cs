#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tự động cấu hình TextureImporter và tạo 9 Prefab công nghiệp Neon từ CyberCanal Prop Pack.
/// Menu: Tools -> Setup CyberCanal Prefabs
/// </summary>
public static class CyberCanalPropImporter
{
    private const string SpriteFolder = "Assets/Resources/Props/CyberCanal";
    private const string PrefabFolder = "Assets/Prefabs/Dungeon/Props/CyberCanal";

    [MenuItem("Tools/Setup CyberCanal Prefabs", priority = 60)]
    public static void SetupAll()
    {
        if (!AssetDatabase.IsValidFolder(SpriteFolder))
        {
            Debug.LogError("[CyberCanal] Không tìm thấy thư mục sprite: " + SpriteFolder);
            return;
        }

        EnsureFolder(PrefabFolder);

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder });
        int count = 0;

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f)) { importer.spritePixelsPerUnit = 100f; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null) continue;

            string name = Path.GetFileNameWithoutExtension(assetPath);
            CreateOrUpdatePrefab(name, sprite);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[CyberCanal] ✅ Đã cấu hình và tạo {count} prefab tại {PrefabFolder}");
        EditorUtility.DisplayDialog("Hoàn tất", $"Đã cấu hình {count} sprite và tạo prefab tại:\n{PrefabFolder}", "OK");
    }

    private static void CreateOrUpdatePrefab(string name, Sprite sprite)
    {
        string prefabPath = $"{PrefabFolder}/PF_Cyber_{name.Replace("cyber_", "")}.prefab";
        var go = new GameObject("PF_Cyber_" + name.Replace("cyber_", ""));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;

        bool isFloorProp = name.Contains("hatch") || name.Contains("gate");
        sr.sortingOrder = isFloorProp ? -5 : 4;

        float scale = name switch
        {
            "cyber_gate_neon" => 0.85f,
            "cyber_barrier_neon" => 0.7f,
            "cyber_crates_stack" => 0.6f,
            _ => 0.62f
        };
        go.transform.localScale = new Vector3(scale, scale, 1f);

        // Các vật cản rắn được gắn sẵn BoxCollider2D
        bool solid = name.Contains("crates") || name.Contains("barrier") || name.Contains("reactor") ||
                     name.Contains("pylon") || name.Contains("spool") || name.Contains("terminal") || name.Contains("beacon");
        if (solid)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(sprite.bounds.size.x * 0.78f, sprite.bounds.size.y * 0.6f);
        }

        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
