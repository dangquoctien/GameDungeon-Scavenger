using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public class MysteryBox : RoomInteractable
    {
        public WeaponDefinition[] rewards;
        public Sprite openedSprite;
        public bool Opened { get; private set; }
        private int outcome = -1;

        private void Awake()
        {
            outcome = Random.Range(0, 4);
        }

        public override string Prompt(PlayerStats p)
        {
            if (Opened) return "Box already opened";
            if (room != null && !room.isCleared) return "Clear the room to open Mystery Box";
            return "F • Free Mystery Box — may trigger 2-enemy ambush";
        }

        public override bool TryInteract(PlayerStats p)
        {
            if (Opened || !CanInteract(p)) return false;

            if (outcome == 3 && !room.TryStartBonusEncounter(2)) return false;

            Opened = true;

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (openedSprite != null) sr.sprite = openedSprite;
                sr.color = new Color(0.65f, 0.65f, 0.7f);
            }

            string message;
            switch (outcome)
            {
                case 0:
                    p.Heal(2);
                    p.RestoreEnergy(30);
                    message = "SUPPLIES: +2 HP, +30 ENERGY";
                    break;
                case 1:
                    p.AddCoins(12);
                    message = "TREASURE: +12 COINS";
                    break;
                case 2:
                    if (rewards != null && rewards.Length > 0)
                    {
                        var weapon = rewards[Random.Range(0, rewards.Length)];
                        var inventory = p.GetComponent<SoulKnightWeapon>();
                        var existing = inventory.inventory.Find(w => w.weaponName == weapon.data.weaponName);
                        if (existing != null)
                        {
                            existing.damage *= 1.1f;
                            existing.chargedDamage *= 1.1f;
                            message = "UPGRADED +10% DMG: " + weapon.data.weaponName;
                        }
                        else
                        {
                            message = "NEW WEAPON: " + weapon.data.weaponName;
                        }
                        inventory.EquipWeapon(weapon);
                    }
                    else
                    {
                        p.AddCoins(12);
                        message = "+12 XU";
                    }
                    break;
                default:
                    message = "AMBUSH! Defeat 2 enemies for reward";
                    break;
            }

            FloatingText.Create(transform.position + Vector3.up, message, Color.cyan, 0.85f);
            return true;
        }
    }
}
