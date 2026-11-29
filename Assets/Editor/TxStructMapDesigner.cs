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
/// Thiết kế lại kiến trúc map LV1 (Game.unity) và LV2 (Floor2_AncientMaze.unity) bằng bộ texture TX Struct:
/// - Cổng đá (PF Struct - Gate 01 / Gate 02) gắn vào tường phía Bắc của từng phòng như một cổng bị niêm phong;
/// - Cầu thang bên (PF Struct - Stairs E 01 / W 01 / E 02 / W 02) áp sát tường Đông hoặc Tây, đọc như lối lên bị chặn;
/// - Phòng boss có cầu thang lớn 4 nhịp (Stairs S 01 L / M / M / R) ở tường Bắc.
/// Mọi thứ được đặt tự động theo collider của phòng, tránh cửa, điểm spawn quái, nhân vật và prop sẵn có,
/// và chạy lại nhiều lần vẫn cho cùng kết quả (cụm TxStructDecor_* cũ bị xoá trước khi đặt lại).
/// Menu: Tools -> Dungeon -> TX Struct
/// </summary>
public static class TxStructMapDesigner
{
    private const string FloorOneScene = "Assets/Scenes/Game.unity";
    private const string FloorTwoScene = "Assets/Scenes/Floor2_AncientMaze.unity";
    private const string PropFolder = "Assets/Prefabs/Dungeon/Props/";

    private const string RoomRootPrefix = "TxStructDecor_";
    private const string StructPrefix = "TXStruct_";

    private const string Gate01 = "PF Struct - Gate 01";
    private const string Gate02 = "PF Struct - Gate 02";
    private const string StairsE01 = "PF Struct - Stairs E 01";
    private const string StairsE02 = "PF Struct - Stairs E 02";
    private const string StairsW01 = "PF Struct - Stairs W 01";
    private const string StairsW02 = "PF Struct - Stairs W 02";
    private static readonly string[] GrandStairRow = { "PF Struct - Stairs S 01 L", "PF Struct - Stairs S 01 M", "PF Struct - Stairs S 01 M", "PF Struct - Stairs S 01 R" };

    private const int PropLayer = 20;
    private const float WallInset = 0.85f;     // khoảng hở giữa chân công trình và mặt trong tường
    private const float OccupancyPadding = 0.25f;

    private enum WallSide { North, East, West }

    [MenuItem("Tools/Dungeon/TX Struct/Design Floor 1 (Game)", priority = 71)]
    public static void DesignFloorOne() => Run(FloorOneScene, false);

    [MenuItem("Tools/Dungeon/TX Struct/Design Floor 2 (Ancient Maze)", priority = 72)]
    public static void DesignFloorTwo() => Run(FloorTwoScene, true);

    [MenuItem("Tools/Dungeon/TX Struct/Design Both Floors", priority = 73)]
    public static void DesignBoth()
    {
        DesignFloorOne();
        DesignFloorTwo();
    }

