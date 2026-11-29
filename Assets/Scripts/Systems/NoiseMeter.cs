using System;
using UnityEngine;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Chỉ số tiếng ồn dùng chung cho cả ca làm việc.
    /// Đào quặng và chạy bộ cộng ồn; đứng yên hoặc đi lén thì ồn tự tụt.
    /// Vượt ngưỡng thì phát AlarmRaised để quái trong bán kính kéo tới chỗ gây ồn.
    /// </summary>
    public static class NoiseMeter
    {
        public const float MaxLevel = 1f;

        /// <summary>Mức ồn hiện tại, 0 đến 1.</summary>
        public static float Level { get; private set; }

        /// <summary>Ngưỡng báo động. Quặng vàng một mình có thể đẩy vượt ngưỡng.</summary>
        public static float Threshold = 0.75f;

        /// <summary>Mức ồn tụt mỗi giây khi không gây tiếng.</summary>
        public static float DecayPerSecond = 0.085f;

        /// <summary>Bán kính quái bị hút về chỗ gây ồn.</summary>
        public static float AlertRadius = 16f;

        /// <summary>Thời gian quái tiếp tục đi về chỗ gây ồn.</summary>
        public static float AlertDuration = 7f;

        static float alarmCooldownUntil;

        /// <summary>Bắn mỗi khi mức ồn đổi, tham số là mức mới.</summary>
        public static event Action<float> Changed;

        /// <summary>Bắn khi mức ồn vượt ngưỡng, tham số là vị trí gây ồn.</summary>
        public static event Action<Vector2> AlarmRaised;

        public static bool IsAlarming => Level >= Threshold;

        public static void Reset()
        {
            Level = 0f;
            alarmCooldownUntil = 0f;
            Changed?.Invoke(Level);
        }

        /// <summary>Cộng ồn tại một vị trí. Vượt ngưỡng thì hú còi và hạ mức ồn xuống 35%.</summary>
        public static void Add(float amount, Vector2 origin)
        {
            if (amount <= 0f) return;
            Level = Mathf.Clamp01(Level + amount);
            Changed?.Invoke(Level);

            if (Level < Threshold || Time.time < alarmCooldownUntil) return;

            alarmCooldownUntil = Time.time + 3f;
            Level = Mathf.Clamp01(Level * 0.35f);
            Changed?.Invoke(Level);
            SoundManager.Instance?.PlaySound(SoundType.NoiseAlarm, 0.04f);
            AlarmRaised?.Invoke(origin);
        }

        public static void Tick(float deltaTime)
        {
            if (Level <= 0f) return;
            Level = Mathf.Max(0f, Level - DecayPerSecond * deltaTime);
            Changed?.Invoke(Level);
        }
    }
}
