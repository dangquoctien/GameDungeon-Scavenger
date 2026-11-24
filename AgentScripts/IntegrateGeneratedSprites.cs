using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

public static class IntegrateGeneratedSprites
{
    private static readonly string[] Names={"Knight","Rogue","Witch","Assassin"};
    private static readonly string[] Directions={"Down","Left","Right","Up"};
    private static readonly int[] DirectionValues={0,3,2,1};
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
        Backup();
        AssetDatabase.Refresh();
        var reports=new List<object>();
        foreach(var name in Names)
        {
            string path="Assets/Art/Characters/Playable/"+name+"/"+name+"_Atlas.png";
            Slice(path,4,5,40f,false);
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
            var controller=CreateController(name,sprites);
            var definition=AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/ScriptableObjects/Characters/CD_"+name+".asset");
            definition.idleSprite=sprites["Down_0"];definition.animatorController=controller;EditorUtility.SetDirty(definition);
            string prefabPath="Assets/Prefabs/Characters/PF_Player_"+name+".prefab";
            var root=PrefabUtility.LoadPrefabContents(prefabPath);
            try {
                root.GetComponent<CharacterLoadout>().character=definition;
                root.GetComponent<CharacterLoadout>().ApplyDefinition();
                var flip=root.GetComponent<PlayerSpriteFlip>();if(flip!=null)flip.enabled=false;
                root.GetComponent<SpriteRenderer>().flipX=false;
                PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
            } finally {PrefabUtility.UnloadPrefabContents(root);}
            reports.Add(new{name,sprites=sprites.Count,controller=AssetDatabase.GetAssetPath(controller)});
        }
        ApplyWeapons();
        var player=UnityEngine.Object.FindAnyObjectByType<CharacterLoadout>();
        if(player!=null) {
            Undo.RegisterFullObjectHierarchyUndo(player.gameObject,"Apply generated character artwork");
            player.ApplyDefinition();
            var flip=player.GetComponent<PlayerSpriteFlip>();if(flip!=null)flip.enabled=false;
            player.GetComponent<SpriteRenderer>().flipX=false;
            player.GetComponent<SoulKnightWeapon>().UpdateWeaponVisual();
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
        }
        AssetDatabase.SaveAssets();
        WriteDocs();
        return Newtonsoft.Json.JsonConvert.SerializeObject(reports);
    }
    private static void Backup()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string backup=Path.Combine(root,"Backups/GeneratedSprites_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        var paths=new List<string>();
        paths.Add(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        paths.AddRange(Directory.GetFiles("Assets/ScriptableObjects/Characters","*.asset"));
        paths.AddRange(Directory.GetFiles("Assets/ScriptableObjects/Weapons","*.asset"));
        paths.AddRange(Directory.GetFiles("Assets/Prefabs/Characters","*.prefab"));
        paths.AddRange(Directory.GetFiles("Assets/Prefabs/Weapons/Loadouts","*.prefab"));
        foreach(string p in paths) {
            string target=Path.Combine(backup,p);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(p,target,true);
        }
    }
    private static void Slice(string path,int columns,int rows,float ppu,bool weapons)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new InvalidOperationException("Texture importer missing: "+path);
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit=ppu;
        importer.filterMode=FilterMode.Point;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
        importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=1024;
        importer.SaveAndReimport();
        var factories=new SpriteDataProviderFactories();factories.Init();
        var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
        if(provider==null)throw new InvalidOperationException("No sprite provider: "+path);
        provider.InitSpriteEditorDataProvider();
        var edit=provider.GetDataProvider<ISpriteFrameEditCapability>();
        if(edit==null)throw new InvalidOperationException("Sprite edit capability unavailable: "+path);
        var caps=edit.GetEditCapability();
        foreach(var cap in new[]{EEditCapability.CreateAndDeleteSprite,EEditCapability.EditSpriteRect,EEditCapability.EditPivot,EEditCapability.EditSpriteName})
            if(!caps.HasCapability(cap))throw new InvalidOperationException("Sprite capability unavailable: "+cap);
        var existing=provider.GetSpriteRects().ToDictionary(r=>r.name);
        var rects=new List<SpriteRect>();
        var pairs=new List<SpriteNameFileIdPair>();
        string[] weaponNames={"Blowpipe","Bomber","BowPlus","Broom"};
        for(int row=0;row<rows;row++)for(int col=0;col<columns;col++) {
            string name=weapons?weaponNames[row*columns+col]:row<4?Directions[row]+"_"+col:"Death_"+col;
            var id=existing.ContainsKey(name)?existing[name].spriteID:GUID.Generate();
            var rect=new SpriteRect{name=name,spriteID=id,rect=new Rect(col*64,(rows-1-row)*64,64,64),
                alignment=SpriteAlignment.Custom,pivot=weapons?new Vector2(0.32f,0.5f):new Vector2(0.5f,0.45f),border=Vector4.zero};
            rects.Add(rect);pairs.Add(new SpriteNameFileIdPair(name,id));
        }
        var fileIds=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if(fileIds==null)throw new InvalidOperationException("Name/file ID provider unavailable: "+path);
        provider.SetSpriteRects(rects.ToArray());
        fileIds.SetNameFileIdPairs(pairs);
        provider.Apply();importer.SaveAndReimport();
        int count=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
        if(count!=rows*columns)throw new InvalidOperationException("Slice count mismatch: "+path);
    }
    private static AnimatorController CreateController(string name,Dictionary<string,Sprite> sprites)
    {
        string folder="Assets/Animations/GeneratedCharacters/"+name;Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        string path=folder+"/AC_"+name+"_Generated.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(controller!=null)return controller;
        controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Direction",AnimatorControllerParameterType.Int);
        controller.AddParameter("IsMoving",AnimatorControllerParameterType.Bool);
        controller.AddParameter("Dead",AnimatorControllerParameterType.Bool);
        var sm=controller.layers[0].stateMachine;
        for(int row=0;row<4;row++)for(int movement=0;movement<2;movement++) {
            bool moving=movement==1;
            string stateName=(moving?"Walk_":"Idle_")+Directions[row];
            var frames=moving?Enumerable.Range(0,4).Select(c=>sprites[Directions[row]+"_"+c]).ToArray():new[]{sprites[Directions[row]+"_0"]};
            var clip=Clip(folder+"/"+stateName+".anim",frames,moving?10f:1f,true);
            var state=sm.AddState(stateName);state.motion=clip;
            if(row==0&&!moving)sm.defaultState=state;
            var transition=sm.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=0;transition.canTransitionToSelf=false;
            transition.AddCondition(AnimatorConditionMode.Equals,DirectionValues[row],"Direction");
            transition.AddCondition(moving?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"IsMoving");
            transition.AddCondition(AnimatorConditionMode.IfNot,0,"Dead");
        }
        var dead=sm.AddState("Death");dead.motion=Clip(folder+"/Death.anim",Enumerable.Range(0,4).Select(i=>sprites["Death_"+i]).ToArray(),7f,false);
        var die=sm.AddAnyStateTransition(dead);die.hasExitTime=false;die.duration=0;die.canTransitionToSelf=false;die.AddCondition(AnimatorConditionMode.If,0,"Dead");
        EditorUtility.SetDirty(controller);return controller;
    }
    private static AnimationClip Clip(string path,Sprite[] sprites,float fps,bool loop)
    {
        var clip=new AnimationClip{name=Path.GetFileNameWithoutExtension(path),frameRate=fps};
        var frames=new ObjectReferenceKeyframe[sprites.Length+1];
        for(int i=0;i<sprites.Length;i++)frames[i]=new ObjectReferenceKeyframe{time=i/fps,value=sprites[i]};
        frames[sprites.Length]=new ObjectReferenceKeyframe{time=sprites.Length/fps,value=loop?sprites[0]:sprites[sprites.Length-1]};
        AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},frames);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,path);return clip;
    }
    private static void ApplyWeapons()
    {
        string path="Assets/Art/Weapons/Generated/Weapons_Atlas.png";Slice(path,2,2,60f,true);
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
        foreach(string name in new[]{"Blowpipe","Bomber","BowPlus","Broom"}) {
            var definition=AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/ScriptableObjects/Weapons/WD_"+name+".asset");
            definition.data.weaponSprite=sprites[name];EditorUtility.SetDirty(definition);
            string prefabPath="Assets/Prefabs/Weapons/Loadouts/PF_Weapon_"+name+".prefab";
            var root=PrefabUtility.LoadPrefabContents(prefabPath);
            try {root.GetComponent<SpriteRenderer>().sprite=sprites[name];PrefabUtility.SaveAsPrefabAsset(root,prefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        // Re-copy weapon data after changing the shared definitions.
        foreach(var name in Names) {
            string path2="Assets/Prefabs/Characters/PF_Player_"+name+".prefab";
            var root=PrefabUtility.LoadPrefabContents(path2);
            try {root.GetComponent<CharacterLoadout>().ApplyDefinition();root.GetComponent<SoulKnightWeapon>().UpdateWeaponVisual();PrefabUtility.SaveAsPrefabAsset(root,path2);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }
    private static void WriteDocs()
    {
        string text=@"# Generated sprite assets
Created with the built-in image generator on 2026-10-14. These are new images, not downloads of Soul Knight's original sprites.
Characters: Knight, Rogue, Witch, Assassin. Each has a 256x320 transparent atlas, 64x64 cells:
Rows 1-4: Down, Left, Right, Up locomotion; four frames per row. Column 1 is also the idle pose.
Row 5: four death frames.
Weapons: Blowpipe, Bomber, Bow Plus, Broom; 128x128 transparent atlas, 64x64 cells.

Final PNGs: Assets/Art/Characters/Playable/<Name>/ and Assets/Art/Weapons/Generated/.
Source images, per-frame PNGs, previews, processing logs, QC reports and exact prompts: ArtSource/SpriteBuild_20261014/.
The raw magenta images are production intermediates; Unity uses transparent atlases.
Body imports: Point filtering, no mipmaps or compression, 40 pixels per unit, consistent pivot.
Weapons use 60 pixels per unit with a grip-oriented pivot.
Controllers use instant state changes, directional idle/walk and a one-shot death.
The old PlayerSpriteFlip component is disabled for the generated directional artwork to avoid mirroring a left-facing sprite twice.
Switch characters using Dungeon Cleaner > Character before Play as before.
Only visual asset references and Animator controllers were changed. Movement, physics and skill code are unchanged.
Restorable copies of the previous references and prefabs are in Backups/GeneratedSprites_*.
";
        File.WriteAllText("Assets/Documentation/GeneratedSprites.md",text);AssetDatabase.ImportAsset("Assets/Documentation/GeneratedSprites.md");
        string old="Assets/Documentation/CharactersWeapons.md";
        if(File.Exists(old)) {
            var content=File.ReadAllText(old).Replace("Animations use the project's four Farmer sprite sheets as placeholders; no Soul Knight art is included.","Characters and the four selected weapons now use generated pixel-art sprites; see GeneratedSprites.md.");
            File.WriteAllText(old,content);AssetDatabase.ImportAsset(old);
        }
    }
}
