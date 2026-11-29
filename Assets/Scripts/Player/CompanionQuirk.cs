using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    /// <summary>
    /// Thói xấu riêng của từng KOL, xét theo đúng NPC chứ không phải ngẫu nhiên chung:
    /// Hiệp sĩ làm màu, Rogue trốn việc, Phù thủy họp hành, Sát thủ đổ lỗi.
    /// Mỗi thói xấu thỉnh thoảng bật lên, gây bất lợi thật (mất sát thương, bỏ vị trí, kéo người chơi đi theo)
    /// nhưng đủ ngắn và đủ hiếm để thành tình huống hài chứ không phải hình phạt.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats))]
    public sealed class CompanionQuirk : MonoBehaviour
    {
        [Header("Nhịp xuất hiện")]
        [Tooltip("Lần đầu giở thói sau khi vào ca.")]
        public float firstDelayMin = 8f;
        public float firstDelayMax = 14f;
        [Tooltip("Khoảng nghỉ giữa hai lần giở thói.")]
        public float cooldownMin = 16f;
        public float cooldownMax = 26f;

        [Header("Tầm ảnh hưởng")]
        [Tooltip("Bán kính có quái thì mới thấy có khán giả để làm màu / họp.")]
        public float audienceRadius = 10f;
        [Tooltip("Bán kính lôi đồng đội vào cuộc họp.")]
        public float meetingRadius = 6f;
        [Tooltip("Rogue đi lảng ra xa nhân vật chính trong khoảng này.")]
        public float slackDistanceMin = 4.5f;
        public float slackDistanceMax = 7f;

        public CompanionQuirkKind Kind { get; private set; }
        public string QuirkName => NameFor(Kind);
        public string LastLine { get; private set; }
        public float BusyRemaining => busyRemaining;
        public bool IsBusy => busyRemaining > 0f || InMeeting;
        /// <summary>Đang bị đồng nghiệp lôi vào cuộc họp của Phù thủy.</summary>
        public bool InMeeting => Kind != CompanionQuirkKind.HopHanh && Time.time < meetingUntil &&
                                 Vector2.Distance(transform.position, meetingCenter) <= meetingRadius;
        /// <summary>Điểm Rogue lảng tới khi trốn việc.</summary>
        public Vector2 MoveTarget { get; private set; }

        static float meetingUntil;
        static Vector2 meetingCenter;

        PlayerStats stats;
        PlayerHealth health;
        CharacterSkill skill;
        PlayerController controller;
        Transform hookedAnchor;
        PlayerHealth anchorHealth;
        float anchorHitAt = -99f;
        float busyRemaining;
        float nextTrigger;

        /// <summary>Thói xấu gắn chết với từng NPC theo hệ nhân vật.</summary>
        public static CompanionQuirkKind KindFor(CharacterArchetype archetype)
        {
            switch (archetype)
            {
                case CharacterArchetype.Rogue: return CompanionQuirkKind.TronViec;
                case CharacterArchetype.Witch: return CompanionQuirkKind.HopHanh;
                case CharacterArchetype.Assassin: return CompanionQuirkKind.DoLoi;
                default: return CompanionQuirkKind.LamMau;
            }
        }

        public static string NameFor(CompanionQuirkKind kind)
        {
            switch (kind)
            {
                case CompanionQuirkKind.TronViec: return "TRỐN VIỆC";
                case CompanionQuirkKind.HopHanh: return "HỌP HÀNH";
                case CompanionQuirkKind.DoLoi: return "ĐỔ LỖI";
                default: return "LÀM MÀU";
            }
        }

        static string PickLine(CompanionQuirkKind kind)
        {
            switch (kind)
            {
                case CompanionQuirkKind.TronViec:
                    return Pick("ĐI CÀ PHÊ 5 PHÚT", "TRỐN VIỆC TÍ", "HẾT GIỜ LÀM RỒI", "ĐI HỌP OFF-SITE");
                case CompanionQuirkKind.HopHanh:
                    return Pick("HỌP KHẨN CẤP", "ALIGN CHIẾN LƯỢC", "SYNC KPI", "BÀN GIAO CÔNG VIỆC");
                case CompanionQuirkKind.DoLoi:
                    return Pick("VIỆC NÀY NGOÀI KPI", "ĐỔ LỖI CHO SẾP", "TÔI CHỈ HỖ TRỢ", "EM KHÔNG BIẾT GÌ");
                default:
                    return Pick("TẠO DÁNG CHO FANPAGE", "ĐANG CHECK-IN", "CHỤP ẢNH ĐÃ", "ĐỨNG ĐẸP THÔI");
            }
        }

        static string Pick(params string[] lines) => lines[Random.Range(0, lines.Length)];

        static float DurationFor(CompanionQuirkKind kind)
        {
            switch (kind)
            {
                case CompanionQuirkKind.TronViec: return 5.5f;
                case CompanionQuirkKind.HopHanh: return 4f;
                case CompanionQuirkKind.DoLoi: return 2.4f;
                default: return 2.6f;
            }
        }

        static Color ColorFor(CompanionQuirkKind kind)
        {
            switch (kind)
            {
                case CompanionQuirkKind.TronViec: return new Color(0.55f, 0.92f, 1f);
                case CompanionQuirkKind.HopHanh: return new Color(0.82f, 0.72f, 1f);
                case CompanionQuirkKind.DoLoi: return new Color(1f, 0.6f, 0.42f);
                default: return new Color(1f, 0.86f, 0.4f);
            }
        }

        public static void Ensure(GameObject target)
        {
            if (target == null) return;
            if (target.GetComponent<CompanionQuirk>() != null) return;
            target.AddComponent<CompanionQuirk>();
        }

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            health = GetComponent<PlayerHealth>();
            skill = GetComponent<CharacterSkill>();
            controller = GetComponent<PlayerController>();
            Kind = KindFor(skill != null ? skill.archetype : CharacterArchetype.Knight);
            nextTrigger = Time.time + Random.Range(firstDelayMin, firstDelayMax);
        }

        void Update()
        {
            if (stats == null || health == null) return;
            if (health.IsDead || Time.timeScale <= 0f ||
                (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
            {
                busyRemaining = 0f;
                return;
            }

            // Người chơi đang cầm NPC này thì nó không được tự giở thói.
            if (CompanionControlManager.IsPlayerControlled(controller))
            {
                busyRemaining = 0f;
                return;
            }

            TrackAnchorDamage();

            if (busyRemaining > 0f)
            {
                busyRemaining -= Time.deltaTime;
                if (busyRemaining <= 0f) nextTrigger = Time.time + Random.Range(cooldownMin, cooldownMax);
                return;
            }

            if (Time.time < nextTrigger) return;
            if (!WantsQuirk()) { nextTrigger = Time.time + 1f; return; }
            Trigger();
        }

        /// <summary>Bật thói xấu ngay, dùng cho bài chạy thử.</summary>
        public void ForceTrigger() => Trigger();

        void Trigger()
        {
            busyRemaining = DurationFor(Kind);
            LastLine = PickLine(Kind);
            if (Kind == CompanionQuirkKind.TronViec) MoveTarget = PickSlackSpot();
            if (Kind == CompanionQuirkKind.HopHanh)
            {
                meetingUntil = Time.time + busyRemaining;
                meetingCenter = transform.position;
            }
            nextTrigger = Time.time + Random.Range(cooldownMin, cooldownMax);
            FloatingText.Create(transform.position + Vector3.up * 1.5f, LastLine, ColorFor(Kind), 0.85f);
        }

        bool WantsQuirk()
        {
            switch (Kind)
            {
                case CompanionQuirkKind.TronViec:
                    return true;
                case CompanionQuirkKind.HopHanh:
                    return HasEnemyNear(audienceRadius) || HasAllyNear(meetingRadius + 2f);
                case CompanionQuirkKind.DoLoi:
                    // Sát thủ chỉ né khi nhân vật chính vừa ăn đòn.
                    return Time.time - anchorHitAt <= 0.6f;
                default:
                    return HasEnemyNear(audienceRadius);
            }
        }

        void TrackAnchorDamage()
        {
            if (Kind != CompanionQuirkKind.DoLoi) return;
            Transform anchor = Anchor();
            if (anchor == hookedAnchor) return;
            if (anchorHealth != null) anchorHealth.Damaged -= OnAnchorDamaged;
            hookedAnchor = anchor;
            anchorHealth = anchor != null ? anchor.GetComponent<PlayerHealth>() : null;
            if (anchorHealth != null) anchorHealth.Damaged += OnAnchorDamaged;
        }

        void OnAnchorDamaged(float amount) => anchorHitAt = Time.time;

        void OnDisable()
        {
            if (anchorHealth != null) anchorHealth.Damaged -= OnAnchorDamaged;
            anchorHealth = null;
            hookedAnchor = null;
        }

        Vector2 PickSlackSpot()
        {
            Transform anchor = Anchor();
            Vector2 origin = anchor != null ? (Vector2)anchor.position : (Vector2)transform.position;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(slackDistanceMin, slackDistanceMax);
            return origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        Transform Anchor()
        {
            var manager = CompanionControlManager.Instance;
            if (manager != null && controller != null)
            {
                var anchor = manager.GetAIAnchor(controller);
                if (anchor != null) return anchor;
            }
            return PlayerStats.Instance != null ? PlayerStats.Instance.transform : null;
        }

        bool HasEnemyNear(float radius)
        {
            float sqr = radius * radius;
            var enemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                if (((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude <= sqr)
                    return true;
            }
            return false;
        }

        bool HasAllyNear(float radius)
        {
            var members = CompanionControlManager.Instance != null
                ? CompanionControlManager.Instance.GetAllLivingMembers()
                : null;
            if (members == null) return false;
            float sqr = radius * radius;
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member == null || member == controller) continue;
                if (((Vector2)member.transform.position - (Vector2)transform.position).sqrMagnitude <= sqr)
                    return true;
            }
            return false;
        }
    }

    /// <summary>Bốn thói xấu, mỗi NPC một kiểu.</summary>
    public enum CompanionQuirkKind
    {
        LamMau,
        TronViec,
        HopHanh,
        DoLoi
    }
}
