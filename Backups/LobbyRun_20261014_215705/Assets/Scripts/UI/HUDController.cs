using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Soul Knight Stats UI")]
        public Image healthBarFill;
        public Text healthText;

        public Image shieldBarFill;
        public Text shieldText;

        public Image energyBarFill;
        public Text energyText;

        public Text coinCountText;

        [Header("Skill / Dash UI")]
        public Image dashCooldownFill;
        public Button dashButton;

        [Header("Weapon UI")]
        public Image weaponIcon;
        public Text weaponNameText;
        public Text weaponDmgText;
        public Text weaponEnergyCostText;
        public Button switchWeaponButton;
        public Button attackButton;

        [Header("Pause & Map UI")]
        public Button pauseButton;
        public GameObject pausePanel;

        [Header("Floor Info")]
        public Text floorInfoText;

        [Header("References")]
        public PlayerStats player;
        public PlayerDash playerDash;
        public SoulKnightWeapon playerWeapon;

        private void Start()
        {
            if (player == null) player = Object.FindAnyObjectByType<PlayerStats>();
            if (playerDash == null) playerDash = Object.FindAnyObjectByType<PlayerDash>();
            if (playerWeapon == null) playerWeapon = Object.FindAnyObjectByType<SoulKnightWeapon>();

            if (player != null)
            {
                player.OnHealthChanged += UpdateHealth;
                player.OnShieldChanged += UpdateShield;
                player.OnEnergyChanged += UpdateEnergy;
                player.OnCoinsChanged += UpdateCoins;

                UpdateHealth(player.currentHealth, player.maxHealth);
                UpdateShield(player.currentShield, player.maxShield);
                UpdateEnergy(player.currentEnergy, player.maxEnergy);
                UpdateCoins(player.coins);
            }

            if (playerWeapon != null)
            {
                playerWeapon.OnWeaponChanged += UpdateWeaponDisplay;
                if (playerWeapon.CurrentWeapon != null)
                {
                    UpdateWeaponDisplay(playerWeapon.CurrentWeapon);
                }
            }

            if (dashButton != null && playerDash != null)
            {
                dashButton.onClick.AddListener(() => playerDash.TryDash());
            }

            if (switchWeaponButton != null && playerWeapon != null)
            {
                switchWeaponButton.onClick.AddListener(() => playerWeapon.SwitchWeapon());
            }

            if (attackButton != null && playerWeapon != null && attackButton.GetComponent<WeaponAttackInput>() == null)
            {
                attackButton.onClick.AddListener(() => playerWeapon.TryAttack());
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(() => TogglePause());
            }

            if (floorInfoText != null)
            {
                floorInfoText.text = "1-1 (Dungeon)";
            }
        }

        private void Update()
        {
            if (playerDash != null && dashCooldownFill != null)
            {
                if (player != null && player.dashCooldown > 0f)
                {
                    dashCooldownFill.fillAmount = playerDash.CooldownRemaining / player.dashCooldown;
                }
            }
        }

        public void UpdateHealth(float current, float max)
        {
            if (healthBarFill != null) healthBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateShield(float current, float max)
        {
            if (shieldBarFill != null) shieldBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (shieldText != null) shieldText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateEnergy(float current, float max)
        {
            if (energyBarFill != null) energyBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (energyText != null) energyText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateCoins(int count)
        {
            if (coinCountText != null) coinCountText.text = $"{count}";
        }

        public void UpdateWeaponDisplay(WeaponData weapon)
        {
            if (weapon == null) return;

            if (weaponNameText != null) weaponNameText.text = weapon.weaponName.ToUpper();
            if (weaponDmgText != null) weaponDmgText.text = $"DMG: {weapon.damage:F0}";
            if (weaponEnergyCostText != null) weaponEnergyCostText.text = $"COST: {weapon.energyCost:F0}";

            if (weaponIcon != null)
            {
                if (weapon.weaponSprite != null)
                {
                    weaponIcon.sprite = weapon.weaponSprite;
                    weaponIcon.color = Color.white;
                }
                else
                {
                    weaponIcon.color = weapon.bulletColor;
                }
            }
        }

        public void TogglePause()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
            else if (pausePanel != null)
            {
                bool active = !pausePanel.activeSelf;
                pausePanel.SetActive(active);
                Time.timeScale = active ? 0f : 1f;
            }
        }
    }
}