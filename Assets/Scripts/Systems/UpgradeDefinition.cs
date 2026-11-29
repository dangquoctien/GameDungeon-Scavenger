using System;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;

namespace DungeonCleaner.Systems
{
    [Serializable]
    public class UpgradeOption
    {
        public string id;
        public string title;
        public string corporateDescription;
        public string effectDescription;
        public int iconIndex;
        public int maxStacks = 3;
        public bool miner;
        public Action<PlayerStats> applyAction;
    }

    public static class UpgradeDatabase
    {
        private static readonly Dictionary<string, int> stacks = new Dictionary<string, int>();

        public static int Count(string id) => stacks.TryGetValue(id, out var n) ? n : 0;
        public static void Reset() => stacks.Clear();

        public static UpgradeOption[] AllUpgrades =
        {
            Make("heart", "Bộ sơ cứu", "Bảo hiểm thực tập sinh", "+2 máu tối đa, hồi 2 máu", 0, p =>
            {
                p.maxHealth += 2;
                p.Heal(2);
            }),
            Make("shield", "Giáp CMS", "Gia cố lớp bảo vệ", "+2 giáp tối đa, hồi 2 giáp", 1, p =>
            {
                p.maxShield += 2;
                p.RestoreShield(2);
            }),
            Make("battery", "Pin dự phòng", "Năng lượng cho ca đêm", "+40 năng lượng tối đa và hiện tại", 2, p =>
            {
                p.maxEnergy += 40;
                p.RestoreEnergy(40);
            }),
            Make("damage", "Lưỡi tẩy rửa", "Nâng cấp công cụ lao động", "+15% sát thương vũ khí và kỹ năng", 3, p =>
            {
                p.damageMultiplier *= 1.15f;
            }),
            Make("attack", "Tăng hiệu suất", "Tăng tốc dây chuyền", "+15% tốc độ đánh", 4, p =>
            {
                p.attackSpeedMultiplier *= 1.15f;
            }),
            Make("speed", "Giày tăng tốc", "Chạy trước thời hạn", "+8% tốc độ di chuyển", 5, p =>
            {
                p.speedMultiplier *= 1.08f;
            }),
            Make("cooldown", "Đồng hồ ca đêm", "Thêm một nhịp nghỉ", "Giảm 15% hồi kỹ năng và lướt", 6, p =>
            {
                p.dashCooldown *= 0.85f;
                var s = p.GetComponent<CharacterSkill>();
                if (s != null) s.skillCooldown *= 0.85f;
            }),
            Make("crit", "Điểm yếu hệ thống", "Tối ưu đường tấn công", "+8 điểm % tỉ lệ chí mạng", 7, p =>
            {
                p.critChance = Mathf.Min(0.6f, p.critChance + 0.08f);
            }),
            Make("magnet", "Nam châm thu gom", "Thu hồi vật tư", "+50% bán kính hút vật phẩm", 8, p =>
            {
                p.vacuumRadius *= 1.5f;
            }),

            // Nâng cấp riêng cho Thợ Mỏ: không có sát thương, chỉ sinh tồn và kỹ năng.
            MakeMiner("miner_stamina", "Đôi ủng leo dốc", "Sức bền cho ca đêm", "+1.5 giây chạy liên tục", 5, p =>
            {
                var m = p.GetComponent<ScavengerMining>();
                if (m != null) m.bonusStamina += 1.5f;
            }),
            MakeMiner("miner_heal", "Bình thuốc tăng lực", "Hồi máu cho đồng đội", "+1.5 máu mỗi lần hồi", 0, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.healAmount += 1.5f;
            }),
            MakeMiner("miner_tether", "Móc kéo chắc", "Cứu đồng đội nhanh hơn", "-15% hồi dây kéo", 6, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.tetherCooldown *= 0.85f;
            }),
            MakeMiner("miner_buff", "Giày phản lực", "Buff chạy lâu hơn", "+1.5 giây buff tốc chạy", 5, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.buffDuration += 1.5f;
            }),
            MakeMiner("miner_quiet", "Tai nghe chống ồn", "Giảm tiếng bước chân", "-20% ồn khi chạy", 8, p =>
            {
                var m = p.GetComponent<ScavengerMining>();
                if (m != null) m.runNoisePerSecond *= 0.8f;
            }),
            MakeMiner("miner_pick", "Cuốc sắc", "Đào nhanh hơn", "-15% thời gian giữa hai nhát", 7, p =>
            {
                var m = p.GetComponent<ScavengerMining>();
                if (m != null) m.holdHitInterval *= 0.85f;
            })
        };

        private static UpgradeOption Make(string id, string title, string desc, string effect, int icon, Action<PlayerStats> action)
        {
            return new UpgradeOption
            {
                id = id,
                title = title,
                corporateDescription = desc,
                effectDescription = effect,
                iconIndex = icon,
                applyAction = action
            };
        }

        private static UpgradeOption MakeMiner(string id, string title, string desc, string effect, int icon, Action<PlayerStats> action)
        {
            var option = Make(id, title, desc, effect, icon, action);
            option.miner = true;
            return option;
        }

        public static UpgradeOption[] GetRandomThree() => GetRandomThree(false);

        public static UpgradeOption[] GetRandomThree(bool miner)
        {
            var list = new List<UpgradeOption>();
            foreach (var o in AllUpgrades)
            {
                if (o.miner != miner) continue;
                if (Count(o.id) < o.maxStacks) list.Add(o);
            }

            for (int i = 0; i < list.Count; i++)
            {
                int j = UnityEngine.Random.Range(i, list.Count);
                var t = list[i];
                list[i] = list[j];
                list[j] = t;
            }

            return list.GetRange(0, Mathf.Min(3, list.Count)).ToArray();
        }

        public static bool Apply(UpgradeOption o, PlayerStats p)
        {
            if (o == null || p == null || Count(o.id) >= o.maxStacks) return false;
            stacks[o.id] = Count(o.id) + 1;
            o.applyAction(p);
            return true;
        }
    }
}
