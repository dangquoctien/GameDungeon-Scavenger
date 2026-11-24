using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using DungeonCleaner.Systems;using DungeonCleaner.UI;
public static class PolishLobbyRun {
 public static string Apply(){
  foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)){
   if(t.name.StartsWith("Plant_")||t.name.StartsWith("Pedestal_")||t.name.StartsWith("Stool_")||t.name=="UpgradeManual"||t.name=="SupplyChest"){
    var sr=t.GetComponent<SpriteRenderer>();var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(sr.sprite.bounds.size.x*.55f,sr.sprite.bounds.size.y*.23f);c.offset=new Vector2(0,-sr.sprite.bounds.size.y*.15f);
   }
  }
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
  var gm=UnityEngine.Object.FindFirstObjectByType<GameManager>();gm.upgradeUI.transform.SetAsLastSibling();gm.gameOverUI.transform.SetAsLastSibling();gm.pauseUI.transform.SetAsLastSibling();
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
  return "Footprint collisions and popup order applied";
 }
}