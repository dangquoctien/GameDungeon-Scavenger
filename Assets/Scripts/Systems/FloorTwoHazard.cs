using System.Collections;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Systems
{
    [RequireComponent(typeof(Collider2D))]
    public class FloorTwoHazard : MonoBehaviour
    {
        public float period = 4f;
        public float warningTime = 1.2f;
        public float activeTime = 0.8f;
        public float damage = 1f;
        private SpriteRenderer sr;
        private bool damaging;

        private void Awake() { sr = GetComponent<SpriteRenderer>(); }
        private void Start() { StartCoroutine(Pulse()); }

        private IEnumerator Pulse()
        {
            var wait = new WaitForSeconds(period);
            while (true)
            {
                damaging = false;
                if (sr != null) sr.color = new Color(0.25f, 0.85f, 1f, 0.35f);
                yield return new WaitForSeconds(warningTime);
                damaging = true;
                if (sr != null) sr.color = new Color(1f, 0.2f, 0.6f, 0.85f);
                SoundManager.Instance?.PlaySound(SoundType.ElectricShock);
                yield return new WaitForSeconds(activeTime);
                damaging = false;
                yield return wait;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!damaging || other.GetComponentInParent<PlayerController>() == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                health.TakeDamage(damage, Vector2.zero);
                FloatingText.Create(other.transform.position + Vector3.up * 0.4f, "SỐC ĐIỆN!", Color.cyan);
            }
            damaging = false;
        }
    }
}
