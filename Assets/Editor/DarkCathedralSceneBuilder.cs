using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class DarkCathedralSceneBuilder
{
    const string ScenePath = "Assets/Scenes/DarkCathedral_Catacombs.unity";
    const string MaterialPath = "Assets/Art/Environments/DarkCathedral/Materials/";
    static Transform root;
    static Material floorCave, floorTile, floorEarth, wallStone, trim, rock, bone, moss, water, mirror, black, gold, torchGlow, enemyGreen, enemyRed;

    public static string Build()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) return "Open the new DarkCathedral_Catacombs scene before building.";
        SceneManager.SetActiveScene(scene);
        var existing = GameObject.Find("DarkCathedral_World");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
        root = new GameObject("DarkCathedral_World").transform;

        BuildMaterials();
        BuildLighting();
        BuildArchitecture();
        BuildRoomDressing();
        BuildEncounters();
        BuildCamera();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Built Dark Cathedral: 9 connected 3D chambers, gothic ribs, cave vaults, dark lighting, themed encounter proxies and reactive props.";
    }

    static Texture2D NoiseTexture(string name, int seed, float contrast)
    {
        string path = MaterialPath + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var colors = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float broad = Mathf.PerlinNoise((x + seed) * .045f, (y + seed * 3) * .045f);
            float grain = Mathf.PerlinNoise((x + seed * 7) * .17f, (y + seed * 11) * .17f);
            float fine = Mathf.PerlinNoise((x + seed * 13) * .42f, (y + seed * 5) * .42f);
            float v = Mathf.Clamp01(.88f + (broad - .5f) * contrast + (grain - .5f) * contrast * .34f + (fine - .5f) * contrast * .12f);
            colors[y * size + x] = new Color(v, v, v, 1f);
        }
        texture.SetPixels(colors); texture.Apply(true, false); AssetDatabase.CreateAsset(texture, path); return texture;
    }

    static Material MakeMaterial(string name, Color color, float smooth, float metal, Texture2D texture)
    {
        string path = MaterialPath + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.SetFloat("_Glossiness", smooth);
        material.SetFloat("_Metallic", metal);
        if (texture != null) material.mainTexture = texture;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material MakeEmissive(string name, Color color, float intensity)
    {
        var m = MakeMaterial(name, color, .7f, .05f, null);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildMaterials()
    {
        var stoneNoise = NoiseTexture("StoneGrain", 17, .34f);
        var floorNoise = NoiseTexture("FlagstoneGrain", 41, .23f);
        var earthNoise = NoiseTexture("BurialSoilGrain", 83, .38f);
        var rockNoise = NoiseTexture("CaveRockGrain", 29, .44f);
        floorCave = MakeMaterial("MAT_CaveBasalt", DarkCathedralPalette.Floor, .16f, .02f, rockNoise);
        floorTile = MakeMaterial("MAT_CryptFlagstone", DarkCathedralPalette.Floor * 1.08f, .2f, .03f, floorNoise);
        floorEarth = MakeMaterial("MAT_CemeterySoil", DarkCathedralPalette.Moss * .72f, .08f, 0f, earthNoise);
        wallStone = MakeMaterial("MAT_AshStone", DarkCathedralPalette.Wall, .14f, .025f, stoneNoise);
        trim = MakeMaterial("MAT_WornArchStone", DarkCathedralPalette.Trim, .22f, .025f, stoneNoise);
        rock = MakeMaterial("MAT_CaveRock", DarkCathedralPalette.Wall * .8f, .08f, 0f, rockNoise);
        bone = MakeMaterial("MAT_OldBone", DarkCathedralPalette.Bone * .64f, .14f, 0f, stoneNoise);
        moss = MakeMaterial("MAT_BlackMoss", DarkCathedralPalette.Moss, .08f, 0f, earthNoise);
        water = MakeMaterial("MAT_StillWater", DarkCathedralPalette.Water, .86f, .18f, floorNoise);
        mirror = MakeMaterial("MAT_BlackMirror", DarkCathedralPalette.Mirror * .48f, .94f, .68f, null);
        mirror.EnableKeyword("_EMISSION"); mirror.SetColor("_EmissionColor", DarkCathedralPalette.Mirror * .025f);
        black = MakeMaterial("MAT_VoidStone", DarkCathedralPalette.Shadow, .04f, 0f, rockNoise);
        gold = MakeMaterial("MAT_OldBrass", DarkCathedralPalette.Torch * .75f, .55f, .62f, null);
        torchGlow = MakeEmissive("MAT_TorchEmber", DarkCathedralPalette.Torch, 1.8f);
        enemyGreen = MakeMaterial("MAT_SlimeAcid", new Color(.31f,.43f,.13f), .78f, .05f, null);
        enemyRed = MakeEmissive("MAT_DroneEye", new Color(.72f,.08f,.035f), 1.2f);
    }

    static void BuildLighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = DarkCathedralPalette.ColdLight * .55f;
        RenderSettings.ambientEquatorColor = DarkCathedralPalette.Wall * .82f;
        RenderSettings.ambientGroundColor = DarkCathedralPalette.Shadow * 5f;
        RenderSettings.ambientIntensity = 1.25f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.035f,.032f,.03f,1f);
        RenderSettings.fogDensity = .008f;

        var moon = new GameObject("Cold_Moon_Bounce"); moon.transform.SetParent(root, false);
        moon.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
        var sun = moon.AddComponent<Light>();
        sun.type = LightType.Directional; sun.color = DarkCathedralPalette.ColdLight;
        sun.intensity = .66f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .62f;
    }

    static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true, Quaternion? rotation = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = scale;
        if (rotation.HasValue) go.transform.rotation = rotation.Value;
        var renderer = go.GetComponent<Renderer>(); renderer.sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name; go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Cylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void WallRunX(Transform parent, float z, float x0, float x1, float opening, float openingWidth, float height, float thickness, Material mat)
    {
        if (float.IsNaN(opening)) { Cube("Ash masonry wall", parent, new Vector3((x0+x1)*.5f,height*.5f,z), new Vector3(x1-x0,height,thickness), mat); return; }
        float half = openingWidth * .5f;
        if (opening-half > x0) Cube("Ash masonry wall", parent, new Vector3((x0+opening-half)*.5f,height*.5f,z), new Vector3(opening-half-x0,height,thickness), mat);
        if (opening+half < x1) Cube("Ash masonry wall", parent, new Vector3((opening+half+x1)*.5f,height*.5f,z), new Vector3(x1-opening-half,height,thickness), mat);
    }

    static void WallRunZ(Transform parent, float x, float z0, float z1, float opening, float openingWidth, float height, float thickness, Material mat)
    {
        if (float.IsNaN(opening)) { Cube("Ash masonry wall", parent, new Vector3(x,height*.5f,(z0+z1)*.5f), new Vector3(thickness,height,z1-z0), mat); return; }
        float half = openingWidth * .5f;
        if (opening-half > z0) Cube("Ash masonry wall", parent, new Vector3(x,height*.5f,(z0+opening-half)*.5f), new Vector3(thickness,height,opening-half-z0), mat);
        if (opening+half < z1) Cube("Ash masonry wall", parent, new Vector3(x,height*.5f,(opening+half+z1)*.5f), new Vector3(thickness,height,z1-opening-half), mat);
    }

    static void ArchRib(Transform parent, Vector3 center, float width, float spring, float rise, float thickness, float depth, Material mat, float yaw = 0f, int pieces = 14)
    {
        Vector2 Point(float t)
        {
            float x = (t-.5f)*width;
            float y = spring + rise * (1f - Mathf.Pow(Mathf.Abs(2f*t-1f), 1.45f));
            return new Vector2(x,y);
        }
        for (int i=0;i<pieces;i++)
        {
            Vector2 a=Point(i/(float)pieces), b=Point((i+1)/(float)pieces), mid=(a+b)*.5f;
            float len=Vector2.Distance(a,b)+.12f;
            float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
            var p=center + Quaternion.Euler(0f,yaw,0f)*new Vector3(mid.x,mid.y,0f);
            var rot=Quaternion.Euler(0f,yaw,angle);
            Cube("Gothic rib stone",parent,p,new Vector3(len,thickness,depth),mat,false,rot);
        }
        var key=center + Quaternion.Euler(0f,yaw,0f)*new Vector3(0f,spring+rise,0f);
        Cube("Arch keystone",parent,key,new Vector3(thickness*1.45f,thickness*1.45f,depth*1.12f),mat,false,Quaternion.Euler(0f,yaw,0f));
    }

    static void DoorRib(Transform parent, Vector3 center, bool alongZ, Material mat)
    {
        ArchRib(parent, center, 4.1f, 2.25f, 1.45f, .42f, .92f, mat, alongZ ? 90f : 0f, 10);
        if (alongZ)
        {
            for(int s=-1;s<=1;s+=2) { Cylinder("Door pier",parent,center+new Vector3(s*2.12f,1.12f,0),new Vector3(.55f,2.25f,.55f),mat,false); }
        }
        else
        {
            for(int s=-1;s<=1;s+=2) { Cylinder("Door pier",parent,center+new Vector3(0,1.12f,s*2.12f),new Vector3(.55f,2.25f,.55f),mat,false); }
        }
    }

    static void Room(string name, Vector2 center, float width, float depth, Material floor, float west=float.NaN, float east=float.NaN, float south=float.NaN, float north=float.NaN, bool high=false)
    {
        var room=new GameObject(name).transform; room.SetParent(root,false);
        float x=center.x,z=center.y; float h=high?7f:5.4f; float thick=.9f;
        Cube("Uneven floor slab",room,new Vector3(x,-.35f,z),new Vector3(width,.7f,depth),floor);
        // raised stone kerb at the wall foot; thresholds stay open at all routes
        WallRunX(room,z-depth*.5f,x-width*.5f,x+width*.5f,south,width>17?4.8f:4.2f,h,thick,wallStone);
        WallRunX(room,z+depth*.5f,x-width*.5f,x+width*.5f,north,width>17?4.8f:4.2f,h,thick,wallStone);
        WallRunZ(room,x-width*.5f,z-depth*.5f,z+depth*.5f,west,width>17?4.8f:4.2f,h,thick,wallStone);
        WallRunZ(room,x+width*.5f,z-depth*.5f,z+depth*.5f,east,width>17?4.8f:4.2f,h,thick,wallStone);
        // stone cap and pilasters break the planar wall silhouettes
        for(float px=x-width*.5f+1.2f;px<x+width*.5f;px+=4.2f)
        {
            Cube("Wall cap",room,new Vector3(px,h+.08f,z-depth*.5f),new Vector3(3.8f,.24f,1.05f),trim,false);
            Cube("Wall cap",room,new Vector3(px,h+.08f,z+depth*.5f),new Vector3(3.8f,.24f,1.05f),trim,false);
        }
        for(float pz=z-depth*.5f+1.2f;pz<z+depth*.5f;pz+=4.2f)
        {
            Cube("Wall cap",room,new Vector3(x-width*.5f,h+.08f,pz),new Vector3(1.05f,.24f,3.8f),trim,false);
            Cube("Wall cap",room,new Vector3(x+width*.5f,h+.08f,pz),new Vector3(1.05f,.24f,3.8f),trim,false);
        }
        if(!float.IsNaN(south)) DoorRib(room,new Vector3(south,0,z-depth*.5f),false,trim);
        if(!float.IsNaN(north)) DoorRib(room,new Vector3(north,0,z+depth*.5f),false,trim);
        if(!float.IsNaN(west)) DoorRib(room,new Vector3(x-width*.5f,0,west),true,trim);
        if(!float.IsNaN(east)) DoorRib(room,new Vector3(x+width*.5f,0,east),true,trim);
    }

    static void Corridor(string name, Vector3 start, Vector3 end, float width, Material floor, int arches=2)
    {
        var go=new GameObject(name).transform; go.SetParent(root,false);
        Vector3 delta=end-start; float length=delta.magnitude; float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        Quaternion rot=Quaternion.Euler(0f,yaw,0f); Vector3 mid=(start+end)*.5f;
        Cube("Passage floor",go,new Vector3(mid.x,-.34f,mid.z),new Vector3(width,.68f,length),floor,true,rot);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 offset=rot*new Vector3(side*(width*.5f+.12f),2.25f,0f);
            Cube("Passage wall",go,new Vector3(mid.x+offset.x,offset.y,mid.z+offset.z),new Vector3(.65f,4.5f,length),wallStone,true,rot);
        }
        for(int i=0;i<arches;i++)
        {
            float t=(i+1f)/(arches+1f); Vector3 c=Vector3.Lerp(start,end,t);
            ArchRib(go,c,width-.5f,2.35f,1.85f,.36f,.55f,trim,yaw,10);
        }
        AddTorch(go,Vector3.Lerp(start,end,.25f)+Vector3.up*3.5f,rot*Vector3.left);
        AddTorch(go,Vector3.Lerp(start,end,.75f)+Vector3.up*3.5f,rot*Vector3.right);
    }

    static void AddColumn(Transform parent, Vector3 p, float h, Material mat)
    {
        Cylinder("Fluted column",parent,p+Vector3.up*h*.5f,new Vector3(.82f,h,.82f),mat,true);
        Cylinder("Column base",parent,p+Vector3.up*.24f,new Vector3(1.18f,.48f,1.18f),trim,true);
        Cube("Column capital",parent,p+Vector3.up*(h-.1f),new Vector3(1.42f,.36f,1.42f),trim,true);
    }

    static void AddTorch(Transform parent, Vector3 p, Vector3 face)
    {
        var holder=Cube("Iron wall torch",parent,p+face*.3f,new Vector3(.22f,.8f,.22f),gold,false,Quaternion.Euler(0,0,18));
        Sphere("Amber ember",parent,p+face*.3f+Vector3.up*.55f,new Vector3(.23f,.46f,.23f),torchGlow,false);
        var lightObj=new GameObject("Flickering amber pool"); lightObj.transform.SetParent(holder.transform,false); lightObj.transform.localPosition=Vector3.up*.62f;
        var l=lightObj.AddComponent<Light>(); l.type=LightType.Point; l.color=DarkCathedralPalette.Torch; l.intensity=2.1f; l.range=10f; l.shadows=LightShadows.None;
    }

    static void BuildArchitecture()
    {
        // The route is a broken loop, not a repeated room grid: cave -> drowned chapel -> nave,
        // with a cemetery / ossuary loop above and two crypt branches below.
        Room("01_Sable_Grotto",new Vector2(-26,0),14,16,floorCave,east:0,high:true);
        Room("02_Drowned_Vestibule",new Vector2(-7,0),14,14,floorTile,west:0,east:0,south:-10,north:-7);
        Room("03_Grand_Nave",new Vector2(14,0),18,22,floorTile,west:0,east:-5,south:14,north:14,high:true);
        Room("04_Maintenance_Crypt",new Vector2(34,-5),14,14,floorCave,west:-5,north:34);
        Room("05_Black_Mirror_Vestry",new Vector2(34,13),14,14,floorTile,south:34,west:13,north:34);
        Room("06_Graveyard_Cloister",new Vector2(14,26),24,12,floorEarth,south:14,west:26,east:26,high:true);
        Room("07_Ossuary",new Vector2(-10,26),18,12,floorTile,east:26,south:-10,high:true);
        Room("08_Reliquary_Pit",new Vector2(14,-20),18,12,floorCave,north:14,west:-20,high:true);
        Room("09_Sarcophagus_Gallery",new Vector2(-10,-17),14,12,floorTile,north:-10,east:-17);

        Corridor("Passage_Grotto_to_Vestibule",new Vector3(-19,0,0),new Vector3(-14,0,0),4.2f,floorCave,1);
        Corridor("Passage_Vestibule_to_Nave",new Vector3(0,0,0),new Vector3(5,0,0),4.2f,floorTile,1);
        Corridor("Passage_Nave_to_Crypt",new Vector3(23,0,-5),new Vector3(27,0,-5),3.8f,floorCave,1);
        Corridor("Passage_Crypt_to_Vestry",new Vector3(34,0,2),new Vector3(34,0,6),3.8f,floorCave,1);
        Corridor("Passage_Vestry_to_Cemetery",new Vector3(27,0,13),new Vector3(26,0,13),3.8f,floorTile,0);
        Corridor("Passage_Cemetery_to_Ossuary",new Vector3(2,0,26),new Vector3(-1,0,26),4f,floorEarth,0);
        Corridor("Passage_Nave_to_Reliquary",new Vector3(14,0,-11),new Vector3(14,0,-14),4f,floorCave,1);
        Corridor("Passage_Vestibule_to_Gallery",new Vector3(-7,0,-7),new Vector3(-10,0,-11),3.8f,floorCave,1);
        Corridor("Passage_Gallery_to_Reliquary",new Vector3(-3,0,-17),new Vector3(5,0,-17),3.8f,floorCave,2);
        Corridor("North_Burial_Walk",new Vector3(-7,0,7),new Vector3(-10,0,20),3.8f,floorCave,3);
        Corridor("Nave_to_Graveyard_Processional",new Vector3(14,0,11),new Vector3(14,0,20),4.5f,floorTile,2);
        Corridor("Vestry_to_Graveyard_Side_Door",new Vector3(34,0,20),new Vector3(26,0,26),3.6f,floorCave,1);

        // Nave: layered piers and exposed intersecting ribs create a high vaulted ceiling without hiding the floor from the top-down view.
        var nave=GameObject.Find("03_Grand_Nave").transform;
        foreach(float z in new[]{-7f,0f,7f})
        {
            AddColumn(nave,new Vector3(7,0,z),5.2f,trim); AddColumn(nave,new Vector3(21,0,z),5.2f,trim);
            ArchRib(nave,new Vector3(14,0,z),13.8f,5f,3.5f,.58f,.78f,trim,0f,18);
        }
        ArchRib(nave,new Vector3(14,0,0),19f,5f,3.2f,.42f,.58f,wallStone,90f,18);
        // Nave altar apse, altar rails and stained-glass color insets.
        Cube("Sanctuary dais",nave,new Vector3(14,.22f,8.4f),new Vector3(8,.45f,3.6f),trim,true);
        Cube("Altar slab",nave,new Vector3(14,1.1f,9f),new Vector3(4.8f,1.5f,1.4f),bone,true);
        for(int i=0;i<5;i++)
        {
            var glass=Cube("Dark stained glass",nave,new Vector3(8+i*3,3.9f,10.8f),new Vector3(1.4f,3.7f,.12f),MakeMaterial("MAT_StainedGlass_"+i,new Color(.055f,.075f,.08f),.58f,.12f,null),false);
        }
        AddTorch(nave,new Vector3(8,4.7f,6f),Vector3.back); AddTorch(nave,new Vector3(20,4.7f,6f),Vector3.back);

        // Low ribs in the cave chambers; the masonry changes to rough boulder clusters.
        var cave=GameObject.Find("01_Sable_Grotto").transform;
        for(int i=0;i<4;i++)
        {
            float z=-5.5f+i*3.6f;
            ArchRib(cave,new Vector3(-26,0,z),12.2f,3.3f,2.5f,.72f,.95f,rock,0f,14);
            RockCluster(cave,new Vector3(-32.5f,0,z+.3f),i);
        }
        var crypt=GameObject.Find("04_Maintenance_Crypt").transform;
        for(int i=0;i<2;i++) ArchRib(crypt,new Vector3(34,0,-8+i*6),10.8f,3.6f,2.2f,.48f,.64f,trim,0f,12);
        var vestry=GameObject.Find("05_Black_Mirror_Vestry").transform;
        ArchRib(vestry,new Vector3(34,0,13),11f,4.3f,3f,.46f,.7f,trim,0f,14);
        var grave=GameObject.Find("06_Graveyard_Cloister").transform;
        ArchRib(grave,new Vector3(14,0,26),17f,4.4f,2.6f,.48f,.65f,trim,90f,16);
        var ossuary=GameObject.Find("07_Ossuary").transform;
        for(int i=0;i<3;i++) ArchRib(ossuary,new Vector3(-10,0,22+i*4),14f,4f,2.6f,.48f,.62f,trim,0f,14);
        var reliquary=GameObject.Find("08_Reliquary_Pit").transform;
        ArchRib(reliquary,new Vector3(14,0,-20),16f,4.2f,3.1f,.5f,.7f,trim,0f,16);
    }

    static void RockCluster(Transform parent, Vector3 center, int seed)
    {
        for(int i=0;i<5;i++)
        {
            float x=center.x+(i-2)*.56f; float y=.45f+(i%2)*.3f; float z=center.z+Mathf.Sin(i*2.3f+seed)*.6f;
            var r=Sphere("Basalt outcrop",parent,new Vector3(x,y,z),new Vector3(1.25f+(i%2)*.55f,1.2f+(i%3)*.45f,1.3f),rock,true);
            r.transform.rotation=Quaternion.Euler(i*11f,i*27f,i*7f);
        }
    }

    static void BuildRoomDressing()
    {
        // Grotto: mineral ribs, shallow acid pools and the first DS-001 feeding pocket.
        var grotto=GameObject.Find("01_Sable_Grotto").transform;
        for(int i=0;i<7;i++) RockCluster(grotto,new Vector3(-31+i*1.5f,.1f,-6+(i%3)*5),i+7);
        for(int i=0;i<3;i++) Cube("Stagnant acid-dark pool",grotto,new Vector3(-27,.035f,-4+i*3.6f),new Vector3(2.8f,.08f,1.4f),water,false);
        AddTorch(grotto,new Vector3(-31,3.6f,-6),Vector3.right);

        // Drowned vestibule: the old baptism channel leads into the nave.
        var vestibule=GameObject.Find("02_Drowned_Vestibule").transform;
        Cube("Sunken water channel",vestibule,new Vector3(-7,.03f,0),new Vector3(2.2f,.1f,11f),water,false);
        // DungeonCorp has converted the cathedral entry into a branded extraction checkpoint.
        CorporateCheckpoint(vestibule);
        for(int x=-11;x<=-3;x+=8) for(int z=-4;z<=4;z+=8) AddColumn(vestibule,new Vector3(x,0,z),4.3f,wallStone);
        AddTorch(vestibule,new Vector3(-12,3.5f,-4),Vector3.right);

        // Tomb furnishings and a broken drone service cradle.
        var crypt=GameObject.Find("04_Maintenance_Crypt").transform;
        Sarcophagus(crypt,new Vector3(31,0,-8)); Sarcophagus(crypt,new Vector3(37,0,-8));
        Cube("Drone charging rail",crypt,new Vector3(34,.16f,-1),new Vector3(7,.32f,.7f),gold,true);
        Cube("Maintenance conduit | north run",crypt,new Vector3(34,4.25f,-10.3f),new Vector3(10,.42f,.38f),gold,false);
        Cube("Maintenance conduit | east drop",crypt,new Vector3(40.25f,3.2f,-5),new Vector3(.35f,2.1f,.35f),gold,false);
        for(int i=0;i<4;i++) Cube("Conduit clamp",crypt,new Vector3(30.2f+i*2.5f,4.25f,-10.05f),new Vector3(.18f,.7f,.6f),trim,false);
        AddTorch(crypt,new Vector3(39,3.5f,-8),Vector3.left);

        // Mirror vestry: tall black mirrors, iron frames and statue-like supports.
        var vestry=GameObject.Find("05_Black_Mirror_Vestry").transform;
        ReactiveMirror(vestry,new Vector3(34,0,18),0f);
        ReactiveMirror(vestry,new Vector3(29,0,13),90f);
        ReactiveStatue(vestry,new Vector3(39,0,10),180f);
        for(int i=0;i<3;i++)
        {
            Cube("Mirror votive stand",vestry,new Vector3(30+i*3.6f,.55f,17),new Vector3(.42f,1.1f,.42f),gold,true);
            Sphere("Cold mirror candle",vestry,new Vector3(30+i*3.6f,1.22f,17),new Vector3(.15f,.24f,.15f),torchGlow,false);
        }
        PointLight(vestry,new Vector3(34,3.4f,13),new Color(.34f,.08f,.78f),1.2f,8f);
        AddTorch(vestry,new Vector3(29,4.4f,18),Vector3.right);

        // Graveyard: earth plots, broken slabs, dead trees, low grass that parts as a character nears.
        var grave=GameObject.Find("06_Graveyard_Cloister").transform;
        for(int i=0;i<12;i++)
        {
            float x=4+(i%4)*5.1f; float z=22+(i/4)*3.5f;
            GraveMarker(grave,new Vector3(x,0,z),i);
        }
        for(int i=0;i<9;i++) ReactiveGrass(grave,new Vector3(5+(i%3)*7f,0,21+(i/3)*3.2f),i);
        DeadTree(grave,new Vector3(23,0,29));
        ReactiveStatue(grave,new Vector3(5,0,28),-35f);
        AddTorch(grave,new Vector3(25,3.1f,23),Vector3.left);

        // Ossuary niches and bone stacks.
        var oss=GameObject.Find("07_Ossuary").transform;
        for(int row=0;row<3;row++) for(int col=0;col<5;col++)
        {
            float x=-16+col*2.6f, z=22+row*3.4f;
            Cube("Bone niche shadow",oss,new Vector3(x,2.1f,z),new Vector3(1.75f,2.8f,.22f),black,false);
            for(int k=0;k<3;k++) Cylinder("Stacked femur",oss,new Vector3(x-.35f+k*.3f,1.3f+k*.42f,z-.25f),new Vector3(.13f,.85f,.13f),bone,false);
        }
        AddTorch(oss,new Vector3(-16,3.5f,29),Vector3.right);

        // Nave furniture sells scale; a reactive censer hangs below the rib vault and moves in the draft.
        var nave=GameObject.Find("03_Grand_Nave").transform;
        for(int row=0;row<3;row++)
        {
            float z=-5.2f+row*4.8f;
            Cube("Choir bench | carved oak",nave,new Vector3(14,.62f,z),new Vector3(5.6f,1.05f,1.25f),trim,true);
            Cube("Bench kneeler",nave,new Vector3(14,.28f,z-.92f),new Vector3(5.3f,.32f,.35f),wallStone,true);
            for(int x=-2;x<=2;x++) Cube("Bench end carving",nave,new Vector3(14+x*1.1f,1.17f,z+.05f),new Vector3(.16f,.45f,1.1f),bone,false);
        }
        ReactiveCenser(nave,new Vector3(14,7f,2.6f));
        PointLight(nave,new Vector3(14,5.2f,1.5f),new Color(.48f,.26f,.1f),1.25f,10f);
        // Broken wall reliefs and rain channels create vertical texture in the ossuary approach.
        for(int i=0;i<4;i++)
        {
            Cube("Ossuary wall pilaster",oss,new Vector3(-18.4f+i*4.1f,2.7f,32.2f),new Vector3(.42f,5.2f,.7f),trim,false);
            Cube("Ossuary runoff groove",oss,new Vector3(-18.1f+i*4.1f,2.8f,31.78f),new Vector3(.09f,4.7f,.04f),black,false);
        }

        // Reliquary: concentric stone dais, iron reliquaries and broken roof-ribs.
        var rel=GameObject.Find("08_Reliquary_Pit").transform;
        Cylinder("Reliquary dais outer",rel,new Vector3(14,.22f,-20),new Vector3(10,.44f,10),wallStone,true);
        Cylinder("Reliquary dais inner",rel,new Vector3(14,.52f,-20),new Vector3(7,.28f,7),trim,true);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            Cube("Reliquary iron casket",rel,new Vector3(14+Mathf.Cos(a)*6,1.1f,-20+Mathf.Sin(a)*4),new Vector3(2.3f,1.6f,1.5f),gold,true,Quaternion.Euler(0,-i*90,0));
        }

        // Sarcophagus gallery is intentionally narrower and lower than the church spaces.
        var gallery=GameObject.Find("09_Sarcophagus_Gallery").transform;
        for(int i=0;i<4;i++) Sarcophagus(gallery,new Vector3(-14+i*3.1f,0,-17));
        AddTorch(gallery,new Vector3(-15,3.2f,-20),Vector3.right);
        TutorialFlowMarkers(grotto,GameObject.Find("03_Grand_Nave").transform,grave);
        BuildStoryCharacterProxies(grotto,GameObject.Find("03_Grand_Nave").transform);
    }

    static void BuildStoryCharacterProxies(Transform spawn,Transform nave)
    {
        var worker=MakeMaterial("MAT_ScavengerWorkwear",new Color(.23f,.25f,.24f),.12f,.05f,null);
        var helmet=MakeMaterial("MAT_LeasedHardHat",new Color(.55f,.39f,.12f),.2f,.04f,null);
        var backpack=MakeMaterial("MAT_ScavengerCanvas",new Color(.16f,.19f,.12f),.12f,.02f,null);
        var steel=MakeMaterial("MAT_KOLIroncladSteel",new Color(.24f,.28f,.29f),.46f,.28f,null);
        var brandGreen=MakeEmissive("MAT_ShieldPlusNeon",new Color(.0f,.95f,.36f),.85f);
        var magePurple=MakeMaterial("MAT_LyraRobe",new Color(.36f,.08f,.58f),.2f,.08f,null);
        var clericIvory=MakeMaterial("MAT_MenderRobe",new Color(.63f,.59f,.45f),.12f,.02f,null);
        var wood=MakeMaterial("MAT_StaffWood",new Color(.18f,.105f,.055f),.1f,.02f,null);
        // A hunched contract worker anchors the scale of the entrance chamber.
        Vector3 p=new Vector3(-30,0,-5.5f);
        var scav=new GameObject("Scavenger #4471 | static scale proxy").transform; scav.SetParent(spawn,false);
        Sphere("Worker torso",scav,p+Vector3.up*1.03f,new Vector3(.56f,.82f,.43f),worker,false);
        Sphere("Worker head",scav,p+Vector3.up*1.67f+Vector3.right*.06f,new Vector3(.36f,.38f,.35f),newMaterial(Color32(0x9D,0x78,0x5F)),false);
        Cube("Worn yellow hardhat",scav,p+Vector3.up*1.94f,new Vector3(.72f,.18f,.62f),helmet,false);
        Cube("Canvas scavenger pack",scav,p+new Vector3(-.38f,1.14f,-.06f),new Vector3(.55f,.92f,.62f),backpack,false);
        Cube("Vacuum canister",scav,p+new Vector3(-.52f,.92f,-.17f),new Vector3(.22f,.58f,.25f),steel,false);
        for(int side=-1;side<=1;side+=2)
        {
            Cube("Worker sleeve",scav,p+new Vector3(side*.37f,1.1f,.02f),new Vector3(.2f,.66f,.24f),worker,false,Quaternion.Euler(0,0,side*18f));
            Cube("Work boot",scav,p+new Vector3(side*.19f,.22f,.13f),new Vector3(.25f,.42f,.38f),steel,false);
        }
        Cube("Pickaxe haft",scav,p+new Vector3(.55f,.95f,.15f),new Vector3(.11f,1.3f,.11f),wood,false,Quaternion.Euler(0,0,-32f));
        Cube("Pickaxe head",scav,p+new Vector3(.93f,1.39f,.15f),new Vector3(.82f,.14f,.18f),steel,false,Quaternion.Euler(0,0,-32f));
        Sphere("Helmet work lamp",scav,p+new Vector3(.25f,1.94f,.25f),new Vector3(.19f,.15f,.16f),torchGlow,false);
        // Contracted heroes stand in the nave's marked filming area; their poses read as a staged show.
        var knight=new GameObject("Sir Ironclad | SHIELD+ KOL stand-in").transform; knight.SetParent(nave,false);
        Vector3 k=new Vector3(8,0,-2);
        Sphere("Ironclad plated torso",knight,k+Vector3.up*1.08f,new Vector3(.72f,1.12f,.55f),steel,false);
        Sphere("Ironclad closed helm",knight,k+Vector3.up*1.88f,new Vector3(.53f,.58f,.5f),steel,false);
        Cube("Ironclad visor slit",knight,k+new Vector3(0,1.9f,.48f),new Vector3(.34f,.07f,.04f),brandGreen,false);
        Cube("Shield+ branded shield",knight,k+new Vector3(-.68f,1.08f,.32f),new Vector3(.82f,1.12f,.18f),steel,false,Quaternion.Euler(0,0,9));
        Cube("Shield+ neon stripe",knight,k+new Vector3(-.68f,1.08f,.43f),new Vector3(.09f,.82f,.035f),brandGreen,false);
        Cube("Ironclad sword",knight,k+new Vector3(.67f,1.13f,.17f),new Vector3(.13f,1.55f,.1f),steel,false,Quaternion.Euler(0,0,-18));
        var lyra=new GameObject("Lyra Sparkblast | BOOM! KOL stand-in").transform; lyra.SetParent(nave,false);
        Vector3 m=new Vector3(12,0,-2);
        Sphere("Lyra robe",lyra,m+Vector3.up*.98f,new Vector3(.72f,1.25f,.55f),magePurple,false);
        Sphere("Lyra head",lyra,m+Vector3.up*1.82f,new Vector3(.42f,.43f,.38f),newMaterial(Color32(0xC9,0x9A,0x78)),false);
        Sphere("Lyra hair",lyra,m+new Vector3(0,2.06f,-.12f),new Vector3(.49f,.36f,.42f),newMaterial(Color32(0x31,0x1E,0x24)),false);
        Cube("Lyra wand",lyra,m+new Vector3(.58f,1.5f,.08f),new Vector3(.08f,1.75f,.08f),wood,false,Quaternion.Euler(0,0,-22));
        Sphere("Lyra wand spark",lyra,m+new Vector3(.91f,2.35f,.08f),new Vector3(.28f,.28f,.28f),MakeEmissive("MAT_LyraSpark",new Color(1f,.1f,.65f),1.8f),false);
        // Father Mender's relief is placed at the altar as a branded devotional fixture.
        var mender=new GameObject("Father Mender | memorial stand-in").transform; mender.SetParent(nave,false);
        Vector3 f=new Vector3(14,0,6.3f);
        Sphere("Mender ivory vestment",mender,f+Vector3.up*.92f,new Vector3(.78f,1.3f,.62f),clericIvory,false);
        Sphere("Mender head",mender,f+Vector3.up*1.8f,new Vector3(.44f,.44f,.4f),newMaterial(Color32(0xD9,0xB2,0x90)),false);
        Sphere("Mender glasses",mender,f+new Vector3(0,1.84f,.34f),new Vector3(.49f,.18f,.12f),steel,false);
        Cube("HealMax branded cross",mender,f+new Vector3(.65f,2.15f,.05f),new Vector3(.12f,1.4f,.12f),gold,false);
        Cube("Crossbar",mender,f+new Vector3(.65f,2.43f,.05f),new Vector3(.78f,.12f,.12f),gold,false);
    }

    static Color Color32(byte r,byte g,byte b) { return new Color32(r,g,b,255); }
    static Material newMaterial(Color color) { return MakeMaterial("MAT_CharacterAccent_"+ColorUtility.ToHtmlStringRGB(color),color,.2f,.02f,null); }

    static void TutorialFlowMarkers(Transform spawnRoom,Transform nave,Transform exitRoom)
    {
        var neon=MakeEmissive("MAT_ExitNeon",new Color(.0f,1f,.44f),1.7f);
        var ore=MakeEmissive("MAT_CoalOre",new Color(.72f,.42f,.12f),.55f);
        var crystal=MakeEmissive("MAT_RareCrystal",new Color(.48f,.08f,.9f),1.05f);
        // Start point and the nearby coal seam mirror the tutorial's work-first loop.
        Cylinder("Scavenger #4471 shift-in marker",spawnRoom,new Vector3(-30,.03f,-5.5f),new Vector3(2.3f,.06f,2.3f),gold,false);
        var workerLabel=new GameObject("Worker 4471 identification"); workerLabel.transform.SetParent(spawnRoom,false); workerLabel.transform.position=new Vector3(-30,.09f,-5.5f); workerLabel.transform.rotation=Quaternion.Euler(-90,0,0);
        var workerText=workerLabel.AddComponent<TextMesh>(); workerText.text="#4471  //  SHIFT IN"; workerText.fontSize=40; workerText.characterSize=.075f; workerText.anchor=TextAnchor.MiddleCenter; workerText.alignment=TextAlignment.Center; workerText.color=new Color(1f,.72f,.22f);
        for(int i=0;i<6;i++)
        {
            var vein=Cube("Coal seam | ore vein",spawnRoom,new Vector3(-32+i*1.15f,.08f,6.5f),new Vector3(.8f,.12f,.65f),rock,false,Quaternion.Euler(0,i*19,0));
        }
        Sphere("Gold ore node",spawnRoom,new Vector3(-29,.7f,5),new Vector3(.82f,.78f,.82f),ore,true);
        Sphere("Rare crystal node",spawnRoom,new Vector3(-22,.85f,-4),new Vector3(.72f,1.05f,.72f),crystal,true);
        // Contracted KOL staging mark in the nave, with a crude live-stream light.
        Cylinder("Contracted KOL call mark base",nave,new Vector3(10,.035f,-2),new Vector3(3,.06f,3),black,false);
        Cube("KOL mark | north bar",nave,new Vector3(10,.08f,-3.36f),new Vector3(2.6f,.05f,.09f),neon,false);
        Cube("KOL mark | south bar",nave,new Vector3(10,.08f,-.64f),new Vector3(2.6f,.05f,.09f),neon,false);
        Cube("KOL mark | west bar",nave,new Vector3(8.64f,.08f,-2),new Vector3(.09f,.05f,2.6f),neon,false);
        Cube("KOL mark | east bar",nave,new Vector3(11.36f,.08f,-2),new Vector3(.09f,.05f,2.6f),neon,false);
        Cube("KOL broadcast monitor",nave,new Vector3(10,3.3f,-9.7f),new Vector3(2.8f,1.8f,.16f),black,false);
        Cube("KOL live indicator",nave,new Vector3(10.95f,3.6f,-9.58f),new Vector3(.22f,.22f,.04f),MakeEmissive("MAT_LiveIndicator",new Color(1f,.05f,.08f),1.5f),false);
        var live=new GameObject("KOL contract board text"); live.transform.SetParent(nave,false); live.transform.position=new Vector3(10,3.3f,-9.55f); live.transform.rotation=Quaternion.Euler(0,180,0);
        var liveText=live.AddComponent<TextMesh>(); liveText.text="LIVE  //  CONTRACTED HERO\nDAMAGE IS CONTENT"; liveText.fontSize=32; liveText.characterSize=.07f; liveText.anchor=TextAnchor.MiddleCenter; liveText.alignment=TextAlignment.Center; liveText.color=Color.white;
        // Extraction gate at the far graveyard edge; the green company light makes the return route legible.
        Vector3 gate=new Vector3(25.2f,0,30.5f);
        Cube("Extraction gate left post",exitRoom,gate+new Vector3(-1.6f,2,0),new Vector3(.3f,4,.4f),neon,false);
        Cube("Extraction gate right post",exitRoom,gate+new Vector3(1.6f,2,0),new Vector3(.3f,4,.4f),neon,false);
        Cube("Extraction gate lintel",exitRoom,gate+new Vector3(0,4,0),new Vector3(3.5f,.3f,.4f),neon,false);
        Cube("Extraction platform",exitRoom,gate+new Vector3(0,.12f,0),new Vector3(3.4f,.24f,2.6f),black,false);
        var extract=new GameObject("Extraction / KPI return signage"); extract.transform.SetParent(exitRoom,false); extract.transform.position=gate+new Vector3(0,4.8f,-.1f); extract.transform.rotation=Quaternion.Euler(0,180,0);
        var exitText=extract.AddComponent<TextMesh>(); exitText.text="RUIT LUI  //  KPI RETURN"; exitText.fontSize=34; exitText.characterSize=.08f; exitText.anchor=TextAnchor.MiddleCenter; exitText.alignment=TextAlignment.Center; exitText.color=new Color(.15f,1f,.48f);
        PointLight(exitRoom,gate+Vector3.up*2.2f,new Color(.04f,.8f,.3f),1.1f,7f);
    }

    static void ReactiveCenser(Transform p,Vector3 pos)
    {
        var root=NewPropRoot("Draft_Swaying_Censer",p,pos,ProximityReactiveProp.MotionStyle.HangingSway,3.5f);
        for(int i=0;i<4;i++) Cylinder("Censer suspension chain",root,pos+Vector3.down*(.45f+i*.34f),new Vector3(.045f,.38f,.045f),gold,false);
        Sphere("Censer crown",root,pos+Vector3.down*.48f,new Vector3(.38f,.26f,.38f),gold,false);
        Cylinder("Incense bowl",root,pos+Vector3.down*1.65f,new Vector3(.75f,.62f,.75f),trim,false);
        Sphere("Censer coal glow",root,pos+Vector3.down*1.98f,new Vector3(.2f,.12f,.2f),torchGlow,false);
        for(int i=0;i<3;i++)
        {
            float a=i*Mathf.PI*2f/3f;
            Cylinder("Censer chain drop",root,pos+new Vector3(Mathf.Cos(a)*.48f,-1.35f,Mathf.Sin(a)*.48f),new Vector3(.035f,.54f,.035f),gold,false);
        }
    }

    static void PointLight(Transform p,Vector3 pos,Color color,float intensity,float range)
    {
        var go=new GameObject("Environmental bounce | " + color.ToString()); go.transform.SetParent(p,false); go.transform.position=pos;
        var light=go.AddComponent<Light>(); light.type=LightType.Point; light.color=color; light.intensity=intensity; light.range=range; light.shadows=LightShadows.None;
    }

    static void CorporateCheckpoint(Transform p)
    {
        var neonGreen=MakeEmissive("MAT_DungeonCorpNeon",new Color(.0f,1f,.34f),1.45f);
        var neonPurple=MakeEmissive("MAT_StreamPurple",new Color(.48f,.08f,.9f),.8f);
        Cube("DungeonCorp contract kiosk",p,new Vector3(-2.7f,1.15f,-5.25f),new Vector3(1.1f,2.3f,.65f),black,true);
        Cube("Kiosk live KPI strip",p,new Vector3(-2.7f,1.72f,-4.9f),new Vector3(.78f,.22f,.04f),neonGreen,false);
        Cube("Kiosk purple stream indicator",p,new Vector3(-2.7f,1.36f,-4.9f),new Vector3(.3f,.12f,.04f),neonPurple,false);
        var board=Cube("Aetheria DSEC checkpoint sign",p,new Vector3(-2.7f,3.35f,6.25f),new Vector3(5.2f,1.15f,.2f),black,false);
        Cube("Neon checkpoint border",p,new Vector3(-2.7f,3.35f,6.12f),new Vector3(5.35f,.08f,.08f),neonGreen,false);
        Cube("Checkpoint lower border",p,new Vector3(-2.7f,2.78f,6.12f),new Vector3(5.35f,.07f,.08f),gold,false);
        var title=new GameObject("Company wayfinding | lore text"); title.transform.SetParent(p,false); title.transform.position=new Vector3(-2.7f,3.48f,6.02f); title.transform.rotation=Quaternion.Euler(0,180,0);
        var tm=title.AddComponent<TextMesh>(); tm.text="DUNGEONCORP  //  AETHERIA D.S.E.C.\nAUTHORIZED SCAVENGER ONLY  |  #4471"; tm.fontSize=42; tm.characterSize=.075f; tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=new Color(.3f,1f,.62f);
        // Branded hazardous-waste barrel doubles as the lore-mandated hide spot.
        Cylinder("HAZMAT hide drum",p,new Vector3(-11,.72f,4.8f),new Vector3(1.2f,1.45f,1.2f),gold,true);
        Cube("Hazmat warning stripe",p,new Vector3(-11,1.08f,5.4f),new Vector3(.72f,.16f,.05f),neonGreen,false);
        var drumText=new GameObject("HAZMAT drum stencil"); drumText.transform.SetParent(p,false); drumText.transform.position=new Vector3(-11,.8f,5.43f); drumText.transform.rotation=Quaternion.Euler(0,180,0);
        var label=drumText.AddComponent<TextMesh>(); label.text="HAZMAT"; label.fontSize=36; label.characterSize=.075f; label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center; label.color=Color.white;
        // Corporate shipping crate and discarded worker track marks tell a story of repeated shifts.
        Cube("DungeonCorp delivery crate",p,new Vector3(-11,.52f,-5.1f),new Vector3(1.7f,1.05f,1.5f),trim,true);
        for(int i=0;i<5;i++)
        {
            var step=Cube("Old scavenger boot print",p,new Vector3(-8.8f+i*.72f,.015f,-5.5f+i*.34f),new Vector3(.23f,.025f,.42f),black,false,Quaternion.Euler(0,i%2==0?12:-12,0));
        }
    }

    static void Sarcophagus(Transform p,Vector3 pos)
    {
        Cube("Stone sarcophagus plinth",p,pos+new Vector3(0,.45f,0),new Vector3(2.7f,.8f,1.35f),trim,true);
        Cube("Stone sarcophagus lid",p,pos+new Vector3(0,1.05f,0),new Vector3(2.85f,.44f,1.48f),wallStone,true);
        Cube("Sarcophagus face relief",p,pos+new Vector3(0,1.29f,.76f),new Vector3(.48f,.12f,.05f),bone,false);
    }

    static void GraveMarker(Transform p,Vector3 pos,int variant)
    {
        var slab=Cube("Weathered grave slab",p,pos+new Vector3(0,.72f,0),new Vector3(.68f,1.45f,.22f),variant%3==0?bone:wallStone,true,Quaternion.Euler(0,(variant*19)%35-17,variant%2==0?5f:-4f));
        Cube("Grave foot stone",p,pos+new Vector3(0,.18f,.48f),new Vector3(1.4f,.28f,1.05f),rock,true);
        Cube("Moss streak",p,pos+new Vector3(.18f,.82f,.125f),new Vector3(.18f,.65f,.03f),moss,false);
    }

    static void DeadTree(Transform p,Vector3 pos)
    {
        Cylinder("Dead tree trunk",p,pos+Vector3.up*2.2f,new Vector3(.75f,4.4f,.8f),rock,true);
        for(int i=0;i<5;i++)
        {
            float angle=i*72f;
            var branch=Cube("Dead branch",p,pos+Vector3.up*(3.2f+(i%2)*.6f)+Quaternion.Euler(0,angle,0)*new Vector3(0,0,1.5f),new Vector3(.34f,.38f,3.2f),rock,false,Quaternion.Euler(0,angle,25f+(i%2)*18f));
        }
    }

    static Transform NewPropRoot(string name,Transform parent,Vector3 pos,ProximityReactiveProp.MotionStyle style,float radius)
    {
        var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.position=pos;
        var body=go.AddComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false;
        var reactive=go.AddComponent<ProximityReactiveProp>(); reactive.style=style; reactive.triggerRadius=radius;
        reactive.responseSpeed=3.2f; return go.transform;
    }

    static void ReactiveGrass(Transform p,Vector3 pos,int seed)
    {
        var g=NewPropRoot("Approach_Rustling_Grasses",p,pos,ProximityReactiveProp.MotionStyle.GrassRustle,2.1f);
        for(int i=0;i<5;i++)
        {
            var blade=Cube("Black grass blade",g,new Vector3(pos.x+(i-2)*.18f,.45f,pos.z+Mathf.Sin(seed+i)*.16f),new Vector3(.1f,.9f,.11f),moss,false,Quaternion.Euler((i-seed%3)*7f,i*21f,(i-2)*8f));
        }
    }

    static void ReactiveStatue(Transform p,Vector3 pos,float yaw)
    {
        var g=NewPropRoot("NearField_Stone_Warden",p,pos,ProximityReactiveProp.MotionStyle.StatueTurn,3.2f);
        Cylinder("Statue plinth",g,pos+Vector3.up*.35f,new Vector3(1.5f,.7f,1.5f),trim,true);
        Cylinder("Statue body",g,pos+Vector3.up*1.55f,new Vector3(.8f,2.1f,.72f),bone,false);
        var head=Sphere("Statue turning head",g,pos+Vector3.up*2.85f,new Vector3(.9f,.9f,.82f),wallStone,false);
        head.transform.rotation=Quaternion.Euler(0,yaw,0);
        Cube("Stone hood",g,pos+Vector3.up*3.22f,new Vector3(1.05f,.3f,.98f),trim,false);
        var comp=g.GetComponent<ProximityReactiveProp>(); comp.movingPart=head.transform;
    }

    static void ReactiveMirror(Transform p,Vector3 pos,float yaw)
    {
        var g=NewPropRoot("NearField_Black_Mirror",p,pos,ProximityReactiveProp.MotionStyle.MirrorWake,2.8f);
        var panel=Cube("Black mirror glass",g,pos+Vector3.up*2.2f,new Vector3(2.35f,3.8f,.12f),mirror,false,Quaternion.Euler(0,yaw,0));
        Cube("Mirror iron frame top",g,pos+Vector3.up*4.2f,new Vector3(2.75f,.26f,.32f),gold,false,Quaternion.Euler(0,yaw,0));
        Cube("Mirror iron frame base",g,pos+Vector3.up*.22f,new Vector3(2.75f,.38f,.38f),trim,false,Quaternion.Euler(0,yaw,0));
        Cube("Mirror frame left",g,pos+new Vector3(-1.28f,2.2f,0),new Vector3(.26f,3.85f,.32f),trim,false,Quaternion.Euler(0,yaw,0));
        Cube("Mirror frame right",g,pos+new Vector3(1.28f,2.2f,0),new Vector3(.26f,3.85f,.32f),trim,false,Quaternion.Euler(0,yaw,0));
        var reactive=g.GetComponent<ProximityReactiveProp>(); reactive.movingPart=panel.transform; reactive.reactiveSurface=panel.GetComponent<Renderer>();
    }

    static void BuildEncounters()
    {
        // Each model is a visible encounter proxy in the biome that explains its presence.
        var grotto=GameObject.Find("01_Sable_Grotto").transform;
        Slime(grotto,new Vector3(-27,.6f,3)); Slime(grotto,new Vector3(-30,.5f,-4));
        Shadow(grotto,new Vector3(-22,0,-5));
        var crypt=GameObject.Find("04_Maintenance_Crypt").transform;
        Drone(crypt,new Vector3(34,2,-3));
        var vestry=GameObject.Find("05_Black_Mirror_Vestry").transform;
        Shadow(vestry,new Vector3(37,0,15));
        var grave=GameObject.Find("06_Graveyard_Cloister").transform;
        Goblin(grave,new Vector3(19,0,24)); Goblin(grave,new Vector3(7,0,25));
        var oss=GameObject.Find("07_Ossuary").transform;
        Goblin(oss,new Vector3(-8,0,27));
        var rel=GameObject.Find("08_Reliquary_Pit").transform;
        Golem(rel,new Vector3(14,0,-20));
    }

    static void Slime(Transform p,Vector3 pos)
    {
        var body=Sphere("DS-001 Slime proxy",p,pos+Vector3.up*.48f,new Vector3(1.1f,.72f,1f),enemyGreen,true);
        Sphere("Slime bright core",p,pos+new Vector3(.12f,.68f,.03f),new Vector3(.38f,.22f,.38f),torchGlow,false);
    }
    static void Shadow(Transform p,Vector3 pos)
    {
        var body=Sphere("DS-088 Shadow Lurker proxy",p,pos+Vector3.up*1f,new Vector3(.72f,2f,.6f),black,true);
        Sphere("Lurker eye left",p,pos+new Vector3(-.19f,1.35f,.46f),new Vector3(.1f,.07f,.04f),mirror,false);
        Sphere("Lurker eye right",p,pos+new Vector3(.19f,1.35f,.46f),new Vector3(.1f,.07f,.04f),mirror,false);
    }
    static void Goblin(Transform p,Vector3 pos)
    {
        Sphere("DS-047 Goblin Thief body proxy",p,pos+Vector3.up*.66f,new Vector3(.62f,1.05f,.48f),moss,true);
        Sphere("Goblin head",p,pos+Vector3.up*1.42f,new Vector3(.55f,.56f,.5f),bone,false);
        Cube("Goblin stolen satchel",p,pos+new Vector3(.36f,.52f,-.25f),new Vector3(.42f,.58f,.3f),trim,false);
    }
    static void Drone(Transform p,Vector3 pos)
    {
        Cube("DS-300 Drone Guard chassis",p,pos,new Vector3(1.15f,.68f,.92f),wallStone,true);
        Sphere("Drone red sensor",p,pos+new Vector3(0,-.03f,.5f),new Vector3(.28f,.28f,.12f),enemyRed,false);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f; Vector3 arm=new Vector3(Mathf.Cos(a)*.92f,.1f,Mathf.Sin(a)*.92f);
            Cube("Drone rotor arm",p,pos+arm,new Vector3(.95f,.08f,.12f),gold,false,Quaternion.Euler(0,-a*Mathf.Rad2Deg,0));
            Cylinder("Drone rotor",p,pos+arm+Vector3.up*.1f,new Vector3(.55f,.12f,.55f),trim,false);
        }
    }
    static void Golem(Transform p,Vector3 pos)
    {
        var body=Cube("DS-200 Stone Golem torso proxy",p,pos+Vector3.up*1.5f,new Vector3(2.35f,2.8f,1.55f),rock,true,Quaternion.Euler(0,0,-4f));
        Sphere("Golem head",p,pos+Vector3.up*3.35f,new Vector3(1.35f,1.15f,1.2f),wallStone,false);
        for(int side=-1;side<=1;side+=2)
        {
            Cube("Golem shoulder",p,pos+new Vector3(side*1.55f,2.25f,0),new Vector3(1.05f,1.2f,1.2f),trim,true);
            Cube("Golem ore fissure",p,pos+new Vector3(side*.35f,1.6f,.82f),new Vector3(.13f,1.2f,.08f),gold,false,Quaternion.Euler(0,0,side*11f));
        }
        Sphere("Golem amber core",p,pos+new Vector3(0,2.4f,.84f),new Vector3(.32f,.32f,.12f),torchGlow,false);
    }

    static void BuildCamera()
    {
        var go=new GameObject("DarkCathedral_OverviewCamera"); go.transform.SetParent(root,false);
        Vector3 target=new Vector3(4f,0f,4f);
        go.transform.position=new Vector3(4f,100f,33f);
        go.transform.rotation=Quaternion.LookRotation(target-go.transform.position,Vector3.up);
        var camera=go.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=35f;
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=DarkCathedralPalette.Shadow;
        camera.nearClipPlane=.2f; camera.farClipPlane=180f; camera.allowHDR=false; camera.allowMSAA=true; camera.tag="MainCamera";
        go.AddComponent<AudioListener>(); go.AddComponent<DarkCathedralCameraTour>();
    }
}
