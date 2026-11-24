using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Darkens the dungeon outside the player's vision radius, blocks vision through walls/obstacles with dynamic shadows,
    /// hides enemies obscured by obstacles, and tightens camera zoom for close-quarters atmosphere.
    /// </summary>
    public sealed class PlayerVision : MonoBehaviour
    {
        [Header("Vision Settings")]
        [SerializeField, Min(1f)] private float visionRadius = 2.85f;
        [SerializeField, Range(0f, 1f)] private float darkness = 0.90f;
        [SerializeField, Min(0.001f)] private float softEdge = 0.18f;
        [SerializeField] private float wallSurfaceOffset = 0.12f;

        [Header("Camera Zoom")]
        [SerializeField] private float targetCameraSize = 4.2f;

        /// <summary>Light radius of the active vision mask, used by enemies to decide whether they can notice the player.</summary>
        public static float CurrentVisionRadius { get; private set; } = 2.85f;

        private const int RAY_COUNT = 360;
        private Camera viewCamera;
        private Transform player;
        private Material overlayMaterial;
        private Image overlayImage;
        private Canvas overlayCanvas;
        private Texture2D distanceTexture;
        private Color32[] distancePixels;
        private static readonly RaycastHit2D[] raycastHits = new RaycastHit2D[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToGameCamera();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Lobby") AttachToGameCamera();
        }

        private static void AttachToGameCamera()
        {
            if (SceneManager.GetActiveScene().name == "Lobby") return;
            var camera = Camera.main;
            if (camera != null && camera.GetComponent<PlayerVision>() == null)
                camera.gameObject.AddComponent<PlayerVision>();
        }

        private void LateUpdate()
        {
            CurrentVisionRadius = visionRadius;

            if (overlayImage == null && !CreateOverlay()) return;
            if (viewCamera == null) viewCamera = Camera.main;
            if (player == null && PlayerStats.Instance != null) player = PlayerStats.Instance.transform;
            if (viewCamera == null || player == null) return;

            // Zoom camera close to the vision circle so it doesn't give a full overview of the whole map
            if (viewCamera.orthographic && Mathf.Abs(viewCamera.orthographicSize - targetCameraSize) > 0.01f)
            {
                viewCamera.orthographicSize = Mathf.Lerp(viewCamera.orthographicSize, targetCameraSize, Time.deltaTime * 6f);
            }

            Vector2 playerPos = player.position;
            Transform playerRoot = player.root;

            // Raycast 360 degrees to detect walls, doors, barrels, and map obstacles that block vision
            UpdateObstacleShadows(playerPos, playerRoot);

            Vector3 center = viewCamera.WorldToViewportPoint(playerPos);
            Vector3 edge = viewCamera.WorldToViewportPoint(playerPos + Vector2.up * visionRadius);
            float radius = Mathf.Abs(edge.y - center.y);

            overlayMaterial.SetVector("_Center", new Vector4(center.x, center.y, 0f, 0f));
            overlayMaterial.SetFloat("_Radius", radius);
            overlayMaterial.SetFloat("_Softness", softEdge / Mathf.Max(1f, viewCamera.orthographicSize * 2f));
            overlayMaterial.SetFloat("_Opacity", darkness);
            overlayMaterial.SetFloat("_Aspect", (float)viewCamera.pixelWidth / Mathf.Max(1, viewCamera.pixelHeight));

            // Enemy visibility check: only visible if within vision radius AND having unobstructed line-of-sight
            UpdateEnemyVisibility(playerPos, playerRoot);
        }

        private void UpdateObstacleShadows(Vector2 playerPos, Transform playerRoot)
        {
            if (distanceTexture == null)
            {
                distanceTexture = new Texture2D(RAY_COUNT, 1, TextureFormat.RGBA32, false);
                distanceTexture.wrapMode = TextureWrapMode.Repeat;
                distanceTexture.filterMode = FilterMode.Bilinear;
                distancePixels = new Color32[RAY_COUNT];
            }

            for (int i = 0; i < RAY_COUNT; i++)
            {
                float u = (float)i / RAY_COUNT;
                float angle = u * (2f * Mathf.PI) - Mathf.PI;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                int count = Physics2D.RaycastNonAlloc(playerPos, dir, raycastHits, visionRadius);
                float hitDist = visionRadius;

                for (int h = 0; h < count; h++)
                {
                    var col = raycastHits[h].collider;
                    if (col == null || col.isTrigger) continue;
                    if (col.CompareTag("Player") || (playerRoot != null && col.transform.root == playerRoot)) continue;
                    if (col.CompareTag("Enemy") || col.GetComponentInParent<EnemyBase>() != null) continue;

                    float d = raycastHits[h].distance;
                    if (d < hitDist)
                    {
                        hitDist = d;
                    }
                }

                // Allow slight penetration so the front face of the wall/obstacle is lit, but everything behind is blocked
                float allowedDist = Mathf.Min(hitDist + wallSurfaceOffset, visionRadius);
                byte val = (byte)Mathf.Clamp(Mathf.RoundToInt((allowedDist / visionRadius) * 255f), 0, 255);
                distancePixels[i] = new Color32(val, val, val, 255);
            }

            distanceTexture.SetPixels32(distancePixels);
            distanceTexture.Apply(false);
            overlayMaterial.SetTexture("_DistanceTex", distanceTexture);
        }

        private void UpdateEnemyVisibility(Vector2 playerPos, Transform playerRoot)
        {
            float radiusSquared = visionRadius * visionRadius;

            foreach (var enemy in EnemyBase.ActiveEnemies)
            {
                if (enemy == null) continue;
                Vector2 toEnemy = (Vector2)(enemy.transform.position - (Vector3)playerPos);
                float distSq = toEnemy.sqrMagnitude;

                bool visible = false;
                if (!enemy.IsDead && distSq <= radiusSquared)
                {
                    float dist = Mathf.Sqrt(distSq);
                    // Line of sight raycast: if an obstacle blocks the view, enemy remains hidden in the dark
                    int count = Physics2D.RaycastNonAlloc(playerPos, toEnemy / dist, raycastHits, dist);
                    bool blocked = false;
                    for (int h = 0; h < count; h++)
                    {
                        var col = raycastHits[h].collider;
                        if (col == null || col.isTrigger) continue;
                        if (col.CompareTag("Player") || (playerRoot != null && col.transform.root == playerRoot)) continue;
                        if (col.CompareTag("Enemy") || col.transform.root == enemy.transform.root) continue;

                        if (raycastHits[h].distance < dist - 0.2f)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    visible = !blocked;
                }
                enemy.SetVisionVisible(visible);
            }
        }

        private bool CreateOverlay()
        {
            Shader shader = Resources.Load<Shader>("PlayerVisionOverlay");
            if (shader == null) shader = Shader.Find("UI/PlayerVisionOverlay");
            if (shader == null) return false;

            if (viewCamera == null) viewCamera = Camera.main;

            var canvasObject = new GameObject("PlayerVisionCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.layer = 5;
            canvasObject.hideFlags = HideFlags.DontSave;
            overlayCanvas = canvasObject.GetComponent<Canvas>();

            if (viewCamera != null)
            {
                overlayCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                overlayCanvas.worldCamera = viewCamera;
                overlayCanvas.planeDistance = 1f;
            }
            else
            {
                overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 100;

            var imageObject = new GameObject("DarknessMask", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(canvasObject.transform, false);
            imageObject.layer = 5;
            var rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            overlayImage = imageObject.GetComponent<Image>();
            overlayImage.raycastTarget = false;
            overlayMaterial = new Material(shader);
            overlayImage.material = overlayMaterial;
            return true;
        }

        private void OnDisable()
        {
            foreach (var enemy in EnemyBase.ActiveEnemies)
                if (enemy != null) enemy.SetVisionVisible(true);

            if (overlayCanvas != null) Destroy(overlayCanvas.gameObject);
            if (overlayMaterial != null) Destroy(overlayMaterial);
            if (distanceTexture != null) Destroy(distanceTexture);
        }
    }
}