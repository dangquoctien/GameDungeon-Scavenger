using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    public class GameOverUI : MonoBehaviour
    {
        public Text titleText;
        public Text messageText;
        public Text statsSummaryText;
        public Button restartButton;

        private void Awake()
        {
            gameObject.SetActive(false);
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());
            }
        }

        public void ShowGameOver(string msg, PlayerStats player)
        {
            gameObject.SetActive(true);
            if (titleText != null) titleText.text = "TERMINATED: CONTRACT REVOKED";
            if (titleText != null) titleText.color = Color.red;
            if (messageText != null) messageText.text = msg;

            if (statsSummaryText != null && player != null)
            {
                statsSummaryText.text = $"KPI Score: {player.kpiScore:F0}\nWaste Sanitized: {player.cleanedWasteCount}\nCrystals Salvaged: {player.crystals}\nCorporate Rating: {player.GetKpiGrade()}";
            }
        }

        public void ShowVictory(bool isTrueEnding, PlayerStats player)
        {
            gameObject.SetActive(true);
            if (titleText != null)
            {
                titleText.text = isTrueEnding ? "TRUE ENDING: CMS OVERTHROWN" : "NORMAL ENDING: DEBT PAID";
                titleText.color = isTrueEnding ? Color.cyan : Color.green;
            }

            if (messageText != null)
            {
                messageText.text = isTrueEnding
                    ? "Cleaner #404 plugged the Secret USB malware into the CMS mainframe.\nKAM's biological breeding secret was leaked to the entire livestream audience!\nYou are no longer just a cleaner — you are the whistleblower."
                    : "You sanitized the floor and met your tuition payment quota.\nKAM Corporation renews your internship for another 6 months...";
            }

            if (statsSummaryText != null && player != null)
            {
                statsSummaryText.text = $"Final KPI: {player.kpiScore:F0}\nTotal Waste Cleared: {player.cleanedWasteCount}\nCrystals Collected: {player.crystals}\nFinal Performance: {player.GetKpiGrade()}";
            }
        }
    }
}