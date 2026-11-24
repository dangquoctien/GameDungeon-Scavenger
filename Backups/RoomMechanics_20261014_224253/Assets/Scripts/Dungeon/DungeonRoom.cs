using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
namespace DungeonCleaner.Dungeon {
 public class DungeonRoom:MonoBehaviour {
  public int roomIndex;public bool isBossRoom,isCleared,isPlayerInside;
  public int totalWaves=2,currentWave,enemiesPerWave=4;
  public List<DoorController> doors=new List<DoorController>();
  public Transform[] enemySpawnPoints;
  public GameObject slimePrefab,dronePrefab,houndPrefab,kolPrefab,bossPrefab;
  public RoomEncounterDefinition encounter;
  public Sprite warningSprite;
  readonly List<EnemyBase> activeEnemies=new List<EnemyBase>();
  public int PendingEnemies{get;private set;}
  public int SpawnedEnemies{get;private set;}
  public int PeakAlive{get;private set;}
  public int AliveEnemies {get{activeEnemies.RemoveAll(e=>e==null||e.IsDead);return activeEnemies.Count;}}
  public static int NextRoomIndex{get;private set;}
  void Awake(){if(roomIndex==0)NextRoomIndex=0;}
  void OnTriggerStay2D(Collider2D other){if(other.GetComponent<PlayerController>()!=null)EnterRoom();}
  public void EnterRoom(){
   if(isCleared||isPlayerInside||roomIndex!=NextRoomIndex)return;
   isPlayerInside=true;CloseDoors();
   if(GameManager.Instance!=null)GameManager.Instance.currentRoomIndex=roomIndex;
   StartCoroutine(EncounterRoutine());
  }
  public void CloseDoors(){foreach(var d in doors)if(d!=null)d.SetDoorState(false);}
  public void OpenDoors(){foreach(var d in doors)if(d!=null)d.SetDoorState(true);}
  IEnumerator EncounterRoutine(){
   yield return new WaitForSeconds(1);
   if(isBossRoom){
    Vector3 pos=transform.position+Vector3.up*2;
    yield return Warning(pos,1.2f);
    var boss=Instantiate(bossPrefab,pos,Quaternion.identity).GetComponent<CMSBoss>();
    activeEnemies.Add(boss);SpawnedEnemies++;currentWave=1;
    while(boss!=null&&!boss.IsDead)yield return null;
    foreach(var e in activeEnemies)if(e!=null&&!e.IsDead)e.TakeDamage(100000,Vector2.zero);
    foreach(var p in FindObjectsByType<Combat.Projectile>(FindObjectsSortMode.None))if(!p.isPlayerProjectile)Destroy(p.gameObject);
    yield return new WaitForSeconds(1);
   }else{
    totalWaves=encounter.waveCounts.Length;
    foreach(int count in encounter.waveCounts){
     currentWave++;PendingEnemies=count;
     while(PendingEnemies>0||AliveEnemies>0){
      if(PendingEnemies>0&&AliveEnemies<=encounter.refillThreshold){
       int batch=Mathf.Min(PendingEnemies,Mathf.Min(encounter.batchSize,encounter.maxAlive-AliveEnemies));
       for(int i=0;i<batch;i++){
        Vector3 pos;
        if(!TrySpawnPosition(out pos)){yield return new WaitForSeconds(.25f);continue;}
        yield return Warning(pos,encounter.warningDuration);
        if(!IsSafe(pos)){i--;continue;}
        SpawnAt(pos);PendingEnemies--;
       }
      }
      yield return new WaitForSeconds(.15f);
     }
     yield return new WaitForSeconds(1);
    }
   }
   foreach(var p in FindObjectsByType<Combat.Projectile>(FindObjectsSortMode.None))if(!p.isPlayerProjectile)Destroy(p.gameObject);
   isCleared=true;NextRoomIndex=roomIndex+1;OpenDoors();
   var player=FindFirstObjectByType<PlayerStats>();
   if(player!=null){player.RestoreEnergy(40);if(player.currentHealth<player.maxHealth*.6f)player.Heal(1);}
   if(isBossRoom){if(player!=null)player.hasSecretUsb=true;GameManager.Instance?.TriggerVictory(true);}
   else GameManager.Instance?.upgradeUI?.ShowUpgradeSelection();
  }
  public void RegisterMinion(EnemyBase enemy){activeEnemies.Add(enemy);}
  void SpawnAt(Vector3 pos){
   var prefabs=new[]{slimePrefab,dronePrefab,houndPrefab,kolPrefab};
   int type=Random.Range(0,encounter.highestEnemyType+1);
   var enemy=Instantiate(prefabs[type],pos,Quaternion.identity).GetComponent<EnemyBase>();
   enemy.maxHealth*=encounter.healthScale;enemy.currentHealth=enemy.maxHealth;
   activeEnemies.Add(enemy);SpawnedEnemies++;PeakAlive=Mathf.Max(PeakAlive,AliveEnemies);
  }
  public bool TrySpawnPosition(out Vector3 pos){
   int start=Random.Range(0,enemySpawnPoints.Length);
   for(int i=0;i<enemySpawnPoints.Length;i++){
    pos=enemySpawnPoints[(start+i)%enemySpawnPoints.Length].position;
    if(IsSafe(pos))return true;
   }
   pos=transform.position;return false;
  }
  public bool IsSafe(Vector3 pos){
   var player=FindFirstObjectByType<PlayerController>();
   if(player!=null&&Vector2.Distance(player.transform.position,pos)<(encounter!=null?encounter.minPlayerDistance:3))return false;
   foreach(var c in Physics2D.OverlapCircleAll(pos,.55f))if(!c.isTrigger)return false;
   return true;
  }
  public IEnumerator Warning(Vector3 pos,float duration){
   var go=new GameObject("SpawnWarning");go.transform.position=pos;
   var sr=go.AddComponent<SpriteRenderer>();sr.sprite=warningSprite;sr.color=new Color(1,.25f,.12f,.8f);sr.sortingOrder=4;
   go.transform.localScale=Vector3.one*.8f;
   yield return new WaitForSeconds(duration);Destroy(go);
  }
 }
}