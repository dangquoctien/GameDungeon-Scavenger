using System.Collections;
using UnityEngine;
using DungeonCleaner.Player;

namespace DungeonCleaner.Enemies
{
    [RequireComponent(typeof(Collider2D))]
    public class WardenSkillZone : MonoBehaviour
    {
        private float damage;
        private float duration;
        private float tickRate;
        private bool active;
        private SpriteRenderer sr;

        public void Initialize(Sprite sprite, Color telegraphColor, Color activeColor,
            Vector2 size, float warning, float liveTime, float hitDamage, float hitInterval, bool box)
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = telegraphColor;
            sr.sortingOrder = 7;
            var collider = GetComponent<Collider2D>();
            if (collider is BoxCollider2D boxCollider)
            {
                boxCollider.isTrigger = true;
                boxCollider.size = size;
            }
            else if (collider is CircleCollider2D circle)
            {
                circle.isTrigger = true;
                circle.radius = Mathf.Max(size.x, size.y) * 0.5f;
            }
            damage = hitDamage;
            duration = liveTime;
            tickRate = hitInterval;
            StartCoroutine(Pulse(activeColor, warning));
        }

        private IEnumerator Pulse(Color activeColor, float warning)
        {
            yield return new WaitForSeconds(warning);
            active = true;
            if (sr != null) sr.color = activeColor;
            yield return new WaitForSeconds(duration);
            Destroy(gameObject);
        }

        private float nextHit;
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!active || Time.time < nextHit || other.GetComponentInParent<PlayerController>() == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            health.TakeDamage(damage, (other.transform.position - transform.position).normalized * 2f);
            nextHit = Time.time + tickRate;
        }
    }
}