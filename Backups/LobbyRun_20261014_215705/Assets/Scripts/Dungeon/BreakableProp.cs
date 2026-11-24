using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public class BreakableProp : MonoBehaviour, IDamageable
    {
        [Header("Prop Settings")]
        public float health = 10f;
        public GameObject brokenEffect;

        [Header("Drop Settings")]
        public int minCoins = 1;
        public int maxCoins = 3;
        [Range(0f, 1f)] public float healthDropChance = 0.25f;
        [Range(0f, 1f)] public float energyDropChance = 0.4f;

        private bool isBroken = false;
        public bool IsDead => isBroken;

        public void TakeDamage(float amount, Vector2 knockbackForce, bool isCritical = false)
        {
            if (isBroken) return;

            health -= amount;
            StartCoroutine(FlashRoutine());

            if (health <= 0f)
            {
                BreakProp();
            }
        }

        private System.Collections.IEnumerator FlashRoutine()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color orig = sr.color;
                sr.color = Color.red;
                yield return new WaitForSeconds(0.08f);
                if (sr != null) sr.color = orig;
            }
        }

        public void BreakProp()
        {
            if (isBroken) return;
            isBroken = true;

            SoundManager.Instance?.PlaySound(SoundType.BroomHit);

            // Drop Coins
            int coinsToDrop = Random.Range(minCoins, maxCoins + 1);
            for (int i = 0; i < coinsToDrop; i++)
            {
                Vector3 dropPos = transform.position + (Vector3)Random.insideUnitCircle * 0.5f;
                PickupItem.Create(dropPos, PickupType.Crystal, 1);
            }

            // Drop Energy or Health
            if (Random.value < healthDropChance)
            {
                Vector3 dropPos = transform.position + (Vector3)Random.insideUnitCircle * 0.5f;
                PickupItem.Create(dropPos, PickupType.Health, 2);
            }
            else if (Random.value < energyDropChance)
            {
                Vector3 dropPos = transform.position + (Vector3)Random.insideUnitCircle * 0.5f;
                PickupItem.Create(dropPos, PickupType.Energy, 20);
            }

            Destroy(gameObject);
        }
    }
}