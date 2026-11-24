using System.Collections;
using UnityEngine;

namespace DungeonCleaner.Enemies
{
    public class MutantHound : EnemyBase
    {
        [Header("Hound Charge")]
        public float chargeSpeed = 10f;
        public float chargeWindup = 0.6f;
        public float chargeDuration = 0.5f;
        public float chargeCooldown = 2.5f;

        private bool isCharging = false;
        private float nextChargeTime = 0f;

        private void Update()
        {
            if (isDead) return;
            if (!Engaged) return;
            if (target == null) FindPlayerTarget();
            if (target == null) return;

            if (!isCharging && Time.time >= nextChargeTime)
            {
                float dist = Vector2.Distance(transform.position, target.position);
                if (dist <= 7f)
                {
                    StartCoroutine(ChargeRoutine());
                }
            }
        }

        private void FixedUpdate()
        {
            if (isDead || isCharging || !Engaged) return;
            if (target == null) return;

            Vector2 dir = (target.position - transform.position).normalized;
            rb.linearVelocity = dir * moveSpeed;
        }

        private IEnumerator ChargeRoutine()
        {
            isCharging = true;
            nextChargeTime = Time.time + chargeCooldown;

            // Windup: stop & turn red
            rb.linearVelocity = Vector2.zero;
            if (sr != null) sr.color = new Color(1f, 0.4f, 0f);
            yield return new WaitForSeconds(chargeWindup);

            if (sr != null) sr.color = Color.white;
            if (target != null)
            {
                Vector2 chargeDir = (target.position - transform.position).normalized;
                float elapsed = 0f;
                while (elapsed < chargeDuration && !isDead)
                {
                    rb.linearVelocity = chargeDir * chargeSpeed;
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }

            rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.2f);
            isCharging = false;
        }
    }
}