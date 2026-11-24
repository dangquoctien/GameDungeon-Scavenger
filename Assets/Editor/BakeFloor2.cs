#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cainos.PixelArtTopDown_Basic;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

/// <summary>
/// Script bake scene Floor2_AncientMaze.unity từ FloorTwoMapGenerator.
/// Copy đầy đủ Player, Main Camera, Systems, Canvas (HUD/Toolkit), EventSystem từ Game.unity
/// để Floor 2 hoạt động độc lập, không xung đột với Floor 1 và Lobby.
/// Menu: Tools -> Bake Floor2 Ancient Maze
/// </summary>
public static class BakeFloor2
{
    private const string ScenePath     = "Assets/Scenes/Floor2_AncientMaze.unity";
    private const string GameScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("Tools/Bake Floor2 Ancient Maze", priority = 50)]
    public static void Bake()
    {
        BakeInternal(interactive: true);
    }

    public static void BakeBatch()
    {
        BakeInternal(interactive: false);
    }

    private static void BakeInternal(bool interactive)
    {
        if (interactive)
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Bake Floor 2",
                "Thao tác này sẽ:\n" +
                "1. Mở Game.unity (additive, chỉ đọc) để lấy template phòng, Player, Camera, Systems và Canvas/HUD\n" +
                "2. Sinh bản đồ Floor 2 ngẫu nhiên (kèm Door_Entry cho phòng đầu)\n" +
                "3. Lưu hoàn chỉnh vào Floor2_AncientMaze.unity\n\n" +
                "Game.unity sẽ KHÔNG bị thay đổi.\nTiếp tục?",
                "Bake ngay", "Hủy");

            if (!confirmed) return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
        }

        try
        {
            if (interactive)
                EditorUtility.DisplayProgressBar("Bake Floor2", "Đang khởi tạo scene trống...", 0.1f);

            // 1. Tạo scene bake trống (Single để đóng bản cũ nếu đang mở)
            var bakeScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (interactive)
                EditorUtility.DisplayProgressBar("Bake Floor2", "Đang mở Game.unity (additive)...", 0.2f);

            // 2. Mở Game.unity Additive
            var gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
            if (!gameScene.IsValid())
            {
                if (interactive)
                {
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy Game.unity tại:\n" + GameScenePath, "OK");
                }
                Debug.LogError("[BakeFloor2] Không tìm thấy Game.unity tại: " + GameScenePath);
                return;
            }

            // 3. Lấy 9 DungeonRoom templates từ Game.unity
            var templateRooms = new List<DungeonRoom>();
            foreach (var go in gameScene.GetRootGameObjects())
            {
                var room = go.GetComponent<DungeonRoom>();
                if (room != null) templateRooms.Add(room);
            }

            if (templateRooms.Count < 9)
            {
                EditorSceneManager.CloseScene(gameScene, true);
                if (interactive)
                {
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog("Lỗi",
                        $"Game.unity chỉ có {templateRooms.Count} DungeonRoom (cần ít nhất 9).", "OK");
                }
                Debug.LogError($"[BakeFloor2] Game.unity chỉ có {templateRooms.Count} DungeonRoom, cần ít nhất 9.");
                return;
            }

            DungeonRoom.ActiveRooms.Clear();
            DungeonRoom.ActiveRooms.AddRange(templateRooms);

            if (interactive)
                EditorUtility.DisplayProgressBar("Bake Floor2", "Đang sinh bản đồ Floor 2...", 0.4f);

            // 4. Reset và chạy FloorTwoMapGenerator
            ResetGeneratorState();
            FloorTwoMapGenerator.Generate();

            var mazeRoot = GameObject.Find("Floor2_RandomizedAncientMaze");
            if (mazeRoot == null)
            {
                DungeonRoom.ActiveRooms.Clear();
                EditorSceneManager.CloseScene(gameScene, true);
                if (interactive)
                {
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog("Lỗi", "Generator không tạo được 'Floor2_RandomizedAncientMaze'.", "OK");
                }
                Debug.LogError("[BakeFloor2] Generator không tạo ra 'Floor2_RandomizedAncientMaze'.");
                return;
            }

            // Di chuyển mazeRoot vào bakeScene
            SceneManager.SetActiveScene(bakeScene);
            EditorSceneManager.MoveGameObjectToScene(mazeRoot, bakeScene);

            if (interactive)
                EditorUtility.DisplayProgressBar("Bake Floor2", "Đang chuyển Player, Camera, Systems và Canvas/HUD...", 0.65f);

            // 5. Chuyển các root object core gameplay từ gameScene sang bakeScene
            // (Vì gameScene sẽ bị CloseScene mà KHÔNG save, Game.unity trên đĩa hoàn toàn nguyên vẹn,
            //  trong khi toàn bộ reference giữa Systems <-> Canvas <-> Player <-> Camera được giữ nguyên!)
            GameObject playerRoot = null;
            GameObject cameraRoot = null;
            GameObject systemsRoot = null;

            foreach (var go in gameScene.GetRootGameObjects())
            {
                if (go == null) continue;
                bool shouldMove =
                    go.name == "Main Camera" ||
                    go.name == "Systems" ||
                    go.name == "Canvas" ||
                    go.name == "EventSystem" ||
                    go.GetComponent<PlayerStats>() != null ||
                    go.GetComponent<Canvas>() != null ||
                    go.GetComponent<GameManager>() != null;

                if (!shouldMove) continue;

                if (go.GetComponent<PlayerStats>() != null) playerRoot = go;
                if (go.CompareTag("MainCamera") || go.name == "Main Camera") cameraRoot = go;
                if (go.GetComponent<GameManager>() != null || go.name == "Systems") systemsRoot = go;

                EditorSceneManager.MoveGameObjectToScene(go, bakeScene);
            }

            // 6. Căn chỉnh Player, Main Camera và GameManager cho đúng Floor 2 Staging Room
            var stagingFloor = GameObject.Find("Floor2_StagingFloor");
            Vector3 stagingPos = stagingFloor != null ? stagingFloor.transform.position : new Vector3(-44f, -18f, 0f);

            if (playerRoot != null)
            {
                playerRoot.transform.position = stagingPos;
            }

            if (cameraRoot != null)
            {
                cameraRoot.transform.position = new Vector3(stagingPos.x, stagingPos.y, -10f);
                var camFollow = cameraRoot.GetComponent<CameraFollow>();
                if (camFollow == null) camFollow = cameraRoot.AddComponent<CameraFollow>();
                if (playerRoot != null) camFollow.target = playerRoot.transform;
            }

            if (systemsRoot != null)
            {
                var gm = systemsRoot.GetComponent<GameManager>();
                if (gm != null)
                {
                    gm.currentFloor = 2;
                    gm.currentRoomIndex = 0;
                    gm.totalRoomsInFloor = 9;
                }
            }

            if (interactive)
                EditorUtility.DisplayProgressBar("Bake Floor2", "Đang đóng Game.unity và lưu scene Floor 2...", 0.85f);

            // 7. Dọn dẹp ActiveRooms và đóng Game.unity (KHÔNG save Game.unity)
            DungeonRoom.ActiveRooms.Clear();
            EditorSceneManager.CloseScene(gameScene, true);

            // 8. Lưu Floor2_AncientMaze.unity
            bool saved = EditorSceneManager.SaveScene(bakeScene, ScenePath);
            if (interactive) EditorUtility.ClearProgressBar();

            if (saved)
            {
                AssetDatabase.Refresh();
                Debug.Log("[BakeFloor2] ✅ Bake thành công Floor 2 (kèm Player, Camera, Systems, Canvas/Toolkit) tại: " + ScenePath);
                if (interactive)
                {
                    EditorUtility.DisplayDialog(
                        "Thành công!",
                        "Floor2_AncientMaze.unity đã được bake hoàn chỉnh (gồm bản đồ, Player, CameraFollow, Systems và Canvas/HUD)!\n\n" +
                        "Bạn có thể nhấn Play ngay để kiểm tra.",
                        "OK");
                }
            }
            else
            {
                Debug.LogError("[BakeFloor2] Lưu scene thất bại tại: " + ScenePath);
                if (interactive)
                    EditorUtility.DisplayDialog("Lỗi", "Không thể lưu scene tại:\n" + ScenePath, "OK");
            }
        }
        catch (System.Exception ex)
        {
            if (interactive) EditorUtility.ClearProgressBar();
            DungeonRoom.ActiveRooms.Clear();
            Debug.LogError("[BakeFloor2] Exception: " + ex.Message + "\n" + ex.StackTrace);
            if (interactive)
                EditorUtility.DisplayDialog("Lỗi", "Đã xảy ra lỗi khi bake:\n" + ex.Message, "OK");
        }
    }

    private static void ResetGeneratorState()
    {
        var type  = typeof(FloorTwoMapGenerator);
        var flags = BindingFlags.NonPublic | BindingFlags.Static;

        type.GetField("generated",          flags)?.SetValue(null, false);
        type.GetField("generatedRoot",      flags)?.SetValue(null, null);
        type.GetField("clearedCombatRooms", flags)?.SetValue(null, 0);

        if (type.GetField("links",   flags)?.GetValue(null) is bool[,] links)
            System.Array.Clear(links, 0, links.Length);
        if (type.GetField("cleared", flags)?.GetValue(null) is bool[] cleared)
            System.Array.Clear(cleared, 0, cleared.Length);
    }

    [MenuItem("Tools/Validate Floor2 Scene", priority = 51)]
    public static void Validate()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[ValidateFloor2] Không tìm thấy " + ScenePath);
            return;
        }

        bool ok = true;
        if (GameObject.Find("Floor2_RandomizedAncientMaze") == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu Floor2_RandomizedAncientMaze"); ok = false; }
        var rooms = Object.FindObjectsOfType<DungeonRoom>(true);
        if (rooms.Length < 9) { Debug.LogError($"[ValidateFloor2] ❌ Chỉ có {rooms.Length} DungeonRoom"); ok = false; }
        if (GameObject.Find("Floor2_StagingFloor") == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu Floor2_StagingFloor"); ok = false; }
        if (Object.FindObjectOfType<PlayerStats>(true) == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu PlayerStats"); ok = false; }
        if (Object.FindObjectOfType<Canvas>(true) == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu Canvas/HUD"); ok = false; }
        if (Object.FindObjectOfType<GameManager>(true) == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu GameManager"); ok = false; }
        var cam = Camera.main;
        if (cam == null || cam.GetComponent<CameraFollow>() == null) { Debug.LogError("[ValidateFloor2] ❌ Thiếu Main Camera hoặc CameraFollow"); ok = false; }

        Debug.Log(ok ? "[ValidateFloor2] ✅ Scene Floor2 hợp lệ và đầy đủ!" : "[ValidateFloor2] ❌ Scene Floor2 còn thiếu thành phần.");
    }
}
#endif
