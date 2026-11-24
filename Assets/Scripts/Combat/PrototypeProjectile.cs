using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    [RequireComponent(typeof(Rigidbody2D),typeof(CircleCollider2D))]
    public class PrototypeProjectile : MonoBehaviour
    {
        public float Damage { get; private set; }
        private bool critical, poison, piercing, explosive, pool, spent;
        private Vector2 direction;
        private SoulKnightWeapon owner;
        private readonly HashSet<IDamageable> hitTargets=new HashSet<IDamageable>();
        public void Launch(Vector2 d,float damage,float speed,float range,bool crit,bool isPoison,bool pierce,
            bool explosion,bool poisonPool,Color color,SoulKnightWeapon source)
        {
            direction=d.normalized;Damage=damage;critical=crit;poison=isPoison;piercing=pierce;explosive=explosion;pool=poisonPool;owner=source;
            var rb=GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.linearVelocity=direction*Mathf.Max(0.1f,speed);
            transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            var sr=GetComponent<SpriteRenderer>();if(sr!=null) sr.color=color;
            Destroy(gameObject,Mathf.Max(0.05f,range/Mathf.Max(0.1f,speed)));
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if(spent || other.GetComponentInParent<PlayerHealth>()!=null) return;
            var target=other.GetComponentInParent<IDamageable>();
            if(target!=null && !target.IsDead) {
                if(!hitTargets.Add(target)) return;
                if(explosive) { Impact();return; }
                target.TakeDamage(Damage,direction*2f,critical);
                if(target.IsDead) owner?.NotifyKill();
                else if(poison) ApplyStatus(other,2f,5.5f,true);
                if(pool) { SpawnPool();pool=false; }
                if(!piercing) {spent=true;Destroy(gameObject);}
                return;
            }
            if(!other.isTrigger && target==null) Impact();
        }
        private void Impact()
        {
            if(spent) return;spent=true;
            CombatVfx.Burst(transform.position, explosive ? new Color(1f, 0.42f, 0.08f) : new Color(0.8f, 0.85f, 0.9f),
                explosive ? 22 : 7, explosive ? 4.5f : 2f, explosive ? 0.18f : 0.08f);
            if(explosive) {
                var seen=new HashSet<IDamageable>();
                foreach(var hit in Physics2D.OverlapCircleAll(transform.position,1.5f)) {
                    var t=hit.GetComponentInParent<IDamageable>();
                    if(t==null || t is PlayerHealth || t.IsDead || !seen.Add(t)) continue;
                    t.TakeDamage(Damage,((Vector2)(hit.transform.position-transform.position)).normalized*3f);
                    if(t.IsDead) owner?.NotifyKill();else if(Random.value<0.3f) ApplyStatus(hit,1f,3f,false);
                }
                var v=new GameObject("BomberExplosion");v.transform.position=transform.position;
                var sr=v.AddComponent<SpriteRenderer>();sr.sprite=GetComponent<SpriteRenderer>().sprite;sr.color=new Color(1,0.4f,0.1f,0.6f);sr.sortingOrder=20;
                v.transform.localScale=Vector3.one*2.5f;Destroy(v,0.15f);
            }
            if(pool) SpawnPool();
            Destroy(gameObject);
        }
        private void ApplyStatus(Collider2D hit,float tick,float duration,bool slow)
        {
            var enemy=hit.GetComponentInParent<Enemies.EnemyBase>();
            if(enemy==null) return;
            var status=enemy.GetComponent<EnemyStatusEffect>();if(status==null) status=enemy.gameObject.AddComponent<EnemyStatusEffect>();
            status.ApplyDamageOverTime(tick,duration,slow,owner);
        }
        private void SpawnPool()
        {
            var go=new GameObject("BlowpipePoisonPool");go.transform.position=transform.position;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=GetComponent<SpriteRenderer>().sprite;
            sr.color=new Color(0.25f,0.9f,0.2f,0.4f);sr.sortingOrder=-2;
            go.transform.localScale=Vector3.one*2f;
            var effect=go.AddComponent<PoisonPool>();effect.owner=owner;
            Destroy(go,3f);
        }
    }
}
