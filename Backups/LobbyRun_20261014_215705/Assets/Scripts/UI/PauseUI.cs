using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class PauseUI : MonoBehaviour
    {
        public Button resumeButton;
        public Button restartButton;

        private void Awake()
        {
            gameObject.SetActive(false);
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());
            if (restartButton != null) restartButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);
    }
}