    [MenuItem("Tools/Dungeon/TX Struct/Clear Placed Structures (Open Scene)", priority = 74)]
    public static void ClearOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TX Struct", "Hãy thoát Play Mode trước khi dọn công trình.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        int removed = ClearRoots(scene);
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[TXStruct] Đã xoá {removed} cụm công trình TX Struct khỏi scene '{scene.name}'.");
    }

    [MenuItem("Tools/Dungeon/TX Struct/Validate Open Scene", priority = 75)]
    public static void ValidateOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var roots = FindRoots(scene);
        int structures = 0;
        foreach (var root in roots) structures += root.GetComponentsInChildren<SpriteRenderer>(true).Length;
        var rooms = Object.FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include)
            .Where(r => r != null && r.gameObject.scene == scene).ToArray();
        Debug.Log($"[TXStruct] {scene.name}: {rooms.Length} phòng, {roots.Count} cụm công trình, {structures} sprite TX Struct.");
    }

    // ------------------------------------------------------------------ chạy

    private static void Run(string scenePath, bool floorTwo)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TX Struct", "Hãy thoát Play Mode trước khi thiết kế map.", "OK");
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

        if (rooms.Length == 0)
        {
            Debug.LogWarning($"[TXStruct] Scene '{scene.name}' không có DungeonRoom nào để thiết kế.");
            return;
        }

        var player = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include)
            .FirstOrDefault(p => p != null && p.gameObject.scene == scene);
        Vector2 playerPosition = player != null ? (Vector2)player.transform.position : new Vector2(9999f, 9999f);

        foreach (var room in rooms)
        {
            if (!TryGetRoomBounds(room, out Bounds bounds))
            {
                Debug.LogWarning($"[TXStruct] Không đọc được kích thước phòng '{room.name}' - bỏ qua.");
                continue;
            }
            bounds = ExpandWithFloor(bounds);

            var root = new GameObject(RoomRootPrefix + room.name);
            Undo.RegisterCreatedObjectUndo(root, "Design map with TX Struct");
            root.transform.SetParent(room.transform, false);
            root.transform.localPosition = Vector3.zero;

            var solidOccupied = CollectOccupied(room, bounds, playerPosition, includeSpawns: true);
            var decorOccupied = CollectOccupied(room, bounds, playerPosition, includeSpawns: false);
            int before = placed;
            placed += DesignRoom(root.transform, room, bounds, solidOccupied, decorOccupied, floorTwo, ref skipped);

            if (placed == before) Undo.DestroyObjectImmediate(root);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[TXStruct] {scene.name}: {rooms.Length} phòng, đặt {placed} công trình ({(floorTwo ? "LV2" : "LV1")}), " +
                  $"bỏ qua {skipped} chỗ không đủ trống, dọn {removed} cụm cũ. Đã lưu scene.");
    }

    // ------------------------------------------------------------- bố cục

    private static int DesignRoom(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> solidOccupied,
        List<Rect> decorOccupied, bool floorTwo, ref int skipped)
    {
        int placed = 0;
        var used = new List<Rect>(solidOccupied);
        var gateUsed = new List<Rect>(decorOccupied);

        if (room.isBossRoom)
        {
            // Phòng boss: cầu thang lớn dẫn lên bệ thờ/bệ lò phản ứng ở tường Bắc.
            placed += PlaceGrandStaircase(parent, room, bounds, used, floorTwo);
            // Nếu điểm spawn quái đã chiếm tường Bắc thì lui về cầu thang bên như phòng thường.
            if (placed == 0) placed += PlaceSideStairs(parent, room, bounds, used, floorTwo, ref skipped);
        }
        else
        {
            // Cổng đá niêm phong trên tường Bắc, lệch khỏi cửa và điểm spawn.
            var gatePrefab = LoadPrefab(floorTwo ? Gate02 : Gate01);
            if (gatePrefab != null)
            {
                float flip = room.roomIndex % 2 == 0 ? 1f : -1f;
                float[] offsets = { 0f, 4.3f, -4.3f, 6.6f, -6.6f, 2.2f, -2.2f };
                if (PlaceOnWall(gatePrefab, parent, StructPrefix + "Gate_" + room.name, WallSide.North,
                        bounds, offsets, gateUsed, floorTwo ? 7 : 6, flip, stripColliders: true, out Rect rect))
                {
                    gateUsed.Add(rect);
                    used.Add(rect);
                    placed++;
                }
                else skipped++;
            }
        }

        // Cầu thang bên (Đông/Tây), so le theo phòng để mỗi phòng có nhịp kiến trúc riêng.
        placed += PlaceSideStairs(parent, room, bounds, used, floorTwo, ref skipped);

        return placed;
    }

    private static int PlaceSideStairs(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> used,
        bool floorTwo, ref int skipped)
    {
        bool east = room.roomIndex % 2 == 0;
        var stairPrefab = LoadPrefab(StairFor(room, floorTwo, east));
        if (stairPrefab == null) return 0;

        float[] offsets = { 0f, 3.4f, -3.4f, 5.2f, -5.2f, 1.8f, -1.8f };
        if (PlaceOnWall(stairPrefab, parent, StructPrefix + "Stairs_" + room.name,
                east ? WallSide.East : WallSide.West, bounds, offsets, used, 5,
                east ? 1f : -1f, stripColliders: false, out Rect rect))
        {
            used.Add(rect);
            return 1;
        }

        skipped++;
        return 0;
    }

    /// <summary>Chọn biến thể cầu thang: LV1 dùng thang nguyên vẹn, LV2 trộn thang gãy cho cảm giác mê cung đổ nát.</summary>
    private static string StairFor(DungeonRoom room, bool floorTwo, bool east)
    {
        if (floorTwo)
        {
            bool broken = room.roomIndex % 3 == 1;
            if (east) return broken ? StairsE02 : StairsE01;
            return broken ? StairsW02 : StairsW01;
        }

        return east ? StairsE01 : StairsW01;
    }

    private static int PlaceGrandStaircase(Transform parent, DungeonRoom room, Bounds bounds, List<Rect> used, bool floorTwo)
    {
        var pieces = new List<GameObject>();
        foreach (string name in GrandStairRow)
        {
            var prefab = LoadPrefab(name);
            if (prefab == null) return 0;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Design map with TX Struct");
            pieces.Add(instance);
        }

        // Ghép 4 nhịp sát nhau, căn đáy vào tường Bắc rồi kiểm tra vùng trống.
        float centerX = bounds.center.x;
        float cursor = centerX - TotalWidth(pieces) * 0.5f;
        foreach (var piece in pieces)
        {
            var rb = RenderBounds(piece);
            var t = piece.transform;
            t.position += new Vector3(cursor - rb.min.x, 0f, 0f);
            rb = RenderBounds(piece);
            t.position += new Vector3(0f, (bounds.max.y - WallInset) - rb.max.y, 0f);
            cursor = RenderBounds(piece).max.x;
        }

        var total = UnionBounds(pieces);
        var rect = Inflate(RectOf(total), OccupancyPadding);
        bool blocked = used.Any(r => r.Overlaps(rect));
        if (blocked || rect.width > bounds.size.x - 1.2f)
        {
            foreach (var piece in pieces) Undo.DestroyObjectImmediate(piece);
            return 0;
        }

        int index = 0;
        foreach (var piece in pieces)
        {
            piece.name = StructPrefix + "GrandStair_" + room.name + "_" + index++;
            Configure(piece, 5, 1f, stripColliders: false);
        }
        used.Add(rect);
        return pieces.Count;
    }

    private static float TotalWidth(List<GameObject> pieces)
    {
        float width = 0f;
        foreach (var piece in pieces) width += RenderBounds(piece).size.x;
        return width;
    }

    // ---------------------------------------------------------- đặt trên tường

    private static bool PlaceOnWall(GameObject prefab, Transform parent, string name, WallSide side, Bounds bounds,
        float[] offsets, List<Rect> occupied, int sortingOrder, float flipX, bool stripColliders, out Rect rect)
    {
        rect = default;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(instance, "Design map with TX Struct");
        instance.name = name;

        float along = side == WallSide.North ? bounds.center.x : bounds.center.y;

        foreach (float offset in offsets)
        {
            if (side == WallSide.North)
            {
                var rb = RenderBounds(instance);
                instance.transform.position += new Vector3(along + offset - rb.center.x, 0f, 0f);
                rb = RenderBounds(instance);
                instance.transform.position += new Vector3(0f, (bounds.max.y - WallInset) - rb.max.y, 0f);
            }
            else if (side == WallSide.East)
            {
                var rb = RenderBounds(instance);
                instance.transform.position += new Vector3(0f, along + offset - rb.center.y, 0f);
                rb = RenderBounds(instance);
                instance.transform.position += new Vector3((bounds.max.x - WallInset) - rb.max.x, 0f, 0f);
            }
            else
            {
                var rb = RenderBounds(instance);
                instance.transform.position += new Vector3(0f, along + offset - rb.center.y, 0f);
                rb = RenderBounds(instance);
                instance.transform.position += new Vector3((bounds.min.x + WallInset) - rb.min.x, 0f, 0f);
            }

            var candidate = Inflate(RectOf(RenderBounds(instance)), OccupancyPadding);
            bool fits = !occupied.Any(r => r.Overlaps(candidate)) &&
                        candidate.xMin > bounds.min.x - 0.6f && candidate.xMax < bounds.max.x + 0.6f &&
                        candidate.yMin > bounds.min.y - 0.6f && candidate.yMax < bounds.max.y + 0.6f;
            if (!fits) continue;

            Configure(instance, sortingOrder, flipX, stripColliders);
            rect = candidate;
            return true;
        }

        Undo.DestroyObjectImmediate(instance);
        return false;
    }

    /// <summary>Chuẩn hoá instance: sorting layer Default, material sprite gốc, layer prop cho Y-sort, bỏ script trigger của pack.</summary>
    private static void Configure(GameObject instance, int sortingOrder, float flipX, bool stripColliders)
    {
        SetLayerRecursive(instance, PropLayer);

        var material = SpriteMaterial();

        foreach (var renderer in instance.GetComponentsInChildren<SpriteRenderer>(true))
        {
            bool isShadow = renderer.gameObject.name.IndexOf("shadow", System.StringComparison.OrdinalIgnoreCase) >= 0;
            renderer.sortingLayerID = 0; // project chỉ có sorting layer "Default"
            renderer.sortingOrder = isShadow ? 1 : sortingOrder;

            if (renderer.sharedMaterial == null || renderer.sharedMaterial.shader == null ||
                renderer.sharedMaterial.shader.name.StartsWith("Cainos/", System.StringComparison.Ordinal))
            {
                renderer.sharedMaterial = material;
            }

            // Cổng là decal kiến trúc: chỉ lật ngang, không lật cầu thang vì sẽ sai chiều bậc.
            if (sortingOrder >= 6) renderer.flipX = flipX < 0f;
        }

        foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null) continue; // missing script từ pack
            string type = behaviour.GetType().Name;
            if (type == "StairsLayerTrigger" || type == "Stairs Layer Trigger")
            {
                Object.DestroyImmediate(behaviour.gameObject.GetComponent<EdgeCollider2D>());
                Object.DestroyImmediate(behaviour);
            }
        }

        if (stripColliders)
        {
            foreach (var collider in instance.GetComponentsInChildren<Collider2D>(true))
                Object.DestroyImmediate(collider);
        }
        else
        {
            // Bỏ trigger định tuyến layer của pack, chỉ giữ collider rắn của cầu thang.
            foreach (var collider in instance.GetComponentsInChildren<EdgeCollider2D>(true))
                Object.DestroyImmediate(collider);
        }
    }

    // ------------------------------------------------------------- tiện ích

    private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    private static Material SpriteMaterial()
    {
        if (materialCache.TryGetValue("sprite", out var cached) && cached != null) return cached;
        var shader = Shader.Find("Sprites/Default");
        var material = shader != null ? new Material(shader) : null;
        materialCache["sprite"] = material;
        return material;
    }

    private static GameObject LoadPrefab(string prefabName)
    {
        string path = PropFolder + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Debug.LogWarning($"[TXStruct] Thiếu prefab: {path}");
        return prefab;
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

    /// <summary>
    /// Trigger của DungeonRoom nhỏ hơn tấm sàn thật (LV1 18x14, LV2 16x12 so với sàn 18x14),
    /// nên mở rộng vùng đặt công trình theo sprite sàn để cổng/cầu thang áp đúng mép tường.
    /// </summary>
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

    private static List<Rect> CollectOccupied(DungeonRoom room, Bounds bounds, Vector2 playerPosition, bool includeSpawns)
    {
        var occupied = new List<Rect>();

        foreach (var collider in room.GetComponentsInChildren<Collider2D>(true))
        {
            if (collider == null) continue;
            if (collider.GetComponentInParent<DungeonRoom>() != room) continue;
            Bounds b = collider.bounds;
            if (b.size.x <= 0f || b.size.y <= 0f) continue;
            if (b.size.x > bounds.size.x * 0.8f && b.size.y > bounds.size.y * 0.8f) continue; // chính phòng
            occupied.Add(Inflate(RectOf(b), 0.35f));
        }

        occupied.Add(new Rect(bounds.center.x - 2.2f, bounds.center.y - 2.2f, 4.4f, 4.4f));
        occupied.Add(new Rect(playerPosition.x - 2.6f, playerPosition.y - 2.6f, 5.2f, 5.2f));

        // Cửa (kể cả Door_Entry / Door_Right) và điểm spawn quái phải luôn thông.
        foreach (var door in room.GetComponentsInChildren<DoorController>(true))
        {
            if (door == null) continue;
            var p = door.transform.position;
            occupied.Add(new Rect(p.x - 2f, p.y - 2f, 4f, 4f));
        }
        foreach (var marker in room.GetComponentsInChildren<Transform>(true))
        {
            if (marker == null || !marker.name.StartsWith("Door")) continue;
            var p = marker.position;
            occupied.Add(new Rect(p.x - 2f, p.y - 2f, 4f, 4f));
        }

        // Điểm spawn quái chỉ chặn công trình rắn (cầu thang); cổng là decal trên tường nên không cần.
        if (includeSpawns && room.enemySpawnPoints != null)
        {
            foreach (var spawn in room.enemySpawnPoints)
            {
                if (spawn == null) continue;
                var p = spawn.position;
                occupied.Add(new Rect(p.x - 1.4f, p.y - 1.4f, 2.8f, 2.8f));
            }
        }

        return occupied;
    }

    private static Bounds RenderBounds(GameObject go)
    {
        bool any = false;
        Bounds result = default;
        foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer == null || renderer.sprite == null) continue;
            if (renderer.gameObject.name.IndexOf("shadow", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (!any) { result = renderer.bounds; any = true; }
            else result.Encapsulate(renderer.bounds);
        }
        if (!any) result = new Bounds(go.transform.position, Vector3.one);
        return result;
    }

    private static Bounds UnionBounds(List<GameObject> objects)
    {
        Bounds result = RenderBounds(objects[0]);
        for (int i = 1; i < objects.Count; i++) result.Encapsulate(RenderBounds(objects[i]));
        return result;
    }

    private static Rect RectOf(Bounds b) => new Rect(b.min.x, b.min.y, b.size.x, b.size.y);

    private static Rect Inflate(Rect rect, float padding) =>
        new Rect(rect.xMin - padding, rect.yMin - padding, rect.width + padding * 2f, rect.height + padding * 2f);

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    private static List<GameObject> FindRoots(Scene scene)
    {
        return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t != null && t.gameObject.scene == scene &&
                        (t.gameObject.name.StartsWith(RoomRootPrefix) || t.gameObject.name.StartsWith(StructPrefix)))
            .Where(t => t.parent == null || !t.parent.gameObject.name.StartsWith(RoomRootPrefix))
            .Select(t => t.gameObject)
            .ToList();

    }

    private static int ClearRoots(Scene scene)
    {
        var roots = FindRoots(scene);
        foreach (var root in roots) Undo.DestroyObjectImmediate(root);
        return roots.Count;
    }
}
#endif
