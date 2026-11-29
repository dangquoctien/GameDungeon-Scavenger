using UnityEngine;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Cửa công nghệ của hành lang Floor 2.
    /// Toàn bộ hình khối (khung, hai cánh, dải sáng, đèn, sprite, màu, thứ tự vẽ) nằm sẵn trong
    /// prefab Assets/Resources/Dungeon/TechDoor.prefab. Script này chỉ trượt cánh vào khung và
    /// đổi màu đèn theo trạng thái mở/đóng - không sinh sprite hay hình khối lúc chạy.
    /// </summary>
    [DisallowMultipleComponent]
    public class TechDoor : MonoBehaviour
    {
        /// <summary>Đường dẫn Resources của prefab cửa.</summary>
        public const string ResourcePath = "Dungeon/TechDoor";

        // Kích thước và sorting order mà prefab được dựng sẵn (dùng để co giãn cho khớp khẩu độ cửa).
        public const int AuthoredOrder = 20;
        public const float AuthoredLength = 3.2f;
        public const float AuthoredThickness = 0.55f;

        public static readonly Color RecessColor = new Color(0.07f, 0.09f, 0.12f, 0.95f);

        [Header("Hình khối trong prefab")]
        public SpriteRenderer recess;
        public SpriteRenderer jambA;
        public SpriteRenderer jambB;
        public SpriteRenderer jambLightA;
        public SpriteRenderer jambLightB;
        public SpriteRenderer leafA;
        public SpriteRenderer leafB;
        public SpriteRenderer seamA;
        public SpriteRenderer seamB;
        public SpriteRenderer lamp;

        [Header("Hoạt ảnh")]
        [Tooltip("Tốc độ trượt của hai cánh (tiến trình mỗi giây).")]
        public float slideSpeed = 4.5f;

        [Tooltip("Phần cánh còn nhô ra khỏi khung khi cửa đã mở hết.")]
        public float retractedLength = 0.16f;

        [Tooltip("Màu đèn khi cửa mở.")]
        public Color openAccent = new Color(0.30f, 0.95f, 1f, 1f);

        [Tooltip("Màu đèn khi cửa đóng.")]
        public Color closedAccent = new Color(1f, 0.66f, 0.22f, 1f);

        private float leafLength = 1.6f;
        private float leafClosedHalf = 0.8f;
        private float halfLength = 1.6f;
        private float target = 1f;
        private float progress = 1f;
        private bool ready;
        private int appliedOrder = AuthoredOrder;

        private void Awake()
        {
            CaptureGeometry();
            ApplyProgress();
            ApplyAccent();
        }

        /// <summary>Đọc kích thước cánh/khung từ chính prefab để hoạt ảnh bám đúng hình đã dựng.</summary>
        private void CaptureGeometry()
        {
            if (leafA == null || leafB == null || jambA == null) return;

            leafLength = Mathf.Max(0.01f, Mathf.Abs(leafA.size.y));
            leafClosedHalf = Mathf.Abs(leafA.transform.localPosition.y);
            halfLength = Mathf.Max(leafClosedHalf, Mathf.Abs(jambA.transform.localPosition.y));
            ready = true;
        }

        /// <summary>Cửa nằm dưới root Floor2_* thì dùng kiểu cửa công nghệ.</summary>
        public static bool IsTechDoorZone(Transform door)
        {
            for (var t = door; t != null; t = t.parent)
                if (t.name.StartsWith("Floor2")) return true;
            return false;
        }

        public static Vector2 DoorSize(DoorController door)
        {
            if (door.doorCollider is BoxCollider2D box) return box.size;
            if (door.doorCollider != null) return door.doorCollider.bounds.size;
            return new Vector2(AuthoredThickness, AuthoredLength);
        }

        /// <summary>Tạo một cửa từ prefab dưới chân DoorController và khớp với khẩu độ của cửa.</summary>
        public static TechDoor Spawn(DoorController door)
        {
            TechDoor prefab = door.techDoorPrefab != null
                ? door.techDoorPrefab
                : Resources.Load<TechDoor>(ResourcePath);

            if (prefab == null) return null;

            TechDoor instance;
#if UNITY_EDITOR
            // Ngoài Play Mode tạo đúng prefab instance thật để cửa hiện trong Scene và trong Hierarchy.
            if (!Application.isPlaying)
            {
                var spawned = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab.gameObject, door.transform);
                instance = spawned != null ? spawned.GetComponent<TechDoor>() : null;
            }
            else
#endif
            {
                instance = Instantiate(prefab, door.transform, false);
            }

            if (instance == null) return null;

            instance.name = "TechDoor";
            instance.Fit(door);
            return instance;
        }

        /// <summary>Xoay/co cửa theo khẩu độ thật của DoorController và khớp sorting order với tường.</summary>
        public void Fit(DoorController door)
        {
            Vector2 size = DoorSize(door);
            bool horizontal = size.x > size.y;
            float along = horizontal ? size.x : size.y;
            float across = horizontal ? size.y : size.x;

            transform.localRotation = horizontal ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            transform.localScale = new Vector3(
                Mathf.Max(0.01f, across / AuthoredThickness),
                Mathf.Max(0.01f, along / AuthoredLength),
                1f);

            int order = door.doorSprite != null ? door.doorSprite.sortingOrder : AuthoredOrder;
            int layer = door.doorSprite != null ? door.doorSprite.sortingLayerID : 0;
            SetSorting(order, layer);

            // Ngoài Play Mode Awake không chạy, phải tự đọc kích thước cánh từ prefab trước khi đặt trạng thái.
            CaptureGeometry();
            SetOpen(door.isOpen, true);
        }

        /// <summary>Dịch toàn bộ sprite của cửa theo sorting order của tường chứa nó.</summary>
        public void SetSorting(int baseOrder, int sortingLayer)
        {
            int delta = baseOrder - appliedOrder;
            appliedOrder = baseOrder;
            var renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sortingOrder = renderers[i].sortingOrder + delta;
                renderers[i].sortingLayerID = sortingLayer;
            }
        }

        public void SetOpen(bool open, bool instant)
        {
            target = open ? 1f : 0f;
            if (instant || !Application.isPlaying)
            {
                progress = target;
                ApplyProgress();
            }
            ApplyAccent();
        }

        private void Update()
        {
            if (!ready) return;

            if (!Mathf.Approximately(progress, target))
            {
                progress = Mathf.MoveTowards(progress, target, Time.deltaTime * Mathf.Max(0.01f, slideSpeed));
                ApplyProgress();
            }
            ApplyAccent();
        }

        private void ApplyProgress()
        {
            if (!ready) return;

            float length = Mathf.Lerp(leafLength, Mathf.Clamp(retractedLength, 0.01f, leafLength), progress);
            float center = halfLength - length * 0.5f;
            float seam = halfLength - length;

            PlaceLeaf(leafA, -center, length);
            PlaceLeaf(leafB, center, length);
            PlaceSeam(seamA, -seam);
            PlaceSeam(seamB, seam);
        }

        private void ApplyAccent()
        {
            Color accent = Color.Lerp(closedAccent, openAccent, progress);
            if (progress > 0.99f)
            {
                float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 4f);
                accent = new Color(accent.r * pulse, accent.g * pulse, accent.b * pulse, 1f);
            }

            Tint(jambLightA, accent);
            Tint(jambLightB, accent);
            Tint(seamA, accent);
            Tint(seamB, accent);
            Tint(lamp, accent);
        }

        private static void Tint(SpriteRenderer renderer, Color color)
        {
            if (renderer != null) renderer.color = color;
        }

        private static void PlaceLeaf(SpriteRenderer renderer, float along, float length)
        {
            if (renderer == null) return;
            Vector3 pos = renderer.transform.localPosition;
            pos.y = along;
            renderer.transform.localPosition = pos;
            renderer.size = new Vector2(renderer.size.x, length);
        }

        private static void PlaceSeam(SpriteRenderer renderer, float along)
        {
            if (renderer == null) return;
            Vector3 pos = renderer.transform.localPosition;
            pos.y = along;
            renderer.transform.localPosition = pos;
        }
    }
}
