using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Systems
{
    [RequireComponent(typeof(Collider2D))]
    public class FloorTwoHazard : MonoBehaviour
    {
        public float period = 2.2f;
        public float warningTime = 1.0f;
        public float activeTime = 0.8f;
        public float damage = 1f;

        private SpriteRenderer sr;
        private SpriteRenderer warningRing;
        private bool damaging;
        private readonly HashSet<Component> hitThisPulse = new HashSet<Component>();

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            SetupVisuals();
        }

        private void Start()
        {
            // Giữ nhịp bẫy nhạy và đều đặn (tránh giá trị cũ quá lâu 4s từ scene)
            if (period > 2.5f) period = 2.2f;
            StartCoroutine(Pulse());
        }

        private void SetupVisuals()
        {
            var plate = Resources.Load<Sprite>("Dungeon/Traps/trap_electric_plate");
            if (sr != null)
            {
                if (plate != null)
                {
                    sr.sprite = plate;
                    sr.size = new Vector2(1.8f, 1.8f);
                }
                sr.sortingOrder = -1;
            }

            var ringSprite = Resources.Load<Sprite>("Dungeon/Traps/trap_warning_ring");
            if (ringSprite != null && transform.Find("WarningRing") == null)
            {
                var go = new GameObject("WarningRing");
                go.transform.SetParent(transform, false);
                warningRing = go.AddComponent<SpriteRenderer>();
                warningRing.sprite = ringSprite;
                warningRing.sortingOrder = 0;
                warningRing.color = new Color(1f, 0.75f, 0.1f, 0f);
            }
        }

        private IEnumerator Pulse()
        {
            // Lệch pha nhẹ theo vị trí để các bẫy không nổ cùng 1 tích tắc
            float offset = Mathf.Abs(transform.position.x * 0.17f + transform.position.y * 0.23f) % 1.4f;
            if (offset > 0.05f) yield return new WaitForSeconds(offset);

            while (true)
            {
                // 1. Safe phase
                damaging = false;
                hitThisPulse.Clear();
                if (sr != null) sr.color = new Color(0.25f, 0.75f, 1f, 0.45f);
                if (warningRing != null) warningRing.color = new Color(1f, 0.75f, 0.1f, 0f);
                yield return new WaitForSeconds(period);

                // 2. Warning phase (nhấp nháy vàng)
                float warnElapsed = 0f;
                while (warnElapsed < warningTime)
                {
                    warnElapsed += Time.deltaTime;
                    float blink = Mathf.PingPong(warnElapsed * 10f, 1f);
                    if (sr != null) sr.color = Color.Lerp(new Color(1f, 0.65f, 0.1f, 0.7f), new Color(1f, 0.95f, 0.3f, 1f), blink);
                    if (warningRing != null)
                    {
                        warningRing.color = new Color(1f, 0.75f, 0.1f, 0.35f + 0.55f * blink);
                        float scale = Mathf.Lerp(1.25f, 0.9f, warnElapsed / Mathf.Max(0.1f, warningTime));
                        warningRing.transform.localScale = Vector3.one * scale;
                    }
                    yield return null;
                }

                // 3. Active phase (phóng điện)
                damaging = true;
                hitThisPulse.Clear();
                if (sr != null) sr.color = new Color(0.3f, 0.95f, 1f, 1f);
                if (warningRing != null)
                {
                    warningRing.color = new Color(0.3f, 0.95f, 1f, 0.95f);
                    warningRing.transform.localScale = Vector3.one * 1.15f;
                }
                SoundManager.Instance?.PlaySound(SoundType.ElectricShock);
                TriggerOverlapShock();

                yield return new WaitForSeconds(activeTime);
                damaging = false;
            }
        }

        private void TriggerOverlapShock()
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, 1.05f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null) TryShock(hits[i]);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (damaging) TryShock(other);
        }

        private void TryShock(Collider2D other)
        {
            if (!damaging || other == null) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                if (!hitThisPulse.Add(player)) return;
                var health = player.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.TakeDamage(damage, Vector2.zero);
                    FloatingText.Create(player.transform.position + Vector3.up * 0.4f, "SHOCKED!", Color.cyan);
                }
                return;
            }

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null && !enemy.IsDead && hitThisPulse.Add(enemy))
            {
                enemy.TakeDamage(damage * 2f, Vector2.zero);
                FloatingText.Create(enemy.transform.position + Vector3.up * 0.4f, "ZAP!", Color.cyan);
            }
        }
    }
}
