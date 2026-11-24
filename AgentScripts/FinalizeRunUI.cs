using System;using System.Linq;using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using DungeonCleaner.Systems;using DungeonCleaner.UI;
public static class FinalizeRunUI {
 static Font font;static Color navy=new Color(.025f,.05f,.09f,.98f),cyan=new Color(.3f,.9f,.9f),gold=new Color(1,.78f,.38f);
 static RectTransform Rect(string n,Transform p,Vector2 pos,Vector2 size){var g=new GameObject(n,typeof(RectTransform));var r=g.GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
 static Text Text(string txt,Transform p,Vector2 pos,Vector2 size,int fs,Color color){var t=Rect("Label",p,pos,size).gameObject.AddComponent<Text>();t.text=txt;t.font=font;t.fontSize=fs;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
 static Button Button(string n,string txt,Transform p,Vector2 pos,Color color){var r=Rect(n,p,pos,new Vector2(340,80));var im=r.gameObject.AddComponent<Image>();im.color=color;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;Text(txt,r,Vector2.zero,new Vector2(330,70),28,Color.white);return b;}
 public static string Apply(){
  font=AssetDatabase.LoadAssetAtPath<Font>("Packages/com.unity.dt.app-ui/PackageResources/Fonts/Inter-Regular.ttf");
  EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
  var gm=UnityEngine.Object.FindAnyObjectByType<GameManager>();var ui=gm.gameOverUI;
  foreach(Transform child in ui.transform)child.gameObject.SetActive(false);
  var image=ui.GetComponent<Image>();image.color=new Color(.015f,.025f,.04f,.94f);image.raycastTarget=true;
  var board=Rect("ResultBoard",ui.transform,Vector2.zero,new Vector2(1380,700));var bg=board.gameObject.AddComponent<Image>();bg.color=navy;
  var accent=Rect("Accent",board,new Vector2(0,345),new Vector2(1380,6)).gameObject.AddComponent<Image>();accent.color=cyan;accent.raycastTarget=false;
  ui.titleText=Text("",board,new Vector2(0,230),new Vector2(1260,100),52,gold);
  ui.messageText=Text("",board,new Vector2(0,95),new Vector2(1210,140),30,Color.white);
  ui.statsSummaryText=Text("",board,new Vector2(0,-65),new Vector2(1210,140),25,cyan);
  ui.restartButton=Button("Replay","CHƠI LẠI",board,new Vector2(-390,-235),new Color(.12f,.45f,.48f));
  ui.lobbyButton=Button("ReturnToLobby","VỀ SẢNH",board,new Vector2(0,-235),new Color(.15f,.25f,.36f));
  ui.quitButton=Button("QuitGame","THOÁT GAME",board,new Vector2(390,-235),new Color(.38f,.16f,.19f));
  ui.gameObject.SetActive(false);
  var quit=Button("QuitGame","THOÁT GAME",gm.pauseUI.transform,new Vector2(0,-330),new Color(.38f,.16f,.19f));UnityEditor.Events.UnityEventTools.AddPersistentListener(quit.onClick,gm.QuitGame);
  foreach(var t in gm.pauseUI.GetComponentsInChildren<Text>(true)){if(t.text.Contains("RESUME"))t.text="TIẾP TỤC";if(t.text.Contains("RESTART"))t.text="CHƠI LẠI";}
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
  var lobby=UnityEngine.Object.FindAnyObjectByType<LobbyController>();
  foreach(var t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))t.text=t.text.Replace("\\n","\n");
  var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
  var quick=canvas.transform.Find("QuickChoices").GetComponent<RectTransform>();quick.anchoredPosition=new Vector2(0,350);
  for(int i=0;i<4;i++)quick.GetChild(i).GetComponent<RectTransform>().anchoredPosition=new Vector2(-740+i*180,0);
  var weapons=canvas.transform.Find("WeaponChoices").GetComponent<RectTransform>();weapons.anchoredPosition=new Vector2(0,350);
  for(int i=0;i<4;i++){var r=weapons.GetChild(i).GetComponent<RectTransform>();r.anchoredPosition=new Vector2(200+i*180,0);r.sizeDelta=new Vector2(170,52);}
  var controls=canvas.transform.Find("Controls").GetComponent<RectTransform>();controls.anchoredPosition=new Vector2(485,-410);controls.sizeDelta=new Vector2(870,180);
  var label=controls.GetComponentsInChildren<Text>().First();label.rectTransform.sizeDelta=new Vector2(810,90);label.fontSize=21;
  lobby.detail.fontSize=24;
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return "Result actions and lobby layout ready";
 }
}