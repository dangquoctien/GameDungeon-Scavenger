using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// Thanh công cụ hai chế độ:
    /// - Thợ Mỏ: ba ô kỹ năng (hồi máu, dây kéo, buff tốc chạy) + nút lướt dùng chung.
    /// - KOL/NPC: các nút tấn công, chiêu E, đổi vũ khí và thẻ vũ khí như cũ.
    /// Chuyển chế độ bằng fade để khi Tab đổi nhân vật giao diện không bị giật.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScavengerToolkitUI : MonoBehaviour
    {
        class SkillSlot
        {
            public Button Button;
            public Image Cooldown;
            public Text CooldownText;
            public Func<float> Remaining;
            public Func<float> CooldownLength;
        }

        CanvasGroup minerGroup;
        Text targetLabel;
        readonly SkillSlot[] slots = new SkillSlot[3];
        readonly List<CanvasGroup> npcGroups = new List<CanvasGroup>();
        bool minerMode;
        bool initialized;
        ScavengerSkills skills;

        public bool MinerMode => minerMode;
        public int SkillSlotCount => slots.Length;
        public float MinerAlpha => minerGroup != null ? minerGroup.alpha : 0f;

        public float NpcAlpha
        {
            get
            {
                float alpha = 0f;
                for (int i = 0; i < npcGroups.Count; i++)
                    if (npcGroups[i] != null) alpha = Mathf.Max(alpha, npcGroups[i].alpha);
                return alpha;
            }
        }

        public void Initialize(Transform canvas)
        {
            if (initialized) return;
            initialized = true;

            BuildMinerPanel(canvas);
            CollectNpcGroups();
            ApplyMode(IsMinerMode(), true);
        }

        void BuildMinerPanel(Transform canvas)
        {
            var rootObject = new GameObject("MinerToolkit", typeof(RectTransform), typeof(CanvasGroup));
            rootObject.transform.SetParent(canvas, false);
            var rootRect = rootObject.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            minerGroup = rootObject.GetComponent<CanvasGroup>();
            minerGroup.alpha = 0f;
            minerGroup.blocksRaycasts = false;
            minerGroup.interactable = false;

            var header = ScavengerUiTheme.Panel(rootObject.transform, "SkillHeader",
                new Vector2(300f, 54f), ScavengerUiTheme.PanelColor, ScavengerUiTheme.Border, 10f);
            var headerRect = header.rectTransform;
            headerRect.anchorMin = headerRect.anchorMax = new Vector2(1f, 0f);
            headerRect.pivot = new Vector2(0.5f, 0.5f);
            headerRect.anchoredPosition = new Vector2(-245f, 286f);

            var title = ScavengerUiTheme.Label(header.transform, "Title", "KỸ NĂNG THỢ MỎ", 14,
                ScavengerUiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(16f, -7f);
            titleRect.sizeDelta = new Vector2(270f, 22f);

            targetLabel = ScavengerUiTheme.Label(header.transform, "Target", "CHƯA CÓ KOL • V ĐỔI MỤC TIÊU", 11,
                ScavengerUiTheme.Muted, TextAnchor.MiddleLeft);
            var targetRect = targetLabel.rectTransform;
            targetRect.anchorMin = targetRect.anchorMax = new Vector2(0f, 0f);
            targetRect.pivot = new Vector2(0f, 0f);
            targetRect.anchoredPosition = new Vector2(16f, 6f);
            targetRect.sizeDelta = new Vector2(270f, 18f);

            BuildSlot(rootObject.transform, 0, "HỒI MÁU", "1", ScavengerUiTheme.HeartIcon,
                new Color(0.45f, 1f, 0.55f), new Vector2(-110f, 110f), 120f,
                () => skills != null && skills.TryHeal(),
                () => skills != null ? skills.HealReadyIn : 0f,
                () => skills != null ? skills.healCooldown : 1f);

            BuildSlot(rootObject.transform, 1, "DÂY KÉO", "2", ScavengerUiTheme.RopeIcon,
                ScavengerUiTheme.Blue, new Vector2(-238f, 178f), 98f,
                () => skills != null && skills.TryTether(),
                () => skills != null ? skills.TetherReadyIn : 0f,
                () => skills != null ? skills.tetherCooldown : 1f);

            BuildSlot(rootObject.transform, 2, "BUFF TỐC", "3", ScavengerUiTheme.BoltIcon,
                ScavengerUiTheme.Gold, new Vector2(-338f, 96f), 98f,
                () => skills != null && skills.TryBuff(),
                () => skills != null ? skills.BuffReadyIn : 0f,
                () => skills != null ? skills.buffCooldown : 1f);
        }

        void BuildSlot(Transform parent, int index, string label, string key, Sprite iconSprite, Color accent,
            Vector2 position, float size, Func<bool> activate, Func<float> remaining, Func<float> cooldownLength)
        {
            var panel = ScavengerUiTheme.Panel(parent, "Skill_" + key, new Vector2(size, size),
                ScavengerUiTheme.PanelSoft, ScavengerUiTheme.Border, 12f);
            var rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;

            panel.raycastTarget = true;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => { if (activate != null) activate(); });

            var icon = ScavengerUiTheme.Icon(panel.transform, "Icon", iconSprite,
                new Vector2(size * 0.42f, size * 0.42f), accent);
            ScavengerUiTheme.Place(icon, Vector2.zero, new Vector2(size * 0.42f, size * 0.42f));

            var cooldownObject = new GameObject("Cooldown", typeof(RectTransform), typeof(Image));
            cooldownObject.transform.SetParent(panel.transform, false);
            var cooldownRect = cooldownObject.GetComponent<RectTransform>();
            cooldownRect.anchorMin = Vector2.zero;
            cooldownRect.anchorMax = Vector2.one;
            cooldownRect.offsetMin = cooldownRect.offsetMax = Vector2.zero;
            var cooldown = cooldownObject.GetComponent<Image>();
            cooldown.sprite = ScavengerUiTheme.Rounded;
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = false;
            cooldown.color = new Color(0f, 0f, 0f, 0.72f);
            cooldown.raycastTarget = false;
            cooldown.fillAmount = 0f;

            var cooldownText = ScavengerUiTheme.Label(panel.transform, "CooldownText", string.Empty, 22,
                Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            ScavengerUiTheme.Place(cooldownText, Vector2.zero, new Vector2(60f, 30f));

            var keyText = ScavengerUiTheme.Label(panel.transform, "Key", key, 13,
                ScavengerUiTheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var keyRect = keyText.rectTransform;
            keyRect.anchorMin = keyRect.anchorMax = new Vector2(0.5f, 0f);
            keyRect.pivot = new Vector2(0.5f, 0f);
            keyRect.anchoredPosition = new Vector2(0f, 6f);
            keyRect.sizeDelta = new Vector2(30f, 18f);

            var nameLabel = ScavengerUiTheme.Label(panel.transform, "Name", label, 11,
                ScavengerUiTheme.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            var nameRect = nameLabel.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameRect.pivot = new Vector2(0.5f, 0.5f);
            nameRect.anchoredPosition = new Vector2(0f, -size * 0.5f - 10f);
            nameRect.sizeDelta = new Vector2(130f, 18f);

            slots[index] = new SkillSlot
            {
                Button = button,
                Cooldown = cooldown,
                CooldownText = cooldownText,
                Remaining = remaining,
                CooldownLength = cooldownLength
            };
        }

        void CollectNpcGroups()
        {
            AddGroup("AttackButton");
            AddGroup("SkillButton");
            AddGroup("SwitchWeaponButton");
            AddGroup("WeaponCard");
        }

        void AddGroup(string objectName)
        {
            var target = GameObject.Find(objectName);
            if (target == null) return;
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();
            npcGroups.Add(group);
        }

        static bool IsMinerMode()
        {
            var manager = CompanionControlManager.Instance;
            var main = PlayerStats.Instance;
            var controlled = manager != null ? manager.ControlledController : null;
            if (controlled == null && main != null) controlled = main.GetComponent<PlayerController>();
            if (controlled == null) return false;

            var stats = controlled.GetComponent<PlayerStats>();
            if (stats != null && stats.isCompanion) return false;

            var loadout = controlled.GetComponent<CharacterLoadout>();
            return loadout == null || MinerAppearance.IsMiner(loadout.character);
        }

        void ApplyMode(bool miner, bool instant)
        {
            minerMode = miner;
            if (instant)
            {
                if (minerGroup != null)
                {
                    minerGroup.alpha = miner ? 1f : 0f;
                    minerGroup.blocksRaycasts = miner;
                    minerGroup.interactable = miner;
                }
                for (int i = 0; i < npcGroups.Count; i++)
                {
                    if (npcGroups[i] == null) continue;
                    npcGroups[i].alpha = miner ? 0f : 1f;
                    npcGroups[i].blocksRaycasts = !miner;
                    npcGroups[i].interactable = !miner;
                }
            }
        }

        void Update()
        {
            if (!initialized) return;
            if (skills == null)
            {
                var main = PlayerStats.Instance;
                if (main != null) skills = main.GetComponent<ScavengerSkills>();
            }

            bool wanted = IsMinerMode();
            if (wanted != minerMode) minerMode = wanted;

            float step = Time.unscaledDeltaTime * 9f;
            float minerTarget = minerMode ? 1f : 0f;
            if (minerGroup != null)
            {
                minerGroup.alpha = Mathf.MoveTowards(minerGroup.alpha, minerTarget, step);
                minerGroup.blocksRaycasts = minerGroup.alpha > 0.5f;
                minerGroup.interactable = minerGroup.alpha > 0.9f;
            }
            for (int i = 0; i < npcGroups.Count; i++)
            {
                var group = npcGroups[i];
                if (group == null) continue;
                group.alpha = Mathf.MoveTowards(group.alpha, 1f - minerTarget, step);
                group.blocksRaycasts = group.alpha > 0.5f;
                group.interactable = group.alpha > 0.9f;
            }

            UpdateTarget();
            UpdateSlots();
        }

        void UpdateTarget()
        {
            if (targetLabel == null) return;
            var ally = skills != null ? skills.DesignatedAlly : null;
            if (ally != null)
            {
                targetLabel.text = "ĐỒNG ĐỘI: " + ally.gameObject.name.Replace("Ally_", "").ToUpperInvariant();
                targetLabel.color = ScavengerUiTheme.Blue;
            }
            else
            {
                targetLabel.text = "CHƯA CÓ KOL • V ĐỔI MỤC TIÊU";
                targetLabel.color = ScavengerUiTheme.Muted;
            }
        }

        void UpdateSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.Button == null) continue;
                float remaining = slot.Remaining != null ? Mathf.Max(0f, slot.Remaining()) : 0f;
                float total = slot.CooldownLength != null ? Mathf.Max(0.01f, slot.CooldownLength()) : 1f;
                if (slot.Cooldown != null)
                {
                    slot.Cooldown.fillAmount = Mathf.Clamp01(remaining / total);
                    slot.Cooldown.enabled = remaining > 0.01f;
                }
                if (slot.CooldownText != null)
                    slot.CooldownText.text = remaining > 0.05f ? Mathf.CeilToInt(remaining).ToString() : string.Empty;
                slot.Button.interactable = remaining <= 0.01f;
            }
        }
    }
}
