using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.UI;

namespace DungeonCleaner.EditorTools
{
    [InitializeOnLoad]
    public static class DungeonSceneBakeTool
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string LobbyScenePath = "Assets/Scenes/Lobby.unity";

        static DungeonSceneBakeTool()
        {
            // Bài chạy thử tự động tự đặt scene bắt đầu là Game; đừng ghi đè về Lobby
            // trong lúc nó đang chạy, nếu không Play mode sẽ mở Lobby và test không có GameManager.
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("ScavengerPlayTest.Running", false)) return;

            // 1. Ensure Play Mode ALWAYS starts from Lobby.unity
            EnsurePlayFromLobby();

            // 2. Schedule bake check for Game scene
            EditorApplication.delayCall += CheckAndBakeGameScene;
        }

        [MenuItem("Dungeon Cleaner/Set Playmode Start Scene to Lobby")]
        public static void EnsurePlayFromLobby()
        {
            var lobbyScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyScenePath);
            if (lobbyScene != null && EditorSceneManager.playModeStartScene != lobbyScene)
            {
                EditorSceneManager.playModeStartScene = lobbyScene;
                Debug.Log("[DungeonPlayMode] Play mode start scene successfully set to " + LobbyScenePath);
            }
        }

        [MenuItem("Dungeon Cleaner/Bake Staging Room To Game Scene")]
        public static void CheckAndBakeGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var activeScene = SceneManager.GetActiveScene();
            bool isGameActive = activeScene.path == GameScenePath || activeScene.name == "Game";

            Scene gameScene;
            bool openedTemp = false;

            if (isGameActive)
            {
                gameScene = activeScene;
            }
            else
            {
                // Open Game scene in editor
                gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
                openedTemp = true;
            }

            try
            {
                bool modified = PerformBake(gameScene);
                if (modified)
                {
                    EditorSceneManager.MarkSceneDirty(gameScene);
                    EditorSceneManager.SaveScene(gameScene);
                    Debug.Log("<color=green>[DungeonSceneBakeTool] Successfully baked Floor1_StagingRoom into Game.unity!</color>");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[DungeonSceneBakeTool] Error while baking scene: " + ex);
            }
            finally
            {
                if (openedTemp)
                {
                    // Reopen previous or lobby scene if needed
                }
            }
        }

        public static bool PerformBake(Scene scene)
        {
            // Find Room 1
            DungeonRoom room1 = null;
            var allRooms = UnityEngine.Object.FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None);
            foreach (var r in allRooms)
            {
                if (r != null && r.roomIndex == 0)
                {
                    room1 = r;
                    break;
                }
            }

            if (room1 == null)
            {
                Debug.LogError("[DungeonSceneBakeTool] Could not find DungeonRoom with roomIndex == 0 in Game scene!");
                return false;
            }

            bool modified = false;

            // Ensure Room 1 has Door_Entry (opening door between Staging corridor and Room 1)
            var entryDoor = EnsureRoomOneEntryDoor(room1);
            if (entryDoor != null)
            {
                modified = true;
            }

            var existingStaging = GameObject.Find("Floor1_StagingRoom");
            if (existingStaging != null)
            {
                Debug.Log("[DungeonSceneBakeTool] Floor1_StagingRoom already exists in scene.");
                return modified;
            }

            // Find floor and wall sprites / materials
            Sprite floorSprite = null;
            Material floorMat = null;
            Sprite wallSprite = null;
            Material wallMat = null;

            var room1Floor = room1.transform.Find("Floor");
            if (room1Floor != null)
            {
                var r = room1Floor.GetComponent<SpriteRenderer>();
                if (r != null) { floorSprite = r.sprite; floorMat = r.sharedMaterial; }
            }

            var room1Wall = room1.transform.Find("Wall");
            if (room1Wall != null)
            {
                var r = room1Wall.GetComponent<SpriteRenderer>();
                if (r != null) { wallSprite = r.sprite; wallMat = r.sharedMaterial; }
            }

            // 1. Adjust West Wall of Room 1 to leave a doorway opening
            AdjustRoomOneWestWall(room1);

            // 2. Create Floor1_StagingRoom Root
            var stagingRoot = new GameObject("Floor1_StagingRoom");
            stagingRoot.transform.position = Vector3.zero;

            Vector3 center = new Vector3(-20f, 0f, 0f);
            float width = 14f;
            float height = 10f;

            // 3. Staging Floor
            CreateTiledFloor(stagingRoot.transform, "StagingFloor", center, new Vector2(width, height),
                floorSprite, floorMat, new Color(0.7f, 0.85f, 0.95f, 1f), -20);

            // 4. Staging Corridor Floor
            Vector3 corridorPos = new Vector3(-11f, 0f, 0f);
            CreateTiledFloor(stagingRoot.transform, "StagingCorridor", corridorPos, new Vector2(5.5f, 3.2f),
                floorSprite, floorMat, new Color(0.7f, 0.85f, 0.95f, 1f), -19);

            // 5. Walls
            BuildStagingWalls(stagingRoot.transform, center, width, height, wallSprite, wallMat);

            // 6. First KOL Chest
            SpawnFirstChest(stagingRoot.transform, center + new Vector3(2.5f, 2f, 0f), room1);

            // 7. Weapon and Supply Stations
            SpawnPreparationGear(stagingRoot.transform, center);

            // 8. Signboard Banner
            CreateStagingLabel(stagingRoot.transform, center + new Vector3(0f, 4.1f, 0f),
                "TRẠM CHUẨN BỊ CA LÀM VIỆC - TẦNG 1\nHÃY CHỌN ĐỒNG ĐỘI & VŨ KHÍ TRƯỚC KHI VÀO CHIẾN ĐẤU");

            // 9. Position Player in Staging Room
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerStats>();
            if (player != null)
            {
                player.transform.position = center + new Vector3(-2f, 0f, 0f);
                EditorUtility.SetDirty(player.gameObject);
            }

            EditorUtility.SetDirty(room1.gameObject);
            EditorUtility.SetDirty(stagingRoot);
            return true;
        }

        private static void AdjustRoomOneWestWall(DungeonRoom room1)
        {
            for (int i = 0; i < room1.transform.childCount; i++)
            {
                var child = room1.transform.GetChild(i);
                if (child.name.Contains("Wall") && child.localPosition.x < -8.5f && Mathf.Abs(child.localPosition.y) < 1f)
                {
                    child.gameObject.SetActive(false);

                    var topWall = UnityEngine.Object.Instantiate(child.gameObject, room1.transform);
                    topWall.name = "Wall_West_Top";
                    topWall.transform.localPosition = new Vector3(child.localPosition.x, 4.5f, 0f);
                    topWall.transform.localScale = new Vector3(1f, 6.5f, 1f);
                    topWall.SetActive(true);

                    var bottomWall = UnityEngine.Object.Instantiate(child.gameObject, room1.transform);
                    bottomWall.name = "Wall_West_Bottom";
                    bottomWall.transform.localPosition = new Vector3(child.localPosition.x, -4.5f, 0f);
                    bottomWall.transform.localScale = new Vector3(1f, 6.5f, 1f);
                    bottomWall.SetActive(true);
                    break;
                }
            }
        }

        private static void BuildStagingWalls(Transform parent, Vector3 center, float width, float height, Sprite sprite, Material mat)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float wallThickness = 1f;

            CreateWall(parent, "Wall_North", center + new Vector3(0f, halfH + wallThickness * 0.5f, 0f),
                new Vector2(width + wallThickness * 2f, wallThickness), sprite, mat);

            CreateWall(parent, "Wall_South", center + new Vector3(0f, -halfH - wallThickness * 0.5f, 0f),
                new Vector2(width + wallThickness * 2f, wallThickness), sprite, mat);

            CreateWall(parent, "Wall_West", center + new Vector3(-halfW - wallThickness * 0.5f, 0f, 0f),
                new Vector2(wallThickness, height + wallThickness * 2f), sprite, mat);

            float doorOpening = 3.4f;
            float sideH = (height - doorOpening) * 0.5f;

            CreateWall(parent, "Wall_East_Top", center + new Vector3(halfW + wallThickness * 0.5f, doorOpening * 0.5f + sideH * 0.5f, 0f),
                new Vector2(wallThickness, sideH), sprite, mat);

            CreateWall(parent, "Wall_East_Bottom", center + new Vector3(halfW + wallThickness * 0.5f, -doorOpening * 0.5f - sideH * 0.5f, 0f),
                new Vector2(wallThickness, sideH), sprite, mat);

            CreateWall(parent, "Corridor_Wall_N", new Vector3(-11f, doorOpening * 0.5f + 0.5f, 0f),
                new Vector2(6f, 1f), sprite, mat);
            CreateWall(parent, "Corridor_Wall_S", new Vector3(-11f, -doorOpening * 0.5f - 0.5f, 0f),
                new Vector2(6f, 1f), sprite, mat);
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector2 size, Sprite sprite, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.tag = "Wall";

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.color = new Color(0.75f, 0.85f, 0.95f, 1f);
            sr.sortingOrder = 10;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateTiledFloor(Transform parent, string name, Vector3 position, Vector2 size, Sprite sprite, Material mat, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
        }

        private static void SpawnFirstChest(Transform parent, Vector3 position, DungeonRoom room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/KOL Platinum Chest.prefab");
            if (prefab == null) prefab = Resources.Load<GameObject>("Prefabs/KOL Platinum Chest");
            if (prefab == null) return;

            var chest = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            chest.transform.position = position;
            chest.name = "FirstKOLChest_Recruitment";
            var interaction = chest.GetComponent<TreasureChestRecruitment>();
            if (interaction != null) interaction.room = room;
        }

        private static void SpawnPreparationGear(Transform parent, Vector3 center)
        {
            var hpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Pickups/PF_Pickup_Health.prefab");
            if (hpPrefab == null) hpPrefab = Resources.Load<GameObject>("Pickups/PF_Pickup_Health");
            if (hpPrefab != null)
            {
                var hp = (GameObject)PrefabUtility.InstantiatePrefab(hpPrefab, parent);
                hp.transform.position = center + new Vector3(-4f, 2.2f, 0f);
            }

            var energyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Pickups/PF_Pickup_Energy.prefab");
            if (energyPrefab == null) energyPrefab = Resources.Load<GameObject>("Pickups/PF_Pickup_Energy");
            if (energyPrefab != null)
            {
                var energy = (GameObject)PrefabUtility.InstantiatePrefab(energyPrefab, parent);
                energy.transform.position = center + new Vector3(-4f, 0.8f, 0f);
            }

            string[] weaponAssets = { "WD_BowPlus", "WD_Blowpipe", "WD_Broom" };
            for (int i = 0; i < weaponAssets.Length; i++)
            {
                var def = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/ScriptableObjects/Weapons/" + weaponAssets[i] + ".asset");
                if (def == null) def = Resources.Load<WeaponDefinition>("Weapons/" + weaponAssets[i]);
                if (def != null)
                {
                    Vector3 weaponPos = center + new Vector3(-3.5f + i * 2.5f, -2.5f, 0f);
                    CreateWeaponStand(parent, weaponPos, def);
                }
            }
        }

        private static void CreateWeaponStand(Transform parent, Vector3 position, WeaponDefinition weaponDef)
        {
            var stand = new GameObject("WeaponStand_" + weaponDef.data.weaponName);
            stand.transform.SetParent(parent, false);
            stand.transform.position = position;

            var sr = stand.AddComponent<SpriteRenderer>();
            sr.sprite = weaponDef.data.weaponSprite;
            sr.sortingOrder = 5;

            var col = stand.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.9f;

            var pickup = stand.AddComponent<WeaponPickup>();
            pickup.weapon = weaponDef;

            CreateStagingLabel(stand.transform, position + new Vector3(0f, 0.8f, 0f), weaponDef.data.weaponName.ToUpperInvariant(), 16);
        }

        public static DoorController EnsureRoomOneEntryDoor(DungeonRoom room1)
        {
            if (room1 == null) return null;

            var existingDoor = room1.transform.Find("Door_Entry");
            if (existingDoor != null)
            {
                var existingCtrl = existingDoor.GetComponent<DoorController>();
                if (existingCtrl != null && !room1.doors.Contains(existingCtrl))
                {
                    room1.doors.Insert(0, existingCtrl);
                    EditorUtility.SetDirty(room1);
                }
                return existingCtrl;
            }

            var doorGo = new GameObject("Door_Entry");
            doorGo.transform.SetParent(room1.transform, false);
            doorGo.transform.localPosition = new Vector3(-9.5f, 0f, 0f);
            doorGo.transform.localScale = new Vector3(0.8f, 3.4f, 1f);

            Sprite doorSprite = null;
            Material doorMat = null;
            var doorRight = room1.transform.Find("Door_Right");
            if (doorRight != null)
            {
                var r = doorRight.GetComponent<SpriteRenderer>();
                if (r != null) { doorSprite = r.sprite; doorMat = r.sharedMaterial; }
            }

            var sr = doorGo.AddComponent<SpriteRenderer>();
            sr.sprite = doorSprite;
            sr.sharedMaterial = doorMat;
            sr.sortingOrder = 5;

            var col = doorGo.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;

            var ctrl = doorGo.AddComponent<DoorController>();
            ctrl.doorSprite = sr;
            ctrl.doorCollider = col;
            ctrl.openColor = new Color(0f, 1f, 0.5f, 0.4f);
            ctrl.closedColor = new Color(1f, 0.15f, 0.1f, 0.9f);
            ctrl.SetDoorState(true);

            if (!room1.doors.Contains(ctrl))
            {
                room1.doors.Insert(0, ctrl);
            }

            EditorUtility.SetDirty(room1);
            EditorUtility.SetDirty(doorGo);
            return ctrl;
        }

        private static void CreateStagingLabel(Transform parent, Vector3 position, string text, int fontSize = 20)
        {
            var go = new GameObject("Label_" + text.Split('\n')[0]);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = fontSize * 3;
            tm.characterSize = 0.05f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.9f, 0.96f, 1f, 1f);
        }
    }
}
