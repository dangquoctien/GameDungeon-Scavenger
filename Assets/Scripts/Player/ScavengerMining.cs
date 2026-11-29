using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;
using DungeonCleaner.UI;

namespace DungeonCleaner.Player
{
    /// <summary>
    /// Cơ chế của nhân viên dọn dẹp: đi lén bằng Shift, chạy khi nhả Shift nhưng tốn sức,
    /// giữ J để đào mỏ khoáng năng lượng. Mọi tiếng động dồn vào NoiseMeter;
    /// vượt ngưỡng thì quái trong bán kính kéo tới chỗ gây ồn.
    /// Nhân vật chính không gây sát thương: vũ khí và chiêu đánh bị tắt, việc đánh do KOL lo.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats), typeof(PlayerController))]
    public class ScavengerMining : MonoBehaviour
    {
        [Header("Đi lén và chạy")]
        [Tooltip("Giữ phím này để đi chậm, không tạo tiếng ồn.")]
        public KeyCode sneakKey = KeyCode.LeftShift;
        [Range(0.1f, 1f)] public float sneakSpeedScale = 0.45f;
        [Tooltip("Số giây chạy liên tục khi chưa nâng cấp sức bền.")]
        public float baseStamina = 4f;
        [Tooltip("Sức bền cộng thêm từ nâng cấp trong ca.")]
        public float bonusStamina;
        public float staminaRegenPerSecond = 0.6f;
        [Range(0.1f, 1f)] public float exhaustedRecoverRatio = 0.4f;
        [Tooltip("Mức ồn cộng mỗi giây khi chạy bộ.")]
        public float runNoisePerSecond = 0.045f;

        [Header("Đào quặng")]
        public KeyCode mineKey = KeyCode.J;
        public float miningRadius = 1.7f;
        [Tooltip("Giữ J: thời gian giữa hai nhát đào.")]
        public float holdHitInterval = 0.3f;

        [Header("Vai trò")]
        [Tooltip("Bật: tắt vũ khí và chiêu sát thương của nhân vật chính, đúng thiết kế lén lút.")]
        public bool cannotDamageEnemies = true;

        [Header("Tự động khi AI điều khiển")]
        [Tooltip("Khi người chơi chuyển sang điều khiển KOL (Tab), thợ mỏ tự đi tìm và đào tinh thể.")]
        public bool autoMineWhenAIControlled = true;
        [Tooltip("Khoảng cách đứng đào khi tự động.")]
        public float autoMineRange = 1.3f;
        [Tooltip("Bán kính tìm mỏ khi tự động đào.")]
        public float autoMineSearchRadius = 45f;
        [Tooltip("Có quái sống trong bán kính này thì bỏ đào và chạy né.")]
        public float dangerRadius = 6.5f;
        [Tooltip("Sạch quái liên tục bao nhiêu giây thì quay lại tìm tinh thể.")]
        public float calmDuration = 1.5f;
        [Tooltip("Hệ số tốc độ khi chạy né quái.")]
        public float fleeSpeedScale = 1.2f;

        [Header("Âm thanh")]
        public bool switchMusicWhileMining = true;

        PlayerStats stats;
        PlayerController controller;
        SoulKnightWeapon weapon;
        CharacterSkill skill;
        PlayerHealth health;
        CharacterLoadout loadout;

        float stamina;
        bool exhausted;
        bool mining;
        EnergyCrystalNode node;
        float nextHitTime;
        bool miningMusicOn;
        float musicReturnAt;

        CompanionCombatAI combatAI;
        readonly List<RaycastHit2D> probeHits = new List<RaycastHit2D>(8);
        ContactFilter2D probeFilter;
        bool autoPilot;
        bool fleeing;
        float calmTimer;
        float fleeCommitUntil;
        float stuckTimer;
        Vector2 lastAutoPosition;
        Vector2 autoAvoidBias;
        float autoAvoidUntil;

        public float MaxStamina => baseStamina + RunSession.StaminaBonus + bonusStamina;
        public float Stamina01 => MaxStamina <= 0f ? 0f : Mathf.Clamp01(stamina / MaxStamina);
        public bool IsExhausted => exhausted;
        public bool IsSneaking { get; private set; }
        public bool IsMining => mining;
        public bool AutoPilotActive => autoPilot;
        public bool IsFleeing => fleeing;
        public EnergyCrystalNode CurrentNode => node;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            weapon = GetComponent<SoulKnightWeapon>();
            skill = GetComponent<CharacterSkill>();
            health = GetComponent<PlayerHealth>();
            loadout = GetComponent<CharacterLoadout>();
            combatAI = GetComponent<CompanionCombatAI>();
            probeFilter = new ContactFilter2D();
            probeFilter.useTriggers = false;
            stamina = MaxStamina;
        }

