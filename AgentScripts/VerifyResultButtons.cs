using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using DungeonCleaner.Player;using DungeonCleaner.Systems;
public static class VerifyResultButtons {
 static async Task Frames(int count){int f=Time.frameCount+count;var deadline=DateTime.UtcNow.AddSeconds(15);while(Time.frameCount<f){if(DateTime.UtcNow>deadline)throw new Exception("No frames");await Task.Delay(10);}}
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 public static async Task<string> Main(){
  try{
   UnityEngine.Object.FindAnyObjectByType<LobbyController>().StartRun();await Frames(3);
   var gm=GameManager.Instance;var p=gm.player;var health=p.GetComponent<PlayerHealth>();
   typeof(PlayerHealth).GetField("isInvincible",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(health,false);
   health.TakeDamage(10000,Vector2.zero);
   Check(health.IsDead&&gm.gameOverUI.gameObject.activeInHierarchy&&Time.timeScale==0,"Death opens result menu");
   gm.gameOverUI.restartButton.onClick.Invoke();await Frames(3);
   gm=GameManager.Instance;p=gm.player;
   Check(gm.CurrentState==GameState.Playing&&p.currentHealth==p.maxHealth&&!p.GetComponent<PlayerHealth>().IsDead&&!gm.gameOverUI.gameObject.activeInHierarchy,"Replay resets health and hides menu");
   Check(UpgradeDatabase.AllUpgrades.All(o=>UpgradeDatabase.Count(o.id)==0),"Replay clears upgrades");
   gm.TriggerVictory(true);Check(gm.gameOverUI.gameObject.activeInHierarchy&&Time.timeScale==0,"Victory opens result menu");
   gm.gameOverUI.lobbyButton.onClick.Invoke();await Frames(3);
   Check(UnityEngine.Object.FindAnyObjectByType<LobbyController>()!=null&&Time.timeScale==1,"Return to lobby button");
   UnityEngine.Object.FindAnyObjectByType<LobbyController>().StartRun();await Frames(3);
   GameManager.Instance.TriggerGameOver("Test");
   File.WriteAllText("AgentScripts/VerifyResultButtons-report.json","{\"success\":true,\"death\":true,\"replay\":true,\"victory\":true,\"lobby\":true,\"quitInvoked\":true}");
   GameManager.Instance.gameOverUI.quitButton.onClick.Invoke();
   return "PASS: death, replay, victory, lobby, quit button invoked";
  }catch(Exception e){File.WriteAllText("AgentScripts/VerifyResultButtons-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=false,error=e.ToString()}));return e.ToString();}
 }
}