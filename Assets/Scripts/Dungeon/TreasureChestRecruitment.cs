using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    /// <summary>Opens a three-character recruit menu and spawns the selected AI ally.</summary>
    public sealed class TreasureChestRecruitment : RoomInteractable
    {
        private static readonly string[] PrefabPaths =
        {
            "Companions/PF_Player_Knight",
            "Companions/PF_Player_Rogue",
            "Companions/PF_Player_Witch"
        };
        private static readonly string[] FallbackNames = { "Knight", "Rogue", "Witch" };
        private static readonly string[] RoleText =
        {
            "Cận chiến • Tăng sức mạnh và đánh song kiếm",
            "Cơ động • Lướt né rồi áp sát mục tiêu",
            "Pháp sư • Phóng sét và làm choáng kẻ địch"
        };

        private static readonly System.Collections.Generic.HashSet<int> RecruitedIndices = new System.Collections.Generic.HashSet<int>();

        public static void ResetRun()
        {
            RecruitedIndices.Clear();
        }

        public static int RemainingRecruitsCount => PrefabPaths.Length - RecruitedIndices.Count;

        private bool opened;
        private GameObject menu;
        private float previousTimeScale = 1f;

        private void Awake()
        {
            if (room == null) room = GetComponentInParent<DungeonRoom>();
            interactionRadius = Mathf.Max(interactionRadius, 2.2f);
        }

        public override string Prompt(PlayerStats player)
        {
            if (opened) return "Rương đã được mở";
            if (RemainingRecruitsCount <= 0) return "Toàn bộ anh hùng đã được chiêu mộ";
            return "F • Mở rương KOL và chọn đồng đội";
        }

        public override bool TryInteract(PlayerStats player)
        {
            if (opened || RemainingRecruitsCount <= 0 ||
                player == null || player != PlayerStats.Instance ||
                Vector2.Distance(player.transform.position, transform.position) > interactionRadius ||
                (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
                return false;

            OpenSelection();
            return true;
        }

        private void Update()
        {
            if (menu != null && Input.GetKeyDown(KeyCode.Escape)) CloseSelection();
        }

        private void OpenSelection()
        {
            if (menu != null) return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            var canvasObject = new GameObject("KOL Companion Selection", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            menu = canvasObject;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var backdrop = CreateImage("Backdrop", canvasObject.transform, new Color(0.015f, 0.025f, 0.06f, 0.88f),
                Vector2.zero, new Vector2(1920f, 1080f));
            var panel = CreateImage("Panel", backdrop.transform, new Color(0.055f, 0.09f, 0.16f, 1f),
                Vector2.zero, new Vector2(940f, 520f));

            CreateLabel(panel.transform, "CHỌN MỘT ĐỒNG ĐỘI", new Vector2(0f, 208f),
                new Vector2(850f, 54f), 34, new Color(0.86f, 0.94f, 1f, 1f), FontStyle.Bold);
            CreateLabel(panel.transform, "Nhân vật sẽ tự tìm mục tiêu, tấn công và dùng kỹ năng cùng bạn.",
                new Vector2(0f, 164f), new Vector2(850f, 44f), 20, Color.white, FontStyle.Normal);

            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                int choice = i;
                string path = PrefabPaths[i];
                var prefab = Resources.Load<GameObject>(path);
                string characterName = GetCharacterName(prefab, i);
                string body = RoleText[i];
                var buttonObject = new GameObject(characterName, typeof(RectTransform), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(panel.transform, false);
                var rect = buttonObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(270f, 230f);
                rect.anchoredPosition = new Vector2((i - 1) * 300f, -16f);
                bool isAlreadyRecruited = RecruitedIndices.Contains(choice);
                var image = buttonObject.GetComponent<Image>();
                image.color = isAlreadyRecruited 
                    ? new Color(0.15f, 0.18f, 0.22f, 0.75f) 
                    : (prefab != null ? new Color(0.08f, 0.32f, 0.43f, 1f) : new Color(0.35f, 0.12f, 0.12f, 1f));
                var button = buttonObject.GetComponent<Button>();
                button.interactable = prefab != null && !isAlreadyRecruited;
                if (!isAlreadyRecruited)
                    button.onClick.AddListener(() => Recruit(choice));

                CreateLabel(buttonObject.transform, characterName.ToUpperInvariant(),
                    new Vector2(0f, 42f), new Vector2(240f, 58f), 26, 
                    isAlreadyRecruited ? new Color(0.55f, 0.6f, 0.65f, 1f) : Color.white, FontStyle.Bold);
                CreateLabel(buttonObject.transform, body,
                    new Vector2(0f, -32f), new Vector2(230f, 100f), 18, 
                    isAlreadyRecruited ? new Color(0.45f, 0.5f, 0.55f, 1f) : new Color(0.83f, 0.9f, 0.96f, 1f), FontStyle.Normal);

                if (isAlreadyRecruited)
                    CreateLabel(buttonObject.transform, "✔ ĐÃ CHIÊU MỘ", new Vector2(0f, -85f),
                        new Vector2(220f, 34f), 16, new Color(0.4f, 1f, 0.5f, 0.95f), FontStyle.Bold);
                else if (prefab == null)
                    CreateLabel(buttonObject.transform, "Thiếu prefab nhân vật", new Vector2(0f, -85f),
                        new Vector2(220f, 34f), 14, new Color(1f, 0.55f, 0.45f, 1f), FontStyle.Normal);
            }

            CreateButton(panel.transform, "ĐÓNG  •  ESC", new Vector2(0f, -218f), new Vector2(250f, 46f), CloseSelection);
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private string GetCharacterName(GameObject prefab, int index)
        {
            var loadout = prefab != null ? prefab.GetComponent<CharacterLoadout>() : null;
            var definition = loadout != null ? loadout.character : null;
            return definition != null && !string.IsNullOrWhiteSpace(definition.displayName)
                ? definition.displayName : FallbackNames[index];
        }

        private void Recruit(int index)
        {
            if (index < 0 || index >= PrefabPaths.Length) return;
            RecruitedIndices.Add(index);
            var prefab = Resources.Load<GameObject>(PrefabPaths[index]);
            var main = PlayerStats.Instance;
            if (prefab == null || main == null) return;

            Vector2 offset = index == 0 ? Vector2.left : index == 1 ? Vector2.right : Vector2.down;
            var companion = Instantiate(prefab, main.transform.position + (Vector3)(offset * 1.8f), Quaternion.identity);
            companion.name = "Ally_" + FallbackNames[index];
            var companionStats = companion.GetComponent<PlayerStats>();
            if (companionStats != null) companionStats.isCompanion = true;
            var ai = companion.GetComponent<CompanionCombatAI>();
            if (ai == null) ai = companion.AddComponent<CompanionCombatAI>();
            var manager = main.GetComponent<CompanionControlManager>();
            if (manager == null) manager = main.gameObject.AddComponent<CompanionControlManager>();
            if (!manager.RegisterCompanion(companion))
            {
                Destroy(companion);
                return;
            }
            opened = true;
            enabled = false;
            CloseSelection();
        }

        private GameObject CreateImage(string objectName, Transform parent, Color color, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text CreateLabel(Transform parent, string value, Vector2 position, Vector2 size,
            int fontSize, Color color, FontStyle style)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private void CreateButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            go.GetComponent<Image>().color = new Color(0.22f, 0.26f, 0.35f, 1f);
            go.GetComponent<Button>().onClick.AddListener(action);
            CreateLabel(go.transform, label, Vector2.zero, size, 16, Color.white, FontStyle.Bold);
        }

        private void CloseSelection()
        {
            if (menu != null)
            {
                Destroy(menu);
                menu = null;
            }
            Time.timeScale = previousTimeScale;
        }

        private void OnDestroy() { CloseSelection(); }
    }
}