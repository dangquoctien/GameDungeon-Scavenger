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
                ? "WORKER LOBBY — KAM CORP (UNDERGROUND BASE)\nWASD move  •  F select role / gear / portal  •  Esc settings\nYou are Cleaner #404. Upgrade your gear and step into the portal to start your shift. Space to close."
                : "COMBAT SHIFT: SURVIVE & SCAVENGE\nWASD move  •  Shift sneak  •  J mine crystals  •  Space dash\n1/2/3 Scavenger skills  •  V switch target  •  Tab control KOL  •  F interact\nClear 8 rooms & collect crystals, then bring down CMS CORE! Space to close.";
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
