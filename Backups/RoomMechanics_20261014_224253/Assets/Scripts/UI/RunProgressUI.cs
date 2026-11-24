using UnityEngine;using UnityEngine.UI;using DungeonCleaner.Dungeon;using DungeonCleaner.Enemies;using DungeonCleaner.Systems;
namespace DungeonCleaner.UI {
 public class RunProgressUI:MonoBehaviour {
  public Text progress,bossLabel;public Image bossFill;public GameObject bossPanel;public Image[] rooms;
  void Update(){
   var all=FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None);DungeonRoom current=null;
   foreach(var r in all){if(r.isPlayerInside&&!r.isCleared)current=r;if(rooms!=null&&r.roomIndex<rooms.Length)rooms[r.roomIndex].color=r.isCleared?new Color(.2f,.8f,.6f):r.isPlayerInside?new Color(1,.7f,.2f):new Color(.2f,.25f,.35f);}
   int index=GameManager.Instance!=null?GameManager.Instance.currentRoomIndex:0;
   progress.text=current==null?$"PHÒNG {Mathf.Min(index+2,9)} / 9  •  Đi sang phải để tiếp tục":current.isBossRoom?"PHÒNG 9 / 9  •  CMS CORE":$"PHÒNG {index+1} / 9   •   ĐỢT {current.currentWave}/{current.totalWaves}   •   Quái {current.AliveEnemies}   +{current.PendingEnemies} chờ";
   var boss=FindFirstObjectByType<CMSBoss>();bossPanel.SetActive(boss!=null&&!boss.IsDead);
   if(boss!=null){bossFill.fillAmount=Mathf.Clamp01(boss.currentHealth/boss.maxHealth);bossLabel.text=$"CMS CORE v4.04   •   PHA {boss.currentPhase}   {Mathf.CeilToInt(boss.currentHealth)}/{boss.maxHealth:0}";}
  }
 }
}