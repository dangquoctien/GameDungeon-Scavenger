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
/// Bước 2 - ĐƯA VÀO SCENE: rải hazard môi trường của "mỏ hầm ngục" vào từng phòng của LV1 (Game.unity)
/// và LV2 (Floor2_AncientMaze.unity), dùng prefab instance thật ở Assets/Resources/Dungeon/Hazards:
///   - Hồ axit ăn mòn (AcidPool) áp vào tường, có gờ kim loại gỉ;
///   - Núi rác/kim loại vụn do các ca "Anh hùng" KOL để lại (TrashMountain) ở các góc phòng;
///   - Tia lửa sẹt ngang phòng lớn / phòng boss (SparkArc) giữa hai cột phóng điện.
/// Bố cục tất định theo roomIndex nên chạy lại luôn ra cùng kết quả; cụm HazardDecor_* cũ bị xoá trước khi đặt lại;
/// luôn né cửa, điểm spawn quái, prop, nhân vật và khoảng trống giữa phòng.
/// Menu: Tools -> Dungeon -> Hazards
/// </summary>
public static class HazardSceneryDesigner
{
    private const string FloorOneScene = "Assets/Scenes/Game.unity";
    private const string FloorTwoScene = "Assets/Scenes/Floor2_AncientMaze.unity";
    private const string PrefabFolder = "Assets/Resources/Dungeon/Hazards/";

    private const string RootPrefix = "HazardDecor_";
    private const string EntityPrefix = "Hazard_";

    private const float WallInset = 0.95f;   // khe hở giữa hazard và mặt trong tường
    private const float OccupancyPadding = 0.2f;

    [MenuItem("Tools/Dungeon/Hazards/Design Floor 1 (Game)", priority = 52)]
    public static void DesignFloorOne() => Run(FloorOneScene, false);

    [MenuItem("Tools/Dungeon/Hazards/Design Floor 2 (Ancient Maze)", priority = 53)]
    public static void DesignFloorTwo() => Run(FloorTwoScene, true);

    [MenuItem("Tools/Dungeon/Hazards/Design Both Floors", priority = 54)]
    public static void DesignBoth()
    {
        DesignFloorOne();
        DesignFloorTwo();
    }

