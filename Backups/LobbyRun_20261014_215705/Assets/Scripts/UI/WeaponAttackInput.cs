using UnityEngine;
using UnityEngine.EventSystems;
using DungeonCleaner.Combat;

namespace DungeonCleaner.UI
{
    public class WeaponAttackInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public SoulKnightWeapon weapon;
        private void Start() { if(weapon==null)weapon=FindFirstObjectByType<SoulKnightWeapon>(); }
        public void OnPointerDown(PointerEventData data) {weapon?.SetAttackHeld(true);}
        public void OnPointerUp(PointerEventData data) {weapon?.SetAttackHeld(false);}
        public void OnPointerExit(PointerEventData data) {weapon?.SetAttackHeld(false);}
        private void OnDisable() {weapon?.SetAttackHeld(false);}
    }
}
