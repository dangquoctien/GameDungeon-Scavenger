using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.UI;using UnityEngine.SceneManagement;
using DungeonCleaner.Systems;using DungeonCleaner.Dungeon;using DungeonCleaner.Player;using DungeonCleaner.Combat;using DungeonCleaner.Enemies;
public static class VerifyLobbyRun {
 static List<object> checks=new List<object>();
 static void Check(bool ok,string label,object detail=null){checks.Add(new{label,ok,detail});if(!ok)throw new Exception(label);}
 static async Task Advance(float scaledSeconds){
  float until=Time.time+scaledSeconds;var deadline=DateTime.UtcNow.AddSeconds(30);
  while(Time.time<until){if(DateTime.UtcNow>deadline)throw new Exception("Frames stalled "+Time.time);await Task.Delay(15);}
 }
 public static async Task<string> Main(){
  try{
   var lobby=UnityEngine.Object.FindAnyObjectByType<LobbyController>();Check(lobby!=null,"Lobby ready");
   Check(UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length==0,"Lobby has no enemies");
   lobby.SelectCharacter(2);lobby.SelectWeapon(2);
   Check(RunSession.Character==lobby.characters[2]&&RunSession.Weapon==lobby.weapons[2],"Lobby choices stored");
   var hero=lobby.player.GetComponent<PlayerStats>();float before=hero.currentHealth+hero.currentShield;lobby.player.GetComponent<PlayerHealth>().TakeDamage(99,Vector2.zero);
   Check(Mathf.Approximately(before,hero.currentHealth+hero.currentShield),"Lobby damage ignored");
   lobby.StartRun();
   await Task.Delay(300);
   while(SceneManager.GetActiveScene().name!="Game"||UnityEngine.Object.FindAnyObjectByType<GameManager>()==null)await Task.Delay(30);
   await Advance(.15f);
   var player=UnityEngine.Object.FindAnyObjectByType<PlayerStats>();var health=player.GetComponent<PlayerHealth>();
   var weapon=player.GetComponent<SoulKnightWeapon>();
   Check(player.GetComponent<CharacterLoadout>().character==RunSession.Character&&weapon.CurrentWeapon.type==WeaponType.BowPlus,"Selections carried into game");
   float hp=player.currentHealth,shield=player.currentShield;health.TakeDamage(2,Vector2.zero);
   Check(!health.IsDead&&Mathf.Approximately(hp,player.currentHealth)&&Mathf.Approximately(shield-2,player.currentShield),"2 damage safely absorbed by Witch shield");
   typeof(PlayerHealth).GetField("isInvincible",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(health,true);
   player.GetComponent<PlayerController>().SetMovementInput(Vector2.zero);weapon.enabled=false;
   var rooms=UnityEngine.Object.FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None).OrderBy(r=>r.roomIndex).ToArray();
   Check(rooms.Length==9&&rooms.Take(8).Sum(r=>r.encounter.TotalEnemies)==104,"Nine rooms and 104 regular enemies");
   rooms[3].EnterRoom();Check(!rooms[3].isPlayerInside,"Cannot skip rooms");
   int kills=0;Time.timeScale=20;
   for(int index=0;index<8;index++){
    var room=rooms[index];var body=player.GetComponent<Rigidbody2D>();body.position=(Vector2)room.transform.position+new Vector2(0,-2);Physics2D.SyncTransforms();room.EnterRoom();
    int peak=0;var deadline=DateTime.UtcNow.AddSeconds(60);
    while(!room.isCleared){
     foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)){
      if(e.IsDead)continue;
      Check(Vector2.Distance(e.transform.position,player.transform.position)>1.5f,"Spawn clear of player");
      e.TakeDamage(100000,Vector2.zero);kills++;
     }
     peak=Mathf.Max(peak,room.PeakAlive);
     if(DateTime.UtcNow>deadline)throw new Exception("Room timeout "+index+" pending "+room.PendingEnemies);
     await Task.Delay(25);
    }
    Check(room.SpawnedEnemies==room.encounter.TotalEnemies&&peak<=room.encounter.maxAlive,"Finite budget and cap room "+(index+1),new{spawned=room.SpawnedEnemies,peak,cap=room.encounter.maxAlive});
    var ui=GameManager.Instance.upgradeUI;
    Check(ui.HasPendingChoice&&Time.timeScale==0,"Upgrade pauses after room "+(index+1));
    Check(ui.CurrentOptions.Select(o=>o.id).Distinct().Count()==3,"Three distinct upgrade options");
    string id=ui.CurrentOptions[0].id;int count=UpgradeDatabase.Count(id);
    ui.ChooseOption(0);ui.ChooseOption(0);
    Check(UpgradeDatabase.Count(id)==count+1&&!ui.HasPendingChoice&&Time.timeScale==1,"Upgrade applies once and resumes");
    Time.timeScale=20;
   }
   Check(kills==104,"Killed exactly 104 regular enemies",kills);
   var bossRoom=rooms[8];player.GetComponent<Rigidbody2D>().position=(Vector2)bossRoom.transform.position+new Vector2(0,-3);Physics2D.SyncTransforms();bossRoom.EnterRoom();
   CMSBoss boss=null;var bossDeadline=DateTime.UtcNow.AddSeconds(15);
   while(boss==null){boss=UnityEngine.Object.FindAnyObjectByType<CMSBoss>();if(DateTime.UtcNow>bossDeadline)throw new Exception("No boss");await Task.Delay(20);}
   await Advance(.2f);Check(boss.currentPhase==1,"Boss phase 1");
   boss.currentHealth=boss.maxHealth*.6f;await Advance(.2f);Check(boss.currentPhase==2,"Boss phase 2");
   boss.currentHealth=boss.maxHealth*.3f;await Advance(.2f);Check(boss.currentPhase==3,"Boss phase 3");
   float until=Time.time+40;int minionPeak=0,bulletCount=0;
   while(Time.time<until){
    var adds=UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Where(e=>e!=boss&&!e.IsDead).ToArray();
    minionPeak=Mathf.Max(minionPeak,adds.Length);
    foreach(var p in UnityEngine.Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))if(!p.isPlayerProjectile){Check(p.damage<=2,"Enemy bullet damage at most 2");bulletCount++;}
    foreach(var e in adds)e.TakeDamage(100000,Vector2.zero);
    await Task.Delay(30);
   }
   Check(boss.spawnedMinions==4&&minionPeak<=3,"Boss minions finite and capped",new{boss.spawnedMinions,minionPeak,bulletCount});
   boss.TakeDamage(100000,Vector2.zero);
   var deadlineVictory=DateTime.UtcNow.AddSeconds(15);
   while(GameManager.Instance.CurrentState!=GameState.Victory){if(DateTime.UtcNow>deadlineVictory)throw new Exception("No victory");await Task.Delay(20);}
   Check(GameManager.Instance.gameOverUI.gameObject.activeInHierarchy&&player.hasSecretUsb,"Victory panel and story flag");
   Check(UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).All(e=>e.IsDead),"No surviving enemies after boss death");
   RunSession.Lobby();await Task.Delay(300);
   while(SceneManager.GetActiveScene().name!="Lobby")await Task.Delay(20);
   await Advance(.1f);
   Check(UnityEngine.Object.FindAnyObjectByType<LobbyController>()!=null&&Time.timeScale==1,"Returns to lobby");
   Check(UpgradeDatabase.AllUpgrades.All(o=>UpgradeDatabase.Count(o.id)==0),"Upgrades reset for next run");
   File.WriteAllText("AgentScripts/VerifyLobbyRun-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=true,checks},Newtonsoft.Json.Formatting.Indented));
   return "PASS "+checks.Count+" checks";
  }catch(Exception e){
   Time.timeScale=1;File.WriteAllText("AgentScripts/VerifyLobbyRun-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=false,error=e.ToString(),checks},Newtonsoft.Json.Formatting.Indented));return e.ToString();
  }
 }
}