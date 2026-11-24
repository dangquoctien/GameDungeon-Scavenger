using UnityEngine;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public class CharacterSkillButton : MonoBehaviour
    {
        public CharacterSkill skill;
        public UnityEngine.UI.Image cooldownFill;
        public UnityEngine.UI.Text label;
        private UnityEngine.UI.Button button;

        private void Start()
        {
            if (skill == null) skill = FindFirstObjectByType<CharacterSkill>();
            button = GetComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(Activate);
        }

        private CharacterSkill CurrentSkill()
        {
            if (CompanionControlManager.Instance != null && CompanionControlManager.Instance.ControlledSkill != null)
                return CompanionControlManager.Instance.ControlledSkill;
            return skill != null ? skill : FindFirstObjectByType<CharacterSkill>();
        }

        private void Activate() { CurrentSkill()?.TryActivate(); }

        private void Update()
        {
            skill = CurrentSkill();
            if (skill == null) return;

            if (cooldownFill != null)
            {
                cooldownFill.fillAmount = skill.CooldownRemaining / Mathf.Max(0.01f, skill.skillCooldown);
            }

            if (label != null)
            {
                if (skill.ActiveRemaining > 0f)
                {
                    label.text = "ACTIVE";
                    label.fontSize = 14;
                    label.fontStyle = FontStyle.Bold;
                    label.color = new Color(0.35f, 1f, 0.55f, 1f);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.sizeDelta = Vector2.zero;
                    label.rectTransform.anchoredPosition = Vector2.zero;
                    label.alignment = TextAnchor.MiddleCenter;
                }
                else if (skill.CooldownRemaining > 0f)
                {
                    label.text = Mathf.CeilToInt(skill.CooldownRemaining).ToString();
                    label.fontSize = 28;
                    label.fontStyle = FontStyle.Bold;
                    label.color = Color.white;
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.sizeDelta = Vector2.zero;
                    label.rectTransform.anchoredPosition = Vector2.zero;
                    label.alignment = TextAnchor.MiddleCenter;
                }
                else
                {
                    label.text = "E";
                    label.fontSize = 13;
                    label.fontStyle = FontStyle.Bold;
                    label.color = new Color(1f, 0.9f, 0.45f, 0.95f);
                    label.rectTransform.anchorMin = new Vector2(0f, 0f);
                    label.rectTransform.anchorMax = new Vector2(1f, 0.35f);
                    label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    label.rectTransform.anchoredPosition = new Vector2(0f, 12f);
                    label.rectTransform.sizeDelta = Vector2.zero;
                    label.alignment = TextAnchor.MiddleCenter;
                }
            }

            if (button != null)
            {
                button.interactable = skill.CooldownRemaining <= 0f && skill.ActiveRemaining <= 0f;
            }
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Activate);
        }
    }
}
