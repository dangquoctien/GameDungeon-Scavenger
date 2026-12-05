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
                titleText.text = "TERMINATED: CONTRACT VOIDED";
                titleText.color = new Color(1f, 0.3f, 0.25f);
            }
            if (messageText != null)
            {
                messageText.text = "Cleaner #404 fell during the underground shift.\nEquipment damages were deducted from KAM Corp worker insurance!\nRestock your gear at the Lobby and start a new shift.";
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
                titleText.text = isTrueEnding ? "CMS CORE SHUTDOWN — FREEDOM!" : "SHIFT COMPLETED";
                titleText.color = new Color(0.3f, 1f, 0.7f);
            }
            if (messageText != null)
            {
                messageText.text = RunSession.CurrentFloor == 1
                    ? (isTrueEnding
                        ? "Cleaner #404 seized the secret USB, leaking KAM Corp's crimes across the entire network!\nYour exploitative contract has been voided. Floor 2 is now unlocked."
                        : "You cleared Floor 1. Floor 2 is now unlocked.")
                    : "You defeated the Ancient Rift Warden and cleared Floor 2!";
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
                ? (RunSession.CurrentFloor == 1 ? "GO TO FLOOR 2" : "REPLAY FLOOR 2")
                : "RETRY";
        }

        void Summary(PlayerStats p, bool victory)
        {
            if (statsSummaryText == null) return;
            int total = GameManager.Instance != null ? Mathf.Max(1, GameManager.Instance.totalRoomsInFloor) : 9;
            int room = GameManager.Instance != null ? Mathf.Clamp(GameManager.Instance.currentRoomIndex + 1, 1, total) : 1;
            if (p == null)
            {
                statsSummaryText.text = "";
                return;
            }
            statsSummaryText.text =
                $"Room {room} / {total}       Cleaned: {p.cleanedWasteCount}       KPI: {p.kpiScore:0}       Coins: {p.coins}" +
                (victory ? "       [SECRET USB: COLLECTED]" : "") +
                $"\nFloor: {RunSession.CurrentFloor}   •   Earned: {RunSession.LastRunChips} Tech Chips   •   Banked: {RunSession.BankedChips}   •   Best: Room {Mathf.Min(RunSession.BestRoom, total)}/{total}   KPI {RunSession.BestKpi:0}" +
                "\nClick 'Retry' for a new shift with the same loadout, or 'Lobby' to change gear.";
        }
    }
}
