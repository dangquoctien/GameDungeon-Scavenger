using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    /// <summary>
    /// Ba kỹ năng riêng của nhân viên dọn dẹp:
    /// 1. Hồi máu cho KOL đang được chỉ định, hoặc tự hồi với hiệu ứng chỉ 30%.
    /// 2. Dây kéo một KOL về sát bên mình, dùng để cứu người yếu máu hoặc kéo vệ sĩ về chắn.
    /// 3. Buff tốc chạy cho mình hoặc cho KOL đang chỉ định.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats), typeof(PlayerController))]
    public class ScavengerSkills : MonoBehaviour
    {
        [Header("1. Hồi máu")]
        public KeyCode healKey = KeyCode.Alpha1;
        public float healAmount = 4f;
        [Range(0f, 1f)] public float selfHealScale = 0.3f;
        public float healCooldown = 12f;
        public float healRange = 8f;

        [Header("2. Dây kéo")]
        public KeyCode tetherKey = KeyCode.Alpha2;
        public float tetherCooldown = 9f;
        public float tetherRange = 12f;

        [Header("3. Buff tốc chạy")]
        public KeyCode buffKey = KeyCode.Alpha3;
        public float buffMultiplier = 1.4f;
        public float buffDuration = 6f;
        public float buffCooldown = 14f;

        [Header("Mana (energy) cost")]
        public float healManaCost = 25f;
        public float tetherManaCost = 20f;
        public float buffManaCost = 30f;

        [Header("Chỉ định KOL")]
        public KeyCode cycleTargetKey = KeyCode.V;
        public float designateRange = 9f;

        PlayerStats stats;
        PlayerController controller;
        PlayerHealth health;
        CharacterLoadout loadout;

        float healReady;
        float tetherReady;
        float buffReady;
        PlayerStats designated;

        float baseHealAmount;
        float baseHealCooldown;
        float baseTetherCooldown;
        float baseBuffMultiplier;
        float baseBuffDuration;
        float baseBuffCooldown;

        public PlayerStats DesignatedAlly => designated;
        public float HealReadyIn => Mathf.Max(0f, healReady - Time.time);
        public float TetherReadyIn => Mathf.Max(0f, tetherReady - Time.time);
        public float BuffReadyIn => Mathf.Max(0f, buffReady - Time.time);

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            loadout = GetComponent<CharacterLoadout>();

            baseHealAmount = healAmount;
            baseHealCooldown = healCooldown;
            baseTetherCooldown = tetherCooldown;
            baseBuffMultiplier = buffMultiplier;
            baseBuffDuration = buffDuration;
            baseBuffCooldown = buffCooldown;
        }

        /// <summary>
        /// Áp dụng nâng cấp vĩnh viễn cho bộ kỹ năng. Luôn tính lại từ giá trị gốc để
        /// gọi nhiều lần (đổi nhân vật trong Lobby) không cộng dồn sai.
        /// </summary>
        public void ApplyUpgrades(int healRank, int tetherRank, int buffRank, int cooldownRank)
        {
            healRank = Mathf.Clamp(healRank, 0, 5);
            tetherRank = Mathf.Clamp(tetherRank, 0, 5);
            buffRank = Mathf.Clamp(buffRank, 0, 5);
            cooldownRank = Mathf.Clamp(cooldownRank, 0, 5);

            healAmount = baseHealAmount + healRank * 1f;
            healCooldown = baseHealCooldown * Mathf.Pow(0.92f, cooldownRank);
            tetherCooldown = baseTetherCooldown * Mathf.Pow(0.92f, tetherRank) * Mathf.Pow(0.92f, cooldownRank);
            buffDuration = baseBuffDuration + buffRank * 1f;
            buffMultiplier = baseBuffMultiplier + buffRank * 0.03f;
            buffCooldown = baseBuffCooldown * Mathf.Pow(0.92f, cooldownRank);
        }

        bool CanAct()
        {
            if (stats == null || stats.isCompanion) return false;
            if (loadout != null && !MinerAppearance.IsMiner(loadout.character)) return false;
            if (health != null && health.IsDead) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
            return CompanionControlManager.IsPlayerControlled(controller);
        }

        void Update()
        {
            if (!CanAct()) return;

            RefreshDesignation();

            if (ScavengerInput.GetKeyDown(cycleTargetKey)) CycleDesignation();
            if (ScavengerInput.GetKeyDown(healKey)) TryHeal();
            if (ScavengerInput.GetKeyDown(tetherKey)) TryTether();
            if (ScavengerInput.GetKeyDown(buffKey)) TryBuff();
        }

        void RefreshDesignation()
        {
            if (designated != null && !designated.isCompanion) designated = null;
            if (designated != null && designated.currentHealth <= 0f) designated = null;
            if (designated != null &&
                Vector2.Distance(transform.position, designated.transform.position) > designateRange) designated = null;
            if (designated == null) designated = FindNearestCompanion(designateRange);
        }

        void CycleDesignation()
        {
            var allies = LivingCompanions();
            if (allies.Count == 0)
            {
                FloatingText.Create(transform.position + Vector3.up, "NO KOL HIRED", Color.gray);
                return;
            }

            int index = designated != null ? allies.IndexOf(designated) : -1;
            designated = allies[(index + 1) % allies.Count];
            FloatingText.Create(designated.transform.position + Vector3.up * 1.2f,
                "TARGETING", new Color(0.6f, 0.95f, 1f));
        }

        public bool TryHeal()
        {
            if (Time.time < healReady) return false;
            if (stats == null) return false;
            if (healManaCost > 0f && !stats.ConsumeEnergy(healManaCost))
            {
                FloatingText.Create(transform.position + Vector3.up, "NOT ENOUGH ENERGY", Color.gray);
                return false;
            }

            var target = ResolveTarget(healRange, injuredOnly: true);
            if (target != null)
            {
                target.Heal(healAmount);
                CombatVfx.Burst(target.transform.position + Vector3.up * 0.6f,
                    new Color(0.45f, 1f, 0.55f), 12, 1.4f, 0.12f);
                FloatingText.Create(target.transform.position + Vector3.up * 1.1f,
                    $"+{healAmount:0.#} HP", new Color(0.45f, 1f, 0.55f));
            }
            else
            {
                float selfHeal = healAmount * Mathf.Clamp01(selfHealScale);
                stats.Heal(selfHeal);
                CombatVfx.Burst(transform.position + Vector3.up * 0.6f,
                    new Color(0.45f, 1f, 0.55f), 10, 1.2f, 0.12f);
                FloatingText.Create(transform.position + Vector3.up * 1.1f,
                    $"+{selfHeal:0.#} HP (30% SELF-HEAL)", new Color(0.45f, 1f, 0.55f));
            }

            healReady = Time.time + healCooldown;
            SoundManager.Instance?.PlaySound(SoundType.PickupHealth);
            return true;
        }

        public bool TryTether()
        {
            if (Time.time < tetherReady) return false;
            if (stats == null) return false;
            if (tetherManaCost > 0f && stats != null && !stats.ConsumeEnergy(tetherManaCost))
            {
                FloatingText.Create(transform.position + Vector3.up, "NOT ENOUGH ENERGY", Color.gray);
                return false;
            }

            var target = ResolveTarget(tetherRange, injuredOnly: false);
            if (target == null)
            {
                FloatingText.Create(transform.position + Vector3.up, "NO KOL IN RANGE", Color.gray);
                return false;
            }

            DrawRope(transform.position + Vector3.up * 0.4f, target.transform.position + Vector3.up * 0.4f);

            Vector2 facing = controller != null ? controller.FacingDirection : Vector2.right;
            Vector2 side = (Vector2)transform.position - facing.normalized * 1.1f;
            target.transform.position = side;

            var rb = target.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            var targetController = target.GetComponent<PlayerController>();
            if (targetController != null && targetController != controller) targetController.ClearMovementInput();

            CombatVfx.Burst(side, new Color(0.85f, 0.9f, 1f), 10, 1.4f, 0.12f);
            FloatingText.Create(side + Vector2.up * 0.8f, "PULLED BACK", new Color(0.9f, 0.95f, 1f));
            tetherReady = Time.time + tetherCooldown;
            SoundManager.Instance?.PlaySound(SoundType.Skill);
            return true;
        }

        public bool TryBuff()
        {
            if (Time.time < buffReady) return false;
            if (stats == null) return false;
            if (buffManaCost > 0f && stats != null && !stats.ConsumeEnergy(buffManaCost))
            {
                FloatingText.Create(transform.position + Vector3.up, "NOT ENOUGH ENERGY", Color.gray);
                return false;
            }

            var target = ResolveTarget(healRange, injuredOnly: false);
            if (target == null) target = stats;
            if (target == null) return false;

            var buff = target.GetComponent<TimedSpeedBuff>();
            if (buff == null) buff = target.gameObject.AddComponent<TimedSpeedBuff>();
            buff.Begin(buffMultiplier, buffDuration);

            CombatVfx.Burst(target.transform.position + Vector3.up * 0.6f,
                new Color(1f, 0.86f, 0.35f), 14, 1.5f, 0.14f);
            FloatingText.Create(target.transform.position + Vector3.up * 1.2f,
                "SPEED BOOST", new Color(1f, 0.9f, 0.35f));
            buffReady = Time.time + buffCooldown;
            SoundManager.Instance?.PlaySound(SoundType.Skill);
            return true;
        }

        PlayerStats ResolveTarget(float range, bool injuredOnly)
        {
            if (designated != null && IsUsable(designated, range, injuredOnly)) return designated;
            return FindNearestCompanion(range, injuredOnly);
        }

        bool IsUsable(PlayerStats ally, float range, bool injuredOnly)
        {
            if (ally == null || ally == stats) return false;
            if (ally.currentHealth <= 0f) return false;
            if (injuredOnly && ally.currentHealth >= ally.maxHealth) return false;
            return Vector2.Distance(transform.position, ally.transform.position) <= range;
        }

        PlayerStats FindNearestCompanion(float range, bool injuredOnly = false)
        {
            PlayerStats best = null;
            float bestDistance = range;
            var allies = LivingCompanions();
            for (int i = 0; i < allies.Count; i++)
            {
                var ally = allies[i];
                if (injuredOnly && ally.currentHealth >= ally.maxHealth) continue;
                float distance = Vector2.Distance(transform.position, ally.transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = ally;
            }
            return best;
        }

        void DrawRope(Vector3 from, Vector3 to)
        {
            var go = new GameObject("TetherRope");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = 0.08f;
            line.endWidth = 0.05f;
            line.startColor = new Color(0.85f, 0.92f, 1f, 1f);
            line.endColor = new Color(0.65f, 0.85f, 1f, 0.9f);
            line.sortingOrder = 30;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) line.sharedMaterial = sr.sharedMaterial;
            Destroy(go, 0.22f);
        }

        List<PlayerStats> LivingCompanions()
        {
            var result = new List<PlayerStats>();
            var all = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate == null || !candidate.isCompanion) continue;
                if (candidate.currentHealth <= 0f) continue;
                result.Add(candidate);
            }
            return result;
        }
    }
}
