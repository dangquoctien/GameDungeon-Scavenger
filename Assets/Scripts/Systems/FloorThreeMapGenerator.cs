using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Tầng 3 - Lõi Lò Phản Ứng, trung tâm dữ liệu của DungeonCorp.
    /// Hai tuyến bảo trì vòng quanh lõi có các phòng nhánh chứa tinh thể và vật tư ẩn.
    /// Trụ server tạo chỗ nấp; sàn điện và camera laser buộc người chơi canh nhịp di chuyển.
    /// Giữ nguyên số phòng và hệ khóa cửa để tương thích tiến trình DungeonRoom hiện có.
    /// </summary>
    public static class FloorThreeMapGenerator
    {
        public const int RoomCount = 12;
        public const int BossRoom = 11;

        const float RoomWidth = 20f;
        const float RoomHeight = 16f;
        const float StepX = 24f;
        const float StepY = 20f;
        const float PassageWidth = 3.2f;
        const float WallThickness = 0.55f;

        /// <summary>Hai tuyến bảo trì; nhánh phụ và lối nối tạo thêm đường vòng tới lõi.</summary>
        static readonly Vector2Int[] cells =
        {
            new Vector2Int(0, 0),                                                                 // 0 checkpoint
            new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
            new Vector2Int(3, 1), new Vector2Int(3, 2),                                           // 1..5 tuyến lò phản ứng
            new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(1, 2),
            new Vector2Int(2, 2), new Vector2Int(2, 3),                                           // 6..10 kho dữ liệu
            new Vector2Int(3, 3)                                                                  // 11 lõi boss
        };

        static readonly int[,] edges =
        {
            {0,1},{1,2},{2,3},{3,4},{4,5},{5,BossRoom},
            {0,6},{6,7},{7,8},{8,9},{9,10},{10,BossRoom},
            {9,5}
        };

        static readonly List<int>[] neighbours = new List<int>[RoomCount];
        static readonly bool[] cleared = new bool[RoomCount];
        static DungeonRoom[] rooms = new DungeonRoom[RoomCount];
        static GameObject generatedRoot;
        static GameObject fireWolfPrefab;
        static GameObject securityDronePrefab;
        static bool generated;

        public static bool IsGenerated => generated;

        /// <summary>Vị trí world của tâm phòng theo chỉ số.</summary>
        public static Vector3 RoomCenter(int index)
        {
            if (index < 0 || index >= RoomCount) return Vector3.zero;
            return new Vector3(cells[index].x * StepX, cells[index].y * StepY, 0f);
        }

        public static Vector3 StagingCenter => new Vector3(-StepX, 0f, 0f);

        public static void Generate()
        {
            var editorPreview = GameObject.Find("Floor3_EditorPreview");
            if (editorPreview != null) Object.Destroy(editorPreview);
            if (generated && generatedRoot != null) return;
            generated = false;

            var templates = new List<DungeonRoom>(DungeonRoom.ActiveRooms);
            templates.Sort((a, b) => a.roomIndex.CompareTo(b.roomIndex));

            // Tham chiếu tường minh qua ScriptableObject (không dò theo tên object trong scene).
            var spriteSet = Resources.Load<Floor3SpriteSet>("Floor3SpriteSet");
            if (spriteSet == null)
            {
                Debug.LogError("[FloorThree] Không tìm thấy Floor3SpriteSet trong Resources.");
                return;
            }
            Sprite floorSprite = spriteSet.floorSprite;
            Sprite wallSprite = spriteSet.wallSprite;
            Material material = null;
            if (floorSprite == null || wallSprite == null)
            {
                Debug.LogError("[FloorThree] Floor3SpriteSet thiếu sprite sàn/tường.");
                return;
            }

            fireWolfPrefab = spriteSet.fireWolfPrefab;
            securityDronePrefab = spriteSet.securityDronePrefab;
            BuildNeighbours();

            generatedRoot = new GameObject("Floor3_ReactorCore");
            generated = true;
            System.Array.Clear(cleared, 0, cleared.Length);

            // Scene DarkCathedral_Catacombs đã được dọn sạch nội dung tầng 2; không còn cần tắt theo tên.

            for (int i = 0; i < RoomCount; i++) CreateRoom(i, templates, floorSprite, wallSprite, material);
            CreatePassages(floorSprite, wallSprite, material);
            CreateStaging(floorSprite, wallSprite, material, templates);

            // Nối cửa vào danh sách phòng để khóa/mở theo phòng.
            for (int e = 0; e < edges.GetLength(0); e++)
            {
                int a = edges[e, 0];
                int b = edges[e, 1];
                var door = CreateDoor(rooms[a], rooms[b], wallSprite, material);
                if (rooms[a] != null) rooms[a].doors.Add(door);
                if (rooms[b] != null) rooms[b].doors.Add(door);
            }
            CreateEntryDoor(wallSprite, material);

            for (int i = 0; i < RoomCount; i++)
            {
                DecorateRoom(i, floorSprite);
                AddReactorProps(i);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.currentRoomIndex = 0;
                GameManager.Instance.totalRoomsInFloor = RoomCount;
            }

            var player = PlayerStats.Instance;
            if (player != null) player.transform.position = StagingCenter + new Vector3(2f, 0f, 0f);

            Debug.Log("[FloorThree] Reactor Core generated: 12 rooms, two service routes, and a Fire Wolf boss.");
        }

        static void BuildNeighbours()
        {
            for (int i = 0; i < RoomCount; i++) neighbours[i] = new List<int>();
            for (int e = 0; e < edges.GetLength(0); e++)
            {
                int a = edges[e, 0];
                int b = edges[e, 1];
                neighbours[a].Add(b);
                neighbours[b].Add(a);
            }
        }

        public static bool CanEnter(DungeonRoom room)
        {
            if (!generated || room == null) return false;
            int i = room.roomIndex;
            if (i < 0 || i >= RoomCount) return false;
            if (i == 0 || cleared[i]) return true;
            for (int n = 0; n < neighbours[i].Count; n++)
            {
                int other = neighbours[i][n];
                if (other == 0 || cleared[other]) return true;
            }
            return false;
        }

        public static void NotifyRoomCleared(DungeonRoom room)
        {
            if (!generated || room == null) return;
            int i = room.roomIndex;
            if (i < 0 || i >= RoomCount) return;
            cleared[i] = true;
        }

        // ---------------- dựng phòng ----------------

        static void CreateRoom(int index, List<DungeonRoom> templates, Sprite floorSprite, Sprite wallSprite, Material material)
        {
            Vector3 center = RoomCenter(index);
            bool isBoss = index == BossRoom;

            CreateFloor($"LV3_Floor_{index}", center, new Vector2(RoomWidth, RoomHeight), floorSprite, material,
                isBoss ? new Color(0.44f, 0.16f, 0.12f, 1f) : new Color(0.34f, 0.36f, 0.34f, 1f), -20);

            var go = new GameObject(isBoss ? "LV3_BossRoom" : "LV3_Room_" + index);
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = center;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(RoomWidth - 2f, RoomHeight - 2f);

            var room = go.AddComponent<DungeonRoom>();
            // Encounter tạo tại runtime (không phụ thuộc template scene tầng 2).
            if (!isBoss)
            {
                var encounter = ScriptableObject.CreateInstance<RoomEncounterDefinition>();
                encounter.waveCounts = new[] { 3, 3 };
                encounter.maxAlive = 4;
                encounter.batchSize = 2;
                encounter.highestEnemyType = Mathf.Min(3, index == 0 ? 1 : 2);
                encounter.warningDuration = 0.8f;
                encounter.healthScale = 1f;
                room.encounter = encounter;
            }
            room.warningSprite = null;
            room.roomIndex = index;
            room.isBossRoom = isBoss;
            room.isCleared = false;
            room.isPlayerInside = false;
            room.doors = new List<DoorController>();
            room.totalWaves = 2;
            room.enemiesPerWave = index == 0 ? 3 : 4;
            AssignEnemies(room, index);
            CreateSpawnPoints(go.transform, room);
            rooms[index] = room;

            BuildWalls(index, center, wallSprite, material);
        }

        /// <summary>Chia quái của bộ MonsterPack theo nhánh để mỗi nhánh có "chất" riêng.</summary>
        static void AssignEnemies(DungeonRoom room, int index)
        {
            // Preserve the MonsterPack variants, then add corporate drones and mutant hounds to the core.
            GameObject slime, second, third, fourth;
            if (index <= 5)
            {
                slime = Load("PF_Monster_Slime");
                second = Load("PF_Monster_Fire_Slime");
                third = Load("PF_Monster_Ice_Slime");
                fourth = index >= 3 ? Load("PF_Monster_Orc_1") : Load("PF_Monster_Slime");
            }
            else
            {
                slime = Load("PF_Monster_Vampire_1");
                second = Load("PF_Monster_Vampire_2");
                third = index >= 9 ? Load("PF_Monster_Orc_2") : Load("PF_Monster_Vampire_3");
                fourth = index >= 9 ? Load("PF_Monster_Orc_3") : Load("PF_Monster_Vampire_2");
            }

            if (securityDronePrefab != null && (index == 2 || index == 6 || index == 9))
                second = securityDronePrefab;
            if (fireWolfPrefab != null && (index == 4 || index == 5 || index == 8))
                third = fireWolfPrefab;

            room.slimePrefab = slime;
            room.dronePrefab = second;
            room.houndPrefab = third;
            room.kolPrefab = fourth;
            room.bossPrefab = fireWolfPrefab != null ? fireWolfPrefab : Load("PF_Monster_Orc_3");
        }

        static GameObject Load(string prefabName)
        {
            return Resources.Load<GameObject>("Enemies/MonsterPack/" + prefabName);
        }

        static void CreateSpawnPoints(Transform parent, DungeonRoom room)
        {
            var points = new Transform[8];
            Vector2[] offsets =
            {
                new Vector2(-6f,-4f), new Vector2(0f,-4.5f), new Vector2(6f,-4f),
                new Vector2(-6f,0f), new Vector2(6f,0f),
                new Vector2(-6f,4f), new Vector2(0f,4.5f), new Vector2(6f,4f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var point = new GameObject("Spawn_" + i).transform;
                point.SetParent(parent, false);
                point.localPosition = offsets[i];
                points[i] = point;
            }
            room.enemySpawnPoints = points;
        }

        static bool HasOpening(int room, int dx, int dy)
        {
            Vector2Int want = cells[room] + new Vector2Int(dx, dy);
            for (int n = 0; n < neighbours[room].Count; n++)
                if (cells[neighbours[room][n]] == want) return true;
            return false;
        }

        static void BuildWalls(int room, Vector3 center, Sprite wallSprite, Material material)
        {
            float halfW = RoomWidth * 0.5f;
            float halfH = RoomHeight * 0.5f;
            float sideSegment = (RoomHeight - PassageWidth) * 0.5f;
            float topSegment = (RoomWidth - PassageWidth) * 0.5f;
            float sideOffset = sideSegment * 0.5f + PassageWidth * 0.5f;
            float topOffset = topSegment * 0.5f + PassageWidth * 0.5f;

            bool left = HasOpening(room, -1, 0);
            bool right = HasOpening(room, 1, 0);
            bool up = HasOpening(room, 0, 1);
            bool down = HasOpening(room, 0, -1);

            if (left)
            {
                BuildWall("LV3_Wall", center + new Vector3(-halfW, sideOffset, 0f), sideSegment, true, wallSprite, material);
                BuildWall("LV3_Wall", center + new Vector3(-halfW, -sideOffset, 0f), sideSegment, true, wallSprite, material);
            }
            else BuildWall("LV3_Wall", center + new Vector3(-halfW, 0f, 0f), RoomHeight, true, wallSprite, material);

            if (right)
            {
                BuildWall("LV3_Wall", center + new Vector3(halfW, sideOffset, 0f), sideSegment, true, wallSprite, material);
                BuildWall("LV3_Wall", center + new Vector3(halfW, -sideOffset, 0f), sideSegment, true, wallSprite, material);
            }
            else BuildWall("LV3_Wall", center + new Vector3(halfW, 0f, 0f), RoomHeight, true, wallSprite, material);

            if (up)
            {
                BuildWall("LV3_Wall", center + new Vector3(topOffset, halfH, 0f), topSegment, false, wallSprite, material);
                BuildWall("LV3_Wall", center + new Vector3(-topOffset, halfH, 0f), topSegment, false, wallSprite, material);
            }
            else BuildWall("LV3_Wall", center + new Vector3(0f, halfH, 0f), RoomWidth, false, wallSprite, material);

            if (down)
            {
                BuildWall("LV3_Wall", center + new Vector3(topOffset, -halfH, 0f), topSegment, false, wallSprite, material);
                BuildWall("LV3_Wall", center + new Vector3(-topOffset, -halfH, 0f), topSegment, false, wallSprite, material);
            }
            else BuildWall("LV3_Wall", center + new Vector3(0f, -halfH, 0f), RoomWidth, false, wallSprite, material);
        }

        static void BuildWall(string name, Vector3 position, float length, bool vertical, Sprite sprite, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = vertical ? new Vector2(WallThickness, length) : new Vector2(length, WallThickness);
            renderer.color = new Color(0.58f, 0.44f, 0.78f, 1f);
            renderer.sortingOrder = 12;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = renderer.size;
        }

        static void CreateFloor(string name, Vector3 center, Vector2 size, Sprite sprite, Material material, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = center;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingOrder = order;
        }

        static void CreatePassages(Sprite floorSprite, Sprite wallSprite, Material material)
        {
            for (int e = 0; e < edges.GetLength(0); e++)
            {
                int a = edges[e, 0];
                int b = edges[e, 1];
                Vector3 pa = RoomCenter(a);
                Vector3 pb = RoomCenter(b);
                Vector3 mid = (pa + pb) * 0.5f;
                bool horizontal = Mathf.Abs(pa.x - pb.x) > 0.1f;

                Vector2 size = horizontal
                    ? new Vector2(StepX - RoomWidth, PassageWidth)
                    : new Vector2(PassageWidth, StepY - RoomHeight);

                CreateFloor("LV3_Passage_" + a + "_" + b, mid, size, floorSprite, material,
                    new Color(0.4f, 0.62f, 0.52f, 1f), -19);

                if (horizontal)
                {
                    float offset = (PassageWidth + WallThickness) * 0.5f;
                    BuildWall("LV3_PassageWall", mid + new Vector3(0f, offset, 0f), StepX - RoomWidth, false, wallSprite, material);
                    BuildWall("LV3_PassageWall", mid + new Vector3(0f, -offset, 0f), StepX - RoomWidth, false, wallSprite, material);
                }
                else
                {
                    float offset = (PassageWidth + WallThickness) * 0.5f;
                    BuildWall("LV3_PassageWall", mid + new Vector3(offset, 0f, 0f), StepY - RoomHeight, true, wallSprite, material);
                    BuildWall("LV3_PassageWall", mid + new Vector3(-offset, 0f, 0f), StepY - RoomHeight, true, wallSprite, material);
                }

                AddMist(mid);
            }
        }

        static DoorController CreateDoor(DungeonRoom a, DungeonRoom b, Sprite sprite, Material material)
        {
            Vector3 pa = a != null ? a.transform.position : StagingCenter;
            Vector3 pb = b != null ? b.transform.position : StagingCenter;
            Vector3 mid = (pa + pb) * 0.5f;
            bool horizontal = Mathf.Abs(pa.x - pb.x) > 0.1f;

            var go = new GameObject("Door_LV3");
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = mid;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = horizontal ? new Vector2(WallThickness, PassageWidth) : new Vector2(PassageWidth, WallThickness);
            renderer.sortingOrder = 20;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = renderer.size;
            var door = go.AddComponent<DoorController>();
            door.doorSprite = renderer;
            door.doorCollider = collider;
            door.SetDoorState(true);
            return door;
        }

        static void CreateEntryDoor(Sprite sprite, Material material)
        {
            if (rooms[0] == null) return;
            var door = CreateDoor(rooms[0], null, sprite, material);
            rooms[0].doors.Insert(0, door);
        }

        static void CreateStaging(Sprite floorSprite, Sprite wallSprite, Material material, List<DungeonRoom> templates)
        {
            Vector3 center = StagingCenter;
            CreateFloor("LV3_StagingFloor", center, new Vector2(RoomWidth, RoomHeight), floorSprite, material,
                new Color(0.25f, 0.29f, 0.28f, 1f), -20);

            // Hành lang nối trạm chuẩn bị vào phòng ngã ba.
            Vector3 passageCenter = (center + RoomCenter(0)) * 0.5f;
            CreateFloor("LV3_StagingPassage", passageCenter, new Vector2(StepX - RoomWidth, PassageWidth), floorSprite, material,
                new Color(0.31f, 0.34f, 0.33f, 1f), -19);
            float wallOffset = (PassageWidth + WallThickness) * 0.5f;
            BuildWall("LV3_PassageWall", passageCenter + new Vector3(0f, wallOffset, 0f), StepX - RoomWidth, false, wallSprite, material);
            BuildWall("LV3_PassageWall", passageCenter + new Vector3(0f, -wallOffset, 0f), StepX - RoomWidth, false, wallSprite, material);

            // Trạm chuẩn bị hở mặt đông để nối vào phòng ngã ba.
            BuildWall("LV3_Wall", center + new Vector3(0f, RoomHeight * 0.5f, 0f), RoomWidth, false, wallSprite, material);
            BuildWall("LV3_Wall", center + new Vector3(0f, -RoomHeight * 0.5f, 0f), RoomWidth, false, wallSprite, material);
            BuildWall("LV3_Wall", center + new Vector3(-RoomWidth * 0.5f, 0f, 0f), RoomHeight, true, wallSprite, material);

            if (rooms[0] == null) return;
            DungeonStagingRoom.SpawnFirstChest(generatedRoot.transform, center + new Vector3(-2f, 2.4f, 0f), rooms[0]);
            DungeonStagingRoom.SpawnPreparationGear(generatedRoot.transform, center);
            DungeonStagingRoom.CreateStagingLabel(generatedRoot.transform, center + new Vector3(0f, 4.6f, 0f),
                "DUNGEONCORP // DATA CORE - SHIFT 03\nSERVICE ROUTES: REACTOR WING & SERVER VAULT");
        }

        // ---------------- hazard ----------------

        /// <summary>Rải thảm điện, laser bảo an và khoáng sản ở các tuyến bảo trì.</summary>
        static void DecorateRoom(int index, Sprite floorSprite)
        {
            if (index == BossRoom) return;
            Vector3 center = RoomCenter(index);

            // Các phòng nguồn và phòng lõi phụ có lưới điện ô bàn cờ; pha cảnh báo được lệch theo vị trí.
            if (index % 2 == 0 || index == 5 || index == 9)
                AddElectricFloor(center, floorSprite);

            // Hồ quang ở hành lang kỹ thuật tạo nhịp né có thể đọc được.
            if (index == 2 || index == 6 || index == 8)
                AddSparkArc(center + new Vector3(0f, index % 2 == 0 ? 2.2f : -2.2f, 0f), index % 2 == 0);

            // Camera quét tia đỏ ở những lối vào nhánh; server racks tạo cover gần đó.
            if (index == 2 || index == 5 || index == 7 || index == 9)
                AddSecurityLaser(center + new Vector3(0f, index % 2 == 0 ? 1.2f : -1.2f, 0f), index % 2 == 0);

            // Các ngách nhánh cho tinh thể khó lấy hơn, đổi lấy đường vòng an toàn.
            if (index == 0 || index == 3 || index == 6 || index == 8 || index == 9 || index == 10)
                AddHardOre(center + new Vector3(index % 2 == 0 ? 3.2f : -3.2f, -5.2f, 0f), index);
        }

        static void AddAcidPool(Vector3 position, float radius)
        {
            var prefab = Resources.Load<GameObject>("Dungeon/Hazards/AcidPool");
            if (prefab != null)
            {
                var visual = Object.Instantiate(prefab, position, Quaternion.identity, generatedRoot.transform);
                visual.name = "LV3_AcidPool";
            }

            var zone = new GameObject("LV3_AcidZone");
            zone.transform.SetParent(generatedRoot.transform, true);
            zone.transform.position = position;
            var collider = zone.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = radius;
            zone.AddComponent<DungeonCleaner.Dungeon.AcidPoolHazard>();
        }

        static void AddSparkArc(Vector3 position, bool horizontal)
        {
            var prefab = Resources.Load<GameObject>("Dungeon/Hazards/SparkArc");
            if (prefab != null)
            {
                var visual = Object.Instantiate(prefab, position, Quaternion.identity, generatedRoot.transform);
                visual.name = "LV3_SparkArc";
                visual.transform.localScale = horizontal ? new Vector3(1.6f, 1f, 1f) : new Vector3(1f, 1.4f, 1f);
            }

            var zone = new GameObject("LV3_ArcZone");
            zone.transform.SetParent(generatedRoot.transform, true);
            zone.transform.position = position;
            var collider = zone.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = horizontal ? new Vector2(7.5f, 1.6f) : new Vector2(1.6f, 6f);
            var hazard = zone.AddComponent<FloorTwoHazard>();
            hazard.period = 3.2f;
            hazard.warningTime = 1.1f;
            hazard.activeTime = 0.85f;
            hazard.damage = 1f;
        }

        static void AddElectricFloor(Vector3 position, Sprite floorSprite)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    if ((x + y) % 2 != 0) continue;
                    var go = new GameObject("LV3_ElectricCheckerPlate");
                    go.transform.SetParent(generatedRoot.transform, true);
                    go.transform.position = position + new Vector3(x * 2.35f, y * 2.35f, 0f);
                    go.transform.localScale = Vector3.one * 0.9f;

                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = floorSprite;
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.size = new Vector2(1.8f, 1.8f);
                    renderer.color = new Color(0.18f, 0.58f, 0.62f, 0.3f);
                    renderer.sortingOrder = -4;

                    var collider = go.AddComponent<BoxCollider2D>();
                    collider.isTrigger = true;
                    collider.size = new Vector2(1.8f, 1.8f);

                    var hazard = go.AddComponent<FloorTwoHazard>();
                    hazard.period = 2.25f;
                    hazard.warningTime = 0.95f;
                    hazard.activeTime = 0.62f;
                    hazard.damage = 1.25f;
                }
            }
        }

        static void AddReactorProps(int index)
        {
            Vector3 center = RoomCenter(index);

            if (index == BossRoom)
            {
                AddSpriteProp("cyber_reactor_core", "ReactorCore", center, 1.35f, new Vector2(1.2f, 1.2f));
                AddSpriteProp("cyber_terminal_holo", "BossControlConsole", center + new Vector3(-7f, 5.4f, 0f),
                    1.1f, Vector2.zero);
                return;
            }

            if (index == 0)
            {
                AddSpriteProp("cyber_terminal_holo", "ShiftContractTerminal", center + new Vector3(-7f, 5.1f, 0f),
                    1.05f, Vector2.zero);
                AddSpriteProp("cyber_crates_stack", "CheckInSupplies", center + new Vector3(7f, -5f, 0f),
                    1.1f, new Vector2(1.1f, 0.9f));
            }

            if (index % 2 == 0 || index == 5 || index == 8)
            {
                AddSpriteProp("cyber_pylon_neon", "ServerBank_A", center + new Vector3(-6.4f, 2.5f, 0f),
                    1.15f, new Vector2(0.9f, 1.4f));
                AddSpriteProp("cyber_pylon_neon", "ServerBank_B", center + new Vector3(6.4f, -2.5f, 0f),
                    1.15f, new Vector2(0.9f, 1.4f));
            }

            if (index == 6 || index == 8 || index == 9 || index == 10)
            {
                AddSpriteProp("cyber_crates_stack", "HiddenSupplyCache", center + new Vector3(-6.8f, -5.1f, 0f),
                    1.1f, new Vector2(1.2f, 1f));
                AddSpriteProp("cyber_cable_spool", "CableCover", center + new Vector3(6.9f, 4.8f, 0f),
                    1.05f, new Vector2(1f, 1f));
            }
        }

        static GameObject AddSpriteProp(string spriteName, string objectName, Vector3 position,
            float scale, Vector2 colliderSize)
        {
            Sprite sprite = Resources.Load<Sprite>("Props/CyberCanal/" + spriteName);
            if (sprite == null) return null;

            var go = new GameObject("LV3_" + objectName);
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 6;
            renderer.color = Color.white;

            if (colliderSize.x > 0f && colliderSize.y > 0f)
            {
                var collider = go.AddComponent<BoxCollider2D>();
                collider.size = colliderSize;
            }
            return go;
        }

        static void AddSecurityLaser(Vector3 position, bool horizontal)
        {
            Vector3 cameraPosition = position + (horizontal ? new Vector3(-7f, 0f, 0f) : new Vector3(0f, -5.5f, 0f));
            AddSpriteProp("cyber_beacon_laser", "SecurityCamera", cameraPosition, 0.9f, Vector2.zero);

            var beam = new GameObject("LV3_SecurityLaserSweep");
            beam.transform.SetParent(generatedRoot.transform, true);
            beam.transform.position = position;
            var line = beam.AddComponent<LineRenderer>();
            var collider = beam.AddComponent<BoxCollider2D>();
            var sweep = beam.AddComponent<FloorThreeLaserSweep>();
            sweep.Configure(horizontal ? 15f : 11f, horizontal ? 0f : 90f);
        }

        static void AddMist(Vector3 position)
        {
            var go = new GameObject("LV3_PoisonMist");
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = CrystalOreArt.BuildGlow(CrystalTier.Blue);
            renderer.color = new Color(0.55f, 1f, 0.45f, 0.3f);
            renderer.sortingOrder = 9;
            go.transform.localScale = Vector3.one * 2.2f;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 2.1f;
            go.AddComponent<DungeonCleaner.Dungeon.PoisonMist>();
        }

        static void AddHardOre(Vector3 position, int variant)
        {
            var go = new GameObject("LV3_HardOre_" + variant);
            go.transform.SetParent(generatedRoot.transform, true);
            go.transform.position = position;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 3;
            var node = go.AddComponent<EnergyCrystalNode>();
            node.artVariant = variant;
            node.crystalRenderer = renderer;
            node.hitsMultiplier = 2f;
            node.yieldMultiplier = 1.5f;
            node.ConfigureTier(CrystalTier.Gold);
        }

        // ---------------- tiện ích scene ----------------
    }
}