    [MenuItem("Tools/Dungeon/Hazards/Clear Placed Hazards (Open Scene)", priority = 55)]
    public static void ClearOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hazards", "Hãy thoát Play Mode trước khi dọn hazard.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        int removed = ClearRoots(scene);
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[Hazard] Đã xoá {removed} cụm hazard khỏi scene '{scene.name}'.");
    }

    [MenuItem("Tools/Dungeon/Hazards/Validate Open Scene", priority = 56)]
    public static void ValidateOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var hazards = FindHazards(scene);
        int acid = hazards.Count(h => h.style == HazardStyle.AcidPool);
        int trash = hazards.Count(h => h.style == HazardStyle.TrashMountain);
        int spark = hazards.Count(h => h.style == HazardStyle.SparkArc);
        int rooms = Object.FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include)
            .Count(r => r != null && r.gameObject.scene == scene);
        Debug.Log($"[Hazard] {scene.name}: {rooms} phòng, {acid} hồ axit, {trash} núi rác, {spark} cụm tia điện.");
    }

    // ------------------------------------------------------------------ chạy

    private static void Run(string scenePath, bool floorTwo)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hazards", "Hãy thoát Play Mode trước khi thiết kế map.", "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "AcidPool.prefab") == null)
        {
            EditorUtility.DisplayDialog("Hazards",
                "Chưa có prefab hazard. Chạy Tools > Dungeon > Hazards > Build Hazard Prefabs trước, xem lại prefab rồi hãy đặt vào scene.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        int removed = ClearRoots(scene);

        var rooms = Object.FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include)
            .Where(r => r != null && r.gameObject.scene == scene)
            .OrderBy(r => r.roomIndex)
            .ToArray();

        if (rooms.Length == 0)
        {
            Debug.LogWarning($"[Hazard] Scene '{scene.name}' không có DungeonRoom nào.");
            return;
        }

        var player = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include)
            .FirstOrDefault(p => p != null && p.gameObject.scene == scene);
        Vector2 playerPosition = player != null ? (Vector2)player.transform.position : new Vector2(9999f, 9999f);

        int acidCount = 0, trashCount = 0, sparkCount = 0, skipped = 0;

        foreach (var room in rooms)
        {
            if (!TryGetRoomBounds(room, out Bounds raw))
            {
                Debug.LogWarning($"[Hazard] Không đọc được kích thước phòng '{room.name}' - bỏ qua.");
                continue;
            }
            Bounds bounds = ExpandWithFloor(raw);

            var root = new GameObject(RootPrefix + room.name);
            Undo.RegisterCreatedObjectUndo(root, "Design hazards");
            root.transform.SetParent(room.transform, false);
            root.transform.localPosition = Vector3.zero;

            var used = CollectOccupied(room, bounds, playerPosition);
            var spike = new List<Rect>(); // vùng chỉ cần né cửa (tia điện chạy trên đầu prop)
            foreach (var rect in DoorRects(room)) spike.Add(rect);

            int before = acidCount + trashCount + sparkCount;

            if (room.isBossRoom)
            {
                // Phòng lớn: hai tầng tia lửa sẹt ngang, hai núi rác sát tường, hồ axit góc Nam.
                sparkCount += TrySpark(root.transform, room, bounds, spike, used, room.roomIndex, ref skipped);
                sparkCount += TrySpark(root.transform, room, bounds, spike, used, room.roomIndex + 7, ref skipped);
                trashCount += TryTrash(root.transform, room, bounds, used, room.roomIndex, ref skipped);
                trashCount += TryTrash(root.transform, room, bounds, used, room.roomIndex + 3, ref skipped);
                acidCount += TryAcid(root.transform, room, bounds, used, room.roomIndex, ref skipped);
            }
            else
            {
                bool acidRoom = room.roomIndex % 3 == 1;
                if (acidRoom) acidCount += TryAcid(root.transform, room, bounds, used, room.roomIndex, ref skipped);
                else trashCount += TryTrash(root.transform, room, bounds, used, room.roomIndex, ref skipped);

                // Phòng chẵn thêm một đống rác nhỏ để không còn là hình vuông trống.
                if (room.roomIndex % 2 == 0)
                    trashCount += TryTrash(root.transform, room, bounds, used, room.roomIndex + 3, ref skipped);
            }

            if (acidCount + trashCount + sparkCount == before) Undo.DestroyObjectImmediate(root);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Hazard] {scene.name} ({(floorTwo ? "LV2" : "LV1")}): {rooms.Length} phòng, " +
                  $"{acidCount} hồ axit, {trashCount} núi rác, {sparkCount} cụm tia điện, " +
                  $"bỏ qua {skipped} chỗ chật, dọn {removed} cụm cũ. Đã lưu scene.");
    }

    // ------------------------------------------------------------- đặt hazard

    /// <summary>Hồ axit áp tường Nam/Bắc, co giãn theo độ rộng phòng.</summary>
    private static int TryAcid(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> used, int variant, ref int skipped)
    {
        float w = Mathf.Min(bounds.size.x - 2.4f, 5.0f + (variant % 3) * 0.9f);
        float h = Mathf.Min(bounds.size.y - 3.0f, 3.0f + (variant % 2) * 0.6f);
        var size = new Vector2(w, h);
        var authored = new Vector2(HazardAnimator.AcidAuthoredWidth, HazardAnimator.AcidAuthoredHeight);

        float south = bounds.min.y + h * 0.5f + WallInset;
        float north = bounds.max.y - h * 0.5f - WallInset;
        float[] offsets = { 0f, -4.9f, 4.9f, -6.9f, 6.9f, 2.4f, -2.4f };

        var candidates = new List<Vector3>();
        foreach (float off in offsets) candidates.Add(new Vector3(bounds.center.x + off, south, 0f));
        foreach (float off in offsets) candidates.Add(new Vector3(bounds.center.x + off, north, 0f));

        var instance = Place("AcidPool", EntityPrefix + "Acid_" + room.name, parent, size, authored, candidates, used);
        if (instance != null) return 1;

        skipped++;
        return 0;
    }

    /// <summary>Núi rác ở góc phòng, chừa lối đi giữa phòng.</summary>
    private static int TryTrash(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> used, int variant, ref int skipped)
    {
        float w = Mathf.Min(bounds.size.x * 0.34f, 3.1f + (variant % 3) * 0.5f);
        float h = Mathf.Min(bounds.size.y * 0.3f, 1.9f + (variant % 2) * 0.4f);
        var size = new Vector2(w, h);
        var authored = new Vector2(HazardAnimator.TrashAuthoredWidth, HazardAnimator.TrashAuthoredHeight);

        // Prefab cao hơn tham số h khoảng 5% (đỉnh đống rác), chừa thêm để không xuyên tường.
        float xMin = bounds.min.x + w * 0.5f + WallInset;
        float xMax = bounds.max.x - w * 0.5f - WallInset;
        float yMin = bounds.min.y + WallInset;
        float yMax = bounds.max.y - h * 1.15f - WallInset;

        var candidates = new List<Vector3>
        {
            new Vector3(xMin, yMin, 0f),
            new Vector3(xMax, yMin, 0f),
            new Vector3(xMin, yMax, 0f),
            new Vector3(xMax, yMax, 0f),
            new Vector3(bounds.center.x - 5.2f, yMin, 0f),
            new Vector3(bounds.center.x + 5.2f, yMin, 0f)
        };

        var instance = Place("TrashMountain", EntityPrefix + "Trash_" + room.name, parent, size, authored, candidates, used);
        if (instance != null) return 1;

        skipped++;
        return 0;
    }

    /// <summary>Tia lửa sẹt ngang phòng lớn giữa hai cột phóng điện; chỉ né cửa để không che lối ra vào.</summary>
    private static int TrySpark(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> doorRects, List<Rect> used, int variant, ref int skipped)
    {
        float length = Mathf.Min(bounds.size.x - 2.6f, HazardAnimator.SparkAuthoredLength + 1.4f);
        var size = new Vector2(length, 1.5f);
        var authored = new Vector2(HazardAnimator.SparkAuthoredLength, HazardAnimator.SparkAuthoredHeight);

        float[] heights = { 0.24f, -0.24f, 0.36f };
        var candidates = new List<Vector3>();
        foreach (float ratio in heights)
            candidates.Add(new Vector3(bounds.center.x, bounds.center.y + bounds.size.y * ratio, 0f));

        var instance = Place("SparkArc", EntityPrefix + "Spark_" + room.name, parent, size, authored, candidates,
            doorRects, halfCheck: true);
        if (instance != null)
        {
            used.Add(new Rect(bounds.center.x - length * 0.5f, bounds.center.y - 1.2f, length, 2.4f));
            return 1;
        }

        skipped++;
        return 0;
    }

    /// <summary>Tạo prefab instance và thử từng vị trí; trả về instance đầu tiên không đè lên vùng cấm.</summary>
    private static GameObject Place(string prefabName, string name, Transform parent, Vector2 size, Vector2 authored,
        List<Vector3> candidates, List<Rect> occupied, bool halfCheck = false)
    {
        string path = PrefabFolder + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"[Hazard] Thiếu prefab: {path}");
            return null;
        }

        foreach (var position in candidates)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Design hazards");
            instance.name = name;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = new Vector3(
                Mathf.Max(0.1f, size.x / authored.x),
                Mathf.Max(0.1f, size.y / authored.y),
                1f);
            instance.transform.position = position;

            var render = RenderBounds(instance);
            var rect = Inflate(RectOf(render), OccupancyPadding);

            bool blocked;
            if (halfCheck)
            {
                // Tia điện: chỉ hai đầu (cột) phải trống, thân tia được phép chạy trên prop.
                var left = new Rect(rect.xMin, rect.center.y - 1.2f, 1.6f, 2.4f);
                var right = new Rect(rect.xMax - 1.6f, rect.center.y - 1.2f, 1.6f, 2.4f);
                blocked = occupied.Any(r => r.Overlaps(left) || r.Overlaps(right));
            }
            else
            {
                blocked = occupied.Any(r => r.Overlaps(rect));
            }

            if (!blocked)
            {
                occupied.Add(rect);
                return instance;
            }

            Undo.DestroyObjectImmediate(instance);
        }

        return null;
    }

    // ------------------------------------------------------------- vùng cấm

    private static List<Rect> DoorRects(DungeonRoom room)
    {
        var rects = new List<Rect>();
        foreach (var door in room.GetComponentsInChildren<DoorController>(true))
        {
            if (door == null) continue;
            var p = door.transform.position;
            rects.Add(new Rect(p.x - 2f, p.y - 2f, 4f, 4f));
        }
        foreach (var marker in room.GetComponentsInChildren<Transform>(true))
        {
            if (marker == null || !marker.name.StartsWith("Door")) continue;
            var p = marker.position;
            rects.Add(new Rect(p.x - 2f, p.y - 2f, 4f, 4f));
        }
        return rects;
    }

    private static List<Rect> CollectOccupied(DungeonRoom room, Bounds bounds, Vector2 playerPosition)
    {
        var occupied = new List<Rect>();

        foreach (var collider in room.GetComponentsInChildren<Collider2D>(true))
        {
            if (collider == null) continue;
            if (collider.GetComponentInParent<DungeonRoom>() != room) continue;
            Bounds b = collider.bounds;
            if (b.size.x <= 0f || b.size.y <= 0f) continue;
            if (b.size.x > bounds.size.x * 0.8f && b.size.y > bounds.size.y * 0.8f) continue; // chính phòng
            occupied.Add(Inflate(RectOf(b), 0.3f));
        }

        // Giữ khoảng trống giữa phòng cho giao tranh và chừa chỗ đứng của nhân vật.
        occupied.Add(new Rect(bounds.center.x - 2.4f, bounds.center.y - 2.4f, 4.8f, 4.8f));
        occupied.Add(new Rect(playerPosition.x - 2.4f, playerPosition.y - 2.4f, 4.8f, 4.8f));
        occupied.AddRange(DoorRects(room));

        if (room.enemySpawnPoints != null)
        {
            foreach (var spawn in room.enemySpawnPoints)
            {
                if (spawn == null) continue;
                var p = spawn.position;
                occupied.Add(new Rect(p.x - 1.3f, p.y - 1.3f, 2.6f, 2.6f));
            }
        }

        return occupied;
    }

    private static bool TryGetRoomBounds(DungeonRoom room, out Bounds bounds)
    {
        bounds = default;
        Collider2D best = null;
        float bestArea = 0f;
        foreach (var candidate in room.GetComponentsInChildren<Collider2D>(true))
        {
            if (candidate == null || !candidate.enabled) continue;
            float area = candidate.bounds.size.x * candidate.bounds.size.y;
            if (candidate.isTrigger) area *= 1.2f;
            if (area <= bestArea) continue;
            bestArea = area;
            best = candidate;
        }

        if (best == null) return false;
        bounds = best.bounds;
        return bounds.size.x > 6f && bounds.size.y > 6f;
    }

    /// <summary>Trigger của phòng nhỏ hơn tấm sàn thật, mở rộng theo sprite sàn để hazard áp sát tường.</summary>
    private static Bounds ExpandWithFloor(Bounds bounds)
    {
        foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (renderer == null || renderer.sprite == null) continue;
            string name = renderer.gameObject.name;
            if (name != "Floor" && !name.StartsWith("AncientFloor_") && name != "Floor2_StagingFloor") continue;

            var floor = renderer.bounds;
            if (floor.size.x < 4f || floor.size.y < 4f) continue;
            if (floor.center.x < bounds.min.x - 1f || floor.center.x > bounds.max.x + 1f) continue;
            if (floor.center.y < bounds.min.y - 1f || floor.center.y > bounds.max.y + 1f) continue;
            bounds.Encapsulate(floor);
        }

        return bounds;
    }

    private static Bounds RenderBounds(GameObject go)
    {
        bool any = false;
        Bounds result = default;
        foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer == null || renderer.sprite == null) continue;
            if (!any) { result = renderer.bounds; any = true; }
            else result.Encapsulate(renderer.bounds);
        }
        if (!any) result = new Bounds(go.transform.position, Vector3.one);
        return result;
    }

    private static Rect RectOf(Bounds b) => new Rect(b.min.x, b.min.y, b.size.x, b.size.y);

    private static Rect Inflate(Rect rect, float padding) =>
        new Rect(rect.xMin - padding, rect.yMin - padding, rect.width + padding * 2f, rect.height + padding * 2f);

    // ------------------------------------------------------------ dọn / kiểm

    private static List<HazardAnimator> FindHazards(Scene scene) =>
        Object.FindObjectsByType<HazardAnimator>(FindObjectsInactive.Include)
            .Where(h => h != null && h.gameObject.scene == scene)
            .ToList();

    private static List<GameObject> FindRoots(Scene scene) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t != null && t.gameObject.scene == scene && t.gameObject.name.StartsWith(RootPrefix))
            .Select(t => t.gameObject)
            .ToList();

    private static int ClearRoots(Scene scene)
    {
        var roots = FindRoots(scene);
        foreach (var root in roots) Undo.DestroyObjectImmediate(root);
        return roots.Count;
    }
}
#endif
