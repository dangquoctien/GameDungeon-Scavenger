using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        private Rigidbody2D rb;
        private PlayerStats stats;
        private PlayerDash dash;
        private Animator animator;

        [Header("Input")]
        public Vector2 MoveInput { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            stats = GetComponent<PlayerStats>();
            dash = GetComponent<PlayerDash>();
            animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                MoveInput = Vector2.zero;
                return;
            }

            // Keyboard input
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector2 input = new Vector2(h, v);

            // If virtual joystick is active, joystick takes priority
            if (UI.VirtualJoystick.MovementJoystick != null && UI.VirtualJoystick.MovementJoystick.InputVector.sqrMagnitude > 0.01f)
            {
                input = UI.VirtualJoystick.MovementJoystick.InputVector;
            }

            MoveInput = input.normalized;

            // Update animator parameters if available
            if (animator != null)
            {
                if (Mathf.Abs(MoveInput.x) > 0.1f)
                {
                    animator.SetInteger("Direction", MoveInput.x > 0 ? 2 : 3);
                }
                else if (Mathf.Abs(MoveInput.y) > 0.1f)
                {
                    animator.SetInteger("Direction", MoveInput.y > 0 ? 1 : 0);
                }
                animator.SetBool("IsMoving", MoveInput.sqrMagnitude > 0.01f);
            }
        }

        private void FixedUpdate()
        {
            if (dash != null && dash.IsDashing) return;

            float currentSpeed = stats.moveSpeed * stats.speedMultiplier;
            var weapon = GetComponent<DungeonCleaner.Combat.SoulKnightWeapon>();
            if (weapon != null && weapon.CurrentWeapon != null && weapon.CurrentWeapon.type == DungeonCleaner.Combat.WeaponType.Lollipop && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J)))
                currentSpeed *= 0.9f;
            rb.linearVelocity = MoveInput * currentSpeed;
        }
    }
}
