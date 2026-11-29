using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.UI;

namespace DungeonCleaner.Systems
{
    public class LobbyController : MonoBehaviour
    {
        public static bool UpgradePanelOpen { get; private set; }
        public CharacterLoadout player;
        public CharacterDefinition[] characters;
        public WeaponDefinition[] weapons;
        public Transform[] heroStations, weaponStations;
        public Transform portal, books, supply;
        public Text detail, prompt;
        public Button interactButton;
        public GameObject infoPanel;

        int nearType = -1;
        int nearIndex;
        bool supplied;
        GameObject upgradePanel;
        Text upgradeBalance;
        Text upgradeTitle;
        Text characterSectionLabel;
        Text lowerSectionLabel;
        Button[] upgradeButtons = new Button[6];
        Button staminaButton;

        void Start()
        {
            Time.timeScale = 1f;
            UpgradeDatabase.Reset();
            SoundManager.EnsureExists()?.PlayMusic(MusicTheme.Lobby);
            RunSession.RestoreLoadout(characters, weapons);

            // Thợ mỏ là nhân vật chính mặc định; các anh hùng còn lại vẫn là KOL cho thuê.
            var miner = Resources.Load<CharacterDefinition>("Characters/CD_Miner");
            if (miner != null)
            {
                EnsureMinerStation(miner);
                // Một lần duy nhất sau khi cập nhật: đưa Thợ Mỏ vào ghế nhân vật chính,
                // kể cả hồ sơ cũ đang lưu một anh hùng khác. Sau đó người chơi vẫn đổi được.
                const string minerDefaultKey = "dc.minerDefaultApplied";
                if (RunSession.Character == null || PlayerPrefs.GetInt(minerDefaultKey, 0) == 0)
                {
                    RunSession.Character = miner;
                    PlayerPrefs.SetInt(minerDefaultKey, 1);
                    PlayerPrefs.Save();
                }
            }

            int selected = RunSession.Character != null ? System.Array.IndexOf(characters, RunSession.Character) : 0;
            if (selected < 0) selected = 0;
            SelectCharacter(selected, keepWeapon: true);
            if (RunSession.Weapon != null)
            {
                int w = System.Array.IndexOf(weapons, RunSession.Weapon);
                if (w >= 0) SelectWeapon(w);
            }
            interactButton.onClick.AddListener(Interact);
            TutorialOverlay.ShowIfNeeded();
        }

        private void OnDestroy()
        {
            UpgradePanelOpen = false;
        }

        public void SelectCharacter(int i) => SelectCharacter(i, keepWeapon: true);

        void SelectCharacter(int i, bool keepWeapon)
        {
            if (i < 0 || i >= characters.Length) i = 0;
            var previousWeapon = keepWeapon ? RunSession.Weapon : null;
            RunSession.Character = characters[i];
            if (!keepWeapon) RunSession.Weapon = null;
            player.character = characters[i];
            player.ApplyDefinition();
            var p = player.GetComponent<PlayerStats>();
            p.currentHealth = p.maxHealth;
            p.currentShield = p.maxShield;
            p.currentEnergy = p.maxEnergy;
            RunSession.ApplyCharacterUpgrades(p, characters[i]);
            if (previousWeapon != null) player.GetComponent<SoulKnightWeapon>().EquipWeapon(previousWeapon);
            else player.GetComponent<SoulKnightWeapon>().UpdateWeaponVisual();
            Refresh();
            if (UpgradePanelOpen) RefreshUpgradePanel();
        }

        public void SelectWeapon(int i)
        {
            if (i < 0 || i >= weapons.Length) return;
            RunSession.Weapon = weapons[i];
            player.GetComponent<SoulKnightWeapon>().EquipWeapon(weapons[i]);
            Refresh();
        }

