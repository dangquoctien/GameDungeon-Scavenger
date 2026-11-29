using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Sương độc phủ hành lang tầng 3: đi vào thì bị sên lại và mất máu chậm.
    /// Nhẹ hơn vũng độc nhưng phủ rộng, khiến hành lang thành chỗ phải nín thở chạy qua.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PoisonMist : MonoBehaviour
    {
        public float damage = 0.5f;
        public float tickInterval = 1.2f;
        [Range(0.2f, 1f)] public float slowMultiplier = 0.8f;

        float nextTick;
        PlayerStats slowed;
        float restoreMultiplier = 1f;

        static readonly Color MistColor = new Color(0.6f, 1f, 0.5f);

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
            FloatingText.Create(other.transform.position + Vector3.up * 0.5f, "TOXIC MIST", MistColor);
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
