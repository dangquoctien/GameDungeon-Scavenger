using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Creates a dedicated staging/preparation safe room at the start of Floor 1 and Floor 2.
    /// In this room, the player can choose weapons, collect supply items, and open the first
    /// KOL chest to recruit their initial hero companion before entering combat.
    /// Also handles spawning up to 3 random hidden chests across subsequent non-boss rooms.
    /// </summary>
    public static class DungeonStagingRoom
    {
        private static GameObject floorOneStagingRoot;

        public static void SetupFloorOneStaging(DungeonRoom room1, PlayerStats player)
        {
            if (room1 == null || player == null) return;

            // Check if Floor1_StagingRoom is already baked into the scene
            var existingStaging = GameObject.Find("Floor1_StagingRoom");
            if (existingStaging != null)
            {
                floorOneStagingRoot = existingStaging;

                // Wire recruitment chest room reference
                var firstChest = existingStaging.transform.Find("FirstKOLChest_Recruitment");
                if (firstChest != null)
                {
                    var interaction = firstChest.GetComponent<DungeonCleaner.UI.TreasureChestRecruitment>();
                    if (interaction != null) interaction.room = room1;
                }

                // Ensure Room 1 has its entry door (Door_Entry) properly set up and open
                EnsureRoomOneEntryDoor(room1);

                // If player is outside staging room, ensure they start at staging center
                if (Vector3.Distance(player.transform.position, new Vector3(-20f, 0f, 0f)) > 10f)
                {
                    player.transform.position = new Vector3(-22f, 0f, 0f);
                }

                // Spawn up to 3 random hidden chests in subsequent non-boss rooms
                SpawnHiddenChestsInFloorOne();
                SpawnCyberStagingDecor(existingStaging.transform, new Vector3(-20f, 0f, 0f));
                return;
            }

            if (floorOneStagingRoot != null) return;

            floorOneStagingRoot = new GameObject("Floor1_StagingRoom");

            // Ensure Room 1 has its entry door
            EnsureRoomOneEntryDoor(room1);

            // Find floor and wall sprites from Room 1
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

            // Adjust Room 1 West Wall to create a doorway passage at y = 0
            AdjustRoomOneWestWall(room1);

            // Staging room parameters
            Vector3 center = new Vector3(-20f, 0f, 0f);
            float width = 14f;
            float height = 10f;

            // 1. Staging Room Floor
            CreateTiledFloor(floorOneStagingRoot.transform, "StagingFloor", center, new Vector2(width, height),
                floorSprite, floorMat, new Color(0.7f, 0.85f, 0.95f, 1f), -20);

            // 2. Connecting Corridor Floor to Room 1
            Vector3 corridorPos = new Vector3(-11f, 0f, 0f);
            CreateTiledFloor(floorOneStagingRoot.transform, "StagingCorridor", corridorPos, new Vector2(5.5f, 3.2f),
                floorSprite, floorMat, new Color(0.7f, 0.85f, 0.95f, 1f), -19);

            // 3. Walls
            BuildStagingWalls(floorOneStagingRoot.transform, center, width, height, wallSprite, wallMat);

            // 4. First Recruitment Chest (KOL Platinum Chest)
            SpawnFirstChest(floorOneStagingRoot.transform, center + new Vector3(2.5f, 2f, 0f), room1);

            // 5. Weapon and Supply Stations
            SpawnPreparationGear(floorOneStagingRoot.transform, center);

            // 6. Signboard Banner
            CreateStagingLabel(floorOneStagingRoot.transform, center + new Vector3(0f, 4.1f, 0f),
                "TRẠM CHUẨN BỊ CA LÀM VIỆC - TẦNG 1\nHÃY CHỌN ĐỒNG ĐỘI & VŨ KHÍ TRƯỚC KHI VÀO CHIẾN ĐẤU");

            // 7. Teleport Player to the center of the staging room
            player.transform.position = center + new Vector3(-2f, 0f, 0f);

            // 8. Spawn up to 3 random hidden chests in subsequent non-boss rooms
            SpawnHiddenChestsInFloorOne();

            // 9. CyberCanal industrial props for staging atmosphere
            SpawnCyberStagingDecor(floorOneStagingRoot.transform, center);
        }

        private static void SpawnCyberStagingDecor(Transform parent, Vector3 center)
        {
            if (parent == null || parent.Find("CyberCanalDecor") != null) return;
            var decorRoot = new GameObject("CyberCanalDecor").transform;
            decorRoot.SetParent(parent, false);

            CreateCyberDecorProp(decorRoot, "Props/CyberCanal/cyber_crates_stack", center + new Vector3(-5.5f, 3.2f, 0f), 0.58f, true);
            CreateCyberDecorProp(decorRoot, "Props/CyberCanal/cyber_cable_spool", center + new Vector3(-5.6f, -3.2f, 0f), 0.52f, true);
            CreateCyberDecorProp(decorRoot, "Props/CyberCanal/cyber_crates_stack", center + new Vector3(5.4f, -3.2f, 0f), 0.55f, true);
            CreateCyberDecorProp(decorRoot, "Props/CyberCanal/cyber_pylon_neon", center + new Vector3(6.6f, 2.2f, 0f), 0.65f, true);
            CreateCyberDecorProp(decorRoot, "Props/CyberCanal/cyber_pylon_neon", center + new Vector3(6.6f, -2.2f, 0f), 0.65f, true);
        }

        private static void CreateCyberDecorProp(Transform parent, string resourcePath, Vector3 position, float scale, bool addCollider)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null) return;
            var go = new GameObject(sprite.name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 4;
            if (addCollider)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(sprite.bounds.size.x * 0.78f, sprite.bounds.size.y * 0.65f);
            }
        }

        private static void AdjustRoomOneWestWall(DungeonRoom room1)
        {
            // Find west wall in room1 children with x <= -9
            for (int i = 0; i < room1.transform.childCount; i++)
            {
                var child = room1.transform.GetChild(i);
                if (child.name.Contains("Wall") && child.localPosition.x < -8.5f && Mathf.Abs(child.localPosition.y) < 1f)
                {
                    // Split this 16-high wall into upper and lower sections to leave doorway
                    child.gameObject.SetActive(false);

                    var topWall = Object.Instantiate(child.gameObject, room1.transform);
                    topWall.name = "Wall_West_Top";
                    topWall.transform.localPosition = new Vector3(child.localPosition.x, 4.5f, 0f);
                    topWall.transform.localScale = new Vector3(1f, 6.5f, 1f);
                    topWall.SetActive(true);

                    var bottomWall = Object.Instantiate(child.gameObject, room1.transform);
                    bottomWall.name = "Wall_West_Bottom";
                    bottomWall.transform.localPosition = new Vector3(child.localPosition.x, -4.5f, 0f);
                    bottomWall.transform.localScale = new Vector3(1f, 6.5f, 1f);
                    bottomWall.SetActive(true);
                    break;
                }
            }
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

            return ctrl;
        }

        private static void BuildStagingWalls(Transform parent, Vector3 center, float width, float height, Sprite sprite, Material mat)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float wallThickness = 1f;

            // North Wall
            CreateWall(parent, "Wall_North", center + new Vector3(0f, halfH + wallThickness * 0.5f, 0f),
                new Vector2(width + wallThickness * 2f, wallThickness), sprite, mat);

            // South Wall
            CreateWall(parent, "Wall_South", center + new Vector3(0f, -halfH - wallThickness * 0.5f, 0f),
                new Vector2(width + wallThickness * 2f, wallThickness), sprite, mat);

            // West Wall
            CreateWall(parent, "Wall_West", center + new Vector3(-halfW - wallThickness * 0.5f, 0f, 0f),
                new Vector2(wallThickness, height + wallThickness * 2f), sprite, mat);

            // East Walls (with doorway opening at y = 0)
            float doorOpening = 3.4f;
            float sideH = (height - doorOpening) * 0.5f;

            CreateWall(parent, "Wall_East_Top", center + new Vector3(halfW + wallThickness * 0.5f, doorOpening * 0.5f + sideH * 0.5f, 0f),
                new Vector2(wallThickness, sideH), sprite, mat);

            CreateWall(parent, "Wall_East_Bottom", center + new Vector3(halfW + wallThickness * 0.5f, -doorOpening * 0.5f - sideH * 0.5f, 0f),
                new Vector2(wallThickness, sideH), sprite, mat);

            // Corridor North & South Walls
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

        public static void SpawnFirstChest(Transform parent, Vector3 position, DungeonRoom room)
        {
            var prefab = Resources.Load<GameObject>("Prefabs/KOL Platinum Chest");
            if (prefab == null) return;

            var chest = Object.Instantiate(prefab, position, Quaternion.identity, parent);
            chest.name = "FirstKOLChest_Recruitment";
            var interaction = chest.GetComponent<DungeonCleaner.UI.TreasureChestRecruitment>();
            if (interaction != null) interaction.room = room;
        }

        public static void SpawnPreparationGear(Transform parent, Vector3 center)
        {
            // Spawn Supply Pickups (Health & Energy)
            var hpPrefab = Resources.Load<GameObject>("Pickups/PF_Pickup_Health");
            if (hpPrefab != null)
            {
                Object.Instantiate(hpPrefab, center + new Vector3(-4f, 2.2f, 0f), Quaternion.identity, parent);
            }

            var energyPrefab = Resources.Load<GameObject>("Pickups/PF_Pickup_Energy");
            if (energyPrefab != null)
            {
                Object.Instantiate(energyPrefab, center + new Vector3(-4f, 0.8f, 0f), Quaternion.identity, parent);
            }

            // Spawn Weapon Pickups on Pedestals
            string[] weaponAssets = { "WD_BowPlus", "WD_Blowpipe", "WD_Broom" };
            for (int i = 0; i < weaponAssets.Length; i++)
            {
                var def = Resources.Load<WeaponDefinition>("Weapons/" + weaponAssets[i]);
                if (def == null)
                {
#if UNITY_EDITOR
                    def = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>(
                        "Assets/ScriptableObjects/Weapons/" + weaponAssets[i] + ".asset");
#endif
                }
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

            // Visual stand marker
            var sr = stand.AddComponent<SpriteRenderer>();
            sr.sprite = weaponDef.data.weaponSprite;
            sr.sortingOrder = 5;

            var col = stand.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.9f;

            var pickup = stand.AddComponent<WeaponPickup>();
            pickup.weapon = weaponDef;

            // Label
            CreateStagingLabel(stand.transform, position + new Vector3(0f, 0.8f, 0f), weaponDef.data.weaponName.ToUpperInvariant(), 16);
        }

        public static void CreateStagingLabel(Transform parent, Vector3 position, string text, int fontSize = 20)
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

        private static void SpawnHiddenChestsInFloorOne()
        {
            var rooms = new List<DungeonRoom>();
            foreach (var r in DungeonRoom.ActiveRooms)
            {
                if (r != null && !r.isBossRoom && r.roomIndex > 0)
                {
                    rooms.Add(r);
                }
            }

            int count = Mathf.Min(3, rooms.Count);
            int step = rooms.Count / Mathf.Max(1, count);

            var chestPrefab = Resources.Load<GameObject>("Prefabs/KOL Platinum Chest");
            if (chestPrefab == null) return;

            for (int i = 0; i < count; i++)
            {
                int targetRoomIdx = Mathf.Clamp(i * step + 1, 1, rooms.Count - 1);
                var room = rooms[targetRoomIdx];
                if (room == null) continue;

                Vector3 chestPos = room.transform.position + new Vector3(Random.Range(-4f, 4f), Random.Range(-2f, 2f), 0f);
                var chestObj = Object.Instantiate(chestPrefab, chestPos, Quaternion.identity, room.transform);
                chestObj.name = $"HiddenChest_Room_{room.roomIndex}";

                var interaction = chestObj.GetComponent<DungeonCleaner.UI.TreasureChestRecruitment>();
                if (interaction != null) interaction.room = room;

                // Add hidden controller so it only reveals when player approaches
                chestObj.AddComponent<HiddenTreasureChest>();
            }
        }
    }
}
