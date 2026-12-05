using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.UI;
using DungeonCleaner.Dungeon;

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
        public int totalRoomsInFloor = 9;

        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Preserve other scene components that may share this GameObject.
                Destroy(this);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerStats>();
            }
            currentFloor = RunSession.CurrentFloor;
            var mainDef = player != null ? player.GetComponent<CharacterLoadout>()?.character : null;
            RunSession.ApplyCharacterUpgrades(player, mainDef != null ? mainDef : RunSession.Character);

            var sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool isFloor2BakedScene = sceneName == "Floor2_AncientMaze";
            bool isFloor3Scene = sceneName == "DarkCathedral_Catacombs";

            // Tầng 3 - Lõi Lò Phản Ứng: dựng tuyến phòng và nhánh loot bằng code, không cần bake.
            // currentFloor đánh dấu từ PlayerPrefs chia sẻ, sceneName xác nhận đúng tầng hiện tại.
            if ((currentFloor >= 3 || isFloor3Scene) && isFloor3Scene)
            {
                FloorThreeMapGenerator.Generate();
                totalRoomsInFloor = FloorThreeMapGenerator.RoomCount;
                currentRoomIndex = 0;
            }
            else if (currentFloor >= 2 && !isFloor2BakedScene)
            {
                // Runtime generation (fallback, nếu không tải đúng scene baked)
                FloorTwoMapGenerator.Generate();
            }
            else if (currentFloor >= 2 && isFloor2BakedScene)
            {
                // Scene Floor2 đã nướng sẵn - đánh dấu generator đã chạy,
                // định vị player về staging room và cài đặt GameManager
                FloorTwoMapGenerator.MarkAsBaked();
                totalRoomsInFloor = 9;
                // Đặt player về đúng vị trí staging room của Floor 2
                if (player != null)
                {
                    var stagingFloor = GameObject.Find("Floor2_StagingFloor");
                    if (stagingFloor != null)
                        player.transform.position = stagingFloor.transform.position;
                }
            }
            else
            {
                var room1 = DungeonRoom.ActiveRooms.Find(r => r != null && r.roomIndex == 0);
                if (room1 != null)
                {
                    DungeonStagingRoom.SetupFloorOneStaging(room1, player);
                }
            }
            GenerateRunEncounters();
            EnsureStagingRecruitmentChest();
            SoundManager.EnsureExists()?.PlayMusic(MusicTheme.Dungeon);
            CameraImpulse.AttachToMainCamera();
            if (Cainos.PixelArtTopDown_Basic.CameraFollow.Instance != null)
            {
                if (player != null && Cainos.PixelArtTopDown_Basic.CameraFollow.Instance.target == null)
                    Cainos.PixelArtTopDown_Basic.CameraFollow.Instance.target = player.transform;
                Cainos.PixelArtTopDown_Basic.CameraFollow.Instance.SnapToTarget();
            }
            TutorialOverlay.ShowIfNeeded();
            SetState(GameState.Playing);
        }

        /// <summary>
        /// Phòng xuất phát luôn có một rương chiêu mộ. Tầng 1 và Tầng 2 đã nướng sẵn rương,
        /// Tầng 3 chưa có nên dựng thêm để người chơi không vào phòng quái mà tay không.
        /// </summary>
        private void EnsureStagingRecruitmentChest()
        {
            if (player == null) return;
            if (FindAnyObjectByType<TreasureChestRecruitment>() != null) return;

            var prefab = Resources.Load<GameObject>("Prefabs/KOL Platinum Chest");
            if (prefab == null) return;

            Vector3 basePosition = player.transform.position;
            Vector3[] offsets =
            {
                new Vector3(2.4f, 0.9f, 0f),
                new Vector3(-2.4f, 0.9f, 0f),
                new Vector3(0f, 2.4f, 0f),
                new Vector3(0f, -2.4f, 0f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 position = basePosition + offsets[i];
                if (Physics2D.OverlapCircle(position, 0.65f) != null) continue;
                var chest = Instantiate(prefab, position, Quaternion.identity);
                chest.name = "BaseFreeRecruitChest";
                DungeonStagingRoom.CreateStagingLabel(chest.transform, position + Vector3.up * 1.15f,
                    "FIRST RECRUITMENT IS FREE", 16);
                return;
            }
        }

        private void GenerateRunEncounters()
        {
            var rooms = new System.Collections.Generic.List<DungeonRoom>();
            foreach (var room in DungeonRoom.ActiveRooms)
                if (room != null && !room.isBossRoom && room.encounter != null) rooms.Add(room);
            if (rooms.Count < 2) return;
            int seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            var random = new System.Random(seed);
            var encounters = new RoomEncounterDefinition[rooms.Count];
            for (int i = 0; i < rooms.Count; i++) encounters[i] = rooms[i].encounter;
            for (int i = encounters.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var temp = encounters[i]; encounters[i] = encounters[j]; encounters[j] = temp;
            }
            for (int i = 0; i < rooms.Count; i++) rooms[i].encounter = encounters[i];
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (DungeonCleaner.Story.LoreJournalUI.CloseIfOpen()) return;
            if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory)
            {
                ReturnToLobby();
                return;
            }
            if (CurrentState == GameState.UpgradeSelection) return;
            TogglePause();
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
            SoundManager.EnsureExists()?.PlayMusic(MusicTheme.Defeat);
            SetState(GameState.GameOver);
            RunSession.RecordRun(player != null ? player.kpiScore : 0f, currentRoomIndex + 1, false, player != null ? player.coins : 0);
            if (gameOverUI != null)
            {
                gameOverUI.ShowGameOver(message, player);
            }
        }

        public void TriggerVictory(bool isTrueEnding)
        {
            SoundManager.EnsureExists()?.PlayMusic(MusicTheme.Victory);
            SetState(GameState.Victory);
            if (currentFloor == 1) RunSession.UnlockFloorTwo();
            else if (currentFloor == 2) RunSession.UnlockFloorThree();
            RunSession.RecordRun(player != null ? player.kpiScore : 0f, currentRoomIndex + 1, true, player != null ? player.coins : 0);
            if (gameOverUI != null)
            {
                gameOverUI.ShowVictory(isTrueEnding, player);
            }
        }

        public void RestartGame()
        {
            RunSession.StartRun();
        }

        public void ReturnToLobby(){RunSession.Lobby();}

        public void QuitGame(){
            Time.timeScale=1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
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
