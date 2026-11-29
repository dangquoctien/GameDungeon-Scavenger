using System.Collections;
using System.Collections.Generic;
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
        public float contactDamage = 1f;
        public float attackCooldown = 1f;

        [Header("Loot & Waste")]
        public GameObject bloodStainPrefab;
        public GameObject crystalPrefab;
        public GameObject healthPickupPrefab;
        public GameObject energyPickupPrefab;
        [Range(0f, 1f)] public float crystalDropChance = 0.8f;
        [Range(0f, 1f)] public float healthDropChance = 0.2f;
        [Range(0f, 1f)] public float energyDropChance = 0.6f;

        [Header("Light Awareness")]
        [Tooltip("Enemies only notice the player while the player's light reaches them. Outside it they roam aimlessly around their spawn point.")]
        public bool alwaysEngaged;
        [Tooltip("How far (in units) an unaware enemy roams from its spawn point.")]
        public float wanderRadius = 4f;
        [Range(0.1f, 1f)] public float wanderSpeedScale = 0.45f;
        [Tooltip("Seconds an unaware enemy pauses before picking a new roaming spot.")]
        public float wanderPause = 1.4f;

        protected Transform target;
        protected Rigidbody2D rb;
        protected SpriteRenderer sr;
        protected Animator animator;
        protected bool isDead = false;
        protected float nextAttackTime = 0f;
        private Renderer[] visionRenderers;
        private bool[] rendererWasEnabled;
        private Canvas[] visionCanvases;
        private bool[] canvasWasEnabled;
        private bool visionVisible = true;

        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();
        public bool IsDead => isDead;

        /// <summary>True while the player's light reveals this enemy, i.e. while it is allowed to chase and attack.</summary>
        public bool Engaged { get; private set; }

        private Vector2 homePosition;
        private Vector2 noiseTarget;
        private float noiseUntil;
        private Vector2 wanderDestination;
        private bool hasWanderDestination;
        private float wanderWaitUntil;

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
            SetVisionVisible(true);
        }

        public void SetVisionVisible(bool visible)
        {
            if (visionVisible == visible) return;
            visionVisible = visible;
            if (visionRenderers != null)
                for (int i = 0; i < visionRenderers.Length; i++)
                    if (visionRenderers[i] != null)
                        visionRenderers[i].enabled = visible && rendererWasEnabled[i];
            if (visionCanvases != null)
                for (int i = 0; i < visionCanvases.Length; i++)
                    if (visionCanvases[i] != null)
                        visionCanvases[i].enabled = visible && canvasWasEnabled[i];
        }

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponent<Animator>();
            visionRenderers = GetComponentsInChildren<Renderer>(true);
            rendererWasEnabled = new bool[visionRenderers.Length];
            for (int i = 0; i < visionRenderers.Length; i++)
                rendererWasEnabled[i] = visionRenderers[i] != null && visionRenderers[i].enabled;
            visionCanvases = GetComponentsInChildren<Canvas>(true);
            canvasWasEnabled = new bool[visionCanvases.Length];
            for (int i = 0; i < visionCanvases.Length; i++)
                canvasWasEnabled[i] = visionCanvases[i] != null && visionCanvases[i].enabled;
            currentHealth = maxHealth;
            homePosition = transform.position;
            Engaged = alwaysEngaged;
        }

        protected virtual void Start()
        {
            FindPlayerTarget();
        }

        protected void FindPlayerTarget()
        {
            if (target == null)
            {
                PlayerController p = PlayerStats.Instance != null ? PlayerStats.Instance.GetComponent<PlayerController>() : null;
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
            CameraImpulse.Shake(isCritical ? 0.18f : 0.045f, isCritical ? 0.14f : 0.06f);

            if (isCritical)
            {
                CameraImpulse.HitStop(0.04f);
                CameraImpulse.Shake(0.2f, 0.15f);
            }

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
            Color original = sr != null ? sr.color : Color.white;
            if (sr != null) sr.color = Color.white;
            yield return new WaitForSeconds(0.12f);
            if (sr != null) sr.color = original;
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
            Destroy(gameObject, this is CMSBoss ? 0.9f : 0.4f);
        }

        protected virtual void LateUpdate()
        {
            UpdateAwareness();
            if (isDead) return;

            // Unaware enemies roam on their own; the movement is applied here so it survives the next physics step
            // (the behaviour scripts skip their own FixedUpdate while !Engaged).
            if (!Engaged) WanderStep();

            if (sr == null) return;
            if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.05f)
            {
                sr.flipX = rb.linearVelocity.x < 0f;
            }
            else if (target != null)
            {
                sr.flipX = (target.position.x - transform.position.x) < 0f;
            }
        }

        private void UpdateAwareness()
        {
            if (alwaysEngaged)
            {
                Engaged = true;
                return;
            }

            var player = PlayerStats.Instance;
            if (player == null)
            {
                Engaged = false;
                return;
            }

            float radius = PlayerVision.CurrentVisionRadius;
            float sqrDistance = ((Vector2)(player.transform.position - transform.position)).sqrMagnitude;
            Engaged = sqrDistance <= radius * radius;
        }

        /// <summary>
        /// Bị tiếng động thu hút: bỏ đi tuần và mò về phía phát ra tiếng trong một lúc.
        /// </summary>
        public void InvestigateNoise(Vector2 position, float duration = 7f)
        {
            if (isDead || alwaysEngaged) return;
            noiseTarget = position;
            noiseUntil = Time.time + Mathf.Max(0.5f, duration);
            hasWanderDestination = false;
        }

        /// <summary>Roams around the spawn point while the player is outside the light radius.</summary>
        protected void WanderStep()
        {
            if (rb == null) return;

            if (Time.time < noiseUntil)
            {
                Vector2 toNoise = noiseTarget - (Vector2)transform.position;
                if (toNoise.sqrMagnitude > 0.5f)
                {
                    rb.linearVelocity = toNoise.normalized * (moveSpeed * Mathf.Max(0.6f, wanderSpeedScale));
                    return;
                }
                noiseUntil = 0f;
            }

            if (Time.time < wanderWaitUntil)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            if (!hasWanderDestination)
            {
                wanderDestination = homePosition + Random.insideUnitCircle * Mathf.Max(0.5f, wanderRadius);
                hasWanderDestination = true;
            }

            Vector2 toDestination = wanderDestination - (Vector2)transform.position;
            if (toDestination.sqrMagnitude < 0.09f)
            {
                hasWanderDestination = false;
                wanderWaitUntil = Time.time + Mathf.Max(0.1f, wanderPause);
                rb.linearVelocity = Vector2.zero;
                return;
            }

            rb.linearVelocity = toDestination.normalized * (moveSpeed * wanderSpeedScale);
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
                Dungeon.PickupItem.Create(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Dungeon.PickupType.Health, 1);
            }

            // Drop Energy
            if (Random.value <= energyDropChance)
            {
                Dungeon.PickupItem.Create(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Dungeon.PickupType.Energy, 10);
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
