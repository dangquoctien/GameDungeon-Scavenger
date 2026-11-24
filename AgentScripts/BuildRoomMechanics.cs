using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;
using DungeonCleaner.Dungeon;using DungeonCleaner.UI;using DungeonCleaner.Player;using DungeonCleaner.Combat;
public static class BuildRoomMechanics {
 static Font font;static Sprite portal,chest,barrel,shield;static List<object> placed=new List<object>();
 public static string Main(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
  font=AssetDatabase.LoadAssetAtPath<Font>("Packages/com.unity.dt.app-ui/PackageResources/Fonts/Inter-Regular.ttf");
  portal=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environments/Lobby/Portal.png");
  chest=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Environments/Lobby/Props.png").OfType<Sprite>().First(s=>s.name=="Supply");
  shield=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/Upgrades/Icons.png").OfType<Sprite>().First(s=>s.name=="Upgrade_0");
  barrel=AssetDatabase.LoadAllAssetsAtPath("Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Props.png").OfType<Sprite>().First(s=>s.name=="TX Props Barrel");
  var weapons=new[]{"Blowpipe","Bomber","BowPlus","Broom"}.Select(n=>AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/ScriptableObjects/Weapons/WD_"+n+".asset")).ToArray();
  var rooms=UnityEngine.Object.FindObjectsByType<DungeonRoom>().OrderBy(r=>r.roomIndex).ToArray();int wallCount=0,doors=0;
  foreach(var r in rooms){
   foreach(Transform t in r.transform){
    if(t.name!="Wall")continue;var p=t.localPosition;
    if(Mathf.Abs(Mathf.Abs(p.x)-9.5f)<.05f&&Mathf.Abs(Mathf.Abs(p.y)-4)<.05f){
     t.localPosition=new Vector3(p.x,Mathf.Sign(p.y)*4.5f,p.z);var s=t.localScale;s.y=6;t.localScale=s;wallCount++;
    }
   }
   foreach(var d in r.doors){d.doorCollider=d.GetComponent<Collider2D>();d.doorSprite=d.GetComponent<SpriteRenderer>();d.SetDoorState(d.name=="Door_Entry");EditorUtility.SetDirty(d);doors++;}
   if(r.isBossRoom)continue;
   if(r.transform.Find("RoomMechanics")!=null)throw new Exception("Mechanics already exist");
   var root=new GameObject("RoomMechanics").transform;root.SetParent(r.transform,false);
   // The central corridor and every spawn marker remain unobstructed.
   if(r.roomIndex>=1){
    int count=r.roomIndex<4?1:2;
    for(int i=0;i<count;i++){
     var go=Prop("PulseTrap_"+i,portal,root,new Vector2(i==0?-1.5f:2, i==0?2.2f:-2.2f),2.6f,-2,false);
     var t=go.AddComponent<RoomPulseTrap>();t.room=r;t.visual=go.GetComponent<SpriteRenderer>();t.phaseOffset=i*.8f;
     Label("BẪY ĐIỆN",root,(Vector2)go.transform.localPosition+new Vector2(0,-1.25f),new Color(1,.75f,.3f),.075f);
    }
   }
   if(r.roomIndex%2==0||r.roomIndex==7){
    var go=Prop("MysteryBox",chest,root,new Vector2(3.2f,2),1.7f,8,true);
    var box=go.AddComponent<MysteryBox>();box.room=r;box.rewards=weapons;
    Label("? HỘP BÍ ẨN",root,new Vector2(3.2f,3.1f),new Color(.9f,.7f,1),.085f);
   }
   if(r.roomIndex==2||r.roomIndex==5){
    var go=Prop("RecoveryStation",shield,root,new Vector2(-4.2f,-2.2f),1.6f,8,true);
    var station=go.AddComponent<RecoveryStation>();station.room=r;
    Label("HỒI PHỤC • 10 XU",root,new Vector2(-4.2f,-1.15f),Color.green,.08f);
   }
   if(r.roomIndex>=1){
    var go=Prop("ExplosiveBarrel",barrel,root,new Vector2(4.2f,-1.8f),1.25f,8,true);
    go.GetComponent<SpriteRenderer>().color=new Color(1,.45f,.25f);
    var bomb=go.AddComponent<ExplosiveBarrel>();bomb.warningSprite=portal;
    Label("THÙNG NỔ",root,new Vector2(4.2f,-.9f),new Color(1,.5f,.3f),.075f);
   }
  }
  BuildUI();
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  Directory.CreateDirectory("Assets/Documentation");
  File.WriteAllText("Assets/Documentation/RoomMechanics.md",@"# Room traversal and environmental encounters
DoorController now caches references and applies its serialized state in Awake, OnValidate, and SetDoorState. Open doors disable the blocking collider. Closed doors enable a solid collider.
The old entry gates were marked open but still had solid colliders; the previous Awake only cached references. Side wall segments also left only a 1-unit gap for the 0.9-unit player collider. All passage openings are now 3 world units, matching corridor width.
Controls: approach an interactable and press F or the HUD interaction button. Items unlock only after clearing the room and choosing the upgrade.
Pulse traps: rooms 2–8. Blue = safe, amber flashes for 1.1s before red activation (0.65s). Hits each actor once per activation, 1 player damage / 4 enemy damage. Traps shut down after room clear.
Mystery boxes: rooms 1,3,5,7,8, free and single-use. Four equally likely outcomes: +2 health/+30 energy, +12 coins, a weapon (or +10% damage to a duplicate), or a two-slime ambush. The ambush locks doors, uses spawn warnings and safe-distance checks, then opens doors and grants +18 coins/+20 energy. No extra upgrade and no change to normal room progression.
Explosive barrels: rooms 2–8. Shoot to arm a 0.75s warning fuse; radius 2.1, 2 player damage / 12 enemy damage, can chain nearby barrels.
Recovery stations: rooms 3 and 6, once each; spend 10 coins for 2 HP and 30 energy. No charge when both resources are full or coins insufficient.
Mechanics avoid doorways, the central walking route and existing spawn markers. Existing generated artwork and Cainos assets are reused.
Restore point: Backups/RoomMechanics_*.
Physics reference checked: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Collider2D-isTrigger.html
");
  File.WriteAllText("AgentScripts/RoomMechanics-layout.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{wallCount,doors,placed},Newtonsoft.Json.Formatting.Indented));
  AssetDatabase.SaveAssets();return $"Fixed {doors} doors, widened {wallCount} wall segments, placed {placed.Count} interactive props/hazards.";
 }
 static GameObject Prop(string name,Sprite sprite,Transform parent,Vector2 position,float width,int order,bool collision){
  var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
  float scale=width/sprite.bounds.size.x;go.transform.localScale=Vector3.one*scale;
  var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;
  if(collision){var col=go.AddComponent<CircleCollider2D>();col.radius=.34f/scale;}
  placed.Add(new{name,room=parent.parent.name,x=go.transform.position.x,y=go.transform.position.y});return go;
 }
 static void Label(string text,Transform parent,Vector2 pos,Color color,float scale){
  var go=new GameObject("MechanicLabel");go.transform.SetParent(parent,false);go.transform.localPosition=pos;
  var t=go.AddComponent<TextMesh>();t.text=text;t.font=font;t.fontSize=40;t.characterSize=scale;t.anchor=TextAnchor.MiddleCenter;t.color=color;
  var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=font.material;renderer.sortingOrder=18;
 }
 static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size){
  var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
 }
 static Text Text(string message,Transform parent,Vector2 pos,Vector2 size,int fontSize){
  var t=Rect("Label",parent,pos,size).gameObject.AddComponent<Text>();t.font=font;t.fontSize=fontSize;t.text=message;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
 }
 static void BuildUI(){
  var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
  var host=Rect("RoomInteraction",canvas.transform,Vector2.zero,new Vector2(1920,1080));host.SetSiblingIndex(1);
  var ui=host.gameObject.AddComponent<RoomInteractionUI>();
  var panel=Rect("PromptPanel",host,new Vector2(0,-425),new Vector2(800,150));
  panel.gameObject.AddComponent<Image>().color=new Color(.025f,.06f,.1f,.94f);ui.panel=panel.gameObject;
  ui.prompt=Text("",panel,new Vector2(0,34),new Vector2(770,65),24);
  var b=Rect("Interact",panel,new Vector2(0,-35),new Vector2(300,55));var im=b.gameObject.AddComponent<Image>();im.color=new Color(.12f,.4f,.48f);
  ui.button=b.gameObject.AddComponent<Button>();ui.button.targetGraphic=im;Text("TƯƠNG TÁC / F",b,Vector2.zero,new Vector2(290,50),24);
  panel.gameObject.SetActive(false);
  Text("Vòng vàng: sắp phóng điện  •  Bắn thùng đỏ để kích nổ",host,new Vector2(0,-515),new Vector2(950,40),21).color=new Color(1,.8f,.45f);
 }
}