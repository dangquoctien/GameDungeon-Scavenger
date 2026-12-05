using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Cửa của phòng/hành lang.
    /// Floor 2 dùng cửa công nghệ lấy từ prefab Assets/Resources/Dungeon/TechDoor.prefab:
    /// cửa được dựng ngay trong Scene Editor ([ExecuteAlways]) và trong Play Mode,
    /// nên mở scene Floor2 là thấy cửa luôn, không cần bấm Play.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Collider2D))]
    public class DoorController : MonoBehaviour
    {
        public bool isOpen = true;
        public SpriteRenderer doorSprite;
        public Collider2D doorCollider;
        public Color openColor = new Color(.1f, 1, .6f, .15f), closedColor = new Color(1, .15f, .1f, .9f);

        // Cửa công nghệ (prefab khung + hai cánh trượt) thay cho việc tô xanh/đỏ lên sprite tường.
        public bool techDoor;

        // Prefab cửa; để trống thì lấy Assets/Resources/Dungeon/TechDoor.prefab.
        public TechDoor techDoorPrefab;

        // Instance đang hiện trong scene (được lưu cùng scene khi bạn Ctrl+S).
        public TechDoor techDoorInstance;

        private static bool warnedMissingPrefab;

        private void Awake()
        {
            ApplyState();
        }

        private void OnEnable()
        {
            ApplyState();
        }

        private void OnValidate()
        {
            ApplyState();
        }

        private void ApplyState()
        {
            if (doorSprite == null) doorSprite = GetComponent<SpriteRenderer>();
            if (doorCollider == null) doorCollider = GetComponent<Collider2D>();
            if (doorCollider != null)
            {
                doorCollider.isTrigger = false;
                doorCollider.enabled = !isOpen;
            }

            if (!UseTechDoor || !CanBuildVisual())
            {
                ClearInstance();
                if (doorSprite == null) return;
                doorSprite.enabled = true;
                doorSprite.color = isOpen ? openColor : closedColor;
                return;
            }

            if (techDoorInstance == null) techDoorInstance = TechDoor.Spawn(this);

            if (techDoorInstance != null)
            {
                // Đã có hình cửa từ prefab thì tắt tấm sprite cũ để không bị chồng hai lớp.
                if (doorSprite != null) doorSprite.enabled = false;
                techDoorInstance.SetOpen(isOpen, false);
                return;
            }

            // Thiếu prefab thì giữ tấm cửa tối để không bị "mất cửa".
            if (doorSprite != null)
            {
                doorSprite.enabled = true;
                doorSprite.color = TechDoor.RecessColor;
            }

            if (!warnedMissingPrefab)
            {
                warnedMissingPrefab = true;
                Debug.LogWarning("[TechDoor] Chưa có prefab cửa. Chạy Tools > Dungeon > Tech Door > Build Tech Door Prefab.");
            }
        }

        /// <summary>Dựng lại hình cửa (dùng sau khi bake lại prefab).</summary>
        public void RebuildDoorVisual()
        {
            ClearInstance();
            ApplyState();
        }

        private void ClearInstance()
        {
            if (techDoorInstance == null) return;

            GameObject go = techDoorInstance.gameObject;
            techDoorInstance = null;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        /// <summary>Ngoài Play Mode chỉ dựng cửa cho object nằm trong scene đang mở, không đụng prefab asset.</summary>
        private bool CanBuildVisual()
        {
#if UNITY_EDITOR
            if (Application.isPlaying) return true;
            if (UnityEditor.EditorApplication.isCompiling) return false;
            if (UnityEditor.EditorApplication.isUpdating) return false;
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (!gameObject.scene.IsValid()) return false;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject)) return false;
            return UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) == null;
#else
            return true;
#endif
        }

        public bool UseTechDoor
        {
            get { return techDoor || TechDoor.IsTechDoorZone(transform); }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (RunSession.CurrentFloor != 2 || collision == null) return;
            if (collision.collider.GetComponentInParent<DungeonCleaner.Player.PlayerController>() == null) return;
            if (!FloorTwoMapGenerator.IsBossGateLocked(this)) return;

            DungeonCleaner.Combat.FloatingText.Create(
                transform.position + Vector3.up * 1.2f,
                $"BOSS SEALED • {FloorTwoMapGenerator.ClearedCombatRooms}/8 ROOMS CLEARED",
                new Color(1f, 0.35f, 0.25f), 1.2f);
        }

        public void SetDoorState(bool open)
        {
            bool changed = isOpen != open;
            isOpen = open;
            ApplyState();
            if (changed && Application.isPlaying)
                SoundManager.Instance?.PlaySound(open ? SoundType.DoorOpen : SoundType.DoorClose);
        }
    }
}
