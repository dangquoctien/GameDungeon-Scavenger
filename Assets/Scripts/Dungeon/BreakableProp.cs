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
        private static Sprite cachedSplinterSprite;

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

            if (brokenEffect != null)
            {
                Instantiate(brokenEffect, transform.position, Quaternion.identity);
            }
            else
            {
                SpawnBreakDebris();
            }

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

        private void SpawnBreakDebris()
        {
            var go = new GameObject("BreakDebris");
            go.transform.position = transform.position;
            var ps = go.AddComponent<ParticleSystem>();
            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            var s = Shader.Find("Sprites/Default");
            if (s != null) psRenderer.sharedMaterial = new Material(s);
            psRenderer.sortingLayerName = "Default";
            psRenderer.sortingOrder = 5;

            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = new Color(0.65f, 0.45f, 0.25f, 1f);
            main.loop = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;

            ps.Emit(16);
            Destroy(go, 0.6f);
        }
    }
}
