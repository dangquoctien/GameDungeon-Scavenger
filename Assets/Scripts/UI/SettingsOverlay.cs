using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class SettingsOverlay : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void InitOnLoad()
        {
            IsOpen = false;
        }

        Slider sfxSlider;
        Slider musicSlider;
        bool pauseTime;
        float age;

        public static SettingsOverlay Show(bool pauseTime)
        {
            var existing = FindAnyObjectByType<SettingsOverlay>();
            if (existing != null)
            {
                existing.Close();
                return null;
            }

            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;

            var go = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(Image), typeof(SettingsOverlay));
            go.transform.SetParent(canvas.transform, false);
            var overlay = go.GetComponent<SettingsOverlay>();
            overlay.pauseTime = pauseTime;
            overlay.Build();
            return overlay;
        }

        void Build()
        {
            IsOpen = true;
            if (pauseTime) Time.timeScale = 0f;

            var rect = GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var panel = MakePanel();
            panel.transform.SetParent(transform, false);
            MakeLabel(panel.transform, "SETTINGS", new Vector2(0f, 110f), 32);
            sfxSlider = MakeSlider(panel.transform, "SFX", new Vector2(0f, 30f), SoundManager.EnsureExists().sfxVolume);
            musicSlider = MakeSlider(panel.transform, "MUSIC", new Vector2(0f, -30f), SoundManager.Instance.musicVolume);
            sfxSlider.onValueChanged.AddListener(v => SoundManager.Instance.SetSfxVolume(v));
            musicSlider.onValueChanged.AddListener(v => SoundManager.Instance.SetMusicVolume(v));

            var close = MakeButton(panel.transform, "CLOSE  (Esc)", new Vector2(0f, -110f), new Color(0.15f, 0.32f, 0.38f));
            close.onClick.AddListener(Close);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age > 0.1f && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Close()
        {
            IsOpen = false;
            if (pauseTime) Time.timeScale = 1f;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
        }

        static GameObject MakePanel()
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520f, 320f);
            go.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.12f, 0.96f);
            return go;
        }

        static void MakeLabel(Transform parent, string text, Vector2 pos, int size)
        {
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(480f, 48f);
            rect.anchoredPosition = pos;
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = size;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Slider MakeSlider(Transform parent, string caption, Vector2 pos, float value)
        {
            var root = new GameObject(caption, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(440f, 40f);
            rect.anchoredPosition = pos;

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(root.transform, false);
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 0f);
            lr.anchorMax = new Vector2(0.28f, 1f);
            lr.offsetMin = lr.offsetMax = Vector2.zero;
            label.text = caption;
            label.alignment = TextAnchor.MiddleLeft;
            label.fontSize = 22;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(root.transform, false);
            var sr = sliderGo.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.3f, 0.2f);
            sr.anchorMax = new Vector2(1f, 0.8f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;

            ChildImage(sliderGo.transform, "Background", new Color(0.12f, 0.16f, 0.22f));
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), 8f);
            var fill = ChildImage(fillArea.transform, "Fill", new Color(0.3f, 0.85f, 0.85f));
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>());
            var handle = ChildImage(handleArea.transform, "Handle", Color.white);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 0f);

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            return slider;
        }

        static Button MakeButton(Transform parent, string text, Vector2 pos, Color color)
        {
            var go = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(280f, 56f);
            rect.anchoredPosition = pos;
            go.GetComponent<Image>().color = color;
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(go.transform, false);
            Stretch(label.rectTransform);
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 22;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return go.GetComponent<Button>();
        }

        static GameObject ChildImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            go.GetComponent<Image>().color = color;
            return go;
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
