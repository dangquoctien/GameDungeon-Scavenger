using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    public class GameOverUI : MonoBehaviour
    {
        public Text titleText, messageText, statsSummaryText;
        public Button restartButton, lobbyButton, quitButton;

        void Awake()
        {
            ConfigureRestartButton(false);
            lobbyButton?.onClick.AddListener(() => GameManager.Instance?.ReturnToLobby());
            quitButton?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
        }

        public void ShowGameOver(string msg, PlayerStats player)
        {
            ConfigureRestartButton(false);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (titleText != null)
            {
                titleText.text = "TERMINATED: HỢP ĐỒNG BỊ HỦY BỎ";
                titleText.color = new Color(1f, 0.3f, 0.25f);
            }
            if (messageText != null)
            {
                messageText.text = "Cleaner #404 đã ngã xuống trong ca làm việc ngầm.\nThiệt hại thiết bị đã bị khấu trừ vào bảo hiểm lao động của Tập đoàn KAM!\nChuẩn bị lại công cụ tại Sảnh và bắt đầu ca mới.";
            }
            Summary(player, false);
        }

        public void ShowVictory(bool isTrueEnding, PlayerStats player)
        {
            ConfigureRestartButton(true);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (titleText != null)
            {
                titleText.text = isTrueEnding ? "CMS CORE ĐÃ SẬP — TỰ DO!" : "HOÀN THÀNH CA LÀM";
                titleText.color = new Color(0.3f, 1f, 0.7f);
            }
            if (messageText != null)
            {
                messageText.text = RunSession.CurrentFloor == 1
                    ? (isTrueEnding
                        ? "Cleaner #404 đã chiếm được USB bí mật, phát tán dữ liệu vạch trần tội ác của Tập đoàn KAM ra toàn mạng!\nHợp đồng bóc lột đã được giải phóng thành công. Tầng 2 đã mở."
                        : "Bạn đã hoàn thành Tầng 1. Tầng 2 đã mở.")
                    : "Bạn đã đánh bại Ancient Rift Warden và hoàn thành Tầng 2!";
            }
            Summary(player, true);
        }

        void ConfigureRestartButton(bool victory)
        {
            if (restartButton == null) return;
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(() =>
            {
                if (victory && RunSession.CurrentFloor == 1) RunSession.AdvanceFloor();
                else if (victory) RunSession.StartRun();
                else GameManager.Instance?.RestartGame();
            });
            var label = restartButton.GetComponentInChildren<Text>(true);
            if (label != null) label.text = victory
                ? (RunSession.CurrentFloor == 1 ? "SANG TẦNG 2" : "CHƠI LẠI TẦNG 2")
                : "CHƠI LẠI";
        }

        void Summary(PlayerStats p, bool victory)
        {
            if (statsSummaryText == null) return;
            int room = GameManager.Instance != null ? GameManager.Instance.currentRoomIndex + 1 : 1;
            if (p == null)
            {
                statsSummaryText.text = "";
                return;
            }
            statsSummaryText.text =
                $"Phòng {room} / 9       Rác dọn: {p.cleanedWasteCount} bãi       KPI: {p.kpiScore:0}       Xu: {p.coins}" +
                (victory ? "       [USB BÍ MẬT: ĐÃ THU THẬP]" : "") +
                $"\nTầng: {RunSession.CurrentFloor}   •   Ca này mang về: {RunSession.LastRunChips} Tech Chip   •   Tổng: {RunSession.BankedChips}   •   Kỷ lục: Phòng {RunSession.BestRoom}/9   KPI {RunSession.BestKpi:0}" +
                "\nBấm 'Chơi lại' để nhận ca mới với cùng nhân vật & vũ khí; hoặc 'Về sảnh' để đổi trang bị.";
        }
    }
}
