using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;
using DungeonCleaner.VFX;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Hazardous explosive barrel. Takes damage from bullets or weapon swings, ticks rapidly with danger flash,
    /// and explodes with devastating area-of-effect damage, screen shake, and fiery particle effects.
    /// </summary>
    public class ExplosiveBarrel : MonoBehaviour, IDamageable
    {
        public float fuse = 0.85f;
        public float radius = 2.4f;
        public float damageToPlayer = 2f;
        public float damageToEnemy = 16f;
        public Sprite warningSprite;
        public bool IsDead => armed;

        private bool armed;
        private SpriteRenderer visual;
        private static Sprite cachedBarrelSprite;

        private void Awake()
        {
            visual = GetComponent<SpriteRenderer>();
            if (cachedBarrelSprite == null) cachedBarrelSprite = Resources.Load<Sprite>("Dungeon/Props/barrel_explosive");
            if (visual != null && (visual.sprite == null || visual.sprite.name.Contains("Props") || visual.sprite.name.Contains("Pal")))
            {
                visual.sprite = cachedBarrelSprite;
                visual.sortingLayerName = "Default";
                visual.sortingOrder = 2;
            }
        }

        public void TakeDamage(float amount, Vector2 force, bool critical = false)
        {
            if (armed || amount <= 0f) return;
            armed = true;
            StartCoroutine(Detonate());
        }

        private IEnumerator Detonate()
        {
            FloatingText.Create(transform.position + Vector3.up * 0.65f, "THÙNG SẮP NỔ!", Color.yellow);
            SoundManager.Instance?.PlaySound(SoundType.TerminalBeep);

            float t = 0f;
            while (t < fuse)
            {
                t += Time.deltaTime;
                float progress = t / fuse;
                float flashFreq = Mathf.Lerp(15f, 45f, progress);
                if (visual != null)
                {
                    visual.color = Color.Lerp(Color.white, Color.red, 0.5f + 0.5f * Mathf.Sin(t * flashFreq));
                }
                yield return null;
            }

            // Spawn Explosion VFX with shockwave, fireball, debris, and screen shake
            ExplosionEffect.Spawn(transform.position, radius);

            // Area Damage & Chain Reactions
            var seen = new HashSet<Component>();
            var colliders = Physics2D.OverlapCircleAll(transform.position, radius);
            for (int i = 0; i < colliders.Length; i++)
            {
                var c = colliders[i];
                var p = c.GetComponentInParent<PlayerHealth>();
                var e = c.GetComponentInParent<EnemyBase>();
                var b = c.GetComponentInParent<ExplosiveBarrel>();
                var prop = c.GetComponentInParent<BreakableProp>();

                if (p != null && seen.Add(p))
                {
                    Vector2 push = ((Vector2)(p.transform.position - transform.position)).normalized * 4f;
                    p.TakeDamage(damageToPlayer, push);
                }
                if (e != null && !e.IsDead && seen.Add(e))
                {
                    e.TakeDamage(damageToEnemy, Vector2.zero);
                }
                if (b != null && b != this && seen.Add(b))
                {
                    b.TakeDamage(10f, Vector2.zero);
                }
                if (prop != null && seen.Add(prop))
                {
                    prop.TakeDamage(20f, Vector2.zero);
                }
            }

            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
