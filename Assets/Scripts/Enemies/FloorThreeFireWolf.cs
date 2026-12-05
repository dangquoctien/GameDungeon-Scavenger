using System.Collections;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Enemies
{
    /// <summary>Floor 3 boss: a DungeonCorp fire-wolf prototype with a warned charge and a short lava trail.</summary>
    public sealed class FloorThreeFireWolf : EnemyBase
    {
        const float Windup = 0.72f;
        const float ChargeDuration = 0.62f;
        const float ChargeSpeed = 10.5f;
        const float ChargeCooldown = 4.6f;
        const float TrailInterval = 0.18f;

        bool charging;
        float nextChargeAt;
        LineRenderer chargeTelegraph;
        Material telegraphMaterial;

        public static FloorThreeFireWolf Spawn(Vector3 position, GameObject source)
        {
            var go = new GameObject("Fire Wolf — DungeonCorp Prototype");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 2f;

            var renderer = go.AddComponent<SpriteRenderer>();
            var sourceRenderer = source != null ? source.GetComponentInChildren<SpriteRenderer>() : null;
            if (sourceRenderer != null) renderer.sprite = sourceRenderer.sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 12;

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.72f;

            var boss = go.AddComponent<FloorThreeFireWolf>();
            boss.enemyName = "Fire Wolf";
            boss.maxHealth = 620f;
            boss.currentHealth = 620f;
            boss.moveSpeed = 1.55f;
            boss.contactDamage = 2.5f;
            boss.attackCooldown = 1.1f;
            boss.crystalDropChance = 1f;
            boss.alwaysEngaged = true;
            boss.nextChargeAt = Time.time + 1.8f;
            return boss;
        }

        protected override void Awake()
        {
            base.Awake();
            var indicator = new GameObject("Charge_Telegraph");
            indicator.transform.SetParent(transform, false);
            chargeTelegraph = indicator.AddComponent<LineRenderer>();
            chargeTelegraph.useWorldSpace = true;
            chargeTelegraph.positionCount = 2;
            chargeTelegraph.startWidth = 0.16f;
            chargeTelegraph.endWidth = 0.08f;
            chargeTelegraph.sortingOrder = 28;
            chargeTelegraph.enabled = false;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                telegraphMaterial = new Material(shader);
                chargeTelegraph.material = telegraphMaterial;
            }
            chargeTelegraph.startColor = new Color(1f, 0.18f, 0.04f, 0.8f);
            chargeTelegraph.endColor = new Color(1f, 0.7f, 0.1f, 0.12f);
        }

        void Update()
        {
            if (isDead) return;
            FindPlayerTarget();
            if (target == null || charging) return;

            Vector2 delta = (Vector2)(target.position - transform.position);
            float distance = delta.magnitude;
            if (Time.time >= nextChargeAt && distance >= 2.2f && distance <= 11f)
            {
                StartCoroutine(ChargeRoutine(delta.normalized, distance));
                return;
            }

            rb.linearVelocity = distance > 2.7f ? delta.normalized * moveSpeed : Vector2.zero;
        }

        IEnumerator ChargeRoutine(Vector2 direction, float distance)
        {
            charging = true;
            nextChargeAt = Time.time + ChargeCooldown;
            rb.linearVelocity = Vector2.zero;
            if (sr != null) sr.color = new Color(1f, 0.38f, 0.08f, 1f);

            if (chargeTelegraph != null)
            {
                chargeTelegraph.gameObject.SetActive(true);
                chargeTelegraph.enabled = true;
                chargeTelegraph.SetPosition(0, transform.position + Vector3.up * 0.25f);
                chargeTelegraph.SetPosition(1, transform.position + (Vector3)(direction * Mathf.Min(distance, 11f)));
            }

            yield return new WaitForSeconds(Windup);
            if (isDead) yield break;
            if (sr != null) sr.color = Color.white;
            if (chargeTelegraph != null) chargeTelegraph.enabled = false;

            float elapsed = 0f;
            float trailTimer = 0f;
            while (elapsed < ChargeDuration && !isDead)
            {
                rb.linearVelocity = direction * ChargeSpeed;
                elapsed += Time.deltaTime;
                trailTimer += Time.deltaTime;
                if (trailTimer >= TrailInterval)
                {
                    trailTimer = 0f;
                    FireWolfLavaPatch.Spawn(transform.position - (Vector3)(direction * 0.45f), this);
                }
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            FireWolfLavaPatch.Spawn(transform.position, this);
            SpawnImpact(transform.position);
            yield return new WaitForSeconds(0.25f);
            charging = false;
        }

        static void SpawnImpact(Vector3 position)
        {
            var sprite = Resources.Load<Sprite>("VFX/fx_explosion_fireball");
            if (sprite == null) return;
            var effect = new GameObject("FireWolf_Charge_Impact");
            effect.transform.position = position + Vector3.up * 0.04f;
            effect.transform.localScale = Vector3.one * 2.3f;
            var renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(1f, 0.32f, 0.06f, 0.92f);
            renderer.sortingOrder = 8;
            Destroy(effect, 0.42f);
        }

        protected override void Die()
        {
            charging = false;
            if (chargeTelegraph != null) chargeTelegraph.enabled = false;
            base.Die();
        }

        void OnDestroy()
        {
            if (telegraphMaterial != null) Destroy(telegraphMaterial);
        }
    }
}