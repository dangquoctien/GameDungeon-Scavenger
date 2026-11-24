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
            if(skill==null)skill=FindFirstObjectByType<CharacterSkill>();
            button=GetComponent<UnityEngine.UI.Button>();button.onClick.AddListener(Activate);
        }
        private void Activate() {skill?.TryActivate();}
        private void Update()
        {
            if(skill==null)return;
            if(cooldownFill!=null)cooldownFill.fillAmount=skill.CooldownRemaining/Mathf.Max(0.01f,skill.skillCooldown);
            if(label!=null)label.text=skill.ActiveRemaining>0 ? "ACTIVE" : skill.CooldownRemaining>0 ? Mathf.CeilToInt(skill.CooldownRemaining).ToString() : "SKILL\n[E]";
            if(button!=null)button.interactable=skill.CooldownRemaining<=0&&skill.ActiveRemaining<=0;
        }
        private void OnDestroy(){if(button!=null)button.onClick.RemoveListener(Activate);}
    }
}
