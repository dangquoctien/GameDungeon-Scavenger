using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public class RecoveryStation : RoomInteractable
    {
        public int coinCost = 10;
        public bool Used { get; private set; }

        private void Start()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null)
            {
                var coreSprite = Resources.Load<Sprite>("Props/CyberCanal/cyber_reactor_core");
                if (coreSprite != null)
                {
                    sr.sprite = coreSprite;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                }
            }
        }

        public override string Prompt(PlayerStats p)
        {
            if (Used) return "Station already used";
            if (room != null && !room.isCleared) return "Clear the room to use Recovery Station";
            return $"F • Recovery Station: {coinCost} coins → +2 HP, +30 Energy";
        }

        public override bool TryInteract(PlayerStats p)
        {
            if (Used || !CanInteract(p)) return false;

            if (p.currentHealth >= p.maxHealth && p.currentEnergy >= p.maxEnergy)
            {
                FloatingText.Create(transform.position, "HP AND ENERGY FULL", Color.cyan);
                return false;
            }

            if (p.coins < coinCost)
            {
                FloatingText.Create(transform.position, "NOT ENOUGH COINS", Color.yellow);
                return false;
            }

            Used = true;
            p.AddCoins(-coinCost);
            p.Heal(2);
            p.RestoreEnergy(30);

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = Color.gray;

            FloatingText.Create(transform.position, "+2 HP • +30 ENERGY", Color.green);
            return true;
        }
    }
}
