using System.Collections;
using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(PlayerStats), typeof(Rigidbody2D))]
    public class PlayerDash : MonoBehaviour
    {
        private PlayerStats stats;
        private Rigidbody2D rb;
        private PlayerController controller;
        private TrailRenderer trail;

        public bool IsDashing { get; private set; } = false;
        public float CooldownRemaining { get; private set; } = 0f;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            rb = GetComponent<Rigidbody2D>();
            controller = GetComponent<PlayerController>();

            trail = GetComponent<TrailRenderer>();
            if (trail == null)
            {
                trail = gameObject.AddComponent<TrailRenderer>();
                trail.time = 0.18f;
                trail.startWidth = 0.6f;
                trail.endWidth = 0.05f;
                trail.startColor = new Color(0f, 1f, 1f, 0.7f);
                trail.endColor = new Color(0f, 0.2f, 1f, 0f);
                trail.material = new Material(Shader.Find("Sprites/Default"));
                trail.enabled = false;
            }
        }

        private void Update()
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining -= Time.deltaTime;
                if (CooldownRemaining < 0f) CooldownRemaining = 0f;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (Input.GetKeyDown(KeyCode.Space))
            {
                TryDash();
            }
        }

        public bool TryDash()
        {
            if (IsDashing || CooldownRemaining > 0f) return false;

            Vector2 dashDir = controller != null && controller.MoveInput.sqrMagnitude > 0.01f 
                ? controller.MoveInput 
                : Vector2.right;

            StartCoroutine(DashRoutine(dashDir));
            return true;
        }

        private IEnumerator DashRoutine(Vector2 direction)
        {
            IsDashing = true;
            CooldownRemaining = stats.dashCooldown;
            SoundManager.Instance?.PlaySound(SoundType.Dash);

            if (trail != null) trail.enabled = true;

            float elapsed = 0f;
            while (elapsed < stats.dashDuration)
            {
                rb.linearVelocity = direction * stats.dashSpeed;
                elapsed += Time.deltaTime;
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            if (trail != null) trail.enabled = false;
            IsDashing = false;
        }
    }
}