        void Start()
        {
            // Chạy ở Start để KOL vừa được tuyển kịp nhận cờ isCompanion trước khi tắt vũ khí.
            ApplyScavengerRole();
        }

        void OnEnable()
        {
            NoiseMeter.AlarmRaised += OnAlarm;
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (health == null) health = GetComponent<PlayerHealth>();
            if (health != null) health.Damaged += OnDamaged;
            if (stats != null && !stats.isCompanion) NoiseMeter.Reset();
        }

        void OnDisable()
        {
            NoiseMeter.AlarmRaised -= OnAlarm;
            if (health != null) health.Damaged -= OnDamaged;
            StopAutoPilot();
            StopMining();
            if (controller != null)
            {
                controller.MovementLocked = false;
                controller.SpeedMultiplierOverride = 1f;
            }
        }

        bool IsMinerMain()
        {
            return stats != null && !stats.isCompanion &&
                   (loadout == null || MinerAppearance.IsMiner(loadout.character));
        }

        void ApplyScavengerRole()
        {
            if (stats == null || stats.isCompanion) return;
            if (!cannotDamageEnemies || !IsMinerMain())
            {
                EnableHeroRole();
                return;
            }
            if (weapon != null) weapon.enabled = false;
            // Không tắt hẳn CharacterSkill: tắt component làm đồng hồ chiêu và trạng thái bất tử đứng im,
            // hỏng AI của KOL khi nhân vật chính bị AI điều khiển (Tab).
            if (skill != null) skill.activationBlocked = true;
        }

        void EnableHeroRole()
        {
            if (weapon != null && !weapon.enabled) weapon.enabled = true;
            if (skill != null && skill.activationBlocked) skill.activationBlocked = false;
        }

        bool CanAct()
        {
            if (health != null && health.IsDead) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
            return Time.timeScale > 0f;
        }

        void Update()
        {
            if (stats == null || stats.isCompanion) return;

            // Nếu người chơi đổi nhân vật chính sang một KOL có vũ khí, trả lại
            // quyền tấn công thay vì giữ cơ chế thợ mỏ trên nhân vật đó.
            if (!IsMinerMain())
            {
                EnableHeroRole();
                StopAutoPilot();
                StopMining();
                IsSneaking = false;
                if (controller != null)
                {
                    controller.MovementLocked = false;
                    controller.SpeedMultiplierOverride = 1f;
                }
                return;
            }

            if (RunSession.InLobby)
            {
                StopAutoPilot();
                StopMining();
                if (controller != null)
                {
                    controller.MovementLocked = false;
                    controller.SpeedMultiplierOverride = 1f;
                }
                return;
            }

            if (!CanAct())
            {
                IsSneaking = false;
                StopAutoPilot();
                StopMining();
                if (controller != null)
                {
                    controller.MovementLocked = false;
                    controller.SpeedMultiplierOverride = 1f;
                }
                return;
            }

            // Người chơi đang điều khiển KOL: thợ mỏ tự đi đào tinh thể và tự né quái.
            if (!CompanionControlManager.IsPlayerControlled(controller))
            {
                RunAutoPilot(Time.deltaTime);
                return;
            }

            StopAutoPilot();

            float dt = Time.deltaTime;
            bool sneak = ScavengerInput.GetKey(sneakKey);
            bool moving = controller.MoveInput.sqrMagnitude > 0.05f;
            IsSneaking = sneak;

            UpdateStamina(dt, sneak, moving);
            ScavengerHud.Ensure().SetStamina(Stamina01, exhausted);

            controller.MovementLocked = exhausted || mining;
            controller.SpeedMultiplierOverride = sneak ? sneakSpeedScale : 1f;

            if (!sneak && moving && !exhausted)
                NoiseMeter.Add(runNoisePerSecond * dt, transform.position);

            if (ScavengerInput.GetKey(mineKey) && !exhausted) MineStep();
            else StopMining();

            if (miningMusicOn && !mining && Time.time >= musicReturnAt && !RunSession.InLobby)
            {
                miningMusicOn = false;
                SoundManager.Instance?.PlayMusic(MusicTheme.Dungeon);
            }

            NoiseMeter.Tick(dt);
        }

        void UpdateStamina(float dt, bool sneak, bool moving)
        {
            if (exhausted)
            {
                stamina = Mathf.Min(MaxStamina, stamina + staminaRegenPerSecond * 0.55f * dt);
                if (stamina >= MaxStamina * exhaustedRecoverRatio)
                {
                    exhausted = false;
                    SoundManager.Instance?.PlaySound(SoundType.Skill, 0.05f);
                }
                return;
            }

            bool running = !sneak && moving && !mining;
            if (running)
            {
                stamina -= dt;
                if (stamina <= 0f)
                {
                    stamina = 0f;
                    exhausted = true;
                    StopMining();
                    FloatingText.Create(transform.position + Vector3.up * 1.1f, "EXHAUSTED!", new Color(1f, 0.72f, 0.25f));
                    SoundManager.Instance?.PlaySound(SoundType.Exhausted);
                }
            }
            else
            {
                stamina = Mathf.Min(MaxStamina, stamina + staminaRegenPerSecond * dt);
            }
        }

