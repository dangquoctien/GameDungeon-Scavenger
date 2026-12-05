using System.Collections;
using System.Collections.Generic;
using DungeonCleaner.Dungeon;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.Story
{
    /// <summary>Places optional evidence after each floor's rooms exist; it never changes doors or encounters.</summary>
    public sealed class LoreDiscoveryDirector : MonoBehaviour
    {
        private static LoreDiscoveryDirector instance;
        private static readonly Sprite[] evidenceSprites = new Sprite[3];
        private static Sprite cacheSprite;
        private readonly HashSet<string> spawnedForScene = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var root = new GameObject("LoreDiscoveryDirector");
            instance = root.AddComponent<LoreDiscoveryDirector>();
            DontDestroyOnLoad(root);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            gameObject.AddComponent<LoreJournalUI>();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StopAllCoroutines();
            spawnedForScene.Clear();
            int floor = FloorForScene(scene.name);
            GetComponent<LoreJournalUI>()?.SetAvailable(floor > 0);
            if (floor > 0) StartCoroutine(PlaceEvidenceWhenReady(floor));
        }

        private static int FloorForScene(string sceneName)
        {
            if (sceneName == "Game") return 1;
            if (sceneName == "Floor2_AncientMaze") return 2;
            if (sceneName == "DarkCathedral_Catacombs") return 3;
            return 0;
        }

        private IEnumerator PlaceEvidenceWhenReady(int floor)
        {
            int expected = floor == 3 ? 12 : 9;
            float timeout = 12f;
            while (DungeonRoom.ActiveRooms.Count < expected && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            var rooms = new List<DungeonRoom>(DungeonRoom.ActiveRooms);
            rooms.RemoveAll(r => r == null || r.isBossRoom);
            if (floor == 3) rooms.RemoveAll(r => !r.name.StartsWith("LV3_Room_"));
            rooms.Sort((a, b) => a.roomIndex.CompareTo(b.roomIndex));
            var clues = LoreCaseFile.ForFloor(floor);

            for (int i = 0; i < clues.Count; i++)
            {
                var clue = clues[i];
                if (LoreCaseFile.IsFound(clue.id) || spawnedForScene.Contains(clue.id)) continue;
                DungeonRoom room = FindRoom(rooms, clue.roomIndex, i);
                if (room == null) continue;
                Vector3 position = CluePosition(room, i);
                var go = new GameObject("CaseEvidence_" + clue.id);
                go.transform.position = position;
                var interactable = go.AddComponent<LoreEvidenceInteractable>();
                interactable.Configure(clue.id, room, EvidenceIcon(clue.style), Accent(clue.style));
                spawnedForScene.Add(clue.id);
            }

            if (LoreCaseFile.FloorSetComplete(floor) && !LoreCaseFile.CacheClaimed(floor))
            {
                var finalRecord = clues[clues.Count - 1];
                var cacheRoom = FindRoom(rooms, finalRecord.roomIndex, rooms.Count - 1);
                if (cacheRoom != null) SpawnCache(cacheRoom, CluePosition(cacheRoom, 1), floor);
            }
        }

        private static DungeonRoom FindRoom(List<DungeonRoom> rooms, int preferredIndex, int fallbackIndex)
        {
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].roomIndex == preferredIndex) return rooms[i];
            if (rooms.Count == 0) return null;
            return rooms[Mathf.Clamp(fallbackIndex + 1, 0, rooms.Count - 1)];
        }

        private static Vector3 CluePosition(DungeonRoom room, int slot)
        {
            var collider = room.GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(room.transform.position, new Vector3(16f, 12f, 0f));
            Vector2[] offsets =
            {
                new Vector2(-0.48f, 0.42f),
                new Vector2(0.46f, 0.40f),
                new Vector2(-0.44f, -0.40f)
            };
            Vector2 offset = offsets[slot % offsets.Length];
            return new Vector3(bounds.center.x + bounds.extents.x * offset.x,
                bounds.center.y + bounds.extents.y * offset.y, room.transform.position.z);
        }

        private static Color Accent(LoreEvidenceStyle style)
        {
            switch (style)
            {
                case LoreEvidenceStyle.CorporateRecord: return new Color(0f, 1f, 0.53f, 1f);
                case LoreEvidenceStyle.ShiftRecording: return new Color(1f, 0.72f, 0.28f, 1f);
                default: return new Color(0.36f, 0.86f, 0.94f, 1f);
            }
        }

        private static Sprite EvidenceIcon(LoreEvidenceStyle style)
        {
            int index = (int)style;
            if (evidenceSprites[index] != null) return evidenceSprites[index];
            evidenceSprites[index] = BuildGlyph(style, false);
            return evidenceSprites[index];
        }

        private static Sprite CacheIcon()
        {
            if (cacheSprite != null) return cacheSprite;
            cacheSprite = BuildGlyph(LoreEvidenceStyle.FieldTrace, true);
            return cacheSprite;
        }

        private static Sprite BuildGlyph(LoreEvidenceStyle style, bool cache)
        {
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color baseColor = cache ? new Color(1f, 0.78f, 0.22f, 1f) : Color.white;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = x - size / 2;
                int dy = y - size / 2;
                int r2 = dx * dx + dy * dy;
                Color pixel = clear;
                if (r2 <= 100 && r2 >= 64) pixel = baseColor;
                if (cache && x >= 8 && x <= 15 && y >= 8 && y <= 15) pixel = baseColor;
                else if (!cache && style == LoreEvidenceStyle.CorporateRecord && x >= 8 && x <= 15 && y >= 7 && y <= 16 && (y == 7 || y == 11 || y == 15 || x == 8 || x == 15)) pixel = baseColor;
                else if (!cache && style == LoreEvidenceStyle.ShiftRecording && x >= 5 && x <= 18 && ((x % 4 == 1 && y >= 8 && y <= 15) || (x % 4 == 2 && y >= 10 && y <= 14))) pixel = baseColor;
                else if (!cache && style == LoreEvidenceStyle.FieldTrace && ((x >= 7 && x <= 9 && y >= 13 && y <= 16) || (x >= 14 && x <= 16 && y >= 7 && y <= 10))) pixel = baseColor;
                texture.SetPixel(x, y, pixel);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static void SpawnCache(DungeonRoom room, Vector3 near, int floor)
        {
            if (instance == null || room == null || LoreCaseFile.CacheClaimed(floor)) return;
            if (room.GetComponentInChildren<LoreCacheInteractable>() != null) return;
            Vector3 position = near + new Vector3(1.4f, -0.8f, 0f);
            var go = new GameObject("HiddenShiftCache_F" + floor);
            go.transform.position = position;
            go.AddComponent<LoreCacheInteractable>().Configure(floor, room, CacheIcon());
        }
    }
}
