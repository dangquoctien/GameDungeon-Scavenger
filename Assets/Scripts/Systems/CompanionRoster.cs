using System;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.UI;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Danh sách KOL đã thuê trong ca làm việc: giá thuê theo chỉ số, giá hồi sinh "cắt cổ",
    /// trạng thái gục ngã và thao tác hồi sinh từ menu ESC.
    /// KOL gục không bị xoá khỏi scene mà chỉ bị tắt đi, nhờ vậy hồi sinh được đúng người.
    /// </summary>
    [DisallowMultipleComponent]
    public class CompanionRoster : MonoBehaviour
    {
        public class Entry
        {
            public string displayName;
            public PlayerStats stats;
            public PlayerHealth health;
            public PlayerController controller;
            public int hirePrice;
            public int revivePrice;
            public bool downed;

            public int RevivePrice => revivePrice > 0 ? revivePrice : Mathf.RoundToInt(hirePrice * 2.5f);
            public bool IsAlive => stats != null && stats.currentHealth > 0f;
        }

        public static CompanionRoster Instance { get; private set; }

        [Tooltip("Phí mở hòm tuyển KOL.")]
        public int chestOpenFee = 25;
        [Tooltip("Giá hồi sinh bằng bội số giá thuê.")]
        public float revivePriceMultiplier = 2.5f;
        [Tooltip("Tỉ lệ máu được hồi khi trả tiền hồi sinh.")]
        [Range(0.2f, 1f)] public float reviveHealthRatio = 0.6f;

        readonly List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;
        public event Action Changed;

        public static CompanionRoster Ensure()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<CompanionRoster>();
            if (existing != null) { Instance = existing; return Instance; }
            var go = new GameObject("CompanionRoster");
            Instance = go.AddComponent<CompanionRoster>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            SeedExistingCompanions();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void SeedExistingCompanions()
        {
            var all = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var stats = all[i];
                if (stats == null || !stats.isCompanion) continue;
                if (Find(stats) != null) continue;
                Register(stats.gameObject, HirePrice(stats));
            }
        }

        /// <summary>Giá thuê một KOL, tính từ chỉ số hiện có của chính KOL đó.</summary>
        public int HirePrice(PlayerStats stats)
        {
            if (stats == null) return 50;
            float raw = 20f
                        + stats.maxHealth * 4f
                        + stats.maxShield * 3f
                        + stats.maxEnergy * 0.08f
                        + stats.meleeDamage * 2f;
            return Mathf.RoundToInt(raw / 5f) * 5;
        }

        public bool TryPay(int amount)
        {
            var wallet = PlayerStats.Instance;
            if (wallet == null || amount <= 0) return amount <= 0;
            if (wallet.coins < amount)
            {
                FloatingText.Create(wallet.transform.position + Vector3.up * 1.2f,
                    $"THIẾU {amount - wallet.coins} VÀNG LƯƠNG", new Color(1f, 0.45f, 0.35f));
                return false;
            }
            wallet.AddCoins(-amount);
            return true;
        }

        public void Register(GameObject companion, int paidPrice)
        {
            if (companion == null) return;
            var stats = companion.GetComponent<PlayerStats>();
            if (stats == null) return;

            var existing = Find(stats);
            if (existing != null)
            {
                existing.downed = false;
                Changed?.Invoke();
                return;
            }

            var entry = new Entry
            {
                displayName = CleanName(companion.name),
                stats = stats,
                health = companion.GetComponent<PlayerHealth>(),
                controller = companion.GetComponent<PlayerController>(),
                hirePrice = paidPrice > 0 ? paidPrice : HirePrice(stats),
                downed = false
            };
            entry.revivePrice = Mathf.RoundToInt(entry.hirePrice * Mathf.Max(1f, revivePriceMultiplier));
            entries.Add(entry);
            CompanionAlertMarker.Ensure(companion);
            Changed?.Invoke();
        }

        /// <summary>Gọi từ PlayerHealth khi KOL gục. Trả về true nếu roster đã giữ xác thay vì xoá.</summary>
        public bool NotifyDowned(PlayerHealth health)
        {
            if (health == null) return false;
            var stats = health.GetComponent<PlayerStats>();
            if (stats == null) return false;

            var entry = Find(stats);
            if (entry == null)
            {
                Register(health.gameObject, HirePrice(stats));
                entry = Find(stats);
            }
            if (entry == null) return false;

            entry.downed = true;
            entry.health = health;
            entry.controller = health.GetComponent<PlayerController>();
            health.gameObject.SetActive(false);
            Changed?.Invoke();
            return true;
        }

        public bool TryRevive(Entry entry)
        {
            if (entry == null || entry.stats == null) return false;
            if (!entry.downed && entry.stats.currentHealth > 0f) return false;

            int price = entry.RevivePrice;
            if (!TryPay(price)) return false;

            entry.downed = false;
            entry.stats.gameObject.SetActive(true);
            entry.stats.transform.position = RespawnPoint(entry.stats.transform.position);

            var health = entry.stats.GetComponent<PlayerHealth>();
            if (health != null) health.Revive(entry.stats.maxHealth * reviveHealthRatio);

            var manager = CompanionControlManager.Instance;
            if (manager != null) manager.RegisterCompanion(entry.stats.gameObject);

            FloatingText.Create(entry.stats.transform.position + Vector3.up * 1.2f,
                $"{entry.displayName} TRỞ LẠI", new Color(0.55f, 1f, 0.7f));
            Changed?.Invoke();
            return true;
        }

        Vector3 RespawnPoint(Vector3 fallback)
        {
            var main = PlayerStats.Instance;
            if (main == null || main.transform == null) return fallback;
            Vector2 side = (Vector2)main.transform.position + Vector2.right * 1.2f;
            return side;
        }

        public Entry Find(PlayerStats stats)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].stats == stats) return entries[i];
            return null;
        }

        public bool IsDowned(PlayerController controller)
        {
            if (controller == null) return false;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].controller == controller && entries[i].downed) return true;
            return false;
        }

        static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "KOL";
            string value = raw.Replace("(Clone)", string.Empty).Replace("PF_Player_", string.Empty).Replace("PF_", string.Empty);
            return value.Trim().ToUpperInvariant();
        }
    }
}
