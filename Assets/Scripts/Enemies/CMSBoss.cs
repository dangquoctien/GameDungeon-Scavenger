using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    public class CMSBoss : EnemyBase
    {
        public static CMSBoss ActiveBoss { get; private set; }
        [Header("Boss Core")]
        public bool isVulnerable = true;
        public int currentPhase = 1;

        [Header("Minions & Loot")]
        public GameObject slimeMinionPrefab;
        public GameObject droneMinionPrefab;
        public GameObject secretUsbPrefab;
        public int minionBudget = 4;
        public int spawnedMinions;

        [Header("Combat Stats")]
        public float projectileDamage = 2f;
        public float projectileSpeed = 5f;

        private readonly List<EnemyBase> minions = new List<EnemyBase>();
        private LineRenderer laser;
        private float timer = 1f;
        private bool attacking;
        private int attackNumber;
        private DungeonRoom cachedRoom;

        protected override void Awake()
        {
            base.Awake();
            ActiveBoss = this;
            alwaysEngaged = true; // bosses always hunt the player, they are not affected by the light rule

            laser = gameObject.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.startWidth = laser.endWidth = 0.08f;
            laser.sharedMaterial = GetComponent<SpriteRenderer>()?.sharedMaterial;
            laser.sortingOrder = 35;
            laser.enabled = false;

            cachedRoom = GetComponentInParent<DungeonRoom>();
            if (cachedRoom == null)
            {
                foreach (var r in FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None))
                {
                    if (r.isBossRoom)
                    {
                        cachedRoom = r;
                        break;
                    }
                }
            }

            SoundManager.EnsureExists()?.PlayMusic(MusicTheme.Boss);
            SoundManager.Instance?.PlaySound(SoundType.BossRoar);
        }

        private void OnDestroy()
        {
            if (ActiveBoss == this) ActiveBoss = null;
        }

        private void Update()
        {
            if (isDead) return;
            if (target == null) FindPlayerTarget();

            float hpRatio = currentHealth / Mathf.Max(1f, maxHealth);
            currentPhase = hpRatio <= 0.33f ? 3 : hpRatio <= 0.66f ? 2 : 1;

            timer -= Time.deltaTime;
            if (timer <= 0f && !attacking && target != null)
            {
                timer = 3.5f - currentPhase * 0.35f;
                StartCoroutine(Attack());
            }
        }

        private void FixedUpdate()
        {
            if (rb != null)
            {
                rb.linearVelocity = (!isDead && !attacking && target != null)
                    ? ((Vector2)(target.position - transform.position)).normalized * moveSpeed
                    : Vector2.zero;
            }
        }

        private IEnumerator Attack()
        {
            attacking = true;
            if (animator != null) animator.SetTrigger("Attack");
            attackNumber++;

            if (currentPhase >= 2 && attackNumber % 2 == 0)
            {
                yield return Laser();
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
                if (!isDead)
                {
                    int count = 8 + currentPhase * 2;
                    for (int i = 0; i < count; i++)
                    {
                        float a = (i * 360f / count + attackNumber * 17f) * Mathf.Deg2Rad;
                        Fire(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                    }
                }
            }

            if (!isDead && spawnedMinions < minionBudget && attackNumber % 2 == 1)
            {
                minions.RemoveAll(e => e == null || e.IsDead);
                var room = cachedRoom;
                if (room != null && minions.Count < 3)
                {
                    Vector3 pos;
                    if (room.TrySpawnPosition(out pos))
                    {
                        yield return room.Warning(pos, 1f);
                        if (!isDead && room.IsSafe(pos) && slimeMinionPrefab != null)
                        {
                            var e = Instantiate(slimeMinionPrefab, pos, Quaternion.identity).GetComponent<EnemyBase>();
                            if (e != null)
                            {
                                minions.Add(e);
                                room.RegisterMinion(e);
                                spawnedMinions++;
                            }
                        }
                    }
                }
            }

            attacking = false;
        }

        private IEnumerator Laser()
        {
            SoundManager.Instance?.PlaySound(SoundType.BossLaser);

            if (target == null) yield break;

            Vector2 direction = ((Vector2)(target.position - transform.position)).normalized;
            Vector3 origin = transform.position;
            laser.SetPosition(0, origin);
            laser.SetPosition(1, origin + (Vector3)direction * 12f);
            laser.startColor = laser.endColor = new Color(1f, 0.65f, 0.1f, 0.65f);
            laser.startWidth = laser.endWidth = 0.07f;
            laser.enabled = true;

            yield return new WaitForSeconds(1f);

            if (isDead)
            {
                laser.enabled = false;
                yield break;
            }

            laser.startColor = laser.endColor = Color.red;
            laser.startWidth = laser.endWidth = 0.24f;

            float until = Time.time + 1f;
            float nextHit = 0f;

            while (Time.time < until && !isDead)
            {
                if (Time.time >= nextHit)
                {
                    nextHit = Time.time + 0.65f;
                    foreach (var hit in Physics2D.RaycastAll(origin, direction, 12f))
                    {
                        if (hit.collider.GetComponentInParent<EnemyBase>() != null || hit.collider.isTrigger) continue;
                        var player = hit.collider.GetComponentInParent<Player.PlayerHealth>();
                        if (player != null)
                        {
                            player.TakeDamage(2f, direction * 2f);
                        }
                        break;
                    }
                }
                yield return null;
            }

            laser.enabled = false;
        }

        private void Fire(Vector2 direction)
        {
            var prefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");
            if (prefab == null) return;

            var pObj = Instantiate(prefab, transform.position, Quaternion.identity);
            var p = pObj.GetComponent<Projectile>();
            if (p != null)
            {
                p.speed = projectileSpeed;
                p.Initialize(direction, projectileDamage, false);
            }
        }

        protected override void Die()
        {
            StopAllCoroutines();
            if (laser != null) laser.enabled = false;

            foreach (var e in minions)
            {
                if (e != null && !e.IsDead) e.TakeDamage(100000f, Vector2.zero);
            }

            base.Die();
        }
    }
}
