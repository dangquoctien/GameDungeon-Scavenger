using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;

namespace DungeonCleaner.Systems
{
    /// <summary>Brief damaging fire left behind by the Floor 3 Fire Wolf charge.</summary>
    public sealed class FireWolfLavaPatch : MonoBehaviour
    {
        float lifetime = 3.1f;
        float expiresAt;
        SpriteRenderer spriteRenderer;
        EnemyBase owner;
        readonly Dictionary<Component, float> nextDamageAt = new Dictionary<Component, float>();

        public static void Spawn(Vector3 position, EnemyBase source)
        {
            var go = new GameObject("FireWolf_Lava_Trail");
            go.transform.position = position + Vector3.up * 0.025f;
            go.transform.localScale = Vector3.one * 1.35f;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>("Enemies/Floor2/Skill_PoisonSpit")
                ?? Resources.Load<Sprite>("VFX/fx_explosion_fireball");
            renderer.color = new Color(1f, 0.28f, 0.035f, 0.72f);
            renderer.sortingOrder = 4;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.72f;

            var patch = go.AddComponent<FireWolfLavaPatch>();
            patch.owner = source;
        }

        void Start()
        {
            expiresAt = Time.time + lifetime;
        }

        void Update()
        {
            if (Time.time >= expiresAt)
            {
                Destroy(gameObject);
                return;
            }

            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                float pulse = 0.62f + Mathf.PingPong(Time.time * 1.8f, 0.28f);
                spriteRenderer.color = new Color(1f, 0.2f + pulse * 0.14f, 0.025f, pulse);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (other == null) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health == null || health.IsDead || !Ready(health)) return;
                nextDamageAt[health] = Time.time + 0.72f;
                health.TakeDamage(1f, Vector2.zero);
                return;
            }

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy == owner || enemy.IsDead || !Ready(enemy)) return;
            nextDamageAt[enemy] = Time.time + 0.72f;
            enemy.TakeDamage(2f, Vector2.zero);
        }

        bool Ready(Component target)
        {
            return !nextDamageAt.TryGetValue(target, out float next) || Time.time >= next;
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (other == null) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null) nextDamageAt.Remove(health);
                return;
            }

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null) nextDamageAt.Remove(enemy);
        }
    }
}