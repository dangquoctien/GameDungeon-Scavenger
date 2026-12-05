using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Systems
{
    public static class RunSession
    {
        const string CharPref = "dc.lastCharacter";
        const string WeaponPref = "dc.lastWeapon";
        const string BestKpiPref = "dc.bestKpi";
        const string BestRoomPref = "dc.bestRoom";
        const string RunCountPref = "dc.runCount";
        const string BankedChipsPref = "dc.bankedChips";
        const string CharacterUpgradePrefix = "dc.characterUpgrade.";
        const string WeaponUpgradePrefix = "dc.weaponUpgrade.";
        const string FloorPref = "dc.currentFloor";
        const string StaminaRankPref = "dc.staminaRank";
        const string MinerSkillPrefix = "dc.minerSkill.";
        const string FloorTwoUnlockPref = "dc.floor2Unlocked";
        const string FloorThreeUnlockPref = "dc.floor3Unlocked";
        const string CrystalBankPref = "dc.crystalBank";
        static bool runSettled;
        public static int LastRunChips { get; private set; }

        /// <summary>Tinh thể đã tích lũy ngoài ca làm. Tiền trong map dùng chung ví này.</summary>
        public static int CrystalBank
        {
            get { return PlayerPrefs.GetInt(CrystalBankPref, 0); }
            set
            {
                PlayerPrefs.SetInt(CrystalBankPref, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        /// <summary>Tinh thể kiếm được riêng trong ca hiện tại, dùng để quy đổi Tech Chip.</summary>
        public static int RunEarnedCrystals { get; set; }

        public static CharacterDefinition Character;
        public static WeaponDefinition Weapon;
        public static bool InLobby => SceneManager.GetActiveScene().name == "Lobby";
        public static float BestKpi => PlayerPrefs.GetFloat(BestKpiPref, 0f);
        public static int BestRoom => PlayerPrefs.GetInt(BestRoomPref, 0);
        public static int RunCount => PlayerPrefs.GetInt(RunCountPref, 0);
        public static int BankedChips => PlayerPrefs.GetInt(BankedChipsPref, 0);
        public static int CurrentFloor
        {
            get
            {
                string activeScene = SceneManager.GetActiveScene().name;
                if (activeScene == "Game") return 1;
                if (activeScene == "Floor2_AncientMaze") return 2;
                if (activeScene == "DarkCathedral_Catacombs") return 3;
                return Mathf.Clamp(PlayerPrefs.GetInt(FloorPref, 1), 1, 3);
            }
        }
        /// <summary>Số phòng của từng tầng: tầng 1-2 nướng 9 phòng, tầng 3 sinh 12 phòng.</summary>
        public static int RoomsInFloor(int floor) => floor == 3 ? FloorThreeMapGenerator.RoomCount : 9;
        public static int RoomsInCurrentFloor => RoomsInFloor(CurrentFloor);

        public static bool FloorTwoUnlocked => PlayerPrefs.GetInt(FloorTwoUnlockPref, 0) == 1 || PlayerPrefs.GetInt(BestRoomPref, 0) >= 9;
        public static bool FloorThreeUnlocked => PlayerPrefs.GetInt(FloorThreeUnlockPref, 0) == 1;

        public static void UnlockFloorTwo()
        {
            PlayerPrefs.SetInt(FloorTwoUnlockPref, 1);
            PlayerPrefs.Save();
        }

        public static void UnlockFloorThree()
        {
            PlayerPrefs.SetInt(FloorThreeUnlockPref, 1);
            PlayerPrefs.Save();
        }

        public static bool SelectFloor(int floor)
        {
            if (floor < 1 || floor > 3 || (floor == 2 && !FloorTwoUnlocked) || (floor == 3 && !FloorThreeUnlocked)) return false;
            PlayerPrefs.SetInt(FloorPref, floor);
            PlayerPrefs.Save();
            return true;
        }


        /// <summary>
        /// Trong hầm nhân vật chính luôn là Thợ Mỏ; các anh hùng khác chỉ vào theo rương chiêu mộ.
        /// Lựa chọn ở Lobby dùng để xem/chỉnh hồ sơ, không đổi người dẫn ca.
        /// </summary>
        static void EnsureMinerMain()
        {
            if (MinerAppearance.IsMiner(Character)) return;
            var miner = Resources.Load<CharacterDefinition>("Characters/CD_Miner");
            if (miner != null) Character = miner;
        }

        public static void StartRun()
        {
            runSettled = false;
            LastRunChips = 0;
            RunEarnedCrystals = 0;
            EnsureMinerMain();
            SaveLoadout();
            Time.timeScale = 1f;
            UpgradeDatabase.Reset();
            DungeonCleaner.UI.TreasureChestRecruitment.ResetRun();
            SceneManager.LoadScene(
        CurrentFloor == 3 ? "DarkCathedral_Catacombs" :
        CurrentFloor == 2 ? "Floor2_AncientMaze" :
        "Game");
        }

        public static void Lobby()
        {
            Time.timeScale = 1f;
            DungeonCleaner.UI.TreasureChestRecruitment.ResetRun();
            SceneManager.LoadScene("Lobby");
        }

        public static void SaveLoadout()
        {
            if (Character != null) PlayerPrefs.SetString(CharPref, Character.name);
            if (Weapon != null) PlayerPrefs.SetString(WeaponPref, Weapon.name);
            PlayerPrefs.Save();
        }

        public static void RestoreLoadout(CharacterDefinition[] characters, WeaponDefinition[] weapons)
        {
            string charName = PlayerPrefs.GetString(CharPref, "");
            string weaponName = PlayerPrefs.GetString(WeaponPref, "");
            if (Character == null && characters != null)
                for (int i = 0; i < characters.Length; i++)
                    if (characters[i] != null && characters[i].name == charName) { Character = characters[i]; break; }
            if (Weapon == null && weapons != null)
                for (int i = 0; i < weapons.Length; i++)
                    if (weapons[i] != null && weapons[i].name == weaponName) { Weapon = weapons[i]; break; }
        }

        public static void RecordRun(float kpi, int room, bool victory)
        {
            RecordRun(kpi, room, victory, 0);
        }

        public static void RecordRun(float kpi, int room, bool victory, int runCoins)
        {
            if (runSettled) return;
            runSettled = true;
            PlayerPrefs.SetInt(RunCountPref, RunCount + 1);
            int earned = Mathf.Min(Mathf.Max(0, runCoins), Mathf.Max(0, RunEarnedCrystals)) / (victory ? 1 : 2);
            LastRunChips = earned;
            PlayerPrefs.SetInt(BankedChipsPref, BankedChips + earned);
            if (kpi > BestKpi) PlayerPrefs.SetFloat(BestKpiPref, kpi);
            int totalRooms = RoomsInCurrentFloor;
            int reached = victory ? totalRooms : Mathf.Clamp(room, 1, totalRooms);
            if (reached > BestRoom) PlayerPrefs.SetInt(BestRoomPref, reached);
            PlayerPrefs.Save();
        }

        public static int UpgradeCost(int rank) => 20 + Mathf.Max(0, rank) * 15;

        public const int MaxStaminaRank = 5;
        public static int StaminaRank => PlayerPrefs.GetInt(StaminaRankPref, 0);
        /// <summary>Mỗi cấp sức bền cộng thêm 0.9 giây chạy liên tục.</summary>
        public static float StaminaBonus => StaminaRank * 0.9f;
        public static int StaminaUpgradeCost => UpgradeCost(StaminaRank);

        public static bool PurchaseStaminaUpgrade()
        {
            int rank = StaminaRank;
            if (rank >= MaxStaminaRank) return false;
            int cost = UpgradeCost(rank);
            if (BankedChips < cost) return false;
            PlayerPrefs.SetInt(BankedChipsPref, BankedChips - cost);
            PlayerPrefs.SetInt(StaminaRankPref, rank + 1);
            PlayerPrefs.Save();
            return true;
        }

        public const int MaxMinerSkillRank = 5;
        private static string MinerSkillKey(int skill) => MinerSkillPrefix + Mathf.Clamp(skill, 0, 2);

        public static int MinerSkillRank(int skill) => PlayerPrefs.GetInt(MinerSkillKey(skill), 0);
        public static int MinerSkillUpgradeCost(int skill) => UpgradeCost(MinerSkillRank(skill));

        public static bool PurchaseMinerSkillUpgrade(int skill)
        {
            if (skill < 0 || skill > 2) return false;
            int rank = MinerSkillRank(skill);
            if (rank >= MaxMinerSkillRank) return false;
            int cost = UpgradeCost(rank);
            if (CrystalBank < cost) return false;
            CrystalBank -= cost;
            PlayerPrefs.SetInt(MinerSkillKey(skill), rank + 1);
            PlayerPrefs.Save();
            return true;
        }

        private static string CharacterKey(CharacterDefinition character, int upgrade)
        {
            string id = character != null && !string.IsNullOrEmpty(character.characterId)
                ? character.characterId : character != null ? character.name : "unknown";
            return CharacterUpgradePrefix + id + "." + upgrade;
        }

        private static string WeaponKey(WeaponData weapon, int upgrade)
        {
            string id = weapon != null && !string.IsNullOrEmpty(weapon.weaponName) ? weapon.weaponName : "unknown";
            return WeaponUpgradePrefix + id + "." + upgrade;
        }

        public static int CharacterUpgradeRank(CharacterDefinition character, int upgrade) =>
            PlayerPrefs.GetInt(CharacterKey(character, upgrade), 0);

        public static int WeaponUpgradeRank(WeaponData weapon, int upgrade) =>
            PlayerPrefs.GetInt(WeaponKey(weapon, upgrade), 0);

        private static bool PurchaseRank(string key)
        {
            int rank = PlayerPrefs.GetInt(key, 0);
            if (rank >= 5) return false;
            int cost = UpgradeCost(rank);
            if (BankedChips < cost) return false;
            PlayerPrefs.SetInt(BankedChipsPref, BankedChips - cost);
            PlayerPrefs.SetInt(key, rank + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool PurchaseCharacterUpgrade(CharacterDefinition character, int upgrade)
        {
            if (character == null || upgrade < 0 || upgrade > 2) return false;
            return PurchaseRank(CharacterKey(character, upgrade));
        }

        public static bool PurchaseWeaponUpgrade(WeaponData weapon, int upgrade)
        {
            if (weapon == null || upgrade < 0 || upgrade > 2) return false;
            return PurchaseRank(WeaponKey(weapon, upgrade));
        }

        public static void ApplyCharacterUpgrades(PlayerStats stats, CharacterDefinition character)
        {
            if (stats == null || character == null) return;
            stats.maxHealth += CharacterUpgradeRank(character, 0);
            stats.maxShield += CharacterUpgradeRank(character, 1);
            stats.dashCooldown *= Mathf.Pow(0.9f, CharacterUpgradeRank(character, 2));
            var skill = stats.GetComponent<CharacterSkill>();
            if (skill != null)
                skill.skillCooldown = character.skillCooldown * Mathf.Pow(0.92f, CharacterUpgradeRank(character, 2));
            if (MinerAppearance.IsMiner(character))
            {
                var scavenger = stats.GetComponent<ScavengerSkills>();
                if (scavenger != null)
                    scavenger.ApplyUpgrades(
                        MinerSkillRank(0), MinerSkillRank(1), MinerSkillRank(2),
                        CharacterUpgradeRank(character, 2));
            }
            stats.currentHealth = stats.maxHealth;
            stats.currentShield = stats.maxShield;
            stats.currentEnergy = stats.maxEnergy;
        }

        public static void ApplyWeaponUpgrades(WeaponData weapon)
        {
            if (weapon == null) return;
            int damageRank = WeaponUpgradeRank(weapon, 0);
            int rateRank = WeaponUpgradeRank(weapon, 1);
            int energyRank = WeaponUpgradeRank(weapon, 2);
            weapon.damage *= 1f + 0.10f * damageRank;
            weapon.chargedDamage *= 1f + 0.10f * damageRank;
            weapon.attackRate *= Mathf.Pow(0.94f, rateRank);
            weapon.sustainedAttackRate *= Mathf.Pow(0.94f, rateRank);
            weapon.energyCost *= Mathf.Pow(0.9f, energyRank);
        }

        public static void AdvanceFloor()
        {
            if (CurrentFloor == 1 && FloorTwoUnlocked) PlayerPrefs.SetInt(FloorPref, 2);
            else if (CurrentFloor == 2 && FloorThreeUnlocked) PlayerPrefs.SetInt(FloorPref, 3);
            else return;
            PlayerPrefs.Save();
            runSettled = false;
            EnsureMinerMain();
            Time.timeScale = 1f;
            UpgradeDatabase.Reset();
            SceneManager.LoadScene(
        CurrentFloor == 3 ? "DarkCathedral_Catacombs" :
        CurrentFloor == 2 ? "Floor2_AncientMaze" :
        "Game");
        }
    }
}
