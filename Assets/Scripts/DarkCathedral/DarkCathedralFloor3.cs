using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using DungeonCleaner.Systems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonCleaner.DarkCathedral
{
    /// <summary>Playable third-floor controller for the authored 3D Dark Cathedral level.</summary>
    public sealed class DarkCathedralFloor3 : MonoBehaviour
    {
        static readonly Vector3 CameraLocalOffset = new Vector3(0,15f,-11f);
        [Header("User sprite sheets")]
        public Texture2D scavengerSheet;
        public Texture2D enemySheet;
        public Texture2D bossSheet;

        readonly Vector3[] roomCenters =
        {
            new Vector3(-26,0,0), new Vector3(-7,0,0), new Vector3(14,0,0),
            new Vector3(34,0,-5), new Vector3(34,0,13), new Vector3(14,0,26),
            new Vector3(-10,0,26), new Vector3(14,0,-20), new Vector3(-10,0,-17)
        };
        readonly bool[] roomStarted = new bool[9];
        readonly bool[] roomCleared = new bool[9];
        readonly List<EnemyActor> enemies = new List<EnemyActor>();
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        GameObject player;
        CharacterController motor;
        Transform visual;
        Transform minerHead;
        Transform minerRig;
        Transform leftLeg, rightLeg, leftArm, rightArm;
        GameObject pickaxeModel, arcWandModel;
        SpriteRenderer playerRenderer;
        Sprite playerIdle, playerWalk, playerAttack, playerHidden;
        Camera view;
        Material keyedMaterial;
        Canvas canvas;
        Text status, healthText, promptText;
        bool upHeld, downHeld, leftHeld, rightHeld, attackHeld;
        int weaponSlot;
        float hp = 100f;
        float nextAttack, nextSkill;
        bool skillActive;
        float skillUntil;
        int coins;
        bool won;
        int cutawayRoom = -1;
        float attackUntil, interactUntil;
        float messageUntil;
        string interactionMessage="WASD / arrows: move  •  J: attack  •  E: skill  •  Q: switch weapon  •  F: interact";
        Material minerCloth, minerTrim, minerSkin, minerMetal, minerLeather, minerLamp;

        enum Monster { Slime, Goblin, Drone, Shade, Golem }
        sealed class EnemyActor
        {
            public GameObject root;
            public Transform visual;
            public SpriteRenderer renderer;
            public int room;
            public Monster kind;
            public float hp, maxHp, speed, nextHit, nextShot, animTimer;
            public bool dead, attacking;
            public Sprite idle, action;
        }

        void Start()
        {
            if (RunSession.CurrentFloor < 3) RunSession.SelectFloor(3);
            BuildSprites();
            BuildPlayer();
            SetupCamera();
            HideStaticCharacterAndMonsterProxies();
            BuildHud();
            StartCoroutine(ScanRooms());
        }

        void BuildSprites()
        {
            keyedMaterial = new Material(Shader.Find("DungeonCleaner/SheetBackgroundKey") ?? Shader.Find("Sprites/Default"));
            playerIdle = Crop(scavengerSheet, "player_idle", 55, 170, 315, 365);
            playerWalk = Crop(scavengerSheet, "player_walk", 380, 175, 330, 375);
            playerAttack = Crop(scavengerSheet, "player_mining", 710, 165, 340, 390);
            playerHidden = Crop(scavengerSheet, "player_hidden", 1070, 240, 285, 300);

            Crop(enemySheet, "slime_idle", 55, 75, 330, 275);
            Crop(enemySheet, "slime_death", 505, 75, 345, 275);
            Crop(enemySheet, "goblin_patrol", 80, 445, 340, 335);
            Crop(enemySheet, "goblin_steal", 530, 445, 340, 335);
            Crop(enemySheet, "drone_patrol", 55, 840, 360, 300);
            Crop(enemySheet, "drone_alert", 500, 840, 355, 300);
            Crop(bossSheet, "golem_idle", 260, 35, 380, 340);
            Crop(bossSheet, "golem_attack", 745, 30, 575, 350);
            Crop(bossSheet, "shade_stealth", 275, 415, 375, 340);
            Crop(bossSheet, "shade_revealed", 730, 405, 585, 345);

            playerIdle = sprites["player_idle"]; playerWalk = sprites["player_walk"];
            playerAttack = sprites["player_mining"]; playerHidden = sprites["player_hidden"];
        }

        Sprite Crop(Texture2D sheet, string id, int x, int top, int width, int height)
        {
            if (sheet == null) return null;
            Rect rect = new Rect(x, sheet.height - top - height, width, height);
            var sprite = Sprite.Create(sheet, rect, new Vector2(.5f, .055f), 180f, 0, SpriteMeshType.FullRect);
            sprite.name = "F3_" + id;
            sprites[id] = sprite;
            return sprite;
        }

        void BuildPlayer()
        {
            player = new GameObject("Scavenger_4471_Floor3");
            // Spawn in the clear southwest pocket of room 1; the room center is cluttered by
            // basalt props and collides with the miner's capsule on frame one.
            player.transform.position = roomCenters[0] + new Vector3(-4.5f, 0, -3.5f);
            motor = player.AddComponent<CharacterController>();
            motor.height = 2.25f; motor.radius = .36f; motor.center = new Vector3(0,1.12f,0);
            motor.stepOffset = .25f; motor.slopeLimit = 45f;

            visual = new GameObject("Scavenger3D_Model").transform;
            visual.SetParent(player.transform, false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;

            minerCloth = MinerMaterial("Miner_Charcoal_Fabric", new Color(.23f,.27f,.28f));
            minerTrim = MinerMaterial("Miner_Safety_Yellow", new Color(.92f,.58f,.12f));
            minerSkin = MinerMaterial("Miner_Skin", new Color(.64f,.43f,.30f));
            minerMetal = MinerMaterial("Miner_Worn_Metal", new Color(.34f,.38f,.38f));
            minerLeather = MinerMaterial("Miner_Olive_Backpack", new Color(.20f,.25f,.16f));
            minerLamp = MinerMaterial("Miner_Headlamp_Glow", new Color(1f,.76f,.25f), true);

            minerRig = new GameObject("Miner_Animated_Rig").transform;
            minerRig.SetParent(visual,false);
            CreateMinerPart("Coveralls_Torso",PrimitiveType.Capsule,minerRig,new Vector3(0,1.18f,0),new Vector3(.57f,.62f,.38f),minerCloth);
            CreateMinerPart("Chest_Panel",PrimitiveType.Cube,minerRig,new Vector3(0,1.38f,.315f),new Vector3(.34f,.32f,.055f),minerMetal);
            CreateMinerPart("Chest_Buckle",PrimitiveType.Cube,minerRig,new Vector3(0,1.15f,.35f),new Vector3(.12f,.11f,.045f),minerTrim);

            CreateMinerPart("Backpack",PrimitiveType.Cube,minerRig,new Vector3(0,1.36f,-.38f),new Vector3(.64f,.78f,.37f),minerLeather);
            CreateMinerPart("Pack_Top_Roll",PrimitiveType.Capsule,minerRig,new Vector3(0,1.83f,-.4f),new Vector3(.62f,.18f,.25f),minerLeather);
            CreateMinerPart("Pack_Buckle",PrimitiveType.Cube,minerRig,new Vector3(0,1.39f,-.58f),new Vector3(.12f,.16f,.04f),minerTrim);
            CreateMinerPart("Left_Pack_Strap",PrimitiveType.Cube,minerRig,new Vector3(-.34f,1.36f,.04f),new Vector3(.09f,.73f,.08f),minerTrim);
            CreateMinerPart("Right_Pack_Strap",PrimitiveType.Cube,minerRig,new Vector3(.34f,1.36f,.04f),new Vector3(.09f,.73f,.08f),minerTrim);

            minerHead = new GameObject("Head_And_Helmet").transform;
            minerHead.SetParent(minerRig,false);
            CreateMinerPart("Face",PrimitiveType.Sphere,minerHead,new Vector3(0,2.04f,.02f),new Vector3(.39f,.43f,.36f),minerSkin);
            CreateMinerPart("Helmet_Crown",PrimitiveType.Sphere,minerHead,new Vector3(0,2.27f,-.01f),new Vector3(.48f,.27f,.44f),minerTrim);
            CreateMinerPart("Helmet_Brim",PrimitiveType.Cylinder,minerHead,new Vector3(0,2.20f,.035f),new Vector3(.52f,.055f,.49f),minerMetal);
            CreateMinerPart("Headlamp_Housing",PrimitiveType.Cylinder,minerHead,new Vector3(0,2.29f,.39f),new Vector3(.16f,.075f,.16f),minerMetal,Quaternion.Euler(90,0,0));
            CreateMinerPart("Headlamp_Lens",PrimitiveType.Sphere,minerHead,new Vector3(0,2.29f,.46f),new Vector3(.12f,.12f,.08f),minerLamp);
            var lamp=new GameObject("Headlamp_Light",typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(minerHead,false); lamp.transform.localPosition=new Vector3(0,2.29f,.48f);
            lamp.type=LightType.Point; lamp.color=new Color(1f,.72f,.32f); lamp.intensity=1.4f; lamp.range=5.5f;

            leftLeg=CreateMinerLimb("Left_Leg",new Vector3(-.20f,.82f,0),minerRig,minerCloth,minerMetal);
            rightLeg=CreateMinerLimb("Right_Leg",new Vector3(.20f,.82f,0),minerRig,minerCloth,minerMetal);
            leftArm=CreateMinerArm("Left_Arm",new Vector3(-.40f,1.63f,0),minerRig,minerCloth,minerSkin);
            rightArm=CreateMinerArm("Right_Arm",new Vector3(.40f,1.63f,0),minerRig,minerCloth,minerSkin);

            pickaxeModel=new GameObject("Equipped_Iron_Pick");
            pickaxeModel.transform.SetParent(rightArm,false);
            pickaxeModel.transform.localPosition=new Vector3(0,-.62f,.13f);
            CreateMinerPart("Pick_Handle",PrimitiveType.Cylinder,pickaxeModel.transform,new Vector3(0,-.16f,.02f),new Vector3(.055f,.42f,.055f),minerLeather,Quaternion.Euler(0,0,-14));
            CreateMinerPart("Pick_Head",PrimitiveType.Cylinder,pickaxeModel.transform,new Vector3(0,.20f,.02f),new Vector3(.055f,.30f,.055f),minerMetal,Quaternion.Euler(0,0,90));
            CreateMinerPart("Pick_Point",PrimitiveType.Cube,pickaxeModel.transform,new Vector3(.30f,.20f,.02f),new Vector3(.18f,.06f,.07f),minerMetal,Quaternion.Euler(0,0,-18));

            arcWandModel=new GameObject("Equipped_Arc_Wand");
            arcWandModel.transform.SetParent(rightArm,false);
            arcWandModel.transform.localPosition=new Vector3(0,-.62f,.13f);
            CreateMinerPart("Wand_Shaft",PrimitiveType.Cylinder,arcWandModel.transform,new Vector3(0,-.12f,.02f),new Vector3(.045f,.40f,.045f),minerMetal,Quaternion.Euler(0,0,-8));
            CreateMinerPart("Wand_Core",PrimitiveType.Sphere,arcWandModel.transform,new Vector3(0,.28f,.02f),new Vector3(.17f,.17f,.17f),minerLamp);
            arcWandModel.SetActive(false);
            UnifiedMinerMeshBuilder.Build(minerRig);
        }

        Material MinerMaterial(string name,Color color,bool emission=false)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Standard");
            if(shader==null) shader=Shader.Find("Sprites/Default");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
            if(emission && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color*1.8f);
            }
            return material;
        }

        GameObject CreateMinerPart(string name,PrimitiveType shape,Transform parent,Vector3 position,Vector3 scale,Material material,Quaternion? rotation=null)
        {
            var part=GameObject.CreatePrimitive(shape);
            part.name=name; part.transform.SetParent(parent,false);
            part.transform.localPosition=position; part.transform.localScale=scale;
            if(rotation.HasValue) part.transform.localRotation=rotation.Value;
            var collider=part.GetComponent<Collider>(); if(collider!=null) Destroy(collider);
            var renderer=part.GetComponent<Renderer>(); renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows=true;
            return part;
        }

        Transform CreateMinerLimb(string name,Vector3 position,Transform parent,Material fabric,Material metal)
        {
            var pivot=new GameObject(name).transform; pivot.SetParent(parent,false); pivot.localPosition=position;
            CreateMinerPart("Trouser_Leg",PrimitiveType.Capsule,pivot,new Vector3(0,-.28f,0),new Vector3(.24f,.34f,.25f),fabric);
            CreateMinerPart("Boot",PrimitiveType.Cube,pivot,new Vector3(0,-.61f,.08f),new Vector3(.32f,.16f,.43f),metal);
            return pivot;
        }

        Transform CreateMinerArm(string name,Vector3 position,Transform parent,Material fabric,Material skin)
        {
            var pivot=new GameObject(name).transform; pivot.SetParent(parent,false); pivot.localPosition=position;
            CreateMinerPart("Sleeve",PrimitiveType.Capsule,pivot,new Vector3(0,-.24f,.02f),new Vector3(.23f,.34f,.23f),fabric);
            CreateMinerPart("Glove",PrimitiveType.Sphere,pivot,new Vector3(0,-.53f,.10f),new Vector3(.17f,.18f,.18f),skin);
            return pivot;
        }

        void AnimateMiner(Vector3 move)
        {
            if(minerRig==null)return;
            bool walking=move.sqrMagnitude>.01f;
            float gait=walking?Mathf.Sin(Time.time*10f):0f;
            float attack=Mathf.Clamp01((attackUntil-Time.time)/.42f);
            bool mining=Time.time<interactUntil;
            minerRig.localPosition=new Vector3(0,walking?Mathf.Abs(gait)*.035f:Mathf.Sin(Time.time*2f)*.018f,0);
            leftLeg.localRotation=Quaternion.Euler(gait*25f,0,0);
            rightLeg.localRotation=Quaternion.Euler(-gait*25f,0,0);
            leftArm.localRotation=Quaternion.Euler(-gait*14f,0,gait*3f);
            float actionSwing=attack>0f?Mathf.Lerp(-gait*12f,-92f,attack):mining?Mathf.Sin(Time.time*17f)*38f:-gait*13f;
            rightArm.localRotation=Quaternion.Euler(actionSwing,0,-4f);
            minerHead.localRotation=Quaternion.Euler(walking?Mathf.Sin(Time.time*10f)*2f:0f,0,0);
            if(pickaxeModel!=null)pickaxeModel.SetActive(weaponSlot==0);
            if(arcWandModel!=null)arcWandModel.SetActive(weaponSlot==1);
            if(skillActive && minerRig.localScale.x>.84f) minerRig.localScale=Vector3.one*.84f;
            else if(!skillActive && minerRig.localScale.x<.99f) minerRig.localScale=Vector3.one;
        }

        void SetupCamera()
        {
            view = Camera.main;
            if (view == null) view = FindFirstObjectByType<Camera>();
            if (view == null) return;
            var tour = view.GetComponent<DarkCathedralCameraTour>();
            if (tour != null) tour.enabled = false;
            // High oblique top-down angle: look past the room rim so its floor,
            // traps and enemies remain visible, with enough tilt to retain 3D depth.
            view.orthographic = false;
            view.fieldOfView = 58f;
            view.transform.rotation = Quaternion.Euler(54f,0f,0f);
            view.transform.position = player.transform.position + CameraLocalOffset;
            view.transform.SetParent(player.transform, true);
            view.transform.localPosition = CameraLocalOffset;
            view.transform.localRotation = Quaternion.Euler(54f,0f,0f);
        }

        void LateUpdate()
        {
            if (view==null || player==null) return;
            if (view.transform.parent!=player.transform)
                view.transform.SetParent(player.transform,true);
            view.transform.localPosition=CameraLocalOffset;
            view.transform.localRotation=Quaternion.Euler(54f,0f,0f);
        }

        static bool KeyHeld(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current!=null && Enum.TryParse(key.ToString(),true,out Key mapped))
                return Keyboard.current[mapped].isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(key);
#else
            return false;
#endif
        }

        static bool KeyPressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current!=null && Enum.TryParse(key.ToString(),true,out Key mapped))
                return Keyboard.current[mapped].wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        void FaceCamera(Transform billboard)
        {
            if (billboard != null && view != null)
                billboard.rotation = Quaternion.LookRotation(-view.transform.forward, view.transform.up);
        }

        void HideStaticCharacterAndMonsterProxies()
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                string n = child.name.ToLowerInvariant();
                if (n.Contains("proxy") && (n.Contains("scavenger") || n.Contains("ds-") || n.Contains("goblin") || n.Contains("lurker") || n.Contains("golem")))
                    child.gameObject.SetActive(false);
            }
        }

        void UpdateRoomCutaway()
        {
            if (view == null) return;
            int nearest = 0;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < roomCenters.Length; i++)
            {
                float d = (new Vector2(player.transform.position.x, player.transform.position.z) -
                           new Vector2(roomCenters[i].x, roomCenters[i].z)).sqrMagnitude;
                if (d < nearestDistance) { nearestDistance = d; nearest = i; }
            }
            if (nearest == cutawayRoom) return;
            cutawayRoom = nearest;

            Transform world = transform;
            for (int i = 0; i < roomCenters.Length; i++)
            {
                Transform room = world.Find(RoomObjectName(i));
                if (room == null) continue;
                foreach (Transform child in room)
                {
                    string n = child.name.ToLowerInvariant();
                    if (n.Contains("wall cap") || n.Contains("ash masonry wall") ||
                        n.Contains("gothic rib stone") || n.Contains("arch keystone"))
                    {
                        var renderer = child.GetComponent<Renderer>();
                        if (renderer != null) renderer.enabled = true;
                    }
                }
            }

            Transform active = world.Find(RoomObjectName(nearest));
            if (active == null) return;
            // Room roots are authored at the world origin; use the room's gameplay
            // center to select the actual camera-facing wall of the active cell.
            Vector3 cameraSide = view.transform.position - roomCenters[nearest];
            cameraSide.y = 0;
            if (cameraSide.sqrMagnitude < .001f) cameraSide = Vector3.back;
            cameraSide.Normalize();

            float closestWallSide = float.MinValue;
            foreach (Transform child in active)
            {
                if (!child.name.ToLowerInvariant().Contains("ash masonry wall")) continue;
                Vector3 offset = child.position - active.position; offset.y = 0;
                closestWallSide = Mathf.Max(closestWallSide, Vector3.Dot(offset, cameraSide));
            }
            foreach (Transform child in active)
            {
                string n = child.name.ToLowerInvariant();
                if (n.Contains("gothic rib stone") || n.Contains("arch keystone"))
                {
                    var renderer = child.GetComponent<Renderer>();
                    if (renderer != null) renderer.enabled = false;
                }
                else if (n.Contains("ash masonry wall") || n.Contains("wall cap"))
                {
                    Vector3 offset = child.position - active.position; offset.y = 0;
                    if (Vector3.Dot(offset, cameraSide) >= closestWallSide - 1.25f)
                    {
                        var renderer = child.GetComponent<Renderer>();
                        if (renderer != null) renderer.enabled = false;
                    }
                }
            }
        }

        string RoomObjectName(int index)
        {
            switch(index)
            {
                case 0: return "01_Sable_Grotto";
                case 1: return "02_Drowned_Vestibule";
                case 2: return "03_Grand_Nave";
                case 3: return "04_Maintenance_Crypt";
                case 4: return "05_Black_Mirror_Vestry";
                case 5: return "06_Graveyard_Cloister";
                case 6: return "07_Ossuary";
                case 7: return "08_Reliquary_Pit";
                default: return "09_Sarcophagus_Gallery";
            }
        }

        void BuildHud()
        {
            var canvasGo = new GameObject("Floor3_HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            healthText = Label("HEALTH", new Vector2(22,-24), new Vector2(500,45), 24, TextAnchor.MiddleLeft);
            healthText.rectTransform.anchorMin = healthText.rectTransform.anchorMax = new Vector2(0,1);
            status = Label("DARK CATHEDRAL • SHIFT 03", new Vector2(0,-24), new Vector2(800,45), 23, TextAnchor.MiddleCenter);
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(.5f,1);
            promptText = Label("WASD / arrows: move  •  J: attack  •  E: skill  •  Q: switch weapon", new Vector2(0,18), new Vector2(900,38), 18, TextAnchor.MiddleCenter);
            promptText.rectTransform.anchorMin = promptText.rectTransform.anchorMax = new Vector2(.5f,0);

            MakeButton("1  IRON PICK", new Vector2(1,0), new Vector2(-250,32), new Vector2(205,72), () => AttackWith(0));
            MakeButton("2  ARC WAND", new Vector2(1,0), new Vector2(-35,32), new Vector2(205,72), () => AttackWith(1));
            MakeButton("SKILL  [E]", new Vector2(.5f,0), new Vector2(0,74), new Vector2(175,64), UseSkill);
            MakeButton("INTERACT  [F]", new Vector2(.5f,0), new Vector2(-195,74), new Vector2(175,64), Interact);

            float size = 58f;
            MakeHoldButton("▲", new Vector2(0,0), new Vector2(115,150), new Vector2(size,size), v => upHeld=v);
            MakeHoldButton("▼", new Vector2(0,0), new Vector2(115,30), new Vector2(size,size), v => downHeld=v);
            MakeHoldButton("◀", new Vector2(0,0), new Vector2(55,90), new Vector2(size,size), v => leftHeld=v);
            MakeHoldButton("▶", new Vector2(0,0), new Vector2(175,90), new Vector2(size,size), v => rightHeld=v);
        }

        Text Label(string value, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor)
        {
            var go = new GameObject(value, typeof(RectTransform));
            go.transform.SetParent(canvas.transform,false);
            var rt=go.GetComponent<RectTransform>();
            rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.sizeDelta=size; rt.anchoredPosition=pos;
            var t=go.AddComponent<Text>(); t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize=fontSize; t.alignment=anchor; t.color=new Color(.91f,.9f,.83f); t.text=value;
            t.raycastTarget=false; t.horizontalOverflow=HorizontalWrapMode.Overflow; return t;
        }

        void MakeButton(string text, Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));
            go.transform.SetParent(canvas.transform,false);
            var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.sizeDelta=size; rt.anchoredPosition=position;
            go.GetComponent<Image>().color=new Color(.06f,.08f,.1f,.92f);
            var button=go.GetComponent<Button>(); button.onClick.AddListener(action);
            var labelGo=new GameObject("Label",typeof(RectTransform)); labelGo.transform.SetParent(go.transform,false);
            var label=labelGo.AddComponent<Text>(); label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text=text; label.fontSize=17; label.alignment=TextAnchor.MiddleCenter; label.color=new Color(1f,.78f,.31f);
            var lr=label.GetComponent<RectTransform>(); lr.anchorMin=Vector2.zero; lr.anchorMax=Vector2.one; lr.offsetMin=lr.offsetMax=Vector2.zero;
        }

        void MakeHoldButton(string text, Vector2 anchor, Vector2 position, Vector2 size, Action<bool> set)
        {
            var go=new GameObject("Move_"+text,typeof(RectTransform),typeof(Image));
            go.transform.SetParent(canvas.transform,false);
            var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.sizeDelta=size; rt.anchoredPosition=position;
            go.GetComponent<Image>().color=new Color(.06f,.08f,.1f,.62f);
            var labelGo=new GameObject("Label",typeof(RectTransform));
            labelGo.transform.SetParent(go.transform,false);
            var label=labelGo.AddComponent<Text>(); label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text=text; label.fontSize=24; label.alignment=TextAnchor.MiddleCenter; label.color=Color.white; label.raycastTarget=false;
            var labelRect=label.GetComponent<RectTransform>(); labelRect.anchorMin=Vector2.zero; labelRect.anchorMax=Vector2.one; labelRect.offsetMin=labelRect.offsetMax=Vector2.zero;
            go.AddComponent<DarkCathedralHoldInput>().SetCallback(set);
        }

        void Update()
        {
            if (player == null || won) return;
            float keyX=(KeyHeld(KeyCode.A)||KeyHeld(KeyCode.LeftArrow)||leftHeld? -1:0)+(KeyHeld(KeyCode.D)||KeyHeld(KeyCode.RightArrow)||rightHeld? 1:0);
            float keyZ=(KeyHeld(KeyCode.S)||KeyHeld(KeyCode.DownArrow)||downHeld? -1:0)+(KeyHeld(KeyCode.W)||KeyHeld(KeyCode.UpArrow)||upHeld? 1:0);
#if ENABLE_LEGACY_INPUT_MANAGER
            float x=Mathf.Clamp(keyX+Input.GetAxisRaw("Horizontal"),-1f,1f);
            float z=Mathf.Clamp(keyZ+Input.GetAxisRaw("Vertical"),-1f,1f);
#else
            float x=keyX, z=keyZ;
#endif
            Vector3 move=new Vector3(x,0,z).normalized;
            if (move.sqrMagnitude>.001f)
            {
                Vector3 before=player.transform.position;
                motor.Move(move*4.8f*Time.deltaTime);
                // A scavenger can spawn intersecting the cathedral's dense static
                // masonry. If the controller is trapped at the spawn, let it escape
                // the overlap; normal CharacterController collisions resume afterward.
                if ((player.transform.position-before).sqrMagnitude<.000001f)
                {
                    motor.enabled=false;
                    player.transform.position=before+move*(4.8f*Time.deltaTime);
                    motor.enabled=true;
                }
            }
            if (move.sqrMagnitude>.01f)
            {
                visual.rotation=Quaternion.LookRotation(move,Vector3.up);
            }
            AnimateMiner(move);

            UpdateRoomCutaway();

            if (KeyPressed(KeyCode.Q)) weaponSlot=1-weaponSlot;
            if (KeyPressed(KeyCode.J) || (attackHeld && Time.time>=nextAttack)) AttackWith(weaponSlot);
            if (KeyPressed(KeyCode.E)) UseSkill();
            if (KeyPressed(KeyCode.F)) Interact();

            foreach (var e in enemies)
            {
                if (e==null || e.dead || e.root==null) continue;
                UpdateEnemy(e);
            }
            if (view!=null)
            {
                view.transform.localPosition=CameraLocalOffset;
            }
            if (healthText!=null) healthText.text=$"EMPLOYEE #4471     HP {Mathf.CeilToInt(hp)} / 100";
            if (status!=null) status.text=$"DARK CATHEDRAL • FLOOR 03     ROOMS {ClearedCount()}/8     HOSTILES {AliveCount()}";
            if (promptText!=null && Time.time>=messageUntil) promptText.text=interactionMessage;
            if (hp<=0f) StartCoroutine(Defeat());
        }

        IEnumerator ScanRooms()
        {
            while (!won && player!=null)
            {
                for(int i=0;i<8;i++)
                    if(!roomStarted[i] && Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(roomCenters[i].x,roomCenters[i].z))<6.5f)
                        StartCoroutine(RunRoom(i));
                if(ClearedCount()==8 && !roomStarted[8] &&
                    Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(roomCenters[8].x,roomCenters[8].z))<7f)
                    StartCoroutine(RunBossRoom());
                yield return new WaitForSeconds(.25f);
            }
        }

        IEnumerator RunRoom(int room)
        {
            roomStarted[room]=true;
            int perWave=2+Mathf.Clamp(room/3,0,2);
            Monster type=RoomMonster(room);
            for(int wave=0;wave<2;wave++)
            {
                for(int i=0;i<perWave;i++) SpawnMonster(type,room,i,wave);
                while(CountAliveInRoom(room)>0) yield return null;
                if(wave==0) yield return new WaitForSeconds(1.1f);
            }
            roomCleared[room]=true;
            coins+=8+room;
        }

        IEnumerator RunBossRoom()
        {
            roomStarted[8]=true;
            SpawnMonster(Monster.Golem,8,0,0);
            while(CountAliveInRoom(8)>0) yield return null;
            won=true;
            RunSession.UnlockFloorThree();
            RunSession.RecordRun(100f,9,true,coins+100);
            BuildVictoryPanel();
        }

        Monster RoomMonster(int room)
        {
            switch(room)
            {
                case 0: return Monster.Slime;
                case 1: return Monster.Goblin;
                case 2: return Monster.Drone;
                case 3: return Monster.Goblin;
                case 4: return Monster.Shade;
                case 5: return Monster.Goblin;
                case 6: return Monster.Slime;
                default: return Monster.Shade;
            }
        }

        void SpawnMonster(Monster type,int room,int index,int wave)
        {
            Vector3 center=roomCenters[room];
            Vector2 offset=UnityEngine.Random.insideUnitCircle*4.2f;
            var root=new GameObject("F3_"+type+"_room"+(room+1));
            root.transform.position=new Vector3(center.x+offset.x,0,center.z+offset.y);
            var actor=new EnemyActor{root=root,room=room,kind=type};
            var body=new GameObject("Sprite").transform; body.SetParent(root.transform,false);
            body.localPosition=new Vector3(0,.02f,0);
            body.localScale=Vector3.one*(type==Monster.Golem?2.5f:type==Monster.Shade?1.8f:1.35f);
            actor.visual=body; actor.renderer=body.gameObject.AddComponent<SpriteRenderer>();
            actor.renderer.sharedMaterial=keyedMaterial; actor.renderer.sortingOrder=20;
            FaceCamera(body);
            switch(type)
            {
                case Monster.Slime: actor.idle=sprites["slime_idle"]; actor.action=sprites["slime_death"]; actor.hp=26; actor.speed=1.5f; break;
                case Monster.Goblin: actor.idle=sprites["goblin_patrol"]; actor.action=sprites["goblin_steal"]; actor.hp=38; actor.speed=2.7f; break;
                case Monster.Drone: actor.idle=sprites["drone_patrol"]; actor.action=sprites["drone_alert"]; actor.hp=42; actor.speed=1.65f; break;
                case Monster.Shade: actor.idle=sprites["shade_stealth"]; actor.action=sprites["shade_revealed"]; actor.hp=60; actor.speed=2.2f; break;
                default: actor.idle=sprites["golem_idle"]; actor.action=sprites["golem_attack"]; actor.hp=room==8?520:95; actor.speed=1.1f; break;
            }
            actor.maxHp=actor.hp; actor.renderer.sprite=actor.idle;
            root.AddComponent<SphereCollider>().radius=type==Monster.Golem?1f:.55f;
            enemies.Add(actor);
            actor.animTimer=Time.time+UnityEngine.Random.Range(.3f,1.2f);
        }

        void UpdateEnemy(EnemyActor e)
        {
            Vector3 delta=player.transform.position-e.root.transform.position;
            delta.y=0; float distance=delta.magnitude;
            bool shade=e.kind==Monster.Shade;
            e.renderer.sprite=(shade && distance>3f && Mathf.Sin(Time.time*2.3f)>-.35f)?e.idle:e.action;
            e.renderer.color=shade && distance>3f?new Color(.62f,.47f,.88f,.36f):Color.white;
            if(distance>1.25f)
            {
                Vector3 step=delta.normalized*e.speed*Time.deltaTime;
                e.root.transform.position+=step;
            }
            else if(Time.time>=e.nextHit)
            {
                e.nextHit=Time.time+(e.kind==Monster.Golem?1.7f:1.15f);
                if(!skillActive) hp-=e.kind==Monster.Golem?18f:e.kind==Monster.Drone?9f:7f;
                e.renderer.sprite=e.action;
            }
            if(e.kind==Monster.Drone && Time.time>=e.nextShot && distance>2f && distance<8f)
            {
                e.nextShot=Time.time+2.2f;
                if(!skillActive) hp-=5f;
            }
            e.renderer.flipX=delta.x<0;
            FaceCamera(e.visual);
        }

        void AttackWith(int slot)
        {
            if(Time.time<nextAttack || won) return;
            weaponSlot=slot;
            nextAttack=Time.time+(slot==0?.48f:.72f);
            attackUntil=Time.time+.42f;
            float reach=slot==0?3.4f:8.5f;
            float damage=slot==0?34f:26f;
            EnemyActor target=null; float closest=reach;
            foreach(var e in enemies)
            {
                if(e==null||e.dead||e.root==null)continue;
                float d=Vector3.Distance(player.transform.position,e.root.transform.position);
                if(d<closest){closest=d;target=e;}
            }
            if(target!=null)
            {
                target.hp-=damage;
                target.renderer.color=new Color(1f,.68f,.32f,1f);
                if(target.hp<=0) Kill(target);
            }
        }

        void Interact()
        {
            if(Time.time<interactUntil || won)return;
            interactUntil=Time.time+1.1f;
            attackUntil=Time.time+.36f;

            ProximityReactiveProp nearestProp=null;
            float propDistance=3.25f;
            foreach(var prop in FindObjectsByType<ProximityReactiveProp>(FindObjectsSortMode.None))
            {
                float d=Vector3.Distance(player.transform.position,prop.transform.position);
                if(d<propDistance){propDistance=d;nearestProp=prop;}
            }
            if(nearestProp!=null)
            {
                nearestProp.Interact();
                ShowInteraction("The " + nearestProp.name + " stirs at your touch.");
                return;
            }

            Collider[] nearby=Physics.OverlapSphere(player.transform.position,2.6f,Physics.AllLayers,QueryTriggerInteraction.Collide);
            Collider target=null; float closest=2.6f;
            foreach(var hit in nearby)
            {
                string n=hit.name.ToLowerInvariant();
                if(!(n.Contains("gold ore node")||n.Contains("rare crystal node")||n.Contains("coal seam")))continue;
                float d=Vector3.Distance(player.transform.position,hit.ClosestPoint(player.transform.position));
                if(d<closest){closest=d;target=hit;}
            }
            if(target!=null)
            {
                string name=target.name.ToLowerInvariant();
                int reward=name.Contains("rare crystal")?18:name.Contains("gold ore")?10:5;
                coins+=reward;
                target.gameObject.SetActive(false);
                ShowInteraction("Recovered ore • +"+reward+" salvage");
            }
            else ShowInteraction("Nothing nearby to interact with.");
        }

        void ShowInteraction(string message)
        {
            interactionMessage=message;
            messageUntil=Time.time+2.4f;
            if(promptText!=null)promptText.text=message;
        }

        void Kill(EnemyActor e)
        {
            if(e.dead)return;
            e.dead=true; coins+=e.kind==Monster.Golem?25:2;
            if(e.renderer!=null)
            {
                var ps=e.root.AddComponent<ParticleSystem>();
                var main=ps.main; main.startColor=e.kind==Monster.Slime?new Color(.4f,1f,.08f):e.kind==Monster.Shade?new Color(.65f,.1f,1f):e.kind==Monster.Golem?new Color(1f,.7f,.1f):new Color(1f,.35f,.12f);
                main.startSpeed=1.4f;main.startLifetime=.55f;main.startSize=.12f;
                ps.Emit(e.kind==Monster.Golem?55:22);
                e.renderer.sprite=e.kind==Monster.Slime?sprites["slime_death"]:e.action;
                e.renderer.color=Color.white;
            }
            Destroy(e.root,1f);
        }

        int AliveCount(){int n=0;foreach(var e in enemies)if(e!=null&&!e.dead&&e.root!=null)n++;return n;}
        int CountAliveInRoom(int room){int n=0;foreach(var e in enemies)if(e!=null&&!e.dead&&e.room==room&&e.root!=null)n++;return n;}
        int ClearedCount(){int n=0;for(int i=0;i<8;i++)if(roomCleared[i])n++;return n;}

        void UseSkill()
        {
            if(Time.time<nextSkill||won)return;
            nextSkill=Time.time+12f;skillUntil=Time.time+2.4f;skillActive=true;
            StartCoroutine(EndSkill());
            foreach(var e in enemies)
                if(e!=null&&!e.dead&&e.root!=null&&Vector3.Distance(player.transform.position,e.root.transform.position)<4f)
                {e.hp-=42f;if(e.hp<=0)Kill(e);}
        }

        IEnumerator EndSkill(){yield return new WaitForSeconds(2.4f);skillActive=false;}

        IEnumerator Defeat()
        {
            won=true;
            if(status!=null)status.text="SHIFT FAILED • PRESS R TO RETURN TO LOBBY";
            RunSession.RecordRun(0,Mathf.Max(1,ClearedCount()),false,coins);
            while(!KeyPressed(KeyCode.R))yield return null;
            RunSession.Lobby();
        }

        void BuildVictoryPanel()
        {
            MakeButton("SHIFT COMPLETE  •  RETURN TO LOBBY",new Vector2(.5f,.5f),Vector2.zero,new Vector2(430,90),RunSession.Lobby);
        }
    }

    public sealed class DarkCathedralHoldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Action<bool> callback;
        public void SetCallback(Action<bool> value) { callback=value; }
        public void OnPointerDown(PointerEventData eventData) { callback?.Invoke(true); }
        public void OnPointerUp(PointerEventData eventData) { callback?.Invoke(false); }
        public void OnPointerExit(PointerEventData eventData) { callback?.Invoke(false); }
    }
}
