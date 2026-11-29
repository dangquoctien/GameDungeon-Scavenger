using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.UI
{
    public class MiniMapController : MonoBehaviour
    {
        public Transform playerTransform;
        public RectTransform playerIcon;
        public float mapScale = 4f;

        [Header("Dot Colors")]
        public Color playerColor = new Color(0.25f, 1f, 0.45f, 1f);
        public Color enemyColor = new Color(1f, 0.22f, 0.2f, 1f);
        public Color bossColor = new Color(1f, 0.05f, 0.05f, 1f);

        [Header("Dot Sizes")]
        public float playerDotSize = 9f;
        public float enemyDotSize = 6f;
        public float bossDotSize = 14f;

        RectTransform bounds;
        RectTransform markerRoot;
        RectTransform enemyRoot;
        readonly Dictionary<DungeonRoom, Image> roomMarkers = new Dictionary<DungeonRoom, Image>();
        readonly Dictionary<EnemyBase, Image> enemyDots = new Dictionary<EnemyBase, Image>();
        readonly List<GameObject> markerObjects = new List<GameObject>();
        Vector2 mapOrigin;
        float fittedScale = 4f;

        static Sprite dotSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Game" && scene.name != "Floor2_AncientMaze" && scene.name != "DarkCathedral_Catacombs") return;
            EnsureMiniMapActive();
        }

        static void EnsureMiniMapActive()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                var maps = root.GetComponentsInChildren<MiniMapController>(true);
                if (maps.Length == 0) continue;
                foreach (var map in maps)
                    if (map != null && !map.gameObject.activeSelf) map.gameObject.SetActive(true);
                return;
            }
            CreateFallback();
        }

        static void CreateFallback()
        {
            var scene = SceneManager.GetActiveScene();
            Canvas canvas = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<Canvas>(true);
                if (found != null && found.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = found; break; }
                if (found != null && canvas == null) canvas = found;
            }
            if (canvas == null) return;

            var go = new GameObject("MiniMapContainer", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -16f);
            rect.sizeDelta = new Vector2(150f, 150f);
            var image = go.GetComponent<Image>();
            image.color = new Color(0.06f, 0.08f, 0.12f, 0.82f);
            image.raycastTarget = false;
            go.AddComponent<MiniMapController>();
        }

        void Awake()
        {
            bounds = GetComponent<RectTransform>();
            markerRoot = CreateLayer("RoomMarkers");
            enemyRoot = CreateLayer("EnemyDots");

            var selfImage = GetComponent<Image>();
            if (selfImage != null) selfImage.raycastTarget = false;
            foreach (var image in GetComponentsInChildren<Image>(true))
                image.raycastTarget = false;
        }

        RectTransform CreateLayer(string layerName)
        {
            var go = new GameObject(layerName, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        void Start()
        {
            var player = PlayerStats.Instance;
            if (player != null) playerTransform = player.transform;
            EnsurePlayerIcon();
            BuildRoomMarkers();
        }

        void Update()
        {
            var player = PlayerStats.Instance;
            if (player != null) playerTransform = player.transform;

            EnsurePlayerIcon();
            RefreshRoomsIfNeeded();

            if (playerTransform != null && playerIcon != null)
                playerIcon.anchoredPosition = ToMapPoint(playerTransform.position);

            foreach (var entry in roomMarkers)
            {
                var room = entry.Key;
                if (room == null || entry.Value == null) continue;
                entry.Value.color = room.isBossRoom ? new Color(1f, 0.3f, 0.22f, 0.85f) :
                    room.isCleared ? new Color(0.2f, 0.85f, 0.6f, 0.85f) :
                    room.isPlayerInside ? new Color(1f, 0.75f, 0.2f, 0.9f) :
                    new Color(0.5f, 0.55f, 0.65f, 0.7f);
            }

            SyncEnemyDots();
        }

        void EnsurePlayerIcon()
        {
            if (playerIcon == null)
            {
                var go = new GameObject("PlayerDot", typeof(RectTransform), typeof(Image));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                var image = go.GetComponent<Image>();
                image.sprite = GetDotSprite();
                image.raycastTarget = false;
                playerIcon = rect;
            }

            if (playerIcon.GetSiblingIndex() != transform.childCount - 1) playerIcon.SetAsLastSibling();
            playerIcon.anchorMin = playerIcon.anchorMax = new Vector2(0.5f, 0.5f);
            playerIcon.sizeDelta = new Vector2(playerDotSize, playerDotSize);
            var icon = playerIcon.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = GetDotSprite();
                icon.color = playerColor;
                icon.raycastTarget = false;
            }
        }

        void SyncEnemyDots()
        {
            var active = EnemyBase.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                if (enemy == null) continue;

                if (enemy.IsDead)
                {
                    RemoveEnemyDot(enemy);
                    continue;
                }

                bool isBoss = enemy is CMSBoss || enemy is FloorTwoWarden || enemy.maxHealth >= 200f;
                float size = isBoss ? bossDotSize : enemyDotSize;

                if (!enemyDots.TryGetValue(enemy, out var dot) || dot == null)
                {
                    var go = new GameObject("EnemyDot", typeof(RectTransform), typeof(Image));
                    var rect = go.GetComponent<RectTransform>();
                    rect.SetParent(enemyRoot != null ? (Transform)enemyRoot : transform, false);
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                    dot = go.GetComponent<Image>();
                    dot.sprite = GetDotSprite();
                    dot.raycastTarget = false;
                    enemyDots[enemy] = dot;
                }

                dot.rectTransform.sizeDelta = new Vector2(size, size);
                dot.color = isBoss ? bossColor : enemyColor;
                dot.rectTransform.anchoredPosition = ToMapPoint(enemy.transform.position);
            }

            if (enemyDots.Count == 0) return;
            var stale = new List<EnemyBase>();
            foreach (var entry in enemyDots)
            {
                if (entry.Key == null || entry.Value == null) { stale.Add(entry.Key); continue; }
                if (entry.Key.IsDead || !active.Contains(entry.Key)) stale.Add(entry.Key);
            }
            for (int i = 0; i < stale.Count; i++) RemoveEnemyDot(stale[i]);
        }

        void RemoveEnemyDot(EnemyBase enemy)
        {
            if (enemy != null && enemyDots.TryGetValue(enemy, out var dot) && dot != null)
                Destroy(dot.gameObject);
            if (enemy != null) enemyDots.Remove(enemy);
        }

        Vector2 ToMapPoint(Vector2 world)
        {
            Vector2 pos = (world - mapOrigin) * fittedScale;
            if (bounds != null)
            {
                Vector2 half = bounds.rect.size * 0.5f - new Vector2(9f, 9f);
                half.x = Mathf.Max(1f, half.x);
                half.y = Mathf.Max(1f, half.y);
                pos.x = Mathf.Clamp(pos.x, -half.x, half.x);
                pos.y = Mathf.Clamp(pos.y, -half.y, half.y);
            }
            return pos;
        }

        void RefreshRoomsIfNeeded()
        {
            var rooms = DungeonRoom.ActiveRooms;
            int liveRooms = 0;
            foreach (var room in rooms)
            {
                if (room == null) continue;
                liveRooms++;
                if (!roomMarkers.ContainsKey(room)) { BuildRoomMarkers(); return; }
            }
            if (liveRooms != roomMarkers.Count) BuildRoomMarkers();
        }

        void BuildRoomMarkers()
        {
            foreach (var marker in markerObjects)
                if (marker != null) Destroy(marker);
            markerObjects.Clear();
            roomMarkers.Clear();

            var rooms = DungeonRoom.ActiveRooms;
            if (bounds == null) bounds = GetComponent<RectTransform>();

            if (rooms.Count == 0)
            {
                mapOrigin = playerTransform != null ? (Vector2)playerTransform.position : Vector2.zero;
                fittedScale = mapScale > 0f ? mapScale : 4f;
                return;
            }

            bool hasAny = false;
            Vector2 min = Vector2.zero;
            Vector2 max = Vector2.zero;
            foreach (var room in rooms)
            {
                if (room == null) continue;
                Vector2 pos = room.transform.position;
                if (!hasAny) { min = pos; max = pos; hasAny = true; }
                else { min = Vector2.Min(min, pos); max = Vector2.Max(max, pos); }
            }
            if (!hasAny) return;

            mapOrigin = (min + max) * 0.5f;
            Vector2 available = (bounds != null ? bounds.rect.size : new Vector2(140f, 140f)) - new Vector2(36f, 36f);
            Vector2 span = max - min;
            float sx = available.x / Mathf.Max(1f, span.x);
            float sy = available.y / Mathf.Max(1f, span.y);
            fittedScale = Mathf.Min(sx, sy);
            if (float.IsInfinity(fittedScale) || float.IsNaN(fittedScale) || fittedScale <= 0f)
                fittedScale = mapScale;

            foreach (var room in rooms)
            {
                if (room == null) continue;
                var markerObject = new GameObject("RoomMarker_" + room.roomIndex, typeof(RectTransform), typeof(Image));
                var parent = markerRoot != null ? (Transform)markerRoot : transform;
                markerObject.transform.SetParent(parent, false);
                var rect = markerObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = room.isBossRoom ? new Vector2(20f, 20f) : new Vector2(14f, 14f);
                rect.anchoredPosition = ((Vector2)room.transform.position - mapOrigin) * fittedScale;
                var image = markerObject.GetComponent<Image>();
                image.sprite = GetDotSprite();
                image.raycastTarget = false;
                roomMarkers[room] = image;
                markerObjects.Add(markerObject);
            }
        }

        static Sprite GetDotSprite()
        {
            if (dotSprite != null) return dotSprite;

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float radius = size * 0.5f - 1f;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - distance + 0.75f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            dotSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return dotSprite;
        }
    }
}
