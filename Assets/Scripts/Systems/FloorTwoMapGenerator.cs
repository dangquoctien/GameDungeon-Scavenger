using System;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Systems
{
    /// <summary>Builds the unlocked second floor as a randomized 3x3 connected dungeon.</summary>
    public static class FloorTwoMapGenerator
    {
        private const int Side = 3;
        private const int CellCount = Side * Side;
        private const float RoomWidth = 18f;
        private const float RoomHeight = 14f;
        private const float StepX = 22f;
        private const float StepY = 18f;
        private const float PassageWidth = 3.2f;
        private static readonly bool[,] links = new bool[CellCount, CellCount];
        private static readonly bool[] cleared = new bool[CellCount];
        private static int clearedCombatRooms;
        private static GameObject generatedRoot;
        private static bool generated;

        public static bool IsGenerated => generated;
        public static int ClearedCombatRooms => clearedCombatRooms;

        /// <summary>
        /// Gọi khi scene Floor2 đã được nướng sẵn - đánh dấu generator là "đã chạy"
        /// để các hàm CanEnter, NotifyRoomCleared hoạt động bình thường với các
        /// DungeonRoom đã tồn tại sẵn trong scene.
        /// </summary>
        public static void MarkAsBaked()
        {
            generated = true;
            Array.Clear(links, 0, links.Length);
            Array.Clear(cleared, 0, cleared.Length);
            clearedCombatRooms = 0;
            // Nạp lại các phòng từ scene đã nướng vào links[]
            foreach (var room in DungeonRoom.ActiveRooms)
            {
                if (room == null) continue;
                int idx = room.roomIndex;
                if (idx < 0 || idx >= CellCount) continue;
                foreach (var door in room.doors)
                {
                    if (door == null) continue;
                    // Tìm phòng khác chia sẻ cùng cánh cửa
                    foreach (var other in DungeonRoom.ActiveRooms)
                    {
                        if (other == null || other == room) continue;
                        int oidx = other.roomIndex;
                        if (oidx < 0 || oidx >= CellCount) continue;
                        if (other.doors.Contains(door))
                            links[idx, oidx] = links[oidx, idx] = true;
                    }
                }
            }
            Debug.Log("[FloorTwoMapGenerator] Baked scene detected - state initialized from existing rooms.");
        }

        public static void Generate()
        {
            if (generated && generatedRoot != null) return;
            generated = false;
            var templates = new List<DungeonRoom>();
            // Ưu tiên ActiveRooms (runtime), fallback sang FindObjectsOfType (editor bake)
            foreach (var room in DungeonRoom.ActiveRooms)
                if (room != null) templates.Add(room);
            if (templates.Count < 9)
            {
                // Fallback: editor mode - tìm tất cả DungeonRoom trong scene đang mở
#if UNITY_EDITOR
                var allRooms = UnityEngine.Object.FindObjectsOfType<DungeonRoom>(true);
                templates.Clear();
                foreach (var room in allRooms)
                    if (room != null) templates.Add(room);
#endif
            }
            templates.Sort((a, b) => a.roomIndex.CompareTo(b.roomIndex));
            if (templates.Count < 9)
            {
                Debug.LogError($"Floor 2 requires the nine authored room configurations from Game.unity. Found: {templates.Count}");
                return;
            }

            Sprite floorSprite = null;
            Sprite wallSprite = null;
            Material floorMaterial = null;
            Material wallMaterial = null;
            foreach (var room in templates)
            {
                var floor = room.transform.Find("Floor");
                if (floor != null)
                {
                    var renderer = floor.GetComponent<SpriteRenderer>();
                    if (renderer != null) { floorSprite = renderer.sprite; floorMaterial = renderer.sharedMaterial; break; }
                }
            }
            foreach (var room in templates)
            {
                var wall = room.transform.Find("Wall");
                if (wall != null)
                {
                    var renderer = wall.GetComponent<SpriteRenderer>();
                    if (renderer != null) { wallSprite = renderer.sprite; wallMaterial = renderer.sharedMaterial; break; }
                }
            }
            if (floorSprite == null || wallSprite == null)
            {
                Debug.LogError("Floor 2 could not find the source floor and wall sprites.");
                return;
            }

            generatedRoot = new GameObject("Floor2_RandomizedAncientMaze");
            generated = true;
            Array.Clear(links, 0, links.Length);
            Array.Clear(cleared, 0, cleared.Length);
            clearedCombatRooms = 0;
            var random = new System.Random(unchecked(Environment.TickCount * 397 ^ UnityEngine.Random.Range(1, int.MaxValue)));
            BuildRandomGraph(random);

            // Preserve the original configured encounters, enemy prefabs and boss reference as templates.
            for (int i = 0; i < templates.Count; i++) templates[i].gameObject.SetActive(false);

            var rooms = new DungeonRoom[CellCount];
            for (int i = 0; i < CellCount; i++)
            {
                Vector3 center = CellPosition(i);
                CreateFloor(generatedRoot.transform, "AncientFloor_" + i, center, new Vector2(RoomWidth, RoomHeight),
                    floorSprite, floorMaterial, new Color(0.58f, 0.68f, 0.86f, 1f), -20);
                var roomObject = new GameObject(i == 8 ? "Floor2BossRoom" : "Floor2Room_" + (i + 1));
                roomObject.transform.SetParent(generatedRoot.transform, true);
                roomObject.transform.position = center;
                var trigger = roomObject.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(16f, 12f);
                var room = roomObject.AddComponent<DungeonRoom>();
                var template = i == 8 ? templates[8] : templates[Mathf.Clamp(i, 0, 7)];
                CopyRoomConfiguration(template, room, i);
                room.isBossRoom = i == 8;
                room.roomIndex = i;
                room.isCleared = false;
                room.isPlayerInside = false;
                room.doors = new List<DoorController>();
                rooms[i] = room;
                CreateSpawnPoints(roomObject.transform, room);

            }

            // Draw outer walls and internal partitions. Linked edges get a traversable doorway.
            // Room 0 gets an opening on the West to connect with the Floor 2 Staging Room.
            for (int i = 0; i < CellCount; i++)
            {
                int x = i % Side;
                int y = i / Side;
                Vector3 c = CellPosition(i);
                bool hasLeft = (x > 0 && links[i, i - 1]) || (i == 0);
                BuildRoomWalls(generatedRoot.transform, c, hasLeft,
                    x < Side - 1 && links[i, i + 1], y < Side - 1 && links[i, i + Side],
                    y > 0 && links[i, i - Side], wallSprite, wallMaterial);
            }

            for (int i = 0; i < CellCount; i++)
            {
                for (int j = i + 1; j < CellCount; j++)
                {
                    if (!links[i, j]) continue;
                    Vector3 passageCenter = (CellPosition(i) + CellPosition(j)) * 0.5f;
                    bool horizontalPassage = Mathf.Abs(CellPosition(i).x - CellPosition(j).x) > 0.1f;
                    CreateFloor(generatedRoot.transform, "AncientPassage_" + i + "_" + j, passageCenter,
                        horizontalPassage ? new Vector2(StepX - RoomWidth, PassageWidth) : new Vector2(PassageWidth, StepY - RoomHeight),
                        floorSprite, floorMaterial, new Color(0.58f, 0.68f, 0.86f, 1f), -19);
                    var door = CreateDoor(generatedRoot.transform, i, j, wallSprite, wallMaterial);
                    rooms[i].doors.Add(door);
                    rooms[j].doors.Add(door);
                }
            }

            for (int i = 0; i < CellCount; i++)
            {
                AddPillars(generatedRoot.transform, i, wallSprite, wallMaterial, random);
                if (i != 0 && i != 8 && random.NextDouble() < 0.55)
                    CreateHazard(generatedRoot.transform, CellPosition(i) + new Vector3(0f, 2f, 0f), floorSprite);
            }

            // Create Floor 2 Staging Room to the west of Room 0
            Vector3 stagingCenter = CellPosition(0) + new Vector3(-StepX, 0f, 0f);
            CreateFloor(generatedRoot.transform, "Floor2_StagingFloor", stagingCenter, new Vector2(RoomWidth, RoomHeight),
                floorSprite, floorMaterial, new Color(0.6f, 0.72f, 0.9f, 1f), -20);

            // Passage connecting Staging Room to Room 0
            Vector3 stagingPassageCenter = (stagingCenter + CellPosition(0)) * 0.5f;
            CreateFloor(generatedRoot.transform, "Floor2_StagingPassage", stagingPassageCenter,
                new Vector2(StepX - RoomWidth, PassageWidth), floorSprite, floorMaterial, new Color(0.6f, 0.72f, 0.9f, 1f), -19);

            // Walls for Staging Room (has opening on the east)
            BuildRoomWalls(generatedRoot.transform, stagingCenter, false, true, false, false, wallSprite, wallMaterial);

            // Corridor walls
            BuildWall(generatedRoot.transform, stagingPassageCenter + new Vector3(0f, (PassageWidth + 0.55f) * 0.5f, 0f),
                StepX - RoomWidth, 0.55f, false, wallSprite, wallMaterial);
            BuildWall(generatedRoot.transform, stagingPassageCenter + new Vector3(0f, -(PassageWidth + 0.55f) * 0.5f, 0f),
                StepX - RoomWidth, 0.55f, false, wallSprite, wallMaterial);

            // Entry door for Room 0 (connects Staging Passage -> Floor2Room_1)
            var entryDoorGo = new GameObject("Door_Entry");
            entryDoorGo.transform.SetParent(rooms[0].transform, false);
            entryDoorGo.transform.localPosition = new Vector3(-RoomWidth * 0.5f, 0f, 0f);
            var entryRenderer = entryDoorGo.AddComponent<SpriteRenderer>();
            entryRenderer.sprite = wallSprite;
            entryRenderer.sharedMaterial = wallMaterial;
            entryRenderer.drawMode = SpriteDrawMode.Tiled;
            entryRenderer.size = new Vector2(0.55f, PassageWidth);
            entryRenderer.sortingOrder = 20;
            var entryCollider = entryDoorGo.AddComponent<BoxCollider2D>();
            entryCollider.size = new Vector2(0.55f, PassageWidth);
            var entryDoor = entryDoorGo.AddComponent<DoorController>();
            entryDoor.doorSprite = entryRenderer;
            entryDoor.doorCollider = entryCollider;
            entryDoor.SetDoorState(true);
            rooms[0].doors.Insert(0, entryDoor);

            // Spawn First Chest, Weapons, Supplies and Sign in Floor 2 Staging Room
            DungeonStagingRoom.SpawnFirstChest(generatedRoot.transform, stagingCenter + new Vector3(2.5f, 2f, 0f), rooms[0]);
            DungeonStagingRoom.SpawnPreparationGear(generatedRoot.transform, stagingCenter);
            DungeonStagingRoom.CreateStagingLabel(generatedRoot.transform, stagingCenter + new Vector3(0f, 4.2f, 0f),
                "SHIFT STAGING ROOM - FLOOR 2\nRECRUIT A KOL ALLY & PREPARE BEFORE ENTERING COMBAT");

            // Teleport player to Staging Room
            var player = PlayerStats.Instance;
            if (player != null) player.transform.position = stagingCenter;

            // Spawn up to 3 random hidden chests in Floor 2 non-boss rooms (rooms 2, 4, 6)
            var chestPrefab = Resources.Load<GameObject>("Prefabs/KOL Platinum Chest");
            if (chestPrefab != null)
            {
                int[] hiddenChestRooms = { 2, 4, 6 };
                for (int h = 0; h < hiddenChestRooms.Length; h++)
                {
                    int rIdx = hiddenChestRooms[h];
                    if (rIdx < rooms.Length && rooms[rIdx] != null && !rooms[rIdx].isBossRoom)
                    {
                        Vector3 chestPos = CellPosition(rIdx) + new Vector3(UnityEngine.Random.Range(-3.5f, 3.5f), UnityEngine.Random.Range(-2f, 2f), 0f);
                        var chestObj = UnityEngine.Object.Instantiate(chestPrefab, chestPos, Quaternion.identity, generatedRoot.transform);
                        chestObj.name = $"HiddenChest_Floor2_Room_{rIdx}";
                        var inter = chestObj.GetComponent<DungeonCleaner.UI.TreasureChestRecruitment>();
                        if (inter != null) inter.room = rooms[rIdx];
                        chestObj.AddComponent<HiddenTreasureChest>();
                    }
                }
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.currentRoomIndex = 0;
                GameManager.Instance.totalRoomsInFloor = CellCount;
            }

            Debug.Log($"Floor 2 generated with {CountLinks()} passages and {clearedCombatRooms} cleared rooms.");
        }

        public static bool CanEnter(DungeonRoom room)
        {
            if (GameManager.Instance != null && GameManager.Instance.currentFloor >= 3)
                return FloorThreeMapGenerator.CanEnter(room);
            if (!generated || room == null || room.roomIndex < 0 || room.roomIndex >= CellCount) return false;
            int index = room.roomIndex;
            if (index == 0) return true;
            if (index == 8 && clearedCombatRooms < 8) return false;
            for (int i = 0; i < CellCount; i++)
                if (cleared[i] && links[index, i]) return true;
            return false;
        }

        public static void NotifyRoomCleared(DungeonRoom room)
        {
            if (GameManager.Instance != null && GameManager.Instance.currentFloor >= 3)
            {
                FloorThreeMapGenerator.NotifyRoomCleared(room);
                return;
            }
            if (!generated || room == null || room.roomIndex < 0 || room.roomIndex >= CellCount) return;
            int index = room.roomIndex;
            if (cleared[index]) return;
            cleared[index] = true;
            if (!room.isBossRoom) clearedCombatRooms++;
        }

        private static void BuildRandomGraph(System.Random random)
        {
            var visited = new bool[CellCount];
            var stack = new Stack<int>();
            stack.Push(0);
            visited[0] = true;
            while (stack.Count > 0)
            {
                int current = stack.Peek();
                var candidates = new List<int>();
                foreach (int n in Neighbors(current)) if (!visited[n]) candidates.Add(n);
                if (candidates.Count == 0) { stack.Pop(); continue; }
                int next = candidates[random.Next(candidates.Count)];
                links[current, next] = links[next, current] = true;
                visited[next] = true;
                stack.Push(next);
            }

            // Add loops to make alternate routes and movement choices every run.
            for (int i = 0; i < CellCount; i++)
                foreach (int n in Neighbors(i))
                    if (n > i && !links[i, n] && random.NextDouble() < 0.34)
                        links[i, n] = links[n, i] = true;
        }

        private static IEnumerable<int> Neighbors(int index)
        {
            int x = index % Side;
            int y = index / Side;
            if (x > 0) yield return index - 1;
            if (x < Side - 1) yield return index + 1;
            if (y > 0) yield return index - Side;
            if (y < Side - 1) yield return index + Side;
        }

        private static Vector3 CellPosition(int index)
        {
            return new Vector3((index % Side - 1) * StepX, (index / Side - 1) * StepY, 0f);
        }

        private static void CopyRoomConfiguration(DungeonRoom source, DungeonRoom target, int index)
        {
            target.totalWaves = source.totalWaves;
            target.enemiesPerWave = source.enemiesPerWave;
            target.slimePrefab = source.slimePrefab;
            target.dronePrefab = source.dronePrefab;
            target.houndPrefab = source.houndPrefab;
            target.kolPrefab = source.kolPrefab;
            target.bossPrefab = source.bossPrefab;
            target.encounter = source.encounter;
            target.warningSprite = source.warningSprite;
            target.isBossRoom = index == 8;
        }

        private static void CreateSpawnPoints(Transform parent, DungeonRoom room)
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

        private static void CreateFloor(Transform parent, string name, Vector3 center, Vector2 size,
            Sprite sprite, Material material, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
        }

        private static void BuildRoomWalls(Transform parent, Vector3 center, bool left, bool right,
            bool up, bool down, Sprite sprite, Material material)
        {
            const float thickness = 0.55f;
            float sideSegments = (RoomHeight - PassageWidth) * 0.5f;
            float topSegments = (RoomWidth - PassageWidth) * 0.5f;
            if (left) { BuildWall(parent, center + new Vector3(-9f, 4.15f, 0f), sideSegments, thickness, true, sprite, material);
                       BuildWall(parent, center + new Vector3(-9f,-4.15f, 0f), sideSegments, thickness, true, sprite, material); }
            else BuildWall(parent, center + new Vector3(-9f,0f,0f), RoomHeight, thickness, true, sprite, material);
            if (right) { BuildWall(parent, center + new Vector3(9f, 4.15f, 0f), sideSegments, thickness, true, sprite, material);
                        BuildWall(parent, center + new Vector3(9f,-4.15f,0f), sideSegments, thickness, true, sprite, material); }
            else BuildWall(parent, center + new Vector3(9f,0f,0f), RoomHeight, thickness, true, sprite, material);
            if (up) { BuildWall(parent, center + new Vector3(-5.25f,7f,0f), topSegments, thickness, false, sprite, material);
                      BuildWall(parent, center + new Vector3(5.25f,7f,0f), topSegments, thickness, false, sprite, material); }
            else BuildWall(parent, center + new Vector3(0f,7f,0f), RoomWidth, thickness, false, sprite, material);
            if (down) { BuildWall(parent, center + new Vector3(-5.25f,-7f,0f), topSegments, thickness, false, sprite, material);
                        BuildWall(parent, center + new Vector3(5.25f,-7f,0f), topSegments, thickness, false, sprite, material); }
            else BuildWall(parent, center + new Vector3(0f,-7f,0f), RoomWidth, thickness, false, sprite, material);
        }

        private static void BuildWall(Transform parent, Vector3 position, float length, float thickness,
            bool vertical, Sprite sprite, Material material)
        {
            var go = new GameObject("Wall_F2_Block");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = vertical ? new Vector2(thickness, length) : new Vector2(length, thickness);
            renderer.color = new Color(0.57f, 0.68f, 0.9f, 1f);
            renderer.sortingOrder = 12;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = renderer.size;
        }

        private static DoorController CreateDoor(Transform parent, int a, int b, Sprite sprite, Material material)
        {
            Vector3 pa = CellPosition(a);
            Vector3 pb = CellPosition(b);
            bool horizontal = Mathf.Abs(pa.x - pb.x) > 0.1f;
            Vector3 center = (pa + pb) * 0.5f;
            var go = new GameObject("Door_F2_Route_" + a + "_" + b);
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = horizontal ? new Vector2(0.55f, PassageWidth) : new Vector2(PassageWidth, 0.55f);
            renderer.sortingOrder = 20;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = renderer.size;
            var door = go.AddComponent<DoorController>();
            door.doorSprite = renderer;
            door.doorCollider = collider;
            door.SetDoorState(true);
            return door;
        }

        private static void AddPillars(Transform parent, int roomIndex, Sprite sprite, Material material, System.Random random)
        {
            Vector3 center = CellPosition(roomIndex);
            int pattern = random.Next(3);
            Vector2[] offsets = pattern == 0
                ? new[] { new Vector2(-3f,0f), new Vector2(3f,0f) }
                : pattern == 1
                    ? new[] { new Vector2(0f,-3f), new Vector2(0f,3f) }
                    : new[] { new Vector2(-3.5f,-2f), new Vector2(3.5f,2f), new Vector2(-3.5f,2f), new Vector2(3.5f,-2f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                var go = new GameObject("AncientPillar");
                go.transform.SetParent(parent, true);
                go.transform.position = center + (Vector3)offsets[i];
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = material;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = new Vector2(1.35f, 1.35f);
                renderer.color = new Color(0.62f,0.48f,0.84f,1f);
                renderer.sortingOrder = 5;
                var collider = go.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(1.3f,1.3f);
            }
        }

        private static void CreateHazard(Transform parent, Vector3 position, Sprite sprite)
        {
            var go = new GameObject("PulseRune_F2");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(1.6f,1.6f);
            renderer.color = new Color(0.25f,0.85f,1f,0.65f);
            renderer.sortingOrder = -3;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.9f;
            go.AddComponent<FloorTwoHazard>();
        }

        private static int CountLinks()
        {
            int count = 0;
            for (int i = 0; i < CellCount; i++)
                for (int j = i + 1; j < CellCount; j++)
                    if (links[i,j]) count++;
            return count;
        }
    }
}