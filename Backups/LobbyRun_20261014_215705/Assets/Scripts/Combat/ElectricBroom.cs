using System.Collections;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public class ElectricBroom : MonoBehaviour
    {
        [Header("Broom Stats")]
        public float attackCooldown = 0.35f;
        public float swingRange = 1.8f;
        public float swingAngle = 100f; // Sector arc
        public float knockback = 9f;

        private float nextAttackTime = 0f;
        private SpriteRenderer broomRenderer;
        private bool isAttacking = false;

        private void Awake()
        {
            broomRenderer = GetComponent<SpriteRenderer>();
        }

        public bool TryAttack(Vector2 aimDirection, PlayerStats stats)
        {
            if (Time.time < nextAttackTime || isAttacking) return false;

            float cooldown = attackCooldown / stats.attackSpeedMultiplier;
            nextAttackTime = Time.time + cooldown;
            StartCoroutine(SwingRoutine(aimDirection, stats));
            return true;
        }

        private IEnumerator SwingRoutine(Vector2 aimDirection, PlayerStats stats)
        {
            isAttacking = true;
            SoundManager.Instance?.PlaySound(SoundType.BroomSwing);

            // Visual swing rotation
            float elapsed = 0f;
            float duration = 0.15f / stats.attackSpeedMultiplier;
            Quaternion startRot = transform.localRotation * Quaternion.Euler(0, 0, -45f);
            Quaternion endRot = transform.localRotation * Quaternion.Euler(0, 0, 45f);

            // Overlap check
            Vector2 center = transform.position;
            Collider2D[] colliders = Physics2D.OverlapCircleAll(center, swingRange);

            bool isCrit = Random.value <= stats.critChance;
            float finalDamage = stats.meleeDamage * stats.damageMultiplier * (isCrit ? stats.critMultiplier : 1f);

            foreach (var col in colliders)
            {
                if (col.gameObject == transform.root.gameObject) continue;

                Vector2 toTarget = (col.transform.position - transform.position);
                float angle = Vector2.Angle(aimDirection, toTarget.normalized);

                if (angle <= swingAngle * 0.5f)
                {
                    // Hit enemy
                    IDamageable target = col.GetComponent<IDamageable>();
                    if (target != null && !target.IsDead && col.CompareTag("Enemy"))
                    {
                        target.TakeDamage(finalDamage, toTarget.normalized * knockback, isCrit);
                        SoundManager.Instance?.PlaySound(SoundType.BroomHit);
                    }

                    // Clean Waste / Blood
                    WasteCleanerTarget waste = col.GetComponent<WasteCleanerTarget>();
                    if (waste != null)
                    {
                        waste.Clean(1f, stats);
                    }
                }
            }

            while (elapsed < duration)
            {
                transform.localRotation = Quaternion.Slerp(startRot, endRot, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.localRotation = Quaternion.identity;
            isAttacking = false;
        }
    }
}