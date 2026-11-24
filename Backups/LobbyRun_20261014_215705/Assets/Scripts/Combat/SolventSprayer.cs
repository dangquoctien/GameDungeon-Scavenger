using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public class SolventSprayer : MonoBehaviour
    {
        [Header("Sprayer Stats")]
        public float fireRate = 0.2f;
        public GameObject projectilePrefab;
        public Transform firePoint;

        private float nextFireTime = 0f;

        private void Awake()
        {
            if (firePoint == null) firePoint = transform;
        }

        public bool TryAttack(Vector2 aimDirection, PlayerStats stats)
        {
            if (Time.time < nextFireTime) return false;

            if (!stats.ConsumeEnergy(stats.solventCost))
            {
                FloatingText.Create(transform.position + Vector3.up * 0.5f, "NO ENERGY!", Color.yellow, 0.8f);
                return false;
            }

            float cooldown = fireRate / stats.attackSpeedMultiplier;
            nextFireTime = Time.time + cooldown;

            Shoot(aimDirection, stats);
            return true;
        }

        private void Shoot(Vector2 aimDirection, PlayerStats stats)
        {
            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);

            // Spread / projectile creation
            Vector2 spawnPos = firePoint != null ? firePoint.position : transform.position;
            GameObject projObj;

            if (projectilePrefab != null)
            {
                projObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                GameObject resPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Solvent");
                if (resPrefab != null)
                {
                    projObj = Instantiate(resPrefab, spawnPos, Quaternion.identity);
                }
                else
                {
                    // Fallback runtime projectile
                    projObj = new GameObject("SolventBullet");
                    projObj.transform.position = spawnPos;
                    var sr = projObj.AddComponent<SpriteRenderer>();
                    sr.color = stats.hasAcidSolvent ? Color.green : Color.cyan;
                    sr.sortingOrder = 50;
                    var col = projObj.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.2f;
                    projObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                    projObj.AddComponent<Projectile>();
                }
            }

            bool isCrit = Random.value <= stats.critChance;
            float dmg = stats.rangedDamage * stats.damageMultiplier * (isCrit ? stats.critMultiplier : 1f);

            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Initialize(aimDirection, dmg, true, isCrit, stats.hasAcidSolvent);
            }
        }
    }
}