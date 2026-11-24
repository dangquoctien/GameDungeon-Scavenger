using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public class WasteCleanerTarget : MonoBehaviour
    {
        public enum WasteType { BloodStain, BioWaste, ServerGunk }
        public WasteType type = WasteType.BloodStain;
        public float kpiValue = 15f;
        public float maxCleanHits = 1f;
        private float currentHits = 0f;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        public void Clean(float power, PlayerStats cleaner)
        {
            currentHits += power;
            if (sr != null)
            {
                float alpha = Mathf.Clamp01(1f - (currentHits / maxCleanHits));
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, alpha * 0.8f);
            }

            if (currentHits >= maxCleanHits)
            {
                if (cleaner != null)
                {
                    cleaner.AddKpi(kpiValue);
                    FloatingText.Create(transform.position, $"+KPI {kpiValue:F0}", new Color(0.2f, 1f, 0.4f), 0.9f);
                }
                SoundManager.Instance?.PlaySound(SoundType.CleanWaste);
                Destroy(gameObject);
            }
        }
    }
}