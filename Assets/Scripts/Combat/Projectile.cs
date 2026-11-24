using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public class Projectile : MonoBehaviour
    {
        [Header("Projectile Settings")]
        public float speed = 12f;
        public float damage = 20f;
        public float knockback = 4f;
        public float lifetime = 3f;
        public bool isPlayerProjectile = true;
        public bool isAcid = false;
        public bool isCritical = false;

        private Vector2 moveDirection;
        private Rigidbody2D rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Initialize(Vector2 direction, float dmg, bool playerOwned, bool critical = false, bool acid = false)
        {
            moveDirection = direction.normalized;
            damage = dmg;
            isPlayerProjectile = playerOwned;
            isCritical = critical;
            isAcid = acid;

            float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);

            if (rb != null)
            {
                rb.linearVelocity = moveDirection * speed;
            }

            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isPlayerProjectile)
            {
                if (other.GetComponentInParent<Player.PlayerHealth>() != null) return;
                // Hit enemy
                if (other.CompareTag("Enemy") || other.GetComponentInParent<IDamageable>() != null)
                {
                    IDamageable target = other.GetComponentInParent<IDamageable>();
                    if (target != null && !target.IsDead)
                    {
                        target.TakeDamage(damage, moveDirection * knockback, isCritical);
                        SoundManager.Instance?.PlaySound(SoundType.SolventHit);
                        HitEffect();
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            else
            {
                // Enemy projectile hitting player
                if (other.CompareTag("Player") || other.GetComponent<Player.PlayerHealth>() != null)
                {
                    IDamageable target = other.GetComponent<IDamageable>();
                    if (target != null && !target.IsDead)
                    {
                        target.TakeDamage(damage, moveDirection * knockback, false);
                        HitEffect();
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            // Hit wall
            if (other.CompareTag("Wall") || other.gameObject.layer == LayerMask.NameToLayer("Wall") || other.name.Contains("Wall") || other.name.Contains("Tile"))
            {
                HitEffect();
                Destroy(gameObject);
            }
        }

        private void HitEffect()
        {
            CombatVfx.Burst(transform.position, isAcid ? new Color(0.35f, 1f, 0.2f) :
                (isPlayerProjectile ? new Color(0.8f, 0.95f, 1f) : new Color(1f, 0.45f, 0.25f)), 5, 1.6f, 0.07f);
            // Simple visual pop
            GameObject burst = new GameObject("HitBurst");
            burst.transform.position = transform.position;
            SpriteRenderer sr = burst.AddComponent<SpriteRenderer>();
            sr.sprite = GetComponent<SpriteRenderer>()?.sprite;
            sr.color = isAcid ? Color.green : (isPlayerProjectile ? Color.cyan : Color.magenta);
            sr.sortingOrder = 50;
            burst.transform.localScale = Vector3.one * 0.6f;
            Destroy(burst, 0.1f);
        }
    }
}
