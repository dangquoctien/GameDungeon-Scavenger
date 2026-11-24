using System.Collections;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Stats")]
        public string enemyName = "Bio Mutant";
        public float maxHealth = 40f;
        public float currentHealth;
        public float moveSpeed = 3f;
        public float contactDamage = 15f;
        public float attackCooldown = 1f;

        [Header("Loot & Waste")]
        public GameObject bloodStainPrefab;
        public GameObject crystalPrefab;
        public GameObject healthPickupPrefab;
        public GameObject energyPickupPrefab;
        [Range(0f, 1f)] public float crystalDropChance = 0.8f;
        [Range(0f, 1f)] public float healthDropChance = 0.2f;
        [Range(0f, 1f)] public float energyDropChance = 0.3f;

        protected Transform target;
        protected Rigidbody2D rb;
        protected SpriteRenderer sr;
        protected Animator animator;
        protected bool isDead = false;
        protected float nextAttackTime = 0f;

        public bool IsDead => isDead;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponent<Animator>();
            currentHealth = maxHealth;
        }

        protected virtual void Start()
        {
            FindPlayerTarget();
        }

        protected void FindPlayerTarget()
        {
            if (target == null)
            {
                PlayerController p = FindFirstObjectByType<PlayerController>();
                if (p != null) target = p.transform;
            }
        }

        public virtual void TakeDamage(float amount, Vector2 knockbackForce, bool isCritical = false)
        {
            if (isDead) return;

            currentHealth -= amount;
            FloatingText.Create(transform.position + Vector3.up * 0.5f, 
                $"{(isCritical ? "CRIT! " : "")}{Mathf.RoundToInt(amount)}", 
                isCritical ? Color.yellow : Color.white, 
                isCritical ? 1.3f : 1.0f);

            SoundManager.Instance?.PlaySound(SoundType.EnemyHurt);

            if (knockbackForce.sqrMagnitude > 0.01f)
            {
                rb.AddForce(knockbackForce, ForceMode2D.Impulse);
            }

            if (animator != null)
            {
                animator.SetTrigger("Hit");
            }

            StartCoroutine(FlashDamage());

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private IEnumerator FlashDamage()
        {
            if (sr != null) sr.color = Color.red;
            yield return new WaitForSeconds(0.12f);
            if (sr != null) sr.color = Color.white;
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;
            SoundManager.Instance?.PlaySound(SoundType.EnemyDie);

            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            if (rb != null) rb.linearVelocity = Vector2.zero;

            if (animator != null)
            {
                animator.SetBool("Dead", true);
            }

            SpawnWasteAndLoot();
            Destroy(gameObject, 0.4f);
        }

        protected virtual void LateUpdate()
        {
            if (isDead || sr == null) return;
            if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.05f)
            {
                sr.flipX = rb.linearVelocity.x < 0f;
            }
            else if (target != null)
            {
                sr.flipX = (target.position.x - transform.position.x) < 0f;
            }
        }

        protected virtual void SpawnWasteAndLoot()
        {
            // Spawn Blood / Bio Waste
            if (bloodStainPrefab != null)
            {
                Instantiate(bloodStainPrefab, transform.position, Quaternion.Euler(0, 0, Random.Range(0f, 360f)));
            }
            else
            {
                GameObject blood = new GameObject("BloodStain");
                blood.transform.position = transform.position;
                var bSr = blood.AddComponent<SpriteRenderer>();
                bSr.color = new Color(0.1f, 0.9f, 0.2f, 0.7f); // Neon green bio waste
                bSr.sortingOrder = -5;
                var col = blood.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.5f;
                var waste = blood.AddComponent<WasteCleanerTarget>();
                waste.type = WasteCleanerTarget.WasteType.BloodStain;
            }

            // Drop Crystals
            if (Random.value <= crystalDropChance)
            {
                if (crystalPrefab != null)
                {
                    Instantiate(crystalPrefab, transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Quaternion.identity);
                }
                else
                {
                    Dungeon.PickupItem.Create(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Dungeon.PickupType.Crystal, Random.Range(1, 4));
                }
            }

            // Drop Health
            if (Random.value <= healthDropChance)
            {
                Dungeon.PickupItem.Create(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Dungeon.PickupType.Health, 25);
            }

            // Drop Energy
            if (Random.value <= energyDropChance)
            {
                Dungeon.PickupItem.Create(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Dungeon.PickupType.Energy, 30);
            }
        }

        protected virtual void OnCollisionStay2D(Collision2D collision)
        {
            if (isDead) return;
            if (Time.time < nextAttackTime) return;

            if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponent<PlayerHealth>() != null)
            {
                IDamageable player = collision.gameObject.GetComponent<IDamageable>();
                if (player != null && !player.IsDead)
                {
                    Vector2 knockback = (collision.transform.position - transform.position).normalized * 6f;
                    player.TakeDamage(contactDamage, knockback);
                    nextAttackTime = Time.time + attackCooldown;
                }
            }
        }
    }
}