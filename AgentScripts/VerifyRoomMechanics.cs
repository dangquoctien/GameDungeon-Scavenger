using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using UnityEngine;
using DungeonCleaner.Dungeon;using DungeonCleaner.Player;using DungeonCleaner.Enemies;using DungeonCleaner.Combat;using DungeonCleaner.Systems;using DungeonCleaner.UI;
public static class VerifyRoomMechanics {
 static List<object> checks=new List<object>();
 static void Check(bool ok,string label,object detail=null){checks.Add(new{ok,label,detail});if(!ok)throw new Exception(label);}
 static async Task Until(Func<bool> f,string reason,int seconds=30){var end=DateTime.UtcNow.AddSeconds(seconds);while(!f()){if(DateTime.UtcNow>end)throw new Exception("Timeout: "+reason);await Task.Delay(15);}}
 static async Task Seconds(float seconds){float t=Time.time+seconds;await Until(()=>Time.time>=t,"simulation time");}
 static void Immune(PlayerHealth h,bool value){h.StopAllCoroutines();typeof(PlayerHealth).GetField("isInvincible",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(h,value);}
 static void Place(PlayerStats p,Vector2 pos){p.GetComponent<Rigidbody2D>().position=pos;p.transform.position=pos;p.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
 static void Outcome(MysteryBox box,int value){typeof(MysteryBox).GetField("outcome",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(box,value);}
 static EnemyBase Dummy(DungeonRoom room,Vector2 pos){var e=UnityEngine.Object.Instantiate(room.slimePrefab,pos,Quaternion.identity).GetComponent<EnemyBase>();e.maxHealth=e.currentHealth=30;e.contactDamage=0;e.enabled=false;e.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeAll;return e;}
 public static async Task<string> Main(){
  try{
   var rooms=UnityEngine.Object.FindObjectsByType<DungeonRoom>().OrderBy(r=>r.roomIndex).ToArray();
   var p=UnityEngine.Object.FindAnyObjectByType<PlayerStats>();var h=p.GetComponent<PlayerHealth>();var move=p.GetComponent<PlayerController>();
   Immune(h,true);p.GetComponent<SoulKnightWeapon>().enabled=false;move.SetMovementInput(Vector2.zero);
   foreach(var room in rooms.Skip(1)){var gate=room.doors.First(d=>d.name=="Door_Entry");Check(gate.isOpen&&!gate.doorCollider.enabled,"Entry starts physically open "+room.roomIndex);}
   Check(rooms.Take(8).All(r=>r.doors.First(d=>d.name=="Door_Right").doorCollider.enabled),"Uncleared exits physically closed");
   Check(UnityEngine.Object.FindObjectsByType<MysteryBox>().Length==5&&UnityEngine.Object.FindObjectsByType<RoomPulseTrap>().Length==11,"Mechanics installed");
   for(int i=0;i<8;i++){
    Time.timeScale=18;var room=rooms[i];room.EnterRoom();var deadline=DateTime.UtcNow.AddSeconds(45);
    while(!room.isCleared){
     foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>())if(!e.IsDead)e.TakeDamage(100000,Vector2.zero);
     if(DateTime.UtcNow>deadline)throw new Exception("Room budget stalled "+i);
     await Task.Delay(20);
    }
    Check(room.SpawnedEnemies==room.encounter.TotalEnemies,"Encounter remains finite "+i,room.SpawnedEnemies);
    GameManager.Instance.upgradeUI.ChooseOption(0);Time.timeScale=1;
    Check(room.doors.All(d=>d.isOpen&&!d.doorCollider.enabled),"Clear opens real colliders "+i);
    // Start on the near side only; move physically through exit, corridor, next entry.
    float offset=i%2==0?.7f:-.7f;Place(p,(Vector2)room.transform.position+new Vector2(7,offset));
    float target=rooms[i+1].transform.position.x-6.5f;
    move.SetMovementInput(Vector2.right);
    await Until(()=>p.transform.position.x>=target,"walk through connector "+i,8);
    move.SetMovementInput(Vector2.zero);
    Check(rooms[i+1].isPlayerInside,"Walking triggers next room "+(i+1),new{x=p.transform.position.x,y=p.transform.position.y});
    Check(rooms[i+1].doors.First(d=>d.name=="Door_Entry").doorCollider.enabled,"Next room locks behind player "+(i+1));
   }
   rooms[8].StopAllCoroutines();Time.timeScale=1;
   foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>())UnityEngine.Object.Destroy(e.gameObject);
   foreach(var item in UnityEngine.Object.FindObjectsByType<PickupItem>())UnityEngine.Object.Destroy(item.gameObject);
   await Seconds(.15f);
   var boxes=UnityEngine.Object.FindObjectsByType<MysteryBox>().OrderBy(b=>b.room.roomIndex).ToArray();
   var box=boxes[0];Outcome(box,0);Place(p,(Vector2)box.transform.position+Vector2.down*1.2f);p.currentHealth=p.maxHealth-2;p.currentEnergy=p.maxEnergy-30;
   Check(box.TryInteract(p)&&p.currentHealth==p.maxHealth&&p.currentEnergy==p.maxEnergy,"Mystery supplies grant health and energy");
   Check(!box.TryInteract(p),"Mystery box is single use");
   box=boxes[1];Outcome(box,1);Place(p,(Vector2)box.transform.position+Vector2.down*1.2f);int coins=p.coins;
   Check(box.TryInteract(p)&&p.coins==coins+12,"Mystery coins");
   box=boxes[2];Outcome(box,2);box.rewards=new[]{box.rewards[0]};var weapon=p.GetComponent<SoulKnightWeapon>();var data=weapon.inventory.First(w=>w.weaponName==box.rewards[0].data.weaponName);float damage=data.damage;
   Place(p,(Vector2)box.transform.position+Vector2.down*1.2f);
   Check(box.TryInteract(p)&&Mathf.Approximately(data.damage,damage*1.1f),"Duplicate mystery weapon improves runtime damage");
   box=boxes[3];Outcome(box,3);Place(p,(Vector2)box.transform.position+Vector2.down*1.2f);int progression=DungeonRoom.NextRoomIndex;coins=p.coins;
   Check(box.TryInteract(p)&&box.room.BonusEncounterActive&&box.room.doors.All(d=>d.doorCollider.enabled),"Ambush closes doors");
   Time.timeScale=10;await Until(()=>box.room.PendingBonusEnemies==0&&box.room.AliveEnemies==2,"two ambush enemies");
   Check(box.room.AliveEnemies==2,"Ambush finite two enemies");
   foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>())if(!e.IsDead)e.TakeDamage(100000,Vector2.zero);
   await Until(()=>!box.room.BonusEncounterActive,"ambush clear");
   Check(box.room.doors.All(d=>d.isOpen&&!d.doorCollider.enabled)&&p.coins>=coins+18&&DungeonRoom.NextRoomIndex==progression,"Ambush reward reopens gates without changing progression");
   Time.timeScale=1;await Seconds(.2f);
   foreach(var item in UnityEngine.Object.FindObjectsByType<PickupItem>())UnityEngine.Object.Destroy(item.gameObject);
   var station=UnityEngine.Object.FindObjectsByType<RecoveryStation>().OrderBy(s=>s.room.roomIndex).First();Place(p,(Vector2)station.transform.position+Vector2.down*1.2f);
   p.coins=10;p.currentHealth=p.maxHealth;p.currentEnergy=p.maxEnergy;
   Check(!station.TryInteract(p)&&p.coins==10&&!station.Used,"Full recovery costs nothing");
   p.coins=0;p.currentHealth-=2;p.currentEnergy-=30;Check(!station.TryInteract(p)&&!station.Used,"Insufficient coins cannot buy recovery");
   p.coins=10;await Seconds(.1f);var ui=UnityEngine.Object.FindAnyObjectByType<RoomInteractionUI>();
   Check(ui.panel.activeInHierarchy,"Nearby station shows interaction HUD");ui.button.onClick.Invoke();
   Check(station.Used&&p.coins==0&&p.currentHealth==p.maxHealth&&p.currentEnergy==p.maxEnergy,"HUD button buys one recovery");
   Check(!station.TryInteract(p),"Recovery is single use");
   var trap=UnityEngine.Object.FindObjectsByType<RoomPulseTrap>().OrderBy(x=>x.room.roomIndex).First();
   trap.room.isCleared=false;Place(p,trap.transform.position);Immune(h,false);p.currentHealth=p.maxHealth;p.currentShield=p.maxShield;
   var dummy=Dummy(trap.room,(Vector2)trap.transform.position+Vector2.right*.95f);float total=p.currentHealth+p.currentShield;
   await Until(()=>trap.Phase==RoomPulseTrap.TrapPhase.Warning,"trap warning");Check(p.currentHealth+p.currentShield==total&&dummy.currentHealth==30,"Trap warning deals no damage");
   await Until(()=>trap.Phase==RoomPulseTrap.TrapPhase.Active,"trap activation");await Seconds(.1f);
   Check(Mathf.Approximately(p.currentHealth+p.currentShield,total-1)&&Mathf.Approximately(dummy.currentHealth,26),"Trap damages player 1 and enemy 4 once");
   await Seconds(.3f);Check(Mathf.Approximately(dummy.currentHealth,26),"Trap does not damage every physics tick");
   trap.room.isCleared=true;await Seconds(.05f);Check(trap.Phase==RoomPulseTrap.TrapPhase.Safe,"Trap switches off after room clear");
   UnityEngine.Object.Destroy(dummy.gameObject);
   var barrel=UnityEngine.Object.FindObjectsByType<ExplosiveBarrel>().First();Place(p,(Vector2)barrel.transform.position+Vector2.left*1.5f);
   Immune(h,false);p.currentShield=p.maxShield;p.currentHealth=p.maxHealth;total=p.currentHealth+p.currentShield;
   dummy=Dummy(barrel.GetComponentInParent<DungeonRoom>(),(Vector2)barrel.transform.position+Vector2.right*1.5f);
   barrel.TakeDamage(1,Vector2.zero);await Seconds(.3f);
   Check(p.currentHealth+p.currentShield==total&&dummy.currentHealth==30,"Barrel warning fuse deals no damage");
   await Until(()=>barrel==null,"barrel explosion");await Seconds(.04f);
   Check(Mathf.Approximately(p.currentHealth+p.currentShield,total-2)&&Mathf.Approximately(dummy.currentHealth,18),"Barrel explosion damages player 2 and enemy 12");
   File.WriteAllText("AgentScripts/VerifyRoomMechanics-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=true,checks},Newtonsoft.Json.Formatting.Indented));
   GameManager.Instance.ReturnToLobby();return "PASS "+checks.Count+" checks, all eight connectors walked physically.";
  }catch(Exception e){
   Time.timeScale=1;File.WriteAllText("AgentScripts/VerifyRoomMechanics-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=false,error=e.ToString(),checks},Newtonsoft.Json.Formatting.Indented));return e.ToString();
  }
 }
}