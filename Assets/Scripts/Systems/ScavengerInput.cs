using System;
using UnityEngine;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Lớp đọc phím dùng chung cho các cơ chế lén lút.
    /// Bài chạy thử tự động trong Editor gán HeldOverride/DownOverride để giả lập phím,
    /// còn khi chơi bình thường thì đọc thẳng bàn phím như cũ.
    /// </summary>
    public static class ScavengerInput
    {
        public static Func<KeyCode, bool> HeldOverride;
        public static Func<KeyCode, bool> DownOverride;
        public static Func<string, float> AxisOverride;

        public static bool GetKey(KeyCode key) => HeldOverride != null ? HeldOverride(key) : Input.GetKey(key);

        public static bool GetKeyDown(KeyCode key) => DownOverride != null ? DownOverride(key) : Input.GetKeyDown(key);

        public static float GetAxisRaw(string axis) => AxisOverride != null ? AxisOverride(axis) : Input.GetAxisRaw(axis);

        public static bool HasOverride => HeldOverride != null || DownOverride != null || AxisOverride != null;

        public static void ClearOverrides()
        {
            HeldOverride = null;
            DownOverride = null;
            AxisOverride = null;
        }
    }
}
