using UnityEngine;

namespace DungeonCleaner.Dungeon
{
    [CreateAssetMenu(menuName = "Dungeon Cleaner/Room Encounter")]
    public class RoomEncounterDefinition : ScriptableObject
    {
        public int[] waveCounts;
        public int maxAlive = 4;
        public int refillThreshold = 1;
        public int batchSize = 2;
        public float warningDuration = 0.8f;
        public float minPlayerDistance = 3f;
        public float healthScale = 1f;
        [Range(0, 3)] public int highestEnemyType = 1;

        public int TotalEnemies
        {
            get
            {
                int total = 0;
                if (waveCounts != null)
                {
                    foreach (int count in waveCounts) total += count;
                }
                return total;
            }
        }
    }
}
