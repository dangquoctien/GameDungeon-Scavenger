using UnityEngine;

namespace DungeonCleaner.Combat
{
    [CreateAssetMenu(menuName = "Dungeon Cleaner/Weapon", fileName = "WD_NewWeapon")]
    public class WeaponDefinition : ScriptableObject
    {
        public string id;
        [TextArea] public string description;
        public WeaponData data = new WeaponData();
        public WeaponData CreateRuntimeData()
        {
            return data.Copy();
        }
    }
}
