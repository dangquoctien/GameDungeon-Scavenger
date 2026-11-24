using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.UI;

public static class BuildCharactersWeapons
{
    private static readonly string[] CharacterNames={"Knight","Rogue","Witch","Assassin"};
    private static readonly string[] WeaponNames={"Blowpipe","Bomber","BowPlus","Broom"};
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before building assets.");
        foreach(var p in new[]{"Assets/ScriptableObjects/Characters","Assets/ScriptableObjects/Weapons","Assets/Prefabs/Characters","Assets/Prefabs/Weapons/Loadouts","Assets/Animations/Characters","Assets/Physics","Assets/Resources/Projectiles","Assets/Documentation"})
            Directory.CreateDirectory(p);
        AssetDatabase.Refresh();
        var source=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if(source==null)throw new InvalidOperationException("No scene player found.");
        var material=Asset<PhysicsMaterial2D>("Assets/Physics/PM_PlayerSlide.asset");
        material.friction=0;material.bounciness=0;EditorUtility.SetDirty(material);
        CreateProjectile();
        var weaponDefinitions=CreateWeapons();
        var definitions=new List<CharacterDefinition>();
        for(int i=0;i<4;i++)
        {
            string name=CharacterNames[i];
            var definition=Asset<CharacterDefinition>("Assets/ScriptableObjects/Characters/CD_"+name+".asset");
            definition.characterId=name.ToLowerInvariant();definition.displayName=name;
            definition.archetype=(CharacterArchetype)i;
            definition.description=new[]{"Dual Wield: duplicate current weapon for five seconds.","Dodge: forward roll with a brief invulnerability window.","Lightning Strike: chain lightning to visible nearby enemies.","Dark Blade: speed up, evade damage and slash; kills can reset the skill."}[i];
            definition.maxHealth=new[]{6,5,3,4}[i];definition.maxShield=new[]{5,3,5,4}[i];
            definition.maxEnergy=i==2?240:180;definition.moveSpeed=6.5f;
            definition.criticalChance=new[]{0.05f,0.1f,0f,0.1f}[i];
            definition.dashSpeed=16f;definition.dashDuration=0.18f;definition.dashCooldown=1.5f;
            definition.skillCooldown=new[]{10f,2.5f,6f,11f}[i];
            string art="Assets/Undead Survivor/Sprites/Farmer "+i+".png";
            definition.idleSprite=SpriteNamed(art,"Stand 0");
            definition.animatorController=CreateAnimations(name,art);
            int[] order=i==0?new[]{1,3,2,0}:i==1?new[]{2,0,3,1}:i==2?new[]{3,0,2,1}:new[]{0,2,3,1};
            definition.startingWeapons=order.Select(index=>weaponDefinitions[index]).ToArray();
            EditorUtility.SetDirty(definition);definitions.Add(definition);
            var instance=UnityEngine.Object.Instantiate(source.gameObject);
            instance.name="Player_"+name;
            instance.transform.position=Vector3.zero;
            ConfigurePlayer(instance,definition,material);
            string path="Assets/Prefabs/Characters/PF_Player_"+name+".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance,path);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        // Retain the scene's player identity so HUD, camera and GameManager references remain intact.
        ConfigurePlayer(source.gameObject,definitions[0],material);
        ConfigureHUD(source.gameObject);
        EditorSceneManager.MarkSceneDirty(source.gameObject.scene);
        EditorSceneManager.SaveScene(source.gameObject.scene);
        WriteDocumentation();
        AssetDatabase.SaveAssets();
        return "Created 4 character definitions, 4 playable prefabs, 4 weapon definitions/pickups, animations, projectile, skill controls. Scene player: Knight.";
    }

