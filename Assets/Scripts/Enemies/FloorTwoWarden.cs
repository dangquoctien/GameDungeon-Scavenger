using System.Collections;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;

namespace DungeonCleaner.Enemies
{
    public class FloorTwoWarden : EnemyBase
    {
        private int phase = 1;
        private float nextAttack;
        private static GameObject projectilePrefab;
        private static Sprite bossSprite, thornSprite, poisonSprite, teleportSprite, stompSprite;

        public static FloorTwoWarden Spawn(Vector3 position, GameObject source)
        {
            LoadSprites();
            var go = new GameObject("Ancient Rift Warden");
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            var src = source != null ? source.GetComponentInChildren<SpriteRenderer>() : null;
            sr.sprite = bossSprite != null ? bossSprite : src != null ? src.sprite : null;
            sr.color = Color.white;
            sr.sortingOrder = 10;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 1.05f;
            var boss = go.AddComponent<FloorTwoWarden>();
            boss.enemyName = "Ancient Rift Warden";
            boss.maxHealth = 520f;
            boss.currentHealth = 520f;
            boss.moveSpeed = 1.55f;
            boss.contactDamage = 2f;
            boss.attackCooldown = 1.2f;
            boss.crystalDropChance = 1f;
            boss.nextAttack = Time.time + 1.4f;
            boss.alwaysEngaged = true; // bosses always hunt the player, they are not affected by the light rule
            return boss;
        }

        private static void LoadSprites()
        {
            if (bossSprite == null) bossSprite = Resources.Load<Sprite>("Enemies/Floor2/Boss_AncientRiftWarden");
            if (thornSprite == null) thornSprite = Resources.Load<Sprite>("Enemies/Floor2/Skill_ThornSnare");
            if (poisonSprite == null) poisonSprite = Resources.Load<Sprite>("Enemies/Floor2/Skill_PoisonSpit");
            if (teleportSprite == null) teleportSprite = Resources.Load<Sprite>("Enemies/Floor2/Skill_RiftTeleport");
            if (stompSprite == null) stompSprite = Resources.Load<Sprite>("Enemies/Floor2/Skill_EarthStomp");
        }

        private void Update()
        {
            if (isDead) return;
            FindPlayerTarget();
            if (target == null) return;
            float ratio = currentHealth / Mathf.Max(1f, maxHealth);
            int newPhase = ratio > 0.75f ? 1 : ratio > 0.5f ? 2 : ratio > 0.25f ? 3 : 4;
            if (newPhase != phase)
            {
                phase = newPhase;
                FloatingText.Create(transform.position + Vector3.up * 1.8f, "PHASE " + phase, new Color(.65f,.95f,1f), 1.4f);
                nextAttack = Time.time + 0.8f;
            }

            Vector2 toPlayer = (Vector2)(target.position - transform.position);
            float keepDistance = phase == 1 ? 3.2f : phase == 2 ? 4.2f : 3.6f;
            if (toPlayer.magnitude > keepDistance)
                rb.MovePosition(rb.position + toPlayer.normalized * moveSpeed * Time.deltaTime);

            if (Time.time < nextAttack) return;
            switch (phase)
            {
                case 1:
                    nextAttack = Time.time + 4f;
                    StartCoroutine(ThornSnare());
                    break;
                case 2:
                    nextAttack = Time.time + 3.4f;
                    StartCoroutine(PoisonSpit());
                    break;
                case 3:
                    nextAttack = Time.time + 2.8f;
                    StartCoroutine(RiftTeleport());
                    break;
                default:
                    nextAttack = Time.time + 2.2f;
                    StartCoroutine(EarthStomp());
                    break;
            }
        }

        private IEnumerator ThornSnare()
        {
            if (target == null) yield break;
            Vector3 aimPoint = target.position;
            Vector2 direction = ((Vector2)(aimPoint - transform.position)).normalized;
            Vector3 center = (transform.position + aimPoint) * 0.5f;
            var vine = new GameObject("Warden_ThornSnare");
            vine.transform.position = center;
            vine.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            vine.transform.localScale = new Vector3(1.4f, 0.8f, 1f);
            vine.AddComponent<BoxCollider2D>();
            var zone = vine.AddComponent<WardenSkillZone>();
            zone.Initialize(thornSprite, new Color(1f,.75f,.25f,.75f), Color.white,
                new Vector2(4f,1f), 0.9f, 1.25f, 1.5f, 0.8f, true);
            yield return null;
        }

