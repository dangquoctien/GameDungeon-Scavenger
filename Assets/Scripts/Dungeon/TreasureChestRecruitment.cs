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
            FreeRecruitAvailable = true;
        }

        public static int RemainingRecruitsCount => PrefabPaths.Length - RecruitedIndices.Count;

        /// <summary>Lần chiêu mộ đầu tiên trong ca luôn miễn phí, để phòng xuất phát không bao giờ trống KOL.</summary>
        public static bool FreeRecruitAvailable { get; private set; } = true;

        private bool opened;
        private bool feePaid;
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
            if (FreeRecruitAvailable) return "F • Chiêu mộ MIỄN PHÍ (1 lần trong ca)";
            int fee = CompanionRoster.Ensure().chestOpenFee;
            return feePaid ? "F • Chọn đồng đội (đã trả phí mở rương)" : $"F • Mở rương KOL (phí {fee} tinh thể)";
        }

        public override bool TryInteract(PlayerStats player)
        {
            if (opened || RemainingRecruitsCount <= 0 ||
                player == null || player != PlayerStats.Instance ||
                Vector2.Distance(player.transform.position, transform.position) > interactionRadius ||
                (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
                return false;

            if (!feePaid)
            {
                if (!FreeRecruitAvailable &&
                    !CompanionRoster.Ensure().TryPay(CompanionRoster.Ensure().chestOpenFee)) return false;
                feePaid = true;
            }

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

            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasObject.transform, false);
            var backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
            var backdropImage = backdrop.GetComponent<Image>();
            backdropImage.color = new Color(0.01f, 0.02f, 0.03f, 0.84f);

            var panel = ScavengerUiTheme.Panel(backdrop.transform, "Panel", new Vector2(1180f, 680f),
                ScavengerUiTheme.PanelColor, ScavengerUiTheme.Border, 16f);

            var title = ScavengerUiTheme.Label(panel.transform, "Title", "TRẠM CHIÊU MỘ KOL", 36,
                ScavengerUiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            ScavengerUiTheme.Place(title, new Vector2(0f, 296f), new Vector2(1000f, 46f));

            var subtitle = ScavengerUiTheme.Label(panel.transform, "Subtitle",
                "Đồng đội AI tự tìm mục tiêu, tấn công và dùng kỹ năng. Phòng xuất phát luôn tặng 1 lượt miễn phí.",
                18, ScavengerUiTheme.Muted, TextAnchor.MiddleCenter);
            ScavengerUiTheme.Place(subtitle, new Vector2(0f, 256f), new Vector2(1000f, 40f));

            int wallet = PlayerStats.Instance != null ? PlayerStats.Instance.coins : 0;
            int fee = CompanionRoster.Ensure().chestOpenFee;
            string bannerText = FreeRecruitAvailable
                ? "LƯỢT CHIÊU MỘ ĐẦU TIÊN  •  MIỄN PHÍ"
                : $"TINH THỂ: {wallet}   •   PHÍ MỞ RƯƠNG: {fee}";
            var banner = ScavengerUiTheme.Panel(panel.transform, "Banner", new Vector2(640f, 44f),
                FreeRecruitAvailable ? new Color(0.16f, 0.12f, 0.03f, 1f) : ScavengerUiTheme.PanelSoft,
                FreeRecruitAvailable ? ScavengerUiTheme.Gold : ScavengerUiTheme.BorderSoft, 10f);
            ScavengerUiTheme.Place(banner, new Vector2(0f, 210f), new Vector2(640f, 44f));
            var bannerLabel = ScavengerUiTheme.Label(banner.transform, "Label", bannerText, 16,
                FreeRecruitAvailable ? ScavengerUiTheme.Gold : ScavengerUiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            var bannerRect = bannerLabel.rectTransform;
            bannerRect.anchorMin = Vector2.zero;
            bannerRect.anchorMax = Vector2.one;
            bannerRect.offsetMin = bannerRect.offsetMax = Vector2.zero;

            for (int i = 0; i < PrefabPaths.Length; i++) BuildRecruitCard(panel.transform, i, wallet);

            var balance = ScavengerUiTheme.Label(panel.transform, "Balance",
                $"TINH THỂ ĐANG CÓ: {wallet}", 16, ScavengerUiTheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            var balanceRect = balance.rectTransform;
            balanceRect.anchorMin = balanceRect.anchorMax = new Vector2(0f, 0f);
            balanceRect.pivot = new Vector2(0f, 0f);
            balanceRect.anchoredPosition = new Vector2(34f, 26f);
            balanceRect.sizeDelta = new Vector2(420f, 26f);

            var close = ScavengerUiTheme.Button(panel.transform, "ĐÓNG  •  ESC", new Vector2(220f, 46f),
                ScavengerUiTheme.PanelRaised, ScavengerUiTheme.Text, CloseSelection, 17);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 0f);
            closeRect.pivot = new Vector2(1f, 0f);
            closeRect.anchoredPosition = new Vector2(-28f, 20f);

            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private void BuildRecruitCard(Transform parent, int index, int wallet)
        {
            var prefab = Resources.Load<GameObject>(PrefabPaths[index]);
            bool recruited = RecruitedIndices.Contains(index);
            int price = PriceOf(prefab);
            bool free = FreeRecruitAvailable;
            bool affordable = prefab != null && !recruited && (free || wallet >= price);

            var card = ScavengerUiTheme.Panel(parent, "Card_" + index, new Vector2(340f, 380f),
                recruited ? new Color(0.07f, 0.09f, 0.11f, 0.92f) : ScavengerUiTheme.PanelSoft,
                recruited ? ScavengerUiTheme.BorderSoft : (free ? ScavengerUiTheme.Gold : ScavengerUiTheme.Border), 14f);
            var cardRect = card.rectTransform;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2((index - 1) * 372f, -34f);
            card.raycastTarget = true;

            var cardButton = card.gameObject.AddComponent<Button>();
            cardButton.targetGraphic = card;
            cardButton.interactable = affordable;
            if (affordable) cardButton.onClick.AddListener(() => Recruit(index));
            var colors = cardButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.7f);
            colors.fadeDuration = 0.08f;
            cardButton.colors = colors;

            var glow = ScavengerUiTheme.Icon(card.transform, "Glow", ScavengerUiTheme.Glow, new Vector2(230f, 230f),
                recruited ? new Color(0.3f, 0.35f, 0.4f, 0.12f) : new Color(0.33f, 0.88f, 0.78f, 0.16f));
            ScavengerUiTheme.Place(glow, new Vector2(0f, 76f), new Vector2(230f, 230f));

            var definition = prefab != null ? prefab.GetComponent<CharacterLoadout>()?.character : null;
            var portraitSprite = definition != null ? definition.idleSprite : null;
            if (portraitSprite != null)
            {
                var portrait = ScavengerUiTheme.Icon(card.transform, "Portrait", portraitSprite,
                    new Vector2(150f, 150f), Color.white);
                ScavengerUiTheme.Place(portrait, new Vector2(0f, 80f), new Vector2(150f, 150f));
            }
            else
            {
                var placeholder = ScavengerUiTheme.Icon(card.transform, "Portrait", ScavengerUiTheme.HelmetIcon,
                    new Vector2(110f, 110f), ScavengerUiTheme.Muted);
                ScavengerUiTheme.Place(placeholder, new Vector2(0f, 80f), new Vector2(110f, 110f));
            }

            var name = ScavengerUiTheme.Label(card.transform, "Name", GetCharacterName(prefab, index).ToUpperInvariant(), 24,
                recruited ? ScavengerUiTheme.Muted : ScavengerUiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            ScavengerUiTheme.Place(name, new Vector2(0f, -6f), new Vector2(300f, 30f));

            var role = ScavengerUiTheme.Label(card.transform, "Role", RoleText[index], 15,
                recruited ? new Color(0.45f, 0.5f, 0.55f) : ScavengerUiTheme.Muted, TextAnchor.UpperCenter);
            ScavengerUiTheme.Place(role, new Vector2(0f, -56f), new Vector2(300f, 56f));

            if (definition != null)
            {
                var stats = ScavengerUiTheme.Label(card.transform, "Stats",
                    $"♥ {definition.maxHealth:0}    ◆ {definition.maxShield:0}    ⚡ {definition.maxEnergy:0}", 15,
                    recruited ? new Color(0.4f, 0.45f, 0.5f) : ScavengerUiTheme.Blue, TextAnchor.MiddleCenter, FontStyle.Bold);
                ScavengerUiTheme.Place(stats, new Vector2(0f, -106f), new Vector2(300f, 24f));
            }

            string priceText;
            Color priceColor;
            if (recruited) { priceText = "✔ ĐÃ CHIÊU MỘ"; priceColor = ScavengerUiTheme.Accent; }
            else if (prefab == null) { priceText = "THIẾU PREFAB"; priceColor = ScavengerUiTheme.Danger; }
            else if (free) { priceText = "MIỄN PHÍ"; priceColor = ScavengerUiTheme.Gold; }
            else if (wallet < price) { priceText = $"THIẾU TINH THỂ (CẦN {price})"; priceColor = ScavengerUiTheme.Danger; }
            else { priceText = $"CHIÊU MỘ  •  {price} TINH THỂ"; priceColor = ScavengerUiTheme.Gold; }

            var pricePill = ScavengerUiTheme.Panel(card.transform, "Price", new Vector2(290f, 46f),
                recruited ? new Color(0.08f, 0.12f, 0.12f, 1f) : new Color(0.05f, 0.09f, 0.11f, 1f),
                recruited ? ScavengerUiTheme.BorderSoft : (free ? ScavengerUiTheme.Gold : ScavengerUiTheme.Border), 9f);
            ScavengerUiTheme.Place(pricePill, new Vector2(0f, -156f), new Vector2(290f, 46f));
            var priceLabel = ScavengerUiTheme.Label(pricePill.transform, "Label", priceText, 15,
                priceColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            var priceRect = priceLabel.rectTransform;
            priceRect.anchorMin = Vector2.zero;
            priceRect.anchorMax = Vector2.one;
            priceRect.offsetMin = priceRect.offsetMax = Vector2.zero;
        }

        private static int PriceOf(GameObject prefab)
        {
            if (prefab == null) return 0;
            var stats = prefab.GetComponent<PlayerStats>();
            return stats != null ? CompanionRoster.Ensure().HirePrice(stats) : 0;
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
            var prefab = Resources.Load<GameObject>(PrefabPaths[index]);
            var main = PlayerStats.Instance;
            if (prefab == null || main == null) return;

            bool free = FreeRecruitAvailable;
            if (!free && !CompanionRoster.Ensure().TryPay(PriceOf(prefab))) return;
            RecruitedIndices.Add(index);
            if (free) FreeRecruitAvailable = false;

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