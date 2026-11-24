using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;
using DungeonCleaner.UI;

namespace Unity.AI.Assistant.PlayModeTest
{
    [InitializeOnLoad]
    internal static class PlayModeTestRunner
    {
        private const string StateKey = "PlayModeTest.State";
        private const string ResultKey = "PlayModeTest.Result";
        private const string ScriptPathKey = "PlayModeTest.ScriptPath";
        private const string SentinelLog = "PLAY_MODE_TEST_COMPLETE";

        private static readonly int WaitFrames = SessionState.GetInt("PlayModeTest.WaitFrames", 5);
        private static readonly float TestTimeout = SessionState.GetFloat("PlayModeTest.TestTimeout", 12.0f);

        private static List<string> _capturedLogs = new List<string>();
        private const int MaxCapturedLogs = 50;

        static PlayModeTestRunner()
        {
            string state = SessionState.GetString(StateKey, "Idle");

            switch (state)
            {
                case "Idle":
                    break;

                case "WaitingForCompile":
                    Debug.Log("[PlayModeTest] Bootstrap compiled. Scheduling Play Mode entry.");
                    EditorApplication.delayCall += () =>
                    {
                        SessionState.SetString(StateKey, "EnteringPlayMode");
                        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                        EditorApplication.isPlaying = true;
                    };
                    break;

                case "EnteringPlayMode":
                    EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                        SessionState.SetString(StateKey, "InPlayMode");
                        EditorApplication.update += WaitFramesThenRun;
                    }
                    break;

                case "InPlayMode":
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.update += WaitFramesThenRun;
                    }
                    break;

