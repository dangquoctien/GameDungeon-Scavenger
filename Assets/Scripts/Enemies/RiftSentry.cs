using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    public class RiftSentry : EnemyBase
    {
        private float nextShot;
        private int burst;

        public static RiftSentry Spawn(Vector3 position, GameObject source)
        {
            var go = new GameObject("RiftSentry");
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            var sourceRenderer = source != null ? source.GetComponentInChildren<SpriteRenderer>() : null;
            if (sourceRenderer != null) sr.sprite = sourceRenderer.sprite;
            sr.color = new Color(0.4f, 0.9f, 1f, 1f);
            sr.sortingOrder = 8;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.45f;
            var enemy = go.AddComponent<RiftSentry>();
            enemy.enemyName = "Rift Sentry";
            enemy.maxHealth = 42f;
            enemy.currentHealth = 42f;
            enemy.moveSpeed = 2.1f;
            enemy.contactDamage = 1.2f;
            enemy.crystalDropChance = 0.35f;
            return enemy;
        }

        private void Update()
        {
            if (isDead) return;
            if (!Engaged) return; // unaware: EnemyBase wanders instead of chasing the player
            FindPlayerTarget();
            if (target == null) return;
            Vector2 toPlayer = (target.position - transform.position);
            if (toPlayer.magnitude > 5f) rb.MovePosition(rb.position + toPlayer.normalized * moveSpeed * Time.deltaTime);
            if (Time.time >= nextShot)
            {
                FirePattern(toPlayer.normalized);
                burst++;
                nextShot = Time.time + (burst % 3 == 0 ? 2.8f : 1.7f);
            }
        }

        private void FirePattern(Vector2 aim)
        {
            if (burst % 3 == 2)
            {
                for (int i = 0; i < 8; i++) Shoot(Quaternion.Euler(0, 0, i * 45f + burst * 11f) * Vector2.right);
            }
            else
            {
                for (int i = -2; i <= 2; i++) Shoot(Quaternion.Euler(0, 0, i * 15f) * aim);
            }
        }

        private void Shoot(Vector2 direction)
        {
            var prefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");
            if (prefab == null) return;
            var go = Instantiate(prefab, transform.position, Quaternion.identity);
            var projectile = go.GetComponent<Projectile>();
            if (projectile == null) { Destroy(go); return; }
            projectile.speed = 6.5f;
            projectile.Initialize(direction, 1f, false);
        }
    }
}