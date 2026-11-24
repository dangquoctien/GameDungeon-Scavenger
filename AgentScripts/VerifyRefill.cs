using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using DungeonCleaner.Player;using DungeonCleaner.Systems;using DungeonCleaner.Dungeon;using DungeonCleaner.Enemies;
public static class VerifyRefill {
 static async Task Wait(Func<bool> done){var end=DateTime.UtcNow.AddSeconds(20);while(!done()){if(DateTime.UtcNow>end)throw new Exception("Timeout");await Task.Delay(15);}}
 public static async Task<string> Main(){
  try{
   UnityEngine.Object.FindAnyObjectByType<LobbyController>().StartRun();
   await Wait(()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Game"&&GameManager.Instance!=null);
   await Task.Delay(50);
   var p=GameManager.Instance.player;var health=p.GetComponent<PlayerHealth>();typeof(PlayerHealth).GetField("isInvincible",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(health,true);
   p.GetComponent<PlayerController>().SetMovementInput(Vector2.zero);p.GetComponent<DungeonCleaner.Combat.SoulKnightWeapon>().enabled=false;
   var room=UnityEngine.Object.FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None).First(r=>r.roomIndex==7);
   typeof(DungeonRoom).GetProperty("NextRoomIndex").SetValue(null,7);
   p.GetComponent<Rigidbody2D>().position=(Vector2)room.transform.position+new Vector2(0,-2);Physics2D.SyncTransforms();room.EnterRoom();Time.timeScale=15;
   await Wait(()=>room.AliveEnemies==7);
   if(room.PendingEnemies!=3||room.PeakAlive>7)throw new Exception("Initial cap/budget");
   foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Where(e=>!e.IsDead).Take(5))e.TakeDamage(10000,Vector2.zero);
   await Wait(()=>room.SpawnedEnemies==10);
   if(room.AliveEnemies!=5||room.PendingEnemies!=0)throw new Exception("Refill count");
   while(!room.isCleared){
    foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))if(!e.IsDead)e.TakeDamage(10000,Vector2.zero);
    await Task.Delay(20);
   }
   if(room.SpawnedEnemies!=20||room.PeakAlive!=7)throw new Exception("Finite room result");
   var report=new{success=true,initialAlive=7,initialQueued=3,killedForRefill=5,refill=3,total=room.SpawnedEnemies,peak=room.PeakAlive};
   File.WriteAllText("AgentScripts/VerifyRefill-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
   return "PASS: cap 7, kill 5 -> refill 3, 20 total, room clear";
  }catch(Exception e){File.WriteAllText("AgentScripts/VerifyRefill-report.json",e.ToString());return e.ToString();}
 }
}