        void Refresh()
        {
            var p = player.GetComponent<PlayerStats>();
            var w = player.GetComponent<SoulKnightWeapon>().CurrentWeapon;
            string loadoutLine;
            if (MinerAppearance.IsMiner(player.character))
            {
                var mining = player.GetComponent<ScavengerMining>();
                loadoutLine = $"Sức bền: {(mining != null ? mining.MaxStamina : 0f):0.0}s   •   Kỹ năng: 1 Hồi máu / 2 Dây kéo / 3 Buff";
            }
            else
            {
                loadoutLine = "Vũ khí: " + (w != null ? w.weaponName : "chưa chọn");
            }

            detail.text =
                player.character.displayName +
                $"   ♥ {p.maxHealth:0}   ◆ {p.maxShield:0}   ⚡ {p.maxEnergy:0}\n" +
                loadoutLine +
                "\n8 phòng chiến đấu → CMS CORE  •  104 quái + boss" +
                $"\nKỷ lục: phòng {RunSession.BestRoom}/9   •   KPI {RunSession.BestKpi:0}   •   {RunSession.RunCount} ca";
            detail.text += $"\nTinh thể tích lũy: {RunSession.CrystalBank}  •  Tech Chip: {RunSession.BankedChips}  •  Tầng đang chọn: {RunSession.CurrentFloor}" +
                (RunSession.FloorThreeUnlocked ? " • Tầng 3 Đại Thánh Đường đã mở (đứng gần cổng, nhấn T để đổi tầng)" :
                RunSession.FloorTwoUnlocked ? " • Tầng 2 đã mở; vượt Tầng 2 để mở Tầng 3" : " • Vượt Tầng 1 để mở Tầng 2");
        }

        void Update()
        {
            if (UpgradePanelOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) ToggleUpgradePanel();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SettingsOverlay.Show(true);
                return;
            }
            if (SettingsOverlay.IsOpen) return;

            nearType = -1;
            float nearest = 2f;
            for (int i = 0; i < heroStations.Length; i++) Check(heroStations[i], 0, i, ref nearest);
            for (int i = 0; i < weaponStations.Length; i++) Check(weaponStations[i], 1, i, ref nearest);
            Check(portal, 2, 0, ref nearest);
            Check(books, 3, 0, ref nearest);
            Check(supply, 4, 0, ref nearest);

            interactButton.gameObject.SetActive(nearType >= 0);
            prompt.text = nearType == 0 ? "F • Chọn " + characters[nearIndex].displayName
                : nearType == 1 ? "F • Trang bị " + weapons[nearIndex].data.weaponName
                : nearType == 2 ? (RunSession.Weapon == null ? "F • Cần chọn vũ khí trước" : $"F • Bắt đầu Tầng {RunSession.CurrentFloor}" + (RunSession.FloorTwoUnlocked ? "   •   T • Đổi tầng" : ""))
                : nearType == 3 ? "F • Trạm nâng cấp vĩnh viễn"
                : nearType == 4 ? "F • Tiếp tế miễn phí"
                : "WASD di chuyển  •  F tương tác  •  Esc cài đặt";

            if (nearType == 2 && RunSession.FloorTwoUnlocked && Input.GetKeyDown(KeyCode.T))
            {
                int nextFloor = RunSession.CurrentFloor == 1 ? 2 : RunSession.CurrentFloor == 2 ? (RunSession.FloorThreeUnlocked ? 3 : 1) : 1;
                if (!RunSession.SelectFloor(nextFloor)) RunSession.SelectFloor(1);
                Refresh();
            }
            if (Input.GetKeyDown(KeyCode.F)) Interact();
        }

        void Check(Transform station, int type, int index, ref float distance)
        {
            if (station == null) return;
            float d = Vector2.Distance(player.transform.position, station.position);
            if (d < distance)
            {
                distance = d;
                nearType = type;
                nearIndex = index;
            }
        }

        public void Interact()
        {
            if (SettingsOverlay.IsOpen) return;
            switch (nearType)
            {
                case 0: SelectCharacter(nearIndex, keepWeapon: true); break;
                case 1: SelectWeapon(nearIndex); break;
                case 2: StartRun(); break;
                case 3: ToggleUpgradePanel(); break;
                case 4:
                    if (!supplied)
                    {
                        var p = player.GetComponent<PlayerStats>();
                        p.Heal(p.maxHealth);
                        p.RestoreShield(p.maxShield);
                        p.RestoreEnergy(p.maxEnergy);
                        supplied = true;
                        prompt.text = "Đã tiếp tế!";
                    }
                    break;
            }
        }