    private static T Asset<T>(string path) where T:UnityEngine.Object
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(value!=null)return value;
        if(typeof(T)==typeof(PhysicsMaterial2D))value=new PhysicsMaterial2D() as T;
        else value=ScriptableObject.CreateInstance(typeof(T)) as T;
        AssetDatabase.CreateAsset(value,path);return value;
    }
    private static Sprite SpriteNamed(string path,string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s=>s.name==name);
    }
    private static Sprite WeaponSprite(string prefab)
    {
        var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/"+prefab+".prefab");
        return go.GetComponentInChildren<SpriteRenderer>(true).sprite;
    }
    private static WeaponDefinition[] CreateWeapons()
    {
        var result=new WeaponDefinition[4];
        for(int i=0;i<4;i++) {
            var d=Asset<WeaponDefinition>("Assets/ScriptableObjects/Weapons/WD_"+WeaponNames[i]+".asset");
            d.id=WeaponNames[i].ToLowerInvariant();
            d.description=new[]{"Charge and release; critical hits poison; a timed perfect shot leaves a poison pool. Timing is tunable prototype data.",
                "Sustained fire accelerates; after six bullets, each shot includes three explosive missiles.",
                "Hold and release to charge an arrow from 6 to 25 base damage.",
                "Rapid fire with multicolored piercing bullets. Uses a placeholder sprite."}[i];
            d.data=new WeaponData {
                weaponName=i==2?"Bow Plus":WeaponNames[i],
                type=new[]{WeaponType.Blowpipe,WeaponType.Bomber,WeaponType.BowPlus,WeaponType.Broom}[i],
                damage=new[]{6f,4f,6f,3f}[i],energyCost=new[]{3f,2f,5f,1f}[i],
                attackRate=new[]{0.18f,0.625f,0.15f,1f/6f}[i],
                range=18f,projectileSpeed=new[]{18f,18f,23f,20f}[i],
                criticalChance=new[]{0.6f,0.32f,0f,0.05f}[i],
                maxChargeTime=i==0?1.8f:1.5f,chargedDamage=i==0?12f:25f,chargedCriticalChance=0.75f,
                spreadDegrees=new[]{5f,5f,0f,15f}[i],sustainedAttackRate=1f/3.5f,
                rarity=new[]{"Rare","Legendary","Rare","Uncommon"}[i],
                bulletColor=new[]{new Color(0.3f,1f,0.3f),new Color(1f,0.6f,0.1f),new Color(0.6f,0.9f,1f),Color.magenta}[i],
                weaponSprite=WeaponSprite(new[]{"PF_Weapon_Pistol","PF_Weapon_Shotgun","PF_Weapon_Broadsword","PF_Weapon_ElectricBroom"}[i])
            };
            if(d.data.weaponSprite==null)d.data.weaponSprite=WeaponSprite("PF_Weapon_Pistol");
            EditorUtility.SetDirty(d);result[i]=d;
            var pickup=new GameObject("Weapon_"+WeaponNames[i]);
            var sr=pickup.AddComponent<SpriteRenderer>();sr.sprite=d.data.weaponSprite;sr.sortingOrder=5;
            var col=pickup.AddComponent<CircleCollider2D>();col.radius=0.45f;col.isTrigger=true;
            pickup.AddComponent<WeaponPickup>().weapon=d;
            PrefabUtility.SaveAsPrefabAsset(pickup,"Assets/Prefabs/Weapons/Loadouts/PF_Weapon_"+WeaponNames[i]+".prefab");
            UnityEngine.Object.DestroyImmediate(pickup);
        }
        return result;
    }
    private static void CreateProjectile()
    {
        var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Projectiles/PF_Projectile_Pistol.prefab");
        var go=UnityEngine.Object.Instantiate(original);go.name="PrototypeProjectile";
        foreach(var component in go.GetComponents<Projectile>())UnityEngine.Object.DestroyImmediate(component);
        if(go.GetComponent<PrototypeProjectile>()==null)go.AddComponent<PrototypeProjectile>();
        var rb=go.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        rb.interpolation=RigidbodyInterpolation2D.Interpolate;
        var col=go.GetComponent<CircleCollider2D>();if(col==null)col=go.AddComponent<CircleCollider2D>();col.isTrigger=true;col.radius=0.1f;
        PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/Projectiles/PF_Projectile_Prototype.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }
    private static RuntimeAnimatorController CreateAnimations(string name,string art)
    {
        string dir="Assets/Animations/Characters/"+name;
        Directory.CreateDirectory(dir);AssetDatabase.Refresh();
        var clips=new AnimationClip[3];
        string[] original={"Player_Idle","Player_Run","Player_Death"};
        for(int i=0;i<3;i++) {
            string path=dir+"/"+name+"_"+original[i]+".anim";
            clips[i]=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(clips[i]==null) {clips[i]=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/"+original[i]+".anim"));AssetDatabase.CreateAsset(clips[i],path);}
            foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clips[i])) {
                var frames=AnimationUtility.GetObjectReferenceCurve(clips[i],binding);
                foreach(var frame in frames) { }
                for(int k=0;k<frames.Length;k++)
                    if(frames[k].value is Sprite old)frames[k].value=SpriteNamed(art,old.name);
                AnimationUtility.SetObjectReferenceCurve(clips[i],binding,frames);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clips[i]);settings.loopTime=i<2;
            AnimationUtility.SetAnimationClipSettings(clips[i],settings);
            EditorUtility.SetDirty(clips[i]);
        }
        string controllerPath=dir+"/AC_"+name+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller!=null)return controller;
        controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("IsMoving",AnimatorControllerParameterType.Bool);
        controller.AddParameter("Dead",AnimatorControllerParameterType.Bool);
        var machine=controller.layers[0].stateMachine;
        var idle=machine.AddState("Idle");idle.motion=clips[0];machine.defaultState=idle;
        var run=machine.AddState("Run");run.motion=clips[1];
        var dead=machine.AddState("Dead");dead.motion=clips[2];
        var start=idle.AddTransition(run);start.hasExitTime=false;start.duration=0;start.AddCondition(AnimatorConditionMode.If,0,"IsMoving");
        var stop=run.AddTransition(idle);stop.hasExitTime=false;stop.duration=0;stop.AddCondition(AnimatorConditionMode.IfNot,0,"IsMoving");
        var die=machine.AddAnyStateTransition(dead);die.hasExitTime=false;die.duration=0;die.canTransitionToSelf=false;die.AddCondition(AnimatorConditionMode.If,0,"Dead");
        EditorUtility.SetDirty(controller);return controller;
    }
    private static void ConfigurePlayer(GameObject go,CharacterDefinition definition,PhysicsMaterial2D material)
    {
        if(go.GetComponent<CharacterSkill>()==null)go.AddComponent<CharacterSkill>();
        var loadout=go.GetComponent<CharacterLoadout>();if(loadout==null)loadout=go.AddComponent<CharacterLoadout>();
        loadout.character=definition;loadout.ApplyDefinition();
        var rb=go.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.linearDamping=0;
        rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        rb.constraints|=RigidbodyConstraints2D.FreezeRotation;
        foreach(var col in go.GetComponents<Collider2D>())col.sharedMaterial=material;
        var animator=go.GetComponent<Animator>();animator.applyRootMotion=false;
        animator.updateMode=AnimatorUpdateMode.Normal;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var weapon=go.GetComponent<SoulKnightWeapon>();
        if(weapon.aimPivot==null) {var t=new GameObject("WeaponAimPivot").transform;t.SetParent(go.transform,false);weapon.aimPivot=t;}
        if(weapon.weaponSpriteRenderer==null) {var t=new GameObject("WeaponVisual").transform;t.SetParent(weapon.aimPivot,false);t.localPosition=new Vector3(0.55f,-0.05f,0);weapon.weaponSpriteRenderer=t.gameObject.AddComponent<SpriteRenderer>();weapon.weaponSpriteRenderer.sortingOrder=15;}
        if(weapon.firePoint==null) {var t=new GameObject("FirePoint").transform;t.SetParent(weapon.aimPivot,false);t.localPosition=new Vector3(0.85f,0,0);weapon.firePoint=t;}
        weapon.UpdateWeaponVisual();
        EditorUtility.SetDirty(go);
        foreach(var c in go.GetComponents<Component>())if(c!=null)EditorUtility.SetDirty(c);
    }
    private static void ConfigureHUD(GameObject player)
    {
        var hud=UnityEngine.Object.FindFirstObjectByType<HUDController>();
        if(hud==null||hud.attackButton==null||hud.dashButton==null)return;
        var attack=hud.attackButton.GetComponent<WeaponAttackInput>();if(attack==null)attack=hud.attackButton.gameObject.AddComponent<WeaponAttackInput>();
        attack.weapon=player.GetComponent<SoulKnightWeapon>();
        var parent=hud.dashButton.transform.parent;
        var existing=parent.Find("SkillButton");
        GameObject go=existing!=null?existing.gameObject:UnityEngine.Object.Instantiate(hud.dashButton.gameObject,parent);
        go.name="SkillButton";
        var rect=go.GetComponent<RectTransform>();
        rect.anchorMin=rect.anchorMax=new Vector2(1,0);rect.pivot=new Vector2(1,0);
        rect.anchoredPosition=new Vector2(-24,260);rect.sizeDelta=new Vector2(100,100);
        var button=go.GetComponent<UnityEngine.UI.Button>();button.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
        var binding=go.GetComponent<CharacterSkillButton>();if(binding==null)binding=go.AddComponent<CharacterSkillButton>();
        binding.skill=player.GetComponent<CharacterSkill>();
        binding.cooldownFill=go.GetComponentsInChildren<UnityEngine.UI.Image>(true).FirstOrDefault(x=>x.gameObject!=go);
        binding.label=go.GetComponentInChildren<UnityEngine.UI.Text>(true);
        if(binding.label!=null) {binding.label.text="SKILL\n[E]";binding.label.raycastTarget=false;}
        var image=go.GetComponent<UnityEngine.UI.Image>();image.color=new Color(0.25f,0.3f,0.65f,0.95f);image.raycastTarget=true;
        if(binding.cooldownFill!=null){binding.cooldownFill.fillAmount=0;binding.cooldownFill.raycastTarget=false;}
        EditorUtility.SetDirty(attack);EditorUtility.SetDirty(binding);
    }
    private static void WriteDocumentation()
    {
        string text=@"# Characters and Weapons
Choose Dungeon Cleaner > Character > Knight / Rogue / Witch / Assassin in Unity, then press Play.
The menu changes the existing scene actor, keeping camera and HUD references. Save the scene to retain the selection.
WASD / arrows: move. Mouse: aim. Left click or J: shoot. Hold and RELEASE for Bow Plus and Blowpipe.
Space: dash. E or the Skill button: character skill. Q / mouse wheel: switch weapons.
All four selected weapons are included in each test loadout in a different starting order.

Prefabs: Assets/Prefabs/Characters.
Character data: Assets/ScriptableObjects/Characters.
Weapon data: Assets/ScriptableObjects/Weapons.
Weapon pickup prefabs: Assets/Prefabs/Weapons/Loadouts (walk into a pickup to equip it).
Create custom data through Create > Dungeon Cleaner > Character or Weapon.
Existing weapon enum IDs (Pistol, Sword, Shotgun, Lollipop) were preserved.
Animations use the project's four Farmer sprite sheets as placeholders; no Soul Knight art is included.

## Prototype scope
First skills only: Knight Dual Wield, Rogue Dodge, Witch Lightning Strike, Assassin Dark Blade.
Base character health/shield/energy and main weapon damage/energy follow the cited wiki.
World-unit speeds, projectile range/speed, Blowpipe charge timing, burn chance and VFX are prototype tuning.
Advanced upgrades, passives, mentor bonuses, evolutions and exact frame-by-frame original behavior are not included.
Knight kill extension is supported. Assassin direct weapon and status kills can reset Dark Blade up to four times.
Bow Plus charges over 1.5 seconds; Blowpipe's provisional perfect window is 85–105% of its configurable charge duration.
Broom is a ranged piercing weapon, not a melee sweeping attack.
Rigidbody2D interpolation and a single FixedUpdate movement writer prevent dash/normal movement contention.
Idle/run transitions have zero exit time; follow camera runs in LateUpdate.
There is no new in-game character selection screen; use the Unity menu before a run.

## References
Gameplay data adapted from Soul Knight Wiki; artwork is from existing project assets.
https://soul-knight.fandom.com/wiki/Characters
https://soul-knight.fandom.com/wiki/Knight
https://soul-knight.fandom.com/wiki/Rogue
https://soul-knight.fandom.com/wiki/Witch
https://soul-knight.fandom.com/wiki/Assassin
https://soul-knight.fandom.com/wiki/Blowpipe
https://soul-knight.fandom.com/wiki/Bomber
https://soul-knight.fandom.com/wiki/Bow_Plus
https://soul-knight.fandom.com/wiki/Broom
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody2D-interpolation.html
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.LateUpdate.html
";
        File.WriteAllText("Assets/Documentation/CharactersWeapons.md",text);
        AssetDatabase.ImportAsset("Assets/Documentation/CharactersWeapons.md");
    }
}
