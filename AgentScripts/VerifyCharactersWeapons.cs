using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

public static class VerifyCharactersWeapons
{
    private static readonly List<GameObject> created=new List<GameObject>();
    private static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    private static async Task Wait(int milliseconds)
    {
        float started=Time.unscaledTime;
        int frame=Time.frameCount;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while((Time.unscaledTime-started)*1000f<milliseconds || Time.frameCount<frame+3)
        {
            if(timer.ElapsedMilliseconds>8000)throw new InvalidOperationException("Player loop stalled during async verification: frame "+Time.frameCount+" initial "+frame+" elapsed "+(Time.unscaledTime-started));
            await Task.Delay(15);
        }
    }
    public static async Task<string> Run()
    {
        Check(Application.isPlaying,"Play Mode required.");
        int firstFrame=Time.frameCount;
        var report=new Dictionary<string,object>();
        var roots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        foreach(var root in roots)
            if(root.name.StartsWith("DungeonRoom")||root.name=="Player_Cleaner404"||root.name=="Canvas")root.SetActive(false);
        foreach(var enemy in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))enemy.gameObject.SetActive(false);
        if(GameManager.Instance!=null)GameManager.Instance.SetState(GameState.Playing);
        Time.timeScale=1;
        var actors=new List<GameObject>();
        try
        {
            for(int i=0;i<4;i++)
            {
                string name=new[]{"Knight","Rogue","Witch","Assassin"}[i];
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/PF_Player_"+name+".prefab");
                Check(prefab!=null,"Missing prefab "+name);
                var actor=UnityEngine.Object.Instantiate(prefab,new Vector3(1000+i*100,1000,0),Quaternion.identity);
                actors.Add(actor);created.Add(actor);
                var controller=actor.GetComponent<PlayerController>();
                var stats=actor.GetComponent<PlayerStats>();
                var body=actor.GetComponent<Rigidbody2D>();
                controller.SetMovementInput(Vector2.right);
                await Wait(120);
                Check(body.interpolation==RigidbodyInterpolation2D.Interpolate,name+" interpolation");
                Check(Mathf.Abs(body.linearVelocity.magnitude-6.5f)<0.1f,name+" horizontal speed: velocity="+body.linearVelocity+" input="+controller.MoveInput+" state="+GameManager.Instance.CurrentState+" frame="+Time.frameCount);
                Vector2 start=body.position;float startTime=Time.fixedTime;
                await Wait(300);
                float distance=(body.position-start).magnitude;
                float expected=(Time.fixedTime-startTime)*stats.moveSpeed;
                Check(Mathf.Abs(distance-expected)<0.2f,name+" movement rate differs from fixed time");
                controller.SetMovementInput(new Vector2(1,1));await Wait(100);
                Check(Mathf.Abs(body.linearVelocity.magnitude-stats.moveSpeed)<0.1f,name+" diagonal speed boost");
                controller.SetMovementInput(Vector2.left);await Wait(100);
                Check(body.linearVelocity.x< -6.3f,name+" turn response");
                Check(actor.GetComponent<PlayerDash>().TryDash(),name+" dash activation");
                float lowest=float.MaxValue;bool sawDash=false;
                for(int sample=0;sample<18;sample++) {
                    await Wait(22);
                    float speed=body.linearVelocity.magnitude;
                    lowest=Mathf.Min(lowest,speed);
                    if(speed>12)sawDash=true;
                }
                Check(sawDash&&lowest>6f,name+" dash-to-walk zero velocity gap");
                controller.SetMovementInput(Vector2.zero);await Wait(80);
                Check(body.linearVelocity.magnitude<0.01f,name+" idle stopping");
                Check(actor.GetComponent<Animator>().GetBool("IsMoving")==false,name+" idle animation");
                report[name]=new{movement=true,diagonal=true,turn=true,dashNoZeroGap=true,minimumDashSpeed=lowest,displacementError=Mathf.Abs(distance-expected)};
            }
            Check(Time.frameCount>firstFrame,"Player loop is not advancing.");
            report["frameAdvance"]=Time.frameCount-firstFrame;

            var knight=actors[0];
            var weapon=knight.GetComponent<SoulKnightWeapon>();
            var knightSkill=knight.GetComponent<CharacterSkill>();
            var knightStats=knight.GetComponent<PlayerStats>();
            weapon.SelectWeaponIndex(weapon.inventory.FindIndex(w=>w.type==WeaponType.Broom));
            Check(knightSkill.TryActivate(),"Knight skill");
            float energyBefore=knightStats.currentEnergy;
            int bulletsBefore=UnityEngine.Object.FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None).Length;
            Check(weapon.TryAttack(),"Knight shot");
            int bulletsAfter=UnityEngine.Object.FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None).Length;
            Check(bulletsAfter-bulletsBefore==2 && Mathf.Approximately(energyBefore-knightStats.currentEnergy,2),"Knight dual wield energy/projectiles");
            knightSkill.CancelDualWield();
            report["knightDualWield"]=true;

            var rogue=actors[1];var rogueSkill=rogue.GetComponent<CharacterSkill>();
            Check(rogueSkill.TryActivate(),"Rogue skill");
            var rogueStats=rogue.GetComponent<PlayerStats>();float effectiveHP=rogueStats.currentHealth+rogueStats.currentShield;
            rogue.GetComponent<PlayerHealth>().TakeDamage(100,Vector2.zero);
            Check(Mathf.Approximately(effectiveHP,rogueStats.currentHealth+rogueStats.currentShield),"Rogue invulnerability");
            await Wait(600);
            Check(!rogueSkill.IsInvulnerable&&rogueSkill.CooldownRemaining>0,"Rogue skill expiry/cooldown");
            report["rogueDodge"]=true;

            var witch=actors[2];var witchEnemies=new List<EnemyBase>();
            for(int i=0;i<3;i++)witchEnemies.Add(Enemy(witch.transform.position+new Vector3(3+i*2,0,0),100));
            Check(witch.GetComponent<CharacterSkill>().TryActivate(),"Witch skill");
            Check(witchEnemies.All(e=>e.currentHealth<100),"Lightning did not chain");
            Check(witchEnemies.All(e=>e.GetComponent<EnemyStatusEffect>()!=null),"Lightning did not stun");
            report["witchLightning"]=true;

            var assassin=actors[3];
            var victim=Enemy(assassin.transform.position+Vector3.right,4);
            var assassinSkill=assassin.GetComponent<CharacterSkill>();
            Check(assassinSkill.TryActivate(),"Assassin skill");
            Check(assassinSkill.TryConsumeAssassinSlash(Vector2.right),"Assassin slash");
            Check(victim.IsDead&&assassinSkill.CooldownRemaining==0&&assassinSkill.IsInvulnerable,"Assassin kill reset");
            report["assassinDarkBlade"]=true;

            // Charge on the real Update/input path, not by directly editing charge internals.
            knightStats.currentEnergy=500;knightStats.critChance=0;
            weapon.SelectWeaponIndex(weapon.inventory.FindIndex(w=>w.type==WeaponType.BowPlus));
            weapon.CurrentWeapon.criticalChance=0;weapon.CurrentWeapon.chargedCriticalChance=0;
            weapon.SetAttackHeld(true);await Wait(1650);weapon.SetAttackHeld(false);await Wait(70);
            var arrows=UnityEngine.Object.FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None);
            Check(arrows.Any(p=>Mathf.Abs(p.Damage-25)<0.01f),"Bow Plus full charge damage");
            report["bowCharge"]=true;

            weapon.SelectWeaponIndex(weapon.inventory.FindIndex(w=>w.type==WeaponType.Blowpipe));
            weapon.CurrentWeapon.criticalChance=0;
            weapon.SetAttackHeld(true);await Wait(1650);weapon.SetAttackHeld(false);await Wait(70);
            Check(UnityEngine.Object.FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None).Any(p=>Mathf.Abs(p.Damage-12)<0.01f),"Blowpipe perfect charge");
            report["blowpipeCharge"]=true;

            weapon.SelectWeaponIndex(weapon.inventory.FindIndex(w=>w.type==WeaponType.Bomber));
            weapon.SetAttackHeld(true);await Wait(3600);weapon.SetAttackHeld(false);
            Check(UnityEngine.Object.FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None).Any(p=>Mathf.Abs(p.Damage-3)<0.01f),"Bomber sustained missiles");
            report["bomberSustainedFire"]=true;

            // Wall contact: slide at constant input, then dash into the same static wall.
            var mover=rogue.GetComponent<PlayerController>();var rb=rogue.GetComponent<Rigidbody2D>();
            Vector2 origin=rb.position;
            var wall=new GameObject("VerificationWall");created.Add(wall);
            wall.transform.position=new Vector3(origin.x+1.3f,origin.y,0);
            wall.AddComponent<BoxCollider2D>().size=new Vector2(0.2f,20f);
            mover.SetMovementInput(Vector2.right);await Wait(350);
            Check(rb.position.x<origin.x+1.2f,"Character passed through wall");
            float y=rb.position.y;mover.SetMovementInput(new Vector2(1,1));await Wait(250);
            Check(rb.position.y>y+0.7f,"Character stuck while sliding along wall");
            mover.SetMovementInput(Vector2.right);await Wait(60);
            Check(rogue.GetComponent<PlayerDash>().TryDash(),"Wall dash trigger");
            await Wait(250);
            Check(rb.position.x<origin.x+1.2f,"Dash tunneled through wall");
            report["wallSlideAndDashCollision"]=true;
            report["success"]=true;
            return Newtonsoft.Json.JsonConvert.SerializeObject(report);
        }
        finally
        {
            foreach(var obj in created)if(obj!=null)UnityEngine.Object.Destroy(obj);
            created.Clear();
            foreach(var root in roots)if(root!=null)root.SetActive(true);
        }
    }

    public static async Task<string> RunCombat()
    {
        Check(Application.isPlaying,"Play Mode required.");
        var roots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        foreach(var root in roots)if(root.name.StartsWith("DungeonRoom")||root.name=="Player_Cleaner404"||root.name=="Canvas")root.SetActive(false);
        GameManager.Instance?.SetState(GameState.Playing);
        try {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/PF_Player_Knight.prefab");
            var actor=UnityEngine.Object.Instantiate(prefab,new Vector3(1500,1500,0),Quaternion.identity);created.Add(actor);
            await Wait(100);
            var inventory=actor.GetComponent<SoulKnightWeapon>();inventory.enabled=false;
            inventory.aimPivot.rotation=Quaternion.identity;
            var stats=actor.GetComponent<PlayerStats>();stats.critChance=0;
            inventory.SelectWeaponIndex(inventory.inventory.FindIndex(w=>w.type==WeaponType.Broom));
            inventory.CurrentWeapon.criticalChance=0;
            var first=Enemy(actor.transform.position+Vector3.right*3,100);
            var second=Enemy(actor.transform.position+Vector3.right*5,100);
            first.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeAll;
            second.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeAll;
            Check(inventory.TryAttack(),"Broom fire");
            await Wait(400);
            Check(first.currentHealth<100&&second.currentHealth<100,"Broom projectile failed to pierce both targets");
            float initialHP=stats.currentHealth+stats.currentShield;
            var projectilePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Projectiles/PF_Projectile_Prototype.prefab");
            var dart=UnityEngine.Object.Instantiate(projectilePrefab,actor.transform.position+Vector3.right,Quaternion.identity);created.Add(dart);
            float before=first.currentHealth;
            dart.GetComponent<PrototypeProjectile>().Launch(Vector2.right,12,18,18,true,true,false,false,true,Color.green,inventory);
            await Wait(350);
            Check(first.currentHealth<before-12,"Poison damage-over-time missing");
            Check(first.GetComponent<EnemyStatusEffect>()!=null&&first.moveSpeed<3,"Poison slow missing");
            Check(UnityEngine.Object.FindObjectsByType<PoisonPool>(FindObjectsSortMode.None).Length>0,"Perfect Blowpipe pool missing");
            var nearby=Enemy(actor.transform.position+Vector3.right*4,100);
            nearby.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeAll;
            var missile=UnityEngine.Object.Instantiate(projectilePrefab,actor.transform.position+Vector3.right,Quaternion.identity);created.Add(missile);
            missile.GetComponent<PrototypeProjectile>().Launch(Vector2.right,3,10,18,false,false,false,true,false,Color.red,inventory);
            await Wait(400);
            Check(nearby.currentHealth<100,"Bomber explosion missed nearby target");
            Check(Mathf.Approximately(initialHP,stats.currentHealth+stats.currentShield),"Player hurt by own projectile");
            var pickupPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/Loadouts/PF_Weapon_BowPlus.prefab");
            var pickup=UnityEngine.Object.Instantiate(pickupPrefab,actor.transform.position,Quaternion.identity);
            created.Add(pickup);
            await Wait(150);
            Check(pickup==null&&inventory.CurrentWeapon.type==WeaponType.BowPlus,"Weapon pickup equip failed");
            return "{\"success\":true,\"broomPiercing\":true,\"poisonAndSlow\":true,\"poisonPool\":true,\"bomberAOE\":true,\"ownerSafety\":true,\"weaponPickup\":true}";
        } finally {
            foreach(var obj in created)if(obj!=null)UnityEngine.Object.Destroy(obj);
            created.Clear();
            foreach(var root in roots)if(root!=null)root.SetActive(true);
        }
    }

    private static EnemyBase Enemy(Vector3 position,float hp)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/PF_Enemy_BioSlime.prefab");
        var go=UnityEngine.Object.Instantiate(prefab,position,Quaternion.identity);created.Add(go);
        var enemy=go.GetComponent<EnemyBase>();enemy.enabled=false;enemy.maxHealth=hp;enemy.currentHealth=hp;
        enemy.crystalDropChance=enemy.energyDropChance=enemy.healthDropChance=0;
        return enemy;
    }
}
