using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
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

        // Floor-selection table (the "bảng chọn tầng" the player reports missing).
        public GameObject floorPanel;
        public Button floor1Button, floor2Button, floor3Button;
        public Text floor1Label, floor2Label, floor3Label;
        public Text floorStatusLabel;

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
        GameObject minerSelectButton;

        bool IsLobbyScene => SceneManager.GetActiveScene().name == "Lobby";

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

            RefreshFloorTable();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UpgradePanelOpen = false;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (minerSelectButton != null)
                minerSelectButton.SetActive(scene.name == "Lobby");
            if (floorPanel != null)
                floorPanel.SetActive(scene.name == "Lobby");
        }

        void RefreshFloorTable()
        {
            if (floorPanel == null) return;

            bool f1 = RunSession.CurrentFloor == 1;
            bool f2 = RunSession.CurrentFloor == 2;
            bool f3 = RunSession.CurrentFloor == 3;
            bool f2Unlocked = RunSession.FloorTwoUnlocked;
            bool f3Unlocked = RunSession.FloorThreeUnlocked;

            floor1Button.gameObject.SetActive(true);
            floor1Button.interactable = true;
            floor1Label.text = "FLOOR 1";
            floor1Label.color = f1 ? Color.white : Color.gray;

            floor2Button.gameObject.SetActive(true);
            floor2Button.interactable = f2Unlocked;
            floor2Label.text = "FLOOR 2";
            floor2Label.color = f2 ? Color.white : Color.gray;

            floor3Button.gameObject.SetActive(true);
            floor3Button.interactable = f3Unlocked;
            floor3Label.text = "FLOOR 3";
            floor3Label.color = f3 ? Color.white : Color.gray;

            string status;
            if (f3)
                status = "RETURNING TO FLOOR 3 • Toxic Vault";
            else if (f2Unlocked)
                status = "Floor 2 unlocked — press T to switch floors";
            else if (f2)
                status = "On Floor 2. Clear Floor 2 to unlock Floor 3";
            else
                status = "Clear Floor 1 to unlock Floor 2";
            floorStatusLabel.text = status;

            floor1Button.onClick.RemoveAllListeners();
            floor1Button.onClick.AddListener(() => SelectFloor(1));
            floor2Button.onClick.RemoveAllListeners();
            floor2Button.onClick.AddListener(() => SelectFloor(f2Unlocked ? 2 : 1));
            floor3Button.onClick.RemoveAllListeners();
            floor3Button.onClick.AddListener(() => SelectFloor(f3Unlocked ? 3 : 1));
        }

        public void SelectFloor(int floor)
        {
            if (!RunSession.SelectFloor(floor))
            {
                // If the floor is not yet unlocked, move to the nearest unlockable floor.
                if (floor == 3 && !RunSession.FloorThreeUnlocked)
                    RunSession.SelectFloor(2);
                else if (floor == 2 && !RunSession.FloorTwoUnlocked)
                    RunSession.SelectFloor(1);
                else
                    RunSession.SelectFloor(1);
            }
            RefreshFloorTable();
            Refresh();
        }

        public void SelectCharacter(int i) => SelectCharacter(i, keepWeapon: true);

        void SelectCharacter(int i, bool keepWeapon)
        {
            if (!IsLobbyScene || player == null || characters == null || characters.Length == 0) return;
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
            if (!IsLobbyScene || player == null || weapons == null) return;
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
                loadoutLine = $"Stamina: {(mining != null ? mining.MaxStamina : 0f):0.0}s   •   Skills: 1 Heal / 2 Tether / 3 Speed";
            }
            else
            {
                loadoutLine = "Weapon: " + (w != null ? w.weaponName : "none");
            }

            detail.text =
                player.character.displayName +
                (MinerAppearance.IsMiner(player.character) ? "" : "  [Upgrade Role • Main is always Miner in dungeon]") +
                $"   ♥ {p.maxHealth:0}   ◆ {p.maxShield:0}   ⚡ {p.maxEnergy:0}\n" +
                loadoutLine +
                $"\n{RunSession.RoomsInCurrentFloor - 1} combat rooms + 1 boss room" +
                $"\nBest: Room {Mathf.Min(RunSession.BestRoom, RunSession.RoomsInCurrentFloor)}/{RunSession.RoomsInCurrentFloor}   •   KPI {RunSession.BestKpi:0}   •   {RunSession.RunCount} shifts";
            detail.text += $"\nBanked Crystals: {RunSession.CrystalBank}  •  Tech Chips: {RunSession.BankedChips}  •  Selected Floor: {RunSession.CurrentFloor}" +
                (RunSession.FloorThreeUnlocked ? " • Floor 3 Catacombs unlocked (near portal, press T to switch)" :
                RunSession.FloorTwoUnlocked ? " • Floor 2 unlocked; clear Floor 2 to unlock Floor 3" : " • Clear Floor 1 to unlock Floor 2");
        }

        public void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            bool inLobby = IsLobbyScene;
            if (floorPanel != null) floorPanel.SetActive(inLobby);
            if (inLobby) RefreshFloorTable();
        }

        public void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (floorPanel != null) floorPanel.SetActive(false);
        }

        void EnsureMinerStation(CharacterDefinition miner)
        {
            if (miner == null) return;
            int minerIndex;
            if (characters == null || characters.Length == 0)
            {
                characters = new[] { miner };
                minerIndex = 0;
            }
            else
            {
                minerIndex = System.Array.IndexOf(characters, miner);
                if (minerIndex < 0)
                {
                    // Append at the end so existing Knight/Rogue/Witch/Assassin button indices (0..3) stay intact!
                    minerIndex = characters.Length;
                    var updated = new CharacterDefinition[characters.Length + 1];
                    for (int i = 0; i < characters.Length; i++)
                        updated[i] = characters[i];
                    updated[minerIndex] = miner;
                    characters = updated;
                }
            }

            CreateSeparateMinerButton(minerIndex);
        }

        void CreateSeparateMinerButton(int minerIndex)
        {
            if (!IsLobbyScene) return;
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            if (canvas.transform.Find("MinerSelectButton") != null) return;

            // Find the Knight button (first KOL button) to align cleanly below the KOL row, separated visually
            RectTransform anchorRef = null;
            foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
            {
                var t = btn.GetComponentInChildren<Text>(true);
                if (t != null && t.text.Trim().Equals("Knight", System.StringComparison.OrdinalIgnoreCase))
                {
                    anchorRef = btn.GetComponent<RectTransform>();
                    break;
                }
            }

            var go = new GameObject("MinerSelectButton", typeof(RectTransform), typeof(Image), typeof(Button));
            minerSelectButton = go;
            go.transform.SetParent(anchorRef != null && anchorRef.parent != null ? anchorRef.parent : canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            if (anchorRef != null)
            {
                rect.anchorMin = anchorRef.anchorMin;
                rect.anchorMax = anchorRef.anchorMax;
                rect.pivot = anchorRef.pivot;
                rect.sizeDelta = new Vector2(220f, 40f);
                rect.anchoredPosition = anchorRef.anchoredPosition + new Vector2(38f, -48f);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(220f, 40f);
                rect.anchoredPosition = new Vector2(24f, -150f);
            }

            // Distinct amber/gold color to visually separate Main (Miner) from KOL allies
            go.GetComponent<Image>().color = new Color(0.74f, 0.48f, 0.10f, 0.96f);
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => SelectCharacter(minerIndex));

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var label = CreatePanelText(go.transform, font, Vector2.zero, new Vector2(204f, 34f), 14, TextAnchor.MiddleCenter, Color.white);
            label.fontStyle = FontStyle.Bold;
            label.text = "★ MAIN: MINER";
        }

        void Update()
        {
            if (!IsLobbyScene) return;
            if (UpgradePanelOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleUpgradePanel();
                return;
            }

            if (player == null) return;

            Vector3 pos = player.transform.position;
            nearType = -1;
            nearIndex = 0;
            float bestDist = 2.1f;

            if (heroStations != null)
            {
                for (int i = 0; i < heroStations.Length; i++)
                {
                    if (heroStations[i] == null) continue;
                    float d = Vector2.Distance(pos, heroStations[i].position);
                    if (d < bestDist) { bestDist = d; nearType = 0; nearIndex = i; }
                }
            }

            if (weaponStations != null)
            {
                for (int i = 0; i < weaponStations.Length; i++)
                {
                    if (weaponStations[i] == null) continue;
                    float d = Vector2.Distance(pos, weaponStations[i].position);
                    if (d < bestDist) { bestDist = d; nearType = 1; nearIndex = i; }
                }
            }

            if (portal != null)
            {
                float d = Vector2.Distance(pos, portal.position);
                if (d < 2.4f && d <= bestDist) { bestDist = d; nearType = 2; }
            }

            if (books != null)
            {
                float d = Vector2.Distance(pos, books.position);
                if (d < bestDist) { bestDist = d; nearType = 3; }
            }

            if (supply != null)
            {
                float d = Vector2.Distance(pos, supply.position);
                if (d < bestDist) { bestDist = d; nearType = 4; }
            }

            if (nearType == 2 && Input.GetKeyDown(KeyCode.T))
            {
                int currentFloor = RunSession.CurrentFloor;
                int nextFloor = currentFloor;

                if (currentFloor == 1 && RunSession.FloorTwoUnlocked)
                    nextFloor = 2;
                else if (currentFloor == 2)
                    nextFloor = RunSession.FloorThreeUnlocked ? 3 : 1;
                else if (currentFloor >= 3)
                    nextFloor = 1;

                SelectFloor(nextFloor);
            }

            if (prompt != null)
            {
                prompt.text = nearType switch
                {
                    0 => $"E / F • Select Role: {(characters != null && nearIndex < characters.Length && characters[nearIndex] != null ? characters[nearIndex].displayName : "Role")}",
                    1 => $"E / F • Equip Weapon: {(weapons != null && nearIndex < weapons.Length && weapons[nearIndex] != null && weapons[nearIndex].data != null ? weapons[nearIndex].data.weaponName : "Weapon")}",
                    2 => $"E / F • Enter Dungeon (Floor {RunSession.CurrentFloor})   |   T • Switch Floor",
                    3 => "E / F • View KAM Corp Dossier",
                    4 => supplied ? "E / F • Open Upgrade Station" : "E / F • Resupply & Open Upgrades",
                    _ => ""
                };
            }

            if (interactButton != null)
                interactButton.gameObject.SetActive(nearType >= 0);

            if (nearType >= 0 && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)))
                Interact();
        }

        public void Interact()
        {
            if (!IsLobbyScene || player == null) return;
            switch (nearType)
            {
                case 0:
                    SelectCharacter(nearIndex);
                    break;
                case 1:
                    SelectWeapon(nearIndex);
                    break;
                case 2:
                    RunSession.StartRun();
                    break;
                case 3:
                    if (infoPanel != null) infoPanel.SetActive(!infoPanel.activeSelf);
                    break;
                case 4:
                    if (!supplied && player != null)
                    {
                        supplied = true;
                        var stats = player.GetComponent<PlayerStats>();
                        if (stats != null)
                        {
                            stats.Heal(stats.maxHealth);
                            stats.RestoreShield(stats.maxShield);
                            stats.RestoreEnergy(stats.maxEnergy);
                        }
                    }
                    ToggleUpgradePanel();
                    break;
            }
        }

        public void ToggleUpgradePanel()
        {
            if (upgradePanel == null) BuildUpgradePanel();
            if (upgradePanel == null) return;

            bool open = !upgradePanel.activeSelf;
            upgradePanel.SetActive(open);
            UpgradePanelOpen = open;
            if (open) RefreshUpgradePanel();
        }

        void BuildUpgradePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            upgradePanel = new GameObject("UpgradePanel", typeof(RectTransform), typeof(Image));
            upgradePanel.transform.SetParent(canvas.transform, false);
            var panelRect = upgradePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(520f, 440f);
            upgradePanel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.96f);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            upgradeTitle = CreatePanelText(upgradePanel.transform, font, new Vector2(0f, 185f), new Vector2(460f, 36f), 20, TextAnchor.MiddleCenter, Color.cyan);
            upgradeBalance = CreatePanelText(upgradePanel.transform, font, new Vector2(0f, 152f), new Vector2(460f, 28f), 14, TextAnchor.MiddleCenter, Color.yellow);
            characterSectionLabel = CreatePanelText(upgradePanel.transform, font, new Vector2(0f, 118f), new Vector2(460f, 24f), 14, TextAnchor.MiddleLeft, Color.white);
            lowerSectionLabel = CreatePanelText(upgradePanel.transform, font, new Vector2(0f, -26f), new Vector2(460f, 24f), 14, TextAnchor.MiddleLeft, Color.white);

            for (int i = 0; i < upgradeButtons.Length; i++)
            {
                int idx = i;
                float y = i < 3 ? (82f - i * 36f) : (-62f - (i - 3) * 36f);
                upgradeButtons[i] = CreatePanelButton(upgradePanel.transform, font, new Vector2(0f, y), new Vector2(460f, 30f), () => HandleUpgradeClick(idx));
            }

            staminaButton = CreatePanelButton(upgradePanel.transform, font, new Vector2(-115f, -182f), new Vector2(220f, 34f), () =>
            {
                if (RunSession.PurchaseStaminaUpgrade())
                {
                    RefreshUpgradePanel();
                    Refresh();
                }
            });

            CreatePanelButton(upgradePanel.transform, font, new Vector2(125f, -182f), new Vector2(200f, 34f), ToggleUpgradePanel, "CLOSE");
            upgradePanel.SetActive(false);
        }

        void HandleUpgradeClick(int index)
        {
            if (player == null) return;
            bool isMiner = MinerAppearance.IsMiner(player.character);
            bool purchased = false;

            if (index < 3)
            {
                purchased = RunSession.PurchaseCharacterUpgrade(player.character, index);
            }
            else if (isMiner)
            {
                purchased = RunSession.PurchaseMinerSkillUpgrade(index - 3);
            }
            else
            {
                var weapon = player.GetComponent<SoulKnightWeapon>()?.CurrentWeapon;
                if (weapon != null)
                    purchased = RunSession.PurchaseWeaponUpgrade(weapon, index - 3);
            }

            if (purchased)
            {
                int currentIdx = characters != null ? System.Array.IndexOf(characters, player.character) : 0;
                SelectCharacter(Mathf.Max(0, currentIdx), keepWeapon: true);
                RefreshUpgradePanel();
            }
        }

        void RefreshUpgradePanel()
        {
            if (upgradePanel == null || player == null) return;

            bool isMiner = MinerAppearance.IsMiner(player.character);
            if (upgradeTitle != null) upgradeTitle.text = "GEAR UPGRADE STATION";
            if (upgradeBalance != null) upgradeBalance.text = $"Crystals: {RunSession.CrystalBank}   •   Tech Chips: {RunSession.BankedChips}";
            if (characterSectionLabel != null) characterSectionLabel.text = "Role Stats:";
            if (lowerSectionLabel != null) lowerSectionLabel.text = isMiner ? "Miner Skills (Crystals):" : "Weapon Upgrades:";

            string[] charNames = { "Max HP (+1)", "Max Armor (+1)", "Cooldown / Dash CDR" };
            for (int i = 0; i < 3; i++)
            {
                if (upgradeButtons[i] == null) continue;
                int rank = RunSession.CharacterUpgradeRank(player.character, i);
                int cost = RunSession.UpgradeCost(rank);
                var txt = upgradeButtons[i].GetComponentInChildren<Text>();
                if (txt != null)
                    txt.text = rank >= 5 ? $"{charNames[i]} [MAX]" : $"{charNames[i]} (Lv.{rank}/5) — {cost} Chip";
                upgradeButtons[i].interactable = rank < 5 && RunSession.BankedChips >= cost;
            }

            string[] minerSkills = { "Skill 1: Healing", "Skill 2: Rescue Tether", "Skill 3: Speed Buff" };
            string[] weaponStats = { "Damage (+10%)", "Fire Rate", "Energy Efficiency" };
            var weapon = player.GetComponent<SoulKnightWeapon>()?.CurrentWeapon;

            for (int i = 0; i < 3; i++)
            {
                var btn = upgradeButtons[i + 3];
                if (btn == null) continue;
                var txt = btn.GetComponentInChildren<Text>();

                if (isMiner)
                {
                    int rank = RunSession.MinerSkillRank(i);
                    int cost = RunSession.MinerSkillUpgradeCost(i);
                    if (txt != null)
                        txt.text = rank >= 5 ? $"{minerSkills[i]} [MAX]" : $"{minerSkills[i]} (Lv.{rank}/5) — {cost} Crystals";
                    btn.interactable = rank < 5 && RunSession.CrystalBank >= cost;
                }
                else if (weapon != null)
                {
                    int rank = RunSession.WeaponUpgradeRank(weapon, i);
                    int cost = RunSession.UpgradeCost(rank);
                    if (txt != null)
                        txt.text = rank >= 5 ? $"{weaponStats[i]} [MAX]" : $"{weaponStats[i]} (Lv.{rank}/5) — {cost} Chip";
                    btn.interactable = rank < 5 && RunSession.BankedChips >= cost;
                }
                else
                {
                    if (txt != null) txt.text = $"{weaponStats[i]} (No weapon)";
                    btn.interactable = false;
                }
            }

            if (staminaButton != null)
            {
                int sRank = RunSession.StaminaRank;
                int sCost = RunSession.StaminaUpgradeCost;
                var sTxt = staminaButton.GetComponentInChildren<Text>();
                if (sTxt != null)
                    sTxt.text = sRank >= RunSession.MaxStaminaRank
                        ? "Stamina [MAX]"
                        : $"Stamina (Lv.{sRank}/{RunSession.MaxStaminaRank}) — {sCost} Crystals";
                staminaButton.interactable = sRank < RunSession.MaxStaminaRank && RunSession.CrystalBank >= sCost;
            }
        }

        static Text CreatePanelText(Transform parent, Font font, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = color;
            return t;
        }

        static Button CreatePanelButton(Transform parent, Font font, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, string label = "")
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.18f, 0.24f, 0.34f, 1f);
            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);
            var t = CreatePanelText(go.transform, font, Vector2.zero, size - new Vector2(16f, 0f), 14, TextAnchor.MiddleCenter, Color.white);
            t.text = label;
            return btn;
        }
    }
}
