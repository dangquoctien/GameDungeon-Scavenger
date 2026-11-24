using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.UI;

namespace DungeonCleaner.Systems
{
    public enum GameState
    {
        Playing,
        Paused,
        UpgradeSelection,
        GameOver,
        Victory
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Playing;

        [Header("References")]
        public PlayerStats player;
        public HUDController hud;
        public GameOverUI gameOverUI;
        public PauseUI pauseUI;
        public UpgradeSelectUI upgradeUI;

        [Header("Floor Progress")]
        public int currentFloor = 1;
        public int currentRoomIndex = 0;
        public int totalRoomsInFloor = 5;

        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerStats>();
            }
            SetState(GameState.Playing);
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            switch (newState)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
                case GameState.Paused:
                case GameState.UpgradeSelection:
                case GameState.GameOver:
                case GameState.Victory:
                    Time.timeScale = 0f;
                    break;
            }
            OnGameStateChanged?.Invoke(newState);
        }

        public void TriggerGameOver(string message)
        {
            SetState(GameState.GameOver);
            if (gameOverUI != null)
            {
                gameOverUI.ShowGameOver(message, player);
            }
        }

        public void TriggerVictory(bool isTrueEnding)
        {
            SetState(GameState.Victory);
            if (gameOverUI != null)
            {
                gameOverUI.ShowVictory(isTrueEnding, player);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
                if (pauseUI != null) pauseUI.Show();
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                if (pauseUI != null) pauseUI.Hide();
            }
        }
    }
}