        public void StartRun()
        {
            if (RunSession.Weapon == null)
            {
                prompt.text = "Chọn một vũ khí ở giá dụng cụ trước khi vào ca.";
                return;
            }
            RunSession.StartRun();
        }

        void EnsureMinerStation(CharacterDefinition miner)
        {
            if (miner == null) return;
            if (characters == null) characters = new CharacterDefinition[0];
            if (heroStations == null) heroStations = new Transform[0];
            if (System.Array.IndexOf(characters, miner) >= 0) return;

            var characterList = new System.Collections.Generic.List<CharacterDefinition>(characters) { miner };
            characters = characterList.ToArray();

            var stationList = new System.Collections.Generic.List<Transform>(heroStations)
            {
                BuildMinerStation(miner)
            };
            heroStations = stationList.ToArray();
        }

        Transform BuildMinerStation(CharacterDefinition miner)
        {
            Vector3 position = new Vector3(0f, -1.5f, 0f);
            Vector3 scale = Vector3.one * 2f;
            int sortingOrder = 5;

            if (heroStations.Length > 0 && heroStations[heroStations.Length - 1] != null)
            {
                var last = heroStations[heroStations.Length - 1];
                position = last.position;
                if (heroStations.Length > 1 && heroStations[heroStations.Length - 2] != null)
                    position += last.position - heroStations[heroStations.Length - 2].position;
                else
                    position += Vector3.left * 2.6f;
                scale = last.localScale;
                var lastRenderer = last.GetComponentInChildren<SpriteRenderer>();
                if (lastRenderer != null) sortingOrder = lastRenderer.sortingOrder;
            }

            var station = new GameObject("Select_ThoMo");
            station.transform.position = position;
            station.transform.localScale = scale;
            var renderer = station.AddComponent<SpriteRenderer>();
            renderer.sprite = miner.idleSprite != null ? miner.idleSprite : MinerAppearance.IdleSprite;
            renderer.sortingOrder = sortingOrder;

            var labelObject = new GameObject("Label_ThoMo");
            labelObject.transform.position = position + Vector3.up * 1.9f;
            var label = labelObject.AddComponent<TextMesh>();
            label.text = "THỢ MỎ";
            label.fontSize = 60;
            label.characterSize = 0.05f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = ScavengerUiTheme.Gold;
            return station.transform;
        }

        void ToggleUpgradePanel()
        {
            if (upgradePanel == null) BuildUpgradePanel();
            if (upgradePanel == null) return;
            UpgradePanelOpen = !upgradePanel.activeSelf;
            upgradePanel.SetActive(UpgradePanelOpen);
            if (UpgradePanelOpen) RefreshUpgradePanel();
        }

