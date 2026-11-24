using UnityEngine;
using DungeonCleaner.Systems;
namespace DungeonCleaner.Dungeon {
 [RequireComponent(typeof(Collider2D))]
 public class DoorController:MonoBehaviour {
  public bool isOpen=true;
  public SpriteRenderer doorSprite;public Collider2D doorCollider;
  public Color openColor=new Color(.1f,1,.6f,.15f),closedColor=new Color(1,.15f,.1f,.9f);
  void Awake(){ApplyState();}
  void OnValidate(){ApplyState();}
  void ApplyState(){
   if(doorSprite==null)doorSprite=GetComponent<SpriteRenderer>();
   if(doorCollider==null)doorCollider=GetComponent<Collider2D>();
   if(doorCollider!=null){doorCollider.isTrigger=false;doorCollider.enabled=!isOpen;}
   if(doorSprite!=null)doorSprite.color=isOpen?openColor:closedColor;
  }
  public void SetDoorState(bool open){
   bool changed=isOpen!=open;isOpen=open;ApplyState();
   if(changed&&Application.isPlaying)SoundManager.Instance?.PlaySound(open?SoundType.DoorOpen:SoundType.DoorClose);
  }
 }
}