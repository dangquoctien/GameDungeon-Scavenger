using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using DungeonCleaner.Systems;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;
using DungeonCleaner.UI;
public static class BuildLobbyRun {
 static string[] heroes={"Knight","Rogue","Witch","Assassin"},weapons={"Blowpipe","Bomber","BowPlus","Broom"};
 static Sprite[] icons,props;static Sprite portal,frame,floor,wall;static Font font;
 static Color navy=new Color(.035f,.065f,.12f,.97f),cyan=new Color(.35f,.9f,.95f),gold=new Color(1,.78f,.38f);
 static T Load<T>(string p)where T:UnityEngine.Object=>AssetDatabase.LoadAssetAtPath<T>(p);
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new Exception("Stop play first");
  AssetDatabase.Refresh();
  font=Load<Font>("Packages/com.unity.dt.app-ui/PackageResources/Fonts/Inter-Regular.ttf");
  floor=Single("Assets/Art/Environments/Lobby/Floor.png",32);
  portal=Single("Assets/Art/Environments/Lobby/Portal.png",80);
  frame=Single("Assets/Art/Environments/Lobby/Frame.png",100);
  icons=Slice("Assets/Art/UI/Upgrades/Icons.png",3,3,128,64,Enumerable.Range(0,9).Select(i=>"Upgrade_"+i).ToArray());
  props=Slice("Assets/Art/Environments/Lobby/Props.png",2,2,128,64,new[]{"Books","Plant","Supply","Stool"});
  var bossSprites=Slice("Assets/Art/Enemies/Bosses/CMSCore/CMSCore_Atlas.png",4,3,128,28,Enumerable.Range(0,12).Select(i=>(i<4?"Idle_":i<8?"Attack_":"Death_")+i%4).ToArray());
  ConfigureEnemies(bossSprites);
  EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
  var oldRooms=UnityEngine.Object.FindObjectsByType<DungeonRoom>(FindObjectsSortMode.None).OrderBy(r=>r.roomIndex).ToArray();
  if(oldRooms.Length!=5)throw new Exception("Expected original five rooms; use backup before rerunning builder");
  wall=oldRooms[0].GetComponentsInChildren<SpriteRenderer>().First(s=>s.name=="Wall").sprite;
  var bossRoom=oldRooms[4];bossRoom.transform.position=new Vector3(176,0,0);bossRoom.name="DungeonRoom_9_Boss";bossRoom.roomIndex=8;
  var rooms=new List<DungeonRoom>(oldRooms.Take(4));
  for(int i=4;i<8;i++){var copy=UnityEngine.Object.Instantiate(oldRooms[3].gameObject);copy.name="DungeonRoom_"+(i+1);copy.transform.position=new Vector3(i*22,0,0);var r=copy.GetComponent<DungeonRoom>();r.roomIndex=i;rooms.Add(r);}
  rooms.Add(bossRoom);
  Directory.CreateDirectory("Assets/ScriptableObjects/Encounters");
  int[] totals={6,8,10,12,14,16,18,20},waves={2,2,2,2,2,2,2,2},caps={3,4,4,5,5,6,6,7},types={0,1,1,2,2,3,3,3};
  for(int i=0;i<rooms.Count;i++){
   var r=rooms[i];r.isCleared=false;r.isPlayerInside=false;r.currentWave=0;r.warningSprite=portal;
   r.GetComponent<BoxCollider2D>().size=new Vector2(16,12);
   if(i<8){
    var e=ScriptableObject.CreateInstance<RoomEncounterDefinition>();
    e.name="Room_"+(i+1);e.waveCounts=new int[waves[i]];
    for(int j=0;j<waves[i];j++)e.waveCounts[j]=totals[i]/waves[i]+(j<totals[i]%waves[i]?1:0);
    e.maxAlive=caps[i];e.batchSize=caps[i];e.refillThreshold=i<4?1:2;e.highestEnemyType=types[i];e.healthScale=1+i*.07f;e.warningDuration=.8f;
    AssetDatabase.CreateAsset(e,"Assets/ScriptableObjects/Encounters/Room_"+(i+1)+".asset");r.encounter=e;r.totalWaves=waves[i];
   }else {r.totalWaves=1;r.encounter=rooms[7].encounter;}
   r.enemySpawnPoints=new Transform[8];
   Vector2[] positions={new Vector2(-6,2),new Vector2(-3,4.8f),new Vector2(2.5f,4.8f),new Vector2(6,2),new Vector2(6,-2),new Vector2(2.5f,-4.8f),new Vector2(-2.5f,-4.8f),new Vector2(-6,-2)};
   for(int j=0;j<8;j++){var p=new GameObject("Spawn_"+j).transform;p.SetParent(r.transform,false);p.localPosition=positions[j];r.enemySpawnPoints[j]=p;}
   if(i>0){var door=World("Door_Entry",wall,r.transform,new Vector2(-9.5f,0),new Vector2(.8f,3),new Color(.2f,.55f,.65f),6,true).AddComponent<DoorController>();door.SetDoorState(true);r.doors.Add(door);}
   foreach(var d in r.doors)if(d.name=="Door_Right")d.SetDoorState(false);
  }
  var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
  player.gameObject.AddComponent<SceneLoadoutSelection>();
  player.transform.position=new Vector3(-5,0,0);
  var gm=UnityEngine.Object.FindFirstObjectByType<GameManager>();gm.totalRoomsInFloor=9;
  var canvas=UnityEngine.Object.FindFirstObjectByType<Canvas>();
  var joystick=canvas.transform.Find("HUD/MovementJoystick");
  Directory.CreateDirectory("Assets/Prefabs/UI");
  PrefabUtility.SaveAsPrefabAsset(joystick.gameObject,"Assets/Prefabs/UI/PF_LobbyJoystick.prefab");
  UpgradeUI(gm.upgradeUI);
  var progress=Progress(canvas.transform);
  foreach(var t in canvas.GetComponentsInChildren<Text>(true))if(font!=null)t.font=font;
  var oldFloor=canvas.transform.Find("HUD/FloorText");if(oldFloor!=null)oldFloor.gameObject.SetActive(false);
  var oldMap=canvas.transform.Find("HUD/MiniMapContainer");if(oldMap!=null)oldMap.gameObject.SetActive(false);
  AddReturnButtons(gm);
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  BuildLobby();
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Game.unity",true)};
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  WriteDocs(totals,caps);
  return "Built Lobby + 8 combat rooms (104 enemies) + CMS boss, upgrades, art, build settings.";
 }
 static Sprite Single(string p,float ppu){
  AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
  var i=(TextureImporter)AssetImporter.GetAtPath(p);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=ppu;i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.textureCompression=TextureImporterCompression.Uncompressed;i.alphaIsTransparency=true;i.npotScale=TextureImporterNPOTScale.None;i.maxTextureSize=2048;i.SaveAndReimport();return Load<Sprite>(p);
 }
 static Sprite[] Slice(string path,int cols,int rows,int cell,float ppu,string[] names){
  Single(path,ppu);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.spriteImportMode=SpriteImportMode.Multiple;i.SaveAndReimport();
  var factories=new SpriteDataProviderFactories();factories.Init();var p=factories.GetSpriteEditorDataProviderFromObject(i);p.InitSpriteEditorDataProvider();
  var edit=p.GetDataProvider<ISpriteFrameEditCapability>();if(edit==null)throw new Exception("No sprite edit capability");
  var caps=edit.GetEditCapability();
  foreach(var cap in new[]{EEditCapability.CreateAndDeleteSprite,EEditCapability.EditSpriteRect,EEditCapability.EditPivot,EEditCapability.EditSpriteName})if(!caps.HasCapability(cap))throw new Exception("Missing "+cap);
  var old=p.GetSpriteRects().ToDictionary(r=>r.name);var rects=new List<SpriteRect>();var pairs=new List<SpriteNameFileIdPair>();
  for(int n=0;n<names.Length;n++){var id=old.ContainsKey(names[n])?old[names[n]].spriteID:GUID.Generate();rects.Add(new SpriteRect{name=names[n],spriteID=id,rect=new Rect(n%cols*cell,(rows-1-n/cols)*cell,cell,cell),pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Custom});pairs.Add(new SpriteNameFileIdPair(names[n],id));}
  var ids=p.GetDataProvider<ISpriteNameFileIdDataProvider>();if(ids==null)throw new Exception("No name/file IDs");p.SetSpriteRects(rects.ToArray());ids.SetNameFileIdPairs(pairs);p.Apply();i.SaveAndReimport();
  var all=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);return names.Select(n=>all[n]).ToArray();
 }
 static void ConfigureEnemies(Sprite[] sprites){
  var controller=BossAnimator(sprites);
  string[] names={"BioSlime","CameraDrone","MutantHound","KOLTank","CMSBoss"};
  float[] hp={10,12,14,26,280},speed={2,2.2f,2.5f,1.2f,1.1f},damage={1,1,2,2,2};
  for(int i=0;i<names.Length;i++){
   string p="Assets/Prefabs/Enemies/PF_Enemy_"+names[i]+".prefab";var go=PrefabUtility.LoadPrefabContents(p);
   try{
    var e=go.GetComponent<EnemyBase>();e.maxHealth=hp[i];e.currentHealth=hp[i];e.contactDamage=damage[i];e.moveSpeed=speed[i];e.attackCooldown=1;e.healthDropChance=.15f;e.energyDropChance=.6f;
    var drone=go.GetComponent<CameraDrone>();if(drone!=null)drone.shootInterval=2.2f;
    var h=go.GetComponent<MutantHound>();if(h!=null){h.chargeSpeed=8;h.chargeWindup=.8f;}
    var tank=go.GetComponent<KOLTankAI>();if(tank!=null)tank.shootStrayInterval=2.6f;
    if(i==4){
     go.transform.localScale=Vector3.one;var sr=go.GetComponent<SpriteRenderer>();sr.sprite=sprites[0];sr.color=Color.white;sr.sortingOrder=12;
     var a=go.GetComponent<Animator>();if(a==null)a=go.AddComponent<Animator>();a.runtimeAnimatorController=controller;
     var col=go.GetComponent<CircleCollider2D>();if(col!=null){col.radius=1.05f;col.offset=new Vector2(0,-.2f);}
     var boss=go.GetComponent<CMSBoss>();boss.minionBudget=4;boss.slimeMinionPrefab=Load<GameObject>("Assets/Prefabs/Enemies/PF_Enemy_BioSlime.prefab");
    }
    PrefabUtility.SaveAsPrefabAsset(go,p);
   }finally{PrefabUtility.UnloadPrefabContents(go);}
  }
 }
 static AnimatorController BossAnimator(Sprite[] sprites){
  string dir="Assets/Animations/CMSCore";Directory.CreateDirectory(dir);AssetDatabase.Refresh();
  var c=AnimatorController.CreateAnimatorControllerAtPath(dir+"/CMSCore.controller");
  c.AddParameter("Attack",AnimatorControllerParameterType.Trigger);c.AddParameter("Hit",AnimatorControllerParameterType.Trigger);c.AddParameter("Dead",AnimatorControllerParameterType.Bool);
  var sm=c.layers[0].stateMachine;var idle=sm.AddState("Idle");idle.motion=Clip(dir+"/Idle.anim",sprites.Take(4).ToArray(),6,true);sm.defaultState=idle;
  var attack=sm.AddState("Attack");attack.motion=Clip(dir+"/Attack.anim",sprites.Skip(4).Take(4).ToArray(),5,false);
  var t=idle.AddTransition(attack);t.hasExitTime=false;t.duration=0;t.AddCondition(AnimatorConditionMode.If,0,"Attack");
  t=attack.AddTransition(idle);t.hasExitTime=true;t.exitTime=1;t.duration=0;
  var dead=sm.AddState("Death");dead.motion=Clip(dir+"/Death.anim",sprites.Skip(8).ToArray(),5,false);
  var d=sm.AddAnyStateTransition(dead);d.hasExitTime=false;d.duration=0;d.canTransitionToSelf=false;d.AddCondition(AnimatorConditionMode.If,0,"Dead");return c;
 }
 static AnimationClip Clip(string path,Sprite[] sprites,float fps,bool loop){
  var c=new AnimationClip{name=Path.GetFileNameWithoutExtension(path),frameRate=fps};var keys=new ObjectReferenceKeyframe[sprites.Length+1];
  for(int i=0;i<sprites.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=i/fps,value=sprites[i]};keys[sprites.Length]=new ObjectReferenceKeyframe{time=sprites.Length/fps,value=loop?sprites[0]:sprites.Last()};
  AnimationUtility.SetObjectReferenceCurve(c,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);
  var settings=AnimationUtility.GetAnimationClipSettings(c);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(c,settings);AssetDatabase.CreateAsset(c,path);return c;
 }
 static GameObject World(string name,Sprite sprite,Transform parent,Vector2 position,Vector2 size,Color color,int order,bool collision=false){
  var go=new GameObject(name);if(parent!=null)go.transform.SetParent(parent,false);go.transform.localPosition=position;
  var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingOrder=order;
  if(sprite!=null)go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
  if(collision){var col=go.AddComponent<BoxCollider2D>();col.size=sprite!=null?(Vector2)sprite.bounds.size:size;}
  return go;
 }
 static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size){
  var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
 }
 static Image Panel(string name,Transform parent,Vector2 pos,Vector2 size,Color color,Sprite sprite=null){
  var r=Rect(name,parent,pos,size);var im=r.gameObject.AddComponent<Image>();im.color=color;im.sprite=sprite;im.raycastTarget=false;return im;
 }
 static Text Label(string text,Transform parent,Vector2 pos,Vector2 size,int points,Color color,TextAnchor anchor=TextAnchor.MiddleCenter){
  var t=Rect("Label",parent,pos,size).gameObject.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=points;t.color=color;t.alignment=anchor;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
 }
 static Button Button(string name,string text,Transform parent,Vector2 pos,Vector2 size,Color color){
  var im=Panel(name,parent,pos,size,color);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;
  var colors=b.colors;colors.highlightedColor=new Color(.7f,1,1);colors.pressedColor=new Color(.4f,.7f,.8f);b.colors=colors;
  Label(text,b.transform,Vector2.zero,size-Vector2.one*8,23,Color.white);return b;
 }
 static void UpgradeUI(UpgradeSelectUI ui){
  foreach(Transform child in ui.transform)child.gameObject.SetActive(false);
  var bg=ui.GetComponent<Image>();if(bg!=null){bg.color=new Color(.015f,.025f,.05f,.94f);bg.raycastTarget=true;}
  var board=Rect("UpgradeBoard",ui.transform,Vector2.zero,new Vector2(1600,920));
  Label("NÂNG CẤP THIẾT BỊ",board,new Vector2(0,345),new Vector2(1400,90),48,gold);
  Label("Chọn 1 trong 3 • Hiệu lực đến hết lượt chơi • Phím 1 / 2 / 3 hoặc chạm thẻ",board,new Vector2(0,265),new Vector2(1450,65),25,cyan);
  var titles=new Text[3];var descs=new Text[3];var effects=new Text[3];var buttons=new Button[3];ui.icons=new Image[3];ui.iconSprites=icons;
  for(int i=0;i<3;i++){
   float x=(i-1)*470;
   var card=Panel("UpgradeCard_"+i,board,new Vector2(x,-45),new Vector2(450,650),Color.white,frame);
   buttons[i]=card.gameObject.AddComponent<Button>();card.raycastTarget=true;buttons[i].targetGraphic=card;
   titles[i]=Label("",card.transform,new Vector2(0,150),new Vector2(270,70),28,gold);
   ui.icons[i]=Panel("UpgradeIcon",card.transform,new Vector2(0,65),new Vector2(100,100),Color.white,icons[i]);
   descs[i]=Label("",card.transform,new Vector2(0,-30),new Vector2(270,55),19,cyan);
   effects[i]=Label("",card.transform,new Vector2(0,-120),new Vector2(270,145),23,Color.white);
   Label("["+ (i+1)+"] CHỌN",card.transform,new Vector2(0,-222),new Vector2(270,45),24,gold);
  }
  ui.title1=titles[0];ui.title2=titles[1];ui.title3=titles[2];ui.corpDesc1=descs[0];ui.corpDesc2=descs[1];ui.corpDesc3=descs[2];ui.effect1=effects[0];ui.effect2=effects[1];ui.effect3=effects[2];ui.button1=buttons[0];ui.button2=buttons[1];ui.button3=buttons[2];
  ui.gameObject.SetActive(false);
 }
 static RunProgressUI Progress(Transform canvas){
  var bar=Panel("RunProgress",canvas,new Vector2(0,430),new Vector2(1050,155),navy);
  var p=bar.gameObject.AddComponent<RunProgressUI>();p.progress=Label("",bar.transform,new Vector2(0,42),new Vector2(1020,55),23,Color.white);
  p.rooms=new Image[9];for(int i=0;i<9;i++){p.rooms[i]=Panel("Room_"+(i+1),bar.transform,new Vector2((i-4)*90,-22),new Vector2(70,45),cyan);Label(i==8?"BOSS":(i+1).ToString(),p.rooms[i].transform,Vector2.zero,new Vector2(70,45),20,Color.white);}
  var boss=Panel("BossHealth",canvas,new Vector2(0,300),new Vector2(900,80),navy);p.bossPanel=boss.gameObject;
  p.bossFill=Panel("BossFill",boss.transform,new Vector2(0,-20),new Vector2(840,12),new Color(1,.3f,.2f));p.bossFill.type=Image.Type.Filled;p.bossFill.fillMethod=Image.FillMethod.Horizontal;
  p.bossLabel=Label("",boss.transform,new Vector2(0,12),new Vector2(860,45),25,gold);boss.gameObject.SetActive(false);return p;
 }
 static void AddReturnButtons(GameManager gm){
  var b=Button("ReturnToLobby","Về sảnh",gm.gameOverUI.transform,new Vector2(0,-380),new Vector2(310,65),new Color(.14f,.4f,.5f));
  UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick,gm.ReturnToLobby);
  b=Button("ReturnToLobby","Về sảnh",gm.pauseUI.transform,new Vector2(0,-230),new Vector2(310,65),new Color(.14f,.4f,.5f));
  UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick,gm.ReturnToLobby);
  gm.gameOverUI.gameObject.SetActive(false);gm.pauseUI.gameObject.SetActive(false);
 }
 static void BuildLobby(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);var cam=camera.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=8.6f;cam.backgroundColor=new Color(.025f,.04f,.06f);
  World("Foundation",floor,null,Vector2.zero,new Vector2(26,14),Color.white,-20);
  var geometry=new GameObject("CollisionAndWalls").transform;
  World("Wall_North",wall,geometry,new Vector2(0,7.1f),new Vector2(26.6f,.8f),new Color(.55f,.55f,.63f),3,true);
  World("Wall_South",wall,geometry,new Vector2(0,-7.1f),new Vector2(26.6f,.8f),new Color(.4f,.4f,.5f),3,true);
  World("Wall_West",wall,geometry,new Vector2(-13.2f,0),new Vector2(.8f,14),new Color(.5f,.5f,.6f),3,true);
  World("Wall_East",wall,geometry,new Vector2(13.2f,0),new Vector2(.8f,14),new Color(.5f,.5f,.6f),3,true);
  var actor=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Characters/PF_Player_Knight.prefab"));actor.name="LobbyPlayer";actor.transform.position=new Vector3(0,-2.6f,0);
  actor.GetComponent<SoulKnightWeapon>().enabled=false;actor.GetComponent<CharacterSkill>().enabled=false;
  var controller=new GameObject("LobbyController").AddComponent<LobbyController>();controller.player=actor.GetComponent<CharacterLoadout>();controller.characters=heroes.Select(n=>Load<CharacterDefinition>("Assets/ScriptableObjects/Characters/CD_"+n+".asset")).ToArray();controller.weapons=weapons.Select(n=>Load<WeaponDefinition>("Assets/ScriptableObjects/Weapons/WD_"+n+".asset")).ToArray();
  controller.heroStations=new Transform[4];controller.weaponStations=new Transform[4];
  var interactables=new GameObject("Interactables").transform;
  for(int i=0;i<4;i++){
   var pos=new Vector2(-8+i*3.5f,3.3f);
   World("Pedestal_"+heroes[i],wall,interactables,pos-new Vector2(0,.45f),new Vector2(1.8f,.55f),new Color(.4f,.65f,.65f),-1);
   var npc=World("Select_"+heroes[i],controller.characters[i].idleSprite,interactables,pos,new Vector2(2,2),Color.white,8);controller.heroStations[i]=npc.transform;
   var wp=new Vector2(9.4f,1.1f-i*1.7f);
   World("WeaponStand_"+weapons[i],props[3],interactables,wp-new Vector2(0,.3f),new Vector2(1.6f,1.6f),Color.white,2);
   var w=World("Select_"+weapons[i],controller.weapons[i].data.weaponSprite,interactables,wp,new Vector2(1.5f,1.5f),Color.white,7);controller.weaponStations[i]=w.transform;
  }
  controller.portal=World("StartPortal",portal,interactables,new Vector2(9.3f,4.3f),new Vector2(3.8f,3.8f),Color.white,2).transform;
  controller.books=World("UpgradeManual",props[0],interactables,new Vector2(-9,-4.5f),new Vector2(2.4f,2.4f),Color.white,4).transform;
  controller.supply=World("SupplyChest",props[2],interactables,new Vector2(4.7f,-4.5f),new Vector2(2.4f,2.4f),Color.white,4).transform;
  World("Plant_NW",props[1],interactables,new Vector2(-11,5.5f),new Vector2(2.2f,2.2f),Color.white,5);
  World("Plant_SW",props[1],interactables,new Vector2(-11,-5.3f),new Vector2(2.2f,2.2f),Color.white,5);
  for(int i=0;i<3;i++)World("Stool_"+i,props[3],interactables,new Vector2(-1+i*2,5.5f),new Vector2(1.8f,1.8f),Color.white,3);
  var es=new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.EventSystems.StandaloneInputModule));
  var canvas=new GameObject("LobbyCanvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
  var top=Panel("LobbyHeader",canvas.transform,new Vector2(0,455),new Vector2(1740,130),navy);
  Label("CLEANER #404  /  PHÒNG NGHỈ",top.transform,new Vector2(-400,10),new Vector2(850,65),36,gold);
  Label("Chọn đồng đội • Chuẩn bị công cụ • Vào ca làm",top.transform,new Vector2(440,10),new Vector2(780,65),23,cyan);
  var info=Panel("Loadout",canvas.transform,new Vector2(-420,-400),new Vector2(960,180),navy);
  controller.detail=Label("",info.transform,Vector2.zero,new Vector2(910,155),25,Color.white,TextAnchor.MiddleLeft);
  var controls=Panel("Controls",canvas.transform,new Vector2(555,-400),new Vector2(880,180),navy);
  Label("WASD di chuyển • Space lướt\\nTrong trận: Chuột / J bắn • Q đổi vũ khí • E kỹ năng",controls.transform,new Vector2(0,35),new Vector2(820,80),23,Color.white);
  var start=Button("StartRun","BẮT ĐẦU CA LÀM  →",controls.transform,new Vector2(0,-47),new Vector2(540,60),new Color(.1f,.4f,.47f));UnityEditor.Events.UnityEventTools.AddPersistentListener(start.onClick,controller.StartRun);
  var promptPanel=Panel("Context",canvas.transform,new Vector2(0,-245),new Vector2(1260,70),navy);controller.prompt=Label("",promptPanel.transform,Vector2.zero,new Vector2(1220,60),24,gold);
  controller.interactButton=Button("Interact","TƯƠNG TÁC / F",canvas.transform,new Vector2(700,-245),new Vector2(300,70),new Color(.12f,.45f,.55f));
  var choices=Rect("QuickChoices",canvas.transform,new Vector2(-670,295),new Vector2(360,180));
  for(int i=0;i<4;i++){
   int index=i;var b=Button("Hero_"+heroes[i],heroes[i],choices,new Vector2((i%2)*180-90,-i/2*60),new Vector2(170,52),new Color(.08f,.18f,.26f));
   // Persistent static index wrappers are avoided; scene references bind through an integer UnityEvent listener.
   var method=typeof(LobbyController).GetMethod("SelectCharacter");UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b.onClick,(UnityEngine.Events.UnityAction<int>)Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<int>),controller,method),index);
  }
  var wchoices=Rect("WeaponChoices",canvas.transform,new Vector2(670,295),new Vector2(360,220));
  for(int i=0;i<4;i++){var b=Button("Weapon_"+weapons[i],weapons[i],wchoices,new Vector2(0,-i*55),new Vector2(250,50),new Color(.08f,.18f,.26f));var method=typeof(LobbyController).GetMethod("SelectWeapon");UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b.onClick,(UnityEngine.Events.UnityAction<int>)Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<int>),controller,method),i);}
  var manual=Panel("UpgradeGuide",canvas.transform,Vector2.zero,new Vector2(1000,480),navy);
  Label("SỔ TAY CA LÀM",manual.transform,new Vector2(0,150),new Vector2(900,80),36,gold);
  Label("Dọn sạch từng đợt để mở cửa sang phải.\\nSau mỗi phòng: hồi 40 năng lượng, hồi 1 máu khi còn ít máu,\\nvà chọn 1 trong 3 nâng cấp. Mỗi loại cộng dồn tối đa 3 lần.\\nGiáp tự hồi sau 4 giây không nhận sát thương.\\nVòng đỏ báo vị trí quái sắp xuất hiện. Né đường cảnh báo laser!",manual.transform,new Vector2(0,0),new Vector2(920,240),26,Color.white);
  var close=Button("CloseManual","ĐÓNG",manual.transform,new Vector2(0,-180),new Vector2(250,55),new Color(.1f,.4f,.47f));UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(close.onClick,manual.gameObject.SetActive,false);
  manual.gameObject.SetActive(false);controller.infoPanel=manual.gameObject;
  var joystick=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/UI/PF_LobbyJoystick.prefab"));joystick.transform.SetParent(canvas.transform,false);
  var jr=joystick.GetComponent<RectTransform>();jr.anchorMin=jr.anchorMax=new Vector2(0,0);jr.anchoredPosition=new Vector2(140,170);jr.sizeDelta=new Vector2(180,180);
  EditorSceneManager.SaveScene(scene,"Assets/Scenes/Lobby.unity");
 }
 static void WriteDocs(int[] totals,int[] caps){
  Directory.CreateDirectory("Assets/Documentation");
  File.WriteAllText("Assets/Documentation/LobbyRun.md",@"# Cleaner404: Lobby and run
Open Assets/Scenes/Lobby.unity, Play. Build list starts in Lobby.
WASD/arrows/joystick: move. F/context button: interact. Space: dash.
Game: mouse/J/attack button shoot or hold charge; Q switches weapon; E/skill button uses skill.
Lobby: four character stations, four weapons, upgrade guide, supply chest and portal. Quick selection buttons support touch.
Run: 8 rooms plus boss. Enemy budgets 6,8,10,12,14,16,18,20 =104. Concurrent caps 3,4,4,5,5,6,6,7.
Each wave has a finite queue, refills when alive count is low, spawn warning 0.8s, minimum 3 world units from player, checks solid colliders again before spawn.
Room encounters: Assets/ScriptableObjects/Encounters/Room_*.asset.
Enemy prefabs: health 10/12/14/26, contact 1/1/2/2. Drone/tank bullets 1 damage. Boss 280 HP, contact/bullets/laser 2 damage.
Boss has 3 health phases, rotating bullet patterns, a fixed warning laser, maximum 4 summoned minions total, at most 3 alive. Boss death clears surviving minions before victory.
After regular rooms: 40 energy, 1 HP if below 60%, choose one of three distinct upgrades. Nine upgrade types, each cap 3. Run modifiers reset on restart/new run.
Upgrade sprites, frame, props, portal and CMS boss sprites are original generated art.
Boss atlas: Assets/Art/Enemies/Bosses/CMSCore/CMSCore_Atlas.png. 4 columns, 3 rows Idle/Attack/Death, 128px cells, 28PPU, Point, binary transparency. Animations separate, no locomotion sprite needed because boss hovers.
Lobby uses foundation-only Floor.png plus independent props, actors, walls/colliders and interactions. DressedReference.png is a concept reference only.
Art source, prompts, processor/QC and reference: ArtSource/LobbyRun_20261014.
Backup of prior scripts/scenes/prefabs/assets: Backups/LobbyRun_*.
Reference pages: https://soul-knight.fandom.com/wiki/Living_Room
https://soul-knight.fandom.com/wiki/Buffs
https://soul-knight.fandom.com/wiki/Bosses#Floor_1
This is a custom nine-room prototype adapting those general ideas to the CMS story, with original assets.");
 }
}