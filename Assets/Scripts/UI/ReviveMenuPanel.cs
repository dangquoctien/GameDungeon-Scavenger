using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// Bảng KOL trong menu ESC: chân dung, máu, trạng thái và nút hồi sinh.
    /// Tiền hồi sinh lấy từ ví tinh thể tích lũy dùng chung giữa các ca.
    /// </summary>
    [DisallowMultipleComponent]
    public class ReviveMenuPanel : MonoBehaviour
    {
        const float RowHeight = 104f;

        readonly List<Graphic> blinkTargets = new List<Graphic>();
        RectTransform content;
        Text bankLabel;
        CompanionRoster roster;
        float nextBankRefresh;

        public static ReviveMenuPanel Attach(PauseUI owner)
        {
            if (owner == null) return null;
            var existing = owner.GetComponentInChildren<ReviveMenuPanel>(true);
            if (existing != null) return existing;
            var go = new GameObject("ReviveMenuPanel", typeof(RectTransform));
            go.transform.SetParent(owner.transform, false);
            return go.AddComponent<ReviveMenuPanel>();
        }

        void Awake()
        {
            Build();
        }

        void OnEnable()
        {
            roster = CompanionRoster.Ensure();
            if (roster != null) roster.Changed += Rebuild;
            Rebuild();
        }

        void OnDisable()
        {
            if (roster != null) roster.Changed -= Rebuild;
        }

        void Build()
        {
            var rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(470f, 480f);
            rect.anchoredPosition = new Vector2(-420f, 0f);

            var border = gameObject.AddComponent<Image>();
            border.sprite = ScavengerUiTheme.Rounded;
            border.type = Image.Type.Sliced;
            border.color = ScavengerUiTheme.Border;
            border.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            var fillImage = fill.GetComponent<Image>();
            fillImage.sprite = ScavengerUiTheme.Rounded;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = ScavengerUiTheme.PanelColor;
            fillImage.raycastTarget = false;

            var title = ScavengerUiTheme.Label(transform, "Title", "ĐỘI HÌNH KOL", 22,
                ScavengerUiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(-24f, 34f);
            titleRect.anchoredPosition = new Vector2(0f, -12f);

            bankLabel = ScavengerUiTheme.Label(transform, "Bank", "TINH THỂ: 0", 14,
                ScavengerUiTheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var bankRect = bankLabel.rectTransform;
            bankRect.anchorMin = new Vector2(0f, 1f);
            bankRect.anchorMax = new Vector2(1f, 1f);
            bankRect.pivot = new Vector2(0.5f, 1f);
            bankRect.sizeDelta = new Vector2(-24f, 22f);
            bankRect.anchoredPosition = new Vector2(0f, -46f);

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(transform, false);
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 1f);
            content.offsetMin = new Vector2(14f, 52f);
            content.offsetMax = new Vector2(-14f, -78f);

            var hint = ScavengerUiTheme.Label(transform, "Hint",
                "Hồi sinh bằng tinh thể tích lũy. KOL gục sẽ nằm lại chờ bạn quay về.",
                13, ScavengerUiTheme.Muted, TextAnchor.MiddleCenter);
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.sizeDelta = new Vector2(-24f, 34f);
            hintRect.anchoredPosition = new Vector2(0f, 8f);
        }

        void Rebuild()
        {
            if (content == null) return;
            blinkTargets.Clear();

            for (int i = content.childCount - 1; i >= 0; i--)
                Destroy(content.GetChild(i).gameObject);

            var entries = roster != null ? roster.Entries : null;
            int count = entries != null ? entries.Count : 0;

            if (count == 0)
            {
                var empty = ScavengerUiTheme.Label(content, "Empty",
                    "CHƯA THUÊ KOL NÀO.\nMỞ RƯƠNG Ở PHÒNG XUẤT PHÁT ĐỂ NHẬN 1 KOL MIỄN PHÍ.",
                    15, ScavengerUiTheme.Muted, TextAnchor.MiddleCenter);
                var emptyRect = empty.rectTransform;
                emptyRect.anchorMin = Vector2.zero;
                emptyRect.anchorMax = Vector2.one;
                emptyRect.offsetMin = emptyRect.offsetMax = Vector2.zero;
            }

            for (int i = 0; i < count; i++)
                BuildRow(entries[i], i);

            UpdateBank();
        }

        void BuildRow(CompanionRoster.Entry entry, int index)
        {
            if (entry == null || entry.stats == null) return;

            var row = ScavengerUiTheme.Panel(content, "Row" + index, new Vector2(0f, RowHeight - 8f),
                entry.downed ? new Color(0.12f, 0.10f, 0.11f, 0.96f) : new Color(0.07f, 0.14f, 0.13f, 0.96f),
                entry.downed ? ScavengerUiTheme.DangerDark : ScavengerUiTheme.BorderSoft, 10f);
            var rowRect = row.rectTransform;
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, RowHeight - 8f);
            rowRect.anchoredPosition = new Vector2(0f, -index * RowHeight);

            var renderer = entry.stats.GetComponent<SpriteRenderer>();
            var portraitSprite = renderer != null ? renderer.sprite : null;
            var portrait = ScavengerUiTheme.Icon(row.transform, "Portrait",
                portraitSprite != null ? portraitSprite : ScavengerUiTheme.HelmetIcon,
                new Vector2(58f, 58f), entry.downed ? new Color(0.5f, 0.5f, 0.55f) : Color.white);
            ScavengerUiTheme.Place(portrait, new Vector2(-180f, 4f), new Vector2(58f, 58f));

            var name = ScavengerUiTheme.Label(row.transform, "Name", entry.displayName, 17,
                entry.downed ? new Color(0.62f, 0.62f, 0.66f) : ScavengerUiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var nameRect = name.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0f, 1f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = new Vector2(58f, -10f);
            nameRect.sizeDelta = new Vector2(180f, 22f);

            var hpBar = ScavengerUiTheme.Bar(row.transform, "Hp", new Vector2(170f, 9f),
                new Color(0.02f, 0.04f, 0.05f, 1f),
                entry.downed ? ScavengerUiTheme.Danger : ScavengerUiTheme.Accent, false, out var hpFill, 5f);
            var hpRect = hpBar.rectTransform;
            hpRect.anchorMin = hpRect.anchorMax = new Vector2(0f, 1f);
            hpRect.pivot = new Vector2(0f, 1f);
            hpRect.anchoredPosition = new Vector2(58f, -38f);
            hpRect.sizeDelta = new Vector2(170f, 9f);
            float maxHp = Mathf.Max(1f, entry.stats.maxHealth);
            hpFill.fillAmount = Mathf.Clamp01(entry.stats.currentHealth / maxHp);

            string statusText = entry.downed
                ? $"GỤC NGÃ  •  HỒI SINH {entry.RevivePrice}"
                : $"SẴN SÀNG  •  MÁU {Mathf.CeilToInt(entry.stats.currentHealth)}/{Mathf.CeilToInt(entry.stats.maxHealth)}";
            var status = ScavengerUiTheme.Label(row.transform, "Status", statusText, 12,
                entry.downed ? ScavengerUiTheme.Danger : ScavengerUiTheme.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var statusRect = status.rectTransform;
            statusRect.anchorMin = statusRect.anchorMax = new Vector2(0f, 0f);
            statusRect.pivot = new Vector2(0f, 0f);
            statusRect.anchoredPosition = new Vector2(58f, 9f);
            statusRect.sizeDelta = new Vector2(200f, 20f);

            if (!entry.downed)
            {
                var ready = ScavengerUiTheme.Label(row.transform, "Ready", "TRỰC CHIẾN", 13,
                    ScavengerUiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                ScavengerUiTheme.Place(ready, new Vector2(150f, 0f), new Vector2(120f, 24f));
                return;
            }

            blinkTargets.Add(name);
            blinkTargets.Add(status);

            int bank = PlayerStats.Instance != null ? PlayerStats.Instance.coins : RunSession.CrystalBank;
            bool affordable = bank >= entry.RevivePrice;
            var button = ScavengerUiTheme.Button(row.transform, "HỒI SINH", new Vector2(124f, 54f),
                affordable ? ScavengerUiTheme.AccentDark : ScavengerUiTheme.DangerDark,
                affordable ? ScavengerUiTheme.Text : new Color(1f, 0.72f, 0.68f),
                () => { if (roster != null && roster.TryRevive(entry)) Rebuild(); }, 15);
            button.name = "Revive";
            var buttonLabel = button.GetComponentInChildren<Text>();
            if (buttonLabel != null)
            {
                var labelRect = buttonLabel.rectTransform;
                labelRect.anchorMin = new Vector2(0f, 0.4f);
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            }
            var buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 0.5f);
            buttonRect.pivot = new Vector2(1f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(-12f, 0f);
            buttonRect.sizeDelta = new Vector2(124f, 54f);
            button.interactable = affordable;

            var price = ScavengerUiTheme.Label(button.transform, "Price",
                $"{entry.RevivePrice} TINH THỂ", 11,
                affordable ? ScavengerUiTheme.Gold : new Color(1f, 0.62f, 0.55f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var priceRect = price.rectTransform;
            priceRect.anchorMin = new Vector2(0f, 0f);
            priceRect.anchorMax = new Vector2(1f, 0.42f);
            priceRect.offsetMin = priceRect.offsetMax = Vector2.zero;
        }

        void UpdateBank()
        {
            if (bankLabel == null) return;
            int bank = PlayerStats.Instance != null ? PlayerStats.Instance.coins : RunSession.CrystalBank;
            bankLabel.text = $"TINH THỂ: {bank}";
            bankLabel.color = bank > 0 ? ScavengerUiTheme.Gold : ScavengerUiTheme.Muted;
        }

        void Update()
        {
            if (Time.unscaledTime >= nextBankRefresh)
            {
                nextBankRefresh = Time.unscaledTime + 0.25f;
                UpdateBank();
            }

            if (blinkTargets.Count == 0) return;
            float t = Mathf.PingPong(Time.unscaledTime * 2.2f, 1f);
            for (int i = 0; i < blinkTargets.Count; i++)
            {
                var graphic = blinkTargets[i];
                if (graphic == null) continue;
                var color = graphic.color;
                color.a = Mathf.Lerp(0.4f, 1f, t);
                graphic.color = color;
            }
        }
    }
}
