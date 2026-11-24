using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public class TreasureChest : MonoBehaviour
    {
        [Header("Chest Sprites")]
        public Sprite closedSprite;
        public Sprite openSprite;

        [Header("Loot Settings")]
        public int coinReward = 15;
        public int energyReward = 60;
        public int healthReward = 4;

        private bool isOpen = false;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isOpen) return;

            if (other.CompareTag("Player") || other.GetComponent<PlayerStats>() != null || other.GetComponent<PlayerController>() != null)
            {
                OpenChest();
            }
        }

        public void OpenChest()
        {
            if (isOpen) return;
            isOpen = true;

            if (sr != null && openSprite != null)
            {
                sr.sprite = openSprite;
            }

            SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);
            FloatingText.Create(transform.position + Vector3.up * 0.8f, "CHEST OPENED!", Color.yellow, 1.2f);

            // Spawn loot burst around chest
            for (int i = 0; i < 5; i++)
            {
                Vector3 offset = (Vector3)Random.insideUnitCircle * 1.2f;
                PickupItem.Create(transform.position + offset, PickupType.Crystal, coinReward / 5);
            }

            PickupItem.Create(transform.position + Vector3.left * 0.8f, PickupType.Energy, energyReward);
            PickupItem.Create(transform.position + Vector3.right * 0.8f, PickupType.Health, healthReward);
        }
    }
}