#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rải bộ prop CyberCanal (thiết bị công nghiệp neon của DungeonCorp) vào map LV1 (Game.unity)
/// và LV2 (Floor2_AncientMaze.unity) theo bố cục có chủ đích:
/// - thiết bị men theo tường phòng, chừa vùng chiến đấu giữa phòng;
/// - không đè lên prop / cửa / quặng / điểm spawn sẵn có;
/// - mỗi phòng có một cụm "trạm DungeonCorp" nhỏ, boss room có lò phản ứng + beacon.
/// Chạy lại nhiều lần vẫn cho cùng kết quả: cụm cũ (CyberDeco_*) được xoá trước khi đặt lại.
/// Menu: Tools -> Dungeon -> CyberCanal
/// </summary>
public static class CyberCanalScenePlacer
{
    private const string FloorOneScene = "Assets/Scenes/Game.unity";
    private const string FloorTwoScene = "Assets/Scenes/Floor2_AncientMaze.unity";
    private const string PrefabFolder = "Assets/Prefabs/Dungeon/Props/CyberCanal/";
    private const string RootPrefix = "CyberDeco_";
    private const int PropLayer = 20; // layer marker của prop trong map (PropDepthSorting Y-sort theo layer này)

    private const string Pylon = "PF_Cyber_pylon_neon";
    private const string Crates = "PF_Cyber_crates_stack";
    private const string Spool = "PF_Cyber_cable_spool";
    private const string Barrier = "PF_Cyber_barrier_neon";
    private const string Terminal = "PF_Cyber_terminal_holo";
    private const string Gate = "PF_Cyber_gate_neon";
    private const string Hatch = "PF_Cyber_hatch_metal";
    private const string Reactor = "PF_Cyber_reactor_core";
    private const string Beacon = "PF_Cyber_beacon_laser";

    private sealed class PropInfo
    {
        public GameObject Prefab;
        public Vector2 Size;
    }

    [MenuItem("Tools/Dungeon/CyberCanal/Place Props - Floor 1 (Game)", priority = 61)]
    public static void PlaceFloorOne() => Run(FloorOneScene, false);

    [MenuItem("Tools/Dungeon/CyberCanal/Place Props - Floor 2 (Ancient Maze)", priority = 62)]
    public static void PlaceFloorTwo() => Run(FloorTwoScene, true);

