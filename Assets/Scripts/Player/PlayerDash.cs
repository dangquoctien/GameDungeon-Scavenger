using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(PlayerStats), typeof(Rigidbody2D), typeof(PlayerController))]
    public class PlayerDash : MonoBehaviour
    {
        private PlayerStats stats;
        private PlayerController controller;
        private PlayerHealth health;
        private TrailRenderer trail;
        private Material ownedTrailMaterial;
        private Vector2 direction;
        private float remaining;
        private float activeSpeed;
        public bool IsDashing => remaining > 0f;
        public float CooldownRemaining { get; private set; }

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            trail = GetComponent<TrailRenderer>();
            if (trail == null)
            {
                trail = gameObject.AddComponent<TrailRenderer>();
                trail.time = 0.18f;
                trail.startWidth = 0.6f;
                trail.endWidth = 0.05f;
                trail.startColor = new Color(0f, 1f, 1f, 0.7f);
                trail.endColor = new Color(0f, 0.2f, 1f, 0f);
                ownedTrailMaterial = new Material(Shader.Find("Sprites/Default"));
                trail.sharedMaterial = ownedTrailMaterial;
            }
            trail.emitting = false;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;
            CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
            if (CompanionControlManager.IsPlayerControlled(controller) && Input.GetKeyDown(KeyCode.Space)) TryDash();
        }

        public bool TryDash()
        {
            if (!CompanionControlManager.IsPlayerControlled(controller) ||
                !isActiveAndEnabled || IsDashing || CooldownRemaining > 0f ||
                (health != null && health.IsDead) ||
                (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)) return false;
            direction = controller.MoveInput.sqrMagnitude > 0.001f ?
                controller.MoveInput.normalized : controller.FacingDirection;
            activeSpeed = stats.dashSpeed;
            remaining = Mathf.Max(Time.fixedDeltaTime, stats.dashDuration);
            CooldownRemaining = Mathf.Max(remaining, stats.dashCooldown);
            if (trail != null) { trail.Clear(); trail.emitting = true; }
            CombatVfx.Burst(transform.position, new Color(0.65f, 0.8f, 0.9f, 0.75f), 10, 1.4f, 0.11f);
            SoundManager.Instance?.PlaySound(SoundType.Dash);
            return true;
        }

        public bool TrySkillDash(Vector2 skillDirection, float speed, float duration)
        {
            if (IsDashing || (health != null && health.IsDead)) return false;
            direction = skillDirection.sqrMagnitude > 0.01f ? skillDirection.normalized : controller.FacingDirection;
            activeSpeed = speed;
            remaining = Mathf.Max(Time.fixedDeltaTime, duration);
            if (trail != null) { trail.Clear(); trail.emitting = true; }
            CombatVfx.Burst(transform.position, new Color(0.65f, 0.8f, 0.9f, 0.75f), 10, 1.4f, 0.11f);
            return true;
        }

        // Only PlayerController writes Rigidbody velocity; the dash supplies a fixed-step command.
        public bool TryGetVelocity(float step, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (!IsDashing) return false;
            velocity = direction * activeSpeed;
            remaining = Mathf.Max(0f, remaining - step);
            if (!IsDashing && trail != null) trail.emitting = false;
            return true;
        }

        private void OnDisable()
        {
            remaining = 0f;
            if (trail != null) trail.emitting = false;
        }

        private void OnDestroy()
        {
            if (ownedTrailMaterial != null) Destroy(ownedTrailMaterial);
        }
    }
}
