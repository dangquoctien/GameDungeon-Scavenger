#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.UI;

public static class FloorThreeMapScenePreview
{
    const string PreviewRootName = "Floor3_EditorPreview";
    const float RoomWidth = 20f, RoomHeight = 16f, StepX = 24f, StepY = 20f, PassageWidth = 3.2f, WallThickness = 0.55f;
    static readonly Vector2Int[] Cells =
    {
        new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0), new Vector2Int(3,0),
        new Vector2Int(3,1), new Vector2Int(3,2), new Vector2Int(0,1), new Vector2Int(0,2),
        new Vector2Int(1,2), new Vector2Int(2,2), new Vector2Int(2,3), new Vector2Int(3,3)
    };
    static readonly int[,] Edges =
    {
        {0,1},{1,2},{2,3},{3,4},{4,5},{5,11},
        {0,6},{6,7},{7,8},{8,9},{9,10},{10,11},{9,5}
    };

    [MenuItem("Dungeon Cleaner/Level 3/Build Edit Mode Map Preview")]
    public static void BuildPreview()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "DarkCathedral_Catacombs")
        {
            EditorUtility.DisplayDialog("Level 3 Preview", "Open DarkCathedral_Catacombs first.", "OK");
            return;
        }

        RemoveOldPreview();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null || IsCoreSceneObject(root)) continue;
            Undo.DestroyObjectImmediate(root);
        }

        var set = Resources.Load<Floor3SpriteSet>("Floor3SpriteSet");
        if (set == null || set.floorSprite == null || set.wallSprite == null)
        {
            EditorUtility.DisplayDialog("Level 3 Preview", "Floor3SpriteSet is missing its floor or wall sprite.", "OK");
            return;
        }

        var rootPreview = new GameObject(PreviewRootName);
        Undo.RegisterCreatedObjectUndo(rootPreview, "Build Level 3 map preview");
        var rooms = new Transform[Cells.Length];
        for (int i = 0; i < Cells.Length; i++)
        {
            Vector3 center = RoomCenter(i);
            rooms[i] = CreateRoomPreview(rootPreview.transform, i, center, set.floorSprite, set.wallSprite);
        }

        CreatePassages(rootPreview.transform, set.floorSprite);
        CreateStagingPreview(rootPreview.transform, set.floorSprite, set.wallSprite);
        AddProps(rootPreview.transform);
        AddTitle(rootPreview.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = rootPreview;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("[FloorThree] Edit Mode map preview created. Runtime gameplay still uses FloorThreeMapGenerator.");
    }

    static bool IsCoreSceneObject(GameObject go)
    {
        return go.GetComponent<Camera>() != null ||
               go.GetComponent<GameManager>() != null ||
               go.GetComponent<PlayerStats>() != null ||
               go.GetComponent<EventSystem>() != null ||
               go.GetComponent<Canvas>() != null ||
               go.GetComponentInChildren<HUDController>(true) != null;
    }

    static void RemoveOldPreview()
    {
        var old = GameObject.Find(PreviewRootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
    }

    static Vector3 RoomCenter(int index) => new Vector3(Cells[index].x * StepX, Cells[index].y * StepY, 0f);

    static Transform CreateRoomPreview(Transform parent, int index, Vector3 center, Sprite floor, Sprite wall)
    {
        var holder = new GameObject(index == 11 ? "Room_11_BOSS" : "Room_" + index);
        holder.transform.SetParent(parent, false);
        holder.transform.position = center;
        var floorGo = new GameObject("Floor");
        floorGo.transform.SetParent(holder.transform, false);
        var renderer = floorGo.AddComponent<SpriteRenderer>();
        renderer.sprite = floor;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(RoomWidth, RoomHeight);
        renderer.color = index == 11 ? new Color(0.58f,0.23f,0.15f) : new Color(0.56f,0.62f,0.56f);
        renderer.sortingOrder = -20;

        AddRoomWalls(holder.transform, index, center, wall);
        AddLabel(holder.transform, index == 11 ? "BOSS • FIRE WOLF" : "ROOM " + index, center + new Vector3(0f, 6.4f, -0.2f),
            index == 11 ? new Color(1f,0.34f,0.16f) : Color.white);
        return holder.transform;
    }

    static void AddRoomWalls(Transform parent, int room, Vector3 center, Sprite wall)
    {
        float hw=RoomWidth*0.5f, hh=RoomHeight*0.5f;
        float side=(RoomHeight-PassageWidth)*0.5f, top=(RoomWidth-PassageWidth)*0.5f;
        float sideOffset=side*0.5f+PassageWidth*0.5f, topOffset=top*0.5f+PassageWidth*0.5f;
        bool left=HasOpening(room,-1,0), right=HasOpening(room,1,0), up=HasOpening(room,0,1), down=HasOpening(room,0,-1);
        if(left){Wall(parent,center+new Vector3(-hw,sideOffset),side,true,wall); Wall(parent,center+new Vector3(-hw,-sideOffset),side,true,wall);} else Wall(parent,center+new Vector3(-hw,0),RoomHeight,true,wall);
        if(right){Wall(parent,center+new Vector3(hw,sideOffset),side,true,wall); Wall(parent,center+new Vector3(hw,-sideOffset),side,true,wall);} else Wall(parent,center+new Vector3(hw,0),RoomHeight,true,wall);
        if(up){Wall(parent,center+new Vector3(topOffset,hh),top,false,wall); Wall(parent,center+new Vector3(-topOffset,hh),top,false,wall);} else Wall(parent,center+new Vector3(0,hh),RoomWidth,false,wall);
        if(down){Wall(parent,center+new Vector3(topOffset,-hh),top,false,wall); Wall(parent,center+new Vector3(-topOffset,-hh),top,false,wall);} else Wall(parent,center+new Vector3(0,-hh),RoomWidth,false,wall);
    }

    static bool HasOpening(int room, int dx, int dy)
    {
        Vector2Int wanted=Cells[room]+new Vector2Int(dx,dy);
        for(int e=0;e<Edges.GetLength(0);e++)
        {
            int a=Edges[e,0],b=Edges[e,1];
            if(a==room && Cells[b]==wanted || b==room && Cells[a]==wanted) return true;
        }
        return false;
    }

    static void CreatePassages(Transform parent, Sprite floor)
    {
        for(int e=0;e<Edges.GetLength(0);e++)
        {
            int a=Edges[e,0],b=Edges[e,1];
            Vector3 pa=RoomCenter(a),pb=RoomCenter(b),mid=(pa+pb)*0.5f;
            bool horizontal=Mathf.Abs(pa.x-pb.x)>0.1f;
            var go=new GameObject("Passage_"+a+"_"+b);
            go.transform.SetParent(parent,false);
            go.transform.position=mid;
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sprite=floor; sr.drawMode=SpriteDrawMode.Tiled;
            sr.size=horizontal?new Vector2(StepX-RoomWidth,PassageWidth):new Vector2(PassageWidth,StepY-RoomHeight);
            sr.color=new Color(0.31f,0.55f,0.49f); sr.sortingOrder=-19;
            float offset=(PassageWidth+WallThickness)*0.5f;
            if(horizontal)
            {
                Wall(parent,mid+new Vector3(0,offset),StepX-RoomWidth,false,Resources.Load<Floor3SpriteSet>("Floor3SpriteSet").wallSprite);
                Wall(parent,mid-new Vector3(0,offset),StepX-RoomWidth,false,Resources.Load<Floor3SpriteSet>("Floor3SpriteSet").wallSprite);
            }
            else
            {
                Wall(parent,mid+new Vector3(offset,0),StepY-RoomHeight,true,Resources.Load<Floor3SpriteSet>("Floor3SpriteSet").wallSprite);
                Wall(parent,mid-new Vector3(offset,0),StepY-RoomHeight,true,Resources.Load<Floor3SpriteSet>("Floor3SpriteSet").wallSprite);
            }
        }
    }

    static void CreateStagingPreview(Transform parent, Sprite floor, Sprite wall)
    {
        Vector3 center=new Vector3(-StepX,0,0);
        var go=new GameObject("Employee_CheckIn_Staging");
        go.transform.SetParent(parent,false); go.transform.position=center;
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=floor; sr.drawMode=SpriteDrawMode.Tiled; sr.size=new Vector2(RoomWidth,RoomHeight); sr.color=new Color(0.34f,0.4f,0.38f); sr.sortingOrder=-20;
        AddLabel(parent,"CHECK-IN • ENTRY",center+new Vector3(0,6.4f,-0.2f),new Color(0.6f,1f,0.8f));
        Vector3 mid=(center+RoomCenter(0))*0.5f;
        var passage=new GameObject("Entry_Passage"); passage.transform.SetParent(parent,false); passage.transform.position=mid;
        var ps=passage.AddComponent<SpriteRenderer>(); ps.sprite=floor; ps.drawMode=SpriteDrawMode.Tiled; ps.size=new Vector2(StepX-RoomWidth,PassageWidth); ps.color=new Color(0.31f,0.45f,0.43f); ps.sortingOrder=-19;
        Wall(parent,mid+new Vector3(0,(PassageWidth+WallThickness)*0.5f),StepX-RoomWidth,false,wall);
        Wall(parent,mid-new Vector3(0,(PassageWidth+WallThickness)*0.5f),StepX-RoomWidth,false,wall);
        Wall(parent,center+new Vector3(0,RoomHeight*0.5f),RoomWidth,false,wall);
        Wall(parent,center+new Vector3(0,-RoomHeight*0.5f),RoomWidth,false,wall);
        Wall(parent,center+new Vector3(-RoomWidth*0.5f,0),RoomHeight,true,wall);
    }

    static void Wall(Transform parent, Vector3 pos, float length, bool vertical, Sprite sprite)
    {
        var go=new GameObject("Wall"); go.transform.SetParent(parent,false); go.transform.position=pos;
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.drawMode=SpriteDrawMode.Tiled;
        sr.size=vertical?new Vector2(WallThickness,length):new Vector2(length,WallThickness);
        sr.color=new Color(0.55f,0.47f,0.66f); sr.sortingOrder=12;
    }

    static void AddProps(Transform parent)
    {
        for(int i=0;i<Cells.Length;i++)
        {
            Vector3 c=RoomCenter(i);
            if(i==11) { Prop(parent,"cyber_reactor_core","Reactor_Core",c,1.35f); Prop(parent,"cyber_terminal_holo","Boss_Control",c+new Vector3(-7,5.4f),1.1f); continue; }
            if(i==0){Prop(parent,"cyber_terminal_holo","Shift_Terminal",c+new Vector3(-7,5.1f),1.05f); Prop(parent,"cyber_crates_stack","CheckIn_Supplies",c+new Vector3(7,-5),1.1f);}
            if(i%2==0||i==5||i==8){Prop(parent,"cyber_pylon_neon","Server_Bank_A",c+new Vector3(-6.4f,2.5f),1.15f); Prop(parent,"cyber_pylon_neon","Server_Bank_B",c+new Vector3(6.4f,-2.5f),1.15f);}
            if(i==6||i==8||i==9||i==10){Prop(parent,"cyber_crates_stack","Hidden_Supplies",c+new Vector3(-6.8f,-5.1f),1.1f); Prop(parent,"cyber_cable_spool","Cable_Cover",c+new Vector3(6.9f,4.8f),1.05f);}
        }
    }

    static void Prop(Transform parent,string spriteName,string objectName,Vector3 pos,float scale)
    {
        var sprite=Resources.Load<Sprite>("Props/CyberCanal/"+spriteName); if(sprite==null)return;
        var go=new GameObject(objectName); go.transform.SetParent(parent,false); go.transform.position=pos; go.transform.localScale=Vector3.one*scale;
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sortingOrder=6;
    }

    static void AddTitle(Transform parent)
    {
        AddLabel(parent,"DUNGEONCORP • REACTOR CORE / SERVER VAULT",new Vector3(24,75,-0.2f),new Color(1f,0.72f,0.35f));
        AddLabel(parent,"SIDE LOOT  ←  TWO SERVICE ROUTES  →  FIRE WOLF",new Vector3(24,72,-0.2f),Color.white);
    }

    static void AddLabel(Transform parent,string text,Vector3 pos,Color color)
    {
        var go=new GameObject("Map_Label_"+text.Replace(" ","_")); go.transform.SetParent(parent,false); go.transform.position=pos; go.transform.rotation=Quaternion.Euler(0f,0f,180f);
        var mesh=go.AddComponent<TextMesh>(); mesh.text=text; mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center;
        mesh.characterSize=0.18f; mesh.fontSize=64; mesh.color=color;
        var renderer=go.GetComponent<MeshRenderer>(); renderer.sortingOrder=30;
    }
}
#endif
