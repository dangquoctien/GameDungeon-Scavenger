using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class RunProgressUI : MonoBehaviour
    {
        public Text progress;
        public Text bossLabel;
        public Image bossFill;
        public GameObject bossPanel;
        public Image[] rooms;

        private CMSBoss cachedBoss;

        private void Update()
        {
            DungeonRoom current = null;
            var cachedRooms = DungeonRoom.ActiveRooms;
            if (cachedRooms != null)
            {
                foreach (var r in cachedRooms)
                {
                    if (r == null) continue;

                    if ((r.isPlayerInside && !r.isCleared) || r.BonusEncounterActive)
                    {
                        current = r;
                    }

                    if (rooms != null && r.roomIndex < rooms.Length && rooms[r.roomIndex] != null)
                    {
                        rooms[r.roomIndex].color = r.isCleared 
                            ? new Color(0.2f, 0.8f, 0.6f) 
                            : r.isPlayerInside 
                                ? new Color(1f, 0.7f, 0.2f) 
                                : new Color(0.2f, 0.25f, 0.35f);
                    }
                }
            }

            int index = GameManager.Instance != null ? GameManager.Instance.currentRoomIndex : 0;
            int totalRooms = GameManager.Instance != null ? GameManager.Instance.totalRoomsInFloor : 9;

            if (progress != null)
            {
                if (current != null && current.BonusEncounterActive)
                {
                    progress.text = $"AMBUSH • Enemies {current.AliveEnemies} +{current.PendingBonusEnemies} incoming";
                }
                else if (current == null)
                {
                    progress.text = $"ROOM {Mathf.Min(index + 2, totalRooms)} / {totalRooms}  •  Move right to continue";
                }
                else if (current.isBossRoom)
                {
                    progress.text = $"ROOM {totalRooms} / {totalRooms}  •  CMS CORE v4.04";
                }
                else
                {
                    progress.text = $"ROOM {index + 1} / {totalRooms}   •   WAVE {current.currentWave}/{current.totalWaves}   •   Enemies {current.AliveEnemies}   +{current.PendingEnemies} incoming";
                }
            }

            cachedBoss = CMSBoss.ActiveBoss;

            bool hasBoss = cachedBoss != null && !cachedBoss.IsDead;
            if (bossPanel != null)
            {
                bossPanel.SetActive(hasBoss);
            }

            if (hasBoss && bossFill != null)
            {
                bossFill.fillAmount = Mathf.Clamp01(cachedBoss.currentHealth / cachedBoss.maxHealth);
                if (bossLabel != null)
                {
                    bossLabel.text = $"CMS CORE v4.04   •   PHA {cachedBoss.currentPhase}   {Mathf.CeilToInt(cachedBoss.currentHealth)}/{cachedBoss.maxHealth:0}";
                }
            }
        }
    }
}
