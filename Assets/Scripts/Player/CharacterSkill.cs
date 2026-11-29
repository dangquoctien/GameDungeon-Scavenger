using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    public enum CharacterArchetype { Knight, Rogue, Witch, Assassin }
    [RequireComponent(typeof(PlayerStats),typeof(PlayerController),typeof(PlayerDash))]
    public class CharacterSkill : MonoBehaviour
    {
        public CharacterArchetype archetype;
        public float skillCooldown=10f;
        [Tooltip("Chặn kích hoạt chiêu của nhân vật chính. Component vẫn bật để AI điều khiển KOL không bị kẹt trạng thái.")]
        public bool activationBlocked;
        public float CooldownRemaining { get; private set; }
        public float ActiveRemaining { get; private set; }
        public bool DualWieldActive => archetype==CharacterArchetype.Knight && ActiveRemaining>0;
        public bool IsInvulnerable => Time.time<invulnerableUntil ||
            (archetype==CharacterArchetype.Assassin && ActiveRemaining>0);
        public float MovementBonus => archetype==CharacterArchetype.Assassin && ActiveRemaining>0 ? 5f : 0f;
        private PlayerStats stats;
        private PlayerController controller;
        private PlayerDash dash;
        private PlayerHealth health;
        private SoulKnightWeapon weapon;
        private bool slashPending;
        private int resetCount;
        private float invulnerableUntil, resetRestUntil;
        private void Awake() {stats=GetComponent<PlayerStats>();controller=GetComponent<PlayerController>();dash=GetComponent<PlayerDash>();health=GetComponent<PlayerHealth>();weapon=GetComponent<SoulKnightWeapon>();}
        private bool CanAct => (health==null||!health.IsDead) && (GameManager.Instance==null||GameManager.Instance.CurrentState==GameState.Playing);
        private void Update()
        {
            if(!CanAct)return;
            if(ActiveRemaining>0) {
                ActiveRemaining=Mathf.Max(0,ActiveRemaining-Time.deltaTime);
                if(ActiveRemaining<=0) {CooldownRemaining=skillCooldown;slashPending=false;}
                if(archetype==CharacterArchetype.Assassin && slashPending && weapon!=null)
                    foreach(var hit in Physics2D.OverlapCircleAll(transform.position,1.5f))
                        if(hit.GetComponentInParent<EnemyBase>()!=null) {TryConsumeAssassinSlash(weapon.AimDirection);break;}
            } else {
                CooldownRemaining=Mathf.Max(0,CooldownRemaining-Time.deltaTime);
                if(CooldownRemaining<=0 && Time.time>=resetRestUntil)resetCount=0;
            }
            if (!activationBlocked && CompanionControlManager.IsPlayerControlled(controller) && ScavengerInput.GetKeyDown(KeyCode.E))
                TryActivate();
        }
        public bool TryActivate()
        {
            if(activationBlocked||!CanAct||ActiveRemaining>0||CooldownRemaining>0)return false;
            switch(archetype) {
                case CharacterArchetype.Knight: ActiveRemaining=5f;break;
                case CharacterArchetype.Rogue:
                    if(!dash.TrySkillDash(controller.FacingDirection,12f,0.35f))return false;
                    invulnerableUntil=Time.time+0.5f;ActiveRemaining=0.5f;break;
                case CharacterArchetype.Witch: CastLightning();CooldownRemaining=skillCooldown;break;
                case CharacterArchetype.Assassin: ActiveRemaining=2f;slashPending=true;break;
            }
            SoundManager.Instance?.PlaySound(SoundType.Skill);
            return true;
        }
        public void CancelDualWield() {if(!DualWieldActive)return;ActiveRemaining=0;CooldownRemaining=skillCooldown;}
        public bool TryConsumeAssassinSlash(Vector2 direction)
        {
            if(archetype!=CharacterArchetype.Assassin||ActiveRemaining<=0||!slashPending)return false;
            slashPending=false;
            var seen=new HashSet<IDamageable>();
            foreach(var hit in Physics2D.OverlapCircleAll(transform.position+(Vector3)direction*0.7f,1.5f)) {
                var target=hit.GetComponentInParent<IDamageable>();
                if(target==null||target is PlayerHealth||target.IsDead||!seen.Add(target))continue;
                target.TakeDamage(8f*stats.damageMultiplier,direction*5f);
                if(target.IsDead)NotifyKill();
            }
            DrawLine(transform.position,transform.position+(Vector3)direction*2f,new Color(0.8f,0.1f,0.25f),0.2f);
            return true;
        }
        public void NotifyKill()
        {
            if(DualWieldActive)ActiveRemaining=Mathf.Min(5,ActiveRemaining+0.5f);
            if(archetype==CharacterArchetype.Assassin&&ActiveRemaining>0&&resetCount<4) {
                resetCount++;resetRestUntil=Time.time+7f;ActiveRemaining=0;CooldownRemaining=0;slashPending=false;
                invulnerableUntil=Mathf.Max(invulnerableUntil,Time.time+1f);
            }
        }
        private void CastLightning()
        {
            var enemies=new List<EnemyBase>();
            foreach(var hit in Physics2D.OverlapCircleAll(transform.position,10f)) {
                var enemy=hit.GetComponentInParent<EnemyBase>();
                if(enemy!=null&&!enemy.IsDead&&!enemies.Contains(enemy))enemies.Add(enemy);
            }
            Vector3 from=transform.position;
            for(int jump=0;jump<5&&enemies.Count>0;jump++) {
                EnemyBase nearest=null;float distance=float.MaxValue;
                foreach(var enemy in enemies) {
                    float d=(enemy.transform.position-from).sqrMagnitude;
                    if(d>=distance || (jump>0 && d>36f))continue;
                    if(jump==0 && !HasLineOfSight(enemy))continue;
                    nearest=enemy;distance=d;
                }
                if(nearest==null)break;
                DrawLine(from,nearest.transform.position,Color.cyan,0.1f);
                nearest.TakeDamage(8f*stats.damageMultiplier,Vector2.zero);
                if(!nearest.IsDead) {
                    var effect=nearest.GetComponent<EnemyStatusEffect>();if(effect==null)effect=nearest.gameObject.AddComponent<EnemyStatusEffect>();
                    effect.Stun(2f);
                }
                from=nearest.transform.position;enemies.Remove(nearest);
                if(jump==0 && enemies.Count==0 && !nearest.IsDead)nearest.TakeDamage(16f*stats.damageMultiplier,Vector2.zero);
            }
        }
        private bool HasLineOfSight(EnemyBase enemy)
        {
            foreach(var hit in Physics2D.LinecastAll(transform.position,enemy.transform.position)) {
                if(hit.collider.isTrigger||hit.transform.IsChildOf(transform)||hit.transform==transform)continue;
                if(hit.collider.GetComponentInParent<EnemyBase>()!=null)continue;
                return false;
            }
            return true;
        }
        private void DrawLine(Vector3 from,Vector3 to,Color color,float width)
        {
            var go=new GameObject("SkillEffect");var line=go.AddComponent<LineRenderer>();
            line.positionCount=2;line.SetPosition(0,from);line.SetPosition(1,to);line.startWidth=width;line.endWidth=width*0.4f;
            line.startColor=color;line.endColor=color;line.sortingOrder=30;
            var sr=GetComponent<SpriteRenderer>();if(sr!=null)line.sharedMaterial=sr.sharedMaterial;
            Destroy(go,0.18f);
        }
    }
}
