using System.Collections;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        private PlayerStats stats;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private Animator animator;
        private CharacterSkill characterSkill;

        [Header("Invincibility & Feedback")]
        public float invincibilityDuration = 0.6f;
        private bool isInvincible = false;
        private bool isDead = false;

        public bool IsDead => isDead;

        /// <summary>Bắn ra ngay khi vừa ăn đòn (kể cả khi khiên hấp thụ hết), dùng cho AI né quái.</summary>
        public event System.Action<float> Damaged;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            characterSkill = GetComponent<CharacterSkill>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        public void TakeDamage(float amount, Vector2 knockbackForce, bool isCritical = false)
        {
            if (RunSession.InLobby || amount <= 0 || isDead || isInvincible || (characterSkill != null && characterSkill.IsInvulnerable)) return;

            stats.NotifyDamageTaken();
            Damaged?.Invoke(amount);

            float remainingDamage = amount;

            // 1. Armor / Shield absorbs damage first (Authentic Soul Knight mechanic)
            if (stats.currentShield > 0f)
            {
                float shieldAbsorb = Mathf.Min(stats.currentShield, remainingDamage);
                stats.currentShield -= shieldAbsorb;
                stats.RestoreShield(0f); // Fire event
                remainingDamage -= shieldAbsorb;

                FloatingText.Create(transform.position + Vector3.up * 0.8f, $"-{Mathf.CeilToInt(shieldAbsorb)} (SHIELD)", Color.cyan);
                SoundManager.Instance?.PlaySound(SoundType.ShieldBlock);
                StartCoroutine(FlashEffect(new Color(0.3f, 0.8f, 1f, 1f), 0.15f));
            }

            // 2. Excess damage penetrates to Health
            if (remainingDamage > 0f)
            {
                stats.currentHealth -= remainingDamage;
                stats.Heal(0f); // Fire event

                FloatingText.Create(transform.position + Vector3.up * 1.1f, $"-{Mathf.CeilToInt(remainingDamage)}", Color.red);
                SoundManager.Instance?.PlaySound(SoundType.PlayerHurt);
                CameraImpulse.Shake(0.18f, 0.16f);
                StartCoroutine(FlashEffect(Color.red, 0.15f));
            }

            if (rb != null && knockbackForce.sqrMagnitude > 0.01f)
            {
                rb.AddForce(knockbackForce, ForceMode2D.Impulse);
            }

            if (stats.currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                StartCoroutine(InvincibilityRoutine());
            }
        }

        private IEnumerator InvincibilityRoutine()
        {
            isInvincible = true;
            float elapsed = 0f;
            float flashInterval = 0.08f;

            while (elapsed < invincibilityDuration)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 0.5f);
                }
                yield return new WaitForSeconds(flashInterval);
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = Color.white;
                }
                yield return new WaitForSeconds(flashInterval);
                elapsed += flashInterval * 2;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
            isInvincible = false;
        }

        private IEnumerator FlashEffect(Color color, float duration)
        {
            if (spriteRenderer != null) spriteRenderer.color = color;
            yield return new WaitForSeconds(duration);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }

        private void Die()
        {
            if (isDead) return;
            isDead = true;
            stats.currentHealth = 0f;
            SoundManager.Instance?.PlaySound(SoundType.PlayerDie);

            if (animator != null)
            {
                animator.SetBool("Dead", true);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.4f, 0.4f, 0.4f, 0.7f);
            }

            if (stats != null && stats.isCompanion)
            {
                // KOL gục được roster giữ lại (tắt object) để menu ESC có thể hồi sinh.
                // Dùng Ensure để KOL không bị xoá vĩnh viễn khi danh sách chưa kịp tạo.
                var roster = CompanionRoster.Ensure();
                if (roster != null && roster.NotifyDowned(this)) return;
                Destroy(gameObject);
                return;
            }

            GameManager.Instance?.TriggerGameOver("GAME OVER\n(Hero fallen in Dungeon Floor 1-1)");
        }

        /// <summary>Hồi sinh KOL sau khi trả phí. Trả về lượng máu được hồi.</summary>
        public void Revive(float health)
        {
            isDead = false;
            isInvincible = false;

            if (stats != null)
            {
                stats.currentHealth = Mathf.Clamp(health, 1f, stats.maxHealth);
                stats.currentShield = Mathf.Max(0f, stats.currentShield);
                stats.Heal(0f);
            }

            if (animator != null) animator.SetBool("Dead", false);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }
    }
}