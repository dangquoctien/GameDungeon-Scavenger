using UnityEngine;

namespace DungeonCleaner.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public class WeaponPickup : MonoBehaviour
    {
        public WeaponDefinition weapon;
        public WeaponData runtimeData;
        private bool collected;
        private void Reset() { GetComponent<Collider2D>().isTrigger = true; }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || (weapon == null && runtimeData == null)) return;
            var inventory = other.GetComponentInParent<SoulKnightWeapon>();
            if (inventory == null || !other.CompareTag("Player")) return;
            bool equipped = runtimeData != null
                ? inventory.EquipWeapon(runtimeData)
                : inventory.EquipWeaponPickup(weapon);
            if (!equipped) return;
            collected = true;
            Destroy(gameObject);
        }
    }
}
