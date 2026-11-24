using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class FinishLobbyMap {
 public static string Main(){
  EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
  var tiles=AssetDatabase.LoadAllAssetsAtPath("Assets/Cainos/Pixel Art Top Down - Basic/Texture/TX Tileset Wall.png").OfType<Sprite>().ToDictionary(s=>s.name);
  var top=tiles["TX Tileset Wall_5"];var side=tiles["TX Tileset Wall_12"];
  var walls=GameObject.Find("CollisionAndWalls");
  foreach(var s in walls.GetComponentsInChildren<SpriteRenderer>())s.enabled=false;
  var root=new GameObject("WallArtwork").transform;
  for(int x=-13;x<=13;x++){Tile(top,new Vector2(x,7),root);Tile(top,new Vector2(x,-7),root);}
  for(int y=-6;y<=6;y++){Tile(side,new Vector2(-13.2f,y),root);Tile(side,new Vector2(13.2f,y),root);}
  var c=UnityEngine.Object.FindAnyObjectByType<DungeonCleaner.Systems.LobbyController>();
  var stations=c.heroStations.Concat(c.weaponStations).Concat(new[]{c.portal,c.books,c.supply}).Select(t=>new{name=t.name,x=t.position.x,y=t.position.y,interactionRadius=2}).ToArray();
  var boxes=walls.GetComponentsInChildren<BoxCollider2D>().Select(b=>new{name=b.name,x=b.transform.position.x,y=b.transform.position.y,w=b.size.x*b.transform.lossyScale.x,h=b.size.y*b.transform.lossyScale.y}).ToArray();
  var manifest=new{scene_mode="layered_raster",foundation="Assets/Art/Environments/Lobby/Floor.png",worldWidth=26,worldHeight=14,walkableBounds=new{xMin=-12.8,xMax=12.8,yMin=-6.7,yMax=6.7},visualOnlyReference="ArtSource/LobbyRun_20261014/DressedReference.png",independentObjects=stations,solidBoundaryColliders=boxes,spawn=new{x=0,y=-2.6},portalHook="LobbyController.StartRun",artSource="image_gen + existing project Cainos walls",collisionModel="boundary boxes plus prop footprint boxes",camera="orthographic fixed, 8.6"};
  File.WriteAllText("ArtSource/LobbyRun_20261014/lobby-layout.json",Newtonsoft.Json.JsonConvert.SerializeObject(manifest,Newtonsoft.Json.Formatting.Indented));
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  File.AppendAllText("Assets/Documentation/LobbyRun.md","\nResult panels show CHƠI LẠI / VỀ SẢNH / THOÁT GAME on death and victory. Replay resets the run while retaining the selected loadout. Quit stops Play in the Unity Editor and exits the built application.\nEditor preview: Dungeon Cleaner > Test View > Hiện bảng chết / Hiện bảng thắng / Hiện bảng nâng cấp while Game is playing.\n");
  return "Walls and layout manifest saved";
 }
 static void Tile(Sprite sprite,Vector2 position,Transform parent){var go=new GameObject("StoneWall");go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localScale=new Vector3(1/sprite.bounds.size.x,1/sprite.bounds.size.y,1);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=3;}
}