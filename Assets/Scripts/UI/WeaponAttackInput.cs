using UnityEngine;
using UnityEngine.EventSystems;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    public class WeaponAttackInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public SoulKnightWeapon weapon;
        private void Start() { if (weapon == null) weapon = FindFirstObjectByType<SoulKnightWeapon>(); }
        private SoulKnightWeapon CurrentWeapon()
        {
            if (CompanionControlManager.Instance != null && CompanionControlManager.Instance.ControlledWeapon != null)
                return CompanionControlManager.Instance.ControlledWeapon;
            return weapon != null ? weapon : FindFirstObjectByType<SoulKnightWeapon>();
        }
        public void OnPointerDown(PointerEventData data) { CurrentWeapon()?.SetAttackHeld(true); }
        public void OnPointerUp(PointerEventData data) { CurrentWeapon()?.SetAttackHeld(false); }
        public void OnPointerExit(PointerEventData data) { CurrentWeapon()?.SetAttackHeld(false); }
        private void OnDisable() { CurrentWeapon()?.SetAttackHeld(false); }
    }
}
