using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class PauseUI : MonoBehaviour
    {
        public Button resumeButton;
        public Button restartButton;
        public Button lobbyButton;
        public Button quitButton;
        public Slider sfxSlider;
        public Slider musicSlider;

        private void Awake()
        {
            EnsureExtraControls();
            ReviveMenuPanel.Attach(this);
            Bind(resumeButton, () => GameManager.Instance?.TogglePause());
            Bind(restartButton, () => GameManager.Instance?.RestartGame());
            Bind(lobbyButton, () => GameManager.Instance?.ReturnToLobby());
            Bind(quitButton, () => GameManager.Instance?.QuitGame());
            WireVolume(sfxSlider, SoundManager.EnsureExists().sfxVolume, v => SoundManager.Instance.SetSfxVolume(v));
            WireVolume(musicSlider, SoundManager.EnsureExists().musicVolume, v => SoundManager.Instance.SetMusicVolume(v));
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        void WireVolume(Slider slider, float value, UnityEngine.Events.UnityAction<float> onChange)
        {
            if (slider == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(onChange);
        }

        static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || button.onClick.GetPersistentEventCount() > 0) return;
            button.onClick.AddListener(action);
        }

        void EnsureExtraControls()
        {
            if (quitButton == null)
            {
                var existing = transform.Find("QuitGame");
                if (existing != null) quitButton = existing.GetComponent<Button>();
            }
            if (lobbyButton == null)
            {
                var existing = transform.Find("ReturnToLobby");
                if (existing != null) lobbyButton = existing.GetComponent<Button>();
                else lobbyButton = MakeButton("LobbyButton", "VỀ SẢNH", new Vector2(0f, -230f), new Color(0.15f, 0.25f, 0.36f));
            }
            if (sfxSlider == null) sfxSlider = MakeSlider("SfxSlider", "SFX", new Vector2(420f, 40f));
            if (musicSlider == null) musicSlider = MakeSlider("MusicSlider", "NHẠC", new Vector2(420f, -20f));
        }

        Button MakeButton(string name, string label, Vector2 pos, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(340f, 64f);
            rect.anchoredPosition = pos;
            go.GetComponent<Image>().color = color;
            var text = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(go.transform, false);
            var tr = text.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 26;
            text.color = Color.white;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return go.GetComponent<Button>();
        }

        Slider MakeSlider(string name, string label, Vector2 pos)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420f, 36f);
            rect.anchoredPosition = pos;

            var caption = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            caption.transform.SetParent(root.transform, false);
            var cr = caption.rectTransform;
            cr.anchorMin = new Vector2(0f, 0f);
            cr.anchorMax = new Vector2(0.28f, 1f);
            cr.offsetMin = cr.offsetMax = Vector2.zero;
            caption.text = label;
            caption.alignment = TextAnchor.MiddleLeft;
            caption.fontSize = 20;
            caption.color = Color.white;
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(root.transform, false);
            var sr = sliderGo.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.3f, 0.25f);
            sr.anchorMax = new Vector2(1f, 0.75f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sliderGo.transform, false);
            Stretch(bg.GetComponent<RectTransform>());
            bg.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.22f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), 6f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            fill.GetComponent<Image>().color = new Color(0.3f, 0.85f, 0.85f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>());
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 0f);
            handle.GetComponent<Image>().color = Color.white;

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        static void Stretch(RectTransform rect, float pad = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(pad, 0f);
            rect.offsetMax = new Vector2(-pad, 0f);
        }
    }
}
