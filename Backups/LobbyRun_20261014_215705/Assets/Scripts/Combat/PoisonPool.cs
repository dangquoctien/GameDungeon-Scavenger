using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Combat
{
    public class PoisonPool : MonoBehaviour
    {
        public SoulKnightWeapon owner;
        private float nextTick;
        private readonly HashSet<EnemyBase> seen=new HashSet<EnemyBase>();
        private void Update()
        {
            if(Time.time<nextTick)return;nextTick=Time.time+0.5f;seen.Clear();
            foreach(var hit in Physics2D.OverlapCircleAll(transform.position,1f)) {
                var enemy=hit.GetComponentInParent<EnemyBase>();
                if(enemy==null||enemy.IsDead||!seen.Add(enemy))continue;
                var status=enemy.GetComponent<EnemyStatusEffect>();if(status==null)status=enemy.gameObject.AddComponent<EnemyStatusEffect>();
                status.ApplyDamageOverTime(2,1f,true,owner);
            }
        }
    }
}
