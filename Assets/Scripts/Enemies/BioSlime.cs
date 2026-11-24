using UnityEngine;

namespace DungeonCleaner.Enemies
{
    public class BioSlime : EnemyBase
    {
        [Header("Slime Behavior")]
        public float splitChance = 0f;

        private void FixedUpdate()
        {
            if (isDead) return;
            if (!Engaged) return; // unaware: EnemyBase wanders instead of chasing the player
            if (target == null) FindPlayerTarget();
            if (target == null) return;

            Vector2 dir = (target.position - transform.position).normalized;
            rb.linearVelocity = dir * moveSpeed;
        }
    }
}