using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Rải mỏ khoáng năng lượng vào từng phòng khi vào tầng hầm.
    /// Phòng bắt đầu (roomIndex 0, nơi có trạm chuẩn bị) luôn được để trống,
    /// các phòng còn lại mỗi phòng có vài mỏ để thợ mỏ tự đào khi AI điều khiển.
    /// Mỏ được dựng bằng sprite sinh tại chỗ nên không cần prefab hay sửa tay scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnergyCrystalSpawner : MonoBehaviour
    {
        [Header("Số lượng")]
        [Tooltip("Số mỏ đặt trong mỗi phòng. Phòng bắt đầu luôn bỏ trống.")]
        [Range(1, 6)] public int nodesPerRoom = 2;
        [Tooltip("Số mỏ tối đa cho cả map.")]
        [Range(1, 40)] public int maxNodes = 20;

        [Header("Khoảng cách")]
        [Tooltip("Khoảng cách tối thiểu giữa hai mỏ.")]
        public float minSpacing = 3.2f;
        [Tooltip("Bán kính kiểm tra vật cản trước khi đặt mỏ.")]
        public float clearance = 0.7f;
        [Tooltip("Chừa mép tường khi đặt mỏ trong phòng.")]
        public float roomEdgeMargin = 1.7f;
        [Tooltip("Không đặt mỏ quá sát chỗ nhân vật đang đứng.")]
        public float minDistanceFromPlayer = 3.5f;

        [Header("Khu vực rải dự phòng")]
        [Tooltip("Dùng khi scene không có DungeonRoom nào để bám theo.")]
        public bool centerOnPlayer = true;
        public Vector2 areaCenter = Vector2.zero;
        public Vector2 areaHalfExtents = new Vector2(12f, 8f);
        public LayerMask blockedMask = ~0;

        [Header("Thời điểm")]
        [Tooltip("Chờ phòng sinh xong rồi mới rải mỏ.")]
        public float spawnDelay = 1.2f;

        /// <summary>Bán kính quanh chỗ xuất phát luôn không có mỏ (dùng cho khu vực dự phòng).</summary>
        const float StartRoomClearRadius = 9f;

        Vector2 startPosition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        static void EnsureForScene(Scene scene)
        {
            if (scene.name == "Lobby") return;
            if (FindFirstObjectByType<EnergyCrystalSpawner>() != null) return;
            new GameObject("EnergyCrystalSpawner").AddComponent<EnergyCrystalSpawner>();
        }

        void Start()
        {
            startPosition = PlayerStats.Instance != null ? PlayerStats.Instance.transform.position : areaCenter;
            StartCoroutine(SpawnRoutine());
        }

        IEnumerator SpawnRoutine()
        {
            yield return new WaitForSecondsRealtime(spawnDelay);

            var placed = new List<Vector2>();
            int created = 0;

            var rooms = CollectRooms();
            for (int r = 0; r < rooms.Count && created < maxNodes; r++)
            {
                var room = rooms[r];
                for (int i = 0; i < nodesPerRoom && created < maxNodes; i++)
                {
                    if (!TryPlaceInRoom(room, placed, out Vector2 position)) continue;
                    placed.Add(position);
                    CreateNode(position, RollTier(), created);
                    created++;
                }
            }

            if (created > 0) yield break;

            // Scene không có phòng (hoặc phòng chưa sinh kịp): rải quanh nhân vật
            // nhưng vẫn chừa khu vực xuất phát.
            Vector2 center = centerOnPlayer && PlayerStats.Instance != null
                ? (Vector2)PlayerStats.Instance.transform.position
                : areaCenter;

            int attempts = maxNodes * 30;
            for (int i = 0; i < attempts && created < maxNodes; i++)
            {
                Vector2 candidate = center + new Vector2(
                    Random.Range(-areaHalfExtents.x, areaHalfExtents.x),
                    Random.Range(-areaHalfExtents.y, areaHalfExtents.y));

                if (Vector2.Distance(candidate, startPosition) < StartRoomClearRadius) continue;
                if (!IsPlacementValid(candidate, placed)) continue;

                placed.Add(candidate);
                CreateNode(candidate, RollTier(), created);
                created++;
            }
        }

        /// <summary>Danh sách phòng được phép có mỏ: bỏ phòng bắt đầu và phòng boss.</summary>
        static List<DungeonRoom> CollectRooms()
        {
            var rooms = new List<DungeonRoom>();
            var active = DungeonRoom.ActiveRooms;
            for (int i = 0; i < active.Count; i++)
            {
                var room = active[i];
                if (room == null || room.roomIndex <= 0 || room.isBossRoom) continue;
                rooms.Add(room);
            }
            rooms.Sort((a, b) => a.roomIndex.CompareTo(b.roomIndex));
            return rooms;
        }

        bool TryPlaceInRoom(DungeonRoom room, List<Vector2> placed, out Vector2 position)
        {
            position = default;
            if (room == null) return false;

            Bounds bounds = RoomBounds(room);
            Vector2 center = bounds.center;
            float halfX = Mathf.Max(0.5f, bounds.extents.x - roomEdgeMargin);
            float halfY = Mathf.Max(0.5f, bounds.extents.y - roomEdgeMargin);

            for (int attempt = 0; attempt < 48; attempt++)
            {
                Vector2 candidate = center + new Vector2(
                    Random.Range(-halfX, halfX),
                    Random.Range(-halfY, halfY));

                if (!IsPlacementValid(candidate, placed)) continue;
                position = candidate;
                return true;
            }
            return false;
        }

        static Bounds RoomBounds(DungeonRoom room)
        {
            var col = room.GetComponent<Collider2D>();
            if (col == null) col = room.GetComponentInChildren<Collider2D>();
            if (col != null && col.bounds.size.sqrMagnitude > 1f) return col.bounds;
            return new Bounds(room.transform.position, new Vector3(14f, 10f, 1f));
        }

        bool IsPlacementValid(Vector2 candidate, List<Vector2> placed)
        {
            if (PlayerStats.Instance != null &&
                Vector2.Distance(PlayerStats.Instance.transform.position, candidate) < minDistanceFromPlayer)
                return false;

            for (int i = 0; i < placed.Count; i++)
            {
                if (Vector2.Distance(placed[i], candidate) < minSpacing) return false;
            }

            return !IsBlocked(candidate);
        }

        bool IsBlocked(Vector2 candidate)
        {
            var hits = Physics2D.OverlapCircleAll(candidate, clearance, blockedMask);
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit == null || hit.isTrigger) continue;
                if (hit.GetComponentInParent<PlayerStats>() != null) continue;
                if (hit.GetComponentInParent<EnergyCrystalNode>() != null) continue;
                if (hit.GetComponentInParent<DoorController>() != null) continue;
                return true;
            }
            return false;
        }

        static CrystalTier RollTier()
        {
            float roll = Random.value;
            if (roll < 0.1f) return CrystalTier.Gold;
            if (roll < 0.38f) return CrystalTier.Red;
            return CrystalTier.Blue;
        }

        void CreateNode(Vector2 position, CrystalTier tier, int index)
        {
            var go = new GameObject($"Crystal_{tier}_{index}");
            go.transform.SetParent(transform, false);
            go.transform.position = position;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = CrystalOreArt.Build(tier, index, false);
            renderer.sortingOrder = 3;
            renderer.color = Color.white;

            var node = go.AddComponent<EnergyCrystalNode>();
            node.artVariant = index;
            node.crystalRenderer = renderer;

            // Tầng 3 là hầm độc: mỏ dai gấp đôi nhưng nhả nhiều tinh thể hơn.
            int floor = GameManager.Instance != null ? GameManager.Instance.currentFloor : RunSession.CurrentFloor;
            bool deeper = floor >= 3;
            node.hitsMultiplier = deeper ? 2f : 1f;
            node.yieldMultiplier = deeper ? 1.5f : 1f;
            node.ConfigureTier(tier);
        }
    }
}