        void MineStep()
        {
            var target = FindNode();
            if (target == null)
            {
                StopMining();
                return;
            }

            if (!mining || node != target)
            {
                node = target;
                mining = true;
                nextHitTime = Time.time + 0.12f;
                ScavengerHud.Ensure().SetNoiseAnchor(node.transform, node.noiseBarOffset);
                if (switchMusicWhileMining && !RunSession.InLobby && !miningMusicOn)
                {
                    miningMusicOn = true;
                    SoundManager.Instance?.PlayMusic(MusicTheme.Mining);
                }
            }

            if (Time.time < nextHitTime) return;

            nextHitTime = Time.time + Mathf.Max(0.08f, holdHitInterval);
            if (node.Hit(stats)) node = null;
        }

        void StopMining()
        {
            if (!mining) return;
            mining = false;
            node = null;
            musicReturnAt = Time.time + 1.2f;
            ScavengerHud.Ensure().ClearNoiseAnchor();
        }

        EnergyCrystalNode FindNode()
        {
            EnergyCrystalNode best = null;
            float bestDistance = miningRadius;
            var list = EnergyCrystalNode.Active;
            for (int i = 0; i < list.Count; i++)
            {
                var candidate = list[i];
                if (candidate == null || candidate.Depleted) continue;
                float distance = Vector2.Distance(transform.position, candidate.transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        // ── Tự động đào khi AI điều khiển ─────────────────────────────────────────

        void RunAutoPilot(float dt)
        {
            if (!autoMineWhenAIControlled)
            {
                StopAutoPilot();
                return;
            }

            if (!autoPilot)
            {
                autoPilot = true;
                fleeing = false;
                calmTimer = 0f;
                stuckTimer = 0f;
                lastAutoPosition = transform.position;
                if (controller != null) controller.ClearMovementInput();
            }

            // AI không được phép hụt hơi: phải còn sức để chạy né quái.
            exhausted = false;
            stamina = Mathf.Min(MaxStamina, stamina + staminaRegenPerSecond * dt);
            IsSneaking = false;
            SuppressCombatAI();
            ScavengerHud.Ensure().SetStamina(Stamina01, false);
            NoiseMeter.Tick(dt);

            if (miningMusicOn && !mining && Time.time >= musicReturnAt)
            {
                miningMusicOn = false;
                SoundManager.Instance?.PlayMusic(MusicTheme.Dungeon);
            }

            bool threatNearby = HasThreatNearby(dangerRadius);
            if (threatNearby)
            {
                calmTimer = 0f;
                if (!fleeing) StartFlee();
            }
            else if (fleeing)
            {
                calmTimer += dt;
                if (calmTimer >= calmDuration) fleeing = false;
            }

            if (Time.time < fleeCommitUntil) fleeing = true;

            if (fleeing)
            {
                StopMining();
                controller.MovementLocked = false;
                controller.SpeedMultiplierOverride = fleeSpeedScale;
                controller.SetMovementInput(FleeDirection());
                return;
            }

            var target = PickAutoCrystal();
            if (target == null)
            {
                StopMining();
                FollowControlledActor();
                return;
            }

            Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
            float distance = toTarget.magnitude;
            controller.SpeedMultiplierOverride = 1f;

            if (distance > autoMineRange)
            {
                StopMining();
                controller.MovementLocked = false;
                Vector2 move = SteerTowards(toTarget);
                if (Time.time < autoAvoidUntil) move = (move + autoAvoidBias).normalized;
                controller.SetMovementInput(move);
                UpdateStuckTimer(dt, toTarget);
                return;
            }

            stuckTimer = 0f;
            controller.SetMovementInput(Vector2.zero);
            controller.MovementLocked = true;
            MineStep();
        }

        void StopAutoPilot()
        {
            if (!autoPilot) return;
            autoPilot = false;
            fleeing = false;
            calmTimer = 0f;
            stuckTimer = 0f;
            if (controller != null)
            {
                controller.ClearMovementInput();
                controller.MovementLocked = false;
                controller.SpeedMultiplierOverride = 1f;
            }
            StopMining();
        }

        void SuppressCombatAI()
        {
            if (combatAI == null) combatAI = GetComponent<CompanionCombatAI>();
            if (combatAI != null && combatAI.enabled) combatAI.enabled = false;
        }

        void OnDamaged(float amount)
        {
            if (!autoPilot || stats == null || stats.isCompanion) return;
            StartFlee();
        }

        void StartFlee()
        {
            fleeing = true;
            calmTimer = 0f;
            fleeCommitUntil = Time.time + 0.8f;
            StopMining();
            if (controller != null) controller.MovementLocked = false;
        }

        bool HasThreatNearby(float radius)
        {
            var enemies = EnemyBase.ActiveEnemies;
            float sqrRadius = radius * radius;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                if (((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude <= sqrRadius)
                    return true;
            }
            return false;
        }

        EnergyCrystalNode PickAutoCrystal()
        {
            EnergyCrystalNode best = null;
            float bestDistance = autoMineSearchRadius;
            var list = EnergyCrystalNode.Active;
            for (int i = 0; i < list.Count; i++)
            {
                var candidate = list[i];
                if (candidate == null || candidate.Depleted) continue;
                float distance = Vector2.Distance(transform.position, candidate.transform.position);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        void FollowControlledActor()
        {
            var anchor = CompanionControlManager.Instance != null
                ? CompanionControlManager.Instance.GetAIAnchor(controller)
                : null;
            if (anchor == null)
            {
                controller.MovementLocked = false;
                controller.SpeedMultiplierOverride = 1f;
                controller.SetMovementInput(Vector2.zero);
                return;
            }

            Vector2 toAnchor = (Vector2)anchor.position - (Vector2)transform.position;
            if (toAnchor.magnitude <= 2.2f)
            {
                controller.MovementLocked = false;
                controller.SpeedMultiplierOverride = 1f;
                controller.SetMovementInput(Vector2.zero);
                return;
            }

            controller.MovementLocked = false;
            controller.SpeedMultiplierOverride = 1f;
            controller.SetMovementInput(SteerTowards(toAnchor));
        }

        Vector2 FleeDirection()
        {
            Vector2 position = transform.position;
            Vector2 away = Vector2.zero;
            var enemies = EnemyBase.ActiveEnemies;
            float sqrRange = dangerRadius * 1.5f * (dangerRadius * 1.5f);
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector2 delta = position - (Vector2)enemy.transform.position;
                float sqrDistance = delta.sqrMagnitude;
                if (sqrDistance > sqrRange) continue;
                float distance = Mathf.Max(0.4f, Mathf.Sqrt(sqrDistance));
                away += delta / (distance * distance);
            }

            if (away.sqrMagnitude < 0.0001f)
            {
                away = controller.FacingDirection.sqrMagnitude > 0.01f ? -controller.FacingDirection : Vector2.down;
            }
            away.Normalize();

            Vector2 probe = FindClearDirection(away);
            if (probe.sqrMagnitude > 0.01f) return probe;

            // Bị kẹt góc: trượt dọc theo hướng vuông góc với mối nguy gần nhất.
            return new Vector2(-away.y, away.x);
        }

        Vector2 SteerTowards(Vector2 toTarget)
        {
            if (toTarget.sqrMagnitude < 0.0001f) return Vector2.zero;
            Vector2 direction = toTarget.normalized;
            return FindClearDirection(direction);
        }

        Vector2 FindClearDirection(Vector2 direction)
        {
            if (IsPathClear(direction)) return direction;
            float[] offsets = { 35f, -35f, 65f, -65f, 95f, -95f };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 probe = Rotate(direction, offsets[i]);
                if (IsPathClear(probe)) return probe;
            }
            return direction;
        }

        static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }

        bool IsPathClear(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return true;
            int count = Physics2D.Raycast(transform.position, direction.normalized, probeFilter, probeHits, 1.15f);
            for (int i = 0; i < count && i < probeHits.Count; i++)
            {
                var hit = probeHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<PlayerStats>() != null) continue;
                return false;
            }
            return true;
        }

        void UpdateStuckTimer(float dt, Vector2 toTarget)
        {
            float moved = Vector2.Distance(transform.position, lastAutoPosition);
            lastAutoPosition = transform.position;
            if (moved < 0.01f) stuckTimer += dt;
            else stuckTimer = 0f;

            if (stuckTimer < 0.9f) return;

            stuckTimer = 0f;
            Vector2 direction = toTarget.normalized;
            float side = Random.value < 0.5f ? -1f : 1f;
            autoAvoidBias = new Vector2(-direction.y, direction.x) * side;
            autoAvoidUntil = Time.time + 0.9f;
        }

        void OnAlarm(Vector2 origin)
        {
            var enemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                if (Vector2.Distance(enemy.transform.position, origin) > NoiseMeter.AlertRadius) continue;
                enemy.InvestigateNoise(origin, NoiseMeter.AlertDuration);
            }
        }
    }
}
