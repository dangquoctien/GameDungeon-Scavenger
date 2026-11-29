using UnityEngine;
using DungeonCleaner.Systems;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        private Rigidbody2D rb;
        private PlayerStats stats;
        private PlayerDash dash;
        private PlayerHealth health;
        private CharacterSkill skill;
        private SoulKnightWeapon weapon;
        private Animator animator;
        private bool hasDirection, hasMoving;
        private bool externalInput;
        private Vector2 externalMove;
        public Vector2 MoveInput { get; private set; }
        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        [Header("Lớp điều khiển từ cơ chế lén lút")]
        [Tooltip("Khoá di chuyển khi đang đào quặng hoặc đang thở dốc.")]
        public bool MovementLocked;
        [Tooltip("Hệ số tốc độ do đi lén hoặc buff tạm thời đặt vào.")]
        public float SpeedMultiplierOverride = 1f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            stats = GetComponent<PlayerStats>();
            dash = GetComponent<PlayerDash>();
            health = GetComponent<PlayerHealth>();
            skill = GetComponent<CharacterSkill>();
            weapon = GetComponent<SoulKnightWeapon>();
            animator = GetComponent<Animator>();

            // Cơ chế lén lút tự gắn vào mọi nhân vật; bên trong tự bỏ qua KOL.
            if (GetComponent<ScavengerMining>() == null) gameObject.AddComponent<ScavengerMining>();
            if (GetComponent<ScavengerSkills>() == null) gameObject.AddComponent<ScavengerSkills>();
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
            if (animator != null)
                foreach (var p in animator.parameters)
                {
                    if (p.name == "Direction" && p.type == AnimatorControllerParameterType.Int) hasDirection = true;
                    if (p.name == "IsMoving" && p.type == AnimatorControllerParameterType.Bool) hasMoving = true;
                }
        }

        private bool CanMove
        {
            get
            {
                if (health != null && health.IsDead) return false;
                if (UI.SettingsOverlay.IsOpen) return false;
                if (LobbyController.UpgradePanelOpen) return false;
                if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
                return true;
            }
        }

        // Shared input entry for AI, replays, or another input device. Call ClearMovementInput to resume keyboard/joystick.
        public void SetMovementInput(Vector2 input) { externalInput = true; externalMove = Vector2.ClampMagnitude(input, 1f); }
        public void ClearMovementInput() { externalInput = false; externalMove = Vector2.zero; }

        private void Update()
        {
            Vector2 input = Vector2.zero;
            if (CanMove)
            {
                if (CompanionControlManager.IsPlayerControlled(this))
                {
                    input = new Vector2(ScavengerInput.GetAxisRaw("Horizontal"), ScavengerInput.GetAxisRaw("Vertical"));
                    if (UI.VirtualJoystick.MovementJoystick != null &&
                        UI.VirtualJoystick.MovementJoystick.InputVector.sqrMagnitude > 0.01f)
                        input = UI.VirtualJoystick.MovementJoystick.InputVector;
                }
                else input = externalInput ? externalMove : Vector2.zero;
            }
            MoveInput = MovementLocked ? Vector2.zero : Vector2.ClampMagnitude(input, 1f);
            if (MoveInput.sqrMagnitude > 0.0001f) FacingDirection = MoveInput.normalized;
            if (animator != null)
            {
                if (hasDirection && MoveInput.sqrMagnitude > 0.01f)
                    animator.SetInteger("Direction", Mathf.Abs(MoveInput.x) > Mathf.Abs(MoveInput.y)
                        ? (MoveInput.x > 0 ? 2 : 3) : (MoveInput.y > 0 ? 1 : 0));
                if (hasMoving) animator.SetBool("IsMoving", MoveInput.sqrMagnitude > 0.001f ||
                    (dash != null && dash.IsDashing));
            }
        }

        private void FixedUpdate()
        {
            if (!CanMove || MovementLocked) { rb.linearVelocity = Vector2.zero; return; }
            if (dash != null && dash.TryGetVelocity(Time.fixedDeltaTime, out Vector2 dashVelocity))
            {
                rb.linearVelocity = dashVelocity;
                return;
            }
            float speed = (stats.moveSpeed + (skill != null ? skill.MovementBonus : 0f)) * stats.speedMultiplier * Mathf.Max(0.05f, SpeedMultiplierOverride);
            if (weapon != null) speed *= weapon.MovementMultiplier;
            if (weapon != null && weapon.CurrentWeapon != null &&
                weapon.CurrentWeapon.type == WeaponType.Lollipop &&
                (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J))) speed *= 0.9f;
            rb.linearVelocity = MoveInput * speed;
        }

        private void OnDisable()
        {
            MoveInput = Vector2.zero;
            ClearMovementInput();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }
}
