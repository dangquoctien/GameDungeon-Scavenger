using System;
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
        public Action<PlayerStats> applyAction;
    }

    public static class UpgradeDatabase
    {
        public static UpgradeOption[] AllUpgrades = new UpgradeOption[]
        {
            new UpgradeOption
            {
                id = "industrial_broom",
                title = "Industrial Carbon Broom",
                corporateDescription = "'Cleans 50% faster with enhanced fiber integrity!'",
                effectDescription = "+35% Melee Damage & +20% Attack Speed",
                applyAction = (p) => {
                    p.meleeDamage *= 1.35f;
                    p.attackSpeedMultiplier *= 1.2f;
                }
            },
            new UpgradeOption
            {
                id = "acid_solvent",
                title = "Corrosive Acid Formulation",
                corporateDescription = "'Dissolves biological tissue and server logic alike.'",
                effectDescription = "Ranged shots deal +40% Damage and turn into Acid",
                applyAction = (p) => {
                    p.rangedDamage *= 1.4f;
                    p.hasAcidSolvent = true;
                }
            },
            new UpgradeOption
            {
                id = "safety_shield",
                title = "Corporate Micro-Shield v1.0",
                corporateDescription = "'Insurance compliant emergency kinetic barrier.'",
                effectDescription = "Blocks 1 incoming attack every 10 seconds",
                applyAction = (p) => {
                    p.hasMicroShield = true;
                    p.isShieldReady = true;
                }
            },
            new UpgradeOption
            {
                id = "caffeine_overdose",
                title = "Intern Espresso Shot",
                corporateDescription = "'Guaranteed to boost productivity during 16-hour shifts.'",
                effectDescription = "+25% Move Speed & Dash Cooldown reduced by 30%",
                applyAction = (p) => {
                    p.speedMultiplier *= 1.25f;
                    p.dashCooldown *= 0.7f;
                }
            },
            new UpgradeOption
            {
                id = "vacuum_suction",
                title = "Heavy-Duty Energy Vacuum",
                corporateDescription = "'Collects crystals and energy canisters effortlessly.'",
                effectDescription = "+100% Pickup Magnet Range",
                applyAction = (p) => {
                    p.vacuumRadius *= 2.0f;
                }
            },
            new UpgradeOption
            {
                id = "kpi_overclock",
                title = "KPI Overclock Protocol",
                corporateDescription = "'Employee of the Month bonus: Critical cleaning power.'",
                effectDescription = "+20% Crit Chance & +50% Crit Damage",
                applyAction = (p) => {
                    p.critChance += 0.20f;
                    p.critMultiplier += 0.5f;
                }
            }
        };

        public static UpgradeOption[] GetRandomThree()
        {
            var list = new System.Collections.Generic.List<UpgradeOption>(AllUpgrades);
            // Shuffle
            for (int i = 0; i < list.Count; i++)
            {
                int rnd = UnityEngine.Random.Range(i, list.Count);
                var temp = list[i];
                list[i] = list[rnd];
                list[rnd] = temp;
            }
            return new UpgradeOption[] { list[0], list[1], list[2] };
        }
    }
}