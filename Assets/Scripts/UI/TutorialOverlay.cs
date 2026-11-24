using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.UI
{
    public class TutorialOverlay : MonoBehaviour
    {
        const string SeenPref = "dc.tutorialSeen";
        Text body;
        float age;

        public static void ShowIfNeeded()
        {
            if (PlayerPrefs.GetInt(SeenPref, 0) == 1) return;
            if (FindAnyObjectByType<TutorialOverlay>() != null) return;
            var go = new GameObject("TutorialOverlay");
            go.AddComponent<TutorialOverlay>().Build();
        }

        void Build()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) { Destroy(gameObject); return; }
            transform.SetParent(canvas.transform, false);

            var rect = gameObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 24f);
            rect.sizeDelta = new Vector2(960f, 168f);

            var image = gameObject.AddComponent<Image>();
            image.color = new Color(0.02f, 0.05f, 0.08f, 0.9f);
            image.raycastTarget = false;

            var textGo = new GameObject("Body", typeof(RectTransform));
            textGo.transform.SetParent(transform, false);
            var tr = textGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(20f, 10f);
            tr.offsetMax = new Vector2(-20f, -10f);
            body = textGo.AddComponent<Text>();
            var sample = canvas.GetComponentInChildren<Text>(true);
            body.font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            body.fontSize = 22;
            body.alignment = TextAnchor.MiddleCenter;
            body.color = Color.white;
            body.raycastTarget = false;
            bool lobby = SceneManager.GetActiveScene().name == "Lobby";
            body.text = lobby
                ? "SẢNH LAO CÔNG — TẬP ĐOÀN KAM (CƠ SỞ NGẦM)\nWASD di chuyển  •  F chọn nhân vật / vũ khí / cổng  •  Esc cài đặt\nBạn là Cleaner #404. Hãy trang bị vũ khí và bước vào cổng dịch chuyển để nhận ca làm việc. Space để đóng."
                : "CA LÀM VIỆC CHIẾN TRƯỜNG: VỪA SINH TỒN VỪA DỌN DẸP\nWASD di chuyển  •  Chuột ngắm  •  Click/J bắn/chém  •  Space lướt né đòn\nE dùng kỹ năng  •  Q đổi vũ khí  •  F tương tác rương/trạm  •  Esc tạm dừng\nDọn sạch 8 phòng quái & rác sinh học (tăng KPI), sau đó đánh sập CMS CORE! Space để đóng.";
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age < 0.8f) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Escape) || age > 16f)
                Dismiss();
        }

        void Dismiss()
        {
            PlayerPrefs.SetInt(SeenPref, 1);
            PlayerPrefs.Save();
            Destroy(gameObject);
        }
    }
}
