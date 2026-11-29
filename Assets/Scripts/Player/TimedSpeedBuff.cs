using UnityEngine;

namespace DungeonCleaner.Player
{
    /// <summary>Buff tốc chạy có thời hạn, tự trả lại hệ số tốc cũ khi hết giờ.</summary>
    [DisallowMultipleComponent]
    public class TimedSpeedBuff : MonoBehaviour
    {
        PlayerStats stats;
        float originalMultiplier = 1f;
        float remaining;

        public bool IsActive => remaining > 0f;

        public void Begin(float multiplier, float duration)
        {
            stats = GetComponent<PlayerStats>();
            if (stats == null) return;

            if (remaining <= 0f) originalMultiplier = stats.speedMultiplier;
            stats.speedMultiplier = Mathf.Max(stats.speedMultiplier, originalMultiplier * multiplier);
            remaining = Mathf.Max(remaining, duration);
        }

        void Update()
        {
            if (remaining <= 0f) return;
            remaining -= Time.deltaTime;
            if (remaining > 0f) return;

            remaining = 0f;
            if (stats != null) stats.speedMultiplier = originalMultiplier;
            Destroy(this);
        }

        void OnDisable()
        {
            if (stats != null && remaining > 0f) stats.speedMultiplier = originalMultiplier;
            remaining = 0f;
        }
    }
}
