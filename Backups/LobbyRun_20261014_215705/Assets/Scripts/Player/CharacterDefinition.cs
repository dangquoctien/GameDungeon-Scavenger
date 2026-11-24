using UnityEngine;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Player
{
    [CreateAssetMenu(menuName = "Dungeon Cleaner/Character", fileName = "CD_NewCharacter")]
    public class CharacterDefinition : ScriptableObject
    {
        public string characterId;
        public CharacterArchetype archetype;
        public float skillCooldown = 10f;
        [Range(0f,1f)] public float criticalChance = 0.05f;
        public string displayName;
        [TextArea] public string description;
        [Min(1f)] public float maxHealth = 6f;
        [Min(0f)] public float maxShield = 5f;
        [Min(0f)] public float maxEnergy = 200f;
        [Min(0.1f)] public float moveSpeed = 5.5f;
        [Min(0.1f)] public float dashSpeed = 16f;
        [Min(0.02f)] public float dashDuration = 0.18f;
        [Min(0.02f)] public float dashCooldown = 1.5f;
        public Sprite idleSprite;
        public RuntimeAnimatorController animatorController;
        public WeaponDefinition[] startingWeapons;
    }
}