        private IEnumerator PoisonSpit()
        {
            for (int i = 0; i < 3; i++)
            {
                if (target == null) yield break;
                Vector2 offset = Random.insideUnitCircle * 1.8f;
                Vector3 point = target.position + (Vector3)offset;
                SpawnZone("Warden_PoisonSpit", point, poisonSprite, new Vector2(2.1f,2.1f),
                    new Color(.7f,1f,.3f,.55f), new Color(.4f,1f,.12f,.9f),
                    0.55f, 2.6f, 1f, 0.8f, 1.05f);
                yield return new WaitForSeconds(0.45f);
            }
        }

        private IEnumerator RiftTeleport()
        {
            Vector3 oldPosition = transform.position;
            SpawnVisual("Warden_RiftExit", oldPosition, teleportSprite, 3f, new Color(.6f,.3f,1f,.8f), 0.45f);
            yield return new WaitForSeconds(0.3f);
            if (target != null)
            {
                Vector2 away = Random.insideUnitCircle.normalized;
                Vector3 landing = target.position + (Vector3)(away * Random.Range(3.2f,4.2f));
                transform.position = landing;
            }
            SpawnVisual("Warden_RiftEntry", transform.position, teleportSprite, 3.3f, Color.white, 0.5f);
            Vector2 aim = target != null ? ((Vector2)(target.position - transform.position)).normalized : Vector2.right;
            for (int i = 0; i < 10; i++)
                Shoot(Quaternion.Euler(0,0,i*36f) * aim, 7.2f, 1.5f, new Color(.75f,.4f,1f));
        }

        private IEnumerator EarthStomp()
        {
            Vector3 origin = transform.position;
            SpawnVisual("Warden_StompTelegraph", origin, stompSprite, 1.8f,
                new Color(1f,.55f,.2f,.45f), 0.85f);
            yield return new WaitForSeconds(0.85f);
            DamageCircle(origin, 2.7f, 2f);
            SpawnVisual("Warden_StompImpact", origin, stompSprite, 2.1f, Color.white, 0.5f);
            for (int i = 0; i < 16; i++)
                Shoot(Quaternion.Euler(0,0,i*22.5f) * Vector2.right, 6.7f, 1.25f, new Color(1f,.68f,.25f));
        }

        private void SpawnZone(string name, Vector3 position, Sprite sprite, Vector2 size, Color warning,
            Color activeColor, float delay, float duration, float damage, float interval, float radius)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * radius;
            var circle = go.AddComponent<CircleCollider2D>();
            var zone = go.AddComponent<WardenSkillZone>();
            zone.Initialize(sprite, warning, activeColor, size, delay, duration, damage, interval, false);
        }

        private void SpawnVisual(string name, Vector3 position, Sprite sprite, float scale, Color color, float lifetime)
        {
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 6;
            Destroy(go, lifetime);
        }

        private void DamageCircle(Vector3 point, float radius, float damage)
        {
            foreach (var hit in Physics2D.OverlapCircleAll(point, radius))
            {
                if (hit.GetComponentInParent<PlayerController>() == null) continue;
                var health = hit.GetComponentInParent<PlayerHealth>();
                if (health != null && !health.IsDead)
                    health.TakeDamage(damage, ((Vector2)(hit.transform.position-point)).normalized * 5f);
            }
        }

        private void Shoot(Vector2 direction, float speed, float damage, Color tint)
        {
            if (projectilePrefab == null) projectilePrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Enemy");
            if (projectilePrefab == null) return;
            var go = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
            var sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = tint;
            var projectile = go.GetComponent<Projectile>();
            if (projectile == null) { Destroy(go); return; }
            projectile.speed = speed;
            projectile.Initialize(direction, damage, false);
        }

        protected override void Die()
        {
            base.Die();
        }
    }
}