        void BuildUpgradePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            upgradePanel = new GameObject("PermanentUpgradePanel", typeof(RectTransform), typeof(Image));
            upgradePanel.transform.SetParent(canvas.transform, false);
            var panelRect = upgradePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(650f, 620f);
            upgradePanel.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.075f, 0.96f);

            upgradeBalance = AddPanelLabel("NÂNG CẤP RIÊNG • TECH CHIP: 0", new Vector2(0, 275), 23);
            upgradeTitle = upgradeBalance;
            characterSectionLabel = AddPanelLabel("NHÂN VẬT ĐANG CHỌN", new Vector2(0, 225), 18);
            lowerSectionLabel = AddPanelLabel("VŨ KHÍ ĐANG CHỌN", new Vector2(0, -45), 18);
            string[] characterNames = { "+1 MÁU TỐI ĐA", "+1 GIÁP", "GIẢM HỒI CHIÊU KỸ NĂNG 8%" };
            string[] weaponNames = { "SÁT THƯƠNG +10%", "TỐC ĐỘ ĐÁNH +6%", "TIÊU HAO NĂNG LƯỢNG -10%" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                upgradeButtons[i] = AddPanelButton(characterNames[i], new Vector2(0, 175 - i * 55), () => BuyCharacterUpgrade(index));
                upgradeButtons[i + 3] = AddPanelButton(weaponNames[i], new Vector2(0, -95 - i * 55), () => BuyWeaponUpgrade(index));
            }
            staminaButton = AddPanelButton("SỨC BỀN", new Vector2(0, 5), BuyStaminaUpgrade);
            AddPanelButton("ĐÓNG", new Vector2(0, -285), ToggleUpgradePanel);
            upgradePanel.SetActive(false);
        }

        Text AddPanelLabel(string value, Vector2 position, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(upgradePanel.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(460, 48);
            rect.anchoredPosition = position;
            var label = go.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size; label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white; label.text = value; label.raycastTarget = false;
            return label;
        }

        Button AddPanelButton(string value, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(upgradePanel.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420, 48);
            rect.anchoredPosition = position;
            go.GetComponent<Image>().color = new Color(0.08f, 0.38f, 0.48f, 1f);
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(action);
            var child = new GameObject("Text", typeof(RectTransform));
            child.transform.SetParent(go.transform, false);
            var childRect = child.GetComponent<RectTransform>();
            childRect.anchorMin = Vector2.zero; childRect.anchorMax = Vector2.one;
            childRect.offsetMin = childRect.offsetMax = Vector2.zero;
            var label = child.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20; label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white; label.text = value; label.raycastTarget = false;
            return button;
        }

        void BuyCharacterUpgrade(int index)
        {
            var selected = player != null ? player.character : null;
            if (!RunSession.PurchaseCharacterUpgrade(selected, index))
            {
                FloatingText.Create(player.transform.position, "CHƯA ĐỦ TECH CHIP / ĐÃ ĐẠT CẤP TỐI ĐA", Color.yellow);
                return;
            }
            int characterIndex = System.Array.IndexOf(characters, selected);
            SelectCharacter(characterIndex, keepWeapon: true);
            RefreshUpgradePanel();
            Refresh();
        }

        void BuyWeaponUpgrade(int index)
        {
            var selected = RunSession.Weapon != null ? RunSession.Weapon.data : null;
            if (!RunSession.PurchaseWeaponUpgrade(selected, index))
            {
                FloatingText.Create(player.transform.position, "CHƯA ĐỦ TECH CHIP / ĐÃ ĐẠT CẤP TỐI ĐA", Color.yellow);
                return;
            }
            int weaponIndex = System.Array.IndexOf(weapons, RunSession.Weapon);
            if (weaponIndex >= 0) player.GetComponent<SoulKnightWeapon>().RefreshPersistentUpgrades(RunSession.Weapon);
            RefreshUpgradePanel();
            Refresh();
        }

        void BuyStaminaUpgrade()
        {
            if (!RunSession.PurchaseStaminaUpgrade())
            {
                FloatingText.Create(player.transform.position, "CHƯA ĐỦ TECH CHIP / ĐÃ ĐẠT CẤP TỐI ĐA", Color.yellow);
                return;
            }
            RefreshUpgradePanel();
        }

        void BuyMinerSkillUpgrade(int index)
        {
            var selected = player != null ? player.character : null;
            if (!RunSession.PurchaseMinerSkillUpgrade(index))
            {
                FloatingText.Create(player.transform.position, "CHƯA ĐỦ TINH THỂ / ĐÃ ĐẠT CẤP TỐI ĐA", Color.yellow);
                return;
            }
            int characterIndex = System.Array.IndexOf(characters, selected);
            SelectCharacter(characterIndex, keepWeapon: true);
            RefreshUpgradePanel();
            Refresh();
        }

        void RefreshUpgradePanel()
        {
            if (upgradeBalance == null) return;
            var character = player != null ? player.character : null;
            var weapon = RunSession.Weapon != null ? RunSession.Weapon.data : null;
            bool miner = MinerAppearance.IsMiner(character);

            if (upgradeTitle != null)
                upgradeTitle.text = miner
                    ? $"NÂNG CẤP THỢ MỎ • TINH THỂ: {RunSession.CrystalBank}"
                    : $"NÂNG CẤP KOL • TECH CHIP: {RunSession.BankedChips}";
            if (characterSectionLabel != null)
                characterSectionLabel.text = miner ? "THỢ MỎ • SINH TỒN" : "KOL • CHIẾN ĐẤU";
            if (lowerSectionLabel != null)
                lowerSectionLabel.text = miner ? "KỸ NĂNG THỢ MỎ" : "VŨ KHÍ ĐANG CHỌN";

            string[] characterNames = { "+1 MÁU TỐI ĐA", "+1 GIÁP", "GIẢM HỒI KỸ NĂNG 8%" };
            string[] weaponNames = { "SÁT THƯƠNG +10%", "TỐC ĐỘ ĐÁNH +6%", "TIÊU HAO NĂNG LƯỢNG -10%" };
            string[] minerSkillNames = { "HỒI MÁU +1", "DÂY KÉO -8% HỒI", "BUFF +1s" };

            for (int i = 0; i < 3; i++)
            {
                int cr = RunSession.CharacterUpgradeRank(character, i);
                int cc = RunSession.UpgradeCost(cr);
                var cl = upgradeButtons[i].GetComponentInChildren<Text>();
                if (cl != null) cl.text = character == null ? "CHỌN NHÂN VẬT" :
                    cr >= 5 ? $"{characterNames[i]} • MAX" : $"{characterNames[i]} • {cc} CHIP • CẤP {cr}/5";
                upgradeButtons[i].interactable = character != null && cr < 5 && RunSession.BankedChips >= cc;

                var lower = upgradeButtons[i + 3];
                lower.onClick.RemoveAllListeners();
                int index = i;
                if (miner)
                {
                    lower.onClick.AddListener(() => BuyMinerSkillUpgrade(index));
                    int mr = RunSession.MinerSkillRank(i);
                    int mc = RunSession.MinerSkillUpgradeCost(i);
                    var ml = lower.GetComponentInChildren<Text>();
                    if (ml != null) ml.text = mr >= RunSession.MaxMinerSkillRank
                        ? $"{minerSkillNames[i]} • MAX"
                        : $"{minerSkillNames[i]} • {mc} TINH THỂ • CẤP {mr}/{RunSession.MaxMinerSkillRank}";
                    lower.interactable = mr < RunSession.MaxMinerSkillRank && RunSession.CrystalBank >= mc;
                }
                else
                {
                    lower.onClick.AddListener(() => BuyWeaponUpgrade(index));
                    int wr = RunSession.WeaponUpgradeRank(weapon, i);
                    int wc = RunSession.UpgradeCost(wr);
                    var wl = lower.GetComponentInChildren<Text>();
                    if (wl != null) wl.text = weapon == null ? "CHỌN VŨ KHÍ" :
                        wr >= 5 ? $"{weaponNames[i]} • MAX" : $"{weaponNames[i]} • {wc} CHIP • CẤP {wr}/5";
                    lower.interactable = weapon != null && wr < 5 && RunSession.BankedChips >= wc;
                }
            }

            if (staminaButton != null)
            {
                staminaButton.gameObject.SetActive(miner);
                int sr = RunSession.StaminaRank;
                var sl = staminaButton.GetComponentInChildren<Text>();
                if (sl != null) sl.text = sr >= RunSession.MaxStaminaRank
                    ? $"SỨC BỀN +{RunSession.StaminaBonus:0.0}s • MAX"
                    : $"SỨC BỀN +{RunSession.StaminaBonus:0.0}s • {RunSession.StaminaUpgradeCost} CHIP • CẤP {sr}/{RunSession.MaxStaminaRank}";
                staminaButton.interactable = sr < RunSession.MaxStaminaRank && RunSession.BankedChips >= RunSession.StaminaUpgradeCost;
            }
        }
    }
}
