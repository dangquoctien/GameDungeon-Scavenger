using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Bản đồ LV2 (Floor2_AncientMaze) được bake từ FloorTwoMapGenerator: mỗi phòng là một
    /// tấm sàn 18x14 rời nhau, các dải trống 4 unit giữa các phòng không có tường, nên nhân vật
    /// có thể lách ra khỏi hông hành lang rồi đi tiếp ra ngoài bản đồ vào vùng trống.
    /// Component này dựng collider vô hình men đúng theo rìa vùng sàn (hợp của sàn phòng,
    /// hành lang và phòng chuẩn bị) nên bản đồ được khoá kín mà không cần sửa/bake lại scene.
    /// </summary>
    public sealed class FloorTwoArenaBounds : MonoBehaviour
    {
        private const string FloorTwoSceneName = "Floor2_AncientMaze";
        private const string BoundsObjectName = "Floor2_ArenaBounds";
        private const int BoundsLayer = 0;
        private const float CellSize = 0.5f;
        private const float WallThickness = 0.5f;
        private const int MaxCells = 200000;

        private static readonly string[] FloorNamePrefixes =
        {
            "AncientFloor_", "AncientPassage_", "Floor2_StagingFloor", "Floor2_StagingPassage"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterHooks()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            BuildForActiveScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BuildForActiveScene();

        private static void BuildForActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != FloorTwoSceneName) return;
            if (GameObject.Find(BoundsObjectName) != null) return;

            var floors = new List<Rect>();
            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                if (renderer == null || !IsFloor(renderer.gameObject.name)) continue;
                Bounds bounds = renderer.bounds;
                if (bounds.size.x < 0.01f || bounds.size.y < 0.01f) continue;
                floors.Add(new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y));
            }

            if (floors.Count == 0)
            {
                Debug.LogWarning("[FloorTwoArenaBounds] Không tìm thấy sàn Floor 2 - chưa khoá được biên bản đồ.");
                return;
            }

            var root = new GameObject(BoundsObjectName);
            int colliders = BuildOutline(root.transform, floors);
            Debug.Log($"[FloorTwoArenaBounds] Đã khoá biên Floor 2: {floors.Count} vùng sàn, {colliders} collider biên.");
        }

        private static bool IsFloor(string objectName)
        {
            for (int i = 0; i < FloorNamePrefixes.Length; i++)
                if (objectName.StartsWith(FloorNamePrefixes[i], System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>
        /// Rasterize the union of every floor tile on a 0.5 unit grid, then emit a collider for each
        /// boundary run between a walkable cell and a non-walkable one. Collinear cells are merged so
        /// the whole map edge costs only a few dozen colliders.
        /// </summary>
        private static int BuildOutline(Transform parent, List<Rect> floors)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var floor in floors)
            {
                minX = Mathf.Min(minX, floor.xMin);
                minY = Mathf.Min(minY, floor.yMin);
                maxX = Mathf.Max(maxX, floor.xMax);
                maxY = Mathf.Max(maxY, floor.yMax);
            }

            int cellsX = Mathf.CeilToInt((maxX - minX) / CellSize);
            int cellsY = Mathf.CeilToInt((maxY - minY) / CellSize);
            if (cellsX <= 0 || cellsY <= 0 || (long)cellsX * cellsY > MaxCells) return 0;

            var solid = new bool[cellsX, cellsY];
            for (int x = 0; x < cellsX; x++)
            {
                float cx = minX + (x + 0.5f) * CellSize;
                for (int y = 0; y < cellsY; y++)
                {
                    float cy = minY + (y + 0.5f) * CellSize;
                    for (int i = 0; i < floors.Count; i++)
                    {
                        if (!floors[i].Contains(new Vector2(cx, cy))) continue;
                        solid[x, y] = true;
                        break;
                    }
                }
            }

            int created = 0;

            // Vertical edges: walk along every grid line, grouping contiguous cells that share the same side.
            for (int x = 0; x <= cellsX; x++)
            {
                float line = minX + x * CellSize;
                int runStart = 0, runDir = 0;
                for (int y = 0; y <= cellsY; y++)
                {
                    int dir = 0;
                    if (y < cellsY)
                    {
                        bool left = x > 0 && solid[x - 1, y];
                        bool right = x < cellsX && solid[x, y];
                        if (left != right) dir = left ? 1 : -1;
                    }
                    if (dir == runDir) continue;
                    if (runDir != 0)
                        created += AddWall(parent,
                            new Vector2(line + runDir * WallThickness * 0.5f, minY + (runStart + y) * CellSize * 0.5f),
                            new Vector2(WallThickness, (y - runStart) * CellSize));
                    runStart = y;
                    runDir = dir;
                }
            }

            // Horizontal edges.
            for (int y = 0; y <= cellsY; y++)
            {
                float line = minY + y * CellSize;
                int runStart = 0, runDir = 0;
                for (int x = 0; x <= cellsX; x++)
                {
                    int dir = 0;
                    if (x < cellsX)
                    {
                        bool below = y > 0 && solid[x, y - 1];
                        bool above = y < cellsY && solid[x, y];
                        if (below != above) dir = below ? 1 : -1;
                    }
                    if (dir == runDir) continue;
                    if (runDir != 0)
                        created += AddWall(parent,
                            new Vector2(minX + (runStart + x) * CellSize * 0.5f, line + runDir * WallThickness * 0.5f),
                            new Vector2((x - runStart) * CellSize, WallThickness));
                    runStart = x;
                    runDir = dir;
                }
            }

            return created;
        }

        private static int AddWall(Transform parent, Vector2 center, Vector2 size)
        {
            var go = new GameObject("Boundary");
            go.layer = BoundsLayer;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = size;
            return 1;
        }
    }
}
