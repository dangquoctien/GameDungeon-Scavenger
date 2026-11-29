using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// HUD riêng của thợ mỏ: thẻ sức bền + số tinh thể ở góc trái dưới,
    /// và thanh ồn dọc nổi cạnh mỏ đang đào. Tự dựng bằng code, không phụ thuộc prefab HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScavengerHud : MonoBehaviour
    {
        static ScavengerHud instance;

        public static ScavengerHud Ensure()
        {
            if (instance != null) return instance;
            var existing = FindFirstObjectByType<ScavengerHud>();
            if (existing != null) { instance = existing; return instance; }
            var go = new GameObject("ScavengerHud");
            instance = go.AddComponent<ScavengerHud>();
            return instance;
        }

        Canvas canvas;
        RectTransform noiseGroup;
        Image noiseFill;
        Image noiseBorder;
        Text noiseLabel;
        Text noisePercent;

        RectTransform staminaGroup;
        Image staminaFill;
        Image staminaBorder;
        Text staminaTitle;
        Text staminaValue;
        Text staminaHint;

        Image crystalCard;
        Text crystalText;

        Transform anchor;
        Vector3 anchorOffset;
        float stamina01 = 1f;
        bool exhausted;

        public bool NoiseVisible => noiseGroup != null && noiseGroup.gameObject.activeSelf;
        public Image NoiseFill => noiseFill;
        public string StaminaTitleText => staminaTitle != null ? staminaTitle.text : string.Empty;
        public bool StaminaVisible => staminaBorder != null && staminaBorder.gameObject.activeSelf;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Build();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Build()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildStaminaCard(canvasObject.transform);
            BuildCrystalCard(canvasObject.transform);
            BuildNoiseMeter(canvasObject.transform);

            var toolkit = canvasObject.AddComponent<ScavengerToolkitUI>();
            toolkit.Initialize(canvasObject.transform);

            noiseGroup.gameObject.SetActive(false);
        }

        void BuildStaminaCard(Transform parent)
        {
            staminaBorder = ScavengerUiTheme.Panel(parent, "StaminaCard", new Vector2(370f, 104f),
                ScavengerUiTheme.PanelColor, ScavengerUiTheme.Border, 12f);
            staminaGroup = staminaBorder.rectTransform;
            staminaGroup.anchorMin = staminaGroup.anchorMax = new Vector2(0f, 0f);
            staminaGroup.pivot = new Vector2(0f, 0f);
            staminaGroup.anchoredPosition = new Vector2(26f, 24f);

            var icon = ScavengerUiTheme.Icon(staminaGroup, "Helmet", ScavengerUiTheme.HelmetIcon,
                new Vector2(50f, 50f), ScavengerUiTheme.Gold);
            ScavengerUiTheme.Place(icon, new Vector2(-146f, 0f), new Vector2(50f, 50f));

            staminaTitle = ScavengerUiTheme.Label(staminaGroup, "Title", "STAMINA", 17,
                ScavengerUiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            var titleRect = staminaTitle.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(76f, -12f);
            titleRect.sizeDelta = new Vector2(220f, 24f);

            staminaValue = ScavengerUiTheme.Label(staminaGroup, "Value", "100%", 15,
                ScavengerUiTheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            var valueRect = staminaValue.rectTransform;
            valueRect.anchorMin = valueRect.anchorMax = new Vector2(1f, 1f);
            valueRect.pivot = new Vector2(1f, 1f);
            valueRect.anchoredPosition = new Vector2(-16f, -12f);
            valueRect.sizeDelta = new Vector2(84f, 24f);

            var bar = ScavengerUiTheme.Bar(staminaGroup, "StaminaBar", new Vector2(256f, 18f),
                new Color(0.02f, 0.04f, 0.06f, 1f), ScavengerUiTheme.Accent, false, out staminaFill, 7f);
            var barRect = bar.rectTransform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(76f, -42f);
            barRect.sizeDelta = new Vector2(256f, 18f);

            staminaHint = ScavengerUiTheme.Label(staminaGroup, "Hint", "SHIFT • SNEAK", 12,
                ScavengerUiTheme.Muted, TextAnchor.MiddleLeft);
            var hintRect = staminaHint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(0f, 0f);
            hintRect.pivot = new Vector2(0f, 0f);
            hintRect.anchoredPosition = new Vector2(76f, 12f);
            hintRect.sizeDelta = new Vector2(250f, 18f);
        }

        void BuildCrystalCard(Transform parent)
        {
            crystalCard = ScavengerUiTheme.Panel(parent, "CrystalCard", new Vector2(190f, 46f),
                new Color(0.05f, 0.09f, 0.12f, 0.92f), ScavengerUiTheme.BorderSoft, 9f);
            var rect = crystalCard.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(26f, 140f);

            var gem = ScavengerUiTheme.Icon(crystalCard.transform, "Gem", ScavengerUiTheme.GemIcon,
                new Vector2(22f, 22f), ScavengerUiTheme.Blue);
            ScavengerUiTheme.Place(gem, new Vector2(-72f, 0f), new Vector2(22f, 22f));

            crystalText = ScavengerUiTheme.Label(crystalCard.transform, "Crystals", "CRYSTALS  0", 15,
                ScavengerUiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            var textRect = crystalText.rectTransform;
            textRect.anchorMin = textRect.anchorMax = new Vector2(0f, 0.5f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.anchoredPosition = new Vector2(48f, 0f);
            textRect.sizeDelta = new Vector2(130f, 24f);
        }

        void BuildNoiseMeter(Transform parent)
        {
            noiseBorder = ScavengerUiTheme.Panel(parent, "NoiseMeter", new Vector2(62f, 214f),
                new Color(0.03f, 0.05f, 0.07f, 0.94f), ScavengerUiTheme.Border, 10f);
            noiseGroup = noiseBorder.rectTransform;
            noiseGroup.anchorMin = noiseGroup.anchorMax = new Vector2(0.5f, 0.5f);
            noiseGroup.pivot = new Vector2(0.5f, 0f);

            noiseLabel = ScavengerUiTheme.Label(noiseGroup, "Title", "NOISE", 14,
                ScavengerUiTheme.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRect = noiseLabel.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -8f);
            titleRect.sizeDelta = new Vector2(54f, 20f);

            var bar = ScavengerUiTheme.Bar(noiseGroup, "NoiseBar", new Vector2(20f, 138f),
                new Color(0.01f, 0.02f, 0.03f, 1f), ScavengerUiTheme.Accent, true, out noiseFill, 7f);
            var barRect = bar.rectTransform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.anchoredPosition = new Vector2(0f, -4f);
            barRect.sizeDelta = new Vector2(20f, 138f);

            var threshold = new GameObject("Threshold", typeof(RectTransform), typeof(Image));
            threshold.transform.SetParent(noiseGroup, false);
            var thresholdRect = threshold.GetComponent<RectTransform>();
            thresholdRect.anchorMin = thresholdRect.anchorMax = new Vector2(0.5f, 0.5f);
            thresholdRect.pivot = new Vector2(0.5f, 0.5f);
            thresholdRect.sizeDelta = new Vector2(34f, 2f);
            thresholdRect.anchoredPosition = new Vector2(0f, 43f);
            var thresholdImage = threshold.GetComponent<Image>();
            thresholdImage.color = new Color(1f, 0.78f, 0.3f, 0.9f);
            thresholdImage.raycastTarget = false;

            noisePercent = ScavengerUiTheme.Label(noiseGroup, "Percent", "0%", 12,
                ScavengerUiTheme.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            var percentRect = noisePercent.rectTransform;
            percentRect.anchorMin = percentRect.anchorMax = new Vector2(0.5f, 0f);
            percentRect.pivot = new Vector2(0.5f, 0f);
            percentRect.anchoredPosition = new Vector2(0f, 10f);
            percentRect.sizeDelta = new Vector2(54f, 18f);
        }

        public void SetNoiseAnchor(Transform target, Vector3 offset)
        {
            anchor = target;
            anchorOffset = offset;
        }

        public void ClearNoiseAnchor()
        {
            anchor = null;
            if (noiseGroup != null) noiseGroup.gameObject.SetActive(false);
        }

        public void SetStamina(float value01, bool isExhausted)
        {
            stamina01 = Mathf.Clamp01(value01);
            exhausted = isExhausted;
        }

        static bool IsMinerMain()
        {
            var main = PlayerStats.Instance;
            if (main == null || main.isCompanion) return false;
            var loadout = main.GetComponent<CharacterLoadout>();
            return loadout == null || MinerAppearance.IsMiner(loadout.character);
        }

        void LateUpdate()
        {
            bool show = !RunSession.InLobby;
            if (canvas != null && canvas.enabled != show) canvas.enabled = show;
            if (!show) return;

            bool miner = IsMinerMain();
            if (staminaBorder != null && staminaBorder.gameObject.activeSelf != miner)
                staminaBorder.gameObject.SetActive(miner);

            UpdateNoiseBar();
            UpdateStaminaBar();
            UpdateCrystalCounter();
        }

        void UpdateNoiseBar()
        {
            if (noiseGroup == null) return;
            if (anchor == null)
            {
                if (noiseGroup.gameObject.activeSelf) noiseGroup.gameObject.SetActive(false);
                return;
            }

            var camera = Camera.main;
            if (camera == null) { noiseGroup.gameObject.SetActive(false); return; }

            Vector3 screenPoint = camera.WorldToScreenPoint(anchor.position + anchorOffset);
            if (screenPoint.z < 0f)
            {
                noiseGroup.gameObject.SetActive(false);
                return;
            }

            if (!noiseGroup.gameObject.activeSelf) noiseGroup.gameObject.SetActive(true);
            var parentCanvas = noiseGroup.GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                var rectTransform = parentCanvas.transform as RectTransform;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out local);
                noiseGroup.anchoredPosition = local + new Vector2(0f, 24f);
            }

            float level = Mathf.Clamp01(NoiseMeter.Level);
            bool alarming = level >= NoiseMeter.Threshold;
            noiseFill.fillAmount = level;
            noiseFill.color = alarming
                ? Color.Lerp(ScavengerUiTheme.Danger, new Color(1f, 0.78f, 0.3f), Mathf.PingPong(Time.unscaledTime * 3f, 1f))
                : Color.Lerp(ScavengerUiTheme.Accent, ScavengerUiTheme.Gold,
                    level / Mathf.Max(0.01f, NoiseMeter.Threshold));

            if (noisePercent != null) noisePercent.text = $"{Mathf.RoundToInt(level * 100f)}%";
            if (noiseLabel != null)
                noiseLabel.color = alarming
                    ? Color.Lerp(ScavengerUiTheme.Danger, ScavengerUiTheme.Gold, Mathf.PingPong(Time.unscaledTime * 4f, 1f))
                    : ScavengerUiTheme.Muted;
            if (noiseBorder != null)
                noiseBorder.color = alarming
                    ? Color.Lerp(ScavengerUiTheme.Danger, ScavengerUiTheme.Border, Mathf.PingPong(Time.unscaledTime * 3f, 1f))
                    : ScavengerUiTheme.Border;
        }

        void UpdateStaminaBar()
        {
            if (staminaFill == null) return;
            staminaFill.fillAmount = stamina01;

            if (exhausted)
            {
                float blink = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
                staminaFill.color = Color.Lerp(ScavengerUiTheme.Danger, ScavengerUiTheme.Gold, blink);
                staminaTitle.color = Color.Lerp(ScavengerUiTheme.Danger, ScavengerUiTheme.Gold, blink);
                staminaTitle.text = "EXHAUSTED";
                staminaHint.text = "STAND STILL TO RECOVER";
                staminaHint.color = Color.Lerp(ScavengerUiTheme.Danger, ScavengerUiTheme.Muted, blink);
            }
            else
            {
                staminaFill.color = stamina01 < 0.3f
                    ? new Color(1f, 0.62f, 0.26f, 1f)
                    : ScavengerUiTheme.Accent;
                staminaTitle.color = ScavengerUiTheme.Accent;
                staminaTitle.text = "STAMINA";
                staminaHint.text = "SHIFT • SNEAK   •   SPRINT COSTS STAMINA";
                staminaHint.color = ScavengerUiTheme.Muted;
            }

            if (staminaValue != null) staminaValue.text = $"{Mathf.RoundToInt(stamina01 * 100f)}%";
            if (staminaBorder != null)
                staminaBorder.color = exhausted ? ScavengerUiTheme.Danger : ScavengerUiTheme.Border;
        }

        void UpdateCrystalCounter()
        {
            if (crystalText == null) return;
            var main = PlayerStats.Instance;
            int crystals = main != null ? main.coins : RunSession.CrystalBank;
            crystalText.text = $"CRYSTALS  {crystals}";
            if (crystalCard != null)
                crystalCard.color = crystals > 0 ? ScavengerUiTheme.Border : ScavengerUiTheme.BorderSoft;
        }
    }
}
