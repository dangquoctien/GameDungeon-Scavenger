using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    public class CameraDrone : EnemyBase
    {
        [Header("Drone Behavior")]
        public float preferredDistance = 4.5f;
        public float shootInterval = 1.8f;
        public GameObject bulletPrefab;

        private float shootTimer = 0f;

        private void Update()
        {
            if (isDead) return;
            if (!Engaged) return;
            if (target == null) FindPlayerTarget();
            if (target == null) return;

            shootTimer += Time.deltaTime;
            if (shootTimer >= shootInterval)
            {
                shootTimer = 0f;
                ShootAtPlayer();
            }
        }

        private void FixedUpdate()
        {
            if (isDead || !Engaged) return;
            if (target == null) return;

            float dist = Vector2.Distance(transform.position, target.position);
            Vector2 dir = (target.position - transform.position).normalized;

            if (dist < preferredDistance - 0.5f)
            {
                // Retreat
                rb.linearVelocity = -dir * (moveSpeed * 1.2f);
            }
            else if (dist > preferredDistance + 0.5f)
            {
                // Approach
                rb.linearVelocity = dir * moveSpeed;
            }
            else
            {
                // Orbit / strafe
                Vector2 perpendicular = new Vector2(-dir.y, dir.x);
                rb.linearVelocity = perpendicular * (moveSpeed * 0.8f);
            }
        }

        private void ShootAtPlayer()
        {
            Vector2 dir = (target.position - transform.position).normalized;
            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);

            GameObject projObj;
            if (bulletPrefab != null)
            {
                projObj = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
            }
            else
            {
                GameObject resPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");
                if (resPrefab != null)
                {
                    projObj = Instantiate(resPrefab, transform.position, Quaternion.identity);
                }
                else
                {
                    projObj = new GameObject("DroneBullet");
                    projObj.transform.position = transform.position;
                    var bSr = projObj.AddComponent<SpriteRenderer>();
                    bSr.color = Color.magenta;
                    bSr.sortingOrder = 50;
                    var col = projObj.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.2f;
                    projObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                    projObj.AddComponent<Projectile>();
                }
            }

            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.speed=6f; proj.Initialize(dir, 1f, false);
            }
        }
    }
}