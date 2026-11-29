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
            Make("heart", "First-Aid Kit", "Intern Insurance", "+2 Max HP, heal 2 HP", 0, p =>
            {
                p.maxHealth += 2;
                p.Heal(2);
            }),
            Make("shield", "CMS Armor", "Reinforced plating", "+2 Max Armor, restore 2 Armor", 1, p =>
            {
                p.maxShield += 2;
                p.RestoreShield(2);
            }),
            Make("battery", "Backup Battery", "Night-shift power", "+40 Max & current Energy", 2, p =>
            {
                p.maxEnergy += 40;
                p.RestoreEnergy(40);
            }),
            Make("damage", "Scrubber Blade", "Tool reinforcement", "+15% Weapon & Skill damage", 3, p =>
            {
                p.damageMultiplier *= 1.15f;
            }),
            Make("attack", "Overclocked Shift", "Faster assembly", "+15% Attack speed", 4, p =>
            {
                p.attackSpeedMultiplier *= 1.15f;
            }),
            Make("speed", "Turbo Boots", "Beat the deadline", "+8% Move speed", 5, p =>
            {
                p.speedMultiplier *= 1.08f;
            }),
            Make("cooldown", "Night-Shift Watch", "Extra breather", "-15% Skill & Dash cooldown", 6, p =>
            {
                p.dashCooldown *= 0.85f;
                var s = p.GetComponent<CharacterSkill>();
                if (s != null) s.skillCooldown *= 0.85f;
            }),
            Make("crit", "System Exploit", "Precision targeting", "+8% Critical chance", 7, p =>
            {
                p.critChance = Mathf.Min(0.6f, p.critChance + 0.08f);
            }),
            Make("magnet", "Salvage Magnet", "Supply recovery", "+50% Pickup radius", 8, p =>
            {
                p.vacuumRadius *= 1.5f;
            }),

            // Nâng cấp riêng cho Thợ Mỏ: không có sát thương, chỉ sinh tồn và kỹ năng.
            MakeMiner("miner_stamina", "Climbing Boots", "Endurance gear", "+1.5s continuous sprint", 5, p =>
            {
                var m = p.GetComponent<ScavengerMining>();
                if (m != null) m.bonusStamina += 1.5f;
            }),
            MakeMiner("miner_heal", "Stimulant Flask", "Ally recovery", "+1.5 HP per heal", 0, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.healAmount += 1.5f;
            }),
            MakeMiner("miner_tether", "Heavy Grappling Hook", "Faster ally rescue", "-15% Tether cooldown", 6, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.tetherCooldown *= 0.85f;
            }),
            MakeMiner("miner_buff", "Jet Boots", "Longer speed buff", "+1.5s Speed Buff duration", 5, p =>
            {
                var s = p.GetComponent<ScavengerSkills>();
                if (s != null) s.buffDuration += 1.5f;
            }),
            MakeMiner("miner_quiet", "Noise-Canceling Gear", "Quieter footsteps", "-20% Noise while sprinting", 8, p =>
            {
                var m = p.GetComponent<ScavengerMining>();
                if (m != null) m.runNoisePerSecond *= 0.8f;
            }),
            MakeMiner("miner_pick", "Tempered Pickaxe", "Faster mining", "-15% time between swings", 7, p =>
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
