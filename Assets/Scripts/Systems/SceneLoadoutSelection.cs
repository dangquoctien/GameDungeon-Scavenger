using UnityEngine;using DungeonCleaner.Player;using DungeonCleaner.Combat;
namespace DungeonCleaner.Systems {
 [DefaultExecutionOrder(-200)] public class SceneLoadoutSelection:MonoBehaviour {
        void Awake()
        {
            // Main trong hầm ngục LUÔN LÀ THỢ MỎ (các hero khác là role đồng đội KOL nâng cấp ở Lobby)
            var miner = Resources.Load<CharacterDefinition>("Characters/CD_Miner");
            if (miner != null)
            {
                GetComponent<CharacterLoadout>().character = miner;
            }
            else if (RunSession.Character != null)
            {
                GetComponent<CharacterLoadout>().character = RunSession.Character;
            }
        }
 void Start(){if(RunSession.Weapon!=null){var w=GetComponent<SoulKnightWeapon>();w.EquipWeapon(RunSession.Weapon);}}
 }
}