    [MenuItem("Tools/Dungeon/CyberCanal/Clear Placed Props (Open Scene)", priority = 63)]
    public static void ClearOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int removed = ClearRoots(scene);
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[CyberCanal] Đã xoá {removed} cụm prop khỏi scene '{scene.name}'.");
    }

    private static void Run(string scenePath, bool floorTwo)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("CyberCanal", "Hãy thoát Play Mode trước khi đặt prop.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        int removed = ClearRoots(scene);
        int placed = 0;
        int skipped = 0;

        var rooms = Object.FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include)
            .Where(r => r != null && r.gameObject.scene == scene)
            .OrderBy(r => r.roomIndex)
            .ToArray();

        var player = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include)
            .FirstOrDefault(p => p != null && p.gameObject.scene == scene);
        Vector2 playerPosition = player != null ? (Vector2)player.transform.position : new Vector2(9999f, 9999f);

        foreach (var room in rooms)
        {
            if (!TryGetRoomBounds(room, out Bounds bounds, out Collider2D boundsCollider))
            {
                Debug.LogWarning($"[CyberCanal] Không xác định được kích thước phòng '{room.name}' - bỏ qua.");
                continue;
            }

            var occupied = CollectOccupied(room, boundsCollider, playerPosition, bounds.center);
            var anchors = BuildAnchors(bounds);
            if (anchors.Count == 0)
            {
                Debug.LogWarning($"[CyberCanal] Phòng '{room.name}' quá nhỏ để đặt prop - bỏ qua.");
                continue;
            }

            var rng = new System.Random(room.roomIndex * 7919 + (floorTwo ? 104729 : 15485863) + room.name.Length);
            anchors = anchors.OrderBy(_ => rng.Next()).ToList();

            var root = new GameObject(RootPrefix + room.name);
            Undo.RegisterCreatedObjectUndo(root, "Place CyberCanal props");
            root.transform.SetParent(room.transform, false);
            root.transform.localPosition = Vector3.zero;

            foreach (string prefabName in BuildPlan(room, floorTwo))
            {
                var info = LoadProp(prefabName);
                if (info == null) continue;
                if (TryPlace(info, anchors, occupied, root.transform, rng)) placed++;
                else skipped++;
            }

            if (root.transform.childCount == 0) Undo.DestroyObjectImmediate(root);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[CyberCanal] {scene.name}: đặt {placed} prop, bỏ qua {skipped} (hết chỗ trống), dọn {removed} cụm cũ. Đã lưu scene.");
    }

    /// <summary>Bố cục theo cốt truyện: LV1 là khu lab B-12 của DungeonCorp, LV2 là mũi đào khảo cổ của họ trong mê cung cổ.</summary>
    private static List<string> BuildPlan(DungeonRoom room, bool floorTwo)
    {
        var plan = new List<string>();

        if (!floorTwo)
        {
            // B-12: đèn dẫn đường + vật tư + chướng ngại của khu thí nghiệm bị bỏ hoang.
            plan.Add(Pylon);
            plan.Add(Pylon);
            plan.Add(Crates);
            plan.Add(Spool);
            plan.Add(Barrier);
            if (room.roomIndex % 2 == 1) plan.Add(Terminal);
            if (room.roomIndex == 0) plan.Add(Gate);            // cổng neon đánh dấu lối vào khu lab
            if (room.roomIndex == 4) plan.Add(Beacon);          // phòng giữa: cảnh báo laser còn hoạt động
            if (room.isBossRoom)
            {
                plan.Add(Reactor);                              // lò phản ứng nuôi khu giam DS-088
                plan.Add(Beacon);
                plan.Add(Barrier);
            }
        }
        else
        {
            // LV2: mê cung cổ, chỉ còn vài trạm tiếp tế DungeonCorp đào xuống.
            plan.Add(Hatch);
            plan.Add(Spool);
            if (room.roomIndex % 2 == 0) plan.Add(Pylon);
            if (!room.isBossRoom) plan.Add(Crates);
            if (room.name.IndexOf("Floor2Room_1", System.StringComparison.Ordinal) >= 0) plan.Add(Terminal);
            if (room.isBossRoom)
            {
                plan.Add(Reactor);                              // thứ họ đào lên và đánh thức
                plan.Add(Beacon);
            }
        }

        return plan;
    }

    private static bool TryPlace(PropInfo info, List<Vector2> anchors, List<Rect> occupied, Transform parent, System.Random rng)
    {
        foreach (var anchor in anchors)
        {
            var rect = new Rect(anchor.x - info.Size.x * 0.5f, anchor.y - info.Size.y * 0.5f, info.Size.x, info.Size.y);
            bool blocked = false;
            for (int i = 0; i < occupied.Count; i++)
            {
                if (!occupied[i].Overlaps(rect)) continue;
                blocked = true;
                break;
            }
            if (blocked) continue;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(info.Prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, "Place CyberCanal props");

            var renderer = go.GetComponent<SpriteRenderer>();
            float halfHeight = info.Size.y * 0.5f;
            // Sprite của pack dùng pivot giữa: nâng lên để đáy sprite nằm đúng điểm neo.
            go.transform.position = new Vector3(anchor.x, anchor.y + halfHeight, 0f);

            // Cổng/cửa sập là decal sàn: không đưa vào layer prop, nếu không sẽ bị Y-sort nổi lên trên nhân vật.
            bool isFloorDecal = info.Prefab.name.IndexOf("gate", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                info.Prefab.name.IndexOf("hatch", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (renderer != null)
            {
                renderer.sortingLayerID = 0;                 // project chỉ có sorting layer "Default"
                if (isFloorDecal) renderer.sortingOrder = 1;  // trên sàn (0), dưới tường (5) và prop
                else if (renderer.sortingOrder < 5) renderer.sortingOrder = 5;
                renderer.flipX = rng.Next(0, 2) == 1;
            }

            SetLayer(go, isFloorDecal ? 0 : PropLayer);
            occupied.Add(new Rect(rect.xMin - 0.6f, rect.yMin - 0.6f, rect.width + 1.2f, rect.height + 1.2f));
            return true;
        }

        return false;
    }

    private static PropInfo LoadProp(string prefabName)
    {
        string path = PrefabFolder + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"[CyberCanal] Thiếu prefab: {path}");
            return null;
        }

        var renderer = prefab.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
        {
            Debug.LogWarning($"[CyberCanal] Prefab không có sprite: {path}");
            return null;
        }

        var scale = prefab.transform.localScale;
        var spriteSize = renderer.sprite.bounds.size;
        return new PropInfo
        {
            Prefab = prefab,
            Size = new Vector2(Mathf.Abs(spriteSize.x * scale.x), Mathf.Abs(spriteSize.y * scale.y))
        };
    }

    private static bool TryGetRoomBounds(DungeonRoom room, out Bounds bounds, out Collider2D boundsCollider)
    {
        bounds = default;
        boundsCollider = null;

        // Phòng được đánh dấu bằng một collider trigger lớn nhất trong cây con.
        Collider2D best = null;
        float bestArea = 0f;
        foreach (var candidate in room.GetComponentsInChildren<Collider2D>(true))
        {
            if (candidate == null || !candidate.enabled) continue;
            float area = candidate.bounds.size.x * candidate.bounds.size.y;
            float triggerBonus = candidate.isTrigger ? 1.25f : 1f;
            if (area * triggerBonus <= bestArea) continue;
            bestArea = area * triggerBonus;
            best = candidate;
        }

        if (best == null) return false;

        bounds = best.bounds;
        boundsCollider = best;
        return bounds.size.x > 3f && bounds.size.y > 3f;
    }

    private static List<Rect> CollectOccupied(DungeonRoom room, Collider2D boundsCollider, Vector2 playerPosition, Vector3 roomCenter)
    {
        var occupied = new List<Rect>();

        foreach (var collider in room.GetComponentsInChildren<Collider2D>(true))
        {
            if (collider == null || collider == boundsCollider) continue;
            if (collider.GetComponentInParent<DungeonRoom>() != room) continue;
            Bounds b = collider.bounds;
            if (b.size.x <= 0f || b.size.y <= 0f) continue;
            occupied.Add(Inflate(new Rect(b.min.x, b.min.y, b.size.x, b.size.y), 0.35f));
        }

        // Chừa vùng chiến đấu quanh giữa phòng và chỗ nhân vật đang đứng.
        occupied.Add(new Rect(roomCenter.x - 1.9f, roomCenter.y - 1.9f, 3.8f, 3.8f));
        occupied.Add(new Rect(playerPosition.x - 2.4f, playerPosition.y - 2.4f, 4.8f, 4.8f));

        // Chừa cửa và điểm spawn quái kể cả khi chúng không có collider.
        if (room.doors != null)
        {
            foreach (var door in room.doors)
            {
                if (door == null) continue;
                var p = door.transform.position;
                occupied.Add(new Rect(p.x - 1.6f, p.y - 1.6f, 3.2f, 3.2f));
            }
        }

        if (room.enemySpawnPoints != null)
        {
            foreach (var spawn in room.enemySpawnPoints)
            {
                if (spawn == null) continue;
                var p = spawn.position;
                occupied.Add(new Rect(p.x - 1.2f, p.y - 1.2f, 2.4f, 2.4f));
            }
        }

        return occupied;
    }

    private static List<Vector2> BuildAnchors(Bounds bounds)
    {
        var anchors = new List<Vector2>();

        // Chỉ lấy điểm sát tường (inset) để giữ lối đi và vùng chiến đấu ở giữa trống.
        const float inset = 1.5f;
        float minX = bounds.min.x + inset;
        float maxX = bounds.max.x - inset;
        float minY = bounds.min.y + inset;
        float maxY = bounds.max.y - inset;
        if (maxX - minX < 0.5f || maxY - minY < 0.5f) return anchors;

        const float step = 1.8f;
        for (float x = minX; x <= maxX + 0.01f; x += step)
        {
            anchors.Add(new Vector2(x, minY));
            anchors.Add(new Vector2(x, maxY));
        }
        for (float y = minY + step; y <= maxY - step + 0.01f; y += step)
        {
            anchors.Add(new Vector2(minX, y));
            anchors.Add(new Vector2(maxX, y));
        }

        return anchors;
    }

    private static Rect Inflate(Rect rect, float padding)
    {
        return new Rect(rect.xMin - padding, rect.yMin - padding, rect.width + padding * 2f, rect.height + padding * 2f);
    }

    private static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    private static int ClearRoots(Scene scene)
    {
        var roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t != null && t.gameObject.scene == scene && t.gameObject.name.StartsWith(RootPrefix))
            .Where(t => t.parent == null || !t.parent.gameObject.name.StartsWith(RootPrefix))
            .ToArray();

        foreach (var root in roots) Undo.DestroyObjectImmediate(root.gameObject);
        return roots.Length;
    }
}
#endif
