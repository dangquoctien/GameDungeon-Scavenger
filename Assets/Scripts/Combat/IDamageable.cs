using UnityEngine;

namespace DungeonCleaner.Combat
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 knockbackForce, bool isCritical = false);
        bool IsDead { get; }
        Transform transform { get; }
    }
}