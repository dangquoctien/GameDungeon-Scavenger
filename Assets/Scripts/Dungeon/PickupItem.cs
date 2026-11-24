using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public enum PickupType
    {
        Crystal,
        Health,
        Energy,
        SecretUSB
    }

    public class PickupItem : MonoBehaviour
    {
        public PickupType pickupType = PickupType.Crystal;
        public int amount = 1;
        public float bobSpeed = 3f;
        public float bobHeight = 0.1f;
        public float magnetSpeed = 8f;

        private Vector3 startPos;
        private Transform targetPlayer;
        private bool isAttracted = false;

        public static PickupItem Create(Vector3 pos, PickupType type, int amount = 1)
        {
            GameObject prefab = Resources.Load<GameObject>("Pickups/PF_Pickup_" + type);
            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab, pos, Quaternion.identity);
                PickupItem pi = instance.GetComponent<PickupItem>();
                if (pi != null)
                {
                    pi.amount = amount;
                    return pi;
                }
            }

            GameObject go = new GameObject("Pickup_" + type);
            go.transform.position = pos;
            go.tag = "Pickup";

            var sr = go.AddComponent<SpriteRenderer>();
            switch (type)
            {
                case PickupType.Crystal:
                    sr.color = new Color(0f, 0.9f, 1f); // Neon Cyan
                    break;
                case PickupType.Health:
                    sr.color = new Color(1f, 0.2f, 0.4f); // Red/Pink
                    break;
                case PickupType.Energy:
                    sr.color = new Color(1f, 0.9f, 0.1f); // Yellow/Amber
                    break;
                case PickupType.SecretUSB:
                    sr.color = new Color(0.8f, 0.2f, 1f); // Purple
                    break;
            }
            sr.sortingOrder = 15;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.35f;

            PickupItem item = go.AddComponent<PickupItem>();
            item.pickupType = type;
            item.amount = amount;
            return item;
        }

        private void Start()
        {
            startPos = transform.position;
        }

        private void Update()
        {
            if (isAttracted && targetPlayer != null)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPlayer.position, magnetSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetPlayer.position) < 0.4f)
                {
                    Collect(targetPlayer.GetComponent<PlayerStats>());
                }
            }
            else
            {
                // Idle bobbing
                float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
                transform.position = new Vector3(transform.position.x, newY, transform.position.z);

                // Magnet check with player
                if (targetPlayer == null)
                {
                    PlayerStats player = FindFirstObjectByType<PlayerStats>();
                    if (player != null)
                    {
                        if (Vector3.Distance(transform.position, player.transform.position) <= player.vacuumRadius)
                        {
                            targetPlayer = player.transform;
                            isAttracted = true;
                        }
                    }
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.GetComponent<PlayerStats>() != null || other.GetComponentInParent<PlayerStats>() != null)
            {
                PlayerStats stats = other.GetComponent<PlayerStats>() ?? other.GetComponentInParent<PlayerStats>();
                Collect(stats);
            }
        }

        private bool collected;
        private void Collect(PlayerStats player)
        {
            if (player == null || collected) return;
            collected=true;

            switch (pickupType)
            {
                case PickupType.Crystal:
                    player.AddCrystals(amount);
                    SoundManager.Instance?.PlaySound(SoundType.PickupCrystal);
                    FloatingText.Create(transform.position, $"+{amount} Crystals", Color.cyan, 0.8f);
                    break;
                case PickupType.Health:
                    player.Heal(amount);
                    SoundManager.Instance?.PlaySound(SoundType.PickupHealth);
                    FloatingText.Create(transform.position, $"+{amount} HP", Color.green, 0.8f);
                    break;
                case PickupType.Energy:
                    player.RestoreEnergy(amount);
                    SoundManager.Instance?.PlaySound(SoundType.PickupEnergy);
                    FloatingText.Create(transform.position, $"+{amount} Energy", Color.yellow, 0.8f);
                    break;
                case PickupType.SecretUSB:
                    player.hasSecretUsb = true;
                    SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);
                    FloatingText.Create(transform.position, "SECRET USB RECOVERED!", Color.magenta, 1.2f);
                    break;
            }

            Destroy(gameObject);
        }
    }
}