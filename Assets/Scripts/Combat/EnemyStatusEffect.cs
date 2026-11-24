using UnityEngine;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Combat
{
    public class EnemyStatusEffect : MonoBehaviour
    {
        private EnemyBase enemy;
        private Rigidbody2D rb;
        private float poisonUntil,burnUntil,nextPoison,nextBurn,poisonDamage,burnDamage,stunUntil;
        private float originalSpeed;
        private bool slowed,stunned,wasEnabled;
        private SoulKnightWeapon owner;
        private void Awake() {enemy=GetComponent<EnemyBase>();rb=GetComponent<Rigidbody2D>();}
        public void ApplyDamageOverTime(float damage,float duration,bool slow,SoulKnightWeapon source)
        {
            if(enemy==null || enemy.IsDead) return;
            owner=source;
            if(slow) {
                poisonDamage=damage;poisonUntil=Mathf.Max(poisonUntil,Time.time+duration);
                if(!slowed) {originalSpeed=enemy.moveSpeed;enemy.moveSpeed*=0.5f;slowed=true;}
            } else {burnDamage=damage;burnUntil=Mathf.Max(burnUntil,Time.time+duration);}
        }
        public void Stun(float duration)
        {
            if(enemy==null || enemy.IsDead) return;
            stunUntil=Mathf.Max(stunUntil,Time.time+duration);
            if(!stunned) {wasEnabled=enemy.enabled;enemy.enabled=false;stunned=true;}
            if(rb!=null) rb.linearVelocity=Vector2.zero;
        }
        private void Update()
        {
            if(enemy==null || enemy.IsDead) return;
            if(poisonUntil>Time.time && Time.time>=nextPoison) {nextPoison=Time.time+0.5f;Hit(poisonDamage);}
            if(burnUntil>Time.time && Time.time>=nextBurn) {nextBurn=Time.time+0.5f;Hit(burnDamage);}
            if(slowed && Time.time>=poisonUntil) {enemy.moveSpeed=originalSpeed;slowed=false;}
            if(stunned && Time.time>=stunUntil) {enemy.enabled=wasEnabled;stunned=false;}
        }
        private void FixedUpdate() {if(stunned && rb!=null) rb.linearVelocity=Vector2.zero;}
        private void Hit(float amount) {if(enemy.IsDead)return;enemy.TakeDamage(amount,Vector2.zero);if(enemy.IsDead)owner?.NotifyKill();}
        private void OnDisable() {if(enemy==null)return;if(slowed)enemy.moveSpeed=originalSpeed;if(stunned&&!enemy.IsDead)enemy.enabled=wasEnabled;slowed=false;stunned=false;}
    }
}
