using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public class DungeonRoom : MonoBehaviour
    {
        [Header("Room Info")]
        public int roomIndex;
        public bool isBossRoom;
        public bool isCleared;
        public bool isPlayerInside;

        [Header("Wave Settings")]
        public int totalWaves = 2;
        public int currentWave;
        public int enemiesPerWave = 4;

        [Header("References")]
        public List<DoorController> doors = new List<DoorController>();
        public Transform[] enemySpawnPoints;
        public GameObject slimePrefab;
        public GameObject dronePrefab;
        public GameObject houndPrefab;
        public GameObject kolPrefab;
        public GameObject bossPrefab;
        public RoomEncounterDefinition encounter;
        public Sprite warningSprite;

        private readonly List<EnemyBase> activeEnemies = new List<EnemyBase>();
        public static readonly List<DungeonRoom> ActiveRooms = new List<DungeonRoom>();

        public int PendingEnemies { get; private set; }
        public int SpawnedEnemies { get; private set; }
        public int PeakAlive { get; private set; }

        public int AliveEnemies
        {
            get
            {
                activeEnemies.RemoveAll(e => e == null || e.IsDead);
                return activeEnemies.Count;
            }
        }

        public static int NextRoomIndex { get; private set; }

        public bool BonusEncounterActive { get; private set; }
        public int PendingBonusEnemies { get; private set; }
        private bool bonusEncounterUsed;
        private bool shopSpawned;
        private bool routeChoiceMade;

        private Collider2D roomCollider;
        private readonly HashSet<PlayerController> charactersInRoom = new HashSet<PlayerController>();
        private float partyWaitingTimer = 0f;
        private const float MAX_PARTY_WAIT_TIME = 2.5f;

        private void Awake()
        {
            roomCollider = GetComponent<Collider2D>();
            if (roomCollider == null) roomCollider = GetComponentInChildren<Collider2D>();

            if (roomIndex == 0)
            {
                NextRoomIndex = 0;
                var entryDoor = transform.Find("Door_Entry")?.GetComponent<DoorController>();
                if (entryDoor != null && !doors.Contains(entryDoor))
                {
                    doors.Insert(0, entryDoor);
                }
            }
        }

        private void OnEnable()
        {
            if (!ActiveRooms.Contains(this)) ActiveRooms.Add(this);
        }

        private void OnDisable()
        {
            ActiveRooms.Remove(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                charactersInRoom.Add(pc);
                CheckPartyEntry();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                charactersInRoom.Remove(pc);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                if (!charactersInRoom.Contains(pc))
                {
                    charactersInRoom.Add(pc);
                }
                CheckPartyEntry();
            }
        }

        private void CheckPartyEntry()
        {
            if (isCleared || isPlayerInside) return;
            if (!CanEnterOnCurrentFloor()) return;

            charactersInRoom.RemoveWhere(c => c == null);

            var controlled = CompanionControlManager.Instance != null 
                ? CompanionControlManager.Instance.ControlledController 
                : FindAnyObjectByType<PlayerController>();

            if (controlled == null) return;

            // Only proceed if the main controlled player is inside the room
            if (!IsCharacterInside(controlled))
            {
                partyWaitingTimer = 0f;
                return;
            }

            var roster = CompanionControlManager.Instance != null 
                ? CompanionControlManager.Instance.GetAllLivingMembers() 
                : null;

            bool allInside = true;
            if (roster != null && roster.Count > 1)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    var member = roster[i];
                    if (member == null) continue;
                    var health = member.GetComponent<PlayerHealth>();
                    if (health != null && health.IsDead) continue;

                    if (!IsCharacterInside(member))
                    {
                        allInside = false;
                        break;
                    }
                }
            }

            if (allInside)
            {
                partyWaitingTimer = 0f;
                EnterRoom();
            }
            else
            {
                // Wait for all trailing companions to pass through the door into the room
                partyWaitingTimer += Time.deltaTime;
                if (partyWaitingTimer >= MAX_PARTY_WAIT_TIME)
                {
                    // If a companion got caught on geometry or lagged behind, pull them into the room
                    if (roster != null)
                    {
                        for (int i = 0; i < roster.Count; i++)
                        {
                            var member = roster[i];
                            if (member != null && !IsCharacterInside(member))
                            {
                                var health = member.GetComponent<PlayerHealth>();
                                if (health != null && health.IsDead) continue;

                                member.transform.position = controlled.transform.position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), 0f);
                                charactersInRoom.Add(member);
                            }
                        }
                    }
                    partyWaitingTimer = 0f;
                    EnterRoom();
                }
            }
        }

        private bool CanEnterOnCurrentFloor()
        {
            int floor = RunSession.CurrentFloor;
            if (floor >= 3) return FloorThreeMapGenerator.CanEnter(this);
            if (floor >= 2) return FloorTwoMapGenerator.CanEnter(this);
            return roomIndex == NextRoomIndex;
        }

        private bool IsCharacterInside(PlayerController pc)
        {
            if (pc == null) return false;
            if (charactersInRoom.Contains(pc)) return true;
            if (roomCollider != null && roomCollider.bounds.Contains(pc.transform.position)) return true;
            return false;
        }

        public void EnterRoom()
        {
            if (isCleared || isPlayerInside) return;
            if (!CanEnterOnCurrentFloor()) return;

            isPlayerInside = true;
            CloseDoors();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.currentRoomIndex = roomIndex;
            }

            SpawnRoomAtmosphere();

            StartCoroutine(EncounterRoutine());
        }

        private void SpawnRoomAtmosphere()
        {
            if (isBossRoom) return;

            // Spawn 3-5 bio-waste stains across the room to enrich the environment and KPI goals
            int stainCount = Random.Range(3, 6);
            for (int i = 0; i < stainCount; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-6.5f, 6.5f), Random.Range(-3.5f, 3.5f), 0f);
                Vector3 spawnPos = transform.position + offset;
                if (IsSafe(spawnPos))
                {
                    GameObject wasteGo = new GameObject("RoomBioStain");
                    wasteGo.transform.position = spawnPos;
                    var sr = wasteGo.AddComponent<SpriteRenderer>();
                    sr.sprite = warningSprite; // Use sprite or fallback
                    sr.color = new Color(0.12f, 0.95f, 0.35f, 0.65f); // Neon green bio waste
                    sr.sortingOrder = -5;
                    wasteGo.transform.localScale = Vector3.one * 0.9f;

                    var col = wasteGo.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.55f;

                    var waste = wasteGo.AddComponent<WasteCleanerTarget>();
                    waste.type = WasteCleanerTarget.WasteType.BioWaste;
                    waste.kpiValue = 20f;
                }
            }
        }

        public void CloseDoors()
        {
            foreach (var d in doors)
            {
                if (d != null) d.SetDoorState(false);
            }
        }

        public void OpenDoors()
        {
            bool floorTwoManaged = RunSession.CurrentFloor == 2 && FloorTwoMapGenerator.IsGenerated;
            foreach (var d in doors)
            {
                if (d == null) continue;
                d.SetDoorState(!floorTwoManaged || FloorTwoMapGenerator.CanOpenDoor(d));
            }
        }

        private IEnumerator EncounterRoutine()
        {
            yield return new WaitForSeconds(1f);

            if (isBossRoom)
            {
                Vector3 pos = transform.position + Vector3.up * 2f;
                yield return Warning(pos, 1.2f);

                EnemyBase boss = null;
                if (RunSession.CurrentFloor == 3)
                    boss = FloorThreeFireWolf.Spawn(pos, bossPrefab);
                else if (RunSession.CurrentFloor >= 2)
                    boss = FloorTwoWarden.Spawn(pos, bossPrefab);
                else if (bossPrefab != null)
                    boss = Instantiate(bossPrefab, pos, Quaternion.identity).GetComponent<CMSBoss>();

                if (boss != null)
                {
                    ApplyFloorDifficulty(boss);
                    activeEnemies.Add(boss);
                    SpawnedEnemies++;
                    currentWave = 1;
                    while (boss != null && !boss.IsDead) yield return null;
                }

                foreach (var e in activeEnemies)
                {
                    if (e != null && !e.IsDead) e.TakeDamage(100000f, Vector2.zero);
                }

                ClearEnemyProjectiles();
                yield return new WaitForSeconds(1f);
            }
            else
            {
                if (encounter != null && encounter.waveCounts != null && encounter.waveCounts.Length > 0)
                {
                    totalWaves = encounter.waveCounts.Length;

                    foreach (int count in encounter.waveCounts)
                    {
                        int failedSpawnAttempts = 0;
                        currentWave++;
                        PendingEnemies = count;

                        while (PendingEnemies > 0 || AliveEnemies > 0)
                        {
                            if (PendingEnemies > 0 && AliveEnemies <= encounter.refillThreshold)
                            {
                                int batch = Mathf.Min(PendingEnemies, Mathf.Min(encounter.batchSize, encounter.maxAlive - AliveEnemies));
                                for (int i = 0; i < batch; i++)
                                {
                                    Vector3 pos;
                                    if (!TrySpawnPosition(out pos))
                                    {
                                        failedSpawnAttempts++;
                                        if (failedSpawnAttempts >= 5)
                                        {
                                            PendingEnemies--;
                                            failedSpawnAttempts = 0;
                                            Debug.LogWarning($"[DungeonRoom {roomIndex}] Skipped one enemy after repeated blocked spawn positions.");
                                        }
                                        else
                                        {
                                            i--;
                                            yield return new WaitForSeconds(0.25f);
                                        }
                                        continue;
                                    }

                                    yield return Warning(pos, encounter.warningDuration);

                                    if (!IsSafe(pos))
                                    {
                                        failedSpawnAttempts++;
                                        if (failedSpawnAttempts >= 5)
                                        {
                                            PendingEnemies--;
                                            failedSpawnAttempts = 0;
                                            Debug.LogWarning($"[DungeonRoom {roomIndex}] Skipped one enemy after repeated blocked spawn positions.");
                                        }
                                        else i--;
                                        continue;
                                    }

                                    failedSpawnAttempts = 0;
                                    SpawnAt(pos);
                                    PendingEnemies--;
                                }
                            }
                            yield return new WaitForSeconds(0.15f);
                        }
                        yield return new WaitForSeconds(1f);
                    }
                }
            }

            ClearEnemyProjectiles();
            isCleared = true;
            isPlayerInside = false;
            if (RunSession.CurrentFloor >= 3) FloorThreeMapGenerator.NotifyRoomCleared(this);
            else if (RunSession.CurrentFloor >= 2) FloorTwoMapGenerator.NotifyRoomCleared(this);
            else NextRoomIndex = roomIndex + 1;
            OpenDoors();
            if (roomIndex == 3) SpawnMidFloorBranches();

            var player = FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                player.RestoreEnergy(40f);
                if (player.currentHealth < player.maxHealth * 0.6f)
                {
                    player.Heal(1f);
                }
            }

            if (isBossRoom)
            {
                if (RunSession.CurrentFloor == 1 && player != null) player.hasSecretUsb = true;
                GameManager.Instance?.TriggerVictory(RunSession.CurrentFloor == 1);
            }
            else
            {
                GameManager.Instance?.upgradeUI?.ShowUpgradeSelection();
            }
        }

        private void SpawnMidFloorBranches()
        {
            DungeonRouteType[] routes = { DungeonRouteType.Shop, DungeonRouteType.Treasure, DungeonRouteType.Challenge };
            for (int i = 0; i < routes.Length; i++)
            {
                var choice = new GameObject("RouteChoice_" + routes[i]);
                choice.transform.position = transform.position + new Vector3((i - 1f) * 2.1f, 1.1f, 0f);
                choice.AddComponent<DungeonBranchChoice>().SetUp(this, routes[i]);
            }
        }

        public bool TryChooseBranch(DungeonRouteType route, PlayerStats player)
        {
            if (routeChoiceMade || !isCleared || player == null) return false;
            if (route == DungeonRouteType.Challenge && !TryStartBonusEncounter(2)) return false;

            routeChoiceMade = true;
            ClearBranchChoices();
            switch (route)
            {
                case DungeonRouteType.Shop:
                    SpawnMidFloorShop();
                    FloatingText.Create(transform.position + Vector3.up, "MERCHANT ROUTE UNLOCKED", Color.cyan);
                    break;
                case DungeonRouteType.Treasure:
                    player.AddCoins(20);
                    FloatingText.Create(transform.position + Vector3.up, "TREASURE ROUTE • +20 COINS", Color.yellow);
                    break;
                case DungeonRouteType.Challenge:
                    FloatingText.Create(transform.position + Vector3.up, "CHALLENGE ROUTE • DEFEAT ENEMIES FOR REWARD", Color.red);
                    break;
            }
            return true;
        }

        private void ClearBranchChoices()
        {
            var choices = GetComponentsInChildren<DungeonBranchChoice>(true);
            foreach (var choice in choices) if (choice != null) Destroy(choice.gameObject);
        }

        private void SpawnMidFloorShop()
        {
            if (shopSpawned) return;
            shopSpawned = true;
            Vector3 center = transform.position + new Vector3(0f, 1.2f, 0f);
            ShopItemType[] offers = { ShopItemType.Health, ShopItemType.Shield, ShopItemType.Energy, ShopItemType.Damage };
            int[] prices = { 12, 12, 8, 18 };
            for (int i = 0; i < offers.Length; i++)
            {
                Vector3 offset = new Vector3((i - 1.5f) * 1.15f, 0f, 0f);
                var station = new GameObject("ShopOffer_" + offers[i]);
                station.transform.position = center + offset;
                station.AddComponent<DungeonShopStation>().SetUp(this, offers[i], prices[i]);
            }
        }

        private void ClearEnemyProjectiles()
        {
            var projectiles = FindObjectsByType<Combat.Projectile>(FindObjectsSortMode.None);
            foreach (var p in projectiles)
            {
                if (p != null && !p.isPlayerProjectile)
                {
                    Destroy(p.gameObject);
                }
            }
        }

        public bool TryStartBonusEncounter(int count)
        {
            if (!isCleared || isBossRoom || BonusEncounterActive || bonusEncounterUsed || slimePrefab == null)
            {
                return false;
            }

            bonusEncounterUsed = true;
            BonusEncounterActive = true;
            PendingBonusEnemies = Mathf.Clamp(count, 1, 2);
            CloseDoors();
            StartCoroutine(BonusRoutine());
            return true;
        }

        private IEnumerator BonusRoutine()
        {
            while (PendingBonusEnemies > 0)
            {
                Vector3 pos;
                if (!TrySpawnPosition(out pos))
                {
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }

                yield return Warning(pos, 1f);

                if (!IsSafe(pos)) continue;

                var e = Instantiate(slimePrefab, pos, Quaternion.identity).GetComponent<EnemyBase>();
                if (e != null)
                {
                    e.maxHealth = 12f;
                    ApplyFloorDifficulty(e);
                    activeEnemies.Add(e);
                    PendingBonusEnemies--;
                }
            }

            while (AliveEnemies > 0)
            {
                yield return new WaitForSeconds(0.15f);
            }

            ClearEnemyProjectiles();
            BonusEncounterActive = false;
            OpenDoors();

            var player = FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                player.AddCoins(18);
                player.RestoreEnergy(20f);
            }

            Combat.FloatingText.Create(transform.position, "AMBUSH CLEARED: +18 COINS, +20 ENERGY", Color.green, 0.9f);
        }

        public void RegisterMinion(EnemyBase enemy)
        {
            if (enemy != null) activeEnemies.Add(enemy);
        }

        private void SpawnAt(Vector3 pos)
        {
            var prefabs = new[] { slimePrefab, dronePrefab, houndPrefab, kolPrefab };
            int maxType = encounter != null ? encounter.highestEnemyType : 0;
            if (RunSession.CurrentFloor >= 2) maxType = 4;
            int type = Random.Range(0, maxType + 1);
            EnemyBase enemy;
            if (type == 4 && RunSession.CurrentFloor >= 2)
                enemy = RiftSentry.Spawn(pos, dronePrefab != null ? dronePrefab : slimePrefab);
            else
            {
                type = Mathf.Clamp(type, 0, prefabs.Length - 1);
                if (prefabs[type] == null) return;
                enemy = Instantiate(prefabs[type], pos, Quaternion.identity).GetComponent<EnemyBase>();
            }
            if (enemy != null)
            {
                float scale = encounter != null ? encounter.healthScale : 1f;
                enemy.maxHealth *= scale;
                ApplyFloorDifficulty(enemy);
                enemy.currentHealth = enemy.maxHealth;
                activeEnemies.Add(enemy);
                SpawnedEnemies++;
                PeakAlive = Mathf.Max(PeakAlive, AliveEnemies);
            }
        }

        private static void ApplyFloorDifficulty(EnemyBase enemy)
        {
            if (enemy == null) return;
            int floor = GameManager.Instance != null ? GameManager.Instance.currentFloor : RunSession.CurrentFloor;
            float floorScale = 1f + Mathf.Max(0, floor - 1) * 0.35f;
            enemy.maxHealth *= floorScale;
            enemy.currentHealth = enemy.maxHealth;
            enemy.contactDamage *= 1f + Mathf.Max(0, floor - 1) * 0.12f;
            enemy.moveSpeed *= 1f + Mathf.Min(0.25f, Mathf.Max(0, floor - 1) * 0.04f);
        }

        public bool TrySpawnPosition(out Vector3 pos)
        {
            int pointCount = enemySpawnPoints != null ? enemySpawnPoints.Length : 0;
            int start = pointCount > 0 ? Random.Range(0, pointCount) : 0;
            for (int i = 0; i < pointCount; i++)
            {
                int idx = (start + i) % pointCount;
                if (enemySpawnPoints[idx] == null) continue;
                pos = enemySpawnPoints[idx].position;
                if (IsSafe(pos)) return true;
            }

            // Props or party members may occupy authored spawn points. Search the room interior
            // before giving up so an encounter cannot loop forever on a blocked point set.
            Bounds bounds = roomCollider != null
                ? roomCollider.bounds
                : new Bounds(transform.position, new Vector3(16f, 12f, 0f));
            const float margin = 1f;
            for (int attempt = 0; attempt < 32; attempt++)
            {
                pos = new Vector3(
                    Random.Range(bounds.min.x + margin, bounds.max.x - margin),
                    Random.Range(bounds.min.y + margin, bounds.max.y - margin),
                    transform.position.z);
                if (IsSafe(pos)) return true;
            }

            pos = transform.position;
            return false;
        }

        public bool IsSafe(Vector3 pos)
        {
            var player = FindFirstObjectByType<PlayerController>();
            float minDist = encounter != null ? encounter.minPlayerDistance : 3f;
            if (player != null && Vector2.Distance(player.transform.position, pos) < minDist)
            {
                return false;
            }

            foreach (var c in Physics2D.OverlapCircleAll(pos, 0.55f))
            {
                if (!c.isTrigger) return false;
            }
            return true;
        }

        public IEnumerator Warning(Vector3 pos, float duration)
        {
            var go = new GameObject("SpawnWarning");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = warningSprite;
            sr.color = new Color(1f, 0.25f, 0.12f, 0.8f);
            sr.sortingOrder = 4;
            go.transform.localScale = Vector3.one * 0.8f;

            yield return new WaitForSeconds(duration);
            Destroy(go);
        }
    }
}
