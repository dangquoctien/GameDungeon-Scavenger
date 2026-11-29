using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// Dấu chấm than nhấp nháy trên đầu KOL khi máu gần cạn,
    /// để người chơi biết nên hồi máu hoặc kéo họ ra khỏi vòng chiến.
    /// </summary>
    [DisallowMultipleComponent]
    public class CompanionAlertMarker : MonoBehaviour
    {
        [Range(0.05f, 0.95f)] public float healthRatioThreshold = 0.35f;
        public float heightOffset = 1.0f;

        PlayerStats stats;
        Canvas canvas;
        Text label;
        float nextBlink;
        bool visible;

        public static void Ensure(GameObject target)
        {
            if (target == null) return;
            if (target.GetComponent<CompanionAlertMarker>() != null) return;
            target.AddComponent<CompanionAlertMarker>();
        }

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            Build();
        }

        void Build()
        {
            var canvasObject = new GameObject("AlertMarker", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            canvasObject.transform.localScale = Vector3.one * 0.01f;

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 40;

            var rect = canvasObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(80f, 80f);

            var textObject = new GameObject("Bang", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(canvasObject.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 64;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.32f, 0.28f);
            label.text = "!";
            label.raycastTarget = false;

            canvasObject.SetActive(false);
        }

        void Update()
        {
            if (stats == null || canvas == null) return;

            bool shouldShow = stats.currentHealth > 0f && stats.maxHealth > 0f &&
                              stats.currentHealth / stats.maxHealth <= healthRatioThreshold;

            if (!shouldShow)
            {
                if (visible)
                {
                    visible = false;
                    canvas.gameObject.SetActive(false);
                }
                return;
            }

            if (!visible)
            {
                visible = true;
                canvas.gameObject.SetActive(true);
                canvas.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            }

            if (Time.unscaledTime >= nextBlink)
            {
                nextBlink = Time.unscaledTime + 0.28f;
                label.enabled = !label.enabled;
            }
        }
    }
}
