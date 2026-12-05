using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Soul Knight Stats UI")]
        public Image healthBarFill;
        public Text healthText;

        public Image shieldBarFill;
        public Text shieldText;

        public Image energyBarFill;
        public Text energyText;

        public Text coinCountText;

        [Header("Skill / Dash UI")]
        public Image dashCooldownFill;
        public Button dashButton;

        [Header("Weapon UI")]
        public Image weaponIcon;
        public Text weaponNameText;
        public Text weaponDmgText;
        public Text weaponEnergyCostText;
        public Button switchWeaponButton;
        public Button attackButton;

        [Header("Pause & Map UI")]
        public Button pauseButton;
        public GameObject pausePanel;

        [Header("Floor Info")]
        public Text floorInfoText;

        [Header("References")]
        public PlayerStats player;
        public PlayerDash playerDash;
        public SoulKnightWeapon playerWeapon;
        private SoulKnightWeapon subscribedWeapon;
        private PlayerStats subscribedStats;

        private void Start()
        {
            if (player == null) player = Object.FindAnyObjectByType<PlayerStats>();
            if (playerDash == null) playerDash = Object.FindAnyObjectByType<PlayerDash>();
            if (playerWeapon == null) playerWeapon = Object.FindAnyObjectByType<SoulKnightWeapon>();

            if (player != null)
            {
                SubscribeStats(player);
                player.OnCoinsChanged += UpdateCoins;
                player.OnKpiChanged += (kpi, target) => UpdateCoins(player.coins);
                UpdateCoins(player.coins);
            }

            if (playerWeapon != null)
            {
                SubscribeWeapon(playerWeapon);
            }

            if (dashButton != null)
            {
                dashButton.onClick.AddListener(() => ActiveDash()?.TryDash());
            }

            if (switchWeaponButton != null)
            {
                switchWeaponButton.onClick.AddListener(() => ActiveWeapon()?.SwitchWeapon());
            }

            if (attackButton != null && attackButton.GetComponent<WeaponAttackInput>() == null)
            {
                attackButton.onClick.AddListener(() => ActiveWeapon()?.TryAttack());
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(() => TogglePause());
            }

            if (pausePanel == null && GameManager.Instance != null && GameManager.Instance.pauseUI != null)
            {
                pausePanel = GameManager.Instance.pauseUI.gameObject;
            }

            OptimizeUIQuality();
            RefreshFloor();
        }

        private SoulKnightWeapon ActiveWeapon()
        {
            var manager = CompanionControlManager.Instance;
            return manager != null && manager.ControlledWeapon != null ? manager.ControlledWeapon : playerWeapon;
        }

        private PlayerDash ActiveDash()
        {
            var manager = CompanionControlManager.Instance;
            return manager != null && manager.ControlledDash != null ? manager.ControlledDash : playerDash;
        }

        private void SubscribeWeapon(SoulKnightWeapon weapon)
        {
            if (subscribedWeapon == weapon) return;
            if (subscribedWeapon != null) subscribedWeapon.OnWeaponChanged -= UpdateWeaponDisplay;
            subscribedWeapon = weapon;
            if (subscribedWeapon == null) return;
            subscribedWeapon.OnWeaponChanged += UpdateWeaponDisplay;
            UpdateWeaponDisplay(subscribedWeapon.CurrentWeapon);
        }

        private static Sprite LoadWildRiftSprite(string name)
        {
            var sp = Resources.Load<Sprite>("UI/WildRift/" + name);
            if (sp != null) return sp;

            string[] searchPaths = new string[]
            {
                System.IO.Path.Combine(Application.dataPath, "Resources", "UI", "WildRift", name + ".png"),
                System.IO.Path.Combine(Application.dataPath, "Art", "UI", "WildRift", name + ".png")
            };

            foreach (var path in searchPaths)
            {
                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        byte[] data = System.IO.File.ReadAllBytes(path);
                        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (tex.LoadImage(data))
                        {
                            tex.filterMode = FilterMode.Bilinear;
                            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[HUD] Failed loading sprite {name}: {ex.Message}");
                    }
                }
            }
            return null;
        }

        private void OptimizeUIQuality()
        {
            // 1. Sharpen font resolution across Canvas
            var scaler = GetComponentInParent<CanvasScaler>() ?? Object.FindAnyObjectByType<CanvasScaler>();
            if (scaler != null)
            {
                scaler.dynamicPixelsPerUnit = 2.5f;
            }

            // 2. Wild Rift Attack Button (Primary large round button at bottom-right)
            if (attackButton != null)
            {
                attackButton.transform.localScale = Vector3.one;
                var rect = attackButton.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(-110f, 110f);
                    rect.sizeDelta = new Vector2(146f, 146f);
                }

                var img = attackButton.GetComponent<Image>();
                var sp = LoadWildRiftSprite("btn_attack_wildrift");
                if (img != null && sp != null)
                {
                    img.sprite = sp;
                    img.color = Color.white;
                    img.type = Image.Type.Simple;
                }

                var label = attackButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = new Vector2(0f, 0f);
                    labelRect.anchorMax = new Vector2(1f, 0.35f);
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(0f, 18f);
                    labelRect.sizeDelta = Vector2.zero;
                    label.text = "J / LMB";
                    label.fontSize = 13;
                    label.fontStyle = FontStyle.Bold;
                    label.color = new Color(1f, 0.88f, 0.45f, 0.95f);
                    label.alignment = TextAnchor.MiddleCenter;
                }
            }

            // 3. Wild Rift Dash / Roll Button (Left flank along the arc)
            if (dashButton != null)
            {
                dashButton.transform.localScale = Vector3.one;
                var rect = dashButton.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(-255f, 85f);
                    rect.sizeDelta = new Vector2(88f, 88f);
                }

                var img = dashButton.GetComponent<Image>();
                var sp = LoadWildRiftSprite("btn_dash_wildrift");
                if (img != null && sp != null)
                {
                    img.sprite = sp;
                    img.color = Color.white;
                    img.type = Image.Type.Simple;
                }

                if (dashCooldownFill != null)
                {
                    var cdSp = LoadWildRiftSprite("btn_cooldown_mask");
                    if (cdSp != null) dashCooldownFill.sprite = cdSp;
                    dashCooldownFill.type = Image.Type.Filled;
                    dashCooldownFill.fillMethod = Image.FillMethod.Radial360;
                    dashCooldownFill.fillOrigin = (int)Image.Origin360.Top;
                    dashCooldownFill.fillClockwise = false;
                    dashCooldownFill.color = new Color(0f, 0f, 0f, 0.75f);

                    var cdRect = dashCooldownFill.rectTransform;
                    cdRect.anchorMin = Vector2.zero;
                    cdRect.anchorMax = Vector2.one;
                    cdRect.sizeDelta = Vector2.zero;
                    cdRect.anchoredPosition = Vector2.zero;
                }

                var label = dashButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = new Vector2(0f, 0f);
                    labelRect.anchorMax = new Vector2(1f, 0.35f);
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(0f, 12f);
                    labelRect.sizeDelta = Vector2.zero;
                    label.text = "Space";
                    label.fontSize = 12;
                    label.fontStyle = FontStyle.Bold;
                    label.color = new Color(0.35f, 0.95f, 0.85f, 0.95f);
                    label.alignment = TextAnchor.MiddleCenter;
                }
            }

            // 4. Wild Rift Skill Button (Top-left diagonal along the arc)
            var skillBtn = GameObject.Find("SkillButton");
            if (skillBtn != null)
            {
                skillBtn.transform.localScale = Vector3.one;
                var rect = skillBtn.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(-220f, 215f);
                    rect.sizeDelta = new Vector2(98f, 98f);
                }

                var img = skillBtn.GetComponent<Image>();
                var sp = LoadWildRiftSprite("btn_skill_wildrift");
                if (img != null && sp != null)
                {
                    img.sprite = sp;
                    img.color = Color.white;
                    img.type = Image.Type.Simple;
                }

                var skillScript = skillBtn.GetComponent<CharacterSkillButton>();
                if (skillScript != null)
                {
                    if (skillScript.cooldownFill != null)
                    {
                        var cdSp = LoadWildRiftSprite("btn_cooldown_mask");
                        if (cdSp != null) skillScript.cooldownFill.sprite = cdSp;
                        skillScript.cooldownFill.type = Image.Type.Filled;
                        skillScript.cooldownFill.fillMethod = Image.FillMethod.Radial360;
                        skillScript.cooldownFill.fillOrigin = (int)Image.Origin360.Top;
                        skillScript.cooldownFill.fillClockwise = false;
                        skillScript.cooldownFill.color = new Color(0f, 0f, 0f, 0.75f);

                        var cdRect = skillScript.cooldownFill.rectTransform;
                        cdRect.anchorMin = Vector2.zero;
                        cdRect.anchorMax = Vector2.one;
                        cdRect.sizeDelta = Vector2.zero;
                        cdRect.anchoredPosition = Vector2.zero;
                    }
                }
            }

            // 5. Wild Rift Switch Weapon Button (Top apex along the arc)
            if (switchWeaponButton != null)
            {
                switchWeaponButton.transform.localScale = Vector3.one;
                var rect = switchWeaponButton.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(-95f, 255f);
                    rect.sizeDelta = new Vector2(76f, 76f);
                }

                var img = switchWeaponButton.GetComponent<Image>();
                var sp = LoadWildRiftSprite("btn_switch_wildrift");
                if (img != null && sp != null)
                {
                    img.sprite = sp;
                    img.color = Color.white;
                    img.type = Image.Type.Simple;
                }

                var label = switchWeaponButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = new Vector2(0f, 0f);
                    labelRect.anchorMax = new Vector2(1f, 0.35f);
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(0f, 10f);
                    labelRect.sizeDelta = Vector2.zero;
                    label.text = "Q";
                    label.fontSize = 12;
                    label.fontStyle = FontStyle.Bold;
                    label.color = new Color(0.85f, 0.9f, 1f, 0.95f);
                    label.alignment = TextAnchor.MiddleCenter;
                }
            }

            // 6. Wild Rift WeaponCard HUD (Clean, sleek panel placed safely to the left of the button arc)
            if (weaponNameText != null && weaponNameText.transform.parent != null)
            {
                var card = weaponNameText.transform.parent;
                card.localScale = Vector3.one;

                var cardRect = card.GetComponent<RectTransform>();
                if (cardRect != null)
                {
                    cardRect.anchorMin = new Vector2(1f, 0f);
                    cardRect.anchorMax = new Vector2(1f, 0f);
                    cardRect.pivot = new Vector2(1f, 0.5f);
                    cardRect.anchoredPosition = new Vector2(-330f, 85f);
                    cardRect.sizeDelta = new Vector2(215f, 72f);
                }

                var cardImage = card.GetComponent<Image>();
                var sp = LoadWildRiftSprite("panel_weapon_wildrift");
                if (cardImage != null)
                {
                    if (sp != null)
                    {
                        cardImage.sprite = sp;
                        cardImage.color = Color.white;
                        cardImage.type = Image.Type.Simple;
                    }
                    else
                    {
                        cardImage.color = new Color(0.06f, 0.09f, 0.14f, 0.92f);
                    }
                }

                // Weapon Icon
                if (weaponIcon != null)
                {
                    var iconRect = weaponIcon.rectTransform;
                    iconRect.localScale = Vector3.one;
                    iconRect.anchorMin = new Vector2(0f, 0.5f);
                    iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.sizeDelta = new Vector2(48f, 48f);
                    iconRect.anchoredPosition = new Vector2(36f, 0f);
                }

                // Weapon Name
                var nameRect = weaponNameText.rectTransform;
                nameRect.localScale = Vector3.one;
                nameRect.anchorMin = new Vector2(0f, 0.5f);
                nameRect.anchorMax = new Vector2(1f, 1f);
                nameRect.pivot = new Vector2(0f, 0.5f);
                nameRect.anchoredPosition = new Vector2(72f, -14f);
                nameRect.sizeDelta = new Vector2(-80f, 24f);
                weaponNameText.fontSize = 14;
                weaponNameText.fontStyle = FontStyle.Bold;
                weaponNameText.color = new Color(1f, 0.88f, 0.35f, 1f);
                weaponNameText.alignment = TextAnchor.MiddleLeft;

                // Weapon Damage
                if (weaponDmgText != null)
                {
                    var dmgRect = weaponDmgText.rectTransform;
                    dmgRect.localScale = Vector3.one;
                    dmgRect.anchorMin = new Vector2(0f, 0f);
                    dmgRect.anchorMax = new Vector2(0.55f, 0.5f);
                    dmgRect.pivot = new Vector2(0f, 0.5f);
                    dmgRect.anchoredPosition = new Vector2(72f, 14f);
                    dmgRect.sizeDelta = new Vector2(0f, 20f);
                    weaponDmgText.fontSize = 12;
                    weaponDmgText.fontStyle = FontStyle.Bold;
                    weaponDmgText.color = new Color(1f, 0.45f, 0.45f, 1f);
                    weaponDmgText.alignment = TextAnchor.MiddleLeft;
                }

                // Weapon Energy Cost
                if (weaponEnergyCostText != null)
                {
                    var costRect = weaponEnergyCostText.rectTransform;
                    costRect.localScale = Vector3.one;
                    costRect.anchorMin = new Vector2(0.55f, 0f);
                    costRect.anchorMax = new Vector2(1f, 0.5f);
                    costRect.pivot = new Vector2(0f, 0.5f);
                    costRect.anchoredPosition = new Vector2(15f, 14f);
                    costRect.sizeDelta = new Vector2(0f, 20f);
                    weaponEnergyCostText.fontSize = 12;
                    weaponEnergyCostText.fontStyle = FontStyle.Bold;
                    weaponEnergyCostText.color = new Color(0.35f, 0.95f, 1f, 1f);
                    weaponEnergyCostText.alignment = TextAnchor.MiddleLeft;
                }
            }
        }

        private void Update()
        {
            SubscribeWeapon(ActiveWeapon());

            var activeDash = ActiveDash();
            var manager = CompanionControlManager.Instance;
            var activeStats = manager != null && manager.ControlledController != null
                ? manager.ControlledController.GetComponent<PlayerStats>()
                : player;
            SubscribeStats(activeStats != null ? activeStats : player);
            if (activeDash != null && dashCooldownFill != null && activeStats != null && activeStats.dashCooldown > 0f)
                dashCooldownFill.fillAmount = activeDash.CooldownRemaining / activeStats.dashCooldown;

            RefreshFloor();
        }

        void RefreshFloor()
        {
            if (floorInfoText == null) return;
            int total = GameManager.Instance != null ? Mathf.Max(1, GameManager.Instance.totalRoomsInFloor) : 9;
            int room = GameManager.Instance != null ? Mathf.Clamp(GameManager.Instance.currentRoomIndex + 1, 1, total) : 1;
            floorInfoText.text = $"FLOOR {RunSession.CurrentFloor}-{room}";
        }

        private void SubscribeStats(PlayerStats target)
        {
            if (target == null) target = player;
            if (subscribedStats == target) return;
            if (subscribedStats != null)
            {
                subscribedStats.OnHealthChanged -= UpdateHealth;
                subscribedStats.OnShieldChanged -= UpdateShield;
                subscribedStats.OnEnergyChanged -= UpdateEnergy;
            }
            subscribedStats = target;
            if (subscribedStats != null)
            {
                subscribedStats.OnHealthChanged += UpdateHealth;
                subscribedStats.OnShieldChanged += UpdateShield;
                subscribedStats.OnEnergyChanged += UpdateEnergy;
                UpdateHealth(subscribedStats.currentHealth, subscribedStats.maxHealth);
                UpdateShield(subscribedStats.currentShield, subscribedStats.maxShield);
                UpdateEnergy(subscribedStats.currentEnergy, subscribedStats.maxEnergy);
            }
        }

        public void UpdateHealth(float current, float max)
        {
            if (healthBarFill != null) healthBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateShield(float current, float max)
        {
            if (shieldBarFill != null) shieldBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (shieldText != null) shieldText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateEnergy(float current, float max)
        {
            if (energyBarFill != null) energyBarFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (energyText != null) energyText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public void UpdateCoins(int count)
        {
            if (coinCountText != null)
            {
                float kpi = player != null ? player.kpiScore : 0f;
                coinCountText.text = kpi > 0f ? $"CRYSTALS: {count} • KPI: {kpi:0}" : $"CRYSTALS: {count}";
            }
        }

        public void UpdateWeaponDisplay(WeaponData weapon)
        {
            if (weapon == null) return;

            if (weaponNameText != null) weaponNameText.text = weapon.weaponName.ToUpper();
            if (weaponDmgText != null) weaponDmgText.text = $"DMG: {weapon.damage:F0}";
            if (weaponEnergyCostText != null) weaponEnergyCostText.text = $"COST: {weapon.energyCost:F0}";

            if (weaponIcon != null)
            {
                if (weapon.weaponSprite != null)
                {
                    weaponIcon.sprite = weapon.weaponSprite;
                    weaponIcon.color = Color.white;
                }
                else
                {
                    weaponIcon.color = weapon.bulletColor;
                }
            }
        }

        public void TogglePause()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
            else if (pausePanel != null)
            {
                bool active = !pausePanel.activeSelf;
                pausePanel.SetActive(active);
                Time.timeScale = active ? 0f : 1f;
            }
        }
    }
}