using UnityEngine;using DungeonCleaner.Player;using DungeonCleaner.Combat;
namespace DungeonCleaner.Systems {
 [DefaultExecutionOrder(-200)] public class SceneLoadoutSelection:MonoBehaviour {
 void Awake(){
  if(RunSession.Character==null)RunSession.Character=Resources.Load<CharacterDefinition>("Characters/CD_Miner");
  if(RunSession.Character!=null)GetComponent<CharacterLoadout>().character=RunSession.Character;
 }
 void Start(){if(RunSession.Weapon!=null){var w=GetComponent<SoulKnightWeapon>();w.EquipWeapon(RunSession.Weapon);}}
 }
}
