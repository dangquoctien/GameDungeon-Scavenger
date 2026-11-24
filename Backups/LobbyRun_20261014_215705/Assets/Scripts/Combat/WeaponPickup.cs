using UnityEngine;

namespace DungeonCleaner.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public class WeaponPickup : MonoBehaviour
    {
        public WeaponDefinition weapon;
        private bool collected;
        private void Reset() { GetComponent<Collider2D>().isTrigger = true; }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || weapon == null) return;
            var inventory = other.GetComponentInParent<SoulKnightWeapon>();
            if (inventory == null || !other.CompareTag("Player")) return;
            if (!inventory.EquipWeapon(weapon)) return;
            collected = true;
            Destroy(gameObject);
        }
    }
}
