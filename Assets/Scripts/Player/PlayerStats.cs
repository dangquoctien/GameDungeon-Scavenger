using System;
using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }
        [Tooltip("True for recruited AI allies; they do not replace the main player singleton.")]
        public bool isCompanion;
        [Header("Soul Knight Core Stats")]
        public float maxHealth = 6f;
        public float currentHealth;
        
        public float maxShield = 5f;
        public float currentShield;
        public float shieldRegenDelay = 4.0f;
        public float shieldRegenRate = 1.5f; // Shield points restored per second
        private float timeSinceLastDamage = 0f;

        public float maxEnergy = 200f;
        public float currentEnergy;

        [Header("Movement")]
        public float moveSpeed = 5.5f;
        public float speedMultiplier = 1f;

        [Header("Dash / Skill")]
        public float dashSpeed = 16f;
        public float dashDuration = 0.2f;
        public float dashCooldown = 1.5f;

        [Header("Combat Stats")]
        public float meleeDamage = 8f;
        public float rangedDamage = 4f;
        public float attackSpeedMultiplier = 1f;
        public float critChance = 0.15f;
        public float critMultiplier = 2.0f;
        public float solventCost = 1f;

        [Header("Coins / Pickups")]
        public int coins = 0;
        public int crystals { get => coins; set => coins = value; }
        public float kpiScore = 0f;
        public float targetKpi = 100f;
        public int cleanedWasteCount = 0;
        public bool hasSecretUsb = false;

        // Buffs / Roguelite Modifiers
        public float damageMultiplier = 1f;
        public float vacuumRadius = 3.5f;
        public bool hasAcidSolvent = false;
        public bool hasMicroShield = true;
        public float shieldCooldown = 10f;
        public float currentShieldTimer = 0f;
        public bool isShieldReady = true;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnShieldChanged;
        public event Action<float, float> OnEnergyChanged;
        public event Action<int> OnCoinsChanged;
        public event Action<int> OnCrystalsChanged;
        public event Action<float, float> OnKpiChanged;
        public event Action<string> OnKpiGradeChanged;

        private void Awake()
        {
            // Keep the first live player as the main-player singleton. Recruited allies must never replace it.
            if (Instance == null || !Instance) Instance = this;
            currentHealth = maxHealth;
            currentShield = maxShield;
            currentEnergy = maxEnergy;
            timeSinceLastDamage = shieldRegenDelay;
            // Ví tinh thể dùng chung giữa các ca: vào map là mang theo số đã tích lũy.
            if (!isCompanion) coins = RunSession.CrystalBank;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // Shield auto-regeneration mechanic (Soul Knight feature: shield recharges after delay)
            timeSinceLastDamage += Time.deltaTime;
            if (timeSinceLastDamage >= shieldRegenDelay && currentShield < maxShield)
            {
                currentShield = Mathf.Min(maxShield, currentShield + shieldRegenRate * Time.deltaTime);
                OnShieldChanged?.Invoke(currentShield, maxShield);
            }
        }

        public void NotifyDamageTaken()
        {
            timeSinceLastDamage = 0f;
        }

        public bool ConsumeEnergy(float amount)
        {
            if (currentEnergy >= amount)
            {
                currentEnergy -= amount;
                OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
                return true;
            }
            return false;
        }

        public void RestoreEnergy(float amount)
        {
            currentEnergy = Mathf.Min(maxEnergy, currentEnergy + amount);
            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }

        public void RestoreShieldWithoutDelay(float amount)
        {
            RestoreShield(amount);
            timeSinceLastDamage = shieldRegenDelay;
        }

        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void RestoreShield(float amount)
        {
            currentShield = Mathf.Min(maxShield, currentShield + amount);
            OnShieldChanged?.Invoke(currentShield, maxShield);
        }

        public void AddCoins(int amount)
        {
            coins = Mathf.Max(0, coins + amount);
            if (!isCompanion)
            {
                RunSession.CrystalBank = coins;
                if (amount > 0 && !RunSession.InLobby) RunSession.RunEarnedCrystals += amount;
            }
            OnCoinsChanged?.Invoke(coins);
            OnCrystalsChanged?.Invoke(coins);
        }

        public void AddCrystals(int amount)
        {
            AddCoins(amount);
        }

        public void AddKpi(float points)
        {
            kpiScore += points;
            cleanedWasteCount++;
            OnKpiChanged?.Invoke(kpiScore, targetKpi);
            OnKpiGradeChanged?.Invoke(GetKpiGrade());
        }

        public string GetKpiGrade()
        {
            return $"FLOOR 1-1 | SCORE: {Mathf.RoundToInt(kpiScore)}";
        }
    }
}
