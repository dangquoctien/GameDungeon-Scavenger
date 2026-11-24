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

            if (progress != null)
            {
                if (current != null && current.BonusEncounterActive)
                {
                    progress.text = $"PHỤC KÍCH • Quái {current.AliveEnemies} +{current.PendingBonusEnemies} chờ";
                }
                else if (current == null)
                {
                    progress.text = $"PHÒNG {Mathf.Min(index + 2, 9)} / 9  •  Đi sang phải để tiếp tục";
                }
                else if (current.isBossRoom)
                {
                    progress.text = "PHÒNG 9 / 9  •  CMS CORE v4.04";
                }
                else
                {
                    progress.text = $"PHÒNG {index + 1} / 9   •   ĐỢT {current.currentWave}/{current.totalWaves}   •   Quái {current.AliveEnemies}   +{current.PendingEnemies} chờ";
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