                case "Done":
                    Debug.Log(SentinelLog);
                    if (string.IsNullOrEmpty(SessionState.GetString("PlayModeTest.ScreenshotPath", "")))
                    {
                        EditorApplication.delayCall += SelfDestruct;
                    }
                    break;
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                SessionState.SetString(StateKey, "InPlayMode");
                EditorApplication.update += WaitFramesThenRun;
            }
        }

        private static int _frameCount = 0;
        private static bool _setupDone = false;
        private static bool _testDone = false;
        private static double _testStartTime = 0;

        private static void WaitFramesThenRun()
        {
            _frameCount++;
            if (_frameCount < WaitFrames) return;

            if (_testDone) return;

            if (!_setupDone)
            {
                _setupDone = true;
                Application.logMessageReceived += OnLogMessage;
                _testStartTime = EditorApplication.timeSinceStartup;
                try
                {
                    Setup();
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[PlayModeTest] Setup threw exception: " + e);
                    FinishTest(true, e.Message);
                    return;
                }
                return;
            }

            float elapsed = (float)(EditorApplication.timeSinceStartup - _testStartTime);
            bool timedOut = elapsed >= TestTimeout;

            try
            {
                bool complete = Tick(elapsed);
                if (complete || timedOut)
                {
                    if (timedOut && !complete)
                    {
                        Debug.LogWarning("[PlayModeTest] Test timed out after " + elapsed + "s");
                    }
                    FinishTest(timedOut && !complete, timedOut ? "Test timed out after " + TestTimeout + "s" : null);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[PlayModeTest] Tick threw exception: " + e);
                FinishTest(true, e.Message);
            }
        }

        private static void FinishTest(bool isError, string errorMessage)
        {
            _testDone = true;
            EditorApplication.update -= WaitFramesThenRun;
            Application.logMessageReceived -= OnLogMessage;

            string resultJson;
            try
            {
                resultJson = GetResult();
            }
            catch (System.Exception e)
            {
                resultJson = JsonUtility.ToJson(new TestResult
                {
                    success = false,
                    error = "GetResult() threw: " + e.Message,
                    logs = _capturedLogs.ToArray()
                });
            }

            if (isError && errorMessage != null)
            {
                resultJson = JsonUtility.ToJson(new TestResult
                {
                    success = false,
                    error = errorMessage,
                    logs = _capturedLogs.ToArray()
                });
            }

            SessionState.SetString(ResultKey, resultJson);
            SessionState.SetString(StateKey, "Done");
            EditorApplication.isPlaying = false;
        }

        private static void OnLogMessage(string message, string stackTrace, LogType type)
        {
            if (_capturedLogs.Count >= MaxCapturedLogs) return;
            if (type == LogType.Error || type == LogType.Exception ||
                message.Contains("[Test]") || message.Contains("TEST_RESULT"))
            {
                _capturedLogs.Add("[" + type + "] " + message);
            }
        }

        private static void SelfDestruct()
        {
            string scriptPath = SessionState.GetString(ScriptPathKey, "");
            if (!string.IsNullOrEmpty(scriptPath) && AssetDatabase.AssetPathExists(scriptPath))
            {
                AssetDatabase.DeleteAsset(scriptPath);
            }
            SessionState.EraseString(StateKey);
            SessionState.EraseString(ScriptPathKey);
        }

        [System.Serializable]
        private class TestResult
        {
            public bool success;
            public string error;
            public string[] logs;
            public bool hudFound;
            public bool healthUpdated;
            public bool coinsUpdated;
            public bool weaponCardUpdated;
            public bool upgradePopupWorked;
            public bool pausePopupWorked;
            public bool gameOverPopupWorked;
        }

        private static HUDController _hud;
        private static PlayerStats _player;
        private static SoulKnightWeapon _weapon;
        private static UpgradeSelectUI _upgradeUI;
        private static PauseUI _pauseUI;
        private static GameOverUI _gameOverUI;

        private static bool _step1Done = false;
        private static bool _step2Done = false;
        private static bool _step3Done = false;

        private static bool _healthOk = false;
        private static bool _coinsOk = false;
        private static bool _weaponOk = false;
        private static bool _upgradeOk = false;
        private static bool _pauseOk = false;
        private static bool _gameOverOk = false;

        private static void Setup()
        {
            _hud = Object.FindAnyObjectByType<HUDController>();
            _player = Object.FindAnyObjectByType<PlayerStats>();
            _weapon = Object.FindAnyObjectByType<SoulKnightWeapon>();
            _upgradeUI = Object.FindAnyObjectByType<UpgradeSelectUI>();
            _pauseUI = Object.FindAnyObjectByType<PauseUI>();
            _gameOverUI = Object.FindAnyObjectByType<GameOverUI>();

            Debug.Log("[Test] Setup UI components - HUD: " + (_hud != null) + 
                ", Player: " + (_player != null) + 
                ", Weapon: " + (_weapon != null) + 
                ", UpgradeUI: " + (_upgradeUI != null) + 
                ", PauseUI: " + (_pauseUI != null) + 
                ", GameOverUI: " + (_gameOverUI != null));
        }

        private static bool Tick(float elapsed)
        {
            // Step 1 at 0.2s: Test HUD updates with PlayerStats and Weapon
            if (elapsed >= 0.2f && !_step1Done)
            {
                _step1Done = true;
                if (_player != null && _hud != null)
                {
                    _player.TakeDamageInternal(2f);
                    _player.AddCoins(5);

                    _healthOk = (_hud.healthText != null && _hud.healthText.text.Contains("4"));
                    _coinsOk = (_hud.coinCountText != null && _hud.coinCountText.text.Contains("5"));

                    Debug.Log("[Test] Step 1 HUD check - HP Text: " + (_hud.healthText != null ? _hud.healthText.text : "null") + 
                        ", Coin Text: " + (_hud.coinCountText != null ? _hud.coinCountText.text : "null"));
                }

                if (_weapon != null && _hud != null)
                {
                    _weapon.SwitchWeapon();
                    _weaponOk = (_hud.weaponNameText != null && !string.IsNullOrEmpty(_hud.weaponNameText.text)) &&
                                (_hud.weaponIcon != null && _hud.weaponIcon.sprite != null);
                    Debug.Log("[Test] Step 1 Weapon check - Weapon Name: " + (_hud.weaponNameText != null ? _hud.weaponNameText.text : "null") +
                        ", Weapon Icon: " + (_hud.weaponIcon != null && _hud.weaponIcon.sprite != null ? _hud.weaponIcon.sprite.name : "null"));
                }
            }

            // Step 2 at 0.6s: Test Upgrade Popup and Pause Popup
            if (elapsed >= 0.6f && !_step2Done)
            {
                _step2Done = true;
                if (_upgradeUI != null)
                {
                    _upgradeUI.ShowUpgradeSelection();
                    bool active = _upgradeUI.gameObject.activeSelf;
                    _upgradeUI.ChooseOption(0);
                    _upgradeOk = active && !_upgradeUI.gameObject.activeSelf;
                    Debug.Log("[Test] Step 2 UpgradeUI check - Show and Choose: " + _upgradeOk);
                }

                if (_pauseUI != null)
                {
                    GameManager.Instance?.TogglePause();
                    bool wasPaused = _pauseUI.gameObject.activeSelf;
                    GameManager.Instance?.TogglePause();
                    bool resumed = !_pauseUI.gameObject.activeSelf;
                    _pauseOk = wasPaused && resumed;
                    Debug.Log("[Test] Step 2 PauseUI check - Toggle pause/resume: " + _pauseOk);
                }
            }

            // Step 3 at 1.0s: Test GameOver Popup
            if (elapsed >= 1.0f && !_step3Done)
            {
                _step3Done = true;
                if (_gameOverUI != null && _player != null)
                {
                    _gameOverUI.ShowGameOver("Test Over", _player);
                    _gameOverOk = _gameOverUI.gameObject.activeSelf &&
                                  (_gameOverUI.titleText != null && _gameOverUI.titleText.text.Contains("TERMINATED")) &&
                                  (_gameOverUI.statsSummaryText != null && _gameOverUI.statsSummaryText.text.Contains("Crystals"));
                    _gameOverUI.gameObject.SetActive(false);
                    Debug.Log("[Test] Step 3 GameOverUI check: " + _gameOverOk);
                }
                return true;
            }

            return false;
        }

        private static void TakeDamageInternal(this PlayerStats stats, float dmg)
        {
            stats.currentHealth = Mathf.Max(0f, stats.currentHealth - dmg);
            var hud = Object.FindAnyObjectByType<HUDController>();
            if (hud != null) hud.UpdateHealth(stats.currentHealth, stats.maxHealth);
        }

        private static string GetResult()
        {
            bool pass = (_hud != null) && _healthOk && _coinsOk && _weaponOk && _upgradeOk && _pauseOk && _gameOverOk;

            var result = new TestResult
            {
                success = pass,
                error = pass ? null : "UI integration test failed",
                logs = _capturedLogs.ToArray(),
                hudFound = (_hud != null),
                healthUpdated = _healthOk,
                coinsUpdated = _coinsOk,
                weaponCardUpdated = _weaponOk,
                upgradePopupWorked = _upgradeOk,
                pausePopupWorked = _pauseOk,
                gameOverPopupWorked = _gameOverOk
            };

            return JsonUtility.ToJson(result);
        }
    }
}
