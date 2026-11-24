using System.Collections;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    public class CMSBoss : EnemyBase
    {
        [Header("Boss Phases & Core")]
        public bool isVulnerable = true;
        public int currentPhase = 1;
        public GameObject slimeMinionPrefab;
        public GameObject droneMinionPrefab;
        public GameObject secretUsbPrefab;

        private LineRenderer laserRenderer;
        private float phaseTimer = 0f;

        protected override void Awake()
        {
            base.Awake();
            enemyName = "CMS Garbage Compiler v4.04";
            maxHealth = 450f;
            currentHealth = maxHealth;
            moveSpeed = 1.2f;

            laserRenderer = gameObject.AddComponent<LineRenderer>();
            laserRenderer.startWidth = 0.25f;
            laserRenderer.endWidth = 0.25f;
            laserRenderer.material = new Material(Shader.Find("Sprites/Default"));
            laserRenderer.startColor = Color.red;
            laserRenderer.endColor = Color.magenta;
            laserRenderer.enabled = false;
        }

        private void Update()
        {
            if (isDead) return;
            if (target == null) FindPlayerTarget();

            phaseTimer += Time.deltaTime;

            // Phase checks based on health
            float healthRatio = currentHealth / maxHealth;
            if (healthRatio <= 0.33f && currentPhase < 3)
            {
                currentPhase = 3;
                FloatingText.Create(transform.position, "PHASE 3: KERNEL PANIC!", Color.red, 1.4f);
                SoundManager.Instance?.PlaySound(SoundType.BossRoar);
            }
            else if (healthRatio <= 0.66f && currentPhase < 2)
            {
                currentPhase = 2;
                FloatingText.Create(transform.position, "PHASE 2: MEMORY LEAK!", Color.red, 1.3f);
                SoundManager.Instance?.PlaySound(SoundType.BossRoar);
            }

            if (phaseTimer >= 4f)
            {
                phaseTimer = 0f;
                ExecuteBossSkill();
            }
        }

        private void FixedUpdate()
        {
            if (isDead) return;
            if (target == null) return;

            Vector2 dir = (target.position - transform.position).normalized;
            rb.linearVelocity = dir * moveSpeed;
        }

        private void ExecuteBossSkill()
        {
            switch (currentPhase)
            {
                case 1:
                    // Summon Garbage Minions
                    StartCoroutine(SummonMinionsRoutine());
                    break;
                case 2:
                    // Laser Sweep
                    StartCoroutine(LaserSweepRoutine());
                    break;
                case 3:
                    // Bullet Ring Cascade
                    FireBulletRing(16);
                    break;
            }
        }

        private IEnumerator SummonMinionsRoutine()
        {
            FloatingText.Create(transform.position + Vector3.up * 1.5f, "COMPILING BIO-GARBAGE...", Color.green);
            SoundManager.Instance?.PlaySound(SoundType.BossRoar);

            for (int i = 0; i < 3; i++)
            {
                Vector3 spawnPos = transform.position + (Vector3)Random.insideUnitCircle * 2.5f;
                if (slimeMinionPrefab != null)
                {
                    Instantiate(slimeMinionPrefab, spawnPos, Quaternion.identity);
                }
                else
                {
                    GameObject minion = new GameObject("SpawnedSlime");
                    minion.transform.position = spawnPos;
                    var bSr = minion.AddComponent<SpriteRenderer>();
                    bSr.color = Color.green;
                    bSr.sortingOrder = 10;
                    minion.AddComponent<CircleCollider2D>();
                    minion.AddComponent<BioSlime>();
                }
                yield return new WaitForSeconds(0.3f);
            }
        }

        private IEnumerator LaserSweepRoutine()
        {
            FloatingText.Create(transform.position + Vector3.up * 1.5f, "COMPILER OVERCLOCK LASER!", Color.red);
            SoundManager.Instance?.PlaySound(SoundType.BossLaser);

            laserRenderer.enabled = true;
            float duration = 1.8f;
            float elapsed = 0f;

            while (elapsed < duration && !isDead)
            {
                Vector3 startPos = transform.position;
                Vector3 dir = target != null ? (target.position - transform.position).normalized : Vector3.right;
                Vector3 endPos = startPos + dir * 10f;

                laserRenderer.SetPosition(0, startPos);
                laserRenderer.SetPosition(1, endPos);

                // Laser hit check
                RaycastHit2D hit = Physics2D.Raycast(startPos, dir, 10f, LayerMask.GetMask("Default"));
                if (hit.collider != null && hit.collider.CompareTag("Player"))
                {
                    IDamageable player = hit.collider.GetComponent<IDamageable>();
                    player?.TakeDamage(18f * Time.deltaTime * 5f, dir * 2f);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            laserRenderer.enabled = false;
        }

        private void FireBulletRing(int count)
        {
            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);
            GameObject resPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");

            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

                GameObject projObj;
                if (resPrefab != null)
                {
                    projObj = Instantiate(resPrefab, transform.position, Quaternion.identity);
                }
                else
                {
                    projObj = new GameObject("BossBullet");
                    projObj.transform.position = transform.position;
                    var bSr = projObj.AddComponent<SpriteRenderer>();
                    bSr.color = Color.red;
                    bSr.sortingOrder = 50;
                    var col = projObj.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.25f;
                    projObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                    projObj.AddComponent<Projectile>();
                }

                Projectile p = projObj.GetComponent<Projectile>();
                if (p != null) p.Initialize(dir, 16f, false);
            }
        }

        protected override void Die()
        {
            base.Die();
            FloatingText.Create(transform.position, "CMS CORE DELETED!", Color.cyan, 1.8f);

            // Drop Secret USB
            Dungeon.PickupItem.Create(transform.position, Dungeon.PickupType.SecretUSB, 1);

            GameManager.Instance?.TriggerVictory(true);
        }
    }
}