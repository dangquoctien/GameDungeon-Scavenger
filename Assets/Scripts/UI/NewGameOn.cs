using System;
using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// Nút "Bắt đầu ca mới" ở Văn Phòng (Lobby).
    /// Khác nút cổng thường ở chỗ luôn vào lại Tầng 1, và phát sự kiện RunStarting
    /// để các hệ thống trong ca (thanh tiếng ồn, sức bền, danh sách KOL đã thuê)
    /// tự đặt lại trước khi scene hầm ngục được nạp.
    /// </summary>
    [DisallowMultipleComponent]
    public class NewGameOn : MonoBehaviour
    {
        /// <summary>Phát ngay trước RunSession.StartRun(). Đăng ký ở OnEnable, huỷ ở OnDisable.</summary>
        public static event Action RunStarting;

        [Tooltip("Nút bấm. Để trống thì lấy Button trên chính GameObject này.")]
        public Button button;

        [Tooltip("Bật: luôn vào Tầng 1. Tắt: vào tầng đang chọn ở sảnh.")]
        public bool alwaysStartAtFloorOne = true;

        [Tooltip("Chặn bấm khi chưa chọn vũ khí, giống điều kiện của LobbyController.StartRun.")]
        public bool requireWeapon = true;

        [Tooltip("Bật khi onClick của Button đã nối sẵn vào StartNewGame trong Inspector, tránh gọi hai lần.")]
        public bool wiredInInspector;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null && !wiredInInspector) button.onClick.AddListener(StartNewGame);
        }

        void OnEnable()
        {
            if (button != null) button.interactable = CanStart();
        }

        void OnDestroy()
        {
            if (button != null && !wiredInInspector) button.onClick.RemoveListener(StartNewGame);
        }

        /// <summary>Điều kiện vào ca: phải có vũ khí, nếu bật requireWeapon.</summary>
        public bool CanStart()
        {
            return !requireWeapon || RunSession.Weapon != null;
        }

        public void StartNewGame()
        {
            if (!CanStart()) return;

            if (alwaysStartAtFloorOne) RunSession.SelectFloor(1);

            RunStarting?.Invoke();
            RunSession.StartRun();
        }
    }
}
