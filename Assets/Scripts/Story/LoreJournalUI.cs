using DungeonCleaner.Systems;
using DungeonCleaner.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCleaner.Story
{
    /// <summary>Touch-friendly case-file overlay; discovered evidence persists across scenes.</summary>
    public sealed class LoreJournalUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private Button archiveButton;
        private GameObject modal;
        private Canvas canvas;
        private Text archiveLabel;
        private Text title;
        private Text metadata;
        private Text body;
        private Text pageLabel;
        private Button previousButton;
        private Button nextButton;
        private int selectedFloor = 1;
        private int selectedPage;
        private bool wasAvailable;
        private bool pausedByJournal;
        private GameState previousState;

        private static readonly Color Ink = new Color(0.88f, 0.91f, 0.9f, 1f);
        private static readonly Color MutedInk = new Color(0.62f, 0.69f, 0.68f, 1f);
        private static readonly Color Panel = new Color(0.035f, 0.055f, 0.055f, 0.97f);
        private static readonly Color CorpGreen = new Color(0f, 1f, 0.53f, 1f);
        private static readonly Color WarningGold = new Color(1f, 0.78f, 0.22f, 1f);

        private void Awake()
        {
            BuildUI();
            RefreshArchiveButton();
        }

        private void Update()
        {
            if (wasAvailable && Input.GetKeyDown(KeyCode.O) && !SettingsOverlay.IsOpen)
            {
                if (modal != null && modal.activeSelf) Close();
                else OpenArchive();
            }
        }

        public void SetAvailable(bool available)
        {
            wasAvailable = available;
            if (archiveButton != null) archiveButton.gameObject.SetActive(available);
            if (!available && modal != null)
            {
                modal.SetActive(false);
                if (canvas != null) canvas.sortingOrder = 90;
                IsOpen = false;
                // A scene transition already owns the time scale and GameState.
                pausedByJournal = false;
            }
            RefreshArchiveButton();
        }

        public static void OpenEvidence(LoreEvidenceRecord record)
        {
            if (record == null) return;
            var ui = FindFirstObjectByType<LoreJournalUI>();
            if (ui != null) ui.ShowEvidence(record);
        }

        private void BuildUI()
        {
            EnsureEventSystem();
            var canvasObject = new GameObject("LoreCaseFileCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            archiveButton = MakeButton(canvasObject.transform, "CaseFileButton", "HỒ SƠ 0/9  •  O",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-154f, -42f), new Vector2(264f, 62f), CorpGreen);
            archiveLabel = archiveButton.GetComponentInChildren<Text>();
            archiveButton.onClick.AddListener(OpenArchive);

            modal = new GameObject("CaseFileModal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(canvasObject.transform, false);
            Stretch(modal.GetComponent<RectTransform>());
            modal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);

            var card = new GameObject("CaseFileCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modal.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.07f, 0.08f);
            cardRect.anchorMax = new Vector2(0.93f, 0.92f);
            cardRect.offsetMin = cardRect.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = Panel;
            MakeStripe(card.transform);

            title = MakeText(card.transform, "CaseTitle", "HỒ SƠ CA TRỰC • B-12", 36, CorpGreen,
                new Vector2(0.035f, 0.88f), new Vector2(0.965f, 0.97f), TextAnchor.MiddleCenter, FontStyle.Bold);
            metadata = MakeText(card.transform, "CaseMetadata", "", 22, WarningGold,
                new Vector2(0.035f, 0.70f), new Vector2(0.95f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Bold);
            body = MakeText(card.transform, "EvidenceText", "", 27, Ink,
                new Vector2(0.045f, 0.22f), new Vector2(0.95f, 0.68f), TextAnchor.UpperLeft, FontStyle.Normal);
            body.lineSpacing = 1.12f;

            MakeText(card.transform, "CaseFooter", "DUNGEONCORP INTERNAL ARCHIVE  •  CA TRỰC #4471", 18, MutedInk,
                new Vector2(0.035f, 0.02f), new Vector2(0.64f, 0.08f), TextAnchor.MiddleLeft, FontStyle.Normal);
            pageLabel = MakeText(card.transform, "PageCount", "", 20, MutedInk,
                new Vector2(0.64f, 0.13f), new Vector2(0.84f, 0.20f), TextAnchor.MiddleCenter, FontStyle.Normal);

            previousButton = MakeButton(card.transform, "PreviousEvidence", "‹  TRƯỚC",
                new Vector2(0.59f, 0.07f), new Vector2(0.59f, 0.07f), Vector2.zero, new Vector2(160f, 54f), new Color(0.13f, 0.2f, 0.2f));
            previousButton.onClick.AddListener(() => ChangePage(-1));
            nextButton = MakeButton(card.transform, "NextEvidence", "TIẾP  ›",
                new Vector2(0.90f, 0.07f), new Vector2(0.90f, 0.07f), Vector2.zero, new Vector2(160f, 54f), new Color(0.13f, 0.2f, 0.2f));
            nextButton.onClick.AddListener(() => ChangePage(1));
            var close = MakeButton(card.transform, "CloseCaseFile", "ĐÓNG",
                new Vector2(0.92f, 0.81f), new Vector2(0.92f, 0.81f), Vector2.zero, new Vector2(150f, 58f), new Color(0.35f, 0.12f, 0.12f));
            close.onClick.AddListener(Close);

            for (int floor = 1; floor <= 3; floor++)
            {
                int capturedFloor = floor;
                var tab = MakeButton(card.transform, "FloorTab" + floor, "TẦNG 0" + floor,
                new Vector2(0.32f + (floor - 1) * 0.18f, 0.81f), new Vector2(0.32f + (floor - 1) * 0.18f, 0.81f),
                    Vector2.zero, new Vector2(156f, 52f), new Color(0.12f, 0.18f, 0.18f));
                tab.onClick.AddListener(() => SelectFloor(capturedFloor));
            }

            modal.SetActive(false);
        }

        private void ShowEvidence(LoreEvidenceRecord record)
        {
            selectedFloor = record.floor;
            var pages = LoreCaseFile.ForFloor(selectedFloor);
            selectedPage = pages.FindIndex(p => p.id == record.id);
            OpenModal();
            RenderPage();
        }

        private void OpenArchive()
        {
            selectedFloor = 1;
            var pages = LoreCaseFile.ForFloor(selectedFloor);
            selectedPage = pages.FindIndex(p => LoreCaseFile.IsFound(p.id));
            if (selectedPage < 0) selectedPage = 0;
            OpenModal();
            RenderPage();
        }

        private void OpenModal()
        {
            if (GameManager.Instance != null)
            {
                previousState = GameManager.Instance.CurrentState;
                if (previousState == GameState.Playing)
                {
                    GameManager.Instance.SetState(GameState.Paused);
                    pausedByJournal = true;
                }
            }
            modal.SetActive(true);
            if (canvas != null) canvas.sortingOrder = short.MaxValue;
            IsOpen = true;
        }

        public static bool CloseIfOpen()
        {
            var ui = FindFirstObjectByType<LoreJournalUI>();
            if (ui == null || ui.modal == null || !ui.modal.activeSelf) return false;
            ui.Close();
            return true;
        }

        private void Close()
        {
            if (modal != null) modal.SetActive(false);
            if (canvas != null) canvas.sortingOrder = 90;
            IsOpen = false;
            if (pausedByJournal && GameManager.Instance != null)
                GameManager.Instance.SetState(previousState);
            pausedByJournal = false;
        }

        private void SelectFloor(int floor)
        {
            selectedFloor = floor;
            var pages = LoreCaseFile.ForFloor(floor);
            selectedPage = pages.FindIndex(p => LoreCaseFile.IsFound(p.id));
            if (selectedPage < 0) selectedPage = 0;
            RenderPage();
        }

        private void ChangePage(int delta)
        {
            var pages = LoreCaseFile.ForFloor(selectedFloor);
            if (pages.Count == 0) return;
            selectedPage = (selectedPage + delta + pages.Count) % pages.Count;
            RenderPage();
        }

        private void RenderPage()
        {
            var pages = LoreCaseFile.ForFloor(selectedFloor);
            if (pages.Count == 0) return;
            selectedPage = Mathf.Clamp(selectedPage, 0, pages.Count - 1);
            var record = pages[selectedPage];
            bool found = LoreCaseFile.IsFound(record.id);

            title.text = LoreCaseFile.FullCaseUnlocked ? "KẾT LUẬN ĐIỀU TRA • B-12" : "HỒ SƠ CA TRỰC • B-12";
            metadata.text = found ? record.source + "     /     " + StyleLabel(record.style) : "TÍN HIỆU CHƯA THU HỒI     /     TẦNG 0" + selectedFloor;
            if (found)
                body.text = record.title.ToUpperInvariant() + "\n\n" + record.text + "\n\n— MANH MỐI TIẾP THEO —\n" + record.connection;
            else
                body.text = "Tệp này còn trống. Hãy tìm dấu vết phát sáng quanh các phòng đã dọn sạch.\n\nMỗi tầng có ba loại bằng chứng: dấu tích hiện trường, hồ sơ công ty và ghi âm ca trước. Các lời khai không khớp nhau; hãy đối chiếu chúng trước khi kết luận.";

            if (LoreCaseFile.FullCaseUnlocked)
                body.text += "\n\nKẾT LUẬN: Ca scavenger trước đã đưa DS-088 còn sống khỏi khu cách ly và nói dối để tránh đội thu hồi. DungeonCorp xóa tín hiệu cầu cứu, ghi khống lệnh tiêu hủy rồi đóng hồ sơ. Một bên cố cứu sinh vật bị nhốt; bên kia bảo vệ buổi phát và né trách nhiệm. Tín hiệu sau cửa dịch vụ vẫn chưa có lời giải.";

            pageLabel.text = (selectedPage + 1) + " / " + pages.Count + "   •   ĐÃ THU " + LoreCaseFile.FoundCount + "/" + LoreCaseFile.TotalCount;
            previousButton.interactable = pages.Count > 1;
            nextButton.interactable = pages.Count > 1;
            RefreshArchiveButton();
        }

        private static string StyleLabel(LoreEvidenceStyle style)
        {
            switch (style)
            {
                case LoreEvidenceStyle.CorporateRecord: return "HỒ SƠ DUNGEONCORP";
                case LoreEvidenceStyle.ShiftRecording: return "LỜI KHAI CA TRƯỚC";
                default: return "DẤU VẾT HIỆN TRƯỜNG";
            }
        }

        private void RefreshArchiveButton()
        {
            if (archiveLabel != null)
                archiveLabel.text = "HỒ SƠ " + LoreCaseFile.FoundCount + "/" + LoreCaseFile.TotalCount + "  •  O";
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = color,
                highlightedColor = Color.Lerp(color, Color.white, 0.16f),
                pressedColor = Color.Lerp(color, Color.black, 0.15f),
                selectedColor = color,
                disabledColor = new Color(color.r, color.g, color.b, 0.38f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };

            var text = MakeText(go.transform, "Label", label, 21, Color.white,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.raycastTarget = false;
            return button;
        }

        private static Text MakeText(Transform parent, string name, string value, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            return text;
        }

        private static void MakeStripe(Transform parent)
        {
            var go = new GameObject("CorpAccentStripe", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.97f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = CorpGreen;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
