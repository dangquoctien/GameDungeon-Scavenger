using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(PlayerStats), typeof(SoulKnightWeapon))]
    public class CharacterLoadout : MonoBehaviour
    {
        public CharacterDefinition character;
        private void Awake() { ApplyDefinition(); }

        // Configure before starting a run. In the editor this changes the selected actor without replacing its scene references.
        public void ApplyDefinition()
        {
            if (character == null) return;
            var stats = GetComponent<PlayerStats>();
            stats.critChance = character.criticalChance;
            var skill = GetComponent<CharacterSkill>();
            if (skill != null) { skill.archetype = character.archetype; skill.skillCooldown = character.skillCooldown; }
            stats.maxHealth = character.maxHealth;
            stats.maxShield = character.maxShield;
            stats.maxEnergy = character.maxEnergy;
            stats.moveSpeed = character.moveSpeed;
            stats.dashSpeed = character.dashSpeed;
            stats.dashDuration = character.dashDuration;
            stats.dashCooldown = character.dashCooldown;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && character.idleSprite != null) sr.sprite = character.idleSprite;
            var animator = GetComponent<Animator>();
            if (animator != null && character.animatorController != null)
                animator.runtimeAnimatorController = character.animatorController;
            var weapon = GetComponent<SoulKnightWeapon>();
            var inventory = new List<WeaponData>();
            if (character.startingWeapons != null)
                foreach (var definition in character.startingWeapons)
                    if (definition != null && inventory.Count < 2) { var data = definition.CreateRuntimeData(); RunSession.ApplyWeaponUpgrades(data); inventory.Add(data); }
            if (inventory.Count > 0) { weapon.inventory = inventory; weapon.currentWeaponIndex = 0; }
            var legacyAttack = GetComponent<PlayerAimAttack>();
            if (legacyAttack != null) legacyAttack.enabled = false;
            foreach (var broom in GetComponentsInChildren<ElectricBroom>(true))
            { broom.enabled = false; var visual = broom.GetComponent<SpriteRenderer>(); if (visual != null) visual.enabled = false; }
            foreach (var sprayer in GetComponentsInChildren<SolventSprayer>(true))
            { sprayer.enabled = false; var visual = sprayer.GetComponent<SpriteRenderer>(); if (visual != null) visual.enabled = false; }
        }
    }
}
