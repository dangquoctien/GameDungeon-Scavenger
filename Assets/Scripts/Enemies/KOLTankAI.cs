using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    public class KOLTankAI : EnemyBase
    {
        [Header("KOL Tank Behavior (Hazard / Stray Fire)")]
        public float shootStrayInterval = 2f;
        private float strayTimer = 0f;
        private Vector2 randomWanderDir;
        private float wanderTimer = 0f;

        protected override void Awake()
        {
            base.Awake();
            enemyName = "KOL Streamer 'Alpha Chad' AI";
            maxHealth = 26f;
            currentHealth = maxHealth;
            contactDamage = 2f;
        }

        private void Update()
        {
            if (isDead) return;

            wanderTimer += Time.deltaTime;
            if (wanderTimer >= 1.5f)
            {
                wanderTimer = 0f;
                randomWanderDir = Random.insideUnitCircle.normalized;
            }

            strayTimer += Time.deltaTime;
            if (strayTimer >= shootStrayInterval)
            {
                strayTimer = 0f;
                ShootWildSpray();
            }
        }

        private void FixedUpdate()
        {
            if (isDead) return;
            rb.linearVelocity = randomWanderDir * moveSpeed;
        }

        private void ShootWildSpray()
        {
            FloatingText.Create(transform.position + Vector3.up * 0.8f, "LIKE & SUBSCRIBE!!", Color.yellow, 0.9f);
            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);

            int bullets = 6;
            GameObject resPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");

            for (int i = 0; i < bullets; i++)
            {
                float angle = i * (360f / bullets) + Random.Range(-10f, 10f);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

                GameObject projObj;
                if (resPrefab != null)
                {
                    projObj = Instantiate(resPrefab, transform.position, Quaternion.identity);
                }
                else
                {
                    projObj = new GameObject("KOLBullet");
                    projObj.transform.position = transform.position;
                    var bSr = projObj.AddComponent<SpriteRenderer>();
                    bSr.color = Color.yellow;
                    bSr.sortingOrder = 50;
                    var col = projObj.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.25f;
                    projObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                    projObj.AddComponent<Projectile>();
                }

                Projectile p = projObj.GetComponent<Projectile>();
                if (p != null) { p.speed=5f; p.Initialize(dir, 1f, false); }
            }
        }
    }
}