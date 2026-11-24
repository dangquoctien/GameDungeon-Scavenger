using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public class WasteCleanerTarget : MonoBehaviour, IDamageable
    {
        public enum WasteType { BloodStain, BioWaste, ServerGunk }
        public WasteType type = WasteType.BloodStain;
        public float kpiValue = 15f;
        public float maxCleanHits = 1f;
        private float currentHits = 0f;
        private SpriteRenderer sr;
        private bool isCleaned = false;
        private PlayerStats cachedCleaner;

        public bool IsDead => isCleaned || currentHits >= maxCleanHits;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            cachedCleaner = PlayerStats.Instance;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsDead) return;

            var player = other.GetComponentInParent<PlayerStats>();
            if (player != null)
            {
                Clean(1f, player);
                return;
            }

            var proj = other.GetComponent<Projectile>();
            if (proj != null && proj.isPlayerProjectile)
            {
                Clean(1f, cachedCleaner);
                return;
            }

            var protoProj = other.GetComponent<PrototypeProjectile>();
            if (protoProj != null)
            {
                Clean(1f, cachedCleaner);
            }
        }

        public void TakeDamage(float amount, Vector2 force, bool critical = false)
        {
            if (IsDead) return;
            Clean(1f, cachedCleaner);
        }

        public void Clean(float power, PlayerStats cleaner)
        {
            if (isCleaned) return;

            currentHits += power;
            if (sr != null)
            {
                float alpha = Mathf.Clamp01(1f - (currentHits / maxCleanHits));
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, alpha * 0.8f);
            }

            if (currentHits >= maxCleanHits)
            {
                isCleaned = true;
                if (cleaner != null)
                {
                    cleaner.AddKpi(kpiValue);
                    cleaner.AddCoins(1);
                    cleaner.RestoreEnergy(3f);
                    FloatingText.Create(transform.position + Vector3.up * 0.3f, $"+KPI {kpiValue:F0} (+1 XU)", new Color(0.2f, 1f, 0.4f), 0.85f);
                }
                SoundManager.Instance?.PlaySound(SoundType.CleanWaste);

                // Spawn clean sparkle visual pop
                GameObject burst = new GameObject("CleanSparkle");
                burst.transform.position = transform.position;
                var bSr = burst.AddComponent<SpriteRenderer>();
                if (sr != null) bSr.sprite = sr.sprite;
                bSr.color = new Color(0.4f, 1f, 0.7f, 0.9f);
                bSr.sortingOrder = 10;
                burst.transform.localScale = Vector3.one * 0.7f;
                Destroy(burst, 0.15f);

                Destroy(gameObject);
            }
        }
    }
}
