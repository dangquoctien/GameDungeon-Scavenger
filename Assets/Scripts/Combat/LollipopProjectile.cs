using System.Collections;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Enemies;
namespace DungeonCleaner.Combat {
[RequireComponent(typeof(Rigidbody2D),typeof(CircleCollider2D),typeof(SpriteRenderer))]
public class LollipopProjectile:MonoBehaviour {
 public float launchSpeed=13f,lifetime=20f,pickupSpeed=1.5f,stunSeconds=1f;
 Rigidbody2D body; CircleCollider2D hitbox; Collider2D ownerCollider; LollipopRank rank; float bornAt,lastHitAt=-1f; bool collectible;
 public void Launch(Vector2 direction,LollipopRank owner,Collider2D ownerCollider) {
  rank=owner; this.ownerCollider=ownerCollider; bornAt=Time.time; body=GetComponent<Rigidbody2D>(); hitbox=GetComponent<CircleCollider2D>();
  body.gravityScale=0f; body.linearDamping=0.3f; body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
  body.linearVelocity=direction.normalized*launchSpeed;
  if(ownerCollider!=null) Physics2D.IgnoreCollision(hitbox,ownerCollider,true);
  Destroy(gameObject,lifetime);
 }
 void Update() {
  if(collectible||body==null)return;
  if(Time.time-bornAt>0.4f&&body.linearVelocity.magnitude<=pickupSpeed) {
   collectible=true; body.linearVelocity=Vector2.zero; body.bodyType=RigidbodyType2D.Kinematic;
   hitbox.isTrigger=true; if(ownerCollider!=null) Physics2D.IgnoreCollision(hitbox,ownerCollider,false); GetComponent<SpriteRenderer>().color=new Color(1f,0.65f,0.9f,1f);
  }
 }
 void OnCollisionEnter2D(Collision2D collision) {
  if(collectible||Time.time-lastHitAt<0.12f)return;
  var target=collision.collider.GetComponent<IDamageable>()??collision.collider.GetComponentInParent<IDamageable>();
  if(target==null||target is PlayerHealth||target.IsDead)return;
  lastHitAt=Time.time; bool critical=Random.value<(rank!=null?rank.CritChance:0.2f);
  target.TakeDamage(rank!=null?rank.Damage:25f,body.linearVelocity.normalized*4f,critical);
  if(critical) {var enemy=collision.collider.GetComponentInParent<EnemyBase>();
   if(enemy!=null) {var stun=enemy.GetComponent<LollipopStun>();
    if(stun==null)stun=enemy.gameObject.AddComponent<LollipopStun>(); stun.Apply(stunSeconds);}}
 }
 void OnTriggerEnter2D(Collider2D other) {
  if(!collectible||rank==null)return;
  var player=other.GetComponentInParent<PlayerStats>();
  if(player!=null&&player==rank.GetComponent<PlayerStats>()){rank.Collect();Destroy(gameObject);}
 }
}
public class LollipopRank:MonoBehaviour {
 public int rank; public float buffDuration=7f; float expiresAt; PlayerStats stats;
 public float Damage=>rank==0?25f:rank==5?39f:25f+3f*rank;
 public float CritChance=>(20f+8f*rank)/100f;
 void Awake(){stats=GetComponent<PlayerStats>();}
 void Update(){if(rank>0&&Time.time>=expiresAt)rank=0;}
 public void Collect(){rank=Mathf.Min(5,rank+1);expiresAt=Time.time+buffDuration;
  if(stats!=null){stats.RestoreEnergy(21f);stats.RestoreShieldWithoutDelay(1f);}
  if(rank==5)StartCoroutine(Whirlwind());}
 IEnumerator Whirlwind(){for(int i=0;i<5;i++){foreach(var hit in Physics2D.OverlapCircleAll(transform.position,2f)){
  var target=hit.GetComponent<IDamageable>()??hit.GetComponentInParent<IDamageable>();
  if(target!=null&&!(target is PlayerHealth)&&!target.IsDead)
   target.TakeDamage(8f,(hit.transform.position-transform.position).normalized*2f,false);
  }yield return new WaitForSeconds(0.2f);}}
}
public class LollipopStun:MonoBehaviour {
 EnemyBase enemy; float until; Coroutine routine;
 public void Apply(float duration){if(enemy==null)enemy=GetComponent<EnemyBase>();
  until=Mathf.Max(until,Time.time+duration);if(enemy!=null)enemy.enabled=false;
  if(routine==null)routine=StartCoroutine(Recover());}
 IEnumerator Recover(){while(Time.time<until)yield return null;
  if(enemy!=null)enemy.enabled=true;routine=null;Destroy(this);}
}
}