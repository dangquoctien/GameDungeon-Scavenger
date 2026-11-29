using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Vũng độc dưới sàn: đứng vào thì mất máu theo nhịp và bị làm chậm.
    /// Dùng cho tầng 3, gắn cạnh phần hình ảnh AcidPool có sẵn.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class AcidPoolHazard : MonoBehaviour
    {
        public float damage = 1f;
        public float tickInterval = 0.75f;
        [Range(0.2f, 1f)] public float slowMultiplier = 0.6f;

        float nextTick;
        PlayerStats slowed;
        float restoreMultiplier = 1f;

        static readonly Color PoisonColor = new Color(0.55f, 1f, 0.35f);

        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        void OnTriggerStay2D(Collider2D other) { Touch(other); }

        void OnTriggerExit2D(Collider2D other)
        {
            var stats = other.GetComponentInParent<PlayerStats>();
            if (stats != null) StopSlow(stats);
        }

        void OnDisable()
        {
            if (slowed != null) StopSlow(slowed);
        }

        void Touch(Collider2D other)
        {
            var stats = other.GetComponentInParent<PlayerStats>();
            if (stats == null) return;

            StartSlow(stats);

            if (Time.time < nextTick) return;
            nextTick = Time.time + tickInterval;

            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            health.TakeDamage(damage, Vector2.zero);
            FloatingText.Create(other.transform.position + Vector3.up * 0.45f, "POISON!", PoisonColor);
        }

        void StartSlow(PlayerStats stats)
        {
            if (slowed == stats) return;
            if (slowed != null) StopSlow(slowed);
            slowed = stats;
            restoreMultiplier = stats.speedMultiplier;
            stats.speedMultiplier = restoreMultiplier * slowMultiplier;
        }

        void StopSlow(PlayerStats stats)
        {
            if (stats != null && Mathf.Approximately(stats.speedMultiplier, restoreMultiplier * slowMultiplier))
                stats.speedMultiplier = restoreMultiplier;
            if (slowed == stats) slowed = null;
        }
    }